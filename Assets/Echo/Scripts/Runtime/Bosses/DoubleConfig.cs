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
        [Min(1f)] public float HealthTogether = 1350f;
        [Min(1f)] public float HealthAlone = 580f;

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
        [Min(1f)] public float SwordHoldsTogether = 200f;
        [Min(1f)] public float SwordHoldsAlone = 110f;
        [Min(1f)] public float HeavyStrain = 1.6f;
        [Min(0f)] public float KnockedOpen = 1.7f;

        [Tooltip("Left alone for this long its sword gets firm again, so much in a second.")]
        [Min(0f)] public float SwordRestsAfter = 5f;
        [Min(0f)] public float SwordRestsBy = 30f;

        [Tooltip("Each time its sword was knocked aside, or its other self burst, it holds this share longer the next time, up to so many times.")]
        [Min(0f)] public float SwordLearns = 0.3f;
        [Min(0)] public int SwordLearnsMost = 3;

        [Tooltip("Until somebody has struck it while it was open, its first three openings last at least this long.")]
        [Min(0f)] public float FirstOpen = 2.6f;

        [Tooltip("Something breaks off it every so many-th of its health.")]
        [Min(1)] public int WornPieces = 9;

        [Header("Its openings end (N414)")]
        [Tooltip("In each of its three parts: what is left of how long it stands open after a row, and of the breath between two attacks.")]
        public float[] OpenInPart = { 1f, 0.9f, 0.8f };
        public float[] BreathInPart = { 1f, 0.7f, 0.4f };

        [Tooltip("So much of all its health it bears in one opening, and half as much again in one that somebody earned; then it changes places with an echo of itself. Not again for so long (s).")]
        [Range(0.01f, 1f)] public float OpeningBears = 0.08f;
        [Min(0f)] public float SwapEvery = 9f;

        [Tooltip("More than this share it never loses in one opening, however long ago the last change was.")]
        [Range(0.05f, 1f)] public float OpeningMost = 0.25f;

        [Tooltip("So long it points at the echo it will change places with (s). That one stands this far away (m).")]
        [Min(0.3f)] public float SwapTime = 0.65f;
        [Min(1f)] public float SwapFar = 6.5f;

        [Tooltip("Whoever strikes the echo that is about to help it, or to change places with it, leaves the double open for so long (s).")]
        [Min(0f)] public float FoiledOpen = 1.5f;

        [Header("What your echoes do to it (N427)")]
        [Tooltip("With enough splinters of their echoes in it it can't hold itself together, and stands open for so long (s).")]
        [Min(0f)] public float StrainOpen = 1.9f;

        [Tooltip("An echo that strikes its stance: its blades fly at nobody, and it stands open for so long (s).")]
        [Min(0f)] public float StanceBrokenOpen = 1.5f;

        [Tooltip("One of theirs meets one of its own: so long their blades hold each other, before its own flies to pieces (s).")]
        [Min(0f)] public float MeetTime = 0.3f;

        [Header("Its hand")]
        [Range(0.2f, 1f)] public float MostOfOne = 0.45f;

        [Tooltip("Above this share of your blows you know only one move: it comes in three rhythms.")]
        [Range(0f, 1f)] public float OneTrickFrom = 0.6f;

        [Tooltip("In the last part it does what you do least this often.")]
        [Range(0f, 1f)] public float LeastShare = 0.2f;

        [Header("Its attacks")]
        public Attack LightCombo = new Attack { Windup = 0.5f, Damage = 11f, Reach = 2f, Half = 70f, Open = 0.75f, From = 3f, Travel = 1.6f };

        [Tooltip("After its first cut: how long until the second and until the third, which comes a beat late.")]
        [Min(0.1f)] public float SecondCut = 0.42f;
        [Min(0.1f)] public float ThirdCut = 0.6f;
        [Min(0f)] public float ThirdDamage = 18f;

        [Tooltip("The third goes all round it.")]
        [Min(0.1f)] public float ThirdReach = 1.8f;
        [Min(0f)] public float ThirdParriedOpen = 1.8f;

        [Header("Its combo has more than one end")]
        [Tooltip("So often the third is no quick cut: it draws back over its shoulder, and no blade holds what comes down so long after the second (s).")]
        [Range(0f, 1f)] public float HeavyEndChance = 0.3f;
        [Min(0.45f)] public float HeavyEnd = 0.8f;
        [Min(0f)] public float HeavyEndDamage = 25f;

        [Tooltip("How far that reaches, and half its width (m).")]
        [Min(0.1f)] public float HeavyEndReach = 2.3f;
        [Min(0.05f)] public float HeavyEndHalf = 0.7f;

        [Tooltip("From the second part on a fourth cut follows this often, so long after the third (s); and always after somebody has parried a third one. Then only the fourth opens it.")]
        [Range(0f, 1f)] public float FourthChance = 0.15f;
        [Min(0.45f)] public float FourthCut = 0.55f;

        [Header("Its big blows")]
        public Attack Heavy = new Attack { Windup = 0.65f, Damage = 21f, Reach = 2.1f, Half = 0.6f, Open = 0.9f, From = 2.9f, Travel = 1.4f };
        public Attack ChargedHeavy = new Attack { Windup = 1.1f, Damage = 34f, Reach = 2.4f, Half = 55f, Open = 1.05f, From = 4.6f, Travel = 3f };

        [Tooltip("The two flashes on its blade while it charges. Up to the second any heavy blow breaks the charge.")]
        [Min(0f)] public float FirstFlash = 0.45f;
        [Min(0f)] public float SecondFlash = 0.88f;
        [Min(0f)] public float BrokenOpen = 1.9f;

        public Attack JumpingHeavy = new Attack { Windup = 0.55f, Damage = 25f, Reach = 1.6f, Half = 180f, Open = 1.1f, From = 5.5f, Travel = 5.5f };

        [Tooltip("How high it hangs, how long it rises, and how long the dive takes.")]
        [Min(0.5f)] public float HangHeight = 2.6f;
        [Min(0.05f)] public float RiseTime = 0.24f;
        [Min(0.02f)] public float DiveTime = 0.1f;

        public Attack RollingLunge = new Attack { Windup = 0.55f, Damage = 23f, Reach = 4f, Half = 0.5f, Open = 0.9f, From = 7f, Travel = 4.5f };

        [Tooltip("Of the dash slash's wind-up the roll past them. Then it steps this far into the cut at most (m).")]
        [Min(0.1f)] public float DashRollTime = 0.4f;
        [Min(0f)] public float DashStep = 1.6f;

        [Tooltip("From the end of any roll past somebody to its blow: at least this long, to turn round in (N316). So often it holds the blow back for longer, so that nobody parries by habit (N350).")]
        [Min(0.2f)] public float AfterRoll = 0.36f;
        [Min(0.2f)] public float AfterRollLate = 0.64f;
        [Range(0f, 1f)] public float LateChance = 0.3f;
        public Attack DashSlash = new Attack { Windup = 0.76f, Damage = 16f, Reach = 2.4f, Half = 100f, Open = 0.8f, From = 4.5f, Travel = 6f };
        public Attack Aerial = new Attack { Windup = 0.5f, Damage = 16f, Reach = 2f, Half = 65f, Open = 0.8f, From = 4.4f, Travel = 3.2f };

        [Tooltip("Added to how long it is open when its heavy or its lunge was parried; the third cut of its combo has its own time. All others are only stopped (N305).")]
        [Min(0f)] public float ParriedMore = 0.7f;

        [Min(1f)] public float HeldWindup = 1.5f;

        [Tooltip("From the second part on it holds the blow it does most back this often, for so much longer (s): against everybody who rolls by habit.")]
        [Range(0f, 1f)] public float HoldChance = 0.25f;
        [Min(0f)] public float HeldBack = 0.4f;

        [Tooltip("Against one player alone its blows do this share of their damage.")]
        [Range(0.1f, 1f)] public float DamageAlone = 0.87f;

        [Tooltip("How long a blow counts, and how fast it turns after you while it winds up.")]
        [Min(0.01f)] public float BlowTime = 0.08f;
        [Min(30f)] public float AimTurn = 400f;
        [Min(0f)] public float Knockback = 7f;
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Its habits")]
        [Tooltip("Sword across its breast: whoever strikes it from the front now is answered. So long it waits for that, and then it is open.")]
        [Min(0.1f)] public float StanceTime = 1.1f;
        [Min(0f)] public float StanceOpen = 1f;
        [Min(0.05f)] public float RiposteTime = 0.35f;
        [Min(0f)] public float RiposteDamage = 17f;

        [Tooltip("It steps this far into it at most, and strikes this far from there (m).")]
        [Min(0f)] public float RiposteStep = 0.7f;
        [Min(0.1f)] public float RiposteReach = 2.1f;

        [Tooltip("How often it takes up its stance before an attack: of somebody who parries a lot, and of anybody else.")]
        [Range(0f, 1f)] public float StanceChance = 0.4f;
        [Range(0f, 1f)] public float StanceAnyway = 0.2f;

        [Tooltip("So often it doesn't open when nobody struck its stance: it goes straight on to its next attack.")]
        [Range(0f, 1f)] public float StanceGoesOn = 0.5f;

        [Tooltip("How often it leaves an echo of itself, if that is the habit.")]
        [Range(0f, 1f)] public float EchoChance = 0.45f;

        [Header("Its parry of a heavy blow (N352)")]
        [Tooltip("On its feet and from the front it parries a heavy blow this often, but not again for so long (s). Then its own blow comes after this time; whoever parries that opens it.")]
        [Range(0f, 1f)] public float CounterChance = 0.4f;
        [Min(0f)] public float CounterEvery = 3.5f;
        [Min(0.2f)] public float CounterTime = 0.48f;
        [Min(0f)] public float CounterDamage = 19f;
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
        [Min(1)] public int EchoesMost = 2;
        [Range(0f, 1f)] public float EchoMore = 0.5f;
        [Min(0.3f)] public float EchoApart = 0.7f;

        [Tooltip("The share of the damage: of these, and of the ones it plants out of habit.")]
        [Range(0f, 1f)] public float EchoDamage = 0.75f;
        [Range(0f, 1f)] public float HabitEchoDamage = 0.5f;

        [Header("Together with an echo: one blow after the other")]
        [Tooltip("From the second part on an echo steps out of it this often when it attacks, and strikes from the other side so long after its last blow (s): together, and alone.")]
        [Range(0f, 1f)] public float PairChance = 0.35f;
        [Min(0.3f)] public float PairApart = 0.45f;
        [Min(0.3f)] public float PairApartAlone = 0.7f;

        [Tooltip("It and an echo never strike the same one of you within so short a time of each other (s).")]
        [Min(0f)] public float NeverWithin = 0.22f;

        [Header("An echo lends it a hand, as yours do (N419)")]
        [Tooltip("So long the echo is there before it strikes its blade or throws it (s): strike the echo first, and it comes to nothing. Not again for so long.")]
        [Min(0.6f)] public float CallTime = 0.7f;
        [Min(0f)] public float HelpEvery = 6f;

        [Tooltip("From the second part on, before an attack, this often: the echo strikes its blade, which is fully charged at once and comes this soon (s), from this far (m).")]
        [Range(0f, 1f)] public float StruckChance = 0.4f;
        [Min(0.3f)] public float StruckWindup = 0.42f;
        [Min(0f)] public float StruckTravel = 5.6f;

        [Tooltip("Whoever stays further away than this (m) for so long (s): the echo throws it through the air at them. How long it flies (s) and how far (m).")]
        [Min(1f)] public float ThrownFrom = 6.5f;
        [Min(0f)] public float ThrownAfter = 0.6f;
        [Min(0.5f)] public float ThrownWindup = 0.9f;
        [Min(0f)] public float ThrownTravel = 9f;

        [Header("It gives back what you did to it")]
        [Tooltip("Before an attack this often, but not again for so long (s): it raises its sword before its face, and then come the last blows one of you struck it with in this fight, in the same order.")]
        [Range(0f, 1f)] public float QuoteChance = 0.5f;
        [Min(0f)] public float QuoteEvery = 16f;
        [Min(0.6f)] public float QuoteTime = 0.9f;

        [Tooltip("So many of them, and so long it is open when it has shown them all (s).")]
        [Range(2, 5)] public int QuoteMost = 3;
        [Min(0f)] public float QuoteOpen = 1.6f;

        [Header("It fights all of you at once")]
        [Tooltip("In the middle of a row it goes on at somebody else this often. Whoever has struck its back so often in one attack is always next.")]
        [Range(0f, 1f)] public float OtherChance = 0.35f;
        [Min(1)] public int BackBears = 2;

        [Tooltip("Whoever drinks no further away than this (m) is answered this often.")]
        [Range(0f, 1f)] public float DrinkChance = 0.5f;
        [Min(0f)] public float DrinkReach = 9f;

        [Header("The echo that hunts one of you (N349)")]
        [Tooltip("Before an attack it sends one this often, but not again for so long after the last went home (s).")]
        [Range(0f, 1f)] public float HunterChance = 0.35f;
        [Min(0f)] public float HunterEvery = 13f;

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
        [Min(0f)] public float SnapReach = 2.1f;
        [Min(0f)] public float SnapDamage = 14f;
        [Min(0f)] public float BaitOpen = 1.2f;
        [Min(0f)] public float BaitEvery = 7f;

        [Header("The last part: it is the two of you")]
        [Tooltip("So many attacks of both at once, then it stands still.")]
        [Min(1)] public int TwinAttacks = 2;
        [Min(0f)] public float StillTime = 1.6f;

        [Tooltip("The one that is ready waits at most this long for the other.")]
        [Min(0f)] public float TwinWait = 1f;

        [Tooltip("So often the two go at the same one of you from two sides, one blow after the other; and so often they change over after their first attack. Otherwise each has one of you.")]
        [Range(0f, 1f)] public float BothAtOneChance = 0.35f;
        [Range(0f, 1f)] public float ChangeOverChance = 0.35f;

        [Tooltip("What a blow on its echo costs it, how much that echo bears before it bursts, and how long it is open then.")]
        [Range(0f, 1f)] public float TwinShare = 0.5f;
        [Min(1f)] public float TwinHolds = 200f;
        [Min(0f)] public float TwinBurstOpen = 1.9f;

        [Header("While one of you is down")]
        [Tooltip("It stands over them this long, then goes for the other one.")]
        [Min(0f)] public float GuardFor = 3.5f;

        [Header("Between the parts, and when you come again")]
        [Min(0f)] public float BreakTime = 1.6f;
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
