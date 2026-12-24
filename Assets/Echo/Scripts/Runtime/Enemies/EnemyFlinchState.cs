using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>
    /// Engine-independent additive light-hit flinch curve: a crisp 0.12 s directional shoulder-jolt lean (±10° away
    /// from the incoming hit direction plus a micro recoil offset) that springs smoothly back to zero so light hits
    /// against armored or mid-attack enemies still visibly rock the body.
    /// </summary>
    public sealed class EnemyFlinchState
    {
        public const float DefaultDuration = 0.12f;
        public const float DefaultMaxAngleDegrees = 10f;
        public const float DefaultRecoilDistance = 0.14f;

        readonly float _duration;
        readonly float _maxAngleDegrees;
        readonly float _recoilDistance;

        float _localDirX;
        float _localDirZ;

        public EnemyFlinchState(
            float duration = DefaultDuration,
            float maxAngleDegrees = DefaultMaxAngleDegrees,
            float recoilDistance = DefaultRecoilDistance)
        {
            _duration = duration > 0.001f ? duration : DefaultDuration;
            _maxAngleDegrees = maxAngleDegrees >= 0f ? maxAngleDegrees : DefaultMaxAngleDegrees;
            _recoilDistance = recoilDistance >= 0f ? recoilDistance : DefaultRecoilDistance;
        }

        public bool IsActive { get; private set; }
        public float Elapsed { get; private set; }
        public float Duration => _duration;

        /// <summary>0..1 quadratic spring-back strength: snaps immediately to 1 on impact and eases cleanly to 0.</summary>
        public float Strength
        {
            get
            {
                if (!IsActive || Elapsed >= _duration)
                {
                    return 0f;
                }

                float remaining = 1f - Mathf.Clamp01(Elapsed / _duration);
                return remaining * remaining;
            }
        }

        /// <summary>Local-space position recoil pushing the visual slightly along the incoming blow direction.</summary>
        public Vector3 LocalPositionOffset
        {
            get
            {
                float s = Strength;
                return s > 0f ? new Vector3(_localDirX, 0f, _localDirZ) * (_recoilDistance * s) : Vector3.zero;
            }
        }

        /// <summary>
        /// Local-space Euler lean (pitch X, roll Z) rocking shoulders away from the blow:
        /// pushing toward local -Z tips backward (-X pitch); pushing toward local +X leans right (-Z roll).
        /// </summary>
        public Vector3 LocalEulerOffset
        {
            get
            {
                float s = Strength;
                if (s <= 0f)
                {
                    return Vector3.zero;
                }

                float angle = _maxAngleDegrees * s;
                return new Vector3(_localDirZ * angle, 0f, -_localDirX * angle);
            }
        }

        /// <summary>Triggers a directional flinch along the horizontal enemy-local hit vector.</summary>
        public void Trigger(float localHitX, float localHitZ)
        {
            var dir = new Vector2(localHitX, localHitZ);
            if (dir.sqrMagnitude > 1e-6f)
            {
                dir.Normalize();
                _localDirX = dir.x;
                _localDirZ = dir.y;
            }
            else
            {
                _localDirX = 0f;
                _localDirZ = -1f;
            }

            Elapsed = 0f;
            IsActive = true;
        }

        /// <summary>Advances the flinch decay and clears cleanly once finished.</summary>
        public void Tick(float deltaTime)
        {
            if (!IsActive || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            if (Elapsed >= _duration)
            {
                Reset();
            }
        }

        /// <summary>Immediately clears any active flinch offset.</summary>
        public void Reset()
        {
            IsActive = false;
            Elapsed = 0f;
            _localDirX = 0f;
            _localDirZ = 0f;
        }
    }
}
