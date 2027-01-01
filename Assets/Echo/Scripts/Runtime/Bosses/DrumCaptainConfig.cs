using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The fight against the Drum Captain (docs/gameplay/guard-boss-drum/DESIGN.md). Arrays hold one number for each of her three stages.
    /// Everything she does is counted in beats; only what a player's hands and feet need is in seconds and metres.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Drum Captain Config", fileName = "DrumCaptain")]
    public sealed class DrumCaptainConfig : ScriptableObject
    {
        [Header("Strength")]
        [Min(1f)] public float MaxHealth = 620f;

        [Tooltip("More of it for a partner who is there when the fight starts.")]
        [Min(0f)] public float PartnerHealth = 930f;

        [Tooltip("The second and the third stage begin at these shares of her health.")]
        public float[] Stages = { 0.66f, 0.33f };

        [Tooltip("One opening costs her at most this much of the whole bar; then she tears herself loose (share).")]
        [Range(0.05f, 1f)] public float OpeningCosts = 0.3f;

        [Header("The beat")]
        [Tooltip("How long a beat is (s).")]
        public float[] BeatLengths = { 0.8f, 0.72f, 0.62f };

        [Tooltip("Where in a bar of four beats the drum is struck, stage by stage. 1 2 3 4.")]
        public float[] FirstBar = { 0f, 1f, 2f, 3f };

        [Tooltip("1 2 - 4: the third is missing.")]
        public float[] SecondBar = { 0f, 1f, 3f };

        [Tooltip("1 2 3 4-and: the last is double.")]
        public float[] ThirdBar = { 0f, 1f, 2f, 3f, 3.5f };

        [Tooltip("The tired beat before the fight (s).")]
        [Min(0.1f)] public float TiredBeat = 1.15f;

        [Header("Taking it away from her")]
        [Tooltip("So long before and after a stroke the skins are tight, and throw a blade back (s).")]
        [Min(0f)] public float TightTime = 0.1f;

        [Tooltip("Wrong notes until she loses the beat, for one player ...")]
        public int[] NotesAlone = { 3, 3, 4 };

        [Tooltip("... and for two.")]
        public int[] NotesTogether = { 4, 5, 6 };

        [Tooltip("A skin struck wrong hangs slack until the other one is struck too, and so long after that (beats): right, left, right.")]
        [Min(0f)] public float SlackBeats = 0.5f;

        [Tooltip("She forgets the wrong notes, and both skins are tight again, when no other comes for so long (beats).")]
        [Min(1f)] public float NotesKept = 8f;

        [Tooltip("After she has found the beat again both skins stay slack for so long (beats).")]
        [Min(0f)] public float GuardBeats = 4f;

        [Tooltip("Out of step she is open this long (s), and then starts looking for the beat.")]
        [Min(0f)] public float LostTime = 3.4f;

        [Tooltip("The same after a parried Downbeat (s).")]
        [Min(0f)] public float KneeTime = 1.7f;

        [Header("What a blow does (share)")]
        [Tooltip("Before her and behind her, and on a slack skin.")]
        [Range(0f, 1f)] public float ArmouredShare = 0.4f;

        [Tooltip("On a tight skin.")]
        [Range(0f, 1f)] public float TightShare = 0.1f;

        [Tooltip("While she is open (times).")]
        [Min(1f)] public float OpenShare = 1.5f;

        [Tooltip("What a tight skin does to whoever strikes it: damage, and the speed it throws them back with (m/s).")]
        [Min(0f)] public float TightDamage = 4f;
        [Min(0f)] public float TightKnockback = 9f;

        [Tooltip("A skin is struck from up to this far off her own side (degrees).")]
        [Range(10f, 90f)] public float SkinAngle = 52f;

        [Header("Marching")]
        [Tooltip("One step a beat (m).")]
        [Min(0f)] public float Stride = 1.35f;

        [Tooltip("This share of a beat she stands; then comes the step. The takes know it: change it only with them.")]
        [Range(0f, 0.9f)] public float Stands = 0.4f;

        [Tooltip("She marches at somebody until they are this near (m), and then round them, turned away from them by so much (degrees).")]
        [Min(0f)] public float Near = 3.8f;
        [Range(0f, 120f)] public float Wheel = 72f;

        [Tooltip("Within this distance somebody is at her side, or at her back (m).")]
        [Min(0f)] public float SideReach = 3.6f;

        [Tooltip("While she steps she turns this fast (degrees per second), so about a quarter turn a beat.")]
        [Min(0f)] public float TurnSpeed = 230f;

        [Tooltip("At least so many beats between two moves.")]
        public int[] Pauses = { 2, 1, 1 };

        [Header("Her moves in rows, as phrases of the drum (how long they are: BossChains)")]
        [Tooltip("Within a row she waits at most this long for the beat on which the next move belongs; with none to go on with the row is over (beats).")]
        [Min(1)] public int RowWaits = 3;

        [Tooltip("After a row of several she gets her breath for so long, longer after a longer one: she marks time, and strikes only the first beat of a bar (beats).")]
        [Min(0f)] public float BreathBeats = 3.5f;

        [Tooltip("With each stage her breath is so much shorter (beats).")]
        [Min(0f)] public float BreathLess = 0.5f;

        [Header("Three and four")]
        [Tooltip("So many wrong notes more for each beyond two.")]
        [Min(0)] public int NotesForEach = 1;

        [Tooltip("Her company comes from the first stage on. With so many of a row broken she trips over it: one wrong note.")]
        [Min(1)] public int CompanyTrips = 3;

        [Tooltip("Whoever she hasn't gone for in so long is next, however far away (s).")]
        [Min(0f)] public float LeftAlone = 9f;

        [Tooltip("On the two hardest difficulties the company comes sooner by this share, and by twice as much on the last.")]
        [Range(0f, 0.45f)] public float CallSooner = 0.2f;

        [Header("Every blow")]
        [Tooltip("From so long before it lands she doesn't turn after anybody any more (beats).")]
        [Min(0f)] public float Lock = 0.28f;

        [Tooltip("How long a blow of a beater is out there (s).")]
        [Min(0f)] public float Active = 0.08f;

        [Header("Left and right: a blow with every stroke. A parry stops one, and no more.")]
        [Tooltip("So many in a row.")]
        public int[] Strokes = { 3, 3, 5 };

        [Tooltip("So often the last of them is held back: one beat passes in silence with that arm up, and it lands on the next (share).")]
        public float[] HeldBack = { 0f, 0.25f, 0.3f };
        [Min(0f)] public float StrokeDamage = 17f;
        [Min(0f)] public float StrokeKnockback = 8f;
        [Min(0f)] public float StrokeReach = 2.7f;

        [Tooltip("To the side of the arm that strikes, and across to the other (degrees).")]
        public Vector2 StrokeAngles = new Vector2(64f, 24f);

        [Tooltip("She steps this far with each (m).")]
        [Min(0f)] public float StrokeStep = 2.6f;

        [Tooltip("So near she comes to whoever she steps at (m).")]
        [Min(0f)] public float StopShort = 1.7f;

        [Tooltip("She begins it when somebody is this near (m), and gives whoever is this near a turn.")]
        [Min(0f)] public float StrokeRange = 5.2f;
        [Min(0f)] public float StrokeTurnSpeed = 330f;

        [Header("Downbeat: both beaters, on the first beat of a bar. A parry throws her out.")]
        [Min(0f)] public float DownbeatDamage = 32f;
        [Min(0f)] public float DownbeatKnockback = 13f;

        [Tooltip("It lands this far ahead of her (m), and is this wide.")]
        [Min(0f)] public float DownbeatAhead = 2.1f;
        [Min(0f)] public float DownbeatRadius = 1.75f;

        [Tooltip("One long step (m).")]
        [Min(0f)] public float DownbeatStep = 5f;
        [Min(0f)] public float DownbeatRange = 7.5f;

        [Header("Broadside: both skins at once, a blast to either side and a wall of snow that rolls on.")]
        [Min(0f)] public float BlastDamage = 22f;
        [Min(0f)] public float BlastKnockback = 15f;

        [Tooltip("So far from the skin (m), so wide there, and wider by this for every metre.")]
        [Min(0f)] public float BlastReach = 4.2f;
        [Min(0f)] public float BlastHalfWidth = 0.8f;
        [Min(0f)] public float BlastSpread = 0.5f;
        [Min(0f)] public float WaveDamage = 17f;
        [Min(0f)] public float WaveKnockback = 11f;
        [Min(1f)] public float WaveSpeed = 14f;
        [Min(0f)] public float WaveHalfWidth = 1.5f;

        [Tooltip("Feet at least this high are over it (m).")]
        [Min(0f)] public float WaveHeight = 0.75f;

        [Tooltip("Whoever stays beside her for so long gets it (beats).")]
        [Min(1f)] public float BesideBeats = 7f;

        [Header("Everybody up: the whole ground jumps on one beat. Be in the air.")]
        [Min(0f)] public float GroundDamage = 22f;
        [Min(0f)] public float GroundKnockback = 7f;

        [Tooltip("The roll before it (beats), and one more with both arms up.")]
        [Min(1)] public int RollBeats = 3;

        [Tooltip("So many times, one beat apart.")]
        public int[] Slams = { 1, 1, 2 };

        [Tooltip("So often the roll is broken off half a beat early, and the ground jumps a beat later than it would have (share). Never the first of a fight.")]
        public float[] BrokenRolls = { 0f, 0.4f, 0.5f };

        [Tooltip("Feet at least this high are off the ground (m).")]
        [Min(0f)] public float GroundHeight = 0.12f;

        [Tooltip("At least so many beats between two of them.")]
        [Min(0)] public int GroundEvery = 18;

        [Tooltip("From this stage on (0 is the first) the roll drowns the beat: one has to count it, or see it.")]
        [Min(0)] public int RollHides = 1;

        [Tooltip("When nobody has struck her for so long she calls it (beats).")]
        [Min(1)] public int IdleBeats = 14;

        [Header("About turn: against whoever stays behind her. A parry stops it, and no more.")]
        [Min(0f)] public float TurnDamage = 19f;
        [Min(0f)] public float TurnKnockback = 11f;
        [Min(0f)] public float TurnReach = 3f;

        [Tooltip("Seen from where she ends up: on the side her beater came round from, and as far as it swings on (degrees).")]
        [Range(0f, 180f)] public float TurnAngle = 110f;
        [Range(0f, 180f)] public float TurnOver = 75f;

        [Tooltip("Behind her for so long (beats).")]
        [Min(0f)] public float BehindBeats = 2f;

        [Header("The company: five of the lost march across, one step a beat.")]
        [Min(0f)] public float CompanyDamage = 14f;
        [Min(0f)] public float CompanyKnockback = 9f;
        [Min(1)] public int CompanySize = 5;

        [Tooltip("Between two of them (m).")]
        [Min(0.5f)] public float CompanySpacing = 2.9f;

        [Tooltip("One of their steps (m).")]
        [Min(0.5f)] public float CompanyStride = 3f;

        [Tooltip("They run into whoever is this near (m), their lances this far ahead.")]
        [Min(0f)] public float CompanyWide = 0.75f;
        [Min(0f)] public float CompanyLance = 1.9f;

        [Tooltip("Whoever is higher than this is over them (m).")]
        [Min(0f)] public float CompanyHeight = 1.7f;

        [Tooltip("They need so many beats to stand up out of the snow.")]
        [Min(0)] public int CompanyRise = 2;

        [Tooltip("So many rows, this many beats apart.")]
        public int[] CompanyRows = { 0, 1, 2 };
        [Min(1)] public int CompanyApart = 3;

        [Tooltip("At least so many beats between two calls.")]
        [Min(0)] public int CompanyEvery = 16;

        [Header("The crowd's snowballs: at her sign, one on each beat, each down on a beat. A sword cuts one; just before it lands it goes back at her.")]
        [Tooltip("So many at one sign, and so many more for each player beyond two.")]
        public int[] Snowballs = { 3, 4, 5 };
        [Min(0)] public int SnowballsForEach = 2;

        [Tooltip("At least so many beats between two signs.")]
        [Min(0)] public int ThrowEvery = 14;

        [Tooltip("The stands: how far from the middle of her ground, how high (m), and from where to where seen from the pass in the north, on both sides (degrees).")]
        [Min(1f)] public float StandsRadius = 20f;
        [Min(0f)] public float StandsHeight = 4f;
        public Vector2 StandsArc = new Vector2(28f, 118f);

        [Tooltip("In the air for so long (beats), and this high over the straight way (m).")]
        [Min(1)] public int SnowballFlight = 2;
        [Min(0f)] public float SnowballArch = 4.5f;

        [Tooltip("Thrown at where somebody will be if they go on like this (share of that way). One in three is for where they are.")]
        [Range(0f, 1f)] public float SnowballLeads = 0.75f;

        [Tooltip("How big a ball is, and how far it bursts on the ground (radius, m).")]
        [Min(0.1f)] public float SnowballRadius = 0.85f;
        [Min(0.1f)] public float SnowballBurst = 1.4f;
        [Min(0f)] public float SnowballDamage = 13f;
        [Min(0f)] public float SnowballKnockback = 10f;

        [Tooltip("Struck when it is no further than this from the ground it goes back at her (s); earlier it is only cut.")]
        [Min(0f)] public float SnowballBackWithin = 0.18f;

        [Tooltip("How fast it flies back (m/s), and what it takes off her health. It is a wrong note too, and costs her a beat.")]
        [Min(1f)] public float SnowballBackSpeed = 24f;
        [Min(0f)] public float SnowballBackDamage = 34f;

        [Header("Her gale: it blows away from her across the court, and pushes everybody.")]
        [Tooltip("For so long (beats). The first and the last beat it only rises and falls.")]
        public int[] GaleBeats = { 10, 11, 12 };

        [Tooltip("How fast it pushes at its strongest (m/s; they run at 7), and what share of that only comes with each beat.")]
        [Min(0f)] public float GalePush = 3.2f;
        [Range(0f, 1f)] public float GaleSwells = 0.4f;

        [Tooltip("At least so many beats between two gales.")]
        [Min(0)] public int GaleEvery = 24;

        [Tooltip("With the wind her snow walls and her long step are faster and longer by this share, against it slower and shorter.")]
        [Range(0f, 0.9f)] public float GaleCarries = 0.35f;

        [Header("Rush: with the wind behind her, drum ahead. Out of its way.")]
        [Min(0f)] public float RushDamage = 24f;
        [Min(0f)] public float RushKnockback = 15f;

        [Tooltip("So far (m), in one beat, and at most this far off the wind (degrees).")]
        [Min(1f)] public float RushLength = 10f;
        [Range(0f, 90f)] public float RushOff = 35f;

        [Tooltip("Whoever is this near its line, and this far ahead of her middle (m).")]
        [Min(0f)] public float RushHalfWidth = 1.2f;
        [Min(0f)] public float RushAhead = 1.5f;

        [Header("Feint: the beaters twirl behind her back, she stops, and strikes after all. Two ends: blows, or the whole ground.")]
        [Tooltip("So often it ends with the ground (share).")]
        [Range(0f, 1f)] public float FeintGround = 0.4f;

        [Header("Leap: onto her own drum, over the court, and the drum comes rolling after her. Until she has it all of her is bare.")]
        [Tooltip("From this stage on (0 is the first), and at least so many beats between two.")]
        [Min(0)] public int LeapFrom = 1;
        [Min(0)] public int LeapEvery = 22;

        [Tooltip("At least and at most so far, and this high (m).")]
        [Min(1f)] public float LeapLeast = 7f;
        [Min(1f)] public float LeapMost = 15f;
        [Min(0f)] public float LeapHigh = 5f;

        [Tooltip("Her landing (m).")]
        [Min(0f)] public float LeapRadius = 2.2f;
        [Min(0f)] public float LeapDamage = 28f;
        [Min(0f)] public float LeapKnockback = 14f;

        [Tooltip("The drum: how high its top is while it lies there, and how near its middle it runs somebody over, across its way and along it (m).")]
        [Min(0f)] public float DrumTop = 1.25f;
        public Vector2 DrumWide = new Vector2(1.15f, 0.9f);
        [Min(0f)] public float DrumDamage = 18f;
        [Min(0f)] public float DrumKnockback = 12f;

        [Header("Her echo: it strikes her last blows again, from where she struck them, on beats she leaves free.")]
        [Tooltip("From this stage on (0 is the first).")]
        [Min(0)] public int EchoFrom = 1;

        [Tooltip("So long after her at the earliest, and whatever it can't bring in within so many more is forgotten (beats).")]
        [Min(1)] public int EchoAfter = 2;
        [Min(1)] public int EchoWaits = 8;

        [Tooltip("At least so many beats without an echo after one.")]
        public int[] EchoPauses = { 0, 8, 5 };

        [Tooltip("Every other time it comes for a duet. For one it waits so much longer (beats), then it strikes her blows again instead.")]
        [Min(0)] public int DuetWaits = 14;

        [Tooltip("What its blows do, against hers (share).")]
        [Range(0f, 1f)] public float EchoDamage = 0.6f;

        [Tooltip("When the two go for somebody together it stands this far behind them (m), and gets there no faster than this (m/s).")]
        [Min(0.5f)] public float DuetBehind = 2f;
        [Min(1f)] public float DuetSpeed = 20f;

        [Header("For the crowd")]
        [Tooltip("After she has caught somebody, or thrown a blade back, she shows off at the end of a row for so long; any blow is a wrong note then. At least so many beats between two (beats).")]
        [Min(1)] public int TauntBeats = 2;
        [Min(0)] public int TauntEvery = 14;

        [Tooltip("After a row of so many she bows for so long (beats).")]
        [Min(2)] public int BowAfter = 3;
        [Min(1)] public int BowBeats = 2;

        [Tooltip("When she has found the beat again she stamps for so long, and the longest row there is follows (beats).")]
        [Min(1)] public int RageBeats = 2;

        [Header("When somebody drinks")]
        [Tooltip("So often she answers with a blow that reaches them (share), if she can begin it within so many beats. Never while she gets her breath: that is the time for it.")]
        [Range(0f, 1f)] public float DrinkAnswer = 0.5f;
        [Min(0)] public int DrinkWaits = 3;

        [Header("What she likes to do: the more, the oftener. What she hasn't done for long comes sooner.")]
        [Min(0f)] public float StrokesOften = 3f;

        [Tooltip("For somebody near, and for somebody she can't reach with a stroke.")]
        public Vector2 DownbeatOften = new Vector2(2f, 3f);

        [Tooltip("For somebody near, and for somebody she can't reach with a Downbeat.")]
        public Vector2 BroadsideOften = new Vector2(1.2f, 3f);
        [Min(0f)] public float GroundOften = 1.6f;
        [Min(0f)] public float CallOften = 5f;
        public Vector2 ThrowOften = new Vector2(1.4f, 3f);
        [Min(0f)] public float GaleOften = 1.6f;
        [Min(0f)] public float RushOften = 4f;
        [Min(0f)] public float FeintOften = 1.8f;
        public Vector2 LeapOften = new Vector2(1f, 3f);
        [Min(0f)] public float DuetOften = 2.5f;

        [Header("Other times")]
        [Tooltip("She stops, listens with her feet, looks round and shows herself to the stands (s, all of it).")]
        [Min(0f)] public float HaltTime = 3f;

        [Tooltip("From when on in it: her body follows her head round to whoever is nearest, a beater goes up for the stands, one short roll (s).")]
        [Min(0f)] public float HaltTurns = 1.15f;
        [Min(0f)] public float HaltGreets = 1.6f;
        [Min(0f)] public float HaltRolls = 2.3f;

        [Tooltip("The first bar of the fight, and of every stage, she only marches (beats).")]
        [Min(0)] public int MarchFirst = 4;

        [Tooltip("The first stroke she finds again: whoever is still this near is thrown back (m).")]
        [Min(0f)] public float AccentReach = 3.6f;
        [Min(0f)] public float AccentDamage = 10f;
        [Min(0f)] public float AccentKnockback = 13f;

        [Header("Her body")]
        [Min(0f)] public float BodyRadius = 0.95f;
        [Min(0f)] public float BodyHeight = 3.3f;

        [Tooltip("She stays this far from the edge of her ground (m).")]
        [Min(0f)] public float Edge = 2f;

        public float[] Bar(int stage) => stage <= 0 ? FirstBar : stage == 1 ? SecondBar : ThirdBar;
    }
}
