using Echo.Combat;

namespace Echo.Player
{
    /// <summary>
    /// Turns the player's gameplay state into one-off animation cues: a new swing starts its clip, a charged heavy's
    /// release and a plunge's landing switch to their second clip, being stunned plays a flinch. Also fits clip playback
    /// speed to gameplay timing, so animation never decides how long a move takes.
    /// </summary>
    public sealed class AnimationCues
    {
        public const int HeavyRelease = 3;
        public const int HeavyCharge = 4;
        public const int PlungeRise = 8;
        public const int PlungeLand = 9;
        public const int Parry = 10;
        public const int ParryDeflect = 11;

        /// <summary>Swing clips (Art/Blender/sword_swings.py), in the order <see cref="ClipFor"/> numbers them.</summary>
        public static readonly string[] SwingClips =
        {
            "Slash1", "Slash2", "Finisher", "Heavy", "Heavy_Charge", "Dash", "Lunge", "Aerial", "Plunge_Air", "Plunge_Land",
            "Parry", "Parry_Deflect",
        };

        int _lastSwingId;
        int _lastHits;
        bool _wasStunned;
        bool _wasThrown;
        bool _wasCharging;
        bool _wasPlunging;
        bool _wasParrying;
        bool _wasDeflected;

        /// <summary>A new swing started since the last tick.</summary>
        public bool AttackStarted { get; private set; }

        /// <summary>A charged heavy was let go and swings now.</summary>
        public bool ChargeReleased { get; private set; }

        /// <summary>A plunging smash hit the ground.</summary>
        public bool PlungeLanded { get; private set; }

        /// <summary>The player was just stunned by a hit.</summary>
        public bool HitTaken { get; private set; }

        /// <summary>A heavy blow just took them off their feet, or did so again while they were down.</summary>
        public bool ThrownDown { get; private set; }

        /// <summary>A parry was just pressed.</summary>
        public bool ParryStarted { get; private set; }

        /// <summary>The parry just caught a hit.</summary>
        public bool ParryLanded { get; private set; }

        /// <summary>Parry cues: <paramref name="parrying"/> while parrying or recovering from one.</summary>
        public void TickParry(bool parrying, bool succeeded)
        {
            ParryStarted = parrying && !_wasParrying;
            bool deflected = parrying && succeeded;
            ParryLanded = deflected && !_wasDeflected;
            _wasParrying = parrying;
            _wasDeflected = deflected;
        }

        /// <summary>Which hits throw them down: <paramref name="hits"/> counts the hits they have taken.</summary>
        public void TickThrown(bool thrown, int hits)
        {
            ThrownDown = thrown && (!_wasThrown || hits != _lastHits);
            _wasThrown = thrown;
            _lastHits = hits;
        }

        public void Tick(int swingId, bool stunned, bool attacking = false, bool charging = false, bool plunging = false)
        {
            AttackStarted = swingId != _lastSwingId && swingId != 0;
            ChargeReleased = _wasCharging && !charging && attacking && !AttackStarted;
            PlungeLanded = _wasPlunging && !plunging && attacking && !AttackStarted;
            _lastSwingId = swingId;
            HitTaken = stunned && !_wasStunned;
            _wasStunned = stunned;
            _wasCharging = charging;
            _wasPlunging = plunging;
        }

        /// <summary>The clip an attack starts with.</summary>
        public static int ClipFor(AttackKind kind, int stepIndex, bool charging = false)
        {
            switch (kind)
            {
                case AttackKind.Light:
                    return stepIndex <= 0 ? 0 : stepIndex == 1 ? 1 : 2;
                case AttackKind.Dash:
                    return 5;
                case AttackKind.DashHeavy:
                    return 6;
                case AttackKind.Aerial:
                    return 7;
                case AttackKind.AerialHeavy:
                    return PlungeRise;
                default:
                    return charging ? HeavyCharge : HeavyRelease;
            }
        }

        /// <summary>
        /// How long a clip should take for a swing (s), or 0 to play it at its own speed: the charge and the plunge's
        /// rise hold their last pose for as long as the player holds or falls; the landing covers the smash after it.
        /// </summary>
        public static float DurationFor(int clip, AttackStep step)
        {
            if (step == null || clip == HeavyCharge || clip == PlungeRise)
            {
                return 0f;
            }

            return clip == PlungeLand ? step.Active + step.Recovery : step.Total;
        }

        /// <summary>Playback speed that makes a clip of <paramref name="clipLength"/> seconds last <paramref name="duration"/>.</summary>
        public static float SpeedToFit(float clipLength, float duration)
        {
            return clipLength > 0f && duration > 0.01f ? clipLength / duration : 1f;
        }
    }
}
