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
        /// furthest player Z. Never shows prompts on Duel Street (Awakening Z &lt; 148) so core tutorial hints stay clear.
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

        PlayerAbility? PickNext(string sceneName, float leadZ, bool hasEchoCharge)
        {
            if (sceneName == "Awakening")
            {
                // Leave Duel Street and Forgotten Village uncluttered while TutorialDirector owns the opening lessons.
                if (leadZ < 148f)
                {
                    return null;
                }

                if (!IsSettled(PlayerAbility.ChargedHeavy))
                {
                    return PlayerAbility.ChargedHeavy;
                }

                if (!IsSettled(PlayerAbility.DashSlash))
                {
                    return PlayerAbility.DashSlash;
                }

                if (leadZ >= 184f)
                {
                    if (!IsSettled(PlayerAbility.RollingLunge))
                    {
                        return PlayerAbility.RollingLunge;
                    }

                    if (hasEchoCharge && !IsSettled(PlayerAbility.PlantedEcho))
                    {
                        return PlayerAbility.PlantedEcho;
                    }
                }

                return null;
            }

            if (sceneName == "WarFront")
            {
                if (leadZ >= 340f && leadZ < 358f && !IsSettled(PlayerAbility.PlantedEcho))
                {
                    return PlayerAbility.PlantedEcho;
                }

                if (leadZ >= 357f && !IsSettled(PlayerAbility.ChargedHeavy))
                {
                    return PlayerAbility.ChargedHeavy;
                }

                if (!IsSettled(PlayerAbility.AerialSlash))
                {
                    return PlayerAbility.AerialSlash;
                }

                if (!IsSettled(PlayerAbility.PlungingSmash))
                {
                    return PlayerAbility.PlungingSmash;
                }

                if (hasEchoCharge && !IsSettled(PlayerAbility.PlantedEcho))
                {
                    return PlayerAbility.PlantedEcho;
                }

                return FirstUnsettled();
            }

            if (sceneName == "TideLock")
            {
                return !IsSettled(PlayerAbility.PlantedEcho) ? PlayerAbility.PlantedEcho : (PlayerAbility?)null;
            }

            // Later stages or Training/Arena opened directly: gently introduce any moves not yet done or shown.
            return FirstUnsettled();
        }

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
