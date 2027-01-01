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
    /// on his breast until he is opened; the crown over his head has six pieces, and turns its points against whatever comes from above. He grows
    /// with every part, and in the last one this body is his echo: he himself crawls away and lies at the edge (<see cref="KeeperMan"/>).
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

        [Tooltip("What his echo is made of, and he more and more (Echo/KeeperEcho).")]
        [SerializeField] Material _echoSkin;

        [Tooltip("While he lies there as if he were dead he sees the king once more, who turned away from him.")]
        [SerializeField] bool _remembers = true;

        [Tooltip("The six pieces of the crown, each a shape in the space of its own bone.")]
        [SerializeField] Mesh[] _pieceShapes = new Mesh[0];
        [SerializeField] Material _pieceMaterial;

        [Tooltip("Where the small lamp hangs once he has hung it up: to his right, up, ahead (m).")]
        [SerializeField] Vector3 _lampHangs = new Vector3(0f, 2.1f, 0.5f);

        /// <summary>The lantern of the great echo is so many times as large as his.</summary>
        const float GreatLantern = 2.3f;

        /// <summary>Standing on the floor, the lantern hangs from so high up (m, at its usual size).</summary>
        const float LanternStands = 0.565f;

        // The ground speeds his gaits were drawn for (m/s).
        const float Walk = 1.6f, Back = 1.3f, Side = 1.2f, HooksWalk = 2.4f, Run = 6.5f, Drift = 3f, Weary = 1.2f;

        /// <summary>How much of him is echo in each part (0 to 1).</summary>
        static readonly float[] Echoes = { 0f, 0.38f, 0.7f, 1f };

        static readonly int StrengthId = Shader.PropertyToID("_Strength"), AlbedoId = Shader.PropertyToID("_Albedo"), UseShadeId = Shader.PropertyToID("_UseShade"), ShadowTintId = Shader.PropertyToID("_ShadowTint");
        static readonly int ShareId = Shader.PropertyToID("_Share"), BrightId = Shader.PropertyToID("_Bright"), VeinsId = Shader.PropertyToID("_Veins"), FlaresId = Shader.PropertyToID("_Flares"), FloorId = Shader.PropertyToID("_Floor"), SizeId = Shader.PropertyToID("_Size");

        /// <summary>What of him becomes light. What shines by itself stays as it is, and so does the gold of the crown.</summary>
        static readonly string[] Skin = { "Body", "FightFace", "FightCloak", "FightShreds", "Lantern" };
        static readonly string[] Kind = { "KindFace", "KindCloak", "KindHat", "KindLight" }, Fight = { "FightFace", "FightCloak", "FightLight" };

        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly Dictionary<string, SkinnedMeshRenderer> _meshes = new Dictionary<string, SkinnedMeshRenderer>();
        readonly Transform[] _crown = new Transform[KeeperBrain.CrownPoints], _hooks = new Transform[2], _hands = new Transform[2];
        readonly KeeperChain[] _chains = new KeeperChain[2];

        // Where the clip has each hook. Where it was last while it was thrown, how much of its way home is left (0 to 1), and how long ago a blade
        // struck it aside (s).
        readonly Vector3[] _rest = new Vector3[2], _hookOut = new Vector3[2];
        readonly Quaternion[] _restTurn = { Quaternion.identity, Quaternion.identity };
        readonly float[] _away = new float[2], _aside = new float[2];
        bool _posed;

        /// <summary>Where the clip lets the lantern hang while he has thrown it.</summary>
        Vector3 _lampHung;

        /// <summary>What the echoes of the players have left on him: as wide as he is in this part.</summary>
        BossStrain _strain;
        KeeperPart _strainedAs;
        Func<int> _players;

        /// <summary>One for each hand of his, and for each echo of a player.</summary>
        readonly StarFlash[] _glints = new StarFlash[4];

        /// <summary>The other sign, on what no blade holds.</summary>
        StarFlash _heavy;
        readonly List<Material> _materials = new List<Material>();
        readonly List<(Renderer Renderer, Material[] Own, Material[] Echo)> _skins = new List<(Renderer, Material[], Material[])>();
        readonly List<Material> _echoes = new List<Material>();
        KeeperMan _man;
        KeeperMemory _memory;
        KeeperSelfBody _self;
        KeeperStuckLantern _stuck;
        Color _bright, _veins;
        bool _isGreat, _isLight;
        float _echo;
        KeeperBrain _brain;
        LanternKeeperConfig _config;
        ClipPoser _poser;
        HitReel _reel;
        BossHitZones _zones;
        BossHitZones.Zone _heartZone, _lanternZone, _crownZone;
        KeeperCrown _pieces;
        KeeperChain _between;
        KeeperFlames _flames;
        MeshRenderer _lanternHalo, _heartHalo;
        MaterialPropertyBlock _block;
        Transform _lamp, _heart, _small, _head;
        Func<HitInfo, Vector2> _way;
        Action<int> _pricked;
        GameObject _hat;
        float _clock;

        // Which way he looked in the last frame, and how fast he turns: above zero to his right (degrees, degrees/s).
        float _heading, _turning;
        float _stride;
        float _spikes;
        float _shut;
        float _glows;
        float _flash;

        /// <summary>His light has gone out as if for good (0 to 1).</summary>
        float _out;

        // The hand that sweeps now, and how far his body turns with it (degrees).
        int _sweeps;
        float _leans;
        bool _hatLies;

        public Vector3 Lantern => _lamp.position;
        public Transform LanternAt => _lamp;
        public Vector3 Heart => _heart.position;
        public Vector3 Head => _head.position;
        public Vector3 LeftHand => _hands[1].position;
        public Vector3 RightHand => _hands[0].position;
        public Vector3 Hook(int index) => _hooks[index].position;

        /// <summary>He has thrown it, and it isn't back in his hand yet.</summary>
        public bool IsOut(int index) => _away[index] > 0f;

        /// <summary>The splinters of the players' echoes on him.</summary>
        public BossStrain Strain => _strain;

        /// <summary>The echo of himself.</summary>
        public KeeperSelfBody Self => _self;
        public Vector3 LampHangs => _lampHangs;
        public KeeperCrown Crown => _pieces;

        /// <summary>He himself, thrown out of his echo.</summary>
        public KeeperMan Man => _man;

        /// <summary>The king and he, for the moment in which he lies there as if he were dead.</summary>
        public KeeperMemory Memory => _memory;

        /// <summary>What echoes are made of here, for those round the hall as well.</summary>
        public Material EchoSkin => _echoSkin;

        /// <summary>Blows that went into the crown's points, and all that counted, for tests.</summary>
        public int Pricks { get; private set; }
        public int Cuts { get; private set; }

        /// <param name="way">Where a blow was going, seen from whoever struck it.</param>
        /// <param name="pricked">Told who has jumped into the points of the crown.</param>
        /// <param name="players">How many play now.</param>
        public void Wake(KeeperBrain brain, LanternKeeperConfig config, float radius, Func<HitInfo, Vector2> way, Action<int> pricked, Func<int> players)
        {
            _brain = brain;
            _players = players;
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

            // Before anything else hangs on it.
            _man = new KeeperMan(transform.parent, _animator.gameObject, Clip);
            _memory = _remembers ? new KeeperMemory(transform.parent, _animator.gameObject, Clip, _echoSkin) : null;
            _self = new KeeperSelfBody(transform.parent, _animator.gameObject, Clip, config.SizeHooks, _glintMaterial);
            Skins();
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
            }

            for (int i = 0; i < _glints.Length; i++)
            {
                _glints[i] = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            }

            _heavy = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Ember);
            _between = new KeeperChain(transform.parent, "His Chain", KeeperChain.Link, _chainMaterial);
            _lanternHalo = KeeperLight.Halo(transform.parent, "Lantern Halo", Made(0.3f));
            _heartHalo = KeeperLight.Halo(transform.parent, "Heart Halo", Made(0.4f));
            _flames = new KeeperFlames(transform.parent, Made(0.45f), Mathf.CeilToInt(Mathf.Max(config.BeamFlames, config.GraspFlames, Mathf.Max(config.BeamFlamesAlone, config.GraspFlamesAlone, config.StuckFlames)) * (1f + config.MoreFlames * (PlayerDeviceRoster.MaxPlayers - 2))));
            _stuck = KeeperStuckLantern.Create(transform.parent, _body.gameObject.layer, StruckLantern);
            Present(0f, Array.Empty<PlayerController>());
            BearStrain();
        }

        /// <summary>The splinters circle him just outside his body, so each part has its own. What was left on him goes with the old one.</summary>
        void BearStrain()
        {
            if (_strain != null)
            {
                Destroy(_strain.gameObject);
            }

            _strainedAs = _brain.Part;
            _strain = BossStrain.On(_heart, Mathf.Min(0.95f * _config.SizeOf(_brain.Part), WidestStrain), _players);
            _self.Strain = _strain;
        }

        /// <summary>Round the great echo's breast, not round all of it (m).</summary>
        const float WidestStrain = 2.6f;

        Material Made(float heart)
        {
            Material made = KeeperLight.Made(_light, 1, heart, 0f, 0.12f);
            _materials.Add(made);
            return made;
        }

        /// <summary>Everything painted on him has a twin of light, in which he can turn into an echo step by step.</summary>
        void Skins()
        {
            _bright = _echoSkin.GetColor(BrightId);
            _veins = _echoSkin.GetColor(VeinsId);
            var made = new Dictionary<Material, Material>();
            foreach (string one in Skin)
            {
                if (!_meshes.TryGetValue(one, out SkinnedMeshRenderer mesh))
                {
                    continue;
                }

                Material[] own = mesh.sharedMaterials, echo = mesh.sharedMaterials;
                for (int i = 0; i < own.Length; i++)
                {
                    if (own[i] == null || !own[i].HasProperty(AlbedoId))
                    {
                        continue;
                    }

                    if (!made.TryGetValue(own[i], out Material twin))
                    {
                        twin = new Material(_echoSkin) { name = own[i].name };
                        twin.SetColor(AlbedoId, own[i].GetColor(AlbedoId));
                        twin.SetFloat(UseShadeId, own[i].GetFloat(UseShadeId));
                        twin.SetFloat(ShadowTintId, own[i].GetFloat(ShadowTintId));
                        made.Add(own[i], twin);
                        _materials.Add(twin);
                        _echoes.Add(twin);
                    }

                    echo[i] = twin;
                }

                _skins.Add((mesh, own, echo));
            }
        }

        /// <summary>
        /// More of him is echo after every draught from the crown, and in the last part all of it. When he falls all that he took seems to leave
        /// him, and then it comes back.
        /// </summary>
        void Turn(float dt)
        {
            _isGreat = _brain.Part == KeeperPart.Echo && (_brain.Act != KeeperAct.Tear || _brain.Time >= KeeperMoves.TearsOut);
            int part = (int)_brain.Part;
            float wanted = _isGreat ? 1f : _brain.LooksDead && _brain.Drawing <= 0f ? 0f : _brain.Drawing > 0f && part > 0 ? Mathf.Lerp(Echoes[part - 1], Echoes[part], _brain.Grown) : Echoes[part];
            _echo = dt > 0f ? Mathf.MoveTowards(_echo, wanted, dt * 1.5f) : wanted;
            bool light = _echo > 0.004f;
            if (light != _isLight)
            {
                _isLight = light;
                foreach ((Renderer renderer, Material[] own, Material[] echo) in _skins)
                {
                    renderer.sharedMaterials = light ? echo : own;
                }
            }

            if (!light)
            {
                return;
            }

            // Open, it burns warm from within; struck, it flares; and before it bursts it grows white.
            float bursts = _brain.Act == KeeperAct.Fall ? Mathf.Clamp01(_brain.Time / KeeperMoves.ShatterAt) : 0f, flares = Mathf.Max(0.5f * _flash * _echo, 0.85f * bursts * bursts);
            Color bright = Color.Lerp(_bright, KeeperLight.Warm * 1.2f, 0.45f * _glows), veins = Color.Lerp(_veins, KeeperLight.WarmPale * 2.2f, 0.8f * _glows);
            foreach (Material one in _echoes)
            {
                one.SetFloat(ShareId, _echo);
                one.SetColor(BrightId, bright);
                one.SetColor(VeinsId, veins);
                one.SetFloat(FlaresId, flares);
                one.SetFloat(FloorId, transform.parent.position.y);
                one.SetFloat(SizeId, _brain.Size);
            }
        }

        void OnDestroy()
        {
            _man?.Destroy();
            _memory?.Destroy();
            _self?.Destroy();
            _poser?.Destroy();
            _materials.ForEach(Destroy);
        }

        /// <summary>As at the beginning, with the whole crown.</summary>
        public void Restore()
        {
            _pieces.Restore();
            _away[0] = _away[1] = _aside[0] = _aside[1] = 0f;
            _self.Clear();
            _strain.Clear();
            _reel.Clear();
            HideCue();
        }

        // ---- Swords ---------------------------------------------------------------------------------------------------------

        public bool ReceiveHit(in HitInfo hit)
        {
            KeeperAct was = _brain.Act;
            bool above = hit.Kind == AttackKind.AerialHeavy;
            KeeperAnswer answer = _brain.Strike(hit.AttackerIndex, _way(hit), above, hit.Damage, out float counted, hit.IsHeavy);
            if (answer == KeeperAnswer.Past)
            {
                return false;
            }

            // Shut, a great body is struck at its feet, and there one sees it.
            bool cut = answer == KeeperAnswer.Cut, low = _brain.Size > 1.3f && (!cut || _isGreat);
            Vector3 at = low ? transform.position + Vector3.up * 1.5f - hit.Direction * (_config.BodyRadius * _brain.Size) : Heart - hit.Direction * 0.4f;
            Cuts++;
            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, counted, _brain.Pieces == 0, boss: true);
            _reel.Hit(cut ? hit.HitStop : 0f);
            _strain.Strike(hit);
            _flash = _isGreat ? 1f : _flash;
            if (cut && _isGreat)
            {
                // And one sees that it goes to the heart.
                ShardBurst.Spawn(_debrisMaterial, Heart, Vector3.up, KeeperLight.Warm, Color.white, hit.IsHeavy ? 14 : 8, 6f, 0.2f);
            }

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
                case KeeperAnswer.Touched:
                    // One flame less, and every one sounds a little higher than the last.
                    FlameLess(hit, was);
                    break;
                default:
                    ShardBurst.Spawn(_debrisMaterial, at, -hit.Direction + Vector3.up * 0.6f, cut ? KeeperLight.Warm : new Color(0.24f, 0.18f, 0.42f), cut ? Color.white : KeeperLight.Violet, hit.IsHeavy ? 16 : cut ? 11 : 4, 5f, 0.14f);
                    break;
            }

            SwordSounds.Hit(hit, at, cut ? 1f : 0.55f);

            Tell(hit, at, counted, cut);
            return _brain.Act == KeeperAct.Open && was != KeeperAct.Open;
        }

        /// <summary>What it did, always: dull while his light burns, in their own colour while it is out.</summary>
        static void Tell(in HitInfo hit, Vector3 at, float counted, bool cut)
        {
            if (counted <= 0f)
            {
                return;
            }

            Color shown = cut ? hit.DisplayColor : Color.Lerp(hit.DisplayColor, new Color(0.45f, 0.42f, 0.55f), 0.65f);
            FloatingText.Spawn(at + Vector3.up * (cut ? 1f : 0.7f), Mathf.Max(1, Mathf.RoundToInt(counted)).ToString(), shown);
        }

        void FlameLess(in HitInfo hit, KeeperAct was)
        {
            _flash = 1f;
            float gone = 1f - _brain.Flames / (float)Mathf.Max(1, _brain.FlamesLit);
            SoundPlayer.PlayCue(lib => lib.BellEast, volume: 0.6f, pitchJitter: 0f, cooldown: 0.03f, worldPos: FlamesAt(was), pitch: 0.9f + 0.6f * gone);
            ShardBurst.Spawn(_debrisMaterial, FlamesAt(was), Vector3.up - hit.Direction, KeeperLight.Pale, KeeperLight.Violet, 14, 5f, 0.13f);
        }

        /// <summary>A blow on the great lantern while it sticks in the floor.</summary>
        bool StruckLantern(HitInfo hit)
        {
            if (!_brain.StrikeLantern(hit.AttackerIndex, hit.Damage, hit.IsHeavy, out float counted))
            {
                return false;
            }

            Cuts++;
            _strain.Strike(hit);
            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, counted, _brain.Pieces == 0, boss: true);
            FlameLess(hit, KeeperAct.Stamp);
            Vector3 at = Lantern - hit.Direction * 0.5f;
            SwordSounds.Hit(hit, at, 0.8f);
            Tell(hit, at + Vector3.up * 0.5f, counted, false);
            return _brain.Act == KeeperAct.Open;
        }

        /// <summary>The flames burn round his lantern, or round his breast while he holds them.</summary>
        Vector3 FlamesAt(KeeperAct act) => act == KeeperAct.Grasp || act == KeeperAct.Open && _brain.Opening == KeeperOpening.Grasp ? Heart : Lantern;

        // ---- Looks ----------------------------------------------------------------------------------------------------------

        AnimationClip Clip(string name) => _byName.TryGetValue(name, out AnimationClip clip) ? clip : null;
        void Pose(string name, float time, float fade, float dt) => _poser.Pose(Clip(name), time, fade, dt);
        void Loop(string name, float fade, float dt) => Pose(name, _clock % Clip(name).length, InTime(fade), dt);

        /// <summary>Between two attacks of a row he has only the beat to come out of one clip before the next begins.</summary>
        float InTime(float fade) => _brain.Chain.IsRunning ? Mathf.Min(fade, _brain.Chain.Beat) : fade;

        /// <summary>A gait that keeps pace with the ground.</summary>
        void Gait(string name, float drawnFor, float speed, float fade, float dt)
        {
            float length = Clip(name).length;
            _stride = Mathf.Repeat(_stride + dt * speed / drawnFor / length, 1f);
            Pose(name, _stride * length, InTime(fade), dt);
        }

        public void Present(float dt, IReadOnlyList<PlayerController> players)
        {
            _clock += dt;
            float moves = _reel.Tick(dt);
            _body.enabled = _brain.CanBeStruck;

            _body.direction = 1;
            _body.center = new Vector3(0f, 1.1f, 0f);
            _body.radius = 0.5f;
            _body.height = 2.2f;
            Turn(dt);
            Dress();
            if (moves > 0f)
            {
                // A blow that counts stops his body where it is; the fight itself goes on.
                transform.localPosition = new Vector3(_brain.Position.x, _brain.Lift, _brain.Position.y);
                transform.localRotation = Quaternion.Euler(0f, _brain.Heading + _brain.BodyTurn, 0f);
                float bursts = _brain.Act == KeeperAct.Fall ? Mathf.Clamp01(_brain.Time / KeeperMoves.ShatterAt) : 0f;
                transform.localScale = Vector3.one * (_brain.Size * (1f + bursts * (0.1f + 0.03f * Mathf.Sin(_brain.Time * 55f))));
                _turning = Mathf.Lerp(_turning, Mathf.Clamp(Mathf.DeltaAngle(_heading, _brain.Heading) / dt, -300f, 300f), 1f - Mathf.Exp(-12f * dt));
                _heading = _brain.Heading;
                Act(moves);
                LeanIntoIt(moves);
                _jolt = Mathf.MoveTowards(_jolt, 0f, dt / JoltTime);
                transform.localRotation *= Quaternion.Euler(-JoltBack * _jolt * _jolt, JoltAside * _jolt * _jolt, 0f);
                if (_brain.IsHolding)
                {
                    // He holds it back: all of him trembles with it.
                    transform.localRotation *= Quaternion.Euler(0f, 1.1f * Mathf.Sin(_clock * 71f), 0.8f * Mathf.Sin(_clock * 53f));
                }

                HangBehind();
            }

            if (_strainedAs != _brain.Part && _strain != null && !_brain.IsChanging)
            {
                BearStrain();
            }

            if (moves > 0f || !_posed)
            {
                _posed = true;
                for (int i = 0; i < 2; i++)
                {
                    (_rest[i], _restTurn[i]) = (_hooks[i].position, _hooks[i].rotation);
                }
            }

            ThrowHooks(dt, players);
            _self.Present(_brain, dt);
            _spikes = _brain.Act == KeeperAct.Ward && _brain.Time < KeeperMoves.WardAt ? Mathf.MoveTowards(_spikes, 1f, dt * 5f) : Mathf.MoveTowards(_spikes, 0f, dt * 3.2f);
            _pieces.Present(_brain, dt, _spikes);
            Glow(dt);
            _man.Present(_brain, dt);
            _memory?.Show(_brain, dt);
            _stuck.Present(Lantern, _brain.IsStuck);
            if (_brain.HasBurst)
            {
                foreach (SkinnedMeshRenderer mesh in _meshes.Values)
                {
                    mesh.enabled = false;
                }

                _lanternHalo.enabled = _heartHalo.enabled = false;
            }

            _heartZone.Kind = !_brain.CanBeStruck ? (BodyZoneKind?)null : _brain.IsDark || _brain.Act == KeeperAct.Grasp && _brain.Flames > 0 ? BodyZoneKind.Open : BodyZoneKind.Shielded;
            _heartZone.Wide = _brain.IsDark;
            _lanternZone.Kind = _brain.Act == KeeperAct.Beam || _brain.IsStuck ? BodyZoneKind.Open : (BodyZoneKind?)null;
            _lanternZone.Wide = _brain.Act == KeeperAct.Beam || _brain.IsStuck;
            _crownZone.Kind = _brain.CanBeStruck && !_brain.IsDark ? BodyZoneKind.Shielded : (BodyZoneKind?)null;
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
            Wear("Pole", _brain.Part == KeeperPart.Pole || act == KeeperAct.Break && t < KeeperMoves.BreakChange);
            Wear("Hooks", hooks);
            Wear("Crown", !kind || act == KeeperAct.Unveil && t >= KeeperMoves.CrownShown);

            // Fallen, he is only a man again: until all of it runs back into him.
            bool fallen = act == KeeperAct.FalseEnd && t >= KeeperMoves.GoesDark && t < KeeperMoves.PulledAt;
            Wear("CrownLight", !kind && _brain.Stage == KeeperStage.Fight && !fallen);
            Wear("FightShreds", _brain.Part >= KeeperPart.Crown && !fallen && (act != KeeperAct.Rise || t >= KeeperMoves.RiseShreds));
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
                    TurnOnTheSpot("Turn", KindTurn, 0.15f, dt);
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
                case KeeperAct.Ward:
                    Pose("Ward", KeeperMoves.WardClip(t), 0.06f, dt);
                    break;
                case KeeperAct.Open:
                    Reel(t, dt);
                    break;
                case KeeperAct.Rally:
                    Pose(_brain.FallsDown ? Knee("KneeUp") : Of("Rally"), t, 0.12f, dt);
                    break;
                case KeeperAct.Break:
                    Pose("Part", t, 0.12f, dt);
                    break;
                case KeeperAct.FalseEnd when t < KeeperMoves.PulledAt:
                    Pose("FallDown", t, 0.12f, dt);
                    break;
                case KeeperAct.FalseEnd:
                    // Something tears him up off the floor, by the breast.
                    Pose("Pulled", t - KeeperMoves.PulledAt, 0.08f, dt);
                    break;
                case KeeperAct.Tear when t < KeeperMoves.TearsOut:
                    Pose("Pulled", KeeperMoves.PulledEnds, 0.08f, dt);
                    break;
                case KeeperAct.Tear when t < KeeperMoves.KickEnds:
                    // It stands behind him now, and he before it: a kick, and he flies.
                    Pose("Kick", t - KeeperMoves.KickFrom, 0.2f, dt);
                    break;
                case KeeperAct.Tear:
                    Loop("CrownOpen", 0.35f, dt);
                    break;
                case KeeperAct.Rouse:
                    Pose("Pulled", Mathf.Lerp(KeeperMoves.PulledUpright, KeeperMoves.PulledEnds, Mathf.SmoothStep(0f, 1f, t / KeeperMoves.RouseAt)), 0.3f, dt);
                    break;
                case KeeperAct.Stomp:
                    Pose("Stomp", KeeperMoves.StompClip(t, _brain.StompAt, _brain.StompsTwice), 0.12f, dt);
                    break;
                case KeeperAct.Leap:
                    // The second time it leaps out of the crouch in which it has landed.
                    int leap = _brain.LeapNow;
                    float up = _brain.LeapUp(leap), landed = _brain.LeapLands(0);
                    Pose("Leap", leap > 0 && t < up ? KeeperMoves.LeapAgainClip((t - landed) / (up - landed)) : KeeperMoves.LeapClip(t, up, _brain.LeapLands(leap)), 0.12f, dt);
                    break;
                case KeeperAct.Away:
                    Away(t, dt);
                    break;
                case KeeperAct.Call:
                    if (t < KeeperMoves.BeamStart)
                    {
                        Pose("BeamStart", t, 0.16f, dt);
                    }
                    else
                    {
                        Loop("Beam", 0.12f, dt);
                    }

                    break;
                case KeeperAct.Stamp:
                    Pose("Drop", KeeperMoves.StampClip(t, _config.StuckTime), 0.14f, dt);
                    break;
                case KeeperAct.Palm:
                    Palm(t, dt);
                    break;
                case KeeperAct.Reap:
                    // It whirls the lantern overhead, lets it fly, and turns with it.
                    Pose("Bind", Mathf.Min(t / KeeperMoves.ReapFrom, 1f) * Clip("Bind").length, 0.14f, dt);
                    break;
                case KeeperAct.Spin:
                    Pose("SpinHooks", KeeperMoves.SpinClip(t, _brain.SpinEnds), 0.14f, dt);
                    break;
                case KeeperAct.Mirror:
                    Pose("LightLamp", t, 0.16f, dt);
                    break;
                case KeeperAct.Fall when !_brain.FallsDown && t < KeeperMoves.Trip:
                    Pose("KneeDown", t, 0.08f, dt);
                    break;
                case KeeperAct.Fall:
                    // It never gets up from that knee.
                    Pose("Knee", _clock * 2f % Clip("Knee").length, 0.15f, dt);
                    break;
                case KeeperAct.Both:
                    Pose("Both", KeeperMoves.BothClip(t, _brain.ThrowsAgain), 0.12f, dt);
                    break;
                case KeeperAct.Cast:
                    // The blow from above, and he lets go of the lantern in it.
                    Pose("Drop", KeeperMoves.CastClip(t), 0.12f, dt);
                    break;
                case KeeperAct.Fetch:
                case KeeperAct.Rake:
                    // The same throw with both arms, for one hook or for the chain.
                    Pose("Both", KeeperMoves.ClipTime(_brain.Act, t, 1f), 0.12f, dt);
                    break;
                case KeeperAct.Beam:
                    Loop("Beam", 0.12f, dt);
                    break;
                default:
                    // Up from one knee it takes him a little longer to begin.
                    Pose(_brain.Act.ToString(), KeeperMoves.ClipTime(_brain.Act, t, _config.SwingPace), _brain.Act == KeeperAct.Rise && _brain.FallsDown ? 0.35f : 0.12f, dt);
                    break;
            }
        }

        /// <summary>The clips of the second and third part have its name in front.</summary>
        string Of(string clip) => _brain.Part == KeeperPart.Hooks ? "Hooks" + clip : _brain.Part >= KeeperPart.Crown ? "Crown" + clip : clip;

        /// <summary>Down on one knee: with the hooks in his hands, or without.</summary>
        string Knee(string clip) => _brain.Part == KeeperPart.Hooks ? "Hooks" + clip : clip;

        /// <summary>It kneels, its palm lies on the floor far behind it and crosses to the other side; the way back is the other hand's.</summary>
        void Palm(float t, float dt)
        {
            float crossed = KeeperMoves.PalmFrom + KeeperMoves.PalmTakes;
            bool second = _brain.IsLast && t > crossed;
            _sweeps = _brain.SweepWay > 0f != second ? 1 : 0;
            Pose(_sweeps == 1 ? "SweepL" : "Sweep", second ? t - KeeperMoves.PalmTakes - KeeperMoves.PalmWaits : t, second ? 0.3f : 0.14f, dt);
        }

        /// <summary>Its body turns with the arm that sweeps, so that the palm lies just where the light before it is.</summary>
        void LeanIntoIt(float dt)
        {
            float wanted = 0f;
            bool sweeps = _brain.PalmLight > 0f;
            if (sweeps)
            {
                Vector3 hand = transform.InverseTransformPoint(_hands[_sweeps].position);
                wanted = Mathf.DeltaAngle(_brain.Heading + KeeperMoves.Bearing(hand), _brain.PalmHeading);
            }

            _leans = Mathf.MoveTowards(_leans, wanted, (sweeps ? 320f : 150f) * dt);
            transform.localRotation = Quaternion.Euler(0f, _brain.Heading + _brain.BodyTurn + _leans, 0f);
        }

        /// <summary>It leaps out over the edge, stands there in the deep, and now and then sends the lantern in.</summary>
        void Away(float t, float dt)
        {
            float since = _brain.SinceStrikeIn;
            if (t < KeeperMoves.AwayGoes + 0.6f)
            {
                Pose("Leap", KeeperMoves.LeapClip(t, KeeperMoves.AwayUp, KeeperMoves.AwayGoes), 0.12f, dt);
            }
            else if (since >= 0f)
            {
                Pose("Drop", KeeperMoves.StampClip(since * KeeperMoves.StampAt / KeeperMoves.StrikeInAt, 0f), 0.2f, dt);
            }
            else
            {
                Loop("CrownIdle", 0.3f, dt);
            }
        }

        void Reel(float t, float dt)
        {
            if (_brain.FallsDown)
            {
                // One knee on the floor, a hand on the other one, and he fights for breath: now is the time to strike him.
                if (t < KeeperMoves.Trip)
                {
                    Pose(Knee("KneeDown"), t, 0.05f, dt);
                }
                else
                {
                    Pose(Knee("Knee"), (t - KeeperMoves.Trip) % Clip(Knee("Knee")).length, 0.12f, dt);
                }
            }
            else if (_brain.Opening == KeeperOpening.Both)
            {
                Loop("Strung", 0.16f, dt);
            }
            else if (t < (_brain.Part >= KeeperPart.Crown ? KeeperMoves.CrownReel : KeeperMoves.Reel))
            {
                Pose(Of("Reel"), t, 0.05f, dt);
            }
            else
            {
                Loop(Of("Open"), 0.12f, dt);
            }
        }

        /// <summary>How fast he turns in his turning steps as they are drawn (degrees/s).</summary>
        const float KindTurn = 110f, FightTurn = 130f, HooksTurn = 200f;

        /// <summary>Faster than his feet could hide.</summary>
        bool Turns => Mathf.Abs(_turning) > 35f;

        /// <param name="steps">The two takes' name, without the L or R at its end.</param>
        void TurnOnTheSpot(string steps, float drawnFor, float fade, float dt) =>
            Gait(steps + (_turning < 0f ? "L" : "R"), drawnFor, Mathf.Clamp(Mathf.Abs(_turning), 40f, drawnFor * 1.6f), fade, dt);

        /// <summary>Between two attacks.</summary>
        void Go(float dt)
        {
            // The larger he is, the fewer steps he needs for it.
            Vector2 goes = _brain.Velocity / _brain.Size;
            float ahead = Vector2.Dot(goes, _brain.Forward), aside = Vector2.Dot(goes, _brain.Right), speed = goes.magnitude;
            if (_brain.IsWeary)
            {
                // On his feet again, but bent and out of breath.
                if (speed > 0.12f)
                {
                    Gait("Weary", Weary, Mathf.Max(speed, 0.7f), 0.25f, dt);
                }
                else
                {
                    Loop("WearyStand", 0.25f, dt);
                }
            }
            else if (_brain.Part >= KeeperPart.Crown)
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
                else if (Turns)
                {
                    TurnOnTheSpot("HooksTurn", HooksTurn, 0.12f, dt);
                }
                else
                {
                    Loop("HooksIdle", 0.18f, dt);
                }
            }
            else if (speed < 0.25f)
            {
                if (Turns)
                {
                    TurnOnTheSpot("FightTurn", FightTurn, 0.15f, dt);
                }
                else
                {
                    Loop("FightIdle", 0.2f, dt);
                }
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
            float t = _brain.Time;
            Vector3 middle = transform.parent.position + new Vector3(_brain.Position.x, 0f, _brain.Position.y);

            // As large as all of it the lantern would look higher than they can jump.
            _lamp.localScale = Vector3.one * (_isGreat ? Mathf.Min(1f, GreatLantern / _brain.Size) : 1f);
            switch (act)
            {
                case KeeperAct.Stamp:
                    // It comes down exactly where the rings run out from, and stays there.
                    var stuck = new Vector3(_brain.StuckAt.x, 0.7f, _brain.StuckAt.y);
                    float there = Mathf.Clamp01((t - KeeperMoves.StampAt + 0.14f) / 0.14f), out_ = Mathf.Clamp01((t - KeeperMoves.StampAt - _config.StuckTime) / 0.5f);
                    _lamp.position = Vector3.Lerp(_lamp.position, transform.parent.position + stuck, there * there * (1f - out_));
                    return;
                case KeeperAct.Palm:
                    // In the hand that doesn't sweep.
                    _lamp.position = _hands[1 - _sweeps].position + Vector3.down * (0.35f * _brain.Size);
                    return;
                case KeeperAct.Away when _brain.SinceStrikeIn >= 0f:
                    // Out over them, still for a moment, down, and home again.
                    float since = _brain.SinceStrikeIn, goes = Mathf.SmoothStep(0f, 1f, since / 0.5f), home = Mathf.SmoothStep(0f, 1f, (since - KeeperMoves.StrikeInAt - 0.3f) / (KeeperMoves.StrikeInOut - 0.35f));
                    float falls = Mathf.Clamp01((since - KeeperMoves.StrikeInAt + 0.18f) / 0.18f);
                    Vector3 over = transform.parent.position + new Vector3(_brain.ShadowAt.x, Mathf.Lerp(8f, 0.7f, falls * falls), _brain.ShadowAt.y);
                    _lamp.position = Vector3.Lerp(_lamp.position, over, goes * (1f - home));
                    return;
                case KeeperAct.Open when _isGreat:
                    StandsBeside(Mathf.Clamp01(t / 0.3f));
                    return;
                case KeeperAct.Rally when _isGreat:
                    StandsBeside(1f - Mathf.Clamp01((t - 0.4f) / 0.25f));
                    return;
                case KeeperAct.Fall:
                    StandsBeside(_brain.FallsDown ? 1f : Mathf.Clamp01(t / 0.3f));
                    return;
                case KeeperAct.Reap:
                    Vector3 way = Quaternion.Euler(0f, _brain.ReapHeading, 0f) * Vector3.forward;
                    _lamp.position = Vector3.Lerp(_lamp.position, middle + way * (_brain.ReapWide(t) * 0.96f) + Vector3.up * 0.6f, _brain.ReapOut);
                    return;
                case KeeperAct.Cast:
                    _lampHung = _lamp.position;
                    _lamp.position = Thrown(t, middle);
                    return;
                case KeeperAct.Flail:
                    // As he hangs in the air it would pass over their heads: it hangs so much lower on its chain while he swings it.
                    _lamp.position += Vector3.down * (FlailHangs * Mathf.SmoothStep(0f, 1f, t / 0.5f) * (1f - Mathf.SmoothStep(0f, 1f, (t - KeeperMoves.Flail[KeeperMoves.Flail.Length - 1] - 0.15f) / 0.4f)));
                    return;
            }

            if (!KeeperMoves.IsSwing(act))
            {
                return;
            }

            float frame = KeeperMoves.ClipTime(act, _brain.Time, _config.SwingPace) * 30f, behind = KeeperMoves.LanternFrame(act, _brain.Time, _config.SwingPace, _config.LanternBehind);
            _lamp.position += transform.TransformVector(KeeperMoves.Lantern(act, behind) - KeeperMoves.Lantern(act, frame));
        }

        /// <summary>So much lower than drawn the lantern hangs in the third part (m).</summary>
        const float FlailHangs = 0.8f;

        /// <summary>He whirls it over his head, faster and faster, lets it go, it lies there, and he drags it home.</summary>
        Vector3 Thrown(float t, Vector3 middle)
        {
            const float whirls = 0.3f, wide = 1.25f, high = 2.75f, lies = 0.42f, backTakes = 0.25f;
            float turned = Mathf.Clamp01((t - whirls) / (KeeperMoves.CastLeaves - whirls));

            // It leaves on his left, going forward.
            Vector3 over = middle + Vector3.up * high + Quaternion.Euler(0f, _brain.Heading - 90f - 620f * (1f - turned * turned), 0f) * Vector3.forward * wide;
            if (t < KeeperMoves.CastLeaves)
            {
                return Vector3.Lerp(_lampHung, over, Mathf.SmoothStep(0f, 1f, (t - 0.15f) / 0.35f));
            }

            float since = t - KeeperMoves.CastLands, home = KeeperMoves.CastHome - KeeperMoves.CastLands, floor = transform.parent.position.y;
            Vector3 lands = transform.parent.position + Place(_brain.CastTo, lies), hand = since < 0f ? over : middle + Quaternion.Euler(0f, _brain.Heading, 0f) * Vector3.forward * 1.1f + Vector3.up;
            Vector3 at = KeeperMoves.ThrownAt(hand, lands, since, KeeperMoves.CastLands - KeeperMoves.CastLeaves, KeeperMoves.CastHauls - KeeperMoves.CastLands, home, floor + lies);
            return Vector3.Lerp(at, _lampHung, Mathf.SmoothStep(0f, 1f, (since - home) / backTakes));
        }

        static Vector3 Place(Vector2 at, float high) => new Vector3(at.x, high, at.y);

        /// <summary>It has set the lantern down beside its knee. That one is smaller than all of it, so it needs its own height.</summary>
        void StandsBeside(float share)
        {
            Vector3 at = _lamp.position;
            _lamp.position = new Vector3(at.x, Mathf.Lerp(at.y, transform.parent.position.y + LanternStands * _brain.Size * _lamp.localScale.y, share), at.z);
        }

        // ---- Hooks ----------------------------------------------------------------------------------------------------------

        /// <summary>A hook that lies on the floor lies so high (m).</summary>
        const float Lies = 0.12f;

        /// <summary>What isn't thrown any more, wherever it is, is back in his hand in so long (s).</summary>
        const float ComesHome = 0.28f;

        /// <summary>They fly out of his hands on their chains in a low bow, and come back dragging over the floor unless they are held.</summary>
        void ThrowHooks(float dt, IReadOnlyList<PlayerController> players)
        {
            float floor = transform.parent.position.y, spins = _brain.Act == KeeperAct.Spin ? _brain.SpinOut : 0f;
            for (int i = 0; i < 2; i++)
            {
                _chains[i].Thick = _brain.Size;
                if (spins > 0.01f)
                {
                    // Both fly round him at the end of their chains, side by side, as far as they reach.
                    Vector3 way = Quaternion.Euler(0f, _brain.SpinHeading + (i == 0 ? 7f : -7f), 0f) * Vector3.forward;
                    Hang(i, Vector3.Lerp(_rest[i], transform.position + way * (_config.Spin.Reach * _brain.Size * 0.95f) + Vector3.up * 0.7f, spins), 1.06f, floor, 0.55f);
                    _away[i] = 0f;
                    continue;
                }

                if (IsThrown(i, dt, floor, out Vector3 at, out float longer))
                {
                    _away[i] = 1f;
                    _hookOut[i] = at;
                    Hang(i, at, longer, floor, longer <= 1f ? 0.7f : 0.35f);
                    continue;
                }

                _away[i] = Mathf.MoveTowards(_away[i], 0f, dt / ComesHome);
                if (_away[i] <= 0f)
                {
                    _hooks[i].SetPositionAndRotation(_rest[i], _restTurn[i]);
                    _chains[i].Hide();
                    continue;
                }

                Hang(i, Vector3.Lerp(_rest[i], _hookOut[i], _away[i] * _away[i]), 1.1f, floor, 0.3f);
            }

            BetweenHands(floor, players);
        }

        /// <summary>Where the hook of this hand is while it is out there. False: it is in his hand, or on its way there.</summary>
        /// <param name="longer">How long its chain is, against the way to it: 1 and it is tight.</param>
        bool IsThrown(int i, float dt, float floor, out Vector3 at, out float longer)
        {
            KeeperAct act = _brain.Act;
            float t = _brain.Time;
            Vector3 hall = transform.parent.position;
            (at, longer) = (_rest[i], 1.04f);
            if (act == KeeperAct.Rake)
            {
                if (t < KeeperMoves.RakeLands - KeeperMoves.RakeFlies || t > KeeperMoves.RakeEnds)
                {
                    return false;
                }

                float comes = KeeperMoves.RakeHome(t);
                at = t < KeeperMoves.RakeLands ? KeeperMoves.ThrownAt(_rest[i], hall + Place(_brain.RakeTo(i), Lies), t - KeeperMoves.RakeLands, KeeperMoves.RakeFlies, 1f, 2f, floor + Lies)
                    : hall + Place(_brain.RakeAt(i), Mathf.Lerp(Lies, 0.8f, Mathf.SmoothStep(0f, 1f, (comes - 0.88f) / 0.12f)));
                longer = comes > 0f ? 1f : 1.04f;
                return true;
            }

            KeeperBrain.Hook hook = _brain.HookAt(i);
            bool throws = act == KeeperAct.Both || act == KeeperAct.Fetch, lies = act == KeeperAct.Open && (_brain.Opening == KeeperOpening.Both || _brain.Opening == KeeperOpening.One);
            _aside[i] = hook.Parried && (throws || lies) ? _aside[i] + dt : 0f;
            if (hook.Id < 0 || !throws && !(lies && hook.Parried))
            {
                return false;
            }

            float since = t - hook.LandsAt, flies = act == KeeperAct.Fetch ? KeeperMoves.FetchFlies : KeeperMoves.HookFlies;
            Vector3 aim = Place(hook.Aim, 0f), way = (aim - Place(_brain.Position, 0f)).normalized, lands = hall + aim + Vector3.up - way * 0.25f;
            if (hook.Parried)
            {
                // Struck aside: it jumps off the blade, falls on the floor beside them, and its chain with it.
                const float jumps = 0.14f;
                float share = Mathf.Clamp01(_aside[i] / jumps);
                Vector3 beside = hall + aim + new Vector3(way.z, 0f, -way.x) * (i == 0 ? 0.75f : -0.75f) + Vector3.up * Lies;
                bool again = throws && _brain.HandThrowsAgain(i) && since > jumps;
                at = again ? KeeperMoves.ThrownAt(_rest[i], beside, since, flies, jumps, KeeperMoves.BothBack, floor + Lies) : Vector3.Lerp(lands, beside, share) + Vector3.up * (1.6f * share * (1f - share));
                // With both of them out there he hangs between his own chains.
                longer = lies && _brain.Opening == KeeperOpening.Both && _aside[i] > 0.45f ? 1f : 1.12f;
                return true;
            }

            if (since < -flies)
            {
                return false;
            }

            if (hook.Caught && !_brain.HandThrowsAgain(i))
            {
                // It has them, and he hauls.
                (at, longer) = (lands, 1f);
                return true;
            }

            float home = _brain.HandThrowsAgain(i) ? KeeperMoves.BothBack : KeeperMoves.BothHome - KeeperMoves.BothLands;
            if (since >= home)
            {
                _away[i] = 0f;
                return false;
            }

            // Nobody there: it falls on the floor.
            lands.y = Mathf.Lerp(lands.y, floor + Lies, Mathf.Clamp01(since / KeeperMoves.HookHolds));
            at = KeeperMoves.ThrownAt(_rest[i], lands, since, flies, KeeperMoves.HookHolds, home, floor + Lies);
            longer = since < 0f ? 1.02f : 1.1f;
            return true;
        }

        /// <summary>The hook is there, its point away from his hand, and the chain runs to it.</summary>
        void Hang(int i, Vector3 at, float longer, float floor, float light)
        {
            Vector3 hand = _hands[i].position, rests = _rest[i] - hand, goes = at - hand;
            _hooks[i].SetPositionAndRotation(at, rests.sqrMagnitude > 1e-4f && goes.sqrMagnitude > 1e-4f ? Quaternion.FromToRotation(rests, goes) * _restTurn[i] : _restTurn[i]);
            _chains[i].Show(hand, at, goes.magnitude * longer, floor, light);
        }

        /// <summary>His one chain: from hand to hand, in loops round his feet, or whirled over his head.</summary>
        void BetweenHands(float floor, IReadOnlyList<PlayerController> players)
        {
            _between.Thick = _isGreat ? GreatLantern : _brain.Size;
            if (_brain.Act == KeeperAct.Cast && _brain.Time > 0.35f && _brain.Time < KeeperMoves.CastHome + 0.25f)
            {
                // From the top of the pole to the lantern he has thrown.
                bool drags = _brain.Time >= KeeperMoves.CastHauls || _brain.Time < KeeperMoves.CastLands;
                Vector3 ring = _lamp.position + Vector3.up * 0.2f;
                _between.Show(_lampHung, ring, (ring - _lampHung).magnitude * (drags ? 1f : 1.08f), floor, drags ? 0.6f : 0.3f);
                return;
            }

            if (_isGreat)
            {
                // The great lantern on its long chain.
                bool flies = _brain.Act == KeeperAct.Stamp || _brain.Act == KeeperAct.Reap || _brain.SinceStrikeIn >= 0f;
                if (flies && !_brain.HasBurst)
                {
                    float taut = (_lamp.position - RightHand).magnitude;
                    _between.Show(RightHand, _lamp.position, taut * (_brain.IsStuck ? 1.12f : 1f), floor, 0.6f);
                }
                else
                {
                    _between.Hide();
                }

                return;
            }

            if (!_meshes["Hooks"].enabled)
            {
                _between.Hide();
                return;
            }

            float t = _brain.Time;
            Vector3 middle = transform.position;
            switch (_brain.Act)
            {
                case KeeperAct.Rake when t > KeeperMoves.RakeLands - KeeperMoves.RakeFlies && t < KeeperMoves.RakeEnds:
                    // From hook to hook, over all that floor: it lies there, and then it comes, tight and bright.
                    bool hauls = t >= KeeperMoves.RakeFrom;
                    float apart = (_hooks[0].position - _hooks[1].position).magnitude;
                    _between.Show(_hooks[0].position, _hooks[1].position, hauls ? apart : Mathf.Max(1.9f * _brain.Size, apart * 1.05f), floor, hauls ? 0.95f : 0.35f + 0.4f * Mathf.Clamp01((t - KeeperMoves.RakeFrom + 0.4f) / 0.4f));
                    break;
                case KeeperAct.Snatch when t < KeeperMoves.SnatchTo + 0.25f:
                    // It lies there in a wide loop, he takes it in both hands, and it whips up off the floor.
                    float comes = Mathf.SmoothStep(0f, 1f, t / 0.4f), whips = Mathf.Clamp01((t - KeeperMoves.SnatchFrom + 0.06f) / 0.1f), done = Mathf.Clamp01((t - KeeperMoves.SnatchTo) / 0.25f);
                    float reach = _config.Snatch.Reach * _brain.Size, radius = Mathf.Lerp(Mathf.Lerp(0.5f, reach * 0.9f, comes), reach, whips) * (1f - 0.7f * done);
                    _between.Loop(middle + Vector3.up * (0.05f + 0.22f * whips), radius, _brain.Heading + 90f + 180f * comes + 360f * whips, 0.96f, Vector3.zero, 0.25f + 0.75f * whips, _hands[0].position, _hands[1].position);
                    break;
                case KeeperAct.Bind when t < KeeperMoves.BindAt:
                    // Faster and faster.
                    float share = Mathf.Clamp01((t - 0.25f) / 0.4f), turns = 540f * t * (0.6f + 0.9f * t);
                    Vector3 over = middle + Vector3.up * (2.55f * _brain.Size), tilts = new Vector3(9f * Mathf.Sin(t * 9f), 0f, 9f * Mathf.Cos(t * 9f));
                    float around = Mathf.Lerp(0.3f, 1.5f, share) * _brain.Size, flies = Mathf.Clamp01((t - KeeperMoves.BindAt + LoopFlies) / LoopFlies);
                    if (flies > 0f)
                    {
                        // He lets it go, and the loop comes down round them.
                        (Vector3 between, float wide) = Among(players, over);
                        (over, around, tilts) = (Vector3.Lerp(over, between, flies), Mathf.Lerp(around, wide, flies), tilts * (1f - flies));
                    }

                    _between.Loop(over, around, turns, Mathf.Lerp(0.62f, 0.95f, flies), tilts, 0.2f + 0.6f * share, flies > 0f ? (Vector3?)null : _hands[0].position);
                    break;
                case KeeperAct.Bind:
                    _between.Hide();
                    break;
                case KeeperAct.Both:
                case KeeperAct.Fetch:
                case KeeperAct.Open when _away[0] > 0f || _away[1] > 0f:
                    _between.Hide();
                    break;
                default:
                    if (_brain.IsTied)
                    {
                        _between.Hide();
                        break;
                    }

                    _between.Show(_hands[0].position, _hands[1].position, 1.9f * _brain.Size, floor, 0.08f);
                    break;
            }
        }

        /// <summary>The loop he has whirled is so long on its way to them (s).</summary>
        const float LoopFlies = 0.22f;

        /// <summary>The place between all who stand, at the height of their breast, and how far round it they are.</summary>
        static (Vector3 Middle, float Wide) Among(IReadOnlyList<PlayerController> players, Vector3 otherwise)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (PlayerController player in players)
            {
                sum += player.IsDead ? Vector3.zero : player.transform.position;
                count += player.IsDead ? 0 : 1;
            }

            if (count == 0)
            {
                return (otherwise, 1f);
            }

            Vector3 middle = sum / count;
            float wide = 0.7f;
            foreach (PlayerController player in players)
            {
                wide = player.IsDead ? wide : Mathf.Max(wide, (player.transform.position - middle).magnitude);
            }

            return (middle + Vector3.up * 0.95f, wide);
        }

        // ---- Light ----------------------------------------------------------------------------------------------------------

        void Glow(float dt)
        {
            // One sign for one rule: while his own light burns he is shut, while it is out his heart burns warm and wide, and he is open.
            bool open = _brain.IsDark, warm = !_brain.Unveiled;
            float beats = open ? 0.75f + 0.25f * Mathf.Sin(_clock * Mathf.PI * 2f * 2.4f) : 1f;
            float heart = open ? 3.2f * beats : _brain.Stage == KeeperStage.Fight ? 0.7f : 2.2f;
            float beat = HeartBeat;
            bool dies = _brain.Act == KeeperAct.FalseEnd && _brain.Time > LanternDies && _brain.Time < KeeperMoves.PulledAt;
            _out = Mathf.MoveTowards(_out, dies ? 1f : 0f, dt * 1.6f);
            heart = Mathf.Lerp(heart, 0.04f, _out) + 6f * beat;
            _glows = Mathf.MoveTowards(_glows, open ? 1f : 0f, dt * 8f);
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 5f);
            Strength("FightLight", "LK_heart", heart);

            _shut = Mathf.MoveTowards(_shut, _brain.LanternShut, dt * 5f);
            bool high = _brain.Act == KeeperAct.Beam || _brain.Act == KeeperAct.Call;
            float shines = high || _brain.Act == KeeperAct.BeamStart || _brain.IsStuck ? 3.6f : 2.4f + 0.35f * _brain.Cracks;
            float dark = Mathf.Max(_shut, _glows, _out);
            // While he holds a blow back the lantern burns up.
            shines = shines * (1f - 0.94f * dark) + _flash * (1f - _glows) + (_brain.IsHolding ? 2f + 0.8f * Mathf.Sin(_clock * 45f) : 0f);
            foreach (string glass in new[] { "LK_lamp", "LK_ghost", "LK_flame" })
            {
                Strength("Lantern", glass, shines);
            }

            Color light = warm ? KeeperLight.Warm : KeeperLight.Violet, pale = warm ? KeeperLight.WarmPale : KeeperLight.Pale;
            float around = (high ? 1.5f : 0.62f + 0.12f * _brain.Cracks) * (1f - dark) + _flash * 0.8f * (1f - _glows);
            KeeperLight.FaceCamera(_lanternHalo.transform, Lantern, (high || _brain.IsHolding ? 3.4f : 1.5f) * Mathf.Min(_brain.Size, 2.4f));
            KeeperLight.Shine(_lanternHalo, _block, light, pale, around);
            // Small enough to see him kneel and breathe behind it; only the beat that pulls him up fills the hall.
            KeeperLight.FaceCamera(_heartHalo.transform, Heart, Mathf.Lerp(1.5f, 3.6f, Mathf.Max(0.2f * _glows, beat)) * Mathf.Min(_brain.Size, 2.2f), 0.5f * _brain.Size);
            KeeperLight.Shine(_heartHalo, _block, Color.Lerp(KeeperLight.Violet, KeeperLight.Warm, _glows), Color.Lerp(KeeperLight.Pale, KeeperLight.WarmPale, _glows),
                _glows * 0.6f * beats + _brain.Pulling * 0.4f + beat * 1.7f);
            _flames.Show(FlamesAt(_brain.Act), _brain.Flames, _brain.FlamesLit, _brain.Act == KeeperAct.Stamp ? 1.35f : (_brain.Act == KeeperAct.Grasp ? 1f : 0.85f) * _brain.Size, 0.6f * Mathf.Min(_brain.Size, 1.4f), _brain.Flames > 0 || open, dt);
        }

        /// <summary>After he has fallen his lantern burns on for so long, and gutters (s).</summary>
        const float LanternDies = 0.9f;

        /// <summary>He lies there dead, and something in him beats, twice (0 to 1).</summary>
        float HeartBeat
        {
            get
            {
                float first = _brain.Time - KeeperMoves.HeartAt, again = first - KeeperMoves.HeartAgain, since = again >= 0f ? again : first;
                return _brain.Act != KeeperAct.FalseEnd || since < 0f || _brain.Time >= KeeperMoves.PulledAt ? 0f : Mathf.Clamp01(since / 0.06f) * Mathf.Exp(-4.5f * since);
            }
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

        // A parry that only stops a blow throws him back by so much (degrees), and that is gone again after so long (s).
        const float JoltTime = 0.3f, JoltBack = 7f, JoltAside = 12f;
        float _jolt;

        /// <summary>His blow has bounced off a blade: one sees it go through him, and he goes on.</summary>
        public void Jolt() => _jolt = 1f;

        /// <summary>A gold glint on what comes, just before it can be parried; the other sign on what can't be, never both for one blow.</summary>
        public void Cue(IReadOnlyList<BossTarget> targets)
        {
            KeeperAct act = _brain.Act;
            float falls = 0f;
            foreach (BossTarget target in targets)
            {
                float time = target.Alive ? _brain.TimeToHeavy(target.Id, new Vector2(target.Position.x, target.Position.z)) : -1f;
                falls = time > 0f && (falls <= 0f || time < falls) ? time : falls;
            }

            ParryCue.ShowHeavy(_heavy, HeavyAt(act), Real(falls));
            if (_brain.Self != null)
            {
                _self.Cue(_brain.Self, Real(SelfLeft(targets, false)), Real(SelfLeft(targets, true)));
            }

            if (act == KeeperAct.Mirror)
            {
                // Those are on the blades of their own echoes.
                return;
            }

            _glints[2].Hide();
            _glints[3].Hide();
            if (act == KeeperAct.Both || act == KeeperAct.Fetch)
            {
                // Both hooks, for both of them; or the one that is thrown.
                for (int i = 0; i < 2; i++)
                {
                    KeeperBrain.Hook flies = _brain.HookAt(i);
                    ParryCue.Show(_glints[i], Hook(i), flies.Id >= 0 ? Real((flies.LandsAt - _brain.Time) / _brain.Pace) : 0f, from: _hands[i].position);
                }

                return;
            }

            float soonest = 0f;
            foreach (BossTarget target in targets)
            {
                float time = target.Alive ? _brain.OwnBlow(target.Id, new Vector2(target.Position.x, target.Position.z)) : -1f;
                if (time > 0f && (soonest <= 0f || time < soonest))
                {
                    soonest = time;
                }
            }

            bool dance = act == KeeperAct.Dance, last = dance && _brain.Time > KeeperMoves.Dance[1].x, left = dance && _brain.Time > KeeperMoves.Dance[0].x;
            int hook = left && !last ? 1 : 0;
            Vector3 tip = act == KeeperAct.Prod ? transform.position + transform.forward * 1.1f + Vector3.up * 0.8f : dance ? Hook(hook) : Lantern;
            ParryCue.Show(_glints[0], tip, Real(soonest), from: dance ? _hands[hook].position : RightHand);
            ParryCue.Show(_glints[1], Hook(1), last ? Real(soonest) : 0f, from: LeftHand);
        }

        /// <summary>Until the blow of the echo of himself reaches one of them (s), or 0.</summary>
        float SelfLeft(IReadOnlyList<BossTarget> targets, bool heavy)
        {
            float soonest = 0f;
            foreach (BossTarget target in targets)
            {
                float time = target.Alive ? _brain.TimeToSelf(target.Id, new Vector2(target.Position.x, target.Position.z), heavy) : -1f;
                soonest = time > 0f && (soonest <= 0f || time < soonest) ? time : soonest;
            }

            return soonest;
        }

        /// <summary>What comes down on them: his foot, his hand, the lantern, or he himself out of the air. Never a spot on the floor.</summary>
        Vector3 HeavyAt(KeeperAct act)
        {
            float size = _brain.Size;
            switch (act)
            {
                case KeeperAct.Stomp:
                    return transform.position + transform.forward * (0.4f * size) + transform.right * (0.12f * size) + Vector3.up * (0.6f * size);
                case KeeperAct.Leap:
                    // As high as they still see it, and down with it.
                    return new Vector3(transform.position.x, transform.parent.position.y + Mathf.Min(_brain.Lift, 7f) + 1f, transform.position.z);
                case KeeperAct.Away:
                    return transform.parent.position + new Vector3(_brain.ShadowAt.x, 1f + 6f * Mathf.Clamp01(1f - _brain.SinceStrikeIn / KeeperMoves.StrikeInAt), _brain.ShadowAt.y);
                case KeeperAct.Palm:
                    return _hands[_sweeps].position;
                case KeeperAct.Grasp:
                    return (_hands[0].position + _hands[1].position) * 0.5f;
                case KeeperAct.Ward:
                    return Head;
                case KeeperAct.Spin:
                    return Hook(0);
                case KeeperAct.Rake:
                    return (Hook(0) + Hook(1)) * 0.5f + Vector3.up * 0.35f;
                default:
                    return Lantern;
            }
        }

        /// <summary>His time may run faster than theirs; the sign is for them.</summary>
        float Real(float time) => time > 0f ? BossNumbers.RealTime(time, _brain.Tell) : 0f;

        /// <summary>The same on the blade of a player's own echo.</summary>
        public void Glint(int player, Vector3 tip, float left) => ParryCue.Show(_glints[player % _glints.Length], tip, Real(left));

        public void HideCue()
        {
            _heavy.Hide();
            foreach (StarFlash glint in _glints)
            {
                glint.Hide();
            }
        }

        /// <summary>He laid it down there before the party left the game.</summary>
        public void LeaveHat(Vector3 at, float heading)
        {
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, heading, 0f));
            transform.localScale = Vector3.one;
            Pose("Entrance", KeeperMoves.HatDown, 0f, 0f);
            LeaveHat();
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
