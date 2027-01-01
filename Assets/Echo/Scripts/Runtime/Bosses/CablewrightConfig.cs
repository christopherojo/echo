using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the Cablewright's moves. The times follow its take: change them only with it.</summary>
    [Serializable]
    public struct WrightMove
    {
        [Tooltip("Take: the blow, the throw or the run begins here (s). Until then the body says what comes.")]
        [Min(0f)] public float Tell;

        [Tooltip("Take: from here on it no longer turns after anybody (s).")]
        [Min(0f)] public float Lock;

        [Tooltip("Turning until then (degrees per second).")]
        [Min(0f)] public float TurnSpeed;

        [Tooltip("Take: how long it needs after the move before it walks again (s).")]
        [Min(0f)] public float Rest;

        [Min(0f)] public float Damage;

        [Tooltip("Speed it knocks a player away with (m/s).")]
        [Min(0f)] public float Knockback;
    }

    /// <summary>
    /// The fight against the Cablewright (docs/gameplay/guard-boss/DESIGN.md). Arrays hold one number for each of its three stages.
    /// Its takes come from Art/Blender/Claude/Cablewright (30 frames a second).
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Cablewright Config", fileName = "Cablewright")]
    public sealed class CablewrightConfig : ScriptableObject
    {
        /// <summary>Its takes have so many pictures a second.</summary>
        public const float Rate = 30f;

        [Header("Strength")]
        [Min(1f)] public float MaxHealth = 620f;

        [Tooltip("More of it for a partner who is there when the fight starts.")]
        [Min(0f)] public float PartnerHealth = 700f;

        [Tooltip("The second and the third stage begin at these shares of its health.")]
        public float[] Stages = { 0.66f, 0.33f };

        [Tooltip("What a blow does while the line is wound in and the wheel is full (share).")]
        [Range(0f, 1f)] public float ArmouredShare = 0.35f;

        [Tooltip("What a blow does while it is nailed fast or parried (times).")]
        [Min(1f)] public float OpenShare = 1.5f;

        [Tooltip("One opening costs it this much of its whole health at the most (share). Then it tears itself loose.")]
        [Range(0.05f, 1f)] public float OpeningMost = 0.3f;

        [Tooltip("So long that takes it (s), and so short is an opening once this stage is won anyway.")]
        [Min(0f)] public float TearTime = 0.45f;

        [Header("The pin in the ground")]
        [Tooltip("Blows until it is nailed fast, for one player. A light one counts one, a heavy one two.")]
        [Min(1)] public int NotchesAlone = 5;

        [Tooltip("The same for two.")]
        [Min(1)] public int NotchesTogether = 8;

        [Tooltip("So many more for the third one a fight is meant for, and again for the fourth. Never for more than one beyond those who really stand there.")]
        [Min(0)] public int NotchesForEach = 2;

        [Tooltip("With two pins out each needs this share of that.")]
        [Range(0.1f, 1f)] public float NotchesOfTwo = 0.75f;

        [Tooltip("Nailed fast, it stands open this long (s).")]
        [Min(0f)] public float NailedTime = 3.8f;

        [Tooltip("The same between two nailed pins (s).")]
        [Min(0f)] public float NailedTwiceTime = 5f;

        [Tooltip("After a parried throw, after its echo let go of its line, and when the players' echoes have worn it down (s). A parried cuff does not open it.")]
        [Min(0f)] public float ParryOpenTime = 1.8f;

        [Header("Between moves")]
        [Tooltip("Its moves run this much faster (times). A wind-up is never made shorter than 0.6 s that way, nor than 0.45 s within a row.")]
        public float[] Pace = { 1.05f, 1.15f, 1.25f };

        [Tooltip("Shortest time between two moves (s).")]
        public float[] Pauses = { 0.6f, 0.42f, 0.3f };

        [Tooltip("After a row of several moves it gets its breath, standing still with its wheel bare (s); longer after a longer row.")]
        [Min(0f)] public float WindedTime = 1.4f;

        [Tooltip("The same, times this, while its line is out.")]
        [Range(0f, 1f)] public float OutPause = 0.7f;
        [Min(0f)] public float WalkSpeed = 2.7f;

        [Tooltip("After somebody far away (m/s).")]
        [Min(0f)] public float HurrySpeed = 4.4f;
        [Min(0f)] public float SideSpeed = 1.9f;
        [Min(0f)] public float TurnSpeed = 210f;

        [Tooltip("It walks at people until they are this near (m).")]
        [Min(0f)] public float Near = 5.5f;

        [Header("Cast: swung round twice, thrown at somebody. Can be parried; missed, the pin sticks.")]
        public WrightMove Cast = new WrightMove { Tell = 0.95f, Lock = 0.78f, TurnSpeed = 240f, Rest = 0.45f, Damage = 22f, Knockback = 12f };

        [Tooltip("The second one, in the last stage, follows out of the first.")]
        public WrightMove CastAgain = new WrightMove { Tell = 0.7f, Lock = 0.55f, TurnSpeed = 420f, Rest = 0.45f, Damage = 22f, Knockback = 12f };

        [Tooltip("The pin flies this fast (m/s) ...")]
        [Min(1f)] public float PinSpeed = 24f;

        [Tooltip("... and sticks this far behind whoever it was meant for (m), but ...")]
        [Min(0f)] public float PinPast = 1.6f;

        [Tooltip("... at least this far from its thrower (m).")]
        [Min(0f)] public float PinLeast = 5f;
        [Min(0f)] public float PinRadius = 0.5f;

        [Tooltip("It throws ahead of whoever runs, but no further than this (m).")]
        [Min(0f)] public float LeadMost = 4f;

        [Tooltip("How long before the blow the glint shows (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Answers: to whoever runs away, and to whoever drinks")]
        [Tooltip("Somebody this far away (m) ...")]
        [Min(0f)] public float FarAway = 10f;

        [Tooltip("... for this long (s) is thrown at, and it flies after its pin at once.")]
        [Min(0f)] public float FarTime = 2f;

        [Tooltip("At least this long between two such hunts (s).")]
        [Min(0f)] public float HuntEvery = 11f;

        [Tooltip("It throws at somebody who drinks this often (share) ...")]
        [Range(0f, 1f)] public float DrinkShare = 0.5f;

        [Tooltip("... if they are no further away than this (m).")]
        [Min(0f)] public float DrinkReach = 15f;

        [Header("Round: runs round the pin, and the line mows at knee height. Jump it.")]
        public WrightMove Round = new WrightMove { Tell = 0.75f, Lock = 0.75f, TurnSpeed = 260f, Rest = 0.55f, Damage = 18f, Knockback = 10f };

        [Tooltip("How far round (degrees).")]
        public float[] RoundTurn = { 360f, 540f, 540f };

        [Tooltip("How fast (degrees per second).")]
        public float[] RoundSpeed = { 145f, 172f, 198f };

        [Tooltip("It lets the line out to this length as it runs (m) ...")]
        [Min(0f)] public float RoundReach = 9.5f;

        [Tooltip("... this fast (m/s).")]
        [Min(0f)] public float RoundPayOut = 3.2f;

        [Tooltip("From the second stage on it may turn back after this much of the way (share). It stands for a moment first (s).")]
        [Range(0f, 1f)] public float TurnBackAt = 0.55f;
        [Min(0f)] public float TurnBackWait = 0.5f;

        [Tooltip("Feet at least this high are clear of the line (m).")]
        [Min(0f)] public float LineHeight = 0.5f;

        [Tooltip("Half the line's thickness, a player's own included (m).")]
        [Min(0f)] public float LineHalfWidth = 0.32f;

        [Header("Ripple: a hump runs along the line to the pin. Jump it, or off the line.")]
        public WrightMove Ripple = new WrightMove { Tell = 0.7f, Lock = 0.5f, TurnSpeed = 260f, Rest = 0.75f, Damage = 16f, Knockback = 9f };

        [Min(1f)] public float RippleSpeed = 13f;

        [Tooltip("It throws whoever is this near to the hump (m) ...")]
        [Min(0f)] public float RippleRadius = 0.8f;

        [Tooltip("... and, as it reaches the pin, whoever is this near to that (m).")]
        [Min(0f)] public float RippleBurst = 2.2f;

        [Tooltip("Feet at least this high are clear of either (m).")]
        [Min(0f)] public float RippleHeight = 0.55f;

        [Header("Zip: flies along its line to the pin, wheel first, and tears it out. Get off the line.")]
        public WrightMove Zip = new WrightMove { Tell = 0.8f, Lock = 0.6f, TurnSpeed = 420f, Rest = 0.75f, Damage = 24f, Knockback = 14f };

        [Min(1f)] public float ZipSpeed = 17f;
        [Min(0f)] public float ZipHalfWidth = 1.25f;

        [Header("Haul: drags its pins home. Jump them.")]
        public WrightMove Haul = new WrightMove { Tell = 0.6f, Lock = 0.4f, TurnSpeed = 420f, Rest = 0.35f, Damage = 16f, Knockback = 10f };

        [Min(1f)] public float HaulSpeed = 13f;
        [Min(0f)] public float HaulRadius = 0.8f;
        [Min(0f)] public float HaulHeight = 0.6f;

        [Header("Cuff: a short swing of the pin at whoever is close. Can be parried.")]
        public WrightMove Cuff = new WrightMove { Tell = 0.6f, Lock = 0.45f, TurnSpeed = 230f, Rest = 0.6f, Damage = 18f, Knockback = 10f };

        [Tooltip("The other way back, from the second stage on.")]
        public WrightMove CuffBack = new WrightMove { Tell = 0.5f, Lock = 0.35f, TurnSpeed = 230f, Rest = 0.65f, Damage = 18f, Knockback = 10f };

        [Tooltip("It cuffs at anyone this near (m).")]
        [Min(0f)] public float CuffRange = 3.3f;

        [Tooltip("As far as the pin gets, a player's own half width included (m).")]
        [Min(0f)] public float CuffReach = 2.7f;

        [Tooltip("It steps this far into the blow (m), but not into whoever stands before it.")]
        [Min(0f)] public float CuffStep = 1f;

        [Tooltip("Take: from here on the pin is on its way (s) ...")]
        [Min(0f)] public float CuffFrom = 0.567f;

        [Tooltip("... and is there in each picture after that (degrees from straight ahead, right is positive).")]
        public float[] CuffAngles = { 131f, 92f, 27f, -16f, -41f, -50f, -58f };

        [Tooltip("The same on the way back.")]
        [Min(0f)] public float CuffBackFrom = 0.4f;
        public float[] CuffBackAngles = { -69f, -51f, -25f, 7f, 43f, 65f, 72f, 80f };

        [Tooltip("From the second stage on it holds the first one back this often (share) ...")]
        [Range(0f, 1f)] public float HoldShare = 0.25f;

        [Tooltip("... wound up from here on (take, s) ...")]
        [Min(0f)] public float HoldAt = 0.5f;

        [Tooltip("... for so long, from and to (s). The parry sign waits with it.")]
        public Vector2 HoldTime = new Vector2(0.35f, 0.45f);

        [Tooltip("Never more than this many in a row.")]
        [Min(1)] public int CuffsInARow = 2;

        [Header("Shove: turns once and bats with the wheel. For whoever stays at its back, gets round its cuff, or strikes on and on.")]
        public WrightMove Shove = new WrightMove { Tell = 0.5f, Lock = 0f, TurnSpeed = 0f, Rest = 0.5f, Damage = 14f, Knockback = 14f };

        [Min(0f)] public float ShoveReach = 2.6f;

        [Tooltip("How long the wheel is out there (s).")]
        [Min(0f)] public float ShoveTime = 0.24f;

        [Tooltip("Take: from here on the wheel goes round (s), from its back over its left ...")]
        [Min(0f)] public float WheelFrom = 0.467f;

        [Tooltip("... and has got this far in each picture after that (degrees).")]
        public float[] WheelAngles = { 0f, 11f, 45f, 101f, 180f, 259f, 315f, 349f, 360f };

        [Tooltip("Half as wide as this is the wheel, seen from its middle (degrees).")]
        [Range(0f, 180f)] public float WheelHalf = 30f;

        [Tooltip("After this much damage outside an opening ...")]
        [Min(1f)] public float Patience = 70f;

        [Tooltip("... of which so much wears off each second.")]
        [Min(0f)] public float PatienceBack = 9f;

        [Tooltip("At its back for this long (s).")]
        [Min(0f)] public float BehindTime = 0.7f;

        [Tooltip("At least this long between two of them (s).")]
        [Min(0f)] public float ShoveEvery = 4f;

        [Header("Up between its cables: at the start of each new stage. No blade gets there.")]
        [Tooltip("It shoots pins into the ground at the rim and hauls itself up between them (s).")]
        [Min(0.1f)] public float HoistTime = 1.5f;

        [Tooltip("Its feet hang this high (m).")]
        [Min(0f)] public float HangHeight = 3.4f;

        [Tooltip("The ends of its cables stand this far apart, seen from the middle (degrees): for one, for two, for three and four players, who have three ends.")]
        public float[] EndsApart = { 50f, 85f, 55f };

        [Tooltip("Blows until an end comes loose. A light one counts one, a heavy one two, and those of an echo the same. One more against four.")]
        [Min(1)] public int EndBlows = 2;

        [Tooltip("Then it stays loose for this long (s). Every other one has to come loose meanwhile, and it falls.")]
        [Min(0f)] public float EndLoose = 1.1f;

        [Tooltip("The same for one player, who runs from one to the other or has an echo strike the first (s).")]
        [Min(0f)] public float EndLooseAlone = 1.4f;

        [Tooltip("After this long it gets easier (s): the ends stay loose longer, and after twice as long one blow is enough.")]
        [Min(0f)] public float EasierAfter = 8f;

        [Tooltip("So much longer for every second after that (s).")]
        [Min(0f)] public float LooseMore = 0.15f;

        [Tooltip("After this long it comes down by itself, and stands (s).")]
        [Min(1f)] public float HangLongest = 26f;

        [Tooltip("Between two of its moves up there (s).")]
        [Min(0f)] public float HangPause = 0.4f;

        [Tooltip("Brought down, it lies open this long (s).")]
        [Min(0f)] public float FallenTime = 3.8f;

        [Header("Swing: like a pendulum through somebody, and back through somebody. Get out of its way.")]
        public WrightMove Swing = new WrightMove { Tell = 0.9f, Lock = 0.68f, TurnSpeed = 420f, Rest = 0.4f, Damage = 24f, Knockback = 14f };

        [Tooltip("It draws back this far first (m).")]
        [Min(0f)] public float SwingBack = 2.5f;

        [Tooltip("How fast it is on the whole way (m/s); half as fast again at the lowest point.")]
        [Min(1f)] public float SwingSpeed = 12f;

        [Tooltip("So far beyond whoever it is meant for (m).")]
        [Min(0f)] public float SwingPast = 5f;
        [Min(0f)] public float SwingHalfWidth = 1.2f;

        [Tooltip("At the far end it hangs this long before it comes back (s).")]
        [Min(0f)] public float SwingAgainWait = 0.6f;

        [Header("Drop: throws its hook down at somebody. Can be parried; then it dangles there.")]
        public WrightMove Drop = new WrightMove { Tell = 0.85f, Lock = 0.66f, TurnSpeed = 420f, Rest = 0.45f, Damage = 20f, Knockback = 10f };

        [Tooltip("How fast it comes down (m/s).")]
        [Min(1f)] public float DropSpeed = 22f;

        [Tooltip("After a parry it dangles this long without a blow (s).")]
        [Min(0f)] public float DangleTime = 1.7f;

        [Header("Low: lets its hook down and draws the cables across the court at knee height, there and back. Jump them. A loose one lies still.")]
        public WrightMove Low = new WrightMove { Tell = 0.85f, Lock = 0.85f, TurnSpeed = 260f, Rest = 0.35f, Damage = 16f, Knockback = 9f };

        [Tooltip("How far to either side of the middle (m), and how fast (m/s).")]
        [Min(0f)] public float LowAcross = 8.5f;
        [Min(1f)] public float LowSpeed = 11f;

        [Tooltip("It stands this long before it comes back (s).")]
        [Min(0f)] public float LowWait = 0.45f;

        [Header("Its echo, from the second stage on: takes the other end of its line")]
        [Tooltip("It throws its pin through somebody to its echo. Can be parried: then the echo breaks and its line is loose.")]
        public WrightMove Span = new WrightMove { Tell = 0.95f, Lock = 0.78f, TurnSpeed = 240f, Rest = 0.4f, Damage = 18f, Knockback = 10f };

        [Tooltip("The echo has the pin, and both lean into the line for this long (s).")]
        [Min(0f)] public float SpanLean = 0.65f;

        [Tooltip("Then they run round, the line between them at knee height (degrees), for each stage ...")]
        public float[] SpanTurn = { 0f, 300f, 420f };

        [Tooltip("... this fast (degrees per second); every half turn an end of it comes by.")]
        [Min(0f)] public float SpanSpeed = 105f;

        [Tooltip("Half the line is let out to this length (m).")]
        [Min(0f)] public float SpanHalf = 11f;

        [Tooltip("The echo runs to its place this fast (m/s).")]
        [Min(1f)] public float EchoSpeed = 27f;

        [Tooltip("At least this long between two of them (s).")]
        [Min(0f)] public float SpanEvery = 15f;

        [Tooltip("After a throw the echo throws once more from where it stood, the same way: this often (share) ...")]
        [Range(0f, 1f)] public float RepeatShare = 0.55f;

        [Tooltip("... and begins this long after the pin has left the hand (s), so that its pin is there before the next move.")]
        [Min(0f)] public float RepeatAfter = 0.2f;

        [Tooltip("What that does of the real one's damage (share).")]
        [Range(0f, 1f)] public float EchoShare = 0.6f;

        [Header("Other times")]
        [Tooltip("Lays the bridge's cable down, takes up the pin and swings it (s).")]
        [Min(0f)] public float EntranceTime = 3.6f;

        [Tooltip("Between two stages it hauls everything in, and its wheel runs up (s). It can be struck, and fully.")]
        [Min(0f)] public float GatherTime = 1.7f;

        [Header("Its body")]
        [Min(0f)] public float BodyRadius = 0.9f;
        [Min(0f)] public float BodyHeight = 3f;

        [Tooltip("It stays this far from the edge of its ground, and its pins stick this far from it (m).")]
        [Min(0f)] public float EdgeSelf = 1.3f;
        [Min(0f)] public float EdgePin = 3.4f;

        [Header("The bridge that hangs in the cleft on the way to it")]
        [Tooltip("Blows until its pin is nailed fast. A light one counts one, a heavy one two.")]
        [Min(1)] public int BridgeNotches = 3;

        [Tooltip("How hard the cable hauls it up, and how soon it stops swinging.")]
        [Min(1f)] public float BridgePull = 34f;
        [Min(0f)] public float BridgeDrag = 7.5f;
    }
}
