using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    public enum KeeperStage
    {
        /// <summary>Nobody has come yet.</summary>
        Away,

        /// <summary>He hangs up a lamp, greets them, takes off his hat and lifts the crown.</summary>
        Arrive,
        Fight,

        /// <summary>The great echo has had enough: it staggers, bursts, and the crown is free. He himself lies there, and his lantern goes out.</summary>
        Falling,

        /// <summary>Nobody fights any more. He lies where he has crawled to, and stays there.</summary>
        Over,
    }

    public enum KeeperPart
    {
        Pole,
        Hooks,
        Crown,

        /// <summary>His echo has torn itself out of him and is fought alone.</summary>
        Echo,
    }

    public enum KeeperAct
    {
        Idle,
        HangLamp,
        TurnRound,
        Greet,
        Unveil,

        /// <summary>Between two attacks, in all three parts.</summary>
        Stalk,
        Swing,
        SwingBack,
        Drop,
        Prod,
        Shut,

        /// <summary>Struck too often while he is shut: his cloak and the points of his crown fling them all away.</summary>
        Ward,

        /// <summary>He has been opened: everything goes through.</summary>
        Open,

        /// <summary>He catches himself and is shut again.</summary>
        Rally,

        /// <summary>The pole breaks.</summary>
        Break,
        Both,
        Dance,
        Snatch,
        Bind,

        /// <summary>He has seen the chain coming and steps over it.</summary>
        Hop,

        /// <summary>He drops the hooks and lifts the lantern into the crown.</summary>
        Rise,
        BeamStart,
        Beam,
        BeamEnd,
        LightLamp,
        Grasp,
        Flail,

        /// <summary>A foot comes down: a ring of light runs out from it. The king's, and the great echo's.</summary>
        Stomp,

        /// <summary>The king jumps, and lands with the lantern before somebody.</summary>
        Pounce,

        /// <summary>It looks like the end: he falls and lies there, his lantern is out, and everything is quiet. Then it beats, and pulls him up.</summary>
        FalseEnd,

        /// <summary>The echo tears itself out of him and kicks him aside.</summary>
        Tear,

        /// <summary>The great echo brings the lantern down: rings run outward, and the lantern sticks in the floor.</summary>
        Stamp,

        /// <summary>A hand of light over half the floor.</summary>
        Palm,

        /// <summary>The lantern on its long chain, all the way round, low.</summary>
        Reap,

        /// <summary>Beside each of them stands an echo of their own and strikes their own blow.</summary>
        Mirror,

        /// <summary>Half of its strength is gone: it roars, some of the lamps go out for good, and from now on it does more.</summary>
        Rouse,

        /// <summary>High up and out of sight; its shadow goes where they go, stays, and it comes down there.</summary>
        Leap,

        /// <summary>It calls an echo of a boss they have beaten: that one does one thing of its own and is gone.</summary>
        Call,

        /// <summary>Over the edge: a few foes fight for it, and now and then it strikes in from outside.</summary>
        Away,

        /// <summary>It staggers and bursts.</summary>
        Fall,

        /// <summary>He winds up far the other way and goes round with both hooks on their chains, once and a half or twice: it reaches everybody about him.</summary>
        Spin,

        /// <summary>The lantern whirled over his head and thrown at whoever keeps away or drinks. It lies there, and he drags it home over the floor.</summary>
        Cast,

        /// <summary>One hook, far out, for whoever runs from him or drinks: it brings them back to him.</summary>
        Fetch,

        /// <summary>Both hooks thrown out past them, the chain between them lies across the hall; then he hauls it in, low, over all that floor.</summary>
        Rake,
    }

    /// <summary>What has opened him.</summary>
    public enum KeeperOpening
    {
        Lantern,
        Burst,
        Both,
        One,
        Dance,
        Trip,
        Beam,
        Grasp,
        Flail,

        /// <summary>The last lamp that drank of them has been struck out.</summary>
        Lamp,

        /// <summary>A piece fell though he was shut: ordinary blows have worn it away.</summary>
        Worn,

        /// <summary>The lantern has been struck out while it stuck in the floor.</summary>
        Stuck,

        /// <summary>The lantern came round, was parried, and flew back into its own breast.</summary>
        Caught,

        /// <summary>Both have parried their own echo, or only one of them; or the last echo of a beaten boss.</summary>
        Mirrored,
        HalfMirrored,

        /// <summary>He has leapt at them and caught nobody.</summary>
        Missed,

        /// <summary>Their echoes have struck him so often that he can't hold himself.</summary>
        Strained,
    }

    public enum KeeperBlow
    {
        Pole,
        Lantern,
        Drop,
        Prod,
        Ward,
        Arc,
        Hook,
        Cut,
        LastCut,
        Snatch,
        Beam,

        /// <summary>They ran against his pull.</summary>
        Pull,
        Hands,
        Flail,

        /// <summary>A sip that their lamp takes of them.</summary>
        Lamp,

        /// <summary>The great echo's lantern itself, and the rings that run out from where it lands.</summary>
        Crush,
        Ring,
        Palm,
        Reap,

        /// <summary>Their own blow, from their own echo.</summary>
        Mirror,

        /// <summary>The king has jumped and lands with the lantern: all of him, and no blade holds that.</summary>
        Pounce,

        /// <summary>The great echo comes down on them; its lantern does, from outside.</summary>
        Leap,
        StrikeIn,

        /// <summary>An echo of a boss they have beaten.</summary>
        Past,

        /// <summary>He goes round with both hooks.</summary>
        Spin,

        /// <summary>The thrown lantern where it lands, and on its way home over the floor.</summary>
        Cast,
        Haul,

        /// <summary>The one hook that brings them to him.</summary>
        Fetch,

        /// <summary>The chain that he hauls in over the floor.</summary>
        Rake,

        /// <summary>What he did before, once more, by an echo of himself: one a blade holds, and the lantern from above that none does.</summary>
        Self,
        SelfDrop,
    }

    /// <summary>What became of a blow on him.</summary>
    public enum KeeperAnswer
    {
        /// <summary>Nothing: the sword goes past.</summary>
        Past,

        /// <summary>From above, into the points of the crown: a little of it counts, and it hurts whoever does it.</summary>
        Points,

        /// <summary>While he is shut, wherever it lands: a little of it.</summary>
        Grazed,

        /// <summary>While he is open: all of it and more.</summary>
        Cut,

        /// <summary>As much as a graze, and it has put out a flame of the light he is using.</summary>
        Touched,
    }

    /// <summary>A player caught by one of his blows.</summary>
    public readonly struct KeeperHit
    {
        public readonly int Id;
        public readonly KeeperBlow Blow;

        /// <summary>The way it pushes them (x, z).</summary>
        public readonly Vector2 Push;

        /// <summary>Which of the echoes of beaten bosses it comes from, or -1.</summary>
        public readonly int Past;

        public KeeperHit(int id, KeeperBlow blow, Vector2 push, int past = -1)
        {
            Id = id;
            Blow = blow;
            Push = push;
            Past = past;
        }
    }

    public enum KeeperEventKind
    {
        /// <summary>He makes ready for the act that begins now.</summary>
        Winds,
        LampHung,
        HatOff,

        /// <summary>The kind one is gone.</summary>
        Changed,
        FightBegan,
        PoleSwept,
        LanternSwept,
        Came,
        ArcLeft,
        ArcCut,
        ArcLoosed,
        Burst,
        Opened,
        Closed,
        PieceFell,
        PoleBroke,
        HooksThrown,
        HooksDriven,
        Tied,
        Untied,
        Hopped,
        Tripped,
        HooksDropped,
        ShredsOn,
        BeamLit,
        BeamTurned,

        /// <summary>A blow has put out flames of his lantern or his hands. The index: how many are left.</summary>
        FlameOut,

        /// <summary>His cloak flies up and flings them away.</summary>
        Warded,
        LampLit,
        LampStruck,
        LampOut,
        LampBurnt,
        Pulls,
        HandsClosed,

        /// <summary>The great echo is gone: everybody sees once more where he lies. Then the lantern beside him goes out, and then it is over.</summary>
        ShowsHim,
        LampDies,
        Ended,

        /// <summary>He draws more out of the crown. The index: the part that begins with it.</summary>
        Draws,

        /// <summary>And is as large as he gets in it.</summary>
        Grown,

        /// <summary>It looks like the end: he falls; his lantern goes out; his heart beats once more; he is pulled up.</summary>
        SeemsOver,
        GoesDark,
        HeartBeats,
        PulledUp,

        /// <summary>The echo stands behind him; then it kicks him, and he flies to the rim.</summary>
        Torn,
        Kicked,

        /// <summary>It has roared, and some of the hall's lamps have burst.</summary>
        Roused,
        RingSent,

        /// <summary>The hand sets out over the floor; the lantern begins a round.</summary>
        Sweeps,

        /// <summary>Their echoes come out of the air; one strikes; one has been parried and breaks. The index: which.</summary>
        MirrorsCome,
        MirrorStrikes,
        MirrorBreaks,

        /// <summary>It is off the floor; it has landed.</summary>
        LeapsUp,
        Lands,

        /// <summary>It is outside and its foes come; it climbs back and they go; the lantern comes in from out there.</summary>
        GoneOut,
        ComesBack,
        StrikesIn,

        /// <summary>An echo of a beaten boss stands there; does what it came for; is gone. The index: its number.</summary>
        PastCame,
        PastStrikes,
        PastGone,

        /// <summary>The great echo staggers, and bursts. The crown is free.</summary>
        Falls,
        Shattered,

        /// <summary>It has chosen where it comes down, and falls: from now on its shadow is there.</summary>
        Dives,

        /// <summary>The echo of a beaten boss has been parried: its light goes home into the great one, and hurts it. The index: its number.</summary>
        PastBreaks,

        /// <summary>A parry has only stopped one of his quicker blows: it jolts him, and he goes on. The index: which blow.</summary>
        Checked,

        /// <summary>What he has thrown begins to come home over the floor. The index: 0 the lantern, 1 both hooks with the chain between them.</summary>
        Hauls,

        /// <summary>One of two lamps has been struck out and only glimmers: the other one has to go out as well, or this one burns again.</summary>
        LampDims,
        LampBurnsAgain,

        /// <summary>An echo of himself steps out; strikes; has been broken; is gone.</summary>
        SelfCame,
        SelfStrikes,
        SelfBreaks,
        SelfGone,
    }

    public readonly struct KeeperEvent
    {
        public readonly KeeperEventKind Kind;
        public readonly Vector2 At;

        /// <summary>Which arc, piece, lamp, cut or player.</summary>
        public readonly int Index;

        public KeeperEvent(KeeperEventKind kind, Vector2 at, int index)
        {
            Kind = kind;
            At = at;
            Index = index;
        }
    }

    /// <summary>The light of one stroke, left hanging in the air until he shuts the lantern or somebody cuts it loose.</summary>
    public sealed class KeeperArc
    {
        public KeeperArc(int number, Vector3[] points, bool upright)
        {
            Number = number;
            Points = points;
            Upright = upright;
        }

        public int Number { get; }

        /// <summary>Along its way, from the middle of the floor.</summary>
        public Vector3[] Points { get; }
        public bool Upright { get; }
        public float Age { get; internal set; }

        /// <summary>How brightly it flares because it is about to cut (0 to 1).</summary>
        public float Flare { get; internal set; }

        /// <summary>How far somebody stands from under it.</summary>
        public float Away(Vector2 place)
        {
            float least = float.MaxValue;
            for (int i = 1; i < Points.Length; i++)
            {
                Vector2 a = new Vector2(Points[i - 1].x, Points[i - 1].z), b = new Vector2(Points[i].x, Points[i].z) - a;
                float t = b.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(place - a, b) / b.sqrMagnitude) : 0f;
                least = Mathf.Min(least, (place - a - b * t).sqrMagnitude);
            }

            return Mathf.Sqrt(least);
        }
    }

    /// <summary>A small lamp that burns for one of them.</summary>
    public sealed class KeeperLampFor
    {
        public KeeperLampFor(int number, int owner, Vector2 at, float burns, int flames)
        {
            Number = number;
            Owner = owner;
            At = at;
            Burns = Left = burns;
            Flames = flames;
        }

        public int Number { get; }

        /// <summary>Whom it burns for.</summary>
        public int Owner { get; }
        public Vector2 At { get; }
        public float Burns { get; }
        public float Left { get; internal set; }

        /// <summary>Flames round it that still have to be struck out.</summary>
        public int Flames { get; internal set; }

        /// <summary>It has just been struck, and drinks nothing for so long (s).</summary>
        public float Chokes { get; internal set; }

        /// <summary>It has been struck out and only glimmers. So long the other one has to follow, or it burns again (s).</summary>
        public float Dark { get; internal set; }

        /// <summary>Sips it has taken of its owner.</summary>
        public int Sips { get; internal set; }

        /// <summary>What is left of it, and of that player's own light (0 to 1).</summary>
        public float Share => Mathf.Clamp01(Left / Burns);
    }

    /// <summary>What he was when he did something: what his echo looks like that does it again.</summary>
    public enum KeeperSelfKind
    {
        /// <summary>The lantern on its chain, from the side: a blade holds it.</summary>
        Swing,

        /// <summary>The lantern from above: none does.</summary>
        Drop,

        /// <summary>The last cut of his dance with the hooks.</summary>
        Cut,
    }

    /// <summary>An echo of himself, which does once more what he has done in this fight, from where he did it.</summary>
    public sealed class KeeperSelf
    {
        public KeeperSelf(int number, KeeperSelfKind kind, int target, Vector2 at, float heading, float strikesAt)
        {
            Number = number;
            Kind = kind;
            TargetId = target;
            At = at;
            Heading = heading;
            StrikesAt = strikesAt;
        }

        public int Number { get; }
        public KeeperSelfKind Kind { get; }
        public int TargetId { get; }

        /// <summary>He struck like this with the hooks in his hands, and as large as he was with them; else with the pole.</summary>
        public bool HasHooks => Kind == KeeperSelfKind.Cut;
        public bool CanBeParried => Kind != KeeperSelfKind.Drop;
        public Vector2 At { get; internal set; }
        public float Heading { get; internal set; }

        /// <summary>How long it has been there, and when it strikes (s).</summary>
        public float Time { get; internal set; }
        public float StrikesAt { get; }
        public bool Struck { get; internal set; }
        public bool Broken { get; internal set; }
    }

    /// <summary>A ring of light that runs outward over the floor.</summary>
    public sealed class KeeperRing
    {
        internal readonly HashSet<int> Caught = new HashSet<int>();

        public KeeperRing(int number, Vector2 at, float reach)
        {
            Number = number;
            At = at;
            Reach = reach;
        }

        public int Number { get; }
        public Vector2 At { get; }

        /// <summary>It runs out to here (m).</summary>
        public float Reach { get; }
        public float Radius { get; internal set; }
    }

    /// <summary>An echo of one of the players, which strikes their own blow at them.</summary>
    public sealed class KeeperMirror
    {
        public KeeperMirror(int number, int player, Vector2 side, float strikesAt)
        {
            Number = number;
            Player = player;
            Side = side;
            StrikesAt = strikesAt;
        }

        public int Number { get; }
        public int Player { get; }

        /// <summary>The way from them to it.</summary>
        internal Vector2 Side { get; }
        internal Vector2 Aim { get; set; }

        /// <summary>In the time of the whole act (s).</summary>
        public float StrikesAt { get; }
        public Vector2 At { get; internal set; }
        public float Heading { get; internal set; }
        public bool Struck { get; internal set; }
        public bool Parried { get; internal set; }

        /// <summary>An echo of a player has struck it before it could strike: it is gone.</summary>
        public bool Broken { get; internal set; }
    }
}
