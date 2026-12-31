using System.Collections.Generic;
using Echo.Audio;
using Echo.Awakening;
using Echo.Capital;
using Echo.Combat;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Runs the stretch from the first arch to the Fractured Bridge: feeds the real players to
    /// <see cref="TutorialProgress"/>, plays the remembered pair through <see cref="MemoryReplay"/>, runs each player's
    /// own combo, dodge and parry drills, opens the memory seams, moves checkpoints forward and shows each player the button and
    /// how far they are as a sign over their head. No words. Nothing here moves players or grants charges; the camera only leans toward the
    /// lost battle while they watch it.
    /// </summary>
    public sealed class TutorialDirector : MonoBehaviour, IStageWork
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int AlbedoId = Shader.PropertyToID("_Albedo");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField] TutorialConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] AwakeningDirector _opening;
        [SerializeField] MemoryReplay _replay;

        [Header("Seams (combo, dodge, parry)")]
        [SerializeField] GameObject[] _seams = new GameObject[3];

        [Tooltip("The camera that shows the end of the lost battle from near by.")]
        [SerializeField] CapitalLook _closeLook;

        [Header("Practice cues")]
        [Tooltip("The dark attacker of the dodge and parry practice, one for each player.")]
        [SerializeField] PracticeAttacker[] _attackers = new PracticeAttacker[0];

        [Tooltip("The three petals over the remembered guard during the combo memory.")]
        [SerializeField] DemoDots _demoDots;

        [Tooltip("The glint on the blade: gold as it is about to land and can be parried, red splinters for the thrust that can't.")]
        [SerializeField] Material _glintMaterial;

        [Header("Death")]
        [Tooltip("The pear tree, bloom and seal where the guard really died: hidden until the death memory.")]
        [SerializeField] GameObject[] _deathVision = new GameObject[0];
        [SerializeField] ParticleSystem _petalStream;
        [SerializeField] ParticleSystem _petalBurst;

        sealed class PlayerState
        {
            public ComboChain Combo;
            public DodgeDrill Dodge;
            public ParryDrill Parry;
            public bool ParryRehearsed;

            /// <summary>What they had managed in a row when a drill was interrupted.</summary>
            public int DodgeStreak;
            public int ParryStreak;

            /// <summary>Which of <see cref="ParrySides"/> the blow comes from. Chosen between contacts, never during one.</summary>
            public int ParrySide = -1;
            public bool ParryLanded;
            public int Teleports;
            public float StuckTime;
            public Vector3 LastPosition;
            public bool Lunged;
        }

        readonly Dictionary<int, PlayerState> _states = new Dictionary<int, PlayerState>();
        readonly List<TutorialPlayer> _samples = new List<TutorialPlayer>(PlayerDeviceRoster.MaxPlayers);
        readonly List<Vector3> _watchers = new List<Vector3>(PlayerDeviceRoster.MaxPlayers);
        readonly List<Vector3> _others = new List<Vector3>(PlayerDeviceRoster.MaxPlayers);
        readonly List<int> _gone = new List<int>();
        readonly PlaceSign[] _signs = new PlaceSign[PlayerDeviceRoster.MaxPlayers];
        TutorialProgress _progress;
        MemoryLook _look;
        Lesson? _shown;
        bool _petalsStarted;
        StarFlash[] _glints;
        StarFlash[] _heavies;
        StarFlash _shownHeavy;
        Transform _assassinHand;
        bool[] _busy;

        /// <summary>A lesson outside the three courts that still needs this player.</summary>
        struct Request
        {
            public SignAct Act;
            public int Got;
            public bool PartnerThrough;
        }

        readonly Request?[] _requests = new Request?[PlayerDeviceRoster.MaxPlayers];
        readonly PupilCall[] _calls = new PupilCall[PlayerDeviceRoster.MaxPlayers];
        readonly PupilLight[] _lights = new PupilLight[PlayerDeviceRoster.MaxPlayers];

        /// <summary>No new petals fall once this little is left of the dying memory: the last of them (4 s) go with it.</summary>
        const float PetalsEnd = 0.8f;

        float _deathFadeTimer;
        readonly List<Renderer> _deathRenderers = new List<Renderer>();
        readonly List<Material> _deathFadeMaterials = new List<Material>();
        readonly List<Color> _deathBaseColors = new List<Color>();
        bool _deathFadePrepared;

        public TutorialProgress Progress => _progress;
        public MemoryReplay Replay => _replay;
        public TutorialConfig Config => _config;
        public bool DeathVisionShowing => _deathVision.Length > 0 && _deathVision[0] != null && _deathVision[0].activeSelf;
        public float DeathFadeRemaining => _deathFadeTimer;

        /// <summary>The sign over this player's head.</summary>
        public PlaceSign SignOf(PlayerController player) => _signs[player.PlayerIndex];

        /// <summary>This player's dodge drill; null while they aren't at it.</summary>
        public DodgeDrill DodgeOf(PlayerController player) => _states.TryGetValue(player.GetInstanceID(), out PlayerState state) ? state.Dodge : null;

        /// <summary>This player's parry drill; null while they aren't at it.</summary>
        public ParryDrill ParryOf(PlayerController player) => _states.TryGetValue(player.GetInstanceID(), out PlayerState state) ? state.Parry : null;

        /// <summary>From this player to where their parry attacker stands.</summary>
        public Vector3 ParryFrom(PlayerController player)
        {
            return _states.TryGetValue(player.GetInstanceID(), out PlayerState state) && state.ParrySide >= 0 ? ParrySides.Toward(state.ParrySide) : Vector3.forward;
        }

        /// <summary>This player is lit up, because a lesson has been waiting for them.</summary>
        public bool IsCalled(PlayerController player) => _lights[player.PlayerIndex].IsOn;

        /// <summary>Told every frame by a lesson of another kind that still needs this player.</summary>
        /// <param name="got">How far they are with it.</param>
        public void Ask(PlayerController player, SignAct act, int got, bool partnerThrough)
        {
            _requests[player.PlayerIndex] = new Request { Act = act, Got = got, PartnerThrough = partnerThrough };
        }

        /// <summary>One of the attackers is busy with this player.</summary>
        public bool IsDrilling(PlayerController player) => DodgeOf(player) != null || ParryOf(player) != null;

        void Awake()
        {
            var durations = new float[5];
            foreach (Lesson lesson in System.Enum.GetValues(typeof(Lesson)))
            {
                float length = _replay != null ? _replay.LengthOf(_config.Settings(lesson).Take) : 0f;
                durations[(int)lesson] = length > 0f ? length : 2f;
            }

            _progress = new TutorialProgress(_config, durations);
            _look = new MemoryLook(_config.DeathLookShare, _config.DeathLookFurthest, _config.DeathLookLeave);
            if (_demoDots != null)
            {
                _demoDots.Configure(_config.ComboContactFrames);
                _demoDots.Clear();
            }

            ShowDeathVision(false);
            _busy = new bool[Mathf.Max(_attackers.Length, PlayerDeviceRoster.MaxPlayers)];
            _glints = new StarFlash[_attackers.Length];
            _heavies = new StarFlash[_attackers.Length];
            for (int i = 0; i < _glints.Length; i++)
            {
                _glints[i] = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
                _heavies[i] = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            }

            _shownHeavy = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);

            for (int i = 0; i < _signs.Length; i++)
            {
                _signs[i] = PlaceSign.Create(transform, $"Player Sign {i + 1}");
                _signs[i].PadOf = i;
                _calls[i] = new PupilCall();
                _lights[i] = PupilLight.Create(transform, $"Player Light {i + 1}");
            }

            foreach (Lesson lesson in TutorialProgress.Practised)
            {
                gameObject.AddComponent<LessonRiddle>().Is(this, lesson);
            }

            ExpandedMechanicsTrials trials = GetComponentInChildren<ExpandedMechanicsTrials>();
            if (trials != null)
            {
                trials.Initialize(_joinManager, this);
            }
        }

        /// <summary>One bit for each lesson that is done, and above them how many checkpoints were reached.</summary>
        const int CheckpointsFrom = 8;

        public int Done
        {
            get
            {
                int done = _progress.CheckpointReached + 1 << CheckpointsFrom;
                foreach (Lesson lesson in System.Enum.GetValues(typeof(Lesson)))
                {
                    done |= _progress.IsDone(lesson) ? 1 << (int)lesson : 0;
                }

                return done;
            }
        }

        public void SetDone(int done)
        {
            _progress.Restore(done, (done >> CheckpointsFrom) - 1);
            UpdateSeams();
        }

        /// <summary>Nobody has to show it any more (<see cref="LessonRiddle"/>): their attackers go, and the way opens.</summary>
        public void Pass(Lesson lesson)
        {
            _progress.Pass(lesson);
            Burst(SeamPosition(lesson), 40);
            UpdateSeams();
        }

        void OnDestroy()
        {
            for (int i = 0; i < _deathFadeMaterials.Count; i++)
            {
                if (_deathFadeMaterials[i] != null)
                {
                    Destroy(_deathFadeMaterials[i]);
                }
            }

            _deathFadeMaterials.Clear();
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            Sample();
            bool stageBusy = _opening != null && _opening.Guide != null && _opening.Guide.IsVisible;
            _progress.Tick(deltaTime, _samples, _opening == null || _opening.IsComplete, stageBusy);
            foreach (int index in _progress.CheckpointsReachedThisTick)
            {
                // Order 0 is the landing past the first arch.
                _joinManager.SetCheckpoint(_config.Checkpoints[index], index + 1);
            }

            UpdateMemory(deltaTime);
            LookAtBattle();
            if (deltaTime > 0f)
            {
                UpdatePractice(deltaTime);
            }

            UpdateSeams();
            UpdateSigns();
        }

        void Sample()
        {
            _samples.Clear();
            _gone.Clear();
            _gone.AddRange(_states.Keys);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null)
                {
                    continue;
                }

                int id = player.GetInstanceID();
                _gone.Remove(id);
                bool teleported = false;
                if (!_states.TryGetValue(id, out PlayerState state))
                {
                    state = new PlayerState { Teleports = player.TeleportCount, Combo = new ComboChain(_config.ComboLength, player.SwingId) };
                    _states.Add(id, state);
                }
                else if (state.Teleports != player.TeleportCount)
                {
                    // Respawned: stale drill events are cleared.
                    teleported = true;
                    state.Teleports = player.TeleportCount;
                    state.Combo = new ComboChain(_config.ComboLength, player.SwingId);
                    state.Dodge = null;
                    state.Parry = null;
                }

                _samples.Add(new TutorialPlayer(id, player.transform.position, teleported));
            }

            foreach (int id in _gone)
            {
                _states.Remove(id);
            }
        }

        // ---- Memories ---------------------------------------------------------------------------------------------

        void UpdateMemory(float deltaTime)
        {
            if (_replay == null)
            {
                return;
            }

            Lesson? demo = _progress.Demo;
            if (demo != null)
            {
                LessonSettings settings = _config.Settings(demo.Value);
                if (_progress.DemoStartedThisTick != null)
                {
                    _replay.SetFade(0f);
                }

                _replay.Show(settings.Take, PlaceOf(demo.Value, settings), settings.Yaw, _progress.DemoTime, settings.FollowsGround);
                _replay.FadeTowards(1f, 4f, deltaTime);
                PresentDots(demo.Value, deltaTime);
                PresentThrust(demo.Value);
                _shown = demo;
                if (demo == Lesson.Death)
                {
                    // The pear tree where the guard really died, over the street while the memory plays.
                    _deathFadeTimer = 0f;
                    ShowDeathVision(true);
                    ApplyDeathVisionAlpha(1f);
                    PresentBattle();
                }
            }
            else
            {
                if (_progress.DemoEndedThisTick == Lesson.Death)
                {
                    // PT-15: Hold the dramatic assassin-kills-you memory scene and slowly fade it out over 5.0 seconds.
                    _deathFadeTimer = Mathf.Max(0.5f, _config.DeathFadeDuration);
                    PrepareDeathVisionFade();
                    ShowDeathVision(true);
                    ApplyDeathVisionAlpha(1f);
                    _replay.SetFade(1f);
                }

                if (_deathFadeTimer > 0f)
                {
                    _deathFadeTimer = Mathf.Max(0f, _deathFadeTimer - deltaTime);
                    float duration = Mathf.Max(0.5f, _config.DeathFadeDuration);
                    float t = Mathf.Clamp01(_deathFadeTimer / duration);
                    _replay.SetFade(t);
                    ApplyDeathVisionAlpha(t);
                    if (_petalStream != null && t < PetalsEnd && _petalStream.isEmitting)
                    {
                        // The last of them come down while there is still something to see.
                        _petalStream.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }

                    if (_deathFadeTimer <= 0f)
                    {
                        if (_petalStream != null)
                        {
                            _petalStream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        }

                        ShowDeathVision(false);
                        _replay.SetFade(0f);
                    }
                }
                else
                {
                    _replay.FadeTowards(0f, 2f, deltaTime);
                }

                PresentDots(null, deltaTime);
                _shownHeavy.Hide();
            }
        }

        /// <summary>Somebody's own memory of the dodge plays where their own attacker comes from: those of the others are at work beside it.</summary>
        Vector3 PlaceOf(Lesson lesson, LessonSettings settings)
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (lesson == Lesson.Dodge && _progress.IsOwnMemory && player != null && _progress.IsShownTo(lesson, player.GetInstanceID()))
                {
                    return settings.Origin + Vector3.right * (player.PlayerIndex * _config.PartnerSpacing);
                }
            }

            return settings.Origin;
        }

        /// <summary>The memory of the dodge has the sign on its blade that every blow has which nobody can parry: that is when to roll.</summary>
        void PresentThrust(Lesson demo)
        {
            if (demo != Lesson.Dodge || _attackers.Length == 0 || _attackers[0] == null || _replay.Assassin == null)
            {
                _shownHeavy.Hide();
                return;
            }

            if (_assassinHand == null)
            {
                foreach (Transform bone in _replay.Assassin.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name == "hand_r")
                    {
                        _assassinHand = bone;
                    }
                }
            }

            if (_assassinHand != null)
            {
                float left = (DodgeThrustFrame - _progress.DemoFrame) / (_config.Fps * Mathf.Max(0.01f, _progress.DemoSpeed));
                ParryCue.ShowHeavy(_shownHeavy, _attackers[0].BladeTipIn(_assassinHand), Mathf.Max(0f, left));
            }
        }

        /// <summary>The camera leans toward the lost battle, and is back with the party while the last of it fades.</summary>
        void LookAtBattle()
        {
            if (_progress.CrossedFrame(_config.DeathCloseFrom) && _progress.Demo == Lesson.Death)
            {
                LookClose();
            }

            if (_opening == null || _samples.Count == 0)
            {
                return;
            }

            Vector3 party = Vector3.zero;
            foreach (TutorialPlayer player in _samples)
            {
                party += player.Position / _samples.Count;
            }

            bool shown = _progress.Demo == Lesson.Death || _deathFadeTimer > _config.DeathFadeDuration * 0.5f;
            _look.Tick(shown, party, _config.Death.Origin);
            _opening.Watch(_look.Lean, _look.Watching ? _config.DeathLookDistance : 0f);
        }

        /// <summary>
        /// The last clash and the fall, seen close and from low. Only if everybody is there to watch, and only from where nobody stands
        /// in the way; otherwise the view from above stays.
        /// </summary>
        void LookClose()
        {
            if (_closeLook == null || !_look.Watching)
            {
                return;
            }

            Vector3 memory = _config.Death.Origin;
            _watchers.Clear();
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || player.IsDead || (player.transform.position - memory).sqrMagnitude > _config.DeathLookLeave * _config.DeathLookLeave)
                {
                    return;
                }

                _watchers.Add(player.transform.position);
            }

            int charge = CloseShot.FirstClear(_config.DeathCharge, memory, _watchers, IsWalledOff);
            int thrust = CloseShot.FirstClear(_config.DeathThrust, memory, _watchers, IsWalledOff);
            if (charge < 0 || thrust < 0)
            {
                return;
            }

            CloseShot first = _config.DeathCharge[charge], second = _config.DeathThrust[thrust];
            _closeLook.Watch(memory + first.From, memory + first.Aim, first.FieldOfView, (_config.DeathCloseCut - _config.DeathCloseFrom) / _config.Fps);
            _closeLook.Then(memory + second.From, memory + second.Aim, second.FieldOfView, (_config.DeathCloseUntil - _config.DeathCloseCut) / _config.Fps);
        }

        /// <summary>Something of the land between the two. People are another matter (<see cref="CloseShot.IsHiddenBy"/>).</summary>
        static bool IsWalledOff(Vector3 from, Vector3 to) =>
            Physics.Linecast(to, from, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<PlayerController>() == null;

        /// <summary>The lost battle: sparks where the blades meet, a flash of light at the thrust that ends it, then petals.</summary>
        void PresentBattle()
        {
            foreach (MemoryBeat contact in _config.DeathContacts)
            {
                if (_progress.CrossedFrame(contact.Frame))
                {
                    Vector3 steel = _replay.PlaceOf(contact);
                    StarFlash.Spawn(_glintMaterial, steel, 0.55f, 0.3f, StarHue.Gold);
                    SoundPlayer.PlayCue(lib => lib.BladeHit, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: steel);
                }
            }

            if (_progress.CrossedFrame(_config.DeathBlow.Frame))
            {
                Vector3 heart = _replay.PlaceOf(_config.DeathBlow);
                // Seen close, a flash as large as from above would hide the thrust itself.
                bool close = _closeLook != null && _closeLook.IsLooking;
                StarFlash.Spawn(_glintMaterial, heart, close ? 2f : 3.4f, close ? 0.4f : 0.75f, StarHue.Violet);
                StarFlash.Spawn(_glintMaterial, heart, close ? 0.9f : 1.7f, close ? 0.3f : 0.5f, StarHue.Gold);
                SoundPlayer.PlayCue(lib => lib.EchoBreak, volume: 0.8f, pitchJitter: 0f, cooldown: 0.05f, worldPos: heart);
                if (!_petalsStarted && _petalStream != null)
                {
                    _petalsStarted = true;
                    _petalStream.Play();
                }
            }
        }

        void PresentDots(Lesson? demo, float deltaTime)
        {
            if (_demoDots == null)
            {
                return;
            }

            if (demo == Lesson.Combo)
            {
                if (_progress.DemoStartedThisTick == Lesson.Combo)
                {
                    // Every viewing (first, repeat or replay seal) starts from three empty petals.
                    _demoDots.Begin(GuardHead());
                }

                _demoDots.Present(deltaTime, _progress.DemoFrame);
                foreach (int contact in _config.ComboContactFrames)
                {
                    if (_progress.CrossedFrame(contact))
                    {
                        StarFlash.Spawn(_glintMaterial, GuardBlade(), 0.75f, 0.24f, StarHue.Gold);
                    }
                }
            }
            else if (demo != null)
            {
                _demoDots.Clear();
            }
            else
            {
                _demoDots.Present(deltaTime, null);
            }
        }

        Transform _guardHead;
        Renderer _guardBlade;

        /// <summary>The middle of the remembered guard's sword.</summary>
        Vector3 GuardBlade()
        {
            if (_guardBlade == null)
            {
                _guardBlade = _replay.Guard.GetComponentInChildren<MeshRenderer>(true);
            }

            return _guardBlade != null ? _guardBlade.bounds.center : GuardHead().position;
        }

        Transform GuardHead()
        {
            if (_guardHead == null && _replay.Guard != null)
            {
                foreach (Transform bone in _replay.Guard.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name.ToLowerInvariant().Contains("head"))
                    {
                        _guardHead = bone;
                        break;
                    }
                }

                _guardHead = _guardHead != null ? _guardHead : _replay.Guard;
            }

            return _guardHead;
        }

        void ShowDeathVision(bool show)
        {
            foreach (GameObject part in _deathVision)
            {
                if (part != null)
                {
                    part.SetActive(show);
                }
            }
        }

        void PrepareDeathVisionFade()
        {
            if (_deathFadePrepared)
            {
                return;
            }

            _deathFadePrepared = true;
            _deathRenderers.Clear();
            _deathFadeMaterials.Clear();
            _deathBaseColors.Clear();
            Shader transparentLit = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");

            foreach (GameObject part in _deathVision)
            {
                if (part == null)
                {
                    continue;
                }

                foreach (Renderer r in part.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null)
                    {
                        continue;
                    }

                    Material[] src = r.sharedMaterials;
                    var clones = new Material[src.Length];
                    for (int i = 0; i < src.Length; i++)
                    {
                        Material original = src[i];
                        if (original == null)
                        {
                            continue;
                        }

                        Material clone;
                        Color tint;
                        if (original.HasProperty(FadeId) && original.HasProperty(AlphaId))
                        {
                            clone = new Material(original) { name = original.name + " (DeathFade)", hideFlags = HideFlags.DontSave };
                            tint = Color.white;
                        }
                        else
                        {
                            tint = original.HasProperty(AlbedoId) ? original.GetColor(AlbedoId)
                                : original.HasProperty(BaseColorId) ? original.GetColor(BaseColorId)
                                : original.HasProperty(ColorId) ? original.GetColor(ColorId)
                                : Color.white;
                            tint.a = 1f;
                            clone = new Material(transparentLit) { name = original.name + " (DeathFade)", hideFlags = HideFlags.DontSave };
                            if (clone.HasProperty(BaseColorId))
                            {
                                clone.SetColor(BaseColorId, tint);
                            }

                            if (clone.HasProperty("_Surface"))
                            {
                                clone.SetFloat("_Surface", 1f);
                            }

                            if (clone.HasProperty("_Blend"))
                            {
                                clone.SetFloat("_Blend", 0f);
                            }

                            if (clone.HasProperty("_SrcBlend"))
                            {
                                clone.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                            }

                            if (clone.HasProperty("_DstBlend"))
                            {
                                clone.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                            }

                            if (clone.HasProperty("_ZWrite"))
                            {
                                clone.SetFloat("_ZWrite", 0f);
                            }

                            clone.SetOverrideTag("RenderType", "Transparent");
                            clone.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                            clone.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                        }

                        clones[i] = clone;
                        _deathFadeMaterials.Add(clone);
                        _deathBaseColors.Add(tint);
                    }

                    r.sharedMaterials = clones;
                    _deathRenderers.Add(r);
                }
            }
        }

        void ApplyDeathVisionAlpha(float alpha)
        {
            if (!_deathFadePrepared)
            {
                return;
            }

            float clamped = Mathf.Clamp01(alpha);
            for (int i = 0; i < _deathFadeMaterials.Count; i++)
            {
                Material m = _deathFadeMaterials[i];
                if (m == null)
                {
                    continue;
                }

                if (m.HasProperty(FadeId))
                {
                    m.SetFloat(FadeId, clamped);
                }
                else if (m.HasProperty(BaseColorId))
                {
                    Color c = _deathBaseColors[i];
                    c.a = c.a * clamped;
                    m.SetColor(BaseColorId, c);
                }
                else if (m.HasProperty(ColorId))
                {
                    Color c = _deathBaseColors[i];
                    c.a = c.a * clamped;
                    m.SetColor(ColorId, c);
                }
            }
        }

        // ---- Practice ---------------------------------------------------------------------------------------------

        void UpdatePractice(float deltaTime)
        {
            bool drilling = false;
            System.Array.Clear(_busy, 0, _busy.Length);
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || !_states.TryGetValue(player.GetInstanceID(), out PlayerState state))
                {
                    continue;
                }

                Vector3 position = player.transform.position;
                PracticeCombo(player, state, position);
                PracticeDodge(player, state, position, deltaTime);
                PracticeParry(player, state, position, deltaTime);
                drilling |= state.Dodge != null || state.Parry != null;
                WatchRubble(state, position, deltaTime);
            }

            // The attacker shows by itself what to do. A reminder would take it away in the middle, with all they had managed.
            _progress.HoldReplays = drilling;
            for (int i = 0; i < _attackers.Length; i++)
            {
                if (_attackers[i] != null && !_busy[i])
                {
                    _attackers[i].Hide();
                    _glints[i].Hide();
                    _heavies[i].Hide();
                }
            }
        }

        bool InGarden(Vector3 position) => Mathf.Abs(position.x) <= _config.CourtHalfWidth;

        bool InCourt(Lesson lesson, Vector3 position)
        {
            LessonSettings settings = _config.Settings(lesson);
            return _progress.IsPractising(lesson) && InGarden(position) && position.z >= settings.TriggerZ && position.z < settings.SeamZ;
        }

        bool InPractice(Lesson lesson, Vector3 position)
        {
            LessonSettings settings = _config.Settings(lesson);
            return _progress.PhaseOf(lesson) == LessonPhase.Practising && InGarden(position)
                && position.z >= settings.PracticeZ.x && position.z <= settings.PracticeZ.y;
        }

        void PracticeCombo(PlayerController player, PlayerState state, Vector3 position)
        {
            ComboEvent result = state.Combo.Observe(player.SwingId, player.CurrentAttack, player.ComboStepIndex, player.IsGrounded);
            if (!InCourt(Lesson.Combo, position))
            {
                return;
            }

            switch (result)
            {
                case ComboEvent.Step:
                    _progress.ReportActivity(Lesson.Combo);
                    break;
                case ComboEvent.Reset when !_progress.IsDone(Lesson.Combo):
                    // Pressing too early drops the chain, so a masher only ever repeats the first slash: count the misses.
                    _progress.ReportMiss(Lesson.Combo, player.GetInstanceID());
                    break;
                case ComboEvent.Finished:
                    _progress.ReportActivity(Lesson.Combo);
                    int id = player.GetInstanceID();
                    bool wasDone = _progress.IsDone(Lesson.Combo);
                    bool partyCompleted = _progress.ReportSuccess(Lesson.Combo, id);
                    if (!wasDone && partyCompleted)
                    {
                        // The finisher breaks the remembered obstruction into petals.
                        Burst(SeamPosition(Lesson.Combo), 40);
                    }

                    break;
            }
        }

        /// <summary>This player's own attacker; null when there is none. The stage has two: a third and a fourth player get one made after those.</summary>
        PracticeAttacker AttackerOf(PlayerController player)
        {
            for (int i = _attackers.Length; i > 0 && i <= player.PlayerIndex; i++)
            {
                System.Array.Resize(ref _attackers, i + 1);
                System.Array.Resize(ref _glints, i + 1);
                System.Array.Resize(ref _heavies, i + 1);
                _attackers[i] = Instantiate(_attackers[i % 2], _attackers[i % 2].transform.parent);
                _glints[i] = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
                _heavies[i] = StarFlash.Create(transform, _glintMaterial, StarHue.Ember);
            }

            return player.PlayerIndex < _attackers.Length ? _attackers[player.PlayerIndex] : null;
        }

        /// <summary>A lesson's drill is for whoever hasn't passed it, wherever in the garden they are. Once everybody has, it is over for good.</summary>
        bool IsPupil(Lesson lesson, PlayerController player)
        {
            return !player.IsDead && !_progress.HasPassed(lesson, player.GetInstanceID()) && InPractice(lesson, player.transform.position);
        }

        void PracticeDodge(PlayerController player, PlayerState state, Vector3 position, float deltaTime)
        {
            int id = player.GetInstanceID();
            // A locked thrust is still judged if the player rolls out of the garden.
            bool locked = state.Dodge != null && state.Dodge.Phase == DrillPhase.Locked && !player.IsDead;
            if ((!IsPupil(Lesson.Dodge, player) && !locked) || _progress.IsShownTo(Lesson.Dodge, id))
            {
                // It comes back with a fresh warning, and knows what they had managed.
                state.Dodge = null;
                return;
            }

            // Each player's attacker has its own place, so two never strike out of one body.
            state.Dodge ??= new DodgeDrill(_config, _config.Dodge.Origin + Vector3.right * (player.PlayerIndex * _config.PartnerSpacing), state.DodgeStreak);
            DodgeDrill drill = state.Dodge;
            DrillResult result = drill.Tick(deltaTime, position, player.IsRolling);
            state.DodgeStreak = drill.Streak;
            switch (result)
            {
                case DrillResult.PassedWell:
                    _progress.ReportActivity(Lesson.Dodge, id);
                    if (drill.IsStreakComplete)
                    {
                        PassDrill(Lesson.Dodge, player);
                        state.Dodge = null;
                        return;
                    }

                    break;
                case DrillResult.Missed:
                    Burst(position + Vector3.up, 16);
                    // PT-15: Real non-lethal damage (e.g. 15 HP) when caught by the fast lunge.
                    Hurt(player, _config.DodgeDamage, drill.Direction, 3.5f);
                    _progress.ReportMiss(Lesson.Dodge, id);
                    break;
            }

            PracticeAttacker who = AttackerOf(player);
            if (who == null)
            {
                return;
            }

            // He draws back while he aims, red splinters burst from his blade and he lunges: nothing is drawn on the ground. Then he goes, and
            // comes again where the next one starts.
            float frame = drill.Phase == DrillPhase.Aiming ? Mathf.Lerp(0f, DodgeTellFrame, drill.PhaseProgress)
                : drill.Phase == DrillPhase.Locked ? Mathf.Lerp(DodgeTellFrame, DodgeThrustFrame, drill.PhaseProgress)
                : DodgeThrustFrame;
            if (drill.Phase != DrillPhase.Cooldown || drill.PhaseProgress < 0.5f)
            {
                who.Show(who.Clip("DodgeAssassin"), frame, DodgeThrustFrame, drill.AttackerPosition, drill.Direction);
                _busy[player.PlayerIndex] = true;
            }

            ParryCue.ShowHeavy(_heavies[player.PlayerIndex], who.BladeTip, drill.TimeToHit);
            bool lunges = drill.Phase == DrillPhase.Locked;
            if (lunges && !state.Lunged)
            {
                SoundPlayer.PlayCue(lib => lib.Lunge, volume: 0.8f, worldPos: who.BladeTip);
            }

            state.Lunged = lunges;
        }

        // Local frames of the memory takes (Art/Blender/OpeningCast/Tutorial/README.md cue sheet; the thrust is the same in DodgeLesson).
        const float DodgeTellFrame = 9f;
        const int DodgeThrustFrame = 29;
        const int ParryContactFrame = 18;

        void PracticeParry(PlayerController player, PlayerState state, Vector3 position, float deltaTime)
        {
            int id = player.GetInstanceID();
            if (!IsPupil(Lesson.Parry, player))
            {
                state.Parry = null;
                return;
            }

            if (state.Parry == null)
            {
                state.Parry = new ParryDrill(_config, rehearse: !state.ParryRehearsed, state.ParryStreak);
                TurnSide(player, state);
            }

            ParryDrill drill = state.Parry;
            if (_progress.IsShownTo(Lesson.Parry, id))
            {
                // The slower replay plays; the drill waits, then starts a fresh ring (keeping a slower next one).
                drill.Restart();
                return;
            }

            PracticeAttacker who = AttackerOf(player);
            Vector3 blow = -ParrySides.Toward(state.ParrySide);
            bool facing = ParryState.IsFacingIncomingHit(player.transform.forward, blow);
            DrillResult result = drill.Tick(deltaTime, player.Parry.Phase == ParryPhase.Active, facing);
            state.ParryStreak = drill.Streak;
            if (drill.Struck)
            {
                Burst(position + Vector3.up, 16);
                Hurt(player, _config.ParryDamage, blow, 2f);
            }

            switch (result)
            {
                case DrillResult.Rehearsed:
                    state.ParryRehearsed = true;
                    break;
                case DrillResult.Passed:
                    state.ParryRehearsed = true;
                    _progress.ReportActivity(Lesson.Parry, id);
                    if (who != null)
                    {
                        StarFlash.Spawn(_glintMaterial, who.BladeTip, 1.2f, 0.3f, StarHue.Gold);
                    }

                    // A real parry, with all that belongs to one.
                    player.ReceiveHit(new IncomingHit(0f, blow, knockbackSpeed: 0f, parryable: true));
                    if (drill.IsStreakComplete)
                    {
                        PassDrill(Lesson.Parry, player);
                        state.Parry = null;
                        return;
                    }

                    break;
                case DrillResult.TooEarly:
                case DrillResult.TooLate:
                case DrillResult.Missed:
                case DrillResult.WrongWay:
                    if (_progress.ReportMiss(Lesson.Parry, id))
                    {
                        drill.SlowNext();
                    }

                    break;
            }

            if (who == null)
            {
                return;
            }

            // The attacker comes in from the side, as in the memory, so the player's body never hides the blade. It meets
            // them at contact (frame 18 of the take), goes, and comes again from another side: they have to turn to it.
            bool coming = drill.Phase != DrillPhase.Cooldown;
            if (coming && state.ParryLanded)
            {
                TurnSide(player, state);
            }

            state.ParryLanded = !coming;
            if (coming || drill.SinceContact < _config.ParryLinger)
            {
                Vector3 toward = ParrySides.Toward(state.ParrySide);
                float frame = coming ? Mathf.Lerp(0f, ParryContactFrame, drill.PhaseProgress) : ParryContactFrame + 6f;
                who.Show(who.Clip("ParryAssassin"), frame, ParryContactFrame, position + toward * _config.ParryDistance, -toward);
                _busy[player.PlayerIndex] = true;
            }

            // His blade glints: that is the moment to parry, as with every enemy.
            ParryCue.Show(_glints[player.PlayerIndex], who.BladeTip, coming ? drill.TimeToContact : 0f, _config.ParryCueTime);
        }

        /// <summary>They have it: their attacker falls apart into petals, and with the last player's the way opens.</summary>
        void PassDrill(Lesson lesson, PlayerController player)
        {
            PracticeAttacker who = AttackerOf(player);
            if (who != null)
            {
                Burst(who.Body + Vector3.up, 26);
            }

            if (_progress.ReportSuccess(lesson, player.GetInstanceID()))
            {
                Burst(SeamPosition(lesson), 32);
            }
        }

        /// <summary>A practice blow hurts, but it never kills.</summary>
        static void Hurt(PlayerController player, float most, Vector3 along, float knockback)
        {
            float left = player.Life != null ? player.Life.Health.Current : 0f;
            float damage = Mathf.Min(most, Mathf.Max(0f, left - 1f));
            if (damage > 0f)
            {
                player.ReceiveHit(new IncomingHit(damage, along, knockback, parryable: false));
            }
        }

        /// <summary>The next blow comes from another side, but not from where one of the others stands.</summary>
        void TurnSide(PlayerController player, PlayerState state)
        {
            _others.Clear();
            foreach (PlayerController other in _joinManager.Players)
            {
                if (other != null && other != player && InPractice(Lesson.Parry, other.transform.position))
                {
                    _others.Add(other.transform.position);
                }
            }

            state.ParrySide = ParrySides.Next(state.ParrySide, player.transform.position, _others, _config.ParryDistance);
        }

        void WatchRubble(PlayerState state, Vector3 position, float deltaTime)
        {
            bool shortOfIt = !_progress.IsDone(Lesson.Pursuit) && _progress.PhaseOf(Lesson.Pursuit) != LessonPhase.Waiting
                && position.z > _config.RubbleZ - 1.8f && position.z < _config.RubbleZ;
            // Stopped at the rubble: barely moving (pushing into it counts as stopped).
            Vector3 moved = position - state.LastPosition;
            moved.y = 0f;
            state.LastPosition = position;
            bool still = moved.magnitude < 0.5f * deltaTime;
            state.StuckTime = shortOfIt && still ? state.StuckTime + deltaTime : 0f;
        }

        // ---- Seams and effects ------------------------------------------------------------------------------------

        void UpdateSeams()
        {
            Lesson[] lessons = { Lesson.Combo, Lesson.Dodge, Lesson.Parry };
            for (int i = 0; i < _seams.Length && i < lessons.Length; i++)
            {
                GameObject seam = _seams[i];
                if (seam == null || !seam.activeSelf || !_progress.IsSeamOpen(lessons[i]))
                {
                    continue;
                }

                // The way on is clear at once; its mist drifts away by itself (MistGate).
                seam.SetActive(false);
            }
        }

        public bool IsSeamClosed(Lesson lesson)
        {
            int index = (int)lesson - (int)Lesson.Combo;
            if (index < 0 || index >= _seams.Length || _seams[index] == null)
            {
                return false;
            }

            Collider blocker = _seams[index].GetComponentInChildren<Collider>();
            return _seams[index].activeSelf && blocker != null && blocker.enabled;
        }

        public Vector3 SeamPosition(Lesson lesson)
        {
            LessonSettings settings = _config.Settings(lesson);
            return new Vector3(settings.SeamX, 1f, settings.SeamZ);
        }

        void Burst(Vector3 position, int count)
        {
            if (_petalBurst == null)
            {
                return;
            }

            var emit = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
            _petalBurst.Emit(emit, count);
        }

        // ---- Signs ------------------------------------------------------------------------------------------------

        void UpdateSigns()
        {
            foreach (PupilLight light in _lights)
            {
                light.Hide();
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && player.PlayerIndex < _signs.Length && _states.TryGetValue(player.GetInstanceID(), out PlayerState state))
                {
                    ShowSign(_signs[player.PlayerIndex], player, state);
                    ShowCall(player, state);
                    _requests[player.PlayerIndex] = null;
                }
            }
        }

        /// <summary>Over their head: the button of the lesson they are at, and a mark for everything they have managed in a row.</summary>
        void ShowSign(PlaceSign sign, PlayerController player, PlayerState state)
        {
            int id = player.GetInstanceID();
            PadInHand pad = HudCorner.InHand(player.InputSource);
            Vector3 position = player.transform.position;
            Vector3 over = position + Vector3.up * 2.2f + Aside(player);
            if (state.StuckTime >= _config.RubbleStuckTime)
            {
                sign.Show(SignAct.Jump, over, !pad, pad);
            }
            else if (IsAt(Lesson.Combo, id, position))
            {
                sign.Show(SignAct.TripleLight, over, !pad, pad, state.Combo.Count, _config.ComboLength);
                if (player.CanGoOn)
                {
                    // In the middle of the chain the button goes down exactly when the next press is right (N391).
                    sign.Beat(player.UntilPress <= 0f);
                }
                else
                {
                    sign.GoRound();
                }
            }
            else if (state.Dodge != null && !_progress.HasPassed(Lesson.Dodge, id) && !_progress.IsDone(Lesson.Dodge))
            {
                sign.Show(SignAct.Roll, over, !pad, pad, state.Dodge.Streak, state.Dodge.RequiredStreak);
                // The button goes down as the thrust starts, and not before: until then he still follows them.
                sign.Beat(state.Dodge.Phase == DrillPhase.Locked);
            }
            else if (state.Parry != null && !_progress.HasPassed(Lesson.Parry, id) && !_progress.IsDone(Lesson.Parry))
            {
                sign.Show(SignAct.Parry, over, !pad, pad, state.Parry.Streak, state.Parry.RequiredStreak);
                // Turned away from the blow, no parry helps: first the direction, then the button.
                bool facing = ParryState.IsFacingIncomingHit(player.transform.forward, -ParrySides.Toward(state.ParrySide));
                sign.Stress(state.Parry.Phase != DrillPhase.Aiming ? 0 : facing ? 2 : 1);
                // The button goes down as the star flashes on the blade, not in a round of its own.
                sign.Beat(ParryCue.At(state.Parry.TimeToContact).Star > 0f);
            }
            else if (_calls[player.PlayerIndex].IsOn && _requests[player.PlayerIndex] is Request request)
            {
                sign.Show(request.Act, over, !pad, pad);
            }
            else if (sign.Shown.HasValue && Managed(sign.Shown.Value, id))
            {
                sign.Done();
            }
            else
            {
                sign.Hide();
            }
        }

        /// <summary>With more than two, the signs of those who stand close together hang beside each other.</summary>
        Vector3 Aside(PlayerController player)
        {
            IReadOnlyList<PlayerController> players = _joinManager.Players;
            if (players.Count <= 2)
            {
                return Vector3.zero;
            }

            _others.Clear();
            int who = 0;
            foreach (PlayerController one in players)
            {
                if (one == player)
                {
                    who = _others.Count;
                }

                if (one == player || one != null && one.PlayerIndex < _signs.Length && _signs[one.PlayerIndex].Shown.HasValue)
                {
                    _others.Add(one.transform.position);
                }
            }

            return Vector3.right * SignRow.Shift(_others, who, Vector3.right, reach: SignRow.Apart);
        }

        /// <summary>Who a lesson has been waiting for stands in a light of their own colour, and so does the sign over them.</summary>
        void ShowCall(PlayerController player, PlayerState state)
        {
            int id = player.GetInstanceID();
            bool wanted = false;
            bool partnerThrough = false;
            int got = 0;
            foreach (Lesson lesson in TutorialProgress.Practised)
            {
                bool through = _progress.PassedCount(lesson) > 0;
                if (_progress.PhaseOf(lesson) == LessonPhase.Practising && !_progress.HasPassed(lesson, id) && (through || InCourt(lesson, player.transform.position) || InPractice(lesson, player.transform.position)))
                {
                    wanted = true;
                    partnerThrough = through;
                    got = lesson == Lesson.Combo ? state.Combo.Count : lesson == Lesson.Dodge ? state.DodgeStreak : state.ParryStreak;
                }
            }

            if (!wanted && _requests[player.PlayerIndex] is Request request)
            {
                wanted = true;
                partnerThrough = request.PartnerThrough;
                got = request.Got;
            }

            PupilCall call = _calls[player.PlayerIndex];
            call.Tick(Time.deltaTime, wanted && !player.IsDead, got, partnerThrough ? _config.CallAfterPartner : _config.CallAfter);
            _signs[player.PlayerIndex].Call(call.IsOn ? player.Color : (Color?)null);
            if (call.IsOn)
            {
                _lights[player.PlayerIndex].Show(player.transform.position, player.Color);
            }
        }

        bool IsAt(Lesson lesson, int id, Vector3 position)
        {
            return InCourt(lesson, position) && _progress.Demo != lesson && !_progress.HasPassed(lesson, id) && !_progress.IsDone(lesson);
        }

        bool Managed(SignAct act, int id)
        {
            return act switch
            {
                SignAct.TripleLight => _progress.HasPassed(Lesson.Combo, id),
                SignAct.Roll => _progress.HasPassed(Lesson.Dodge, id),
                SignAct.Parry => _progress.HasPassed(Lesson.Parry, id),
                _ => false,
            };
        }
    }
}
