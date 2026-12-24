using System.Collections.Generic;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Bosses
{
    /// <summary>
    /// The Lantern Keeper final boss in the Old Capital's grand hall: runs <see cref="LanternKeeperBrain"/>,
    /// poses the sculpted Blender rig from <c>LanternKeeper_Animations.fbx</c>, switches between his kind,
    /// pole-fighter, abyssal-crown, and kneeling looks, renders Phase 2 twin lantern waves and echo afterimages,
    /// and triggers <see cref="BossVictoryOverlay"/> ("DEFEATED") upon defeat.
    /// </summary>
    public sealed class LanternKeeper : MonoBehaviour, IHittable
    {
        [SerializeField] LanternKeeperConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;

        [Header("Hall")]
        [SerializeField] Vector2 _middle = new Vector2(0f, 198f);
        [SerializeField] float _radius = 17.5f;

        [Header("Model")]
        [SerializeField] Animator _animator;
        [SerializeField] AnimationClip[] _clips = new AnimationClip[0];
        [SerializeField] Transform _lanternBone;
        [SerializeField] Transform _heartBone;

        [Header("Effects & UI")]
        [SerializeField] Material _debrisMaterial;
        [SerializeField] Material _glintMaterial;
        [SerializeField] BossBar _bar;

        static readonly Color Violet = new Color(0.68f, 0.42f, 1f);
        static readonly Color Gold = new Color(1f, 0.84f, 0.4f);
        static readonly Color Pale = new Color(0.95f, 0.92f, 1f);

        static readonly HashSet<string> KindLook = new HashSet<string>
        {
            "LK_Body", "LK_KindFace", "LK_KindCloak", "LK_KindHat", "LK_KindLight", "LK_Pole", "LK_Lantern"
        };

        static readonly HashSet<string> PoleLook = new HashSet<string>
        {
            "LK_Body", "LK_FightFace", "LK_FightCloak", "LK_FightLight", "LK_Pole", "LK_Lantern", "LK_Crown", "LK_CrownLight"
        };

        static readonly HashSet<string> CrownLook = new HashSet<string>
        {
            "LK_Body", "LK_FightFace", "LK_FightCloak", "LK_FightLight", "LK_Lantern", "LK_Crown", "LK_CrownLight", "LK_FightShreds"
        };

        static readonly HashSet<string> DefeatedLook = new HashSet<string>
        {
            "LK_Body", "LK_FightFace", "LK_FightCloak", "LK_KindLight", "LK_Lantern", "LK_Crown"
        };

        readonly List<BossTarget> _targets = new List<BossTarget>();
        readonly Dictionary<string, AnimationClip> _byName = new Dictionary<string, AnimationClip>();
        readonly List<GameObject> _waveVisuals = new List<GameObject>();
        readonly List<GameObject> _echoVisuals = new List<GameObject>();
        readonly List<GameObject> _echoRings = new List<GameObject>();
        Renderer[] _modelRenderers = new Renderer[0];

        LanternKeeperBrain _brain;
        Health _health;
        ClipPoser _poser;
        HitReel _reel;
        StarFlash _glint;
        BossBodyMarks _marks;
        Material _waveMaterial;
        Material _echoMaterial;
        Material _telegraphGoldMat;
        Material _telegraphVioletMat;
        Transform _slamTelegraph;
        Transform _waveLeftTelegraph;
        Transform _waveRightTelegraph;
        float _floor;
        int _appliedLook = -1;
        bool _victoryTriggered;

        public LanternKeeperBrain Brain => _brain;
        public LanternKeeperConfig Config => _config;
        public Health Health => _health;
        public Vector3 Middle => new Vector3(_middle.x, _floor, _middle.y);
        public float Radius => _radius;
        public bool IsDefeated => _brain != null && _brain.IsDefeated;
        public int HitsDealt { get; private set; }

        void Awake()
        {
            _floor = transform.position.y;
            _brain = new LanternKeeperBrain(_config, _middle, _radius);
            _health = new Health(_config.MaxHealth);
            foreach (AnimationClip clip in _clips)
            {
                if (clip != null)
                {
                    _byName[clip.name.Substring(clip.name.LastIndexOf('|') + 1)] = clip;
                }
            }

            if (_animator != null)
            {
                _poser = new ClipPoser(_animator, "Lantern Keeper");
                _reel = new HitReel(_animator.gameObject, white: 0.45f);
                _modelRenderers = _animator.GetComponentsInChildren<Renderer>(true);
            }

            if (_glintMaterial != null)
            {
                _glint = StarFlash.Create(transform.parent, _glintMaterial, StarHue.Gold);
            }

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (unlit != null)
            {
                _waveMaterial = new Material(unlit) { name = "LK_WaveMat", color = new Color(0.84f, 0.56f, 1f, 0.85f), hideFlags = HideFlags.DontSave };
                _echoMaterial = new Material(unlit) { name = "LK_EchoMat", color = new Color(0.56f, 0.34f, 0.96f, 0.72f), hideFlags = HideFlags.DontSave };
                _telegraphGoldMat = new Material(unlit) { name = "LK_TeleGold", color = new Color(1f, 0.82f, 0.34f, 0.75f), hideFlags = HideFlags.DontSave };
                _telegraphVioletMat = new Material(unlit) { name = "LK_TeleViolet", color = new Color(0.76f, 0.44f, 1f, 0.75f), hideFlags = HideFlags.DontSave };
            }

            _slamTelegraph = CreateTelegraphPrimitive("LanternSlamTelegraph", PrimitiveType.Cylinder, _telegraphGoldMat);
            _waveLeftTelegraph = CreateTelegraphPrimitive("LanternWaveLeftTelegraph", PrimitiveType.Cube, _telegraphVioletMat);
            _waveRightTelegraph = CreateTelegraphPrimitive("LanternWaveRightTelegraph", PrimitiveType.Cube, _telegraphVioletMat);
            HideTelegraphs();

            if (_bar != null)
            {
                _bar.Hide();
            }

            ApplyLook(0);
            Present(0f);
        }

        void OnDestroy()
        {
            _poser?.Destroy();
            ClearPool(_waveVisuals);
            ClearPool(_echoVisuals);
            ClearPool(_echoRings);
            DestroySafe(_slamTelegraph != null ? _slamTelegraph.gameObject : null);
            DestroySafe(_waveLeftTelegraph != null ? _waveLeftTelegraph.gameObject : null);
            DestroySafe(_waveRightTelegraph != null ? _waveRightTelegraph.gameObject : null);
            DestroySafe(_waveMaterial);
            DestroySafe(_echoMaterial);
            DestroySafe(_telegraphGoldMat);
            DestroySafe(_telegraphVioletMat);
        }

        public void Begin()
        {
            int partners = _joinManager != null ? Mathf.Max(0, _joinManager.Players.Count - 1) : 0;
            _health = new Health(_config.MaxHealth + _config.PartnerHealth * partners);
            _victoryTriggered = false;
            _brain.Begin(partners + 1);
            if (_bar != null)
            {
                _bar.Show(_health.Fraction);
            }

            SoundPlayer.PlayCue(lib => lib.Refuge, volume: 0.85f, pitchJitter: 0f, cooldown: 0.1f, worldPos: transform.position);
        }

        public void ResetFight()
        {
            _brain.Reset();
            _health.Restore();
            _reel?.Clear();
            _victoryTriggered = false;
            ClearPool(_waveVisuals);
            ClearPool(_echoVisuals);
            ClearPool(_echoRings);
            HideTelegraphs();
            if (_bar != null)
            {
                _bar.Hide();
            }

            ApplyLook(0);
            Present(0f);
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            if (_brain == null || !_brain.IsFighting)
            {
                return false;
            }

            float share = _brain.DamageShare();
            Vector3 at = _heartBone != null ? _heartBone.position : transform.position + Vector3.up * 1.25f;
            if (share <= 0f)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.7f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
                return false;
            }

            float damage = hit.Damage * share;
            float before = _health.Current;
            bool killed = _health.Damage(damage);
            StageStats.Current?.RecordDamageDone(hit.AttackerIndex, before - _health.Current, killed);
            SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.92f, pitchJitter: 0.04f, cooldown: 0.04f, worldPos: at);
            _reel?.Hit(hit.HitStop);
            FloatingText.Spawn(at + Vector3.up * 1.05f, Mathf.RoundToInt(damage).ToString(), hit.DisplayColor);
            if (_debrisMaterial != null)
            {
                ShardBurst.Spawn(_debrisMaterial, at - hit.Direction * 0.35f, -hit.Direction + Vector3.up * 0.6f, Pale, _brain.Stage == 2 ? Violet : Gold, hit.IsHeavy ? 14 : 7, 5.2f, 0.15f);
            }

            _brain.NotifyHealth(_health.Fraction);
            if (_bar != null && !_brain.IsDefeated)
            {
                _bar.Show(_health.Fraction);
            }

            if (_brain.IsDefeated)
            {
                HandleDefeat();
            }

            return false;
        }

        void HandleDefeat()
        {
            if (_victoryTriggered)
            {
                return;
            }

            _victoryTriggered = true;
            if (_bar != null)
            {
                _bar.Hide();
            }

            ClearPool(_waveVisuals);
            ClearPool(_echoVisuals);
            ClearPool(_echoRings);
            HideTelegraphs();
            ApplyLook(3);
            CameraShake.Add(1.0f);
            SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.98f, pitchJitter: 0.02f, cooldown: 0.05f, worldPos: transform.position);
            if (_debrisMaterial != null)
            {
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 1.5f, Vector3.up, Gold, Violet, 52, 8.2f, 0.24f);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 2.2f, Vector3.up, Pale, Gold, 32, 6.8f, 0.18f);
            }

            if (_glintMaterial != null)
            {
                StarFlash.Spawn(_glintMaterial, transform.position + Vector3.up * 1.7f, 2.2f, 0.45f, StarHue.Gold);
            }

            BossVictoryOverlay.Trigger("THE LANTERN KEEPER", gameObject);
        }

        void Update()
        {
            if (GamePause.IsPaused || _brain == null)
            {
                return;
            }

            IReadOnlyList<PlayerController> players = _joinManager != null ? _joinManager.Players : System.Array.Empty<PlayerController>();
            PartyFight.Collect(players, _targets);
            float dt = _reel != null ? _reel.Tick(Time.deltaTime) : Time.deltaTime;
            foreach (LanternKeeperHit hit in _brain.Tick(dt, _targets))
            {
                if (hit.Id >= 0 && hit.Id < players.Count && players[hit.Id] != null && !players[hit.Id].IsDead)
                {
                    DeliverHit(players[hit.Id], hit);
                }
            }

            foreach (LanternKeeperEvent one in _brain.Events)
            {
                HandleEvent(one);
            }

            SyncVisualPools();
            Present(dt);
            KeepClear(players);
        }

        void DeliverHit(PlayerController player, in LanternKeeperHit hit)
        {
            float scale = _brain.Together ? 1f : _config.AloneDamage;
            Vector3 push = new Vector3(hit.Push.x, 0f, hit.Push.y);
            bool parryable = hit.Blow == LanternKeeperBlow.Sweep || hit.Blow == LanternKeeperBlow.Thrust || hit.Blow == LanternKeeperBlow.EchoSlash;
            bool throws = hit.Blow == LanternKeeperBlow.Slam || hit.Blow == LanternKeeperBlow.TwinWave || hit.Blow == LanternKeeperBlow.PhaseBurst;
            (float damage, float knockback) = hit.Blow switch
            {
                LanternKeeperBlow.Sweep => (_config.SweepDamage, _config.SweepKnockback),
                LanternKeeperBlow.Thrust => (_config.ThrustDamage, _config.ThrustKnockback),
                LanternKeeperBlow.Slam => (_config.SlamDamage, _config.SlamKnockback),
                LanternKeeperBlow.TwinWave => (_config.WaveDamage, _config.WaveKnockback),
                LanternKeeperBlow.EchoSlash => (_config.EchoDamage, _config.EchoKnockback),
                LanternKeeperBlow.EchoAfterimage => (_config.AfterimageDamage, _config.EchoKnockback * 0.8f),
                _ => (6f, _config.PhaseBurstKnockback),
            };

            HitsDealt++;
            player.ReceiveHit(new IncomingHit(damage * scale, push, knockback, parryable: parryable,
                parried: parryable ? () => { HitsDealt--; _brain.Parried(); } : (System.Action)null, throws: throws));
        }

        void HandleEvent(in LanternKeeperEvent one)
        {
            Vector3 at = new Vector3(one.At.x, _floor, one.At.y);
            switch (one.Kind)
            {
                case LanternKeeperEventKind.EntranceStarted:
                    ApplyLook(1);
                    break;
                case LanternKeeperEventKind.SwingReleased:
                    SoundPlayer.PlayCue(lib => lib.HookLow, volume: 0.78f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
                    break;
                case LanternKeeperEventKind.ThrustReleased:
                    SoundPlayer.PlayCue(lib => lib.HookThrust, volume: 0.78f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
                    break;
                case LanternKeeperEventKind.SlamImpact:
                    CameraShake.Add(0.55f);
                    SoundPlayer.PlayCue(lib => lib.SeedImpact, volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: at);
                    if (_debrisMaterial != null)
                    {
                        ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.25f, Vector3.up, Gold, Violet, 26, 6.8f, 0.18f);
                    }

                    break;
                case LanternKeeperEventKind.PhaseTwoEntered:
                    ApplyLook(2);
                    CameraShake.Add(0.75f);
                    SoundPlayer.PlayCue(lib => lib.RepeatWarning, volume: 0.9f, pitchJitter: 0f, cooldown: 0.1f, worldPos: at);
                    if (_debrisMaterial != null)
                    {
                        ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 1.4f, Vector3.up, Violet, Gold, 36, 7.5f, 0.22f);
                    }

                    break;
                case LanternKeeperEventKind.WaveReleased:
                    CameraShake.Add(0.45f);
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.85f, pitchJitter: 0.04f, cooldown: 0.06f, worldPos: at);
                    break;
                case LanternKeeperEventKind.AfterimageSpawned:
                    SoundPlayer.PlayCue(lib => lib.EchoRush, volume: 0.65f, pitchJitter: 0.06f, cooldown: 0.06f, worldPos: at);
                    break;
                case LanternKeeperEventKind.AfterimageStruck:
                    CameraShake.Add(0.32f);
                    SoundPlayer.PlayCue(lib => lib.Hook, volume: 0.78f, pitchJitter: 0.04f, cooldown: 0.05f, worldPos: at);
                    if (_debrisMaterial != null)
                    {
                        ShardBurst.Spawn(_debrisMaterial, at + Vector3.up * 0.9f, Vector3.up, Violet, Pale, 18, 5.5f, 0.16f);
                    }

                    break;
                case LanternKeeperEventKind.Parried:
                    CameraShake.Add(0.4f);
                    if (_glintMaterial != null)
                    {
                        StarFlash.Spawn(_glintMaterial, at + Vector3.up * 1.35f, 1.3f, 0.28f, StarHue.Gold);
                    }

                    break;
                case LanternKeeperEventKind.Defeated:
                    HandleDefeat();
                    break;
            }
        }

        void Present(float dt)
        {
            transform.SetPositionAndRotation(new Vector3(_brain.Position.x, _floor, _brain.Position.y), Quaternion.Euler(0f, _brain.Heading, 0f));
            PoseBody(dt);
            if (_glint != null)
            {
                Vector3 cuePos = _lanternBone != null ? _lanternBone.position : transform.position + transform.forward * 1.1f + Vector3.up * 1.25f;
                ParryCue.Show(_glint, cuePos, _brain.TimeToParryableBlow(), _config.ParryCueTime);
            }
        }

        void PoseBody(float dt)
        {
            if (_poser == null)
            {
                return;
            }

            float t = _brain.PhaseTime;
            switch (_brain.Phase)
            {
                case LanternKeeperPhase.Dormant:
                    LoopClip("Idle", t, 0.2f, dt);
                    break;
                case LanternKeeperPhase.Entrance:
                    PoseClip("Entrance", t * (5f / Mathf.Max(0.1f, _config.EntranceTime)), 0.1f, dt);
                    break;
                case LanternKeeperPhase.Stalk:
                    if (_brain.Speed > 0.35f)
                    {
                        LoopClip(_brain.Stage == 1 ? "FightWalk" : "CrownMove", t, 0.14f, dt);
                    }
                    else
                    {
                        LoopClip(_brain.Stage == 1 ? "FightIdle" : "CrownIdle", t, 0.16f, dt);
                    }

                    break;
                case LanternKeeperPhase.SweepWindup:
                case LanternKeeperPhase.SweepStrike:
                case LanternKeeperPhase.SweepRecover:
                    PoseClip("Swing", t, 0.08f, dt);
                    break;
                case LanternKeeperPhase.ThrustWindup:
                case LanternKeeperPhase.ThrustStrike:
                case LanternKeeperPhase.ThrustRecover:
                    PoseClip("Prod", t, 0.08f, dt);
                    break;
                case LanternKeeperPhase.SlamWindup:
                case LanternKeeperPhase.SlamStrike:
                case LanternKeeperPhase.SlamRecover:
                    PoseClip("Drop", t, 0.08f, dt);
                    break;
                case LanternKeeperPhase.PhaseShift:
                    PoseClip("Rise", t * (3.067f / Mathf.Max(0.1f, _config.PhaseTransitionTime)), 0.12f, dt);
                    break;
                case LanternKeeperPhase.WaveWindup:
                    PoseClip("BeamStart", t, 0.1f, dt);
                    break;
                case LanternKeeperPhase.WaveCast:
                    LoopClip("Beam", t, 0.1f, dt);
                    break;
                case LanternKeeperPhase.WaveRecover:
                    PoseClip("BeamEnd", t, 0.1f, dt);
                    break;
                case LanternKeeperPhase.EchoWindup:
                case LanternKeeperPhase.EchoStrike:
                case LanternKeeperPhase.EchoRecover:
                    PoseClip("Flail", t, 0.08f, dt);
                    break;
                case LanternKeeperPhase.Staggered:
                    LoopClip(_brain.Stage == 1 ? "Open" : "CrownOpen", t, 0.1f, dt);
                    break;
                case LanternKeeperPhase.Defeated:
                    if (t < 2.0f)
                    {
                        PoseClip("Kneel", t, 0.18f, dt);
                    }
                    else
                    {
                        LoopClip("KneelHold", t - 2.0f, 0.2f, dt);
                    }

                    break;
            }
        }

        void PoseClip(string clipName, float time, float fade, float dt)
        {
            if (_byName.TryGetValue(clipName, out AnimationClip clip))
            {
                _poser.Pose(clip, Mathf.Min(time, clip.length), fade, dt);
            }
        }

        void LoopClip(string clipName, float time, float fade, float dt)
        {
            if (_byName.TryGetValue(clipName, out AnimationClip clip) && clip.length > 0.01f)
            {
                _poser.Pose(clip, Mathf.Repeat(time, clip.length), fade, dt);
            }
        }

        void ApplyLook(int lookIndex)
        {
            if (_appliedLook == lookIndex)
            {
                return;
            }

            _appliedLook = lookIndex;
            HashSet<string> allowed = lookIndex switch
            {
                0 => KindLook,
                1 => PoleLook,
                2 => CrownLook,
                _ => DefeatedLook,
            };

            for (int i = 0; i < _modelRenderers.Length; i++)
            {
                Renderer r = _modelRenderers[i];
                if (r == null)
                {
                    continue;
                }

                string baseName = r.gameObject.name;
                int dot = baseName.IndexOf('.');
                if (dot > 0)
                {
                    baseName = baseName.Substring(0, dot);
                }

                r.enabled = allowed.Contains(baseName);
            }
        }

        void SyncVisualPools()
        {
            SyncPool(_waveVisuals, _brain.Waves.Count, _waveMaterial, "LanternWave", new Vector3(1.5f, 1.9f, 0.45f));
            for (int i = 0; i < _brain.Waves.Count; i++)
            {
                LanternWave wave = _brain.Waves[i];
                Transform tr = _waveVisuals[i].transform;
                tr.position = new Vector3(wave.Position.x, _floor + 0.95f, wave.Position.y);
                tr.rotation = Quaternion.LookRotation(new Vector3(wave.Direction.x, 0f, wave.Direction.y), Vector3.up);
            }

            SyncPool(_echoVisuals, _brain.Afterimages.Count, _echoMaterial, "EchoAfterimage", new Vector3(0.95f, 1.9f, 0.95f));
            SyncPool(_echoRings, _brain.Afterimages.Count, _telegraphVioletMat, "EchoAfterimageRing", new Vector3(1f, 0.04f, 1f), PrimitiveType.Cylinder);
            for (int i = 0; i < _brain.Afterimages.Count; i++)
            {
                LanternAfterimage echo = _brain.Afterimages[i];
                Transform tr = _echoVisuals[i].transform;
                float charge = 1f - Mathf.Clamp01(echo.TimeLeft / Mathf.Max(0.05f, echo.Duration));
                float pulse = 1f + 0.28f * charge;
                tr.position = new Vector3(echo.Position.x, _floor + 0.95f, echo.Position.y);
                tr.localScale = new Vector3(0.95f * pulse, 1.9f, 0.95f * pulse);

                Transform ring = _echoRings[i].transform;
                float ringDia = _config.AfterimageRadius * 2f * Mathf.Lerp(0.45f, 1f, charge);
                ring.position = new Vector3(echo.Position.x, _floor + 0.06f, echo.Position.y);
                ring.localScale = new Vector3(ringDia, 0.04f, ringDia);
            }

            SyncAttackTelegraphs();
        }

        void SyncAttackTelegraphs()
        {
            bool slamWarn = _brain.Phase == LanternKeeperPhase.SlamWindup || _brain.Phase == LanternKeeperPhase.SlamStrike;
            if (_slamTelegraph != null)
            {
                _slamTelegraph.gameObject.SetActive(slamWarn);
                if (slamWarn)
                {
                    float frac = _brain.Phase == LanternKeeperPhase.SlamStrike
                        ? 1f
                        : Mathf.Clamp01(_brain.PhaseTime / Mathf.Max(0.05f, _config.SlamWindup));
                    Vector2 impact = _brain.Position + _brain.Forward * _config.SlamReach;
                    float dia = _config.SlamRadius * 2f * Mathf.Lerp(0.35f, 1.02f, frac);
                    _slamTelegraph.position = new Vector3(impact.x, _floor + 0.06f, impact.y);
                    _slamTelegraph.localScale = new Vector3(dia, 0.04f, dia);
                }
            }

            bool waveWarn = _brain.Phase == LanternKeeperPhase.WaveWindup;
            if (_waveLeftTelegraph != null && _waveRightTelegraph != null)
            {
                _waveLeftTelegraph.gameObject.SetActive(waveWarn);
                _waveRightTelegraph.gameObject.SetActive(waveWarn);
                if (waveWarn)
                {
                    float frac = Mathf.Clamp01(_brain.PhaseTime / Mathf.Max(0.05f, _config.WaveWindup));
                    float len = Mathf.Lerp(2.5f, Mathf.Min(12f, _config.WaveRange * 0.72f), frac);
                    PositionBeam(_waveLeftTelegraph, -18f, len);
                    PositionBeam(_waveRightTelegraph, 18f, len);
                }
            }
        }

        void PositionBeam(Transform beam, float angleOffsetDeg, float length)
        {
            float rad = (_brain.Heading + angleOffsetDeg) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            beam.position = new Vector3(_brain.Position.x, _floor + 0.07f, _brain.Position.y) + dir * (length * 0.5f + 0.75f);
            beam.rotation = Quaternion.LookRotation(dir, Vector3.up);
            beam.localScale = new Vector3(_config.WaveHalfWidth * 1.35f, 0.04f, length);
        }

        void HideTelegraphs()
        {
            if (_slamTelegraph != null) _slamTelegraph.gameObject.SetActive(false);
            if (_waveLeftTelegraph != null) _waveLeftTelegraph.gameObject.SetActive(false);
            if (_waveRightTelegraph != null) _waveRightTelegraph.gameObject.SetActive(false);
        }

        Transform CreateTelegraphPrimitive(string label, PrimitiveType kind, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(kind);
            obj.name = label;
            obj.transform.SetParent(transform.parent, false);
            Collider col = obj.GetComponent<Collider>();
            if (col != null)
            {
                DestroySafe(col);
            }

            Renderer r = obj.GetComponent<Renderer>();
            if (r != null)
            {
                if (mat != null)
                {
                    r.sharedMaterial = mat;
                }

                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            return obj.transform;
        }

        void SyncPool(List<GameObject> pool, int needed, Material mat, string label, Vector3 scale, PrimitiveType kind = PrimitiveType.Capsule)
        {
            while (pool.Count < needed)
            {
                GameObject obj = GameObject.CreatePrimitive(kind);
                obj.name = label;
                obj.transform.SetParent(transform.parent, false);
                obj.transform.localScale = scale;
                Collider col = obj.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                Renderer r = obj.GetComponent<Renderer>();
                if (r != null)
                {
                    if (mat != null)
                    {
                        r.sharedMaterial = mat;
                    }

                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }

                pool.Add(obj);
            }

            for (int i = 0; i < pool.Count; i++)
            {
                pool[i].SetActive(i < needed);
            }
        }

        void KeepClear(IReadOnlyList<PlayerController> players)
        {
            if (!_brain.IsFighting)
            {
                return;
            }

            for (int i = 0; i < players.Count; i++)
            {
                PlayerController player = players[i];
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector2 off = new Vector2(player.transform.position.x, player.transform.position.z) - _brain.Position;
                float inside = _config.BodyRadius + player.BodyRadius - off.magnitude;
                if (inside > 0f)
                {
                    Vector2 push = off.sqrMagnitude > 0.0004f ? off.normalized : Vector2.right;
                    player.Shove(new Vector3(push.x, 0f, push.y) * Mathf.Min(inside, 9f * Time.deltaTime));
                }
            }
        }

        void LateUpdate()
        {
            if (_brain == null || !_brain.IsFighting)
            {
                return;
            }

            if (_marks == null && _glintMaterial != null)
            {
                _marks = BossBodyMarks.Create(transform, _glintMaterial);
            }

            if (_marks == null)
            {
                return;
            }

            _marks.BeginFrame();
            if (_brain.IsOpen)
            {
                Vector3 heartPos = _heartBone != null ? _heartBone.position : transform.position + Vector3.up * 1.25f;
                _marks.Show("heart", BodyZoneKind.Open, heartPos, 0.56f, emphasized: true);
            }

            _marks.EndFrame();
        }

        static void ClearPool(List<GameObject> pool)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                DestroySafe(pool[i]);
            }

            pool.Clear();
        }

        static void DestroySafe(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
