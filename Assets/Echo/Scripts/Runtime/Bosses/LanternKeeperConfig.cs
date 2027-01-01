using System;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The Lantern Keeper's numbers. Lengths in metres, times in seconds, angles in degrees.</summary>
    [CreateAssetMenu(menuName = "Echo/Lantern Keeper Config", fileName = "LanternKeeper")]
    public sealed class LanternKeeperConfig : ScriptableObject
    {
        [Serializable]
        public struct Blow
        {
            [Min(0f)] public float Damage;

            [Tooltip("How far it gets, from the spot between his feet (m).")]
            [Min(0f)] public float Reach;

            [Tooltip("How far it throws or pushes whoever is caught (m).")]
            [Min(0f)] public float Push;

            [Tooltip("What he needs after it before he does the next thing (s).")]
            [Min(0f)] public float After;

            public Blow(float damage, float reach, float push, float after)
            {
                Damage = damage;
                Reach = reach;
                Push = push;
                After = after;
            }
        }

        [Header("Three parts, and the great echo with two of its own: a piece of health for each half")]
        [Tooltip("Of one piece, against two players and against one. He is the last boss: it is meant for swords that have been made about twice as strong, and for players who use their echoes.")]
        [Min(1f)] public float PieceHealth = 1000f;
        [Min(1f)] public float PieceHealthAlone = 460f;

        [Tooltip("The two of the third part are so many times as strong, and those of the great echo.")]
        [Min(0.1f)] public float LastPieces = 1.6f;
        [Min(0.1f)] public float EchoPieces = 1.6f;

        [Header("He draws more out of the crown and grows")]
        [Tooltip("How large he is in the second and the third part, and his echo in the last one. In the first he is 1.")]
        [Range(1f, 2f)] public float SizeHooks = 1.25f;
        [Range(1f, 2f)] public float SizeCrown = 1.55f;
        [Range(1f, 5f)] public float SizeEcho = 4.2f;

        [Header("The camera while the great echo fights: all of it is in the picture, and all of them")]
        [Tooltip("Never nearer to them than this, and never further away (m). Further, and the players are too small to play.")]
        [Min(1f)] public float EchoNearest = 20f;
        [Min(1f)] public float EchoFarthest = 34f;

        [Tooltip("They and the echo fill so much of the picture (share), and stand so much lower in it than its middle (0 to 1): the bars and the emblem need the top.")]
        [Range(0.5f, 1f)] public float EchoFrame = 0.85f;
        [Range(0f, 0.6f)] public float EchoLower = 0.05f;

        [Tooltip("Up to here it has to be seen: so many times its size (m).")]
        [Min(0f)] public float EchoTall = 2.05f;

        [Tooltip("While his light burns he is shut: this share of every blow counts, from every side.")]
        [Range(0f, 1f)] public float ShutShare = 0.35f;

        [Tooltip("While his light is out he is open: this share of every blow counts, from every side.")]
        [Min(0f)] public float OpenShare = 1.25f;

        [Tooltip("A blow moves him this far while he is shut (m).")]
        [Min(0f)] public float GivesWay = 0.12f;

        [Tooltip("So many blows while he is shut, none longer than this after the last (s), and he answers whoever stays that near.")]
        [Min(1)] public int Patience = 6;
        [Min(1)] public int PatienceAlone = 5;
        [Min(0f)] public float PatienceRests = 2f;

        [Tooltip("A blow from above meets the points of the crown: damage to whoever strikes it, and how far they fly.")]
        public Blow Points = new Blow(10f, 0f, 4f, 0f);

        [Tooltip("After a piece has fallen he is open for this much longer, and then catches himself.")]
        [Min(0f)] public float AfterPiece = 0.7f;

        [Header("How long he is open")]
        [Min(0f)] public float OpenLantern = 1.8f;
        [Min(0f)] public float OpenBurst = 3f;
        [Min(0f)] public float OpenBoth = 3.2f;
        [Min(0f)] public float OpenOne = 1f;
        [Min(0f)] public float OpenDance = 1.6f;
        [Min(0f)] public float OpenTrip = 3.2f;
        [Min(0f)] public float OpenBeam = 3.2f;
        [Min(0f)] public float OpenGrasp = 2.8f;
        [Min(0f)] public float OpenFlail = 1.8f;
        [Min(0f)] public float OpenLamp = 2.8f;
        [Min(0f)] public float OpenStuck = 2.8f;
        [Min(0f)] public float OpenCaught = 2.4f;
        [Min(0f)] public float OpenMirrored = 3f;
        [Min(0f)] public float OpenHalfMirrored = 1.6f;

        [Tooltip("The echoes of the players have struck him so often that he can't hold himself.")]
        [Min(0f)] public float OpenStrained = 1.8f;

        [Header("How he moves")]
        [Tooltip("With the pole: near them, and when they are far away.")]
        [Min(0f)] public float WalkSpeed = 1.7f;
        [Min(0f)] public float StrideSpeed = 3.4f;
        [Min(0f)] public float PoleTurn = 170f;

        [Tooltip("The distance he likes with the pole.")]
        [Min(0f)] public float PoleDistance = 2.7f;

        [Tooltip("With the hooks. The players run 7.")]
        [Min(0f)] public float RunSpeed = 6.5f;
        [Min(0f)] public float HooksTurn = 380f;

        [Tooltip("In the air, and when he has somewhere to be.")]
        [Min(0f)] public float DriftSpeed = 3f;
        [Min(0f)] public float DriftFast = 6.5f;
        [Min(0f)] public float CrownTurn = 200f;

        [Tooltip("Between two attacks, in each part (least and most).")]
        public Vector2 PolePause = new Vector2(0.2f, 0.45f);
        public Vector2 HooksPause = new Vector2(0.12f, 0.35f);
        public Vector2 CrownPause = new Vector2(0.2f, 0.45f);

        [Tooltip("So much more between two attacks against one player.")]
        [Min(0f)] public float AlonePause = 0.5f;

        [Tooltip("And so much more while one of them is down. In the great echo's second half its pauses are this share of the usual ones.")]
        [Min(0f)] public float DownPause = 0.7f;

        [Tooltip("The same while somebody of three or four is down and two or more still stand. Less: the others can keep him busy meanwhile.")]
        [Min(0f)] public float DownPauseMany = 0.35f;
        [Range(0.2f, 1f)] public float LastPauses = 0.7f;

        [Tooltip("Whoever he has left alone this long comes first.")]
        [Min(1f)] public float LeaveAlone = 9f;

        [Tooltip("For each beyond two who stands so much longer (share): each has to wait longer for their turn, and what is meant for all of them still has to come.")]
        [Range(0f, 1f)] public float WaitsMore = 0.25f;

        [Tooltip("Against two: how often he turns on the other one straight after an attack, and how soon after the blow (s).")]
        [Range(0f, 1f)] public float TurnsOnOther = 0.65f;
        [Min(0f)] public float TurnsAfter = 0.25f;

        [Header("Attacks in a row (how many: Boss Chain Config)")]
        [Tooltip("The next one comes as soon after a blow as when he turns on the other one (Turns After). The great echo needs so long until it has caught itself (s).")]
        [Min(0f)] public float EchoRowAfter = 0.5f;

        [Tooltip("After the beat he gives himself so long to get near enough for the next one (s). Then the row is over, and he rests.")]
        [Min(0f)] public float RowWaits = 1f;

        [Header("Nobody learns him by heart")]
        [Tooltip("From the second half of the first part on: how often he holds a blow back at the top of its wind-up (share), and for how long, least and most (s). The sign still comes its usual time before the blow.")]
        [Range(0f, 1f)] public float HoldsBack = 0.25f;
        public Vector2 HoldsFor = new Vector2(0.35f, 0.45f);

        [Tooltip("How often a swing doesn't come back but turns into the blow from above; the dance ends with the chain off the floor; the strokes of the lantern break off into his foot or his leap (share).")]
        [Range(0f, 1f)] public float SwingDrops = 0.35f;
        [Range(0f, 1f)] public float DanceSnatches = 0.35f;
        [Range(0f, 1f)] public float FlailBreaks = 0.5f;

        [Tooltip("Whoever drinks where he reaches them gets an answer so often (share), once for each drink.")]
        [Range(0f, 1f)] public float AnswersDrink = 0.5f;

        [Tooltip("Whoever has kept further off than this (m) for so long (s) runs from him: then he throws.")]
        [Min(0f)] public float RunsFar = 4.4f;
        [Min(0f)] public float RunsFor = 1.1f;

        [Tooltip("With the hooks he also throws at whoever he has run after for so long without coming near enough to strike, and so long if a hook was his last attack (s).")]
        [Min(0f)] public float Chases = 1.2f;
        [Min(0f)] public float ChasesAgain = 2.5f;

        [Header("An echo of himself, from his second part on")]
        [Tooltip("It does this share of the damage of the blow it repeats.")]
        [Range(0f, 1f)] public float SelfShare = 0.6f;

        [Tooltip("So long at least between two of them (s), and how often one comes along with an attack once that is over (share).")]
        [Min(0f)] public float SelfRest = 6f;
        [Range(0f, 1f)] public float SelfOften = 0.6f;

        [Tooltip("It is there for so long at least before it strikes (s), and comes over the floor this fast (m/s).")]
        [Min(0.6f)] public float SelfForms = 0.95f;
        [Min(0f)] public float SelfSpeed = 8f;

        [Tooltip("Alone they get so much time between his last blow and the echo's (s); of two it goes for the other one, between two of his blows.")]
        [Min(0.45f)] public float SelfAlone = 0.75f;

        [Tooltip("Nearer than this the lantern swings past over them. The pole doesn't.")]
        [Min(0f)] public float Inside = 1.15f;

        [Header("The further each part of the fight is, the quicker he sweeps")]
        [Tooltip("At the end of a part all his sweeping attacks run so many times as fast as at its beginning.")]
        [Range(1f, 2f)] public float TempoMost = 1.35f;

        [Tooltip("But none of them is wound up for less than this (s), whatever the difficulty does as well: it has to be seen.")]
        [Min(0.3f)] public float ShortestWindUp = 0.5f;

        [Header("All the way round, with both hooks")]
        [Tooltip("He turns round himself with both of them on their chains. Reach: about him, times his size. Whoever is this high is over it.")]
        public Blow Spin = new Blow(16f, 3.3f, 2.6f, 0.9f);
        [Min(0f)] public float SpinHeight = 0.6f;

        [Tooltip("So many turns, least and most.")]
        public Vector2 SpinTurns = new Vector2(1.5f, 2f);

        [Tooltip("Not before this share of a part is over. How often from then on, and at the end of it, against the other attacks (their weights are 1 to 4). Never twice in a row.")]
        [Range(0f, 1f)] public float SpinSince = 0.15f;
        public Vector2 SpinOften = new Vector2(0.8f, 3f);

        [Tooltip("Up from his knee, he goes slowly and bent for so long, until he has his breath back (s), at this share of his speed.")]
        [Min(0f)] public float WearyTime = 1.1f;
        [Range(0.1f, 1f)] public float WearySpeed = 0.5f;

        [Header("First part: the pole and the lantern")]
        public Blow Pole = new Blow(10f, 2.3f, 0.8f, 0.6f);
        public Blow Lantern = new Blow(18f, 3.2f, 1.8f, 0.6f);
        public Blow Drop = new Blow(22f, 2.9f, 2.4f, 0.8f);

        [Tooltip("Half the width the lantern comes down on.")]
        [Min(0f)] public float DropHalf = 0.45f;
        public Blow Prod = new Blow(10f, 1.8f, 1f, 0.5f);

        [Tooltip("Half as wide the end of the pole is when it comes (degrees).")]
        [Range(5f, 45f)] public float ProdWide = 18f;

        [Tooltip("When he has had enough: all round him.")]
        public Blow Ward = new Blow(10f, 2.7f, 3f, 0.5f);

        [Tooltip("The lantern hangs on a chain: it strikes this much after the pole. The slower swing gives it that time.")]
        [Range(0.2f, 1f)] public float SwingPace = 0.5f;
        [Range(0f, 4f)] public float LanternBehind = 2f;

        [Header("The lantern thrown, at whoever keeps away or drinks")]
        [Tooltip("Reach: no further than this; and no nearer than the number below (m).")]
        public Blow Cast = new Blow(20f, 9f, 2f, 0.7f);
        [Min(0f)] public float CastNear = 4f;

        [Tooltip("It strikes this far round where it lands (m).")]
        [Min(0f)] public float CastHalf = 0.9f;

        [Tooltip("Then he drags it home. Reach: half as wide its way is; whoever is this high is over it (m).")]
        public Blow Haul = new Blow(12f, 0.35f, 1.2f, 0f);
        [Min(0f)] public float HaulHeight = 0.45f;

        [Header("The arcs that hang in the air")]
        [Tooltip("He shuts the lantern when so many hang, or so long after the first.")]
        [Min(1)] public int ArcsForShut = 4;
        [Min(0f)] public float ArcsTime = 9f;
        [Tooltip("They cut one after the other. Push: none; Reach: the width of each.")]
        public Blow Arc = new Blow(14f, 0.6f, 0f, 0.8f);
        [Min(0.01f)] public float ArcEvery = 0.2f;

        [Tooltip("Before each one cuts it flares for this long.")]
        [Min(0f)] public float ArcFlare = 0.32f;

        [Tooltip("So many cut loose in one round, and the lantern bursts open.")]
        [Min(1)] public int CutsForBurst = 3;
        [Min(1)] public int CutsForBurstAlone = 2;
        [Tooltip("For three or four who stand. No more than he lets hang (Arcs For Shut).")]
        [Min(1)] public int CutsForBurstMany = 4;

        [Header("Second part: two hooks and one chain")]
        public Blow Both = new Blow(20f, 6f, 1f, 0.9f);

        [Tooltip("Both have to parry within this time.")]
        [Min(0f)] public float BothWithin = 0.35f;

        [Tooltip("The hooks fly to where you are this long before they land; that far beside it they miss.")]
        [Min(0f)] public float BothAims = 0.1f;
        [Min(0f)] public float BothHalf = 0.9f;

        [Tooltip("Against one player the second hook comes this much later.")]
        [Min(0f)] public float BothApart = 0.5f;

        [Tooltip("Of three or four the hooks come for two. So long after they have landed they land once more, on the others (s): he has to have them back first, and the sign needs its time.")]
        [Min(0.95f)] public float BothAgain = 1.05f;

        [Tooltip("Whoever stands so near the way of a chain that flies at the other one is caught in their place (m).")]
        [Min(0f)] public float InTheWay = 0.6f;

        [Tooltip("Whoever a hook has caught he hauls in to here (m), in so long (s).")]
        [Min(0f)] public float ReelsTo = 2.3f;
        [Min(0.05f)] public float ReelTakes = 0.42f;

        [Tooltip("One hook for somebody who runs from him or drinks. Reach: from the number below out to here (m).")]
        public Blow Fetch = new Blow(12f, 11.5f, 0f, 0.7f);
        [Min(0f)] public float FetchNear = 4.6f;

        [Header("The chain across the hall")]
        [Tooltip("Both hooks fly out past them, the chain between them lies there, and he hauls it in. Reach: so far out at most (m).")]
        public Blow Rake = new Blow(16f, 12f, 2f, 0.8f);

        [Tooltip("Half as long the chain is out there; whoever is this high is over it (m); and so long until the next one (s).")]
        [Min(0f)] public float RakeHalf = 4.5f;
        [Min(0f)] public float RakeHeight = 0.45f;
        [Min(0f)] public float RakeRest = 11f;

        [Header("The dance, and the chain off the floor")]
        public Blow Dance = new Blow(12f, 1.35f, 0.6f, 0.8f);
        public Blow DanceLast = new Blow(20f, 1.45f, 2.4f, 0.8f);
        [Tooltip("He comes this far with each cut.")]
        [Min(0f)] public float DanceStep = 2f;

        public Blow Snatch = new Blow(14f, 2.3f, 3f, 0.7f);
        [Tooltip("Whoever is this high above the floor is over the chain.")]
        [Min(0f)] public float SnatchHigh = 0.35f;

        [Header("Tied together")]
        [Min(0f)] public float TieTime = 9f;
        [Min(1f)] public float TieLength = 6f;

        [Tooltip("The chain is this long at first if they stand further apart, and draws in that fast (m/s).")]
        [Min(0f)] public float TieDraws = 2.5f;

        [Tooltip("From this share of its length on it tightens, and holds back more and more.")]
        [Range(0f, 1f)] public float TieTightens = 0.8f;

        [Tooltip("To take his legs away both run past him at least this fast (m/s), the same way.")]
        [Min(0f)] public float TripPace = 2.5f;

        [Tooltip("For so long after an attack he still doesn't see it coming.")]
        [Min(0f)] public float TripGrace = 0.35f;

        [Tooltip("He ties them again no sooner than this after the last time.")]
        [Min(0f)] public float TieRest = 9f;

        [Tooltip("Alone: your own echo follows this long behind you.")]
        [Min(0f)] public float EchoBehind = 1.5f;

        [Header("Third part: the lighthouse")]
        public Blow Beam = new Blow(14f, 19f, 2.6f, 0f);
        [Min(0f)] public float BeamWidth = 1.4f;
        [Min(0f)] public float BeamTime = 9f;

        [Tooltip("Degrees in a second. 45: at the rim twice as fast as a player, within 8 m they keep up.")]
        [Min(0f)] public float BeamTurn = 44f;

        [Tooltip("Each time the outline has grown clearer it turns this much faster (share).")]
        [Min(0f)] public float BeamFaster = 0.13f;

        [Tooltip("His body turns this long before the light does.")]
        [Min(0f)] public float BeamWarns = 0.6f;

        [Tooltip("So many flames burn round his lantern. Every blow on him puts one out; the last one, and he is open.")]
        [Min(1)] public int BeamFlames = 10;
        [Min(1)] public int BeamFlamesAlone = 4;

        [Tooltip("A heavy blow puts out so many, here and wherever his light burns.")]
        [Min(1)] public int HeavyPutsOut = 2;

        [Tooltip("For each beyond two who stands so many more flames burn, here, in his hands and round the lantern in the floor (share).")]
        [Range(0f, 0.5f)] public float MoreFlames = 0.4f;

        [Header("A lamp for you")]
        [Min(0.1f)] public float LampTime = 8f;
        [Min(0.1f)] public float LampTimeAlone = 12f;
        [Min(0f)] public float LampAway = 12f;
        [Tooltip("Flames round each lamp. Anybody can strike them out.")]
        [Min(1)] public int LampFlames = 3;

        [Tooltip("Struck, it drinks nothing for so long (s).")]
        [Min(0f)] public float LampChokes = 0.8f;

        [Tooltip("Where two burn, one that is struck out glimmers on for so long (s): the other one has to go out as well by then, or it burns again.")]
        [Min(0f)] public float LampGlimmers = 3f;

        [Tooltip("He goes for whoever has come this near to a lamp (m).")]
        [Min(0f)] public float LampGuards = 6f;
        [Min(0f)] public float LampAfter = 0.5f;

        [Tooltip("While it burns it drinks this share of its owner's whole health, a sip every so often (s). It never takes the very last of it.")]
        [Range(0f, 1f)] public float LampDrinks = 0.6f;
        [Min(0.05f)] public float LampSip = 0.5f;

        [Tooltip("Struck out, it gives its owner back this share of what it drank. Burnt down, he gets this much of a crown piece back.")]
        [Range(0f, 1f)] public float LampGivesBack = 0.7f;
        [Range(0f, 1f)] public float LampFeedsHim = 0.25f;

        [Header("Holds you both")]
        [Tooltip("When his hands close.")]
        public Blow Hands = new Blow(24f, 2.6f, 3.5f, 0.9f);
        [Min(0f)] public float PullReach = 12f;
        [Min(0f)] public float PullSpeed = 4.6f;

        [Tooltip("What running against it costs, every half second.")]
        [Min(0f)] public float PullDamage = 4f;

        [Tooltip("Flames in his hands: struck out before they close, he lets go and is open.")]
        [Min(1)] public int GraspFlames = 5;
        [Min(1)] public int GraspFlamesAlone = 3;

        [Header("Swings the lantern")]
        public Blow Flail = new Blow(12f, 2f, 1.2f, 0.8f);
        [Min(0f)] public float FlailSpeed = 5.8f;
        [Min(0f)] public float FlailSpeedAlone = 5f;

        [Header("He is the king: a foot that comes down, and a leap that lands with the lantern")]
        [Tooltip("Reach: how far the ring runs out from under his foot.")]
        public Blow Stomp = new Blow(12f, 9f, 1.4f, 0.55f);

        [Tooltip("Reach: how far round the lantern where it lands.")]
        public Blow Pounce = new Blow(20f, 1.45f, 2.4f, 0.8f);

        [Tooltip("He leaps to where they will be in so long (s), if they go on like this.")]
        [Range(0f, 0.6f)] public float PounceLeads = 0.3f;

        [Tooltip("He leaps no further than this (m).")]
        [Min(1f)] public float PounceFar = 10f;

        [Tooltip("No blade holds that leap. Has it caught nobody, the lantern sticks for a moment and he is open for so long (s).")]
        [Min(0f)] public float OpenMissed = 1.2f;

        [Header("Foes who join him in the third part")]
        [Tooltip("None for so long after he has drawn from the crown, and so long between two of them (s).")]
        [Min(0f)] public float CompanyFirst = 8f;
        [Min(0f)] public float CompanyEvery = 7f;

        [Tooltip("So many at the same time, and so many in the whole part; and against one player.")]
        [Range(0, 2)] public int Company = 2;
        [Range(0, 1)] public int CompanyAlone = 1;
        [Min(0)] public int CompanyInAll = 5;
        [Min(0)] public int CompanyInAllAlone = 2;

        [Header("Last part: the great echo")]
        [Min(0f)] public float EchoSpeed = 3.2f;
        [Min(0f)] public float EchoTurn = 130f;
        public Vector2 EchoPause = new Vector2(0.3f, 0.6f);

        [Tooltip("It stays this near to a place this far ahead (north) of the middle (m): there it is seen whole.")]
        [Min(0f)] public float EchoRoams = 6.5f;
        public float EchoAhead = 3f;

        [Header("It brings the lantern down")]
        [Tooltip("Reach: no further out than this; and no nearer than the number below (m).")]
        public Blow Crush = new Blow(24f, 9.5f, 3f, 0f);
        [Min(0f)] public float CrushNear = 5.5f;

        [Tooltip("It strikes this far round where it lands; and the chain comes down with it over so much of the way there, so wide to each side (m).")]
        [Min(0f)] public float CrushHalf = 1.6f;
        [Min(0f)] public float CrushLong = 3f;
        [Min(0f)] public float CrushLane = 0.5f;

        [Tooltip("The rings that run out from there. Whoever is this high is over them.")]
        public Blow Ring = new Blow(13f, 24f, 1.6f, 0f);
        [Min(1f)] public float RingSpeed = 9.5f;
        [Min(0f)] public float RingHalfWidth = 0.4f;
        [Min(0f)] public float RingHeight = 0.45f;

        [Tooltip("The second ring comes this long after the first (s).")]
        [Min(0f)] public float RingAgain = 0.75f;

        [Tooltip("So long the lantern sticks in the floor, with so many flames round it: struck out, it falls.")]
        [Min(0f)] public float StuckTime = 2.6f;
        [Min(1)] public int StuckFlames = 5;
        [Min(1)] public int StuckFlamesAlone = 3;

        [Header("A hand of light over half the floor")]
        [Tooltip("Reach: the hand itself gets half as far; the rest is the light it pushes before it.")]
        public Blow Palm = new Blow(18f, 16f, 3f, 0.9f);
        [Min(0f)] public float PalmHalf = 0.75f;
        [Min(0f)] public float PalmHeight = 0.5f;

        [Header("The lantern on its long chain, low, all the way round")]
        [Tooltip("Reach: how far out the lantern flies. The chain rises from there to its hand: nearer to it one stands under it.")]
        public Blow Reap = new Blow(18f, 11.5f, 2.6f, 0.8f);

        [Tooltip("The last round it draws the chain in to here: whoever has stepped inside is in its way now (m).")]
        [Min(0f)] public float ReapNear = 7.4f;
        [Min(0f)] public float ReapHeight = 0.8f;
        [Tooltip("So long at least between two of them (s): at the beginning of each half, and at its end.")]
        [Min(0f)] public float ReapRest = 9f;
        [Min(0f)] public float ReapRestLeast = 5.5f;

        [Header("An echo of each of them")]
        public Blow Mirror = new Blow(15f, 1.9f, 1.4f, 0.8f);
        [Min(0f)] public float MirrorRest = 15f;

        [Header("A foot, and a leap")]
        [Tooltip("Reach: how far the ring runs out. What it does to somebody is the same for every ring of the great echo (Ring).")]
        public Blow GreatStomp = new Blow(13f, 24f, 1.6f, 0.7f);

        [Tooltip("Reach: how wide it crushes where it comes down.")]
        public Blow Leap = new Blow(26f, 3.4f, 3.6f, 1f);

        [Tooltip("Up there it hangs for so long, least and most, never twice about the same (s): nobody can count it. It casts no shadow.")]
        public Vector2 LeapHangs = new Vector2(0.2f, 1f);

        [Tooltip("Then it falls in so long (s). Only now its shadow is there, and grows from a point.")]
        [Range(0.25f, 0.35f)] public float LeapFalls = 0.32f;

        [Tooltip("It falls on where somebody will be in so long (s). Whoever is this high is over it when it lands (m).")]
        [Range(0f, 0.5f)] public float LeapLeads = 0.12f;
        [Min(0f)] public float LeapHeight = 0.45f;

        [Tooltip("The shadow of the lantern that comes in from outside follows them this fast (m/s). The players run 7.")]
        [Min(0f)] public float LeapFollows = 5.5f;

        [Tooltip("It lands no further than this from the middle of where it roams (m): it is still seen whole there. The ring gets to everybody else.")]
        [Min(0f)] public float LeapFar = 8.5f;
        [Min(0f)] public float LeapRest = 9f;

        [Header("Echoes of bosses they have beaten")]
        public Blow Past = new Blow(15f, 0f, 2.6f, 0f);
        [Min(0f)] public float CallRest = 12f;

        [Tooltip("The more of its health is lost, the more it calls, one after another: two from this share left on, three from this one. Against one player one less, but always one.")]
        [Range(0f, 1f)] public float CallsTwo = 0.65f;
        [Range(0f, 1f)] public float CallsThree = 0.25f;
        [Range(1, 3)] public int CallsMost = 3;

        [Tooltip("One more for each beyond two who stands, but never more than this: still one after another.")]
        [Range(1, 4)] public int CallsMostMany = 4;

        [Tooltip("They come one after another. Each next one appears so long after the one before has reached them, least and most, never twice about the same (s); below 0: just before that.")]
        public Vector2 CallNext = new Vector2(-0.3f, 0.3f);

        [Tooltip("Between the moments in which two of them are there lies at least so much (s).")]
        [Min(0.3f)] public float CallApart = 0.75f;

        [Tooltip("Another one comes: so long after it has reached them one says goodbye, even if its way isn't over (s).")]
        [Min(0f)] public float CallStays = 0.4f;

        [Tooltip("One that follows aims at where they will be so much later, on top of what it always does (s).")]
        [Range(0f, 0.6f)] public float CallLead = 0.25f;

        [Tooltip("How often the next one goes for the other player and not for the same one again (share).")]
        [Range(0f, 1f)] public float CallTurns = 0.5f;

        [Tooltip("Where there are three, each does so much of its damage (share).")]
        [Range(0.1f, 1f)] public float ThreeStrike = 0.7f;

        [Tooltip("It leaves them alone with them for so long, and for each of them so much longer (s).")]
        [Min(0f)] public float CallLeaves = 0.7f;
        [Min(0f)] public float CallLeavesEach = 0.3f;

        [Header("It goes outside, in its second half")]
        [Tooltip("So long after that began at the earliest, so long until the next time, and so long it stays at most (s).")]
        [Min(0f)] public float AwayFirst = 9f;
        [Min(0f)] public float AwayRest = 55f;
        [Min(4f)] public float AwayTime = 15f;

        [Tooltip("The lantern comes in from out there so long after it left, and again so often (s).")]
        [Min(0f)] public float AwayStrikesFirst = 2.6f;
        [Min(2.5f)] public float AwayStrikesEvery = 3f;
        public Blow StrikeIn = new Blow(20f, 2.4f, 2.4f, 0f);

        [Tooltip("So many foes at the same time, and so many in all; and against one player.")]
        [Range(0, 2)] public int AwayFoes = 2;
        [Range(0, 1)] public int AwayFoesAlone = 1;
        [Min(0)] public int AwayFoesInAll = 4;
        [Min(0)] public int AwayFoesInAllAlone = 2;

        [Header("Somebody in the light")]
        [Tooltip("Undisturbed for this long the outline grows clearer, so many times at most.")]
        [Min(0.1f)] public float OutlineTime = 12f;
        [Min(1)] public int OutlineSteps = 3;

        [Header("To be seen")]
        [Tooltip("Nobody stands inside him (m).")]
        [Min(0f)] public float BodyRadius = 0.42f;

        public float Weight(KeeperPart part) => part == KeeperPart.Crown ? LastPieces : part == KeeperPart.Echo ? EchoPieces : 1f;
        public float PieceStrength(bool together, KeeperPart part) => (together ? PieceHealth : PieceHealthAlone) * Weight(part);
        public float SizeOf(KeeperPart part) => part == KeeperPart.Hooks ? SizeHooks : part == KeeperPart.Crown ? SizeCrown : part == KeeperPart.Echo ? SizeEcho : 1f;

        public int PatienceOf(bool together) => together ? Patience : PatienceAlone;

        /// <param name="beyond">So many more than two stand.</param>
        public int CutsToBurst(bool together, int beyond = 0) => beyond > 0 ? CutsForBurstMany : together ? CutsForBurst : CutsForBurstAlone;

        /// <summary>How many times as fast one of his sweeping attacks runs.</summary>
        /// <param name="spent">How far this part of the fight is (0 to 1).</param>
        /// <param name="windUp">How long it is wound up at usual speed (s).</param>
        /// <param name="faster">What the difficulty does to his whole time.</param>
        public float Tempo(float spent, float windUp, float faster) => Mathf.Clamp(Mathf.Lerp(1f, TempoMost, spent), 1f, Mathf.Max(1f, windUp / (ShortestWindUp * Mathf.Max(1f, faster))));

        /// <summary>How many echoes of beaten bosses come at once.</summary>
        /// <param name="left">What is left of the great echo's health (0 to 1).</param>
        /// <param name="beyond">So many more than two stand.</param>
        public int Calls(float left, bool together, int beyond = 0)
        {
            int calls = Mathf.Max(1, Mathf.Min(CallsMost, left <= CallsThree ? 3 : left <= CallsTwo ? 2 : 1) - (together ? 0 : 1));
            return beyond > 0 ? Mathf.Min(CallsMostMany, calls + beyond) : calls;
        }

        /// <summary>What an echo of him repeats, as it was when he did it himself.</summary>
        public Blow Repeats(KeeperSelfKind kind) => kind == KeeperSelfKind.Swing ? Lantern : kind == KeeperSelfKind.Drop ? Drop : DanceLast;

        /// <summary>How often he goes all the way round, against his other attacks.</summary>
        public float SpinWeight(float spent) => spent < SpinSince ? 0f : Mathf.Lerp(SpinOften.x, SpinOften.y, Mathf.InverseLerp(SpinSince, 1f, spent));
    }
}
