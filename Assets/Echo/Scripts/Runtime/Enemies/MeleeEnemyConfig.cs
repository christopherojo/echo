using System;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>Which of its two attacks a melee enemy is using.</summary>
    public enum MeleeAttackKind
    {
        /// <summary>Long and narrow: step aside.</summary>
        Lunge,

        /// <summary>Short and wide: back away, or parry.</summary>
        Cut,
    }

    /// <summary>Timing, reach and damage of one melee attack.</summary>
    [Serializable]
    public struct MeleeAttack
    {
        [Tooltip("Telegraph before the hit (s).")]
        [Min(0f)] public float WindupTime;

        [Tooltip("It stops turning toward the target this long before the hit (s).")]
        [Min(0f)] public float WindupLockTime;

        [Tooltip("How long the hitbox is live (s).")]
        [Min(0.01f)] public float StrikeTime;

        [Tooltip("Distance it moves forward while the hitbox is live (m).")]
        [Min(0f)] public float StepDistance;

        [Tooltip("Stands still afterwards (s): the opening to punish it.")]
        [Min(0f)] public float RecoverTime;

        [Tooltip("Damage to a player.")]
        [Min(0f)] public float Damage;

        [Tooltip("Knockback speed on the player (m/s).")]
        [Min(0f)] public float PlayerKnockbackSpeed;

        [Tooltip("Hitbox centre relative to its feet, in its local space (m).")]
        public Vector3 HitboxCenter;

        [Tooltip("Hitbox size (m).")]
        public Vector3 HitboxSize;

        [Tooltip("It moves this far early in the recovery (m): above 0 it slides on, below 0 it steps back.")]
        public float RecoverStep;

        [Tooltip("The hitbox is a disc as wide as its x, and the blow goes round it once while it is live, from its right hand over the " +
            "front: it hits each player as it comes by, unless they are in the air just then. 0: everywhere at once. 1: once round.")]
        [Range(0f, 1f)] public float Round;
    }

    /// <summary>
    /// The Lunger: chases, winds up with a visible tell, then either lunges (long, narrow) or cuts wide (short, broad).
    /// Each has its own answer, so the player has to read which one is coming. Long recoveries to punish.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Melee Enemy Config", fileName = "Lunger")]
    public sealed class MeleeEnemyConfig : EnemyConfig
    {
        [Header("Lunge")]
        [Tooltip("Starts winding up when the target is this close (m).")]
        [Min(0f)] public float AttackRange = 2.2f;

        [Tooltip("Telegraph before the lunge (s). It glows during this time.")]
        [Min(0f)] public float WindupTime = 0.6f;

        [Tooltip("It stops turning toward the target this long before the lunge (s), so a late dodge works.")]
        [Min(0f)] public float WindupLockTime = 0.25f;

        [Tooltip("How long the lunge's hitbox is live (s).")]
        [Min(0.01f)] public float StrikeTime = 0.15f;

        [Tooltip("Distance covered by the lunge (m).")]
        [Min(0f)] public float StrikeLungeDistance = 1.4f;

        [Tooltip("Stands still after the lunge (s): the opening to punish it.")]
        [Min(0f)] public float RecoverTime = 0.8f;

        [Tooltip("Damage to a player.")]
        [Min(0f)] public float Damage = 15f;

        [Tooltip("Knockback speed on the player (m/s).")]
        [Min(0f)] public float PlayerKnockbackSpeed = 7f;

        [Tooltip("Hitbox centre relative to its feet, in its local space (m).")]
        public Vector3 HitboxCenter = new Vector3(0f, 0.7f, 0.9f);

        [Tooltip("Hitbox size (m).")]
        public Vector3 HitboxSize = new Vector3(1.4f, 1.2f, 1.4f);

        [Tooltip("It moves this far early in the recovery (m): above 0 it slides on, below 0 it steps back.")]
        public float RecoverStep = 0f;

        [Tooltip("Its lunge is a hook: it pulls a player toward it at that speed, and always, whatever they were doing.")]
        public bool Hooks;

        [Header("Wide cut")]
        [Tooltip("Prefers the wide cut when the target is this close (m), and the lunge beyond it.")]
        [Min(0f)] public float CutRange = 1.7f;

        [Tooltip("It never makes the same attack more often than this in a row. 0: no limit, only the distance decides.")]
        [Min(0)] public int SameAttackLimit = 2;

        public MeleeAttack Cut = new MeleeAttack
        {
            WindupTime = 0.75f,
            WindupLockTime = 0.15f,
            StrikeTime = 0.2f,
            StepDistance = 0.3f,
            RecoverTime = 0.7f,
            Damage = 12f,
            PlayerKnockbackSpeed = 6f,
            HitboxCenter = new Vector3(0f, 0.8f, 0.7f),
            HitboxSize = new Vector3(3.4f, 1.2f, 1.9f),
        };

        [Header("Swing feel")]
        [Tooltip("It gathers itself with a step back this far during a wind-up (m).")]
        [Min(0f)] public float WindupStepBack = 0.2f;

        [Tooltip("Its blade glints gold this long before either attack lands (s): the moment to parry. 0 for no glint.")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Light hits")]
        [Tooltip("On: light hits never interrupt an attack; only heavies, the combo finisher and parries do. Off: every hit interrupts it.")]
        public bool ResistLightHits = true;

        [Tooltip("With ResistLightHits: how long a light hit makes it flinch when it isn't attacking (s).")]
        [Min(0f)] public float LightFlinchDuration = 0.2f;

        [Header("Charge")]
        [Tooltip("Its lunge is a charge: an even run that can't be parried, throws a player and ends there. Blows from the front glance " +
            "off its horns, and running into a wall dazes it. While it waits it trots round you, looking where it goes.")]
        public bool Charges;

        [Tooltip("Ground speed at which its gallop keeps pace (m/s).")]
        [Min(0.1f)] public float ChargeStride = 10.5f;

        [Tooltip("Running into something solid leaves it dazed this long (s).")]
        [Min(0f)] public float WallDazeTime = 1.8f;

        [Tooltip("A run that ends free, on neither a player nor a wall, is followed by another at once, up to this many in a row.")]
        [Min(1)] public int ChargeRuns = 1;

        [Tooltip("That many more while two or more players are standing.")]
        [Min(0)] public int ExtraRunsTogether = 0;

        [Tooltip("The wind-up before each further run (s).")]
        [Min(0f)] public float NextRunWindupTime = 0.45f;

        [Tooltip("What its feet throw up, in the light and in the shade.")]
        public Color DustLight = new Color(0.98f, 0.99f, 1f);
        public Color DustShade = new Color(0.78f, 0.86f, 0.96f);

        [Header("Burning wake")]
        [Tooltip("A run leaves burning patches this big (m). 0: none.")]
        [Min(0f)] public float WakeRadius = 0f;

        [Tooltip("One patch for so much of the way (m).")]
        [Min(0.1f)] public float WakeSpacing = 1.1f;

        [Tooltip("How long they burn (s).")]
        [Min(0f)] public float WakeTime = 1.6f;

        [Min(0f)] public float WakeDamage = 5f;

        [Header("Cast")]
        [Tooltip("Its lunge is a throw: it stays where it is and what it holds flies out on a chain, as far as StrikeLungeDistance in StrikeTime. " +
            "Coming back, it hurts nobody. A parry pulls the thrower to whoever parried.")]
        public bool Casts;

        [Tooltip("What flies out hits within this distance of its middle (m).")]
        [Min(0f)] public float CastRadius = 0.55f;

        [Header("Guard")]
        [Tooltip("It catches a plunging smash from the front on its weapon, and stands braced this long (s). 0: it can't. " +
            "Never while it recovers or staggers.")]
        [Min(0f)] public float CatchTime = 0f;

        [Tooltip("The angle in front of it that its horns or its raised weapon cover (degrees).")]
        [Range(0f, 360f)] public float GuardCover = 170f;

        [Header("Footing")]
        [Tooltip("It won't walk, step or charge over a drop, and turns round when a wall is in its way.")]
        public bool WatchesItsStep;

        [Header("Dusk")]
        [Tooltip("It hangs in the air: it goes to the height of what it is after, and water means nothing to it.")]
        public bool Flies;

        [Tooltip("It goes for the party's light, not for the party, whenever that burns within LightRange (m).")]
        public bool SeeksLight;
        [Min(0f)] public float LightRange = 14f;

        [Tooltip("It lies hidden: nothing shows its health until somebody has roused it or hit it.")]
        public bool Lurks;

        [Tooltip("In water, its attack comes a second time, in the same place, so long after the first is over (s). 0: it doesn't.")]
        [Min(0f)] public float WakeDelay = 0f;

        [Tooltip("The share of the attack's damage that the second one does.")]
        [Range(0f, 2f)] public float WakeStrength = 0.8f;

        [Header("Forest")]
        [Tooltip("It stands rooted. For its lunge it goes under the ground, runs along there, and comes up beside whoever it is after.")]
        public bool Digs;

        [Tooltip("How fast it runs underground (m/s), at most how long (s), and how long the ground heaves before it comes up (s).")]
        [Min(0f)] public float DigSpeed = 6f;
        [Min(0f)] public float DigTime = 2.6f;
        [Min(0f)] public float HeaveTime = 0.5f;

        [Tooltip("It hangs in the air over whoever it is after, follows them as it winds up, and falls onto its own shadow. It lies there while it recovers.")]
        public bool Drops;

        [Tooltip("How high above them (m).")]
        [Min(0f)] public float HoverHeight = 3.2f;

        [Tooltip("Its lunge is the stroke of a bell: a ring of air goes out and dazes whoever it meets, and all other enemies near stop waiting for their turns and hurry. Alone, it comes for you.")]
        public bool Tolls;

        [Tooltip("How far it carries (m), how long it works (s), and how much faster they walk.")]
        [Min(0f)] public float TollRadius = 14f;
        [Min(0f)] public float TollTime = 6f;
        [Min(1f)] public float TollHaste = 1.35f;

        [Tooltip("The ring of air: how far it goes (m) and how fast (m/s). A roll as it passes goes through it, a parry toward the bell throws it back.")]
        [Min(0f)] public float RingRadius = 9f;
        [Min(1f)] public float RingSpeed = 13f;

        [Tooltip("What it does: some damage, and nothing but a parry for so long (s). After that no bell dazes them again for the rest (s).")]
        [Min(0f)] public float RingDamage = 6f;
        [Min(0f)] public float RingDaze = 1f;
        [Min(0f)] public float RingRest = 5f;

        [Header("Lost Valley")]
        [Tooltip("The chance that a cut is followed at once by one back from the other end. Never twice running, so 0.5 makes it one in three.")]
        [Range(0f, 1f)] public float OtherEndChance = 0f;

        [Tooltip("The share of its turning speed that is left while it winds up; no enemy keeps more than MeleeEnemyBrain.WindupTurnMultiplier.")]
        [Range(0f, 1f)] public float WindupTurn = 1f;

        [Tooltip("Whoever its hook has pulled in gets its cut next, after a wind-up this long (s); a second cut from the other end takes as long. 0: they don't.")]
        [Min(0f)] public float FollowUpTime = 0f;

        [Tooltip("Blows that come from within this angle of straight behind it (degrees) count so many times.")]
        [Range(0f, 180f)] public float BackAngle = 65f;
        [Min(0f)] public float BackDamage = 1f;

        [Tooltip("A heavy blow there makes it spill what it carries: it is open this long (s), and every blow counts so many times. 0: never.")]
        [Min(0f)] public float SpillTime = 0f;
        [Min(0f)] public float SpillDamage = 1f;

        [Tooltip("What whoever smashes down on its raised weapon gets for it (see CatchTime). 0: nothing.")]
        [Min(0f)] public float CatchDamage = 0f;

        [Header("Waiting for its turn")]
        [Tooltip("After an attack it keeps its distance this long before the next (s); before its first, half as long. Not from someone within CutRange.")]
        [Min(0f)] public float RestTime = 0f;

        [Tooltip("While another enemy is attacking the same player, it circles at about this distance (m).")]
        [Min(0f)] public float WaitDistance = 3.4f;

        [Tooltip("Speed while circling or backing off (m/s).")]
        [Min(0f)] public float CircleSpeed = 1.6f;

        [Tooltip("Ground speed at which its walking take keeps pace (m/s).")]
        [Min(0.1f)] public float Stride = EnemyMotions.LungerStride;

        [Header("Shell")]
        [Tooltip("Share of a blow's damage that gets through while it is on its feet. 1: it has no shell. A heavy blow from the ground, " +
            "a parry or a wave tips a shelled one over; a plunging smash only lands on its lid.")]
        [Range(0f, 1f)] public float ShellDamage = 1f;

        [Tooltip("How long it lies on its back, rocking up again included (s).")]
        [Min(0f)] public float TippedTime = 2.8f;

        [Tooltip("The last part of that: rocking back onto its feet (s).")]
        [Min(0f)] public float RightingTime = 0.5f;

        [Tooltip("Blows on its belly do this many times their damage.")]
        [Min(0f)] public float BellyDamage = 1.5f;

        public bool HasShell => ShellDamage < 1f;

        public MeleeAttack Lunge => new MeleeAttack
        {
            WindupTime = WindupTime,
            WindupLockTime = WindupLockTime,
            StrikeTime = StrikeTime,
            StepDistance = StrikeLungeDistance,
            RecoverTime = RecoverTime,
            Damage = Damage,
            PlayerKnockbackSpeed = PlayerKnockbackSpeed,
            HitboxCenter = HitboxCenter,
            HitboxSize = HitboxSize,
            RecoverStep = RecoverStep,
        };

        public MeleeAttack Attack(MeleeAttackKind kind) => kind == MeleeAttackKind.Cut ? Cut : Lunge;
    }
}
