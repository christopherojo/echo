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
    /// have already demonstrated this session, selects the right next prompt for the current stage and location, and
    /// formats device-aware prompts for keyboard, controller, or mixed local co-op.
    /// </summary>
    public sealed class AbilityGuideState
    {
        public const float DefaultDisplayDuration = 10f;
        public const float DefaultCooldownDuration = 4f;

        static readonly HashSet<PlayerAbility> SessionLearned = new HashSet<PlayerAbility>();

        readonly HashSet<PlayerAbility> _learned;
        readonly float _displayDuration;
        readonly float _cooldownDuration;
        PlayerAbility? _active;
        float _shownTime;
        float _cooldown;

        public AbilityGuideState(bool shareSession = true, float displayDuration = DefaultDisplayDuration, float cooldownDuration = DefaultCooldownDuration)
        {
            _learned = shareSession ? SessionLearned : new HashSet<PlayerAbility>();
            _displayDuration = Mathf.Max(0.5f, displayDuration);
            _cooldownDuration = Mathf.Max(0f, cooldownDuration);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetSession()
        {
            SessionLearned.Clear();
        }

        public PlayerAbility? Active => _active;

        public bool IsLearned(PlayerAbility ability) => _learned.Contains(ability);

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

                if (!IsLearned(PlayerAbility.ChargedHeavy))
                {
                    return PlayerAbility.ChargedHeavy;
                }

                if (!IsLearned(PlayerAbility.DashSlash))
                {
                    return PlayerAbility.DashSlash;
                }

                if (leadZ >= 184f)
                {
                    if (!IsLearned(PlayerAbility.RollingLunge))
                    {
                        return PlayerAbility.RollingLunge;
                    }

                    if (hasEchoCharge && !IsLearned(PlayerAbility.PlantedEcho))
                    {
                        return PlayerAbility.PlantedEcho;
                    }
                }

                return null;
            }

            if (sceneName == "WarFront")
            {
                if (leadZ >= 340f && leadZ < 358f && !IsLearned(PlayerAbility.PlantedEcho))
                {
                    return PlayerAbility.PlantedEcho;
                }

                if (leadZ >= 357f && !IsLearned(PlayerAbility.ChargedHeavy))
                {
                    return PlayerAbility.ChargedHeavy;
                }

                if (!IsLearned(PlayerAbility.AerialSlash))
                {
                    return PlayerAbility.AerialSlash;
                }

                if (!IsLearned(PlayerAbility.PlungingSmash))
                {
                    return PlayerAbility.PlungingSmash;
                }

                if (hasEchoCharge && !IsLearned(PlayerAbility.PlantedEcho))
                {
                    return PlayerAbility.PlantedEcho;
                }

                return FirstUnlearned();
            }

            if (sceneName == "TideLock")
            {
                return !IsLearned(PlayerAbility.PlantedEcho) ? PlayerAbility.PlantedEcho : (PlayerAbility?)null;
            }

            // Later stages or Training/Arena opened directly: gently introduce any remaining unlearned moves.
            return FirstUnlearned();
        }

        PlayerAbility? FirstUnlearned()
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
                if (!IsLearned(order[i]))
                {
                    return order[i];
                }
            }

            return null;
        }

        public static string DisplayName(PlayerAbility ability)
        {
            switch (ability)
            {
                case PlayerAbility.ChargedHeavy: return "Charged Heavy!";
                case PlayerAbility.DashSlash: return "Dash Slash!";
                case PlayerAbility.RollingLunge: return "Rolling Lunge!";
                case PlayerAbility.AerialSlash: return "Aerial Slash!";
                case PlayerAbility.PlungingSmash: return "Plunging Smash!";
                case PlayerAbility.PlantedEcho: return "Echo Planted!";
                default: return "";
            }
        }

        /// <summary>
        /// Returns true whenever onboarding ribbons must stay hidden so cinematic beats, menus, or boss encounters
        /// remain completely uncluttered.
        /// </summary>
        public static bool ShouldSuppress(
            bool isPaused,
            bool isTravelling,
            bool bossFightActive,
            bool bossEntrancePlaying,
            bool bossBarShown,
            bool bossVictoryPlaying = false)
        {
            return isPaused || isTravelling || bossFightActive || bossEntrancePlaying || bossBarShown || bossVictoryPlaying;
        }

        /// <summary>Smoothly advances ribbon opacity toward 1 (visible) or 0 (hidden) without overshooting.</summary>
        public static float TickFadeAlpha(
            float currentAlpha,
            bool visible,
            float deltaTime,
            float fadeInSpeed = 6f,
            float fadeOutSpeed = 8f)
        {
            if (float.IsNaN(currentAlpha))
            {
                currentAlpha = 0f;
            }

            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
            {
                return Mathf.Clamp01(currentAlpha);
            }

            float target = visible ? 1f : 0f;
            float speed = visible ? Mathf.Max(0.1f, fadeInSpeed) : Mathf.Max(0.1f, fadeOutSpeed);
            return Mathf.MoveTowards(Mathf.Clamp01(currentAlpha), target, speed * deltaTime);
        }

        /// <summary>Formats a concise device-aware prompt matching TutorialDirector's key naming conventions.</summary>
        public static string FormatPrompt(PlayerAbility ability, bool anyKeyboard, bool anyGamepad)
        {
            string Key(string kb, string pad) =>
                anyKeyboard && anyGamepad ? $"{kb} / {pad}" : anyGamepad ? pad : kb;

            switch (ability)
            {
                case PlayerAbility.ChargedHeavy:
                    return $"Hold {Key("K or right click", "Y")} — release on the flash for Charged Heavy (breaks shields & interrupts)";
                case PlayerAbility.DashSlash:
                    return $"{Key("Shift + J", "LT + X")} — Dash Slash closes distance out of a roll and chains into combo";
                case PlayerAbility.RollingLunge:
                    return $"{Key("Shift + K", "LT + Y")} — Rolling Lunge thrusts far out of a roll";
                case PlayerAbility.AerialSlash:
                    return $"{Key("Space + J", "A + X")} — Aerial Slash hangs briefly in midair";
                case PlayerAbility.PlungingSmash:
                    return $"{Key("Space + K", "A + Y")} — Plunging Smash dives and slams the ground";
                case PlayerAbility.PlantedEcho:
                    return $"{Key("E", "RB")} — press, then act for 2s to replay an Echo (parries & finishers earn charges)";
                default:
                    return "";
            }
        }
    }
}
