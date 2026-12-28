using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The numbers of the players' own double (docs/design/enemies/old-capital.md). Metres, seconds, degrees.</summary>
    [CreateAssetMenu(menuName = "Echo/Double Config", fileName = "Double")]
    public sealed class DoubleConfig : ScriptableObject
    {
        /// <summary>One of the players' attacks, the way it does it.</summary>
        [Serializable]
        public sealed class Attack
        {
            [Tooltip("From its first pose to the blow.")]
            [Min(0.1f)] public float Windup = 0.5f;
            [Min(0f)] public float Damage = 14f;
            [Min(0.1f)] public float Reach = 2f;

            [Tooltip("Half its width: degrees to each side, or metres for a narrow one.")]
            [Min(0.05f)] public float Half = 60f;

            [Tooltip("So long it is open after it.")]
            [Min(0f)] public float Open = 0.8f;

            [Tooltip("It begins when its target is this near.")]
            [Min(0.5f)] public float From = 3f;

            [Tooltip("The furthest it carries itself while winding up.")]
            [Min(0f)] public float Travel = 1.5f;
        }

        [Header("Health")]
        [Min(1f)] public float HealthTogether = 1250f;
        [Min(1f)] public float HealthAlone = 555f;

        [Tooltip("The second and the third part begin at this share of its health.")]
        [Range(0f, 1f)] public float SecondPart = 0.667f;
        [Range(0f, 1f)] public float ThirdPart = 0.333f;

        [Header("What it knows about you")]
        [Tooltip("A blow above this share of yours finds its sword already there; below the second it has never seen it.")]
        [Range(0f, 1f)] public float KnownFrom = 0.25f;
        [Range(0f, 1f)] public float UnknownBelow = 0.08f;

        [Tooltip("What goes through of a known blow, and what is left of that when you do hardly anything else.")]
        [Range(0f, 1f)] public float KnownThrough = 0.8f;
        [Range(0f, 1f)] public float StaleThrough = 0.6f;
        [Range(0f, 1f)] public float StaleFrom = 0.6f;
        [Min(1f)] public float UnknownThrough = 1.4f;

        [Tooltip("All you did on the way here weighs as much as this many blows; each one in this fight weighs the second number.")]
        [Min(1f)] public float PastWeight = 135f;
        [Min(0f)] public float LearnWeight = 5f;

        [Tooltip("The same blow again and again: what goes through of the first, second, third... in a row.")]
        public float[] InARow = { 1f, 0.9f, 0.8f, 0.65f, 0.5f };

        [Header("What a blow does to it. Open: all of it")]
        [Tooltip("What goes through from the front while its sword is there, and from behind. The front reaches this far to each side.")]
        [Range(0f, 1f)] public float GuardShare = 0.35f;
        [Range(0f, 1f)] public float BackShare = 0.7f;
        [Range(0f, 180f)] public float FrontAngle = 80f;

        [Tooltip("Blows on its sword drive it back this far (m).")]
        [Min(0f)] public float Recoil = 0.35f;

        [Tooltip("So much damage on its sword knocks it aside, heavy blows counting this much more, and it is open for so long.")]
        [Min(1f)] public float SwordHoldsTogether = 120f;
        [Min(1f)] public float SwordHoldsAlone = 70f;
        [Min(1f)] public float HeavyStrain = 1.6f;
        [Min(0f)] public float KnockedOpen = 1.7f;

        [Tooltip("Left alone for this long its sword gets firm again, so much in a second.")]
        [Min(0f)] public float SwordRestsAfter = 5f;
        [Min(0f)] public float SwordRestsBy = 30f;

        [Tooltip("Until somebody has struck it while it was open, its first three openings last at least this long.")]
        [Min(0f)] public float FirstOpen = 2.6f;

        [Tooltip("Something breaks off it every so many-th of its health.")]
        [Min(1)] public int WornPieces = 9;

        [Header("Its hand")]
        [Range(0.2f, 1f)] public float MostOfOne = 0.45f;

        [Tooltip("Above this share of your blows you know only one move: it comes in three rhythms.")]
        [Range(0f, 1f)] public float OneTrickFrom = 0.6f;

        [Tooltip("In the last part it does what you do least this often.")]
        [Range(0f, 1f)] public float LeastShare = 0.2f;

        [Header("Its attacks")]
        public Attack LightCombo = new Attack { Windup = 0.5f, Damage = 10f, Reach = 2f, Half = 70f, Open = 0.85f, From = 3f, Travel = 1.6f };

        [Tooltip("After its first cut: how long until the second and until the third, which comes a beat late.")]
        [Min(0.1f)] public float SecondCut = 0.42f;
        [Min(0.1f)] public float ThirdCut = 0.6f;
        [Min(0f)] public float ThirdDamage = 16f;

        [Tooltip("The third goes all round it.")]
        [Min(0.1f)] public float ThirdReach = 1.8f;
        [Min(0f)] public float ThirdParriedOpen = 2f;

        public Attack Heavy = new Attack { Windup = 0.65f, Damage = 18f, Reach = 2.1f, Half = 0.6f, Open = 1.05f, From = 2.9f, Travel = 1.4f };
        public Attack ChargedHeavy = new Attack { Windup = 1.1f, Damage = 30f, Reach = 2.4f, Half = 55f, Open = 1.2f, From = 4.6f, Travel = 3f };

        [Tooltip("The two flashes on its blade while it charges. Up to the second any heavy blow breaks the charge.")]
        [Min(0f)] public float FirstFlash = 0.45f;
        [Min(0f)] public float SecondFlash = 0.88f;
        [Min(0f)] public float BrokenOpen = 2.2f;

        public Attack JumpingHeavy = new Attack { Windup = 0.55f, Damage = 22f, Reach = 1.6f, Half = 180f, Open = 1.25f, From = 5.5f, Travel = 5.5f };

        [Tooltip("How high it hangs, how long it rises, and how long the dive takes.")]
        [Min(0.5f)] public float HangHeight = 2.6f;
        [Min(0.05f)] public float RiseTime = 0.24f;
        [Min(0.02f)] public float DiveTime = 0.1f;

        public Attack RollingLunge = new Attack { Windup = 0.55f, Damage = 20f, Reach = 4f, Half = 0.5f, Open = 1.05f, From = 7f, Travel = 4.5f };

        [Tooltip("Of the dash slash's wind-up the roll past them. Then it steps this far into the cut at most (m).")]
        [Min(0.1f)] public float DashRollTime = 0.4f;
        [Min(0f)] public float DashStep = 1.6f;

        [Tooltip("From the end of any roll past somebody to its blow: at least this long, to turn round in (N316). So often it holds the blow back for longer, so that nobody parries by habit (N350).")]
        [Min(0.2f)] public float AfterRoll = 0.36f;
        [Min(0.2f)] public float AfterRollLate = 0.64f;
        [Range(0f, 1f)] public float LateChance = 0.3f;
        public Attack DashSlash = new Attack { Windup = 0.76f, Damage = 14f, Reach = 2.4f, Half = 100f, Open = 0.9f, From = 4.5f, Travel = 6f };
        public Attack Aerial = new Attack { Windup = 0.5f, Damage = 14f, Reach = 2f, Half = 65f, Open = 0.9f, From = 4.4f, Travel = 3.2f };

        [Tooltip("Added to how long it is open when its heavy or its lunge was parried; the third cut of its combo has its own time. All others are only stopped (N305).")]
        [Min(0f)] public float ParriedMore = 0.7f;

        [Min(1f)] public float HeldWindup = 1.5f;

        [Tooltip("How long a blow counts, and how fast it turns after you while it winds up.")]
        [Min(0.01f)] public float BlowTime = 0.08f;
        [Min(30f)] public float AimTurn = 400f;
        [Min(0f)] public float Knockback = 7f;
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Its habits")]
        [Tooltip("Sword across its breast: whoever strikes it from the front now is answered. So long it waits for that, and then it is open.")]
        [Min(0.1f)] public float StanceTime = 1.1f;
        [Min(0f)] public float StanceOpen = 1.2f;
        [Min(0.05f)] public float RiposteTime = 0.35f;
        [Min(0f)] public float RiposteDamage = 14f;
        [Min(0.1f)] public float RiposteReach = 2.8f;

        [Tooltip("How often it takes up its stance before an attack: of somebody who parries a lot, and of anybody else.")]
        [Range(0f, 1f)] public float StanceChance = 0.4f;
        [Range(0f, 1f)] public float StanceAnyway = 0.2f;

        [Tooltip("How often it leaves an echo of itself, if that is the habit.")]
        [Range(0f, 1f)] public float EchoChance = 0.45f;

        [Header("Its parry of a heavy blow (N352)")]
        [Tooltip("On its feet and from the front it parries a heavy blow this often, but not again for so long (s). Then its own blow comes after this time; whoever parries that opens it.")]
        [Range(0f, 1f)] public float CounterChance = 0.3f;
        [Min(0f)] public float CounterEvery = 4f;
        [Min(0.2f)] public float CounterTime = 0.48f;
        [Min(0f)] public float CounterDamage = 16f;
        [Min(0f)] public float CounterOpen = 1.5f;

        [Header("Its roll out of the way")]
        [Tooltip("It leans this long the way it will roll, rolls this far, and does so at most this often.")]
        [Min(0f)] public float LeanTime = 0.16f;
        [Min(0.1f)] public float RollTime = 0.38f;
        [Min(0.1f)] public float RollLength = 3.4f;
        [Min(0f)] public float RollEvery = 5f;

        [Header("Echoes of itself")]
        [Tooltip("Every so many attacks one is played again, so long after it began, together and alone.")]
        [Min(1)] public int EchoEvery = 3;
        [Min(0.5f)] public float EchoAfter = 2f;
        [Min(0.5f)] public float EchoAfterAlone = 3f;

        [Tooltip("Each waits up to so much longer or shorter than that (s): nobody can count on it (N353).")]
        [Min(0f)] public float EchoSpread = 0.9f;

        [Tooltip("At most so many at once; after each one so often another comes from another side with another of its moves, at least this long after the last (s).")]
        [Min(1)] public int EchoesMost = 3;
        [Range(0f, 1f)] public float EchoMore = 0.5f;
        [Min(0.3f)] public float EchoApart = 0.7f;

        [Tooltip("The share of the damage: of these, and of the ones it plants out of habit.")]
        [Range(0f, 1f)] public float EchoDamage = 0.75f;
        [Range(0f, 1f)] public float HabitEchoDamage = 0.5f;

        [Header("The echo that hunts one of you (N349)")]
        [Tooltip("Before an attack it sends one this often, but not again for so long after the last went home (s).")]
        [Range(0f, 1f)] public float HunterChance = 0.35f;
        [Min(0f)] public float HunterEvery = 15f;

        [Tooltip("So long it points its sword at you before the echo steps out.")]
        [Min(0.1f)] public float SendTime = 0.7f;

        [Tooltip("It hunts for so long, up to so much more or less (s).")]
        [Min(1f)] public float HunterTime = 7f;
        [Min(0f)] public float HunterSpread = 2f;
        [Min(1f)] public float HunterSpeed = 7.5f;

        [Tooltip("Between two of its blows (s), and their damage against the double's own.")]
        [Min(0f)] public float HunterBreath = 0.55f;
        [Range(0f, 1f)] public float HunterDamage = 0.65f;

        [Tooltip("A blade pushes it back this far (m). It goes home this fast (m/s), and a parried one leaves the double open for so long (s).")]
        [Min(0f)] public float HunterPushed = 0.9f;
        [Min(1f)] public float HunterHome = 19f;
        [Min(0f)] public float HunterOpen = 1.7f;

        [Header("On its feet")]
        [Tooltip("As fast as you, and a little faster after somebody who only runs.")]
        [Min(1f)] public float RunSpeed = 7f;
        [Min(1f)] public float ChaseSpeed = 9.2f;
        [Min(0f)] public float ChaseAfter = 0.9f;

        [Tooltip("After so long a chase it takes the move that reaches furthest.")]
        [Min(0f)] public float ReachAfter = 1.8f;

        [Tooltip("At least so long between two attacks.")]
        [Min(0f)] public float Breath = 0.3f;

        [Tooltip("It turns its sword over before it changes to the other one's style.")]
        [Min(0.1f)] public float TurnOverTime = 0.5f;

        [Tooltip("So many attacks at one of you before it does.")]
        [Min(1)] public int RoundLeast = 2;
        [Min(1)] public int RoundMost = 3;

        [Tooltip("Whoever it has left alone for this long is next.")]
        [Min(1f)] public float LeftAlone = 8f;

        [Header("Your favourite move from too far away")]
        [Min(0f)] public float BaitFrom = 2.9f;
        [Min(0f)] public float BaitTo = 7f;
        [Min(0.05f)] public float SnapTime = 0.3f;
        [Min(0f)] public float SnapReach = 2.4f;
        [Min(0f)] public float SnapDamage = 12f;
        [Min(0f)] public float BaitOpen = 1.4f;
        [Min(0f)] public float BaitEvery = 7f;

        [Header("The last part: it is the two of you")]
        [Tooltip("So many attacks of both at once, then it stands still.")]
        [Min(1)] public int TwinAttacks = 2;
        [Min(0f)] public float StillTime = 1.9f;

        [Tooltip("The one that is ready waits at most this long for the other.")]
        [Min(0f)] public float TwinWait = 1f;

        [Tooltip("What a blow on its echo costs it, how much that echo bears before it bursts, and how long it is open then.")]
        [Range(0f, 1f)] public float TwinShare = 0.5f;
        [Min(1f)] public float TwinHolds = 110f;
        [Min(0f)] public float TwinBurstOpen = 2.2f;

        [Header("While one of you is down")]
        [Tooltip("It stands over them this long, then goes for the other one.")]
        [Min(0f)] public float GuardFor = 3.5f;

        [Header("Between the parts, and when you come again")]
        [Min(0f)] public float BreakTime = 1.8f;
        [Min(0f)] public float AgainTime = 1.2f;

        [Header("Its size (m)")]
        [Min(0.1f)] public float BodyRadius = 0.42f;

        public Attack For(GuardMove move) => move switch
        {
            GuardMove.LightCombo => LightCombo,
            GuardMove.Heavy => Heavy,
            GuardMove.ChargedHeavy => ChargedHeavy,
            GuardMove.JumpingHeavy => JumpingHeavy,
            GuardMove.RollingLunge => RollingLunge,
            GuardMove.DashSlash => DashSlash,
            GuardMove.Aerial => Aerial,
            _ => throw new ArgumentOutOfRangeException(nameof(move), move, "A habit is no attack."),
        };
    }
}
