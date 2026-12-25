using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>A light that moths go for.</summary>
    public interface ILure
    {
        /// <summary>It shines, so that they want it.</summary>
        bool Tempts { get; }
        Vector3 Position { get; }

        /// <summary>One of them got to it.</summary>
        void Touch(Enemy by);
    }

    /// <summary>Knows where there is water to stand in.</summary>
    public interface IWaterside
    {
        /// <summary>Whether someone whose feet are there gets them wet.</summary>
        bool IsDamp(Vector3 feet);
    }

    /// <summary>A lantern town's own: moths that fly and go for the light, and what lies hidden until somebody comes near.</summary>
    public sealed partial class Enemy
    {
        // How fast a flyer rises or sinks to its target's height (m/s), where a lure's bearer stands under it (m),
        // and how far below a flyer's feet its downward swoop can still clap a lantern hanging off a ledge or low rail (m).
        public const float ClimbSpeed = 5f;
        public const float UnderLure = 1f;
        public const float LureDiveBelowFeet = 1.5f;

        /// <summary>The light in this stage that moths want, or null.</summary>
        public static ILure Lure { get; set; }

        /// <summary>This stage's water, or null where there is none to stand in.</summary>
        public static IWaterside Water { get; set; }

        float? _level;
        bool _luring;

        /// <summary>It is in the air, and water means nothing to it.</summary>
        public bool Flies => _melee != null && ((MeleeEnemyConfig)_config).Flies;

        /// <summary>It is after the light and not after a player.</summary>
        public bool SeeksLight => _luring;

        /// <summary>A light within its reach, if it is one that wants it.</summary>
        bool SenseLure(out EnemySenses senses)
        {
            senses = EnemySenses.None;
            _luring = false;
            if (_melee == null || !((MeleeEnemyConfig)_config).SeeksLight || Lure == null || !Lure.Tempts)
            {
                return false;
            }

            Vector3 offset = Lure.Position - transform.position;
            var flat = new Vector2(offset.x, offset.z);
            if (!_alert && flat.magnitude > ((MeleeEnemyConfig)_config).LightRange)
            {
                return false;
            }

            _luring = true;
            senses = new EnemySenses(true, flat, true);
            return true;
        }

        /// <summary>Its strike gets to the light.</summary>
        void StrikeLure(in MeleeAttack attack)
        {
            if (!_luring || Lure == null || !Lure.Tempts)
            {
                return;
            }

            Vector3 localLurePos = transform.InverseTransformPoint(Lure.Position);
            if (LureInStrikeReach(localLurePos, attack))
            {
                Lure.Touch(this);
            }
        }

        /// <summary>
        /// True when a lure lies inside the flyer's horizontal strike hitbox and vertical swoop band.
        /// When the lure sits below the strike center (for example down over a boardwalk edge or low rope rail
        /// that keeps the flyer's body on the deck), the downward swoop reaches up to <see cref="LureDiveBelowFeet"/>
        /// beneath the flyer's feet without widening horizontal reach or player-damage hitboxes.
        /// </summary>
        public static bool LureInStrikeReach(Vector3 localLurePos, in MeleeAttack attack)
        {
            Vector3 at = localLurePos - attack.HitboxCenter;
            Vector3 half = attack.HitboxSize * 0.5f;
            if (Mathf.Abs(at.x) > half.x || Mathf.Abs(at.z) > half.z)
            {
                return false;
            }

            bool divingDown = localLurePos.y < attack.HitboxCenter.y;
            float minY = divingDown ? Mathf.Min(-half.y, -attack.HitboxCenter.y - LureDiveBelowFeet) : -half.y;
            return at.y >= minY && at.y <= half.y;
        }

        /// <summary>
        /// Target Y coordinate for a hovering flyer: follows the lure height when seeking light, otherwise anchors
        /// to the target's grounded surface so jumping players do not drag flyers upward into the sky.
        /// </summary>
        public static float DesiredFlyerHeight(
            float lastLevelY,
            bool luring,
            float lureY,
            bool hasTarget,
            bool targetGrounded,
            float targetY,
            float targetLastSafeGroundY,
            bool drops,
            float hoverHeight)
        {
            float targetFloor = hasTarget
                ? (targetGrounded ? targetY : targetLastSafeGroundY)
                : lastLevelY;
            float want = luring ? lureY - UnderLure : targetFloor;
            return want + (drops ? hoverHeight : 0f);
        }

        /// <summary>
        /// The speed up or down that keeps a flyer hovering at a steady height above the ground/lure,
        /// anchoring to the target's grounded surface rather than rising into the sky whenever a player jumps.
        /// </summary>
        float Climb(float dt)
        {
            _level ??= transform.position.y;
            bool luring = _luring && Lure != null;
            float want = DesiredFlyerHeight(
                _level.Value,
                luring,
                luring ? Lure.Position.y : 0f,
                _target != null,
                _target != null && _target.IsGrounded,
                _target != null ? _target.transform.position.y : 0f,
                _target != null ? _target.LastSafeGround.y : 0f,
                Drops,
                Drops ? ((MeleeEnemyConfig)_config).HoverHeight : 0f);
            return Mathf.Clamp((want - transform.position.y) / Mathf.Max(dt, 1e-4f), -ClimbSpeed, ClimbSpeed);
        }

        /// <summary>What lies hidden shows no health until it is found.</summary>
        void ShowBar()
        {
            if (_healthBarFill != null && _melee != null && (((MeleeEnemyConfig)_config).Lurks || ((MeleeEnemyConfig)_config).Digs))
            {
                _healthBarFill.parent.gameObject.SetActive(!IsDead && !_melee.IsUnder && (IsRoused || Health.Fraction < 1f));
            }
        }
    }
}
