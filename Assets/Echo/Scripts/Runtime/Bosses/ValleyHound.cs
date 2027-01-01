using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// One of the two Hounds in the scene: poses its model as the <see cref="HoundsBrain"/> says and takes the blades. On its guard its
    /// plates turn every one away and its light is out. While it is open its ribs burst with light, it sags and pants, and every
    /// blade counts. A fallen one's light beats faster and faster while it wakes. The blows of echoes leave splinters on it even where
    /// they only ring (<see cref="BossStrain"/>), and enough of those throw it back.
    /// </summary>
    public sealed class ValleyHound : MonoBehaviour, IHittable
    {
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] Collider _body;
        [SerializeField] Collider _ribs;

        [Tooltip("The bone of the light, and its mesh.")]
        [SerializeField] Transform _heart;
        [SerializeField] Renderer _heartShape;
        [SerializeField] Transform _jaw;

        [Tooltip("What it is made of where it is only a memory, and what is not remembered of it.")]
        [SerializeField] Material _memory;
        [SerializeField] Renderer[] _forgotten = new Renderer[0];
        [SerializeField] Color _light = new Color(1f, 0.74f, 0.3f);
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        // The ground speeds its clips were drawn for (m/s).
        const float WalkClip = 1.5f, RunClip = 11f, CreepClip = 0.9f, TugClip = 1f;

        /// <summary>It runs above this speed (m/s).</summary>
        const float RunsFrom = 3.4f;

        // How strongly the light shines when nothing can hurt it, and when it is open.
        const float Dark = 0.05f, Burning = 3.6f;

        // How far it sags while it is open and on its feet, how much its flanks heave with that, and how often a second.
        const float Sag = 0.07f, Heave = 0.03f, Pants = 2.2f;

        /// <summary>One swing may reach two parts of it; it counts once (s).</summary>
        const float OneSwing = 0.18f;

        /// <summary>The splinters that echoes leave on it circle so far outside its body (m).</summary>
        const float SplintersOut = 0.45f;

        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly Dictionary<Renderer, Material[]> _made = new Dictionary<Renderer, Material[]>();
        HoundsBrain _brain;
        Hound _dog;
        HoundsConfig _config;
        ClipPoser _poser;
        HitReel _reel;
        StarFlash _glint;
        MaterialPropertyBlock _block;
        float _floor;
        float _stride;
        float _beat;
        float _shines;
        float _lean;
        float _nose;
        float _headed;
        float _sags;
        float _pants;
        BossHitZones _zones;
        BossHitZones.Zone _left, _right, _face, _back;
        readonly Dictionary<(int, bool, AttackKind, int), float> _swings = new Dictionary<(int, bool, AttackKind, int), float>();
        readonly Dictionary<(int, bool, AttackKind, int), float> _stuck = new Dictionary<(int, bool, AttackKind, int), float>();
        BossStrain _strain;
        bool _solid = true;
        bool _rang;
        bool _counted;
        Vector3 _rangAt, _rangWay;

        public Hound Dog => _dog;
        public Vector3 Heart => _heart.position;
        public Vector3 Teeth => _jaw.position;
        public Color Light => _light;

        /// <summary>Blows that rang on its plates and that got in, for tests.</summary>
        public int Rings { get; private set; }
        public int Cuts { get; private set; }

        /// <param name="players">How many play now.</param>
        public void Wake(HoundsBrain brain, int index, HoundsConfig config, System.Func<int> players)
        {
            _brain = brain;
            _dog = brain.Dog(index);
            _config = config;
            _floor = transform.position.y;
            transform.localScale = Vector3.one * config.Size;
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            foreach (Renderer renderer in _animator.GetComponentsInChildren<Renderer>(true))
            {
                _made[renderer] = renderer.sharedMaterials;
            }

            _poser = new ClipPoser(_animator, name);
            _reel = new HitReel(_animator.gameObject, white: 0.45f);
            _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            _block = new MaterialPropertyBlock();
            _strain = BossStrain.On(_heart, config.BodyRadius + SplintersOut, players);

            // As drawn: the ribs 0.3 m to either side of the heart, the face, the blades on its back.
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, _light, core: 0.2f);
            _left = _zones.Weak("ribs_l", _heart.name, new Vector3(-0.3f, 1.16f, 0f) * config.Size, 0.75f * config.Size);
            _right = _zones.Weak("ribs_r", _heart.name, new Vector3(0.3f, 1.16f, 0f) * config.Size, 0.75f * config.Size);
            _face = _zones.Plate("face", "head", new Vector3(0f, 1.5f, 1f) * config.Size);
            _back = _zones.Plate("back", _heart.name, new Vector3(0f, 1.5f, -0.3f) * config.Size);
            Present(0f, System.Array.Empty<PlayerController>());
        }

        void OnDestroy() => _poser?.Destroy();

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        /// <summary>Wherever a blade reaches it: whether it is open says if that counts, and the way it came how much.</summary>
        public bool ReceiveHit(in HitInfo hit)
        {
            float share = _brain.ShareOf(_dog.Index, new Vector2(hit.Direction.x, hit.Direction.z), hit.Kind == AttackKind.AerialHeavy);
            var swing = (hit.AttackerIndex, hit.IsEcho, hit.Kind, hit.StepIndex);
            if (hit.IsEcho && !_dog.IsDown && !_brain.IsWon && !Has(_stuck, swing))
            {
                _stuck[swing] = Time.time;
                _strain.Strike(hit);
            }

            if (Has(_swings, swing))
            {
                return false;
            }

            if (share <= 0f)
            {
                _rang = true;
                _rangAt = transform.position + (Vector3.up * (hit.Kind == AttackKind.AerialHeavy ? 1.5f : 1.1f) - hit.Direction * 0.5f) * _config.Size;
                _rangWay = hit.Direction;
                return false;
            }

            _swings[swing] = Time.time;
            _counted = true;
            Cuts++;
            float before = _dog.Health, damage = hit.Damage * share, takes = BossNumbers.Taken(damage);
            HoundAct was = _dog.Act;
            bool down = _dog.IsDown;
            _brain.Hurt(_dog.Index, damage, takes);
            if (_dog.IsDown)
            {
                _strain.Clear();
            }

            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, before - _dog.Health, _brain.IsWon, boss: true);
            _dog.Still = Mathf.Max(_dog.Still, hit.HitStop);
            _reel.Hit(hit.HitStop);
            _shines = 0f;
            Vector3 at = Heart - hit.Direction * 0.3f;
            SwordSounds.Hit(hit, at);
            ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.6f, _light, Color.white, hit.IsHeavy ? 12 : 7, 5f, 0.14f);
            if (!down)
            {
                FloatingText.Spawn(at + Vector3.up * 1.2f, Mathf.RoundToInt(takes).ToString(), hit.DisplayColor);
            }

            return !down && _dog.Act == HoundAct.Reel && was != HoundAct.Reel;
        }

        /// <summary>This very swing has already reached another part of it.</summary>
        static bool Has(Dictionary<(int, bool, AttackKind, int), float> swings, (int, bool, AttackKind, int) swing) =>
            swings.TryGetValue(swing, out float last) && Time.time >= last && Time.time - last < OneSwing;

        /// <summary>With enough splinters on it, it is thrown back as soon as it can be.</summary>
        public void GiveWay()
        {
            if (_strain.IsDue && _brain.StrainOpens(_dog.Index))
            {
                _strain.Spend();
            }
        }

        /// <summary>A new try, or the end: no splinter is left on it.</summary>
        public void Unburden() => _strain.Clear();

        /// <summary>One ring for all that only rang this frame, and none if the same frame also brought a blow that counts.</summary>
        void ShowRing()
        {
            if (_rang && !_counted)
            {
                Rings++;
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.05f, cooldown: 0.04f, worldPos: _rangAt);
                _zones.Ring(_rangAt, _rangWay);
            }

            _rang = _counted = false;
        }

        // ---- Looks ----------------------------------------------------------------------------------------------------------

        AnimationClip Clip(string name) => _byName.TryGetValue(name, out AnimationClip clip) ? clip : null;

        void Pose(string name, float time, float fade, float dt) => _poser.Pose(Clip(name), time, fade, dt);

        void Loop(string name, float fade, float dt) => Pose(name, _dog.Time % Clip(name).length, fade, dt);

        /// <summary>A gait that keeps pace with the ground.</summary>
        void Gait(string name, float drawnFor, float speed, float fade, float dt)
        {
            float length = Clip(name).length;
            _stride = Mathf.Repeat(_stride + dt * speed / (drawnFor * _config.Size) / length, 1f);
            Pose(name, _stride * length, fade, dt);
        }

        /// <summary>The first part of a clip as it is, the rest over as long as it takes here.</summary>
        static float Stretched(float t, float asDrawn, float takes, float drawn) =>
            t < asDrawn ? t : Mathf.Lerp(asDrawn, drawn, (t - asDrawn) / Mathf.Max(0.05f, takes - asDrawn));

        /// <param name="deltaTime">None passes while it holds still because a blade bit.</param>
        public void Present(float deltaTime, IReadOnlyList<PlayerController> players)
        {
            ShowRing();
            _reel.Tick(deltaTime);
            float dt = _dog.Still > 0f ? 0f : deltaTime;
            bool here = _dog.Act != HoundAct.Away;
            if (_animator.gameObject.activeSelf != here)
            {
                _animator.gameObject.SetActive(here);
                _headed = _dog.Heading;
            }

            Lean(dt);
            if (_dog.IsWaiting && dt > 0f)
            {
                // Drawn back and trembling: it only waits for a wrong step.
                _lean = 1.6f * Mathf.Sin(Time.time * 70f);
            }

            Pant(dt);
            transform.SetPositionAndRotation(new Vector3(_dog.Position.x, _floor + _dog.Height, _dog.Position.y), Quaternion.Euler(0f, _dog.Heading, 0f) * Quaternion.Euler(-_nose, 0f, _lean));
            _body.enabled = _ribs.enabled = here && _dog.Solid;
            if (!here)
            {
                _glint.Hide();
                return;
            }

            Remember(!_dog.Solid);
            Act(dt);
            _ribs.transform.SetPositionAndRotation(_heart.position, Quaternion.Euler(0f, _dog.Heading, 0f));
            Glow(deltaTime);
            ShowOpenings(players);
        }

        /// <summary>Open and on its feet it sinks down and its flanks heave, so that the body says it too.</summary>
        void Pant(float dt)
        {
            bool spent = _dog.IsOpen && _dog.Act != HoundAct.Tug && _dog.Act != HoundAct.Worry && _dog.Act != HoundAct.Nudge && _dog.Act != HoundAct.Flat && _dog.Act != HoundAct.Reel;
            _sags = Mathf.MoveTowards(_sags, spent ? 1f : 0f, dt * (spent ? 5f : 8f));
            _pants = Mathf.Repeat(_pants + dt * Pants, 1f);
            float high = 1f - _sags * (Sag - Heave * Mathf.Sin(_pants * Mathf.PI * 2f)), wide = 1f + _sags * Heave * 0.8f * Mathf.Sin(_pants * Mathf.PI * 2f);
            transform.localScale = new Vector3(wide, high, 1f) * _config.Size;
        }

        /// <summary>The same sign as on every boss: light pours out of what is open, and what is shut is dull and rings.</summary>
        void ShowOpenings(IReadOnlyList<PlayerController> players)
        {
            bool there = _dog.Solid && !_brain.IsWon, open = there && _dog.IsOpen;
            _left.Kind = _right.Kind = !there ? (BodyZoneKind?)null : open || _dog.IsDown ? BodyZoneKind.Open : BodyZoneKind.Shielded;
            _left.Wide = _right.Wide = open;
            _face.Kind = _back.Kind = there && !open && !_dog.IsDown ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_dog.Share, players);
        }

        /// <summary>It leans into the bends it runs.</summary>
        void Lean(float dt)
        {
            float bend = dt > 0f ? Mathf.DeltaAngle(_headed, _dog.Heading) / dt : 0f;
            _headed = _dog.Heading;
            bool runs = _dog.Act == HoundAct.Go || _dog.Act == HoundAct.Charge;
            float wanted = runs ? -Mathf.Clamp(bend * _dog.Speed / RunClip * 0.075f, -15f, 15f) : 0f;

            // For a high leap it crouches lower and then stands steep in the air; snapping upwards it lifts its whole front.
            float up = !_dog.High ? 0f : _dog.Act == HoundAct.Snap ? 20f : _dog.Time < Hound.PounceUp ? -9f : Mathf.Lerp(26f, -14f, (_dog.Time - Hound.PounceUp) / (Hound.PounceAt - Hound.PounceUp));
            _nose = Mathf.MoveTowards(_nose, up, dt * 260f);
            _lean = dt > 0f ? Mathf.Lerp(_lean, wanted, 1f - Mathf.Exp(-9f * dt)) : _lean;
        }

        void Act(float dt)
        {
            float t = _dog.Time;
            switch (_dog.Act)
            {
                case HoundAct.Arrive:
                    Pose("LeapOff", Mathf.Lerp(Hound.VaultOff, Hound.VaultDown, t / _config.ArriveAir), 0f, dt);
                    break;
                case HoundAct.Go when _dog.Speed >= RunsFrom:
                    Gait(_dog.Low ? "RunLow" : "Run", RunClip, _dog.Speed, 0.12f, dt);
                    break;
                case HoundAct.Go when _dog.Speed > 0.2f || _dog.Turning > 25f:
                    Gait("Walk", WalkClip, Mathf.Clamp(_dog.Speed + _dog.Turning * Mathf.Deg2Rad * 0.6f, 0.6f, RunsFrom), 0.16f, dt);
                    break;
                case HoundAct.Go:
                    Loop("Idle", 0.2f, dt);
                    break;
                case HoundAct.Lie:
                    Loop("Lie", 0.1f, dt);
                    break;
                case HoundAct.LieDown:
                    Pose("Rise", Hound.RiseTime - t, 0.2f, dt);
                    break;
                case HoundAct.Rise:
                    Pose("Rise", t, 0.06f, dt);
                    break;
                case HoundAct.Stare:
                    Loop("Stare", 0.16f, dt);
                    break;
                case HoundAct.Charge:
                    Gait(_dog.Low ? "RunLow" : "Run", RunClip, Mathf.Max(4f, _dog.Speed), 0.08f, dt);
                    break;
                case HoundAct.Bite:
                    Pose(_dog.BitesLeft ? "BiteLeft" : "Bite", t, 0.08f, dt);
                    break;
                case HoundAct.Skid:
                    Pose("Skid", Stretched(t, Hound.SkidAsDrawn, _dog.OpenTime, 24 / 30f), 0.06f, dt);
                    break;
                case HoundAct.Flatten:
                    Pose("Flatten", t, 0.1f, dt);
                    break;
                case HoundAct.Flat:
                    Loop("FlatHold", 0.06f, dt);
                    break;
                case HoundAct.GetUp:
                    Pose("Flatten", Hound.FlattenTime * (1f - t / Hound.GetUpTime), 0.08f, dt);
                    break;
                case HoundAct.Vault:
                    Pose("LeapOff", t, 0.06f, dt);
                    break;
                case HoundAct.Pounce:
                    Pose("Pounce", _dog.Caught || _dog.GoesOn ? t : Stretched(t, Hound.PounceAt, Hound.PounceAt + _config.PounceOpen * _brain.Longer, Hound.PounceTime), 0.08f, dt);
                    break;
                case HoundAct.Creep:
                    Gait("Creep", CreepClip, _dog.Speed, 0.2f, dt);
                    break;
                case HoundAct.Grab:
                    Pose("Grab", Stretched(t, Hound.GrabAt, Hound.GrabAt + _config.GrabOpen * _brain.Longer, Hound.GrabTime), 0.08f, dt);
                    break;
                case HoundAct.Tug:
                    Gait("Tug", TugClip, _config.TugSpeed, 0.1f, dt);
                    break;
                case HoundAct.Worry when t < Hound.GrabAt:
                    Pose("Grab", t, 0.08f, dt);
                    break;
                case HoundAct.Worry:
                    // It pulls and pulls, and nothing gives.
                    Gait("Tug", TugClip, _config.TugSpeed * 1.3f, 0.1f, dt);
                    break;
                case HoundAct.LetGo:
                    Pose("LetGo", Stretched(t, 0.3f, _dog.OpenTime, Hound.LetGoTime), 0.06f, dt);
                    break;
                case HoundAct.Snap:
                    Pose("Grab", t * Hound.GrabTime / _config.SnapTime, 0.07f, dt);
                    break;
                case HoundAct.Back:
                    // Head low, teeth bared, step by step away.
                    Gait("Tug", TugClip, _config.BackSpeed, 0.12f, dt);
                    break;
                case HoundAct.Howl:
                    Pose("Howl", t, 0.2f, dt);
                    break;
                case HoundAct.Reel:
                    Pose("Reel", Stretched(t, 0.5f, _dog.OpenTime, 50 / 30f), 0.05f, dt);
                    break;
                case HoundAct.Down when t < Hound.DownTime:
                    Pose("Down", t, 0.08f, dt);
                    break;
                case HoundAct.Down:
                    Loop("DownLoop", 0.1f, dt);
                    break;
                case HoundAct.Wake:
                    Pose("Wake", t, 0.1f, dt);
                    break;
                case HoundAct.Nudge:
                    Loop("Nudge", 0.2f, dt);
                    break;
                case HoundAct.Guard:
                    Loop("Guard", 0.12f, dt);
                    break;
                case HoundAct.Rest:
                    Loop(_dog.Index == HoundsBrain.Dawn ? "RestA" : "RestB", 0.5f, dt);
                    break;
            }
        }

        /// <summary>Where it isn't solid there is only a picture of it.</summary>
        void Remember(bool memory)
        {
            if (_solid == !memory)
            {
                return;
            }

            _solid = !memory;
            foreach (KeyValuePair<Renderer, Material[]> pair in _made)
            {
                pair.Key.sharedMaterials = memory ? Enumerable.Repeat(_memory, pair.Value.Length).ToArray() : pair.Value;
                pair.Key.shadowCastingMode = memory || _forgotten.Contains(pair.Key) ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }

            foreach (Renderer one in _forgotten)
            {
                one.enabled = !memory;
            }

            _reel.Clear();
            ShardBurst.Spawn(_debrisMaterial, Heart, Vector3.up, _light, Color.white, 26, 5f, 0.16f);
        }

        void Glow(float dt)
        {
            float wanted, pulse, quick;
            if (_dog.IsDown && !_brain.IsWon)
            {
                // Faster and faster until it wakes, but never more than three flashes in a second (WHERE_TO_HIT.md).
                quick = Mathf.Lerp(0.7f, 3f, _brain.Waking);
                wanted = Mathf.Lerp(1.2f, 2.4f, _brain.Waking);
                pulse = 0.85f;
            }
            else if (_brain.IsWon)
            {
                // It has found its peace.
                quick = 0.3f;
                wanted = 0.9f;
                pulse = 0.3f;
            }
            else
            {
                quick = _dog.IsOpen ? Pants : 0.8f;
                wanted = _dog.IsOpen ? Burning : Dark;
                pulse = _dog.IsOpen ? 0.3f : 0.12f;
            }

            _beat = (_beat + dt * quick) % 1f;
            _shines = Mathf.MoveTowards(_shines, wanted, dt * (wanted > _shines ? 26f : 12f));
            _block.Clear();
            _block.SetFloat(StrengthId, _shines * (1f - pulse + pulse * Mathf.Cos(_beat * Mathf.PI * 2f)));
            _block.SetFloat(FadeId, 1f);
            _heartShape.SetPropertyBlock(_block);
        }

        /// <summary>The sign for a parry: light runs from its heart to its teeth.</summary>
        public void Cue(IReadOnlyList<BossTarget> targets)
        {
            float soonest = 0f;
            foreach (BossTarget target in targets)
            {
                float time = target.Alive ? _brain.TimeToBlow(_dog.Index, target.Position) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            ParryCue.Show(_glint, _jaw.position, BossNumbers.RealTime(soonest, ValleyHounds.Tell(_config, _brain)), _config.ParryCueTime, _heart.position);
        }

        public void HideCue() => _glint.Hide();
    }
}
