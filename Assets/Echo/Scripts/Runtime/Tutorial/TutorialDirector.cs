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
            public float SealTime;
            public bool SealUsed;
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

        public TutorialProgress Progress => _progress;
        public MemoryReplay Replay => _replay;
        public bool DeathVisionShowing => _deathVision.Length > 0 && _deathVision[0] != null && _deathVision[0].activeSelf;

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
                    // The pear tree where the guard really died, over the street for a moment.
                    ShowDeathVision(true);
                }
            }
            else
            {
                if (_progress.DemoEndedThisTick == Lesson.Death)
                {
                    // The picture breaks at the cut; only the metallic echo is left.
                    _replay.SetFade(0f);
                    ShowDeathVision(false);

                    if (!_petalsStarted && _petalStream != null)
                    {
                        _petalsStarted = true;
                        _petalStream.Play();
                    }
                }

                _replay.FadeTowards(0f, 2f, deltaTime);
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
                UseReplaySeals(state, position, deltaTime);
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
                    bool first = !_progress.IsDone(Lesson.Combo);
                    _progress.ReportSuccess(Lesson.Combo);
                    FloatingText.Spawn(position + Vector3.up * 2.4f, "Chained!", Ivory);
                    if (first)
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
                    FloatingText.Spawn(position + Vector3.up * 2.4f, "Out of the line", Ivory);
                    _progress.ReportSuccess(Lesson.Dodge);
                    break;
                case DrillResult.PassedWell:
                    FloatingText.Spawn(position + Vector3.up * 2.4f, "Rolled clear!", Ivory);
                    _progress.ReportSuccess(Lesson.Dodge);
                    break;
                case DrillResult.Missed:
                    Burst(position + Vector3.up, 12);
                    FloatingText.Spawn(position + Vector3.up * 2.4f, "Still in the line", Miss);
                    _lastMiss[Lesson.Dodge] = player;
                    _progress.ReportMiss(Lesson.Dodge, player.GetInstanceID());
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
                float width = drill.Phase == DrillPhase.Locked ? _config.DodgeLaneHalfWidth * 2f : 0.15f;
                line.SetPositionAndRotation(drill.Origin + drill.Direction * (drill.Length * 0.5f) + Vector3.up * 0.03f,
                    Quaternion.LookRotation(drill.Direction, Vector3.up));
                line.localScale = new Vector3(width, 0.02f, drill.Length);
            }

            // The attacker stands where the lane starts: wind-up while it aims, the thrust once locked (frames 9 to 29
            // of the Dodge take, the same 20 frames as the strike delay), held briefly after.
            if (attacker < _attackers.Length && _attackers[attacker] != null)
            {
                PracticeAttacker who = _attackers[attacker++];
                float frame = drill.Phase == DrillPhase.Aiming ? Mathf.Lerp(0f, DodgeTellFrame, drill.PhaseProgress)
                    : drill.Phase == DrillPhase.Locked ? Mathf.Lerp(DodgeTellFrame, DodgeThrustFrame, drill.PhaseProgress)
                    : DodgeThrustFrame;
                who.Show(who.Clip("DodgeAssassin"), frame, DodgeThrustFrame, drill.Origin - drill.Direction * 0.8f, drill.Direction);
            }
        }

        // Local frames of the memory takes (Art/Blender/OpeningCast/Tutorial/README.md cue sheet).
        const float DodgeTellFrame = 9f;
        const int DodgeThrustFrame = 29;
        const int ParryContactFrame = 18;

        void PracticeParry(PlayerController player, PlayerState state, Vector3 position, float deltaTime, ref int chevrons, ref int attacker)
        {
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
                    FloatingText.Spawn(position + Vector3.up * 2.4f, "Deflected!", Ivory);
                    if (attacker < _attackers.Length && _attackers[attacker] != null)
                    {
                        StarFlash.Spawn(_glintMaterial, _attackers[attacker].BladeTip, 1.2f, 0.3f, StarHue.Gold);
                    }

                    _progress.ReportSuccess(Lesson.Parry);
                    break;
                case DrillResult.TooEarly:
                case DrillResult.TooLate:
                case DrillResult.Missed:
                    FloatingText.Spawn(position + Vector3.up * 2.4f, result == DrillResult.TooEarly ? "Too early"
                        : result == DrillResult.TooLate ? "Too late" : "Missed", Miss);
                    _lastMiss[Lesson.Parry] = player;
                    if (_progress.ReportMiss(Lesson.Parry, player.GetInstanceID()))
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

        void UseReplaySeals(PlayerState state, Vector3 position, float deltaTime)
        {
            foreach (Lesson lesson in new[] { Lesson.Combo, Lesson.Dodge, Lesson.Parry })
            {
                Vector3 seal = _config.Settings(lesson).ReplaySeal;
                var flat = new Vector2(position.x - seal.x, position.z - seal.z);
                if (flat.magnitude > _config.ReplaySealRadius || !_progress.IsPractising(lesson))
                {
                    continue;
                }

                state.SealTime += deltaTime;
                if (!state.SealUsed && state.SealTime >= _config.ReplaySealTime && _progress.Demo == null)
                {
                    state.SealUsed = true;
                    _progress.RequestReplay(lesson);
                }

                return;
            }

            state.SealTime = 0f;
            state.SealUsed = false;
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
                Line(Gamepad(Lesson.Pursuit) ? "A to jump, or go round" : "Space to jump, or go round");
            }

            if (_progress.HintVisible(Lesson.Combo) && !_progress.IsDone(Lesson.Combo))
            {
                Line((Gamepad(Lesson.Combo) ? "X" : "J or left click") + " — three light strikes, each as the last one ends" + OrWalkOn(Lesson.Combo));
            }

            // Dodge and parry name their key from the first try; after two misses they say more.
            if (_progress.HintVisible(Lesson.Dodge) && !_progress.IsDone(Lesson.Dodge))
            {
                Line("Step or roll (" + KeyFor(Lesson.Dodge, "Shift", "left trigger") + ") out of the line" + OrWalkOn(Lesson.Dodge));
            }
            else if (IsBeingPractised(Lesson.Dodge))
            {
                Line(KeyFor(Lesson.Dodge, "Shift", "Left trigger") + " — roll out of the line");
            }

            if (_progress.HintVisible(Lesson.Parry) && !_progress.IsDone(Lesson.Parry))
            {
                Line("Parry (" + KeyFor(Lesson.Parry, "L", "B") + ") on the flash, just before the blade lands" + OrWalkOn(Lesson.Parry));
            }
            else if (IsBeingPractised(Lesson.Parry))
            {
                Line(KeyFor(Lesson.Parry, "L", "B") + " — parry on the flash");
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

        /// <summary>Only once the way really is open.</summary>
        string OrWalkOn(Lesson lesson) => _progress.IsSeamOpen(lesson) ? " — or walk on" : "";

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
