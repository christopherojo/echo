using System;
using UnityEngine;

namespace Echo.Player
{
    public enum ParryPhase
    {
        Idle,

        /// <summary>A parryable hit landing now is negated.</summary>
        Active,

        /// <summary>After the window: the player can't act, and a hit staggers them.</summary>
        Recovering,
    }

    /// <summary>
    /// Engine-independent parry timing: a short window after the press, then a recovery that is long after a whiff
    /// (the cost of guessing) and short after a success (room to counter).
    /// </summary>
    public sealed class ParryState
    {
        /// <summary>Cosine of the maximum parry acceptance angle (70° from forward toward the attacker).</summary>
        public const float MinFacingDot = 0.34202014f;

        readonly PlayerVitalsConfig _config;
        float _timer;
        float _bufferTimer;

        /// <summary>For testing: a parry into nothing has no recovery.</summary>
        public bool CostsNothing { get; set; }

        public ParryState(PlayerVitalsConfig config)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// Returns true when a player facing <paramref name="defenderForward"/> is facing toward an incoming blow
        /// travelling along <paramref name="incomingHitDirection"/> (within ~70°). Degenerate/untargeted directions
        /// fall back to true so untargeted hits stay parryable.
        /// </summary>
        public static bool IsFacingIncomingHit(Vector3 defenderForward, Vector3 incomingHitDirection, float minDot = MinFacingDot)
        {
            var flatForward = new Vector2(defenderForward.x, defenderForward.z);
            var flatHit = new Vector2(incomingHitDirection.x, incomingHitDirection.z);
            if (flatForward.sqrMagnitude < 1e-6f || flatHit.sqrMagnitude < 1e-6f)
            {
                return true;
            }

            // incomingHitDirection is the blow's travel direction (attacker -> player), so -flatHit points toward the attacker.
            return Vector2.Dot(flatForward.normalized, -flatHit.normalized) >= minDot;
        }

        public ParryPhase Phase { get; private set; }

        /// <summary>True while parrying or recovering: no moving, attacking, jumping or rolling.</summary>
        public bool IsBusy => Phase != ParryPhase.Idle;

        /// <summary>The last parry caught a hit (stays true through its recovery).</summary>
        public bool Succeeded { get; private set; }

        /// <summary>True while a recent parry press is waiting for the player to become free.</summary>
        public bool HasBufferedPress => _bufferTimer > 0f;

        public void BufferPress()
        {
            _bufferTimer = _config.ParryBufferTime;
        }

        public bool TryStart()
        {
            if (IsBusy)
            {
                return false;
            }

            Phase = ParryPhase.Active;
            Succeeded = false;
            _timer = _config.ParryWindow;
            _bufferTimer = 0f;
            return true;
        }

        public void Tick(float deltaTime)
        {
            _bufferTimer = Mathf.Max(0f, _bufferTimer - deltaTime);
            if (!IsBusy)
            {
                return;
            }

            _timer -= deltaTime;
            if (_timer > 0f)
            {
                return;
            }

            if (Phase == ParryPhase.Active)
            {
                if (CostsNothing)
                {
                    Phase = ParryPhase.Idle;
                    return;
                }

                Phase = ParryPhase.Recovering;
                _timer += _config.ParryWhiffRecovery;
                if (_timer > 0f)
                {
                    return;
                }
            }

            Phase = ParryPhase.Idle;
        }

        /// <summary>A parryable hit arrived from <paramref name="incomingHitDirection"/>. Only deflects if facing the blow.</summary>
        public bool TryDeflect(Vector3 defenderForward, Vector3 incomingHitDirection)
        {
            if (Phase != ParryPhase.Active || !IsFacingIncomingHit(defenderForward, incomingHitDirection))
            {
                return false;
            }

            return TryDeflect();
        }

        /// <summary>A parryable hit arrived. Returns true if it was parried.</summary>
        public bool TryDeflect()
        {
            if (Phase != ParryPhase.Active)
            {
                return false;
            }

            Succeeded = true;
            Phase = ParryPhase.Recovering;
            _timer = Mathf.Max(_config.ParrySuccessRecovery, 0f);
            if (_timer <= 0f)
            {
                Phase = ParryPhase.Idle;
            }

            return true;
        }

        public void Cancel()
        {
            Phase = ParryPhase.Idle;
            _timer = 0f;
            _bufferTimer = 0f;
        }
    }
}
