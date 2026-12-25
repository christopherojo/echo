using System.Collections.Generic;
using UnityEngine;

namespace Echo.Vfx
{
    /// <summary>
    /// Pure C# tracker for dual-attacker synergy hits (2-player co-op or player + planted echo).
    /// Records the latest attacker on each target within <see cref="WindowSeconds"/> and fires a
    /// <see cref="Trigger"/> when a second distinct attacker strikes the same target, subject to a per-target cooldown.
    /// </summary>
    public sealed class EchoSynergyState
    {
        public const float DefaultWindowSeconds = 1.2f;
        public const float DefaultCooldownSeconds = 0.45f;

        readonly struct LastHit
        {
            public readonly int AttackerId;
            public readonly Vector3 Position;
            public readonly float Time;

            public LastHit(int attackerId, Vector3 position, float time)
            {
                AttackerId = attackerId;
                Position = position;
                Time = time;
            }
        }

        /// <summary>Snapshot describing a paired crossfire / duo-strike event to render.</summary>
        public readonly struct Trigger
        {
            public readonly int TargetId;
            public readonly int FirstAttackerId;
            public readonly int SecondAttackerId;
            public readonly Vector3 FirstAttackerPosition;
            public readonly Vector3 SecondAttackerPosition;
            public readonly Vector3 TargetPosition;
            public readonly float Time;

            public Trigger(int targetId, int firstAttackerId, int secondAttackerId,
                Vector3 firstAttackerPosition, Vector3 secondAttackerPosition, Vector3 targetPosition, float time)
            {
                TargetId = targetId;
                FirstAttackerId = firstAttackerId;
                SecondAttackerId = secondAttackerId;
                FirstAttackerPosition = firstAttackerPosition;
                SecondAttackerPosition = secondAttackerPosition;
                TargetPosition = targetPosition;
                Time = time;
            }
        }

        readonly Dictionary<int, LastHit> _lastHits = new Dictionary<int, LastHit>();
        readonly Dictionary<int, float> _lastTriggers = new Dictionary<int, float>();
        readonly List<int> _staleKeys = new List<int>();

        public EchoSynergyState(float windowSeconds = DefaultWindowSeconds, float cooldownSeconds = DefaultCooldownSeconds)
        {
            WindowSeconds = Mathf.Max(0f, windowSeconds);
            CooldownSeconds = Mathf.Max(0f, cooldownSeconds);
        }

        public float WindowSeconds { get; }
        public float CooldownSeconds { get; }

        /// <summary>
        /// Encodes a player index and whether the hit came from a planted echo into a distinct non-negative attacker ID.
        /// Returns -1 for unattributed hits (negative <paramref name="playerIndex"/>).
        /// </summary>
        public static int MakeAttackerId(int playerIndex, bool isEcho)
        {
            if (playerIndex < 0)
            {
                return -1;
            }

            return (playerIndex << 1) | (isEcho ? 1 : 0);
        }

        /// <summary>
        /// Registers a landed hit on <paramref name="targetId"/>. Returns true and fills <paramref name="trigger"/> when
        /// a second distinct attacker strikes within <see cref="WindowSeconds"/> and past <see cref="CooldownSeconds"/>.
        /// </summary>
        public bool RegisterHit(int targetId, int attackerId, Vector3 attackerPosition, Vector3 targetPosition,
            float time, out Trigger trigger)
        {
            trigger = default;
            if (attackerId < 0 || WindowSeconds <= 0f)
            {
                return false;
            }

            if (_lastHits.Count > 64)
            {
                PruneStale(time);
            }

            if (_lastTriggers.TryGetValue(targetId, out float lastTriggerTime)
                && time >= lastTriggerTime
                && (time - lastTriggerTime) < CooldownSeconds)
            {
                return false;
            }

            if (_lastHits.TryGetValue(targetId, out LastHit previous)
                && time >= previous.Time
                && (time - previous.Time) <= WindowSeconds
                && previous.AttackerId != attackerId)
            {
                trigger = new Trigger(targetId, previous.AttackerId, attackerId,
                    previous.Position, attackerPosition, targetPosition, time);
                _lastTriggers[targetId] = time;
                _lastHits.Remove(targetId);
                return true;
            }

            _lastHits[targetId] = new LastHit(attackerId, attackerPosition, time);
            return false;
        }

        public void Clear()
        {
            _lastHits.Clear();
            _lastTriggers.Clear();
            _staleKeys.Clear();
        }

        void PruneStale(float time)
        {
            _staleKeys.Clear();
            foreach (KeyValuePair<int, LastHit> pair in _lastHits)
            {
                if (time - pair.Value.Time > WindowSeconds)
                {
                    _staleKeys.Add(pair.Key);
                }
            }

            for (int i = 0; i < _staleKeys.Count; i++)
            {
                _lastHits.Remove(_staleKeys[i]);
            }
        }
    }
}
