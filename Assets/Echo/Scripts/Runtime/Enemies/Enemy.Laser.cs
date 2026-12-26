using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The shooter's side of an enemy: its star, the thin line it aims along, its swelling body and the shot.</summary>
    public sealed partial class Enemy
    {
        /// <summary>Kick back from its own shot (m/s).</summary>
        const float LaserRecoil = 5f;

        StarFlash _star;
        float _sinceShot = float.MaxValue;

        /// <summary>The star at its muzzle; null for other enemies.</summary>
        public StarFlash Star => _star;

        Vector3 MuzzlePosition => _muzzle != null ? _muzzle.position : transform.position + Vector3.up;

        void CreateStar()
        {
            if (_ranged != null && _laserMaterial != null)
            {
                _star = StarFlash.Create(transform, _laserMaterial);
            }
        }

        void Fire()
        {
            _sinceShot = 0f;
            SoundPlayer.PlayCue(lib => EnemySounds.Strike(lib, _config.Voice, cut: false), volume: 0.9f, pitchJitter: 0.03f, cooldown: 0.05f, worldPos: MuzzlePosition);
            if (((RangedEnemyConfig)_config).Lobs)
            {
                Lob();
                return;
            }

            if (((RangedEnemyConfig)_config).ShardCount > 0)
            {
                ThrowShards();
                return;
            }

            Vector3 direction = transform.forward;
            direction.y = 0f;
            LaserBeam.Spawn(MuzzlePosition, direction, (RangedEnemyConfig)_config, _laserMaterial, _debrisMaterial);
            _knockback -= new Vector2(direction.x, direction.z).normalized * LaserRecoil;
            CameraShake.Add(0.25f);
        }

        /// <summary>Called after the animation has posed the muzzle this frame.</summary>
        void ShowLaserTell()
        {
            if (_ranged == null || IsDead)
            {
                return;
            }

            var config = (RangedEnemyConfig)_config;
            if (!InHitStop)
            {
                _sinceShot += Time.deltaTime;
            }

            bool aiming = _ranged.IsTelegraphing;
            bool firing = !aiming && _ranged.State == RangedState.Recover;
            float timeToShot = aiming ? Mathf.Max(0.0001f, config.AimTime - _ranged.AimElapsed) : -_sinceShot;
            bool busy = aiming || firing;
            if (_visual != null)
            {
                _visual.localScale = Vector3.one * (busy ? LaserTell.Swell(timeToShot, config) : 1f);
            }

            Vector3 muzzle = MuzzlePosition;
            if (_star != null)
            {
                // Drawn a little toward the camera, clear of the body.
                StarPose pose = busy ? LaserTell.At(timeToShot, config) : default;
                Camera view = Camera.main;
                Vector3 toView = view != null ? (view.transform.position - muzzle).normalized : Vector3.back;
                _star.Show(muzzle + toView * 0.45f, pose.Size * config.StarSize, pose.Spin, pose.Alpha);
            }

            if (_aimLine != null)
            {
                _aimLine.SetActive(aiming);
                if (aiming)
                {
                    // Thin while it follows you; thicker once it is locked and the shot is coming.
                    float width = timeToShot <= config.AimLockTime ? 0.09f : 0.035f;
                    float length = LaserBeam.Reach(muzzle, transform.forward, config.LaserRange, out _);
                    _aimLine.transform.SetPositionAndRotation(muzzle + transform.forward * (length * 0.5f), transform.rotation);
                    _aimLine.transform.localScale = new Vector3(width, width, length);
                }
            }
        }

        void HideLaserTell()
        {
            if (_star != null)
            {
                _star.Hide();
            }

            if (_aimLine != null)
            {
                _aimLine.SetActive(false);
            }
        }
    }
}
