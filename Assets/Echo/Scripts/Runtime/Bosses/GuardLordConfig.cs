using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the Guard-lord's attacks. The times follow its take: change them only with it.</summary>
    [Serializable]
    public struct LordMove
    {
        [Tooltip("Take: until here she still turns after her target (s). Then she is committed.")]
        [Min(0f)] public float Lock;

        [Tooltip("Turning until then (degrees per second).")]
        [Min(0f)] public float TurnSpeed;

        [Tooltip("Take: she covers ground from here ...")]
        [Min(0f)] public float MoveFrom;

        [Tooltip("... to here (s).")]
        [Min(0f)] public float MoveTo;

        [Tooltip("At most this far (m).")]
        [Min(0f)] public float Distance;

        [Tooltip("Take: it hurts from here ...")]
        [Min(0f)] public float HitFrom;

        [Tooltip("... to here (s).")]
        [Min(0f)] public float HitTo;

        [Tooltip("Take: the whole move, with the opening after it (s).")]
        [Min(0f)] public float Length;

        [Min(0f)] public float Damage;

        [Tooltip("Speed it knocks a player away with (m/s).")]
        [Min(0f)] public float Knockback;
    }

    /// <summary>
    /// The Guard-lord's duel (docs/gameplay/saltcoast, beat 06; D49). Her takes, and the path of her hook in them, come from
    /// Art/Blender/Claude/GuardLord (30 frames a second).
    /// </summary>
    [CreateAssetMenu(menuName = "Echo/Guard-lord Config", fileName = "GuardLord")]
    public sealed class GuardLordConfig : ScriptableObject
    {
        /// <summary>Frames per second of her takes.</summary>
        public const float Rate = 30f;

        [Tooltip("How much larger than her model is drawn she stands there (N307). The reaches, steps and heights below are for this size: change them with it.")]
        [Min(0.5f)] public float Size = 1.3f;

        [Tooltip("Her resolve. At nothing she is disarmed, not killed.")]
        [Min(1f)] public float MaxResolve = 320f;

        [Tooltip("More of it for a partner who is there when the duel starts, so that two don't end it in half the time.")]
        [Min(0f)] public float PartnerResolve = 400f;

        [Tooltip("Below these shares of it she fights harder, and raises her ward once each time.")]
        public float[] Stages = { 0.66f, 0.33f };

        [Header("Before the duel: her rounds, and out through her door")]
        [Tooltip("Walking her rounds (m/s).")]
        [Min(0f)] public float RoundSpeed = 1.7f;

        [Tooltip("She stops this long at each bell and at the steps (s).")]
        [Min(0.1f)] public float RoundStop = 2.4f;

        [Tooltip("With somebody this near she goes in and the door shuts (m from the middle of her court). Everybody 6 m further off: out again.")]
        [Min(0f)] public float HeedRange = 24f;

        [Tooltip("The way back is shut, both bells ring, and after this long the door bursts open (s) ...")]
        [Min(0f)] public float EntranceWait = 1.1f;

        [Tooltip("... she dashes to the middle in this time (s) ...")]
        [Min(0.05f)] public float EntranceRun = 0.55f;

        [Tooltip("... and rises before she starts (s).")]
        [Min(0f)] public float EntranceRest = 0.45f;

        [Header("Against two")]
        [Tooltip("Her pauses, times this.")]
        [Range(0f, 1f)] public float TogetherPause = 0.62f;

        [Tooltip("In the middle of a row of attacks (how many: BossChains.asset), alone or against two, she leaves the recovery out: this long after the blow she goes for the next one (s).")]
        [Min(0f)] public float ChainAfter = 0.34f;

        [Tooltip("And turns to them this fast (degrees per second).")]
        [Min(0f)] public float RowTurn = 420f;

        [Tooltip("After a dash past one she turns on her heel, this long after the blow, and dashes back past the partner (s).")]
        [Min(0f)] public float DashBackAfter = 0.15f;

        [Tooltip("Whoever has cut at her for this much since her last attack gets the next one, wherever they stand.")]
        [Min(0f)] public float Grudge = 20f;

        [Tooltip("An opening is over once it has cost her this share of her whole resolve: she hops away and strikes back. Otherwise two would skip a whole stage in one.")]
        [Range(0.01f, 1f)] public float OpenMostTogether = 0.06f;

        [Tooltip("From the second stage on a leap sends a ring of water out from under the hook, this long after it lands (s).")]
        [Min(0f)] public float LeapWaveAfter = 0.15f;

        [Tooltip("Rings of water, one this often (s).")]
        [Min(0.1f)] public float TogetherWaveEvery = 1.6f;

        [Tooltip("The first bell struck stays silent this long (s): by then each must have struck their own.")]
        [Min(0.1f)] public float TogetherQuietTime = 0.9f;

        [Tooltip("So much longer for the third and for the fourth player (s).")]
        [Min(0f)] public float QuietTimeEach = 0.15f;

        [Tooltip("Before the first joint stroke the bells change owners as they walk, if that saves all of them together this much way (m).")]
        [Min(0f)] public float BellSwap = 4f;

        [Tooltip("The ring of light round every bell closes at this point between two of her rings of water (0 to 1): the moment to strike together.")]
        [Range(0.1f, 0.95f)] public float BellBeat = 0.7f;

        [Tooltip("So many joint strokes until the ward breaks ...")]
        [Min(1)] public int TogetherStrokes = 2;

        [Tooltip("... and this long between them the bells don't answer (s).")]
        [Min(0f)] public float TogetherRest = 2.4f;

        [Header("On guard: between her attacks the shaft is across whoever she faces")]
        [Tooltip("Blows from this many degrees either side of straight ahead are caught.")]
        [Range(0f, 180f)] public float GuardAngle = 75f;

        [Tooltip("What a caught blow still does (share).")]
        [Range(0f, 1f)] public float CaughtShare = 0.25f;

        [Tooltip("The same move from the same player for the nth time running is caught from any side, also while she recovers. A whole light combo counts once.")]
        [Min(2)] public int ReadAfter = 3;

        [Tooltip("She forgets a move after this long (s).")]
        [Min(0f)] public float ReadMemory = 5f;

        [Tooltip("After so many caught blows she answers with the butt of the shaft.")]
        [Min(1)] public int AnswerAfter = 3;

        [Header("An echo can't be read: on guard, winding up or after a blow it knocks the shaft aside")]
        [Min(0f)] public float EchoOpenTime = 2.6f;

        [Tooltip("Not again until this long after (s). Until then an echo's blows simply go through.")]
        [Min(0f)] public float EchoRest = 8f;

        [Tooltip("Such an opening, and one from the splinters that echoes leave in her, may cost her this much more before two have her up again (times).")]
        [Min(1f)] public float EchoRoom = 1.6f;

        [Header("The butt of the shaft: back at whoever is behind her, forward at whoever strikes on at her guard. A parry only stops it.")]
        public LordMove Heel = new LordMove
        {
            Lock = 0.4f, TurnSpeed = 90f, HitFrom = 0.5f, HitTo = 0.6f, Length = 1.1f, Damage = 16f, Knockback = 12f,
        };

        public LordMove Butt = new LordMove
        {
            Lock = 0.4f, TurnSpeed = 170f, MoveFrom = 0.4f, MoveTo = 0.5333f, Distance = 1.1f, HitFrom = 0.5f, HitTo = 0.6f, Length = 1.1f, Damage = 16f, Knockback = 12f,
        };

        [Tooltip("Behind her: at least this many degrees off her front ...")]
        [Range(90f, 180f)] public float HeelFrom = 115f;

        [Tooltip("... and this near (m) ...")]
        [Min(0f)] public float HeelReach = 3.25f;

        [Tooltip("... for this long (s).")]
        [Min(0f)] public float HeelNotice = 0.35f;

        [Tooltip("At least this long between two of them (s).")]
        [Min(0f)] public float HeelRest = 2.8f;
        [Min(0f)] public float ButtReach = 3f;
        [Min(0f)] public float ButtHalfWidth = 1.1f;

        [Header("Whoever waits, and whoever leaves it to the other one")]
        [Tooltip("Within this much ground (m) ...")]
        [Min(0f)] public float StillRadius = 1f;

        [Tooltip("... for this long (s) counts as standing there. Then her pauses are only this share.")]
        [Min(0f)] public float StillAfter = 1.3f;
        [Range(0f, 1f)] public float StillPause = 0.35f;

        [Tooltip("How often she goes at once for somebody who begins to drink (share), with the attack she would have for them there, and from how far off at most (m).")]
        [Range(0f, 1f)] public float DrinkAnswer = 0.5f;
        [Min(0f)] public float DrinkReach = 9f;

        [Tooltip("Who hasn't struck her for this long (s) is mostly overlooked while the other one strikes.")]
        [Min(0f)] public float IdleAfter = 7f;

        [Tooltip("Of three or four somebody whom she has left alone for this long while she fought (s) is next, whoever cuts at her.")]
        [Min(0f)] public float LeftAlone = 9f;

        [Tooltip("While her ward is up each bell that feeds it gives her back this share of her resolve a second ...")]
        [Range(0f, 0.1f)] public float RegainRate = 0.006f;

        [Tooltip("... but no more than this much above the stage she is in.")]
        [Range(0f, 1f)] public float RegainMost = 0.12f;

        [Header("Between attacks: she closes in, circles, backs away")]
        [Tooltip("Shortest time between two attacks: at first, and after each stage (s).")]
        public float[] Pauses = { 0.8f, 0.6f, 0.42f };

        [Tooltip("The same, times this, for someone too far away to lunge at: whoever runs gets no rest.")]
        [Range(0f, 1f)] public float FarPause = 0.5f;

        [Min(0f)] public float TurnSpeed = 260f;

        [Tooltip("She attacks someone she faces within this many degrees either side.")]
        [Range(0f, 180f)] public float Aim = 16f;

        [Tooltip("Walking at someone (m/s). Her take keeps pace at 2.4 times her size.")]
        [Min(0f)] public float WalkSpeed = 2.9f;

        [Tooltip("The same, when they are far away (m/s).")]
        [Min(0f)] public float HurrySpeed = 4.4f;

        [Tooltip("Circling and backing off (m/s). Her take keeps pace at 1.47 times her size.")]
        [Min(0f)] public float SideSpeed = 1.9f;

        [Tooltip("She backs away from someone nearer than this, and circles until ...")]
        [Min(0f)] public float TooNear = 1.9f;

        [Tooltip("... they are further than this, when she walks at them (m).")]
        [Min(0f)] public float TooFar = 3.7f;

        [Tooltip("Never more than this many of the same attack in a row.")]
        [Min(1)] public int SameInARow = 2;

        [Header("Reap: the hook drags on the stones to her right, then goes all the way round. Jump it or get back; a parry only stops it, but one of the second swing opens her.")]
        [Tooltip("She reaps at anyone this near (m).")]
        [Min(0f)] public float ReapRange = 3.7f;

        public LordMove Reap = new LordMove
        {
            Lock = 0.6f, TurnSpeed = 130f, MoveFrom = 0.6f, MoveTo = 0.87f, Distance = 1.4f, HitFrom = 0.6333f, HitTo = 0.9f, Length = 1.7f,
            Damage = 20f, Knockback = 11f,
        };

        [Tooltip("Take: where the hook is on each frame it hurts, in degrees from straight ahead (right is positive).")]
        public float[] ReapAngles = { 101f, 95.2f, 77f, 45.6f, 4.4f, -26.3f, -49.4f, -63.4f, -68f };

        [Tooltip("The second swing, back the other way. From the second stage on it follows the first, this long after that began (s).")]
        [Min(0f)] public float ReapAgainAt = 1.1f;

        public LordMove ReapBack = new LordMove
        {
            Lock = 0.27f, TurnSpeed = 110f, MoveFrom = 0.3f, MoveTo = 0.55f, Distance = 1.4f, HitFrom = 0.3f, HitTo = 0.5667f, Length = 1.4333f,
            Damage = 20f, Knockback = 11f,
        };

        public float[] ReapBackAngles = { -98.1f, -92f, -73.7f, -43.7f, -4.7f, 27.6f, 51.9f, 66.4f, 71.1f };

        [Tooltip("Reach of either from her middle (m).")]
        [Min(0f)] public float ReapReach = 3.75f;

        [Tooltip("Feet at least this high are clear of either (m).")]
        [Min(0f)] public float ReapHeight = 0.6f;

        [Header("Lunge: weight back, hook high, then a long step and a stab. A parry opens her.")]
        [Tooltip("She lunges at anyone this near who is too far to reap (m).")]
        [Min(0f)] public float LungeRange = 6f;

        public LordMove Lunge = new LordMove
        {
            Lock = 0.5333f, TurnSpeed = 200f, MoveFrom = 0.55f, MoveTo = 0.7333f, Distance = 2.7f, HitFrom = 0.6667f, HitTo = 0.8f, Length = 1.5f,
            Damage = 18f, Knockback = 9f,
        };

        [Tooltip("Now and then she holds it at the coil for this long (s).")]
        [Min(0f)] public float LungeHold = 0.4f;

        [Tooltip("Reach from her middle, not counting the step (m).")]
        [Min(0f)] public float LungeReach = 4.1f;
        [Min(0f)] public float LungeHalfWidth = 0.55f;

        [Tooltip("How long before the blow the gold glint shows (s).")]
        [Min(0f)] public float ParryCueTime = 0.3f;

        [Header("Dash: coiled low, then right past you with the hook held out to her right. Too heavy to parry: go to her left, or jump.")]
        public LordMove Dash = new LordMove
        {
            Lock = 0.6f, TurnSpeed = 220f, MoveFrom = 0.6667f, MoveTo = 1.0667f, Distance = 8f, HitFrom = 0.6667f, HitTo = 1.0667f, Length = 1.8333f,
            Damage = 20f, Knockback = 12f,
        };

        [Tooltip("The way back. It follows the same take, wound back to the coil first.")]
        public LordMove DashBack = new LordMove
        {
            Lock = 0.5f, TurnSpeed = 420f, MoveFrom = 0.5667f, MoveTo = 0.9667f, Distance = 8f, HitFrom = 0.5667f, HitTo = 0.9667f, Length = 1.7333f,
            Damage = 20f, Knockback = 12f,
        };

        [Tooltip("She runs this far past whoever she goes for (m).")]
        [Min(0f)] public float DashPast = 3.2f;

        [Tooltip("How far the hook reaches out to her right (m).")]
        [Min(0f)] public float DashRight = 3.3f;

        [Tooltip("How far she herself reaches to her left (m).")]
        [Min(0f)] public float DashLeft = 0.75f;

        [Tooltip("Feet at least this high are clear of it (m).")]
        [Min(0f)] public float DashHeight = 1f;

        [Header("Leap: up, and the hook comes down first. Too heavy to parry: move once she is in the air, or run in under her.")]
        public LordMove Leap = new LordMove
        {
            Lock = 0.7f, TurnSpeed = 300f, MoveFrom = 0.4667f, MoveTo = 1.1f, Distance = 11f, HitFrom = 1.1f, HitTo = 1.1667f, Length = 2.1667f,
            Damage = 24f, Knockback = 12f,
        };

        [Tooltip("Height of the leap (m).")]
        [Min(0f)] public float LeapHeight = 3f;

        [Tooltip("The hook comes down this far ahead of her feet (m).")]
        [Min(0f)] public float LeapAhead = 2.6f;

        [Tooltip("The blow reaches this far round the hook (m).")]
        [Min(0f)] public float LeapRadius = 2.6f;

        [Tooltip("Feet at least this high are clear of it (m).")]
        [Min(0f)] public float LeapClear = 0.5f;

        [Header("Getting out: nobody may simply keep hitting her")]
        [Tooltip("After this much damage outside an opening she hops away and strikes back.")]
        [Min(1f)] public float Patience = 40f;

        [Tooltip("That much of it wears off each second.")]
        [Min(0f)] public float PatienceBack = 9f;

        [Tooltip("She falls for a plunging smash once. For this long after one (s) she hops out from under the next.")]
        [Min(0f)] public float PlungeMemory = 9f;

        [Tooltip("Take: she hops from here ...")]
        [Min(0f)] public float HopFrom = 0.1f;

        [Tooltip("... to here ...")]
        [Min(0f)] public float HopTo = 0.3667f;

        [Tooltip("... and stands again (s).")]
        [Min(0f)] public float HopLength = 0.7f;
        [Min(0f)] public float HopDistance = 3.8f;

        [Tooltip("She strikes back this soon after it (s).")]
        [Min(0f)] public float HopPause = 0.12f;

        [Header("Ward: fed by the two bells, so no blow lands. She sends rings of water out: jump them.")]
        [Tooltip("Take: the first ring goes out (s) ...")]
        [Min(0f)] public float WaveFirst = 1.8f;

        [Tooltip("... and then one this often (s).")]
        [Min(0.1f)] public float WaveEvery = 2f;

        [Tooltip("Take: from here the raising and striking repeats (s).")]
        [Min(0f)] public float CallLoop = 0.4667f;

        [Tooltip("If nobody silences the bells the ward sinks by itself (s).")]
        [Min(0f)] public float WardTime = 13f;

        [Tooltip("Rings run out this fast (m/s).")]
        [Min(0f)] public float WaveSpeed = 5f;

        [Tooltip("Half a ring's thickness, a player's own included (m).")]
        [Min(0f)] public float WaveHalfWidth = 0.35f;

        [Tooltip("Feet at least this high are clear of a ring (m).")]
        [Min(0f)] public float WaveHeight = 0.42f;

        [Tooltip("It swells up over this much of its way (m).")]
        [Min(0f)] public float WaveSwell = 1.6f;

        [Tooltip("A ring runs this far out (m): past the corners of the court, where it falls over the edge.")]
        [Min(0f)] public float WaveReach = 14.5f;
        [Min(0f)] public float WaveDamage = 12f;
        [Min(0f)] public float WaveKnockback = 7f;

        [Tooltip("A struck bell stays silent this long (s). Both silent at once break the ward. For one player.")]
        [Min(0.1f)] public float BellQuietTime = 3.6f;

        [Header("Openings: she can do nothing")]
        [Tooltip("None ever costs her more than this share of her whole resolve, against one player either: then she tears herself loose.")]
        [Range(0.01f, 1f)] public float OpenMost = 0.3f;

        [Tooltip("After the ward breaks (s).")]
        [Min(0f)] public float BellOpenTime = 4f;

        [Tooltip("After a parried lunge or second swing (s).")]
        [Min(0f)] public float ParryOpenTime = 1.9f;

        [Tooltip("Take: she reels until here (s) ...")]
        [Min(0f)] public float ReelTime = 0.2f;

        [Tooltip("... and needs this long to raise the hook again (s).")]
        [Min(0f)] public float RecoverTime = 0.6333f;

        [Header("Her body")]
        [Tooltip("Players are kept this far from her middle (m).")]
        [Min(0f)] public float BodyRadius = 0.7f;
        [Min(0f)] public float BodyHeight = 2.9f;
    }
}
