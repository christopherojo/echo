using System.Collections.Generic;
using UnityEngine;

namespace Echo.Tutorial
{
    public enum LessonPhase
    {
        /// <summary>Nobody has reached the trigger yet.</summary>
        Waiting,

        /// <summary>Triggered; its memory waits for the party, or for another memory to finish.</summary>
        Queued,

        /// <summary>Its memory is playing.</summary>
        Demonstrating,

        /// <summary>Players can practise (they also may while it plays).</summary>
        Practising,

        Done,
    }

    /// <summary>One player as the tutorial sees them this tick.</summary>
    public readonly struct TutorialPlayer
    {
        public readonly int Id;
        public readonly Vector3 Position;

        /// <summary>Moved without walking (respawn, test teleport): never a crossing.</summary>
        public readonly bool Teleported;

        public TutorialPlayer(int id, Vector3 position, bool teleported)
        {
            Id = id;
            Position = position;
            Teleported = teleported;
        }
    }

    /// <summary>
    /// The order of the stretch from the first arch to the Fractured Bridge, in plain C#: which memory plays when, on
    /// one clock (never two at once), who has seen it, when each lesson is passed, which seams are open, which
    /// checkpoints were reached and when the lesson hints show. Per-player drills report to it.
    /// </summary>
    public sealed class TutorialProgress
    {
        static readonly Lesson[] Order = { Lesson.Pursuit, Lesson.Combo, Lesson.Dodge, Lesson.Parry, Lesson.Death };

        sealed class State
        {
            public LessonPhase Phase;
            public bool SeamOpen;
            public bool Hint;
            public int Demos;
            public float IdleTime;
            public float QueuedTime;
            public bool Replay;

            /// <summary>The replay is for somebody who failed several times running: it doesn't wait for their drill, and is slower.</summary>
            public bool Urgent;

            /// <summary>Everybody is to see it again. It may still have to wait while somebody gets to see their own.</summary>
            public bool ForAll;

            /// <summary>From three players on: whose own the urgent replay will be. The others' drills go on.</summary>
            public readonly HashSet<int> Learners = new HashSet<int>();
            public readonly HashSet<int> Watched = new HashSet<int>();
            public readonly HashSet<int> Passed = new HashSet<int>();
            public readonly Dictionary<int, int> Misses = new Dictionary<int, int>();
            public readonly Dictionary<int, int> Running = new Dictionary<int, int>();
        }

        readonly TutorialConfig _config;
        readonly float[] _durations;
        readonly State[] _states;
        readonly Dictionary<int, Vector3> _last = new Dictionary<int, Vector3>();
        readonly List<int> _gone = new List<int>();

        /// <summary>Up to so many, a memory that comes back stops everybody's drill.</summary>
        const int Pair = 2;

        /// <summary>Whose own the playing memory is; nobody in it: it is for all.</summary>
        readonly HashSet<int> _learners = new HashSet<int>();
        readonly List<int> _reachedThisTick = new List<int>();
        float _demoTime;
        float _previousDemoFrame = -1f;
        bool _pursuitPending;

        /// <param name="durations">Length of each lesson's take (s), indexed by <see cref="Lesson"/>.</param>
        public TutorialProgress(TutorialConfig config, float[] durations)
        {
            _config = config;
            _durations = durations;
            _states = new State[Order.Length];
            for (int i = 0; i < _states.Length; i++)
            {
                _states[i] = new State();
            }
        }

        /// <summary>The memory playing now, or null.</summary>
        public Lesson? Demo { get; private set; }

        /// <summary>The playing memory came back for some of them only: the others go on with their drills beside it.</summary>
        public bool IsOwnMemory => Demo != null && _learners.Count > 0;

        /// <summary>This lesson's memory plays now, and for this one of them: their drill waits for it.</summary>
        public bool IsShownTo(Lesson lesson, int id) => Demo == lesson && (_learners.Count == 0 || _learners.Contains(id));

        /// <summary>Local time of the playing memory (s).</summary>
        public float DemoTime => _demoTime;

        public float DemoFrame => _demoTime * _config.Fps;

        /// <summary>Speed of the playing memory (slower for a replay after several misses running).</summary>
        public float DemoSpeed { get; private set; } = 1f;

        /// <summary>The playing memory just ended (this tick).</summary>
        public Lesson? DemoEndedThisTick { get; private set; }

        /// <summary>A memory started this tick.</summary>
        public Lesson? DemoStartedThisTick { get; private set; }

        /// <summary>Highest checkpoint index reached (0-based into the config list), -1 for none.</summary>
        public int CheckpointReached { get; private set; } = -1;

        /// <summary>Checkpoint indices reached this tick, in order.</summary>
        public IReadOnlyList<int> CheckpointsReachedThisTick => _reachedThisTick;

        public LessonPhase PhaseOf(Lesson lesson) => _states[(int)lesson].Phase;
        public bool IsDone(Lesson lesson) => _states[(int)lesson].Phase == LessonPhase.Done;

        /// <summary>The lesson's way on is open: passed, or somebody is beyond them all and no curtain may hang between them and the camera.</summary>
        public bool IsSeamOpen(Lesson lesson) => _states[(int)lesson].SeamOpen || IsTriggered(Lesson.Death);

        public bool HintVisible(Lesson lesson) => _states[(int)lesson].Hint;

        /// <summary>Set while somebody is at a drill that shows itself what to do: a memory would only take their attacker away.</summary>
        public bool HoldReplays { get; set; }
        public int DemoCount(Lesson lesson) => _states[(int)lesson].Demos;
        public bool HasWatched(Lesson lesson, int id) => _states[(int)lesson].Watched.Contains(id);
        public bool HasPassed(Lesson lesson, int id) => _states[(int)lesson].Passed.Contains(id);
        public int PassedCount(Lesson lesson)
        {
            HashSet<int> passed = _states[(int)lesson].Passed;
            if (_last.Count == 0)
            {
                return passed.Count;
            }

            int count = 0;
            foreach (int id in _last.Keys)
            {
                if (passed.Contains(id))
                {
                    count++;
                }
            }

            return count;
        }

        public int ActivePlayerCount => _last.Count;
        public int MissesOf(Lesson lesson, int id) => _states[(int)lesson].Misses.TryGetValue(id, out int misses) ? misses : 0;

        /// <summary>Practice runs for this lesson: triggered, not the pursuit or the death.</summary>
        public bool IsPractising(Lesson lesson)
        {
            LessonPhase phase = PhaseOf(lesson);
            return lesson != Lesson.Pursuit && lesson != Lesson.Death && phase != LessonPhase.Waiting;
        }

        /// <summary>True if the playing memory crossed <paramref name="frame"/> this tick (skipped frames still count).</summary>
        public bool CrossedFrame(int frame)
        {
            return Demo != null && _previousDemoFrame < frame && DemoFrame >= frame;
        }

        /// <summary>
        /// The party goes on from a checkpoint of the way. What everybody had passed is passed, and so is what lies behind them
        /// altogether; in whose court they stand, that lesson begins, as they won't cross its line again.
        /// </summary>
        /// <param name="done">One bit for each lesson that was done.</param>
        public void Restore(int done, int checkpoint)
        {
            CheckpointReached = Mathf.Min(checkpoint, _config.Checkpoints.Length - 1);
            float z = CheckpointReached >= 0 ? _config.Checkpoints[CheckpointReached].z : float.NegativeInfinity;
            foreach (Lesson lesson in Order)
            {
                LessonSettings settings = _config.Settings(lesson);
                if ((done & 1 << (int)lesson) != 0)
                {
                    Complete(lesson);
                }
                else if (settings.TriggerZ <= z)
                {
                    if (System.Array.IndexOf(Practised, lesson) >= 0 && settings.SeamZ > z)
                    {
                        _states[(int)lesson].Phase = LessonPhase.Queued;
                    }
                    else
                    {
                        Complete(lesson);
                    }
                }
            }
        }

        /// <param name="openingComplete">The first arch is done (Awakening's flag).</param>
        /// <param name="stageBusy">Something else is still on stage (the opening guide fading out).</param>
        public void Tick(float deltaTime, IReadOnlyList<TutorialPlayer> players, bool openingComplete, bool stageBusy)
        {
            DemoEndedThisTick = null;
            DemoStartedThisTick = null;
            _reachedThisTick.Clear();
            if (deltaTime <= 0f)
            {
                return;
            }

            for (int i = 0; i < players.Count; i++)
            {
                TutorialPlayer player = players[i];
                bool known = _last.TryGetValue(player.Id, out Vector3 previous);
                if (known && !player.Teleported)
                {
                    CheckCrossings(player.Id, previous.z, player.Position.z, openingComplete);
                }

                _last[player.Id] = player.Position;
            }

            if (openingComplete && _pursuitPending && PhaseOf(Lesson.Pursuit) == LessonPhase.Waiting)
            {
                // Someone walked past the trigger before the whole party was through the first arch.
                _states[(int)Lesson.Pursuit].Phase = LessonPhase.Queued;
            }

            ForgetLeavers(players);
            AdvanceDemo(deltaTime);
            StartQueued(deltaTime, players, stageBusy);
            AdvanceIdle(deltaTime, players);
        }

        void CheckCrossings(int id, float from, float to, bool openingComplete)
        {
            if (to <= from)
            {
                return;
            }

            foreach (Lesson lesson in Order)
            {
                State state = _states[(int)lesson];
                float trigger = _config.Settings(lesson).TriggerZ;
                if (from >= trigger || to < trigger)
                {
                    continue;
                }

                if (lesson == Lesson.Pursuit && !openingComplete)
                {
                    _pursuitPending = true;
                    continue;
                }

                if (state.Phase == LessonPhase.Waiting)
                {
                    state.Phase = LessonPhase.Queued;
                }
                else if (state.Phase != LessonPhase.Queued && Demo != lesson && !state.Watched.Contains(id) && !state.Replay && !IsOver(lesson))
                {
                    // Someone sprinted ahead: replay for the slower player when they arrive.
                    state.Replay = state.ForAll = true;
                }
            }

            if (from < _config.PursuitDoneZ && to >= _config.PursuitDoneZ && IsTriggered(Lesson.Pursuit))
            {
                ReportSuccess(Lesson.Pursuit, id);
            }

            for (int i = CheckpointReached + 1; i < _config.Checkpoints.Length; i++)
            {
                float z = _config.Checkpoints[i].z;
                if (from < z && to >= z)
                {
                    CheckpointReached = i;
                    _reachedThisTick.Add(i);
                }
            }
        }

        /// <summary>A drill everybody has passed: neither its memory nor its attacker comes back.</summary>
        bool IsOver(Lesson lesson) => IsDone(lesson) && System.Array.IndexOf(Practised, lesson) >= 0;

        bool IsTriggered(Lesson lesson) => PhaseOf(lesson) != LessonPhase.Waiting;

        void ForgetLeavers(IReadOnlyList<TutorialPlayer> players)
        {
            _gone.Clear();
            foreach (int id in _last.Keys)
            {
                bool present = false;
                for (int i = 0; i < players.Count; i++)
                {
                    present |= players[i].Id == id;
                }

                if (!present)
                {
                    _gone.Add(id);
                }
            }

            foreach (int id in _gone)
            {
                _last.Remove(id);
                foreach (State state in _states)
                {
                    state.Misses.Remove(id);
                    state.Running.Remove(id);
                    state.Passed.Remove(id);
                    if (state.Learners.Remove(id) && state.Learners.Count == 0)
                    {
                        state.Urgent = false;
                        state.Replay = state.ForAll;
                    }
                }
            }

            if (_gone.Count > 0 && _last.Count > 0)
            {
                foreach (Lesson lesson in Order)
                {
                    if (lesson != Lesson.Death && IsTriggered(lesson) && !IsDone(lesson) && AllActivePlayersPassed(lesson))
                    {
                        Complete(lesson);
                    }
                }
            }
        }

        void AdvanceDemo(float deltaTime)
        {
            if (Demo == null)
            {
                return;
            }

            Lesson lesson = Demo.Value;
            _previousDemoFrame = DemoFrame;
            _demoTime += deltaTime * DemoSpeed;
            if (_demoTime < DurationOf(lesson))
            {
                return;
            }

            _demoTime = DurationOf(lesson);
            DemoEndedThisTick = lesson;
            Demo = null;
            DemoSpeed = 1f;
            State state = _states[(int)lesson];
            if (lesson == Lesson.Death)
            {
                Complete(Lesson.Death);
            }
            else if (state.Phase == LessonPhase.Demonstrating)
            {
                state.Phase = LessonPhase.Practising;
            }

            state.IdleTime = 0f;
        }

        void StartQueued(float deltaTime, IReadOnlyList<TutorialPlayer> players, bool stageBusy)
        {
            foreach (Lesson lesson in Order)
            {
                State state = _states[(int)lesson];
                bool wantsFirst = state.Phase == LessonPhase.Queued;
                bool wantsReplay = state.Replay && state.Phase != LessonPhase.Queued;
                if (!wantsFirst && !wantsReplay || !wantsFirst && HoldReplays && !state.Urgent)
                {
                    continue;
                }

                if (Demo != null || stageBusy)
                {
                    // Never two memories at once.
                    return;
                }

                state.QueuedTime += deltaTime;
                float trigger = _config.Settings(lesson).TriggerZ;
                if (wantsFirst && state.QueuedTime < _config.PartyWait && Trailing(players) < trigger - _config.PartyNearby)
                {
                    // Wait for the party to come close, but not for long.
                    return;
                }

                float speed = state.Urgent && !wantsFirst ? 1f / _config.ReplaySlowFactor : 1f;
                bool own = state.Urgent && !wantsFirst && state.Learners.Count > 0;
                _learners.Clear();
                if (own)
                {
                    _learners.UnionWith(state.Learners);
                }

                // Somebody's own doesn't stand for a reminder that waits for everybody.
                state.ForAll &= own;
                state.Replay = state.ForAll;
                state.Urgent = false;
                state.Learners.Clear();
                state.QueuedTime = 0f;
                if (wantsFirst)
                {
                    state.Phase = LessonPhase.Demonstrating;
                }

                Begin(lesson, players, speed);
                return;
            }
        }

        void Begin(Lesson lesson, IReadOnlyList<TutorialPlayer> players, float speed)
        {
            State state = _states[(int)lesson];
            Demo = lesson;
            DemoStartedThisTick = lesson;
            DemoSpeed = speed;
            _demoTime = 0f;
            _previousDemoFrame = -1f;
            state.Demos++;
            float trigger = _config.Settings(lesson).TriggerZ;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Position.z >= trigger - _config.PartyNearby)
                {
                    state.Watched.Add(players[i].Id);
                }
            }
        }

        public static readonly Lesson[] Practised = { Lesson.Combo, Lesson.Dodge, Lesson.Parry };

        /// <summary>
        /// Reminders: while someone is in a court still being practised and nothing has progressed for
        /// <see cref="TutorialConfig.ReminderIdle"/> seconds (counted from the end of the last viewing), the memory comes
        /// back, unless a drill holds it (<see cref="HoldReplays"/>). Only real progress (a new combo step) resets the wait; idling, wandering and misses never put it off.
        /// After two viewings the hint shows too. It stops once the lesson is passed or nobody is in the court.
        /// </summary>
        void AdvanceIdle(float deltaTime, IReadOnlyList<TutorialPlayer> players)
        {
            foreach (Lesson lesson in Practised)
            {
                State state = _states[(int)lesson];
                if (state.Phase != LessonPhase.Practising || Demo != null || state.Replay)
                {
                    continue;
                }

                if (!AnyoneInCourt(lesson, players))
                {
                    state.IdleTime = 0f;
                    continue;
                }

                state.IdleTime += deltaTime;
                if (state.IdleTime < _config.ReminderIdle)
                {
                    continue;
                }

                state.IdleTime = 0f;
                state.Replay = state.ForAll = true;
                if (state.Demos >= 2)
                {
                    state.Hint = true;
                }
            }
        }

        bool AnyoneInCourt(Lesson lesson, IReadOnlyList<TutorialPlayer> players)
        {
            LessonSettings settings = _config.Settings(lesson);
            for (int i = 0; i < players.Count; i++)
            {
                float z = players[i].Position.z;
                if (z >= settings.TriggerZ && (settings.SeamZ < 0f || z < settings.SeamZ))
                {
                    return true;
                }
            }

            return false;
        }

        static float Trailing(IReadOnlyList<TutorialPlayer> players)
        {
            float trailing = float.PositiveInfinity;
            for (int i = 0; i < players.Count; i++)
            {
                trailing = Mathf.Min(trailing, players[i].Position.z);
            }

            return trailing;
        }

        float DurationOf(Lesson lesson)
        {
            return _durations != null && (int)lesson < _durations.Length ? _durations[(int)lesson] : 1f;
        }

        /// <summary>A player did something real toward the lesson (a light swing for the combo).</summary>
        public void ReportActivity(Lesson lesson)
        {
            State state = _states[(int)lesson];
            state.IdleTime = 0f;
            state.Hint = false;
        }

        /// <summary>This player did it right: what they missed before no longer counts as in a row.</summary>
        public void ReportActivity(Lesson lesson, int id)
        {
            ReportActivity(lesson);
            _states[(int)lesson].Running.Remove(id);
        }

        /// <summary>Marks every currently active player as having passed (convenience overload for solo / tests).</summary>
        public void ReportSuccess(Lesson lesson)
        {
            if (!IsTriggered(lesson))
            {
                return;
            }

            State state = _states[(int)lesson];
            foreach (int id in _last.Keys)
            {
                state.Passed.Add(id);
            }

            Complete(lesson);
        }

        /// <summary>
        /// Records that player <paramref name="playerId"/> passed <paramref name="lesson"/>. In 2P co-op, BOTH
        /// active players must pass before the lesson completes and its seam opens (PT-15).
        /// Returns true if this call completed the lesson for the party.
        /// </summary>
        public bool ReportSuccess(Lesson lesson, int playerId)
        {
            if (!IsTriggered(lesson))
            {
                return false;
            }

            State state = _states[(int)lesson];
            state.Passed.Add(playerId);
            state.IdleTime = 0f;
            if (AllActivePlayersPassed(lesson))
            {
                Complete(lesson);
                return true;
            }

            return false;
        }

        /// <summary>It is passed by everybody who plays, whatever they had managed of it, also if it hasn't begun yet (N376).</summary>
        public void Pass(Lesson lesson)
        {
            _states[(int)lesson].Passed.UnionWith(_last.Keys);
            Complete(lesson);
        }

        bool AllActivePlayersPassed(Lesson lesson)
        {
            State state = _states[(int)lesson];
            if (_last.Count == 0)
            {
                return state.Passed.Count > 0;
            }

            foreach (int id in _last.Keys)
            {
                if (!state.Passed.Contains(id))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// A player missed. After enough misses they get a helpful binding-aware hint. Whoever fails a dodge or a parry
        /// <see cref="TutorialConfig.MissesForReplay"/> times in a row is shown its memory again, slower, every time (N274). For one and two that stops the drill for both;
        /// from three on it is that player's own (<see cref="IsShownTo"/>), or with four somebody's misses would stop everybody all the time. The seam stays closed until every active player actually passes the lesson (PT-15).
        /// Returns true when this miss showed the hint.
        /// </summary>
        public bool ReportMiss(Lesson lesson, int id)
        {
            State state = _states[(int)lesson];
            int misses = MissesOf(lesson, id) + 1;
            state.Misses[id] = misses;
            if (lesson == Lesson.Dodge || lesson == Lesson.Parry)
            {
                state.Running.TryGetValue(id, out int running);
                state.Running[id] = ++running;
                if (running >= _config.MissesForReplay && Demo == null)
                {
                    if (_last.Count > Pair)
                    {
                        state.Running.Remove(id);
                        state.Learners.Add(id);
                    }
                    else
                    {
                        state.Running.Clear();
                        state.ForAll = true;
                    }

                    state.Replay = state.Urgent = true;
                }
            }

            if (misses != (lesson == Lesson.Combo ? _config.ComboMissesForHint : _config.MissesForHint))
            {
                return false;
            }

            state.Hint = true;
            return true;
        }

        /// <summary>Someone stood on the lesson's replay seal.</summary>
        public void RequestReplay(Lesson lesson)
        {
            if (IsTriggered(lesson) && Demo == null)
            {
                _states[(int)lesson].Replay = _states[(int)lesson].ForAll = true;
            }
        }

        /// <summary>The hint was acted on (progress made).</summary>
        public void ClearHint(Lesson lesson)
        {
            _states[(int)lesson].Hint = false;
        }

        void Complete(Lesson lesson)
        {
            State state = _states[(int)lesson];
            state.Phase = LessonPhase.Done;
            state.SeamOpen = true;
            state.Hint = false;
            if (IsOver(lesson))
            {
                state.Replay = state.Urgent = state.ForAll = false;
                state.Learners.Clear();
            }
        }
    }
}
