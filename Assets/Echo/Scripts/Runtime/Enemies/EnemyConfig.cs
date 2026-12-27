using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>How an enemy leaves the battlefield when defeated.</summary>
    public enum EnemyDeathStyle
    {
        /// <summary>Hollows, growths, bugs, constructs and machines swell briefly and burst into shards.</summary>
        Explode = 0,

        /// <summary>Living or royal guards take a flash/hitstop and drop solemnly to one knee before fading away.</summary>
        Kneel = 1,
    }

    /// <summary>Tuning shared by every enemy archetype.</summary>
    public abstract class EnemyConfig : ScriptableObject
    {
        [Header("Body")]
        [Tooltip("Hit points.")]
        [Min(1f)] public float MaxHealth = 40f;

        [Tooltip("Walking speed (m/s). Players run at 7.")]
        [Min(0f)] public float MoveSpeed = 3.5f;

        [Tooltip("How fast it turns toward its target (degrees per second).")]
        [Min(0f)] public float TurnSpeed = 360f;

        [Header("Death")]
        [Tooltip("Explode: shows the beginning of its own death, then breaks to pieces. Kneel: goes down in its own time, lies there, and breaks then.")]
        public EnemyDeathStyle DeathStyle = EnemyDeathStyle.Explode;

        [Header("Sound")]
        [Tooltip("What it sounds like before and while it strikes. (With a shell it clacks its claws, whatever stands here.)")]
        public EnemyVoice Voice = EnemyVoice.Steel;

        [Header("Awareness")]
        [Tooltip("Notices a living player within this distance (m).")]
        [Min(0f)] public float AggroRange = 9f;

        [Tooltip("Once engaged, keeps chasing until the target is this far away (m).")]
        [Min(0f)] public float DisengageRange = 16f;

        [Header("Taking turns")]
        [Tooltip("How many of its kind (melee or ranged) may attack the same player at once.")]
        [Min(1)] public int MaxAttackers = 1;

        [Tooltip("How many more may do so while two or more players are standing.")]
        [Min(0)] public int ExtraAttackersTogether = 0;

        [Tooltip("When several may attack at once, their attacks start at least this far apart (s), so they can be read one by one.")]
        [Min(0f)] public float AttackSpacing = 0.3f;

        [Tooltip("After this enemy's attack ends, its turn stays empty this long before another of its kind may take it (s).")]
        [Min(0f)] public float AttackTurnGap = 0.5f;

        [Tooltip("That time is multiplied by this while two or more players are standing.")]
        [Range(0f, 1f)] public float TurnGapTogether = 1f;

        [Tooltip("A fight meant for five or six: that time is shorter by this share, twice for six.")]
        [Range(0f, 0.5f)] public float PressureGap = 0.3f;

        [Tooltip("A fight meant for five or six: it walks faster and rests less by this share, twice for six. What it winds up takes as long as ever, so that it can be read.")]
        [Range(0f, 0.5f)] public float PressureHurry = 0.25f;

        [Tooltip("Three or four are standing: a player whom another enemy is after counts as this much further away (m), for each.")]
        [Min(0f)] public float KeepsFromTaken = 6f;

        [Tooltip("Three or four are standing: the one it is after counts as this much nearer (m), so that it does not change its mind all the time.")]
        [Min(0f)] public float StaysWithTarget = 2f;

        [Header("Getting hit")]
        [Tooltip("A hit that interrupts it staggers it for this long (s), cancelling any attack it was winding up.")]
        [Min(0f)] public float StaggerDuration = 0.4f;

        [Tooltip("How long a parried attack leaves it staggered (s): the counter-attack window.")]
        [Min(0f)] public float ParriedStaggerDuration = 1f;

        [Tooltip("Hit stop when its attack is parried (s).")]
        [Min(0f)] public float ParriedHitStop = 0.08f;

        [Tooltip("Speed a sword hit pushes it back (m/s). Heavy attacks push harder.")]
        [Min(0f)] public float KnockbackSpeed = 4f;

        [Tooltip("Multiplier on knockback for heavy attacks.")]
        [Min(0f)] public float HeavyKnockbackMultiplier = 2f;

        [Tooltip("How fast knockback fades (m/s per second).")]
        [Min(0f)] public float KnockbackDeceleration = 20f;

        [Tooltip("Falling below this height kills it (m).")]
        public float KillHeight = -10f;

        [Tooltip("While it is after somebody it jumps up a ledge no higher than this (m). 0: never.")]
        [Min(0f)] public float HopHeight = 0f;

        [Tooltip("It arrives in its own way, with its Appear clip, which takes this long (s). 0: it grows out of a burst of shards.")]
        [Min(0f)] public float AppearTime = 0f;

        [Tooltip("The salt pans' tide runs over it and does nothing.")]
        public bool TideProof;

        [Header("Landing a hit")]
        [Tooltip("It freezes this long when a swing of its own connects (s), so the blow lands with weight.")]
        [Min(0f)] public float HitLandedStop = 0.05f;

        [Header("Arena")]
        [Tooltip("Seconds after dying before the arena spawner brings it back.")]
        [Min(0f)] public float RespawnDelay = 6f;

        [Header("Move matchups")]
        [Tooltip("Damage multiplier when struck by an Aerial Slash (1 = none).")]
        [Min(0.1f)] public float AerialBonusDamage = 1f;

        [Tooltip("Aerial Slash knocks this enemy down / staggers it out of the air or a charge.")]
        public bool AerialKnocksDown;

        [Tooltip("Damage multiplier when struck by a Dash Slash from the flank or while retreating, recovering or aiming (1 = none).")]
        [Min(0.1f)] public float FlankDashBonus = 1f;

        [Tooltip("Dash Slash from the flank or during a telegraph interrupts this enemy's attack.")]
        public bool DashInterruptsTelegraph;

        [Tooltip("Damage multiplier when struck by a Rolling Lunge while aiming, winding up, recovering or holding a front guard (1 = none).")]
        [Min(0.1f)] public float LungePierceBonus = 1f;

        [Tooltip("Rolling Lunge pierces this enemy's frontal guard (never applies to Plunging Smash).")]
        public bool LungeBreaksGuard;

        [Tooltip("A Lv2 Charged Heavy cracks this enemy's shell directly for full belly damage and tips it.")]
        public bool ChargedArmorBreak;

        [Tooltip("Damage multiplier when struck by a Lv2 Charged Heavy (1 = none).")]
        [Min(0.1f)] public float ChargedBonusDamage = 1f;

        [Tooltip("Damage multiplier when struck by a Plunging Smash while already open (tipped, dazed, recovering, staggered or unroused lurker). Never bypasses D48 guards.")]
        [Min(0.1f)] public float OpenSmashBonus = 1f;

        [Tooltip("Seconds within which a Player hit and an Echo hit in either order trigger Echo Crossfire (0 = disabled).")]
        [Min(0f)] public float EchoCrossfireWindow = 1.2f;

        [Tooltip("Damage multiplier when Echo Crossfire triggers.")]
        [Min(1f)] public float EchoCrossfireMultiplier = 1.5f;
    }
}
