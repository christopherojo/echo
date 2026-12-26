using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>The gold glint on a melee enemy's or the Bulwark's blade (or claw) just before a hit that can be parried.</summary>
    public sealed partial class Enemy
    {
        StarFlash _glint;
        SwordTrail _blade;

        /// <summary>The glint on its blade; null for enemies without one.</summary>
        public StarFlash Glint => _glint;

        void CreateGlint()
        {
            _blade = GetComponent<SwordTrail>();
            if (_glintMaterial != null && (_blade != null || _claws.Length > 0))
            {
                _glint = StarFlash.Create(transform, _glintMaterial, StarHue.Gold);
            }
        }

        /// <summary>Called after the animation has posed the blade this frame.</summary>
        void ShowGlint()
        {
            if (_glint == null)
            {
                return;
            }

            float timeToHit = 0f;
            float lead = 0f;
            if (!IsDead && _melee != null && _melee.IsTelegraphing)
            {
                var config = (MeleeEnemyConfig)_config;
                timeToHit = _melee.CurrentWindup * (1f - _melee.WindupProgress);
                lead = config.ParryCueTime;
            }
            else if (!IsDead && _boss != null && _boss.State == BossState.SweepWindup)
            {
                // Its slam and charge can't be parried, so they don't glint.
                timeToHit = _boss.CurrentWindup * (1f - _boss.WindupProgress);
                lead = ((BossConfig)_config).ParryCueTime;
            }

            if (_blade != null)
            {
                ParryCue.Show(_glint, _blade.Tip, timeToHit, lead, _blade.Grip);
            }
            else
            {
                ParryCue.Show(_glint, _claws[Mathf.Min((int)_melee.Attack, _claws.Length - 1)].position, timeToHit, lead);
            }

            for (int i = 0; i < _claws.Length; i++)
            {
                if (_claws[i].TryGetComponent(out TrailRenderer trail))
                {
                    trail.emitting = IsSwinging && i == (int)_melee.Attack;
                }
            }
        }
    }
}
