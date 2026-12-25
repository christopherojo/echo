using Echo.Combat;
using UnityEngine;

namespace Echo.Tutorial
{
    public enum ComboEvent
    {
        None,

        /// <summary>A swing continued the chain (<see cref="ComboChain.Count"/> says how far).</summary>
        Step,

        /// <summary>The partial chain broke; only it is cleared.</summary>
        Reset,

        /// <summary>The finisher landed in an unbroken chain.</summary>
        Finished,
    }

    /// <summary>
    /// One player's light chain, read from their real swings: each new SwingId must be a grounded Light swing with
    /// the next ComboStepIndex (0, 1, 2). Raw presses are never counted, so it follows the game's own timing and buffering.
    /// </summary>
    public sealed class ComboChain
    {
        readonly int _length;
        int _lastSwing;

        public ComboChain(int length, int currentSwingId)
        {
            _length = Mathf.Max(1, length);
            _lastSwing = currentSwingId;
        }

        /// <summary>Swings so far in the current chain.</summary>
        public int Count { get; private set; }

        public ComboEvent Observe(int swingId, AttackKind kind, int stepIndex, bool grounded)
        {
            if (swingId == _lastSwing)
            {
                return ComboEvent.None;
            }

            _lastSwing = swingId;
            if (kind != AttackKind.Light || !grounded)
            {
                return Break();
            }

            if (stepIndex == Count)
            {
                Count++;
                if (Count >= _length)
                {
                    Count = 0;
                    return ComboEvent.Finished;
                }

                return ComboEvent.Step;
            }

            if (stepIndex == 0)
            {
                // A fresh chain: the broken one is cleared and this swing starts the new one.
                Count = 1;
                return ComboEvent.Reset;
            }

            return Break();
        }

        ComboEvent Break()
        {
            bool had = Count > 0;
            Count = 0;
            return had ? ComboEvent.Reset : ComboEvent.None;
        }
    }

    public enum DrillPhase
    {
        Aiming,
        Locked,
        Cooldown,
    }

    public enum DrillResult
    {
        None,

        /// <summary>A rehearsal contact: nothing was asked of the player.</summary>
        Rehearsed,

        Passed,

        /// <summary>Passed with the real move (a roll for the dodge).</summary>
        PassedWell,

        Missed,

        /// <summary>A parry, but its window was over before the blade landed.</summary>
        TooEarly,

        /// <summary>A parry, just after the blade landed.</summary>
        TooLate,
    }

    /// <summary>
    /// A fast lunging thrust drill for one player: tracks them briefly, locks its lane, and lunges rapidly down the lane.
    /// Getting caught resets the streak and deals real non-lethal damage (applied by <see cref="TutorialDirector"/>).
    /// Rolling clear builds a consecutive streak up to <see cref="TutorialConfig.DodgeRequiredStreak"/> (PT-15).
    /// </summary>
    public sealed class DodgeDrill
    {
        readonly TutorialConfig _config;
        float _time;
        bool _rolled;

        public DodgeDrill(TutorialConfig config, Vector3 origin)
        {
            _config = config;
            Origin = origin;
            Direction = Vector3.back;
        }

        public Vector3 Origin { get; }
        public DrillPhase Phase { get; private set; } = DrillPhase.Aiming;

        /// <summary>Where the thrust points (flat, normalised).</summary>
        public Vector3 Direction { get; private set; }

        /// <summary>How far the thrust reaches along <see cref="Direction"/> (m).</summary>
        public float Length { get; private set; } = 4f;

        /// <summary>0 at the start of a phase, 1 at its end.</summary>
        public float PhaseProgress { get; private set; }

        /// <summary>Consecutive successful dodge rolls achieved so far.</summary>
        public int Streak { get; private set; }

        /// <summary>Consecutive dodges required to pass.</summary>
        public int RequiredStreak => Mathf.Max(1, _config.DodgeRequiredStreak);

        /// <summary>True once the player has completed the required consecutive dodge streak.</summary>
        public bool IsStreakComplete => Streak >= RequiredStreak;

        /// <summary>World position of the lunging shadow attacker (darts rapidly down the lane while locked).</summary>
        public Vector3 AttackerPosition
        {
            get
            {
                Vector3 start = Origin - Direction * 0.8f;
                if (Phase == DrillPhase.Aiming)
                {
                    return start;
                }

                float lungeDistance = Mathf.Max(0.8f, Length - 0.8f);
                if (Phase == DrillPhase.Locked)
                {
                    // Fast ease-in-out lunge darting down the lane toward the player's locked spot.
                    float t = Mathf.Clamp01(PhaseProgress);
                    float eased = t * t * (3f - 2f * t);
                    return start + Direction * (lungeDistance * eased);
                }

                return start + Direction * lungeDistance;
            }
        }

        public DrillResult Tick(float deltaTime, Vector3 player, bool rolling)
        {
            if (deltaTime <= 0f)
            {
                return DrillResult.None;
            }

            _time += deltaTime;
            switch (Phase)
            {
                case DrillPhase.Aiming:
                    Aim(player);
                    PhaseProgress = Mathf.Clamp01(_time / _config.DodgeAimTime);
                    if (_time >= _config.DodgeAimTime)
                    {
                        _time -= _config.DodgeAimTime;
                        Phase = DrillPhase.Locked;
                        // Progress belongs to the new phase from its first tick (the attacker's pose follows it).
                        PhaseProgress = Mathf.Clamp01(_time / _config.DodgeStrikeDelay);
                        _rolled = rolling;
                    }

                    return DrillResult.None;

                case DrillPhase.Locked:
                    _rolled |= rolling;
                    PhaseProgress = Mathf.Clamp01(_time / _config.DodgeStrikeDelay);
                    if (_time < _config.DodgeStrikeDelay)
                    {
                        return DrillResult.None;
                    }

                    _time = 0f;
                    Phase = DrillPhase.Cooldown;
                    PhaseProgress = 0f;
                    if (InLane(player))
                    {
                        Streak = 0;
                        return DrillResult.Missed;
                    }

                    if (_rolled)
                    {
                        Streak++;
                        return DrillResult.PassedWell;
                    }

                    // Walking clear without rolling avoids damage, but does not advance the dodge-roll streak.
                    return DrillResult.Passed;

                default:
                    PhaseProgress = Mathf.Clamp01(_time / Mathf.Max(0.01f, _config.DodgeCooldown));
                    if (_time >= _config.DodgeCooldown)
                    {
                        _time = 0f;
                        Phase = DrillPhase.Aiming;
                        PhaseProgress = 0f;
                    }

                    return DrillResult.None;
            }
        }

        void Aim(Vector3 player)
        {
            Vector3 toPlayer = player - Origin;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f)
            {
                Direction = toPlayer.normalized;
            }

            Length = toPlayer.magnitude + _config.DodgeOvershoot;
        }

        public bool InLane(Vector3 player)
        {
            Vector3 offset = player - Origin;
            offset.y = 0f;
            float along = Vector3.Dot(offset, Direction);
            float across = (offset - Direction * along).magnitude;
            return along >= 0f && along <= Length && across < _config.DodgeLaneHalfWidth;
        }
    }

    /// <summary>
    /// A harmless timed contact for one player: a ring closes over the wind-up and the blade arrives as it closes. The
    /// first contact is a rehearsal: a parry counts, a miss doesn't. At the contact, only the player's real parry window
    /// counts (read-only); nothing is dealt or rewarded. A miss says whether the press came early or late.
    /// </summary>
    public sealed class ParryDrill
    {
        readonly TutorialConfig _config;
        float _time;
        bool _rehearsed;
        float _windup;
        bool _wasActive;
        bool _pressed;

        public ParryDrill(TutorialConfig config, bool rehearse)
        {
            _config = config;
            _rehearsed = !rehearse;
            _windup = config.ParryWindup;
        }

        public DrillPhase Phase { get; private set; } = DrillPhase.Aiming;

        /// <summary>0 when the ring appears, 1 at contact.</summary>
        public float PhaseProgress { get; private set; }

        public bool IsRehearsal => !_rehearsed;

        /// <summary>Until the blade lands (s); 0 between rings.</summary>
        public float TimeToContact => Phase == DrillPhase.Aiming ? Mathf.Max(0f, _windup - _time) : 0f;

        /// <summary>The blade has landed, and a late press would still be told so.</summary>
        public bool IsJudging { get; private set; }

        /// <summary>Consecutive successful parries achieved so far.</summary>
        public int Streak { get; private set; }

        /// <summary>Consecutive parries required to pass.</summary>
        public int RequiredStreak => Mathf.Max(1, _config.ParryRequiredStreak);

        /// <summary>True once the player has completed the required consecutive parry streak.</summary>
        public bool IsStreakComplete => Streak >= RequiredStreak;

        /// <summary>Back to the start of a ring (after a memory interrupted it); a pending slower ring stays slower.</summary>
        public void Restart()
        {
            _time = 0f;
            Phase = DrillPhase.Aiming;
            PhaseProgress = 0f;
            _pressed = false;
            IsJudging = false;
        }

        /// <summary>The next ring closes more slowly, once.</summary>
        public void SlowNext()
        {
            _windup = _config.ParryWindup * _config.ParrySlowFactor;
        }

        public DrillResult Tick(float deltaTime, bool parryActive)
        {
            if (deltaTime <= 0f)
            {
                return DrillResult.None;
            }

            bool pressed = parryActive && !_wasActive;
            _wasActive = parryActive;
            _time += deltaTime;
            if (Phase == DrillPhase.Cooldown)
            {
                PhaseProgress = 0f;
                DrillResult verdict = Judge(pressed);
                if (_time >= _config.ParryCooldown)
                {
                    _time = 0f;
                    Phase = DrillPhase.Aiming;
                }

                return verdict;
            }

            _pressed |= pressed;
            PhaseProgress = Mathf.Clamp01(_time / _windup);
            if (_time < _windup)
            {
                return DrillResult.None;
            }

            // Contact: checked on the tick the ring closes, even if that tick was long.
            _time = 0f;
            Phase = DrillPhase.Cooldown;
            _windup = _config.ParryWindup;
            bool early = _pressed;
            bool rehearsal = !_rehearsed;
            _pressed = false;
            _rehearsed = true;
            if (parryActive)
            {
                Streak++;
                return DrillResult.Passed;
            }

            if (rehearsal)
            {
                return DrillResult.Rehearsed;
            }

            if (early)
            {
                Streak = 0;
                return DrillResult.TooEarly;
            }

            IsJudging = true;
            return DrillResult.None;
        }

        /// <summary>After an unanswered contact: a press soon after was late; none was a plain miss.</summary>
        DrillResult Judge(bool pressed)
        {
            if (!IsJudging)
            {
                return DrillResult.None;
            }

            if (pressed)
            {
                IsJudging = false;
                Streak = 0;
                return DrillResult.TooLate;
            }

            if (_time < Mathf.Min(_config.ParryLateTime, _config.ParryCooldown))
            {
                return DrillResult.None;
            }

            IsJudging = false;
            Streak = 0;
            return DrillResult.Missed;
        }
    }
}
