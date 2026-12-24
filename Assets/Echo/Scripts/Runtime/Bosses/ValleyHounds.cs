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
    /// The two Hounds on the ring tower's hill: runs the <see cref="HoundsBrain"/>, poses both dogs from their shared clips and hits
    /// through the players' normal defence. Their plates ring; the light in their open ribs shows where a blow counts (D64). Nothing is
    /// drawn on the ground but dust (D49). The one that isn't solid after a howl is drawn in the valley's memory colours.
    /// </summary>
    public sealed class ValleyHounds : MonoBehaviour
    {
        [SerializeField] HoundsConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Header("The court (x, z)")]
        [SerializeField] Vector2 _middle;
        [SerializeField] float _radius = 17.5f;

        [Tooltip("Where they lie down at the end, and which way they face (degrees).")]
        [SerializeField] Vector2 _rest;
        [SerializeField] float _restHeading = 160f;

        [Header("The two: the pale one of the last morning first, then the dark one of the night after")]
        [SerializeField] Transform[] _holders = new Transform[2];
        [SerializeField] Animator[] _animators = new Animator[2];
        [SerializeField] Collider[] _touchables = new Collider[2];
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] Color[] _lights = { new Color(1f, 0.7f, 0.3f), new Color(0.3f, 0.95f, 0.92f) };

        [Header("What they stir up")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [Tooltip("What the one that isn't solid is drawn in.")]
        [SerializeField] Material _memory;
        [SerializeField] BossBar _bar;

        const float DrawnRun = 11f, DrawnWalk = 1.5f, DrawnCreep = 0.9f, BodyBack = 1.24f, BodyFront = 1.40f, BodyRadius = 0.74f, DrawsIn = 10f;
        const float BossScale = 1.65f;
        static readonly Color Dust = new Color(0.9f, 0.86f, 0.82f), DustShade = new Color(0.62f, 0.54f, 0.66f);

        sealed class Dog
        {
            public ClipPoser Poser;
            public HitReel Reel;
            public BossHitZones Zones;
            public BossHitZones.Zone RibsLeft, RibsRight;
            public BossHitZones.Zone[] Plates;
            public Renderer[] Renderers;
            public Material[][] Own;
            public bool Faded;
            public float Stride;
            public StarFlash Glint;
            public bool Rang, Counted;
            public Vector3 RangAt, RangWay;
            public PlayerController Held;
        }

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly Dog[] _dogs = { new Dog(), new Dog() };
        HoundsBrain _brain;
        DustCloud _dust;
        float _floor;
        float _puff;

        public HoundsBrain Brain => _brain;
        public HoundsConfig Config => _config;
        public float Floor => _floor;
        public Vector3 Middle => new Vector3(_middle.x, _floor, _middle.y);
        public float Radius => _radius;
        public bool IsBeaten => _brain.IsBeaten;

        /// <summary>Both lie by the pear tree.</summary>
        public bool AreAtRest => _brain.Dogs[0].Phase == HoundPhase.Rest && _brain.Dogs[1].Phase == HoundPhase.Rest;

        /// <summary>Players they have caught, for tests and tuning; and the same for each kind of blow.</summary>
        public int HitsDealt { get; private set; }
        public int[] HitsBy { get; } = new int[System.Enum.GetValues(typeof(HoundBlow)).Length];

        public event System.Action<HoundEvent> Happened;

        public BossHitZones Zones(int index) => _dogs[index].Zones;
        public Transform Holder(int index) => _holders[index];

        void Awake()
        {
            _floor = transform.position.y;
            _brain = new HoundsBrain(_config, _middle, _radius, _rest, _restHeading);
            foreach (AnimationClip clip in _clips)
            {
                _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
            }

            _dust = new DustCloud(transform, _debrisMaterial, Dust, DustShade, 700);
            for (int i = 0; i < 2; i++)
            {
                Dog dog = _dogs[i];
                dog.Poser = new ClipPoser(_animators[i], i == 0 ? "Hound of the Morning" : "Hound of the Night");
                dog.Reel = new HitReel(_animators[i].gameObject, white: 0.6f);
                dog.Renderers = _animators[i].GetComponentsInChildren<Renderer>(true);
                dog.Own = System.Array.ConvertAll(dog.Renderers, one => one.sharedMaterials);
                dog.Glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
                PrepareZones(i);
            }

            _bar.Hide();
            Present(0f);
        }

        void OnDestroy()
        {
            foreach (Dog dog in _dogs)
            {
                dog.Poser?.Destroy();
            }
        }

        public void Begin()
        {
            _brain.Begin(_joinManager.Players.Count);
            SoundPlayer.PlayCue(lib => lib.HareDig, volume: 0.8f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: Middle);
        }

        public void ResetFight()
        {
            for (int i = 0; i < 2; i++)
            {
                LetGo(i);
                _dogs[i].Reel.Clear();
            }

            _brain.Reset();
            _bar.Hide();
            Present(0f);
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        public bool Receive(int index, in HitInfo hit)
        {
            Hound hound = _brain.Dogs[index];
            Dog dog = _dogs[index];
            Vector3 toward = -hit.Direction;
            float damage = hit.Damage;
            HoundStrike result = _brain.Strike(index, new Vector2(toward.x, toward.z), hit.Kind == AttackKind.AerialHeavy, ref damage, hit.AttackerIndex);
            Vector3 at = _holders[index].position + Vector3.up * 1.65f + toward.normalized * 0.65f;
            switch (result)
            {
                case HoundStrike.Rang:
                    dog.Rang = true;
                    dog.RangAt = at;
                    dog.RangWay = hit.Direction;
                    return false;
                case HoundStrike.SetBack:
                    dog.Counted = true;
                    dog.Reel.Hit(hit.HitStop * 0.5f);
                    SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.7f, pitchJitter: 0.06f, cooldown: 0.04f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at, Vector3.up, _lights[index], Color.white, 8, 4f, 0.14f);
                    return false;
                case HoundStrike.Counted:
                    dog.Counted = true;
                    break;
                default:
                    return false;
            }

            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, damage, hound.IsDown);
            SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.9f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: at);
            dog.Reel.Hit(hit.HitStop);
            FloatingText.Spawn(at + Vector3.up * 1.6f, Mathf.RoundToInt(damage).ToString(), hit.DisplayColor);
            ShardBurst.Spawn(_debrisMaterial, at, Vector3.up - hit.Direction, _lights[index], Color.white, hit.IsHeavy ? 12 : 6, 5f, 0.16f);
            _bar.Show(_brain.LifeLeft);
            return false;
        }

        /// <summary>Whoever it has pulls at it. Only a parry of the grab or the partner's blow on its side makes it let go.</summary>
        public void Struggled(int index, PlayerController player)
        {
            if (_dogs[index].Held == player)
            {
                SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.45f, pitchJitter: 0.06f, cooldown: 0.12f, worldPos: player.transform.position);
            }
        }

        /// <summary>One word for all that only rang this frame, and none if the same frame also brought a blow that counts.</summary>
        void ShowRings()
        {
            foreach (Dog dog in _dogs)
            {
                if (dog.Rang && !dog.Counted)
                {
                    SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.8f, pitchJitter: 0.03f, cooldown: 0.04f, worldPos: dog.RangAt);
                    dog.Zones.Ring(dog.RangAt, dog.RangWay);
                }

                dog.Rang = dog.Counted = false;
            }
        }

        // ---- Time -------------------------------------------------------------------------------------------------------------

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            ShowRings();
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            PartyFight.Collect(players, _targets);
            float dt = Mathf.Min(_dogs[0].Reel.Tick(Time.deltaTime), _dogs[1].Reel.Tick(Time.deltaTime));
            foreach (HoundHit hit in _brain.Tick(dt, _targets))
            {
                if (hit.Id >= 0 && hit.Id < players.Count && players[hit.Id] != null && !players[hit.Id].IsDead)
                {
                    Strike(players[hit.Id], hit);
                }
            }

            foreach (HoundEvent one in _brain.Events)
            {
                Show(one);
                Happened?.Invoke(one);
            }

            for (int i = 0; i < 2; i++)
            {
                Hold(i, dt);
            }

            Present(dt);
            Stir(dt);
            KeepClear(players);
        }

        void Strike(PlayerController player, in HoundHit hit)
        {
            float alone = _brain.Together ? 1f : _config.AloneDamage;
            Vector3 push = new Vector3(hit.Push.x, 0f, hit.Push.y);
            int index = hit.Hound;
            switch (hit.Blow)
            {
                case HoundBlow.Tug:
                    player.Drain(_config.TugDamage * HoundsBrain.TugEvery * alone);
                    return;
                case HoundBlow.Grab:
                    Grab(player, hit.Id, index, alone);
                    return;
            }

            (float damage, float knockback, bool parryable, bool throws) = hit.Blow switch
            {
                HoundBlow.Bite => (_config.BiteDamage, _config.BiteKnockback, true, false),
                HoundBlow.Pounce => (_config.PounceDamage, _config.PounceKnockback, true, true),
                HoundBlow.Herd => (_config.HerdDamage, _config.HerdKnockback, false, true),
                HoundBlow.Cross => (_config.CrossDamage, _config.CrossKnockback, false, true),
                _ => (_config.LandDamage, _config.LandKnockback, false, true),
            };
            HitsDealt++;
            HitsBy[(int)hit.Blow]++;
            player.ReceiveHit(new IncomingHit(damage * alone, push, knockback, parryable: parryable, parried: parryable ? () => _brain.Parried(index) : (System.Action)null, throws: throws));
        }

        void Grab(PlayerController player, int id, int index, float alone)
        {
            if (player.IsRolling || player.Life.IsProtected || player.Holder != null)
            {
                return;
            }

            bool parried = false;
            player.ReceiveHit(new IncomingHit(_config.GrabDamage * alone, Vector3.zero, 0f, parryable: true, parried: () => parried = true));
            if (parried)
            {
                _brain.Parried(index);
                StarFlash.Spawn(_glintMaterial, _holders[index].position + Vector3.up * 1f, 1.1f, 0.25f, StarHue.Gold);
                return;
            }

            if (player.IsDead)
            {
                return;
            }

            HitsDealt++;
            HitsBy[(int)HoundBlow.Grab]++;
            _brain.Hold(index, id);
            _dogs[index].Held = player;
            player.Seize(_holders[index].GetComponent<HoundBody>());
            SoundPlayer.PlayCue(lib => lib.Chain, volume: 0.7f, pitchJitter: 0.04f, cooldown: 0.1f, worldPos: player.transform.position);
        }

        /// <summary>Whoever it has stays in its jaws while it drags them; once it lets go, they are free.</summary>
        void Hold(int index, float dt)
        {
            Hound hound = _brain.Dogs[index];
            PlayerController held = _dogs[index].Held;
            if (held == null)
            {
                return;
            }

            if (hound.Phase != HoundPhase.Tug || held.IsDead || held.Holder == null)
            {
                LetGo(index);
                return;
            }

            Vector2 jaws = _brain.Jaws(hound);
            Vector3 off = new Vector3(jaws.x, held.transform.position.y, jaws.y) - held.transform.position;
            held.Shove(off * (1f - Mathf.Exp(-DrawsIn * dt)));
        }

        void LetGo(int index)
        {
            PlayerController held = _dogs[index].Held;
            if (held != null)
            {
                held.Free(_holders[index].GetComponent<HoundBody>());
            }

            _dogs[index].Held = null;
        }

        /// <summary>Nobody stands inside them while they are on the ground. A run throws people aside by itself.</summary>
        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            foreach (Hound hound in _brain.Dogs)
            {
                bool through = hound.Phase == HoundPhase.Herd || hound.Phase == HoundPhase.Cross || hound.Phase == HoundPhase.Away || hound.Phase == HoundPhase.Arrive || !hound.Solid;
                if (through || hound.Height > 0.5f)
                {
                    continue;
                }

                Vector2 ahead = hound.Forward;
                foreach (PlayerController player in players)
                {
                    if (player == null || player.IsDead || player.Holder != null || player.transform.position.y > _floor + 1.8f)
                    {
                        continue;
                    }

                    Vector2 off = new Vector2(player.transform.position.x, player.transform.position.z) - hound.Position;
                    off -= ahead * Mathf.Clamp(Vector2.Dot(off, ahead), -BodyBack, BodyFront);
                    float inside = BodyRadius + player.BodyRadius - off.magnitude;
                    if (inside > 0f)
                    {
                        Vector2 way = off.sqrMagnitude > 0.0004f ? off.normalized : hound.Right;
                        player.Shove(new Vector3(way.x, 0f, way.y) * Mathf.Min(inside, 8f * Time.deltaTime));
                    }
                }
            }
        }

        // ---- What they stir up --------------------------------------------------------------------------------------------------

        Vector3 Ground(Vector2 at) => new Vector3(at.x, _floor, at.y);

        void Show(in HoundEvent one)
        {
            Vector3 at = Ground(one.At);
            switch (one.Kind)
            {
                case HoundEventKind.Leapt:
                    _dust.Ring(at, 1.4f, 14, 0.4f);
                    break;
                case HoundEventKind.Landed:
                    CameraShake.Add(0.45f);
                    _dust.Ring(at, _config.LandReach, 30, 0.5f);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.15f, Vector3.up, Dust, DustShade, 12, 5f, 0.18f);
                    break;
                case HoundEventKind.Rose:
                    SoundPlayer.PlayCue(lib => lib.StoneSkid, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.2f, worldPos: at);
                    break;
                case HoundEventKind.Fell:
                    CameraShake.Add(0.5f);
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.75f, pitchJitter: 0.05f, cooldown: 0.1f, worldPos: at);
                    ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.7f, Vector3.up, _lights[one.Hound], Color.white, 20, 6f, 0.2f);
                    _bar.Show(_brain.LifeLeft);
                    break;
                case HoundEventKind.GuardBroken:
                    CameraShake.Add(0.3f);
                    StarFlash.Spawn(_glintMaterial, at + Vector3.up * 1.2f, 1.2f, 0.25f, StarHue.Gold);
                    break;
                case HoundEventKind.Woke:
                    SoundPlayer.PlayCue(lib => lib.WardOpen, volume: 0.7f, pitchJitter: 0.03f, cooldown: 0.2f, worldPos: at);
                    _bar.Show(_brain.LifeLeft);
                    break;
                case HoundEventKind.Howled:
                    CameraShake.Add(0.35f);
                    SoundPlayer.PlayCue(lib => lib.RepeatWarning, volume: 0.8f, pitchJitter: 0f, cooldown: 0.2f, worldPos: at);
                    break;
                case HoundEventKind.Beaten:
                    _bar.Hide();
                    CameraShake.Add(0.95f);
                    SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.98f, pitchJitter: 0.02f, cooldown: 0.04f, worldPos: at);
                    for (int h = 0; h < 2; h++)
                    {
                        Vector3 houndAt = Ground(_brain.Dogs[h].Position) + Vector3.up * 1.4f;
                        ShardBurst.Spawn(_debrisMaterial, houndAt, Vector3.up, _lights[h], Color.white, 36, 7.6f, 0.24f);
                        StarFlash.Spawn(_glintMaterial, houndAt, 1.8f, 0.38f, StarHue.Gold);
                    }

                    BossVictoryOverlay.Trigger("THE TWO HOUNDS", gameObject);
                    break;
            }

            if (one.Kind == HoundEventKind.Rose)
            {
                _bar.Show(_brain.LifeLeft);
            }
        }

        void Stir(float dt)
        {
            _puff += dt;
            if (_puff < 0.04f)
            {
                return;
            }

            _puff = 0f;
            foreach (Hound hound in _brain.Dogs)
            {
                if (hound.Phase == HoundPhase.Away || !hound.Solid || hound.Height > 0.3f)
                {
                    continue;
                }

                Vector3 at = Ground(hound.Position);
                var ahead = new Vector3(hound.Forward.x, 0f, hound.Forward.y);
                bool fast = hound.Speed > 7f || hound.Phase == HoundPhase.Skid && hound.Speed > 1f;
                if (fast)
                {
                    Vector3 from = at - ahead * Random.Range(0.2f, 0.9f);
                    _dust.Throw(from, from - ahead * Random.Range(0.4f, 1.1f) + Random.insideUnitSphere * 0.4f + Vector3.up * 0.4f, 0.32f, 0.5f);
                }
            }
        }

        // ---- Looks ----------------------------------------------------------------------------------------------------------------

        AnimationClip Clip(string name) => _byName.TryGetValue(name, out AnimationClip clip) ? clip : null;

        void Pose(int index, string name, float time, float fade, float dt) => _dogs[index].Poser.Pose(Clip(name), time, fade, dt);

        void Loop(int index, string name, float time, float fade, float dt)
        {
            AnimationClip clip = Clip(name);
            if (clip != null)
            {
                _dogs[index].Poser.Pose(clip, Mathf.Repeat(time, clip.length), fade, dt);
            }
        }

        /// <summary>A gait that keeps pace with the ground.</summary>
        void Gait(int index, string name, float drawnFor, float speed, float fade, float dt)
        {
            AnimationClip clip = Clip(name);
            if (clip == null)
            {
                return;
            }

            Dog dog = _dogs[index];
            dog.Stride = (dog.Stride + dt * speed / drawnFor / clip.length) % 1f;
            dog.Poser.Pose(clip, dog.Stride * clip.length, fade, dt);
        }

        void Present(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                Hound hound = _brain.Dogs[i];
                bool shown = hound.Phase != HoundPhase.Away && !(hound.Phase == HoundPhase.Arrive && hound.PhaseTime < 0f);
                if (_animators[i].gameObject.activeSelf != shown)
                {
                    _animators[i].gameObject.SetActive(shown);
                }

                _touchables[i].enabled = shown && hound.Solid && !_brain.IsBeaten && hound.Phase != HoundPhase.Arrive;
                _holders[i].SetPositionAndRotation(Ground(hound.Position) + Vector3.up * hound.Height, Quaternion.Euler(0f, hound.Heading, 0f));
                if (!shown)
                {
                    continue;
                }

                Fade(i, !hound.Solid);
                PoseDog(i, hound, dt);
                Cue(i, hound);
            }
        }

        void PoseDog(int i, Hound hound, float dt)
        {
            float t = hound.PhaseTime;
            switch (hound.Phase)
            {
                case HoundPhase.Arrive:
                    Pose(i, "LeapOff", Mathf.Lerp(16 / 30f, 35 / 30f, Mathf.Clamp01(t / _config.ArriveLeap)), 0f, dt);
                    break;
                case HoundPhase.Circle:
                case HoundPhase.Rush:
                case HoundPhase.Cross:
                    Gait(i, "Run", DrawnRun, Mathf.Max(hound.Speed, 6f), 0.08f, dt);
                    break;
                case HoundPhase.Lie when !hound.Settled:
                    Gait(i, "Run", DrawnRun, Mathf.Max(hound.Speed, 6f), 0.1f, dt);
                    break;
                case HoundPhase.Lie:
                    Loop(i, "Lie", t, 0.2f, dt);
                    break;
                case HoundPhase.Rise:
                    Pose(i, "Rise", t * Clip("Rise").length / _config.RiseTime, 0.1f, dt);
                    break;
                case HoundPhase.Stalk:
                case HoundPhase.Shade:
                case HoundPhase.Walk:
                case HoundPhase.CrossSet:
                    if (hound.Speed < 0.3f)
                    {
                        Loop(i, "Idle", Time.time, 0.18f, dt);
                    }
                    else if (hound.Speed < 3f)
                    {
                        Gait(i, "Walk", DrawnWalk, hound.Speed, 0.18f, dt);
                    }
                    else
                    {
                        Gait(i, "Run", DrawnRun, Mathf.Max(hound.Speed, 6f), 0.14f, dt);
                    }

                    break;
                case HoundPhase.Bite:
                    Pose(i, i == 0 ? "Bite" : "BiteLeft", t * (16 / 30f) / _config.BiteHit, 0.06f, dt);
                    break;
                case HoundPhase.Creep:
                    Gait(i, "Creep", DrawnCreep, Mathf.Max(hound.Speed, 0.4f), 0.12f, dt);
                    break;
                case HoundPhase.Grab:
                    Pose(i, "Grab", t * (11 / 30f) / _config.GrabHit, 0.06f, dt);
                    break;
                case HoundPhase.Tug:
                    Loop(i, "Tug", t, 0.08f, dt);
                    break;
                case HoundPhase.LetGo:
                    Pose(i, "LetGo", t * (18 / 30f) / _config.LetGoTime, 0.06f, dt);
                    break;
                case HoundPhase.HerdSet:
                case HoundPhase.Herd:
                    Gait(i, "RunLow", DrawnRun, Mathf.Max(hound.Speed, 6f), 0.1f, dt);
                    break;
                case HoundPhase.CrossTell:
                    Loop(i, "Stare", t, 0.12f, dt);
                    break;
                case HoundPhase.Skid:
                    Pose(i, "Skid", t, 0.06f, dt);
                    break;
                case HoundPhase.Duck when i == _brain.Ducker:
                    if (!hound.Settled)
                    {
                        Gait(i, "Run", DrawnRun, 8f, 0.1f, dt);
                    }
                    else
                    {
                        AnimationClip flatten = Clip("Flatten");
                        if (t < flatten.length)
                        {
                            Pose(i, "Flatten", t, 0.08f, dt);
                        }
                        else
                        {
                            Loop(i, "FlatHold", t, 0.1f, dt);
                        }
                    }

                    break;
                case HoundPhase.Duck:
                    Loop(i, "Stare", t, 0.14f, dt);
                    break;
                case HoundPhase.Leap:
                    Pose(i, "LeapOff", Mathf.Clamp01(t / _config.LeapTime) * (35 / 30f), 0f, dt);
                    break;
                case HoundPhase.Land:
                    Pose(i, "Skid", Mathf.Lerp(4 / 30f, 24 / 30f, t / _config.LandOpen), 0.06f, dt);
                    break;
                case HoundPhase.Pounce:
                    Pose(i, "Pounce", t * (19 / 30f) / _config.PounceHit, 0.06f, dt);
                    break;
                case HoundPhase.Reel:
                    Pose(i, "Reel", t * Clip("Reel").length / _config.ReelTime, 0.06f, dt);
                    break;
                case HoundPhase.Down:
                    AnimationClip down = Clip("Down");
                    if (t < down.length)
                    {
                        Pose(i, "Down", t, 0.06f, dt);
                    }
                    else
                    {
                        Loop(i, "DownLoop", t, 0.12f, dt);
                    }

                    break;
                case HoundPhase.Watch:
                    Loop(i, "Nudge", t, 0.12f, dt);
                    break;
                case HoundPhase.Wake:
                    Pose(i, "Wake", t * Clip("Wake").length / _config.WakeAnimTime, 0.08f, dt);
                    break;
                case HoundPhase.Howl:
                    Pose(i, "Howl", t * Clip("Howl").length / _config.HowlTime, 0.12f, dt);
                    break;
                case HoundPhase.Rest:
                    Loop(i, i == 0 ? "RestA" : "RestB", t, 0.3f, dt);
                    break;
            }
        }

        /// <summary>A glint at its jaws just before a bite can be parried.</summary>
        void Cue(int i, Hound hound)
        {
            float soonest = -1f;
            foreach (BossTarget target in _targets)
            {
                float time = target.Alive ? _brain.TimeToBite(hound, target.Position) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            Vector3 jaws = _holders[i].position + _holders[i].forward * (1f * BossScale) + Vector3.up * (0.95f * BossScale);
            ParryCue.Show(_dogs[i].Glint, jaws, soonest, 0.35f);
        }

        /// <summary>The one that isn't solid now is drawn in what the valley remembers.</summary>
        void Fade(int i, bool faded)
        {
            Dog dog = _dogs[i];
            if (dog.Faded == faded || _memory == null)
            {
                return;
            }

            dog.Faded = faded;
            for (int r = 0; r < dog.Renderers.Length; r++)
            {
                dog.Renderers[r].sharedMaterials = faded ? System.Array.ConvertAll(dog.Own[r], _ => _memory) : dog.Own[r];
            }
        }

        // ---- Where a blow counts --------------------------------------------------------------------------------------------

        void PrepareZones(int i)
        {
            Dog dog = _dogs[i];
            dog.Zones = BossHitZones.Create(_holders[i], _animators[i].gameObject, _debrisMaterial, _lights[i], core: 0.48f);
            dog.RibsLeft = dog.Zones.Weak("ribs_l", "heart", new Vector3(-0.24f, 1.16f, -0.02f) * BossScale, 0.92f);
            dog.RibsRight = dog.Zones.Weak("ribs_r", "heart", new Vector3(0.24f, 1.16f, -0.02f) * BossScale, 0.92f);
            dog.Plates = new[]
            {
                dog.Zones.Plate("head", "head", new Vector3(0f, 1.45f, 0.95f) * BossScale),
                dog.Zones.Plate("chest", "chest", new Vector3(0f, 1.05f, 0.55f) * BossScale),
                dog.Zones.Plate("back", "rump", new Vector3(0f, 1.3f, -0.55f) * BossScale),
            };
        }

        void LateUpdate()
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int i = 0; i < 2; i++)
            {
                Hound hound = _brain.Dogs[i];
                Dog dog = _dogs[i];
                bool open = _brain.IsOpen(hound), down = hound.IsDown && !_brain.IsBeaten && hound.Solid;
                dog.RibsLeft.Kind = dog.RibsRight.Kind = open || down ? BodyZoneKind.Open : (BodyZoneKind?)null;
                dog.RibsLeft.Wide = dog.RibsRight.Wide = open && _brain.IsWide(hound);
                foreach (BossHitZones.Zone plate in dog.Plates)
                {
                    plate.Kind = open ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
                }

                dog.Zones.Tick(hound.IsDown ? 1f - hound.Waking : hound.Life / Mathf.Max(1f, _brain.MaxLife), players);
            }
        }
    }
}
