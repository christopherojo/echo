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
        [Min(1f)] public float MaxHealth = 520f;

        [Tooltip("More of it for a partner who is there when the fight starts.")]
        [Min(0f)] public float PartnerHealth = 780f;

        [Tooltip("The second and the third stage begin at these shares of her health.")]
        public float[] Stages = { 0.66f, 0.33f };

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
        [Min(0f)] public float LostTime = 3.8f;

        [Tooltip("The same after a parried Downbeat (s).")]
        [Min(0f)] public float KneeTime = 1.9f;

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
        public int[] Pauses = { 3, 2, 1 };

        [Header("Her moves in rows, as phrases of the drum (how long they are: BossChains)")]
        [Tooltip("Within a row she waits at most this long for the beat on which the next move belongs; with none to go on with the row is over (beats).")]
        [Min(1)] public int RowWaits = 3;

        [Tooltip("After a row of several she gets her breath for so long, longer after a longer one: she marks time, and strikes only the first beat of a bar (beats).")]
        [Min(0f)] public float BreathBeats = 4f;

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
        public int[] Strokes = { 2, 3, 4 };
        [Min(0f)] public float StrokeDamage = 15f;
        [Min(0f)] public float StrokeKnockback = 8f;
        [Min(0f)] public float StrokeReach = 3.3f;

        [Tooltip("To the side of the arm that strikes, and across to the other (degrees).")]
        public Vector2 StrokeAngles = new Vector2(64f, 24f);

        [Tooltip("She steps this far with each (m).")]
        [Min(0f)] public float StrokeStep = 2.1f;

        [Tooltip("So near she comes to whoever she steps at (m).")]
        [Min(0f)] public float StopShort = 1.7f;

        [Tooltip("She begins it when somebody is this near (m), and gives whoever is this near a turn.")]
        [Min(0f)] public float StrokeRange = 5.2f;
        [Min(0f)] public float StrokeTurnSpeed = 330f;

        [Header("Downbeat: both beaters, on the first beat of a bar. A parry throws her out.")]
        [Min(0f)] public float DownbeatDamage = 28f;
        [Min(0f)] public float DownbeatKnockback = 13f;

        [Tooltip("It lands this far ahead of her (m), and is this wide.")]
        [Min(0f)] public float DownbeatAhead = 2.1f;
        [Min(0f)] public float DownbeatRadius = 1.75f;

        [Tooltip("One long step (m).")]
        [Min(0f)] public float DownbeatStep = 5f;
        [Min(0f)] public float DownbeatRange = 7.5f;

        [Header("Broadside: both skins at once, a blast to either side and a wall of snow that rolls on.")]
        [Min(0f)] public float BlastDamage = 20f;
        [Min(0f)] public float BlastKnockback = 15f;

        [Tooltip("So far from the skin (m), so wide there, and wider by this for every metre.")]
        [Min(0f)] public float BlastReach = 4.2f;
        [Min(0f)] public float BlastHalfWidth = 0.8f;
        [Min(0f)] public float BlastSpread = 0.5f;
        [Min(0f)] public float WaveDamage = 16f;
        [Min(0f)] public float WaveKnockback = 11f;
        [Min(1f)] public float WaveSpeed = 14f;
        [Min(0f)] public float WaveHalfWidth = 1.5f;

        [Tooltip("Feet at least this high are over it (m).")]
        [Min(0f)] public float WaveHeight = 0.75f;

        [Tooltip("Whoever stays beside her for so long gets it (beats).")]
        [Min(1f)] public float BesideBeats = 9f;

        [Header("Everybody up: the whole ground jumps on one beat. Be in the air.")]
        [Min(0f)] public float GroundDamage = 20f;
        [Min(0f)] public float GroundKnockback = 7f;

        [Tooltip("The roll before it (beats), and one more with both arms up.")]
        [Min(1)] public int RollBeats = 3;

        [Tooltip("So many times, one beat apart.")]
        public int[] Slams = { 1, 1, 2 };

        [Tooltip("Feet at least this high are off the ground (m).")]
        [Min(0f)] public float GroundHeight = 0.12f;

        [Tooltip("At least so many beats between two of them.")]
        [Min(0)] public int GroundEvery = 20;

        [Tooltip("From this stage on (0 is the first) the roll drowns the beat: one has to count it, or see it.")]
        [Min(0)] public int RollHides = 1;

        [Tooltip("When nobody has struck her for so long she calls it (beats).")]
        [Min(1)] public int IdleBeats = 14;

        [Header("About turn: against whoever stays behind her. A parry stops it, and no more.")]
        [Min(0f)] public float TurnDamage = 17f;
        [Min(0f)] public float TurnKnockback = 11f;
        [Min(0f)] public float TurnReach = 3.7f;

        [Tooltip("To either side of where she ends up (degrees).")]
        [Range(0f, 180f)] public float TurnAngle = 110f;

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
        [Min(0)] public int CompanyEvery = 18;

        [Header("What she likes to do: the more, the oftener")]
        [Min(0f)] public float StrokesOften = 3f;

        [Tooltip("For somebody near, and for somebody she can't reach with a stroke.")]
        public Vector2 DownbeatOften = new Vector2(2f, 3f);

        [Tooltip("For somebody near, and for somebody she can't reach with a Downbeat.")]
        public Vector2 BroadsideOften = new Vector2(1.2f, 3f);
        [Min(0f)] public float GroundOften = 1.6f;
        [Min(0f)] public float CallOften = 5f;

        [Header("Other times")]
        [Tooltip("She stops, listens with her feet, and looks round (s).")]
        [Min(0f)] public float HaltTime = 1.85f;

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
