using System.Collections.Generic;
using System.Text;
using Echo.Awakening;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>
    /// Runs the stretch from the first arch to the Fractured Bridge: feeds the real players to
    /// <see cref="TutorialProgress"/>, plays the remembered pair through <see cref="MemoryReplay"/>, runs each player's
    /// own combo, dodge and parry drills, opens the memory seams, moves checkpoints forward and shows the hints. Nothing
    /// here moves players, takes the camera, deals damage or grants charges.
    /// </summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        static readonly Color Ivory = new Color(1f, 0.96f, 0.86f);
        static readonly Color Miss = new Color(0.95f, 0.7f, 0.85f);
        static readonly Color HurtColor = new Color(1f, 0.42f, 0.42f);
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

        [Header("Practice cues")]
        [SerializeField] Renderer[] _comboNotches = new Renderer[3];

        [Tooltip("The dark attacker shown during dodge and parry practice, one per practising player.")]
        [SerializeField] PracticeAttacker[] _attackers = new PracticeAttacker[0];

        [Tooltip("The three lesson dots over the remembered guard during the combo memory.")]
        [SerializeField] DemoDots _demoDots;
        [SerializeField] Material _notchOff;
        [SerializeField] Material _notchOn;

        [Tooltip("One per player.")]
        [SerializeField] Transform[] _dodgeTraces = new Transform[2];

        [Tooltip("One per player: two halves, left then right, that close on the incoming blade.")]
        [SerializeField] Transform[] _parryChevrons = new Transform[2];

        [Tooltip("The gold glint on the blade as it is about to land.")]
        [SerializeField] Material _glintMaterial;

        [Header("Death")]
        [Tooltip("The pear tree, bloom and seal where the guard really died: hidden until the death memory.")]
        [SerializeField] GameObject[] _deathVision = new GameObject[0];
        [SerializeField] ParticleSystem _petalStream;
        [SerializeField] ParticleSystem _petalBurst;

        [SerializeField] Caption _hint;

        sealed class PlayerState
        {
            public ComboChain Combo;
            public DodgeDrill Dodge;
            public ParryDrill Parry;
            public bool ParryRehearsed;

            /// <summary>Which side the parry attacker comes from: 1 right, -1 left. Chosen between contacts, never during one.</summary>
            public float ParrySide = 1f;
            public int Teleports;
            public float StuckTime;
            public Vector3 LastPosition;
        }

        readonly Dictionary<int, PlayerState> _states = new Dictionary<int, PlayerState>();
        readonly List<TutorialPlayer> _samples = new List<TutorialPlayer>(PlayerDeviceRoster.MaxPlayers);
        readonly List<int> _gone = new List<int>();
        readonly Dictionary<Lesson, PlayerController> _lastMiss = new Dictionary<Lesson, PlayerController>();
        readonly StringBuilder _text = new StringBuilder();
        TutorialProgress _progress;
        Lesson? _shown;
        bool _petalsStarted;
        bool _jumpHint;
        StarFlash[] _glints;
        float _deathFadeTimer;
        readonly List<Renderer> _deathRenderers = new List<Renderer>();
        readonly List<Material> _deathFadeMaterials = new List<Material>();
        readonly List<Color> _deathBaseColors = new List<Color>();
        bool _deathFadePrepared;

        public TutorialProgress Progress => _progress;
        public MemoryReplay Replay => _replay;
        public bool DeathVisionShowing => _deathVision.Length > 0 && _deathVision[0] != null && _deathVision[0].activeSelf;
        public float DeathFadeRemaining => _deathFadeTimer;

        void Awake()
        {
            var durations = new float[5];
            foreach (Lesson lesson in System.Enum.GetValues(typeof(Lesson)))
            {
                float length = _replay != null ? _replay.LengthOf(_config.Settings(lesson).Take) : 0f;
                durations[(int)lesson] = length > 0f ? length : 2f;
            }

            _progress = new TutorialProgress(_config, durations);
            if (_demoDots != null)
            {
                _demoDots.Configure(_config.ComboContactFrames);
                _demoDots.Clear();
            }

            ShowDeathVision(false);
            _glints = new StarFlash[_parryChevrons.Length];
            for (int i = 0; i < _glints.Length; i++)
            {
                _glints[i] = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            }

            HideCues();
            if (_hint != null)
            {
                _hint.Show("");
            }

            ExpandedMechanicsTrials.AttachIfAwakening(this, _joinManager, _hint);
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
            if (deltaTime > 0f)
            {
                UpdatePractice(deltaTime);
            }

            UpdateSeams(deltaTime);
            UpdateHint();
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

                _replay.Show(settings.Take, settings.Origin, settings.Yaw, _progress.DemoTime);
                _replay.FadeTowards(1f, 4f, deltaTime);
                PresentDots(demo.Value, deltaTime);
                _shown = demo;
                if (demo == Lesson.Death)
                {
                    // The pear tree where the guard really died, over the street while the memory plays.
                    _deathFadeTimer = 0f;
                    ShowDeathVision(true);
                    ApplyDeathVisionAlpha(1f);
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

                    if (!_petalsStarted && _petalStream != null)
                    {
                        _petalsStarted = true;
                        _petalStream.Play();
                    }
                }

                if (_deathFadeTimer > 0f)
                {
                    _deathFadeTimer = Mathf.Max(0f, _deathFadeTimer - deltaTime);
                    float duration = Mathf.Max(0.5f, _config.DeathFadeDuration);
                    float t = Mathf.Clamp01(_deathFadeTimer / duration);
                    _replay.SetFade(t);
                    ApplyDeathVisionAlpha(t);
                    if (_deathFadeTimer <= 0f)
                    {
                        ShowDeathVision(false);
                        _replay.SetFade(0f);
                    }
                }
                else
                {
                    _replay.FadeTowards(0f, 2f, deltaTime);
                }

                PresentDots(null, deltaTime);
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
                    // Every viewing (first, repeat or replay seal) starts from three empty rings.
                    _demoDots.Begin(GuardHead());
                }

                _demoDots.Present(deltaTime, _progress.DemoFrame);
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
            int best = 0;
            int trace = 0;
            int chevrons = 0;
            int attacker = 0;
            bool committed = false;
            _jumpHint = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player == null || !_states.TryGetValue(player.GetInstanceID(), out PlayerState state))
                {
                    continue;
                }

                Vector3 position = player.transform.position;
                best = Mathf.Max(best, PracticeCombo(player, state, position));
                PracticeDodge(player, state, position, deltaTime, ref trace, ref attacker);
                PracticeParry(player, state, position, deltaTime, ref chevrons, ref attacker);
                committed |= state.Dodge != null && state.Dodge.Phase == DrillPhase.Locked;
                committed |= state.Parry != null && (state.Parry.IsJudging || state.Parry.PhaseProgress > 0.6f);
                WatchRubble(player, state, position, deltaTime);
            }

            for (int i = trace; i < _dodgeTraces.Length; i++)
            {
                SetActive(_dodgeTraces[i], false);
            }

            // A reminder never cuts into a strike that is already coming.
            _progress.HoldReplays = committed;

            for (int i = attacker; i < _attackers.Length; i++)
            {
                if (_attackers[i] != null)
                {
                    _attackers[i].Hide();
                }
            }

            for (int i = chevrons; i < _parryChevrons.Length; i++)
            {
                HideParryCue(i);
            }

            for (int i = 0; i < _comboNotches.Length; i++)
            {
                if (_comboNotches[i] != null)
                {
                    _comboNotches[i].enabled = _progress.IsPractising(Lesson.Combo);
                    _comboNotches[i].sharedMaterial = i < best ? _notchOn : _notchOff;
                }
            }
        }

        bool InCourt(Lesson lesson, Vector3 position)
        {
            LessonSettings settings = _config.Settings(lesson);
            return _progress.IsPractising(lesson) && position.z >= settings.TriggerZ && position.z < settings.SeamZ;
        }

        bool InPractice(Lesson lesson, Vector3 position)
        {
            LessonSettings settings = _config.Settings(lesson);
            LessonPhase phase = _progress.PhaseOf(lesson);
            bool watched = phase == LessonPhase.Practising || phase == LessonPhase.Done;
            // Until it is passed the whole court counts: someone waiting at the shut barrier must get the drill too.
            float north = phase == LessonPhase.Done ? settings.PracticeZ.y : settings.SeamZ;
            return watched && position.z >= settings.PracticeZ.x && position.z <= north;
        }

        /// <summary>Returns this player's chain length so far (for the notches).</summary>
        int PracticeCombo(PlayerController player, PlayerState state, Vector3 position)
        {
            ComboEvent result = state.Combo.Observe(player.SwingId, player.CurrentAttack, player.ComboStepIndex, player.IsGrounded);
            if (!InCourt(Lesson.Combo, position))
            {
                return 0;
            }

            switch (result)
            {
                case ComboEvent.Step:
                    _progress.ReportActivity(Lesson.Combo);
                    break;
                case ComboEvent.Reset when !_progress.IsDone(Lesson.Combo):
                    // Pressing too early drops the chain, so a masher only ever repeats the first slash: count the misses.
                    _lastMiss[Lesson.Combo] = player;
                    _progress.ReportMiss(Lesson.Combo, player.GetInstanceID());
                    break;
                case ComboEvent.Finished:
                    _progress.ReportActivity(Lesson.Combo);
                    int id = player.GetInstanceID();
                    bool wasDone = _progress.IsDone(Lesson.Combo);
                    bool partyCompleted = _progress.ReportSuccess(Lesson.Combo, id);
                    string comboLabel = partyCompleted || wasDone
                        ? "Chained!"
                        : $"P{player.PlayerIndex + 1} Chained! Waiting for partner";
                    FloatingText.Spawn(position + Vector3.up * 2.4f, comboLabel, Ivory);
                    if (!wasDone && partyCompleted)
                    {
                        // The finisher breaks the remembered obstruction into petals.
                        Burst(SeamPosition(Lesson.Combo), 40);
                    }

                    return _config.ComboLength;
            }

            return state.Combo.Count;
        }

        void PracticeDodge(PlayerController player, PlayerState state, Vector3 position, float deltaTime, ref int trace, ref int attacker)
        {
            int id = player.GetInstanceID();
            // In 2P, once this player has passed Dodge, their attacker rests while their partner finishes.
            if (_progress.HasPassed(Lesson.Dodge, id) && !_progress.IsDone(Lesson.Dodge))
            {
                state.Dodge = null;
                return;
            }

            // A locked thrust is still judged if the player rolls out of the practice area.
            bool locked = state.Dodge != null && state.Dodge.Phase == DrillPhase.Locked;
            if (!InPractice(Lesson.Dodge, position) && !locked)
            {
                state.Dodge = null;
                return;
            }

            if (state.Dodge == null)
            {
                // Each player's attacker has its own place, so two never strike out of one body.
                state.Dodge = new DodgeDrill(_config, _config.Dodge.Origin + Vector3.right * (player.PlayerIndex * _config.PartnerSpacing));
            }

            if (_progress.Demo == Lesson.Dodge)
            {
                // Paused for the memory; afterwards the drill starts again from a fresh warning.
                state.Dodge = null;
                return;
            }

            DrillResult result = state.Dodge.Tick(deltaTime, position, player.IsRolling);
            switch (result)
            {
                case DrillResult.Passed:
                    FloatingText.Spawn(position + Vector3.up * 2.4f, "Dodge-roll to pass!", Miss);
                    break;
                case DrillResult.PassedWell:
                    _progress.ReportActivity(Lesson.Dodge);
                    int streak = state.Dodge.Streak;
                    int required = state.Dodge.RequiredStreak;
                    if (state.Dodge.IsStreakComplete)
                    {
                        bool completed = _progress.ReportSuccess(Lesson.Dodge, id);
                        string label = completed || _progress.IsDone(Lesson.Dodge)
                            ? $"Rolled clear! ({required}/{required})"
                            : $"P{player.PlayerIndex + 1} Passed! ({required}/{required})";
                        FloatingText.Spawn(position + Vector3.up * 2.4f, label, Ivory);
                        if (completed)
                        {
                            Burst(SeamPosition(Lesson.Dodge), 32);
                        }
                    }
                    else
                    {
                        FloatingText.Spawn(position + Vector3.up * 2.4f, $"Dodged! ({streak}/{required})", Ivory);
                    }

                    break;
                case DrillResult.Missed:
                    Burst(position + Vector3.up, 16);
                    // PT-15: Real non-lethal damage (e.g. 15 HP) when caught by the fast lunge.
                    float currentHp = player.Life != null ? player.Life.Health.Current : 0f;
                    float damage = Mathf.Min(_config.DodgeDamage, Mathf.Max(0f, currentHp - 1f));
                    if (damage > 0f)
                    {
                        player.ReceiveHit(new IncomingHit(damage, state.Dodge.Direction, knockbackSpeed: 3.5f, parryable: false));
                    }

                    FloatingText.Spawn(position + Vector3.up * 2.4f, damage > 0f ? $"Hit! -{Mathf.RoundToInt(damage)} HP" : "Caught!", HurtColor);
                    _lastMiss[Lesson.Dodge] = player;
                    _progress.ReportMiss(Lesson.Dodge, id);
                    break;
            }

            if (trace >= _dodgeTraces.Length || _dodgeTraces[trace] == null)
            {
                return;
            }

            Transform line = _dodgeTraces[trace++];
            DodgeDrill drill = state.Dodge;
            bool visible = drill.Phase != DrillPhase.Cooldown;
            SetActive(line, visible);
            if (visible)
            {
                float width = drill.Phase == DrillPhase.Locked ? _config.DodgeLaneHalfWidth * 2f : 0.22f;
                line.SetPositionAndRotation(drill.Origin + drill.Direction * (drill.Length * 0.5f) + Vector3.up * 0.03f,
                    Quaternion.LookRotation(drill.Direction, Vector3.up));
                line.localScale = new Vector3(width, 0.02f, drill.Length);
            }

            // The attacker starts where the lane begins and lunges rapidly forward when locked!
            if (attacker < _attackers.Length && _attackers[attacker] != null)
            {
                PracticeAttacker who = _attackers[attacker++];
                float frame = drill.Phase == DrillPhase.Aiming ? Mathf.Lerp(0f, DodgeTellFrame, drill.PhaseProgress)
                    : drill.Phase == DrillPhase.Locked ? Mathf.Lerp(DodgeTellFrame, DodgeThrustFrame, drill.PhaseProgress)
                    : DodgeThrustFrame;
                who.Show(who.Clip("DodgeAssassin"), frame, DodgeThrustFrame, drill.AttackerPosition, drill.Direction);
            }
        }

        // Local frames of the memory takes (Art/Blender/OpeningCast/Tutorial/README.md cue sheet).
        const float DodgeTellFrame = 9f;
        const int DodgeThrustFrame = 29;
        const int ParryContactFrame = 18;

        void PracticeParry(PlayerController player, PlayerState state, Vector3 position, float deltaTime, ref int chevrons, ref int attacker)
        {
            int id = player.GetInstanceID();
            // In 2P, once this player has passed Parry, their attacker rests while their partner finishes.
            if (_progress.HasPassed(Lesson.Parry, id) && !_progress.IsDone(Lesson.Parry))
            {
                state.Parry = null;
                return;
            }

            if (!InPractice(Lesson.Parry, position))
            {
                state.Parry = null;
                return;
            }

            if (state.Parry == null)
            {
                state.Parry = new ParryDrill(_config, rehearse: !state.ParryRehearsed);
                state.ParrySide = OpenSide(player);
            }

            if (_progress.Demo == Lesson.Parry)
            {
                // The slower replay plays; the drill waits, then starts a fresh ring (keeping a slower next one).
                state.Parry.Restart();
                return;
            }

            DrillResult result = state.Parry.Tick(deltaTime, player.Parry.Phase == ParryPhase.Active);
            switch (result)
            {
                case DrillResult.Rehearsed:
                    state.ParryRehearsed = true;
                    FloatingText.Spawn(position + Vector3.up * 2.4f, "Like this", Ivory);
                    break;
                case DrillResult.Passed:
                    state.ParryRehearsed = true;
                    _progress.ReportActivity(Lesson.Parry);
                    if (attacker < _attackers.Length && _attackers[attacker] != null)
                    {
                        StarFlash.Spawn(_glintMaterial, _attackers[attacker].BladeTip, 1.2f, 0.3f, StarHue.Gold);
                    }

                    int streak = state.Parry.Streak;
                    int required = state.Parry.RequiredStreak;
                    if (state.Parry.IsStreakComplete)
                    {
                        bool completed = _progress.ReportSuccess(Lesson.Parry, id);
                        string label = completed || _progress.IsDone(Lesson.Parry)
                            ? $"Deflected! ({required}/{required})"
                            : $"P{player.PlayerIndex + 1} Passed! ({required}/{required})";
                        FloatingText.Spawn(position + Vector3.up * 2.4f, label, Ivory);
                        if (completed)
                        {
                            Burst(SeamPosition(Lesson.Parry), 32);
                        }
                    }
                    else
                    {
                        FloatingText.Spawn(position + Vector3.up * 2.4f, $"Parried! ({streak}/{required})", Ivory);
                    }

                    break;
                case DrillResult.TooEarly:
                case DrillResult.TooLate:
                case DrillResult.Missed:
                    FloatingText.Spawn(position + Vector3.up * 2.4f, result == DrillResult.TooEarly ? "Too early"
                        : result == DrillResult.TooLate ? "Too late" : "Missed", Miss);
                    _lastMiss[Lesson.Parry] = player;
                    if (_progress.ReportMiss(Lesson.Parry, id))
                    {
                        state.Parry.SlowNext();
                    }

                    break;
            }

            if (attacker >= _attackers.Length || _attackers[attacker] == null || chevrons >= _parryChevrons.Length)
            {
                return;
            }

            // The attacker comes in from the side, as in the memory, so the player's body never hides the blade. It meets
            // them at contact (frame 18 of the take).
            PracticeAttacker who = _attackers[attacker++];
            bool visible = state.Parry.Phase != DrillPhase.Cooldown;
            if (!visible && state.Parry.PhaseProgress <= 0f && !state.Parry.IsJudging)
            {
                state.ParrySide = OpenSide(player);
            }

            Vector3 toward = new Vector3(ParryApproach.x * state.ParrySide, 0f, ParryApproach.y).normalized;
            float frame = visible ? Mathf.Lerp(0f, ParryContactFrame, state.Parry.PhaseProgress) : ParryContactFrame + 6f;
            who.Show(who.Clip("ParryAssassin"), frame, ParryContactFrame, position + toward * 1.7f, -toward);
            ShowParryCue(chevrons++, visible, who.BladeTip, state.Parry);
        }

        /// <summary>The side away from a partner, so two attackers never crowd in between; the right for someone alone.</summary>
        float OpenSide(PlayerController player)
        {
            foreach (PlayerController other in _joinManager.Players)
            {
                if (other != null && other != player && InPractice(Lesson.Parry, other.transform.position))
                {
                    float apart = player.transform.position.x - other.transform.position.x;
                    return Mathf.Abs(apart) > 0.01f ? Mathf.Sign(apart) : player.PlayerIndex == 0 ? -1f : 1f;
                }
            }

            return 1f;
        }

        /// <summary>Where the parry attacker comes from: mostly the side, a little behind (x, z).</summary>
        static readonly Vector2 ParryApproach = new Vector2(0.85f, 0.5f);

        /// <summary>Two chevrons close on the blade over the wind-up, then it glints: that is the moment to parry.</summary>
        void ShowParryCue(int index, bool visible, Vector3 blade, ParryDrill drill)
        {
            if (!visible)
            {
                HideParryCue(index);
                return;
            }

            Transform cue = _parryChevrons[index];
            SetActive(cue, true);
            Camera view = Camera.main;
            cue.SetPositionAndRotation(blade, view != null ? view.transform.rotation : Quaternion.identity);
            float gap = Mathf.Lerp(ChevronGap.x, ChevronGap.y, drill.PhaseProgress);
            cue.GetChild(0).localPosition = Vector3.left * gap;
            cue.GetChild(1).localPosition = Vector3.right * gap;
            ParryCue.Show(_glints[index], blade, drill.TimeToContact, _config.ParryCueTime);
        }

        /// <summary>From the blade to each chevron, as the wind-up starts and at contact (m).</summary>
        static readonly Vector2 ChevronGap = new Vector2(1.7f, 0.45f);

        void HideParryCue(int index)
        {
            SetActive(_parryChevrons[index], false);
            _glints[index].Hide();
        }

        void WatchRubble(PlayerController player, PlayerState state, Vector3 position, float deltaTime)
        {
            bool shortOfIt = !_progress.IsDone(Lesson.Pursuit) && _progress.PhaseOf(Lesson.Pursuit) != LessonPhase.Waiting
                && position.z > _config.RubbleZ - 1.8f && position.z < _config.RubbleZ;
            // Stopped at the rubble: barely moving (pushing into it counts as stopped).
            Vector3 moved = position - state.LastPosition;
            moved.y = 0f;
            state.LastPosition = position;
            bool still = moved.magnitude < 0.5f * deltaTime;
            state.StuckTime = shortOfIt && still ? state.StuckTime + deltaTime : 0f;
            if (state.StuckTime >= _config.RubbleStuckTime)
            {
                _jumpHint = true;
                _lastMiss[Lesson.Pursuit] = player;
            }
        }

        // ---- Seams and effects ------------------------------------------------------------------------------------

        void UpdateSeams(float deltaTime)
        {
            Lesson[] lessons = { Lesson.Combo, Lesson.Dodge, Lesson.Parry };
            for (int i = 0; i < _seams.Length && i < lessons.Length; i++)
            {
                GameObject seam = _seams[i];
                if (seam == null || !seam.activeSelf || !_progress.IsSeamOpen(lessons[i]))
                {
                    continue;
                }

                // Fades as it opens; the way on is clear at once.
                foreach (Collider blocker in seam.GetComponentsInChildren<Collider>())
                {
                    blocker.enabled = false;
                }

                Vector3 scale = seam.transform.localScale;
                scale.y = Mathf.MoveTowards(scale.y, 0f, deltaTime * 3f);
                seam.transform.localScale = scale;
                if (scale.y <= 0.01f)
                {
                    seam.SetActive(false);
                }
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

        Vector3 SeamPosition(Lesson lesson)
        {
            LessonSettings settings = _config.Settings(lesson);
            return new Vector3(0f, 1f, settings.SeamZ);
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

        void HideCues()
        {
            foreach (Transform cue in _dodgeTraces)
            {
                SetActive(cue, false);
            }

            for (int i = 0; i < _parryChevrons.Length; i++)
            {
                HideParryCue(i);
            }
        }

        static void SetActive(Component component, bool active)
        {
            if (component != null && component.gameObject.activeSelf != active)
            {
                component.gameObject.SetActive(active);
            }
        }

        // ---- Hints ------------------------------------------------------------------------------------------------

        void UpdateHint()
        {
            if (_hint == null)
            {
                return;
            }

            _text.Clear();
            if (_jumpHint)
            {
                Line(Gamepad(Lesson.Pursuit) ? "A — Jump over the rubble" : "Space — Jump over the rubble");
            }

            if (_progress.HintVisible(Lesson.Combo) && !_progress.IsDone(Lesson.Combo))
            {
                Line((Gamepad(Lesson.Combo) ? "X" : "J or left click") + " — three light strikes, each as the last one ends" + CoopTag(Lesson.Combo));
            }
            else if (IsBeingPractised(Lesson.Combo) && _progress.ActivePlayerCount > 1 && _progress.PassedCount(Lesson.Combo) > 0 && !_progress.IsDone(Lesson.Combo))
            {
                Line((Gamepad(Lesson.Combo) ? "X" : "J") + " — light 3-hit chain" + CoopTag(Lesson.Combo));
            }

            // Dodge and parry name their key and 3-in-a-row streak requirement from the first try.
            if (!_progress.IsDone(Lesson.Dodge) && (_progress.HintVisible(Lesson.Dodge) || IsBeingPractised(Lesson.Dodge)))
            {
                Line(KeyFor(Lesson.Dodge, "Shift", "Left trigger") + $" — dodge-roll {_config.DodgeRequiredStreak} lunges in a row" + CoopTag(Lesson.Dodge));
            }

            if (!_progress.IsDone(Lesson.Parry) && (_progress.HintVisible(Lesson.Parry) || IsBeingPractised(Lesson.Parry)))
            {
                Line(KeyFor(Lesson.Parry, "L", "B") + $" — parry {_config.ParryRequiredStreak} strikes in a row on the flash" + CoopTag(Lesson.Parry));
            }

            string words = _text.ToString();
            if (_hint.Shown != words)
            {
                _hint.Show(words);
            }
        }

        /// <summary>Someone is at this lesson's drill, it isn't passed yet, and its memory isn't playing.</summary>
        bool IsBeingPractised(Lesson lesson)
        {
            if (!_progress.IsPractising(lesson) || _progress.Demo == lesson)
            {
                return false;
            }

            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && InPractice(lesson, player.transform.position))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The key or button for everyone at this lesson's drill; both when they use different devices.</summary>
        string KeyFor(Lesson lesson, string keyboard, string gamepad)
        {
            bool anyKeyboard = false;
            bool anyGamepad = false;
            foreach (PlayerController player in _joinManager.Players)
            {
                if (player != null && InPractice(lesson, player.transform.position))
                {
                    bool pad = AwakeningDirector.UsesGamepad(player);
                    anyGamepad |= pad;
                    anyKeyboard |= !pad;
                }
            }

            if (anyKeyboard && anyGamepad)
            {
                return keyboard + " / " + gamepad;
            }

            return anyGamepad || !anyKeyboard && Gamepad(lesson) ? gamepad : keyboard;
        }

        /// <summary>Shows co-op completion count when 2 players are active.</summary>
        string CoopTag(Lesson lesson)
        {
            int active = _progress.ActivePlayerCount;
            if (active <= 1)
            {
                return "";
            }

            return $" ({_progress.PassedCount(lesson)}/{active} players)";
        }

        void Line(string line)
        {
            if (_text.Length > 0)
            {
                _text.Append('\n');
            }

            _text.Append(line);
        }

        bool Gamepad(Lesson lesson)
        {
            PlayerController player = _lastMiss.TryGetValue(lesson, out PlayerController missed) && missed != null
                ? missed
                : _joinManager.Players.Count > 0 ? _joinManager.Players[0] : null;
            return AwakeningDirector.UsesGamepad(player);
        }
    }
}
