using System.Collections.Generic;
using UnityEngine;

namespace Echo.Tutorial
{
    /// <summary>Player attacks and abilities introduced progressively beyond Duel Street's core lessons.</summary>
    public enum PlayerAbility
    {
        ChargedHeavy,
        DashSlash,
        RollingLunge,
        AerialSlash,
        PlungingSmash,
        PlantedEcho,

        // An echo called in the middle of a move (N419).
        EchoPush,
        EchoDodge,
        EchoStrike,
        EchoGuard,
    }

    /// <summary>
    /// Engine-independent state machine for progressive ability onboarding (Issue 15). Tracks which abilities players
    /// have already demonstrated this session and which it has shown them, and selects the right next one for the current
    /// stage and location. Each is shown once, briefly; what somebody has done already is never shown.
    /// </summary>
    public sealed class AbilityGuideState
    {
        public const float DefaultDisplayDuration = 5f;
        public const float DefaultCooldownDuration = 4f;

        static readonly HashSet<PlayerAbility> SessionLearned = new HashSet<PlayerAbility>();
        static readonly HashSet<PlayerAbility> SessionShown = new HashSet<PlayerAbility>();

        readonly HashSet<PlayerAbility> _learned;
        readonly HashSet<PlayerAbility> _shown;
        readonly float _displayDuration;
        readonly float _cooldownDuration;
        PlayerAbility? _active;
        float _shownTime;
        float _cooldown;

        public AbilityGuideState(bool shareSession = true, float displayDuration = DefaultDisplayDuration, float cooldownDuration = DefaultCooldownDuration)
        {
            _learned = shareSession ? SessionLearned : new HashSet<PlayerAbility>();
            _shown = shareSession ? SessionShown : new HashSet<PlayerAbility>();
            _displayDuration = Mathf.Max(0.5f, displayDuration);
            _cooldownDuration = Mathf.Max(0f, cooldownDuration);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetSession()
        {
            SessionLearned.Clear();
            SessionShown.Clear();
        }

        public PlayerAbility? Active => _active;

        public bool IsLearned(PlayerAbility ability) => _learned.Contains(ability);

        /// <summary>Done by somebody, or shown before: either way, no more to say about it.</summary>
        public bool IsSettled(PlayerAbility ability) => _learned.Contains(ability) || _shown.Contains(ability);

        /// <summary>Marks <paramref name="ability"/> as learned. Returns true the first time it is demonstrated.</summary>
        public bool MarkLearned(PlayerAbility ability)
        {
            bool fresh = _learned.Add(ability);
            if (_active == ability)
            {
                _active = null;
                _shownTime = 0f;
                _cooldown = _cooldownDuration;
            }

            return fresh;
        }

        /// <summary>
        /// Advances display/cooldown timers and picks the next relevant unlearned ability for the current stage and
        /// furthest player Z. Never in Awakening: there the lessons stand in the way themselves (ExpandedMechanicsTrials).
        /// </summary>
        public PlayerAbility? Tick(float deltaTime, string sceneName, float leadZ, bool hasEchoCharge)
        {
            if (_active.HasValue)
            {
                _shownTime += deltaTime;
                if (_learned.Contains(_active.Value) || _shownTime >= _displayDuration)
                {
                    _shown.Add(_active.Value);
                    _active = null;
                    _shownTime = 0f;
                    _cooldown = _cooldownDuration;
                }

                return _active;
            }

            if (_cooldown > 0f)
            {
                _cooldown = Mathf.Max(0f, _cooldown - deltaTime);
                return null;
            }

            PlayerAbility? next = PickNext(sceneName, leadZ, hasEchoCharge);
            if (next.HasValue)
            {
                _active = next.Value;
                _shownTime = 0f;
            }

            return _active;
        }

        /// <summary>
        /// Awakening teaches the single blows and the echo. What joins two moves comes later, one in a stage, where there is
        /// room for it: the leaping light on the war front, the leaping heavy on the salt pans, the rolling light in the
        /// Greenwood and the rolling heavy on the high march. There a thing in the way asks for it (MoveDoor). The four ways to call
        /// an echo in the middle of a move have their lessons on the Tangled Mile; the two stages after it show what nobody has used since.
        /// </summary>
        PlayerAbility? PickNext(string sceneName, float leadZ, bool hasEchoCharge)
        {
            switch (sceneName)
            {
                case "Awakening":
                    return null;
                case "WarFront":
                    // A reminder of the two that its own gate and wall ask for.
                    if (leadZ >= 340f && leadZ < 358f && !IsSettled(PlayerAbility.PlantedEcho))
                    {
                        return PlayerAbility.PlantedEcho;
                    }

                    return leadZ >= 357f && !IsSettled(PlayerAbility.ChargedHeavy) ? PlayerAbility.ChargedHeavy : Unsettled(PlayerAbility.AerialSlash);
                case "TideLock":
                    return hasEchoCharge ? Unsettled(PlayerAbility.PlantedEcho) : null;
                case "SaltPans":
                    return Unsettled(PlayerAbility.PlungingSmash);
                case "Greenwood":
                    return Unsettled(PlayerAbility.DashSlash);
                case "Highmarch":
                    return Unsettled(PlayerAbility.RollingLunge);
                case "Ashforge":
                case "LastSpan":
                    return WithEcho(PlayerAbility.EchoPush, hasEchoCharge) ?? WithEcho(PlayerAbility.EchoDodge, hasEchoCharge)
                        ?? WithEcho(PlayerAbility.EchoStrike, hasEchoCharge) ?? WithEcho(PlayerAbility.EchoGuard, hasEchoCharge);
                case "Training":
                case "Arena":
                    // Opened directly: any move not yet done or shown. In the places of the menu nothing is: the training ground has
                    // its own signs, and in the combat arena the count of the waves stands where the hint would.
                    return FirstUnsettled();
                default:
                    return null;
            }
        }

        PlayerAbility? Unsettled(PlayerAbility ability) => IsSettled(ability) ? (PlayerAbility?)null : ability;

        PlayerAbility? WithEcho(PlayerAbility ability, bool hasEchoCharge) => hasEchoCharge ? Unsettled(ability) : null;

        PlayerAbility? FirstUnsettled()
        {
            PlayerAbility[] order =
            {
                PlayerAbility.ChargedHeavy,
                PlayerAbility.DashSlash,
                PlayerAbility.RollingLunge,
                PlayerAbility.AerialSlash,
                PlayerAbility.PlungingSmash,
                PlayerAbility.PlantedEcho,
                PlayerAbility.EchoPush,
                PlayerAbility.EchoDodge,
                PlayerAbility.EchoStrike,
                PlayerAbility.EchoGuard,
            };

            for (int i = 0; i < order.Length; i++)
            {
                if (!IsSettled(order[i]))
                {
                    return order[i];
                }
            }

            return null;
        }

        /// <summary>No hints while something bigger is going on.</summary>
        public static bool ShouldSuppress(bool isPaused, bool isTravelling, bool bossFight, bool bossVictory)
        {
            return isPaused || isTravelling || bossFight || bossVictory;
        }
    }
}
