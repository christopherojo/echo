using System;
using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Lantern Keeper's body: poses his model as the <see cref="KeeperBrain"/> says, and takes the blades. The cloak is closed over the lamp
    /// on his breast until he is opened; the crown over his head has six pieces, and turns its points against whatever comes from above.
    /// </summary>
    public sealed class LanternKeeper : MonoBehaviour, IHittable
    {
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] CapsuleCollider _body;
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;

        [Tooltip("Echo/KeeperLight.")]
        [SerializeField] Material _light;
        [SerializeField] Material _chainMaterial;

        [Tooltip("The six pieces of the crown, each a shape in the space of its own bone.")]
        [SerializeField] Mesh[] _pieceShapes = new Mesh[0];
        [SerializeField] Material _pieceMaterial;

        [Tooltip("Where the small lamp hangs once he has hung it up: to his right, up, ahead (m).")]
        [SerializeField] Vector3 _lampHangs = new Vector3(0f, 2.1f, 0.5f);

        // The ground speeds his gaits were drawn for (m/s).
        const float Walk = 1.6f, Back = 1.3f, Side = 1.2f, HooksWalk = 2.4f, Run = 6.5f, Drift = 3f;

        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly string[] Kind = { "KindFace", "KindCloak", "KindHat", "KindLight" }, Fight = { "FightFace", "FightCloak", "FightLight" };

        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly Dictionary<string, SkinnedMeshRenderer> _meshes = new Dictionary<string, SkinnedMeshRenderer>();
        readonly Transform[] _crown = new Transform[KeeperBrain.AllPieces], _hooks = new Transform[2], _hands = new Transform[2];
        readonly Vector3[] _hookOut = new Vector3[2];
        readonly bool[] _driven = new bool[2];
        readonly KeeperChain[] _chains = new KeeperChain[2];
        readonly StarFlash[] _glints = new StarFlash[2];
        readonly List<Material> _materials = new List<Material>();
        KeeperBrain _brain;
        LanternKeeperConfig _config;
        ClipPoser _poser;
        HitReel _reel;
        BossHitZones _zones;
        BossHitZones.Zone _heartZone, _lanternZone, _crownZone;
        KeeperCrown _pieces;
        KeeperChain _between;
        MeshRenderer _lanternHalo, _heartHalo;
        MaterialPropertyBlock _block;
        Transform _lamp, _heart, _small, _head;
        Func<HitInfo, Vector2> _way;
        Action<int> _pricked;
        GameObject _hat;
        float _clock;
        float _stride;
        float _spikes;
        float _shut;
        float _glows;
        float _flash;
        bool _hatLies;

        public Vector3 Lantern => _lamp.position;
        public Transform LanternAt => _lamp;
        public Vector3 Heart => _heart.position;
        public Vector3 Head => _head.position;
        public Vector3 LeftHand => _hands[1].position;
        public Vector3 RightHand => _hands[0].position;
        public Vector3 Hook(int index) => _hooks[index].position;
        public Vector3 LampHangs => _lampHangs;
        public KeeperCrown Crown => _pieces;

        /// <summary>His lantern has been shut for good.</summary>
        public bool LanternOut { get; set; }

        /// <summary>Blows that rang, that went into the crown's points, and that counted, for tests.</summary>
        public int Rings { get; private set; }
        public int Pricks { get; private set; }
        public int Cuts { get; private set; }

        /// <param name="way">Where a blow was going, seen from whoever struck it.</param>
        /// <param name="pricked">Told who has jumped into the points of the crown.</param>
        public void Wake(KeeperBrain brain, LanternKeeperConfig config, float radius, Func<HitInfo, Vector2> way, Action<int> pricked)
        {
            _brain = brain;
            _config = config;
            _way = way;
            _pricked = pricked;
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            foreach (SkinnedMeshRenderer mesh in _animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                _meshes[mesh.name.Substring(mesh.name.IndexOf('_') + 1)] = mesh;
            }

            var bones = new Dictionary<string, Transform>();
            foreach (Transform bone in _animator.GetComponentsInChildren<Transform>(true))
            {
                bones[bone.name] = bone;
            }

            (_lamp, _heart, _small, _head) = (bones["lamp"], bones["heart"], bones["small"], bones["head"]);
            (_hooks[0], _hooks[1], _hands[0], _hands[1]) = (bones["hook_r"], bones["hook_l"], bones["hand_r"], bones["hand_l"]);
            for (int i = 0; i < _crown.Length; i++)
            {
                _crown[i] = bones["crown_" + (i + 1)];
            }

            _block = new MaterialPropertyBlock();
            _poser = new ClipPoser(_animator, name);
            _reel = new HitReel(_animator.gameObject, white: 0.4f);
            _zones = BossHitZones.Create(transform, _animator.gameObject, _debrisMaterial, KeeperLight.Violet, core: 0.3f);
            _heartZone = _zones.Weak("heart", "heart", new Vector3(0f, 1.4f, 0.2f), 0.6f);
            _lanternZone = _zones.Weak("lantern", "lamp", _lampHangs, 0.5f);
            _crownZone = _zones.Plate("crown", "crown", new Vector3(0f, 2.2f, 0f));
            _pieces = new KeeperCrown(transform.parent, _pieceShapes, _pieceMaterial, _crown, radius);
            for (int i = 0; i < 2; i++)
            {
                _chains[i] = new KeeperChain(transform.parent, "Hook Chain", KeeperChain.Link, _chainMaterial);
                _glints[i] = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            }

            _between = new KeeperChain(transform.parent, "His Chain", KeeperChain.Link, _chainMaterial);
            _lanternHalo = KeeperLight.Halo(transform.parent, "Lantern Halo", Made(0.3f));
            _heartHalo = KeeperLight.Halo(transform.parent, "Heart Halo", Made(0.4f));
            Present(0f, Array.Empty<PlayerController>());
        }

        Material Made(float heart)
        {
            Material made = KeeperLight.Made(_light, 1, heart, 0f, 0.12f);
            _materials.Add(made);
            return made;
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            _materials.ForEach(Destroy);
        }

        /// <summary>As at the beginning, with the whole crown.</summary>
        public void Restore()
        {
            _pieces.Restore();
            LanternOut = false;
            _driven[0] = _driven[1] = false;
            _reel.Clear();
            HideCue();
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        public bool ReceiveHit(in HitInfo hit)
        {
            KeeperAct was = _brain.Act;
            bool above = hit.Kind == AttackKind.AerialHeavy;
            KeeperAnswer answer = _brain.Strike(hit.AttackerIndex, _way(hit), above, hit.Damage, out float counted);
            Vector3 at = Heart - hit.Direction * 0.4f;
            switch (answer)
            {
                case KeeperAnswer.Points:
                    Pricks++;
                    _spikes = 1f;
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 1f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: Head);
                    _zones.Ring(Head + Vector3.up * 0.35f, Vector3.down);
                    if (!hit.IsEcho)
                    {
                        _pricked(hit.AttackerIndex);
                    }

                    break;
                case KeeperAnswer.Rang:
                    Rings++;
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.75f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: at);
                    _zones.Ring(at, hit.Direction);
                    break;
                case KeeperAnswer.Touched:
                    _flash = 1f;
                    SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.5f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, _brain.Act == KeeperAct.Grasp ? at : Lantern, Vector3.up - hit.Direction, KeeperLight.Pale, KeeperLight.Violet, 14, 5f, 0.13f);
                    break;
                case KeeperAnswer.Grazed:
                case KeeperAnswer.Cut:
                    bool cut = answer == KeeperAnswer.Cut;
                    Cuts++;
                    StageStats.Current?.RecordDamageDone(hit.AttackerIndex, counted, _brain.Pieces == 0);
                    _reel.Hit(cut ? hit.HitStop : 0f);
                    SoundPlayer.PlayCue(lib => lib.BladeHit, volume: cut ? 0.95f : 0.6f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.6f, cut ? KeeperLight.Violet : new Color(0.24f, 0.18f, 0.42f), cut ? Color.white : KeeperLight.Violet, hit.IsHeavy ? 13 : cut ? 8 : 4, 5f, 0.14f);
                    if (counted >= 0.5f)
                    {
                        FloatingText.Spawn(at + Vector3.up * 1f, Mathf.RoundToInt(counted).ToString(), hit.DisplayColor);
                    }

                    break;
            }

            return _brain.Act == KeeperAct.Open && was != KeeperAct.Open;
        }

        // ---- Looks ----------------------------------------------------------------------------------------------------------

        AnimationClip Clip(string name) => _byName.TryGetValue(name, out AnimationClip clip) ? clip : null;
        void Pose(string name, float time, float fade, float dt) => _poser.Pose(Clip(name), time, fade, dt);
        void Loop(string name, float fade, float dt) => Pose(name, _clock % Clip(name).length, fade, dt);

        /// <summary>A gait that keeps pace with the ground.</summary>
        void Gait(string name, float drawnFor, float speed, float fade, float dt)
        {
            float length = Clip(name).length;
            _stride = Mathf.Repeat(_stride + dt * speed / drawnFor / length, 1f);
            Pose(name, _stride * length, fade, dt);
        }

        public void Present(float dt, IReadOnlyList<PlayerController> players)
        {
            _clock += dt;
            _reel.Tick(dt);
            transform.localPosition = new Vector3(_brain.Position.x, 0f, _brain.Position.y);
            transform.localRotation = Quaternion.Euler(0f, _brain.Heading, 0f);
            _body.enabled = _brain.CanBeStruck;
            Dress();
            Act(dt);
            HangBehind();
            ThrowHooks(dt);
            _spikes = Mathf.MoveTowards(_spikes, 0f, dt * 3.2f);
            _pieces.Present(_brain, dt, _spikes);
            Glow(dt);
            _heartZone.Kind = !_brain.CanBeStruck ? (BodyZoneKind?)null : _brain.IsOpen || _brain.Pulling > 0f ? BodyZoneKind.Open : BodyZoneKind.Shielded;
            _heartZone.Wide = _brain.IsOpen;
            _lanternZone.Kind = _brain.Act == KeeperAct.Beam ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _lanternZone.Wide = _brain.Act == KeeperAct.Beam;
            _crownZone.Kind = _brain.CanBeStruck && !_brain.IsOpen ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
            _zones.Tick(_brain.Share, players);
        }

        /// <summary>Which of his looks he wears.</summary>
        void Dress()
        {
            bool kind = !_brain.Unveiled;
            foreach (string one in Kind)
            {
                Wear(one, kind);
            }

            foreach (string one in Fight)
            {
                Wear(one, !kind);
            }

            KeeperAct act = _brain.Act;
            float t = _brain.Time;
            bool hooks = _brain.Part == KeeperPart.Hooks && (act != KeeperAct.Break || t >= KeeperMoves.BreakChange) || act == KeeperAct.Rise && t < KeeperMoves.RiseDropsHooks;
            bool warm = _brain.Stage == KeeperStage.LettingGo && LanternOut || _brain.Stage == KeeperStage.Over;
            Wear("FightLight", !kind && !warm);
            Wear("KindLight", kind || warm);
            Wear("Pole", _brain.Part == KeeperPart.Pole || act == KeeperAct.Break && t < KeeperMoves.BreakChange);
            Wear("Hooks", hooks);
            Wear("Crown", !kind || act == KeeperAct.Unveil && t >= KeeperMoves.CrownShown);
            Wear("CrownLight", !kind && _brain.Stage == KeeperStage.Fight);
            Wear("FightShreds", _brain.Part == KeeperPart.Crown && (act != KeeperAct.Rise || t >= KeeperMoves.RiseShreds));
            Wear("SmallLamp", act == KeeperAct.HangLamp && t > 8 / 30f && t < KeeperMoves.LampHangs || act == KeeperAct.LightLamp && t < KeeperMoves.LampUp);
        }

        void Wear(string mesh, bool on)
        {
            if (_meshes.TryGetValue(mesh, out SkinnedMeshRenderer renderer) && renderer.enabled != on)
            {
                renderer.enabled = on;
            }
        }

        void Act(float dt)
        {
            float t = _brain.Time;
            switch (_brain.Act)
            {
                case KeeperAct.Idle:
                    Loop(_brain.Unveiled ? "FightIdle" : "Idle", 0.2f, dt);
                    break;
                case KeeperAct.TurnRound:
                    Loop("TurnR", 0.15f, dt);
                    break;
                case KeeperAct.Unveil:
                    Pose("Entrance", t, 0.2f, dt);
                    break;
                case KeeperAct.Stalk:
                    if (_spikes > 0.3f && _brain.Part == KeeperPart.Pole)
                    {
                        Pose("Ward", (1f - _spikes) * 0.45f, 0.04f, dt);
                    }
                    else
                    {
                        Go(dt);
                    }

                    break;
                case KeeperAct.Swing:
                case KeeperAct.SwingBack:
                    Pose(_brain.Act.ToString(), KeeperMoves.ClipTime(_brain.Act, t, _config.SwingPace), _brain.Act == KeeperAct.Swing ? 0.1f : 0.04f, dt);
                    break;
                case KeeperAct.Open:
                    Reel(t, dt);
                    break;
                case KeeperAct.Rally:
                    Pose(_brain.Opening == KeeperOpening.Trip ? "TripEnd" : Of("Rally"), t, 0.12f, dt);
                    break;
                case KeeperAct.Break:
                    Pose("Part", t, 0.12f, dt);
                    break;
                case KeeperAct.Beam:
                case KeeperAct.KneelHold:
                case KeeperAct.LetGoHold:
                    Loop(_brain.Act.ToString(), 0.12f, dt);
                    break;
                case KeeperAct.Guide:
                    if (t < KeeperMoves.BeamStart)
                    {
                        Pose("BeamStart", t, 0.2f, dt);
                    }
                    else
                    {
                        Loop("Beam", 0.15f, dt);
                    }

                    break;
                case KeeperAct.LetGo when _brain.LettingGo <= 0f:
                    Loop("KneelHold", 0.2f, dt);
                    break;
                case KeeperAct.LetGo:
                    Pose("LetGo", _brain.LettingGo, 0.25f, dt);
                    break;
                default:
                    Pose(_brain.Act.ToString(), t, 0.12f, dt);
                    break;
            }
        }

        /// <summary>The clips of the second and third part have its name in front.</summary>
        string Of(string clip) => _brain.Part == KeeperPart.Hooks ? "Hooks" + clip : _brain.Part == KeeperPart.Crown ? "Crown" + clip : clip;

        void Reel(float t, float dt)
        {
            if (_brain.Opening == KeeperOpening.Trip)
            {
                if (t < KeeperMoves.Trip)
                {
                    Pose("Trip", t, 0.05f, dt);
                }
                else
                {
                    Loop("TripOpen", 0.12f, dt);
                }
            }
            else if (_brain.Opening == KeeperOpening.Both)
            {
                Loop("Strung", 0.16f, dt);
            }
            else if (t < (_brain.Part == KeeperPart.Crown ? KeeperMoves.CrownReel : KeeperMoves.Reel))
            {
                Pose(Of("Reel"), t, 0.05f, dt);
            }
            else
            {
                Loop(Of("Open"), 0.12f, dt);
            }
        }

        /// <summary>Between two attacks.</summary>
        void Go(float dt)
        {
            float ahead = Vector2.Dot(_brain.Velocity, _brain.Forward), aside = Vector2.Dot(_brain.Velocity, _brain.Right), speed = _brain.Velocity.magnitude;
            if (_brain.Part == KeeperPart.Crown)
            {
                if (speed > 0.5f)
                {
                    Gait("CrownMove", Drift, Mathf.Max(speed, 2f), 0.25f, dt);
                }
                else
                {
                    Loop("CrownIdle", 0.25f, dt);
                }
            }
            else if (_brain.Part == KeeperPart.Hooks)
            {
                if (speed > 3.4f)
                {
                    Gait("Run", Run, speed, 0.12f, dt);
                }
                else if (speed > 0.4f)
                {
                    Gait("HooksWalk", HooksWalk, speed, 0.16f, dt);
                }
                else
                {
                    Loop("HooksIdle", 0.18f, dt);
                }
            }
            else if (speed < 0.25f)
            {
                Loop("FightIdle", 0.2f, dt);
            }
            else if (Mathf.Abs(ahead) >= Mathf.Abs(aside))
            {
                Gait(ahead > 0f ? "FightWalk" : "FightBack", ahead > 0f ? Walk : Back, Mathf.Abs(ahead), 0.18f, dt);
            }
            else
            {
                Gait(aside > 0f ? "FightSideR" : "FightSideL", Side, Mathf.Abs(aside), 0.18f, dt);
            }
        }

        /// <summary>The lantern hangs on a chain and comes after the pole: exactly where the brain lets it strike.</summary>
        void HangBehind()
        {
            KeeperAct act = _brain.Act;
            if (!KeeperMoves.IsSwing(act))
            {
                return;
            }

            float frame = KeeperMoves.ClipTime(act, _brain.Time, _config.SwingPace) * 30f, behind = KeeperMoves.LanternFrame(act, _brain.Time, _config.SwingPace, _config.LanternBehind);
            _lamp.position += transform.TransformVector(KeeperMoves.Lantern(act, behind) - KeeperMoves.Lantern(act, frame));
        }

        // ---- Hooks ----------------------------------------------------------------------------------------------------------

        /// <summary>They fly out of his hands on their chains, and back unless they are held.</summary>
        void ThrowHooks(float dt)
        {
            float floor = transform.position.y;
            bool throws = _brain.Act == KeeperAct.Both, hangs = _brain.Act == KeeperAct.Open && (_brain.Opening == KeeperOpening.Both || _brain.Opening == KeeperOpening.One);
            for (int i = 0; i < 2; i++)
            {
                KeeperBrain.Hook hook = _brain.HookAt(i);
                if (!throws && !hangs)
                {
                    _driven[i] = false;
                    _hookOut[i] = Vector3.zero;
                    _chains[i].Hide();
                    continue;
                }

                Vector3 hand = _hands[i].position, home = _hooks[i].position;
                var aim = new Vector3(hook.Aim.x, 0f, hook.Aim.y);
                Vector3 way = (aim - transform.localPosition).normalized;
                float t = _brain.Time, share;
                Vector3 at = transform.parent.position + aim + Vector3.up * 1f - way * 0.25f;
                if (hangs || hook.Parried)
                {
                    // Struck aside, into the floor beside them.
                    _driven[i] |= hook.Parried;
                    share = _driven[i] ? 1f : 0f;
                    at = transform.parent.position + aim + new Vector3(way.z, 0f, -way.x) * (i == 0 ? 0.75f : -0.75f) + Vector3.up * 0.12f;
                }
                else
                {
                    float goes = Mathf.Clamp01((t - hook.LandsAt + 0.1f) / 0.1f), comes = Mathf.Clamp01((t - hook.LandsAt - 0.1f) / 0.32f);
                    share = goes * (1f - comes * comes);
                }

                if (share <= 0.01f)
                {
                    _chains[i].Hide();
                    continue;
                }

                _hookOut[i] = Vector3.Lerp(home, at, share);
                _hooks[i].position = _hookOut[i];
                bool tight = _driven[i];
                _chains[i].Show(hand, _hookOut[i], tight ? 0f : (_hookOut[i] - hand).magnitude * (share < 1f ? 1.08f : 1f), floor, tight ? 0.7f : 0.35f);
            }

            BetweenHands(floor);
        }

        /// <summary>His one chain: from hand to hand, in loops round his feet, or whirled over his head.</summary>
        void BetweenHands(float floor)
        {
            if (!_meshes["Hooks"].enabled)
            {
                _between.Hide();
                return;
            }

            float t = _brain.Time;
            Vector3 middle = transform.position;
            switch (_brain.Act)
            {
                case KeeperAct.Snatch when t < KeeperMoves.SnatchTo + 0.25f:
                    // It lies there in a wide loop, he takes it in both hands, and it whips up off the floor.
                    float comes = Mathf.SmoothStep(0f, 1f, t / 0.4f), whips = Mathf.Clamp01((t - KeeperMoves.SnatchFrom + 0.06f) / 0.1f), done = Mathf.Clamp01((t - KeeperMoves.SnatchTo) / 0.25f);
                    float radius = Mathf.Lerp(Mathf.Lerp(0.5f, _config.Snatch.Reach * 0.9f, comes), _config.Snatch.Reach, whips) * (1f - 0.7f * done);
                    _between.Loop(middle + Vector3.up * (0.05f + 0.22f * whips), radius, _brain.Heading + 200f * comes + 260f * whips, 0.96f, Vector3.zero, 0.25f + 0.75f * whips);
                    break;
                case KeeperAct.Bind when t < KeeperMoves.BindAt:
                    // Faster and faster.
                    float share = Mathf.Clamp01((t - 0.25f) / 0.4f), turns = 540f * t * (0.6f + 0.9f * t);
                    _between.Loop(middle + Vector3.up * 2.55f, Mathf.Lerp(0.3f, 1.5f, share), turns, 0.62f, new Vector3(9f * Mathf.Sin(t * 9f), 0f, 9f * Mathf.Cos(t * 9f)), 0.2f + 0.6f * share);
                    break;
                case KeeperAct.Bind:
                    _between.Hide();
                    break;
                case KeeperAct.Both:
                case KeeperAct.Open when _driven[0] || _driven[1]:
                    _between.Hide();
                    break;
                default:
                    if (_brain.IsTied)
                    {
                        _between.Hide();
                        break;
                    }

                    _between.Show(_hands[0].position, _hands[1].position, 1.9f, floor, 0.08f);
                    break;
            }
        }

        // ---- Light ----------------------------------------------------------------------------------------------------------

        void Glow(float dt)
        {
            bool open = _brain.IsOpen, warm = !_brain.Unveiled;
            float beats = open ? 0.75f + 0.25f * Mathf.Sin(_clock * Mathf.PI * 2f * 2.4f) : 1f;
            float heart = open ? 4f * beats : _brain.Stage == KeeperStage.Fight ? 0.7f : 2.2f;
            _glows = Mathf.MoveTowards(_glows, open ? 1f : 0f, dt * 6f);
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 5f);
            Strength("FightLight", "LK_heart", heart);

            _shut = Mathf.MoveTowards(_shut, LanternOut ? 1f : _brain.LanternShut, dt * 5f);
            float shines = _brain.Act == KeeperAct.Beam || _brain.Act == KeeperAct.BeamStart ? 3.6f : 2.4f + 0.35f * _brain.Cracks;
            shines = shines * (1f - 0.92f * _shut) + _flash;
            foreach (string glass in new[] { "LK_lamp", "LK_ghost", "LK_flame" })
            {
                Strength("Lantern", glass, shines);
            }

            Color light = warm ? KeeperLight.Warm : KeeperLight.Violet, pale = warm ? KeeperLight.WarmPale : KeeperLight.Pale;
            float around = (_brain.Act == KeeperAct.Beam ? 1.5f : 0.62f + 0.12f * _brain.Cracks) * (1f - _shut) + _flash * 0.8f;
            KeeperLight.FaceCamera(_lanternHalo.transform, Lantern, _brain.Act == KeeperAct.Beam ? 3.4f : 1.5f);
            KeeperLight.Shine(_lanternHalo, _block, light, pale, around);
            KeeperLight.FaceCamera(_heartHalo.transform, Heart, 1.5f, 0.5f);
            KeeperLight.Shine(_heartHalo, _block, KeeperLight.Violet, KeeperLight.Pale, _glows * 1.1f * beats + _brain.Pulling * 0.4f);
        }

        void Strength(string mesh, string material, float strength)
        {
            if (!_meshes.TryGetValue(mesh, out SkinnedMeshRenderer renderer))
            {
                return;
            }

            Material[] all = renderer.sharedMaterials;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name.StartsWith(material))
                {
                    _block.Clear();
                    _block.SetFloat(StrengthId, strength);
                    renderer.SetPropertyBlock(_block, i);
                }
            }
        }

        /// <summary>A gold glint on what comes, just before it can be parried.</summary>
        public void Cue(IReadOnlyList<BossTarget> targets)
        {
            KeeperAct act = _brain.Act;
            if (act == KeeperAct.Both)
            {
                // Both hooks, for both of them.
                for (int i = 0; i < 2; i++)
                {
                    ParryCue.Show(_glints[i], Hook(i), Mathf.Max(0f, _brain.HookAt(i).LandsAt - _brain.Time), _config.ParryCueTime);
                }

                return;
            }

            float soonest = 0f;
            foreach (BossTarget target in targets)
            {
                float time = target.Alive ? _brain.TimeToBlow(target.Id, new Vector2(target.Position.x, target.Position.z)) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            bool dance = act == KeeperAct.Dance, last = dance && _brain.Time > KeeperMoves.Dance[1].x, left = dance && _brain.Time > KeeperMoves.Dance[0].x;
            Vector3 tip = act == KeeperAct.Prod ? transform.position + transform.forward * 1.1f + Vector3.up * 0.8f : dance ? Hook(left && !last ? 1 : 0) : Lantern;
            ParryCue.Show(_glints[0], tip, soonest, _config.ParryCueTime);
            ParryCue.Show(_glints[1], Hook(1), last ? soonest : 0f, _config.ParryCueTime);
        }

        public void HideCue()
        {
            _glints[0].Hide();
            _glints[1].Hide();
        }

        /// <summary>The hat stays where he has laid it down.</summary>
        public void LeaveHat()
        {
            if (_hatLies || !_meshes.TryGetValue("KindHat", out SkinnedMeshRenderer hat))
            {
                return;
            }

            _hatLies = true;
            var shape = new Mesh { name = "Hat" };
            hat.BakeMesh(shape, true);
            _hat = new GameObject("Hat", typeof(MeshFilter), typeof(MeshRenderer));
            _hat.transform.SetParent(transform.parent, false);
            _hat.transform.SetPositionAndRotation(hat.transform.position, hat.transform.rotation);
            _hat.transform.localScale = hat.transform.lossyScale;
            _hat.GetComponent<MeshFilter>().sharedMesh = shape;
            _hat.GetComponent<MeshRenderer>().sharedMaterials = hat.sharedMaterials;
        }

        /// <summary>The small lamp in his hand, for the one that flies out of it.</summary>
        public Vector3 SmallLamp => _small.position;
    }
}
