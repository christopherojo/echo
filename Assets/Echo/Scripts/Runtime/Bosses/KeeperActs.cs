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

        /// <summary>On his knees. Nothing more comes from him, and no blow does anything.</summary>
        Vigil,

        /// <summary>He opens his hands.</summary>
        LettingGo,

        /// <summary>The crown lies on the floor.</summary>
        Over,
    }

    public enum KeeperPart
    {
        Pole,
        Hooks,
        Crown,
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

        /// <summary>One of them is down: he lights the other one the way.</summary>
        Guide,
        Kneel,
        KneelHold,
        LetGo,
        LetGoHold,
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
    }

    public enum KeeperBlow
    {
        Pole,
        Lantern,
        Drop,
        Prod,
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

        /// <summary>Their lamp has burnt down.</summary>
        Lamp,
    }

    /// <summary>What became of a blow on him.</summary>
    public enum KeeperAnswer
    {
        /// <summary>Nothing: the sword goes past.</summary>
        Past,
        Rang,

        /// <summary>From above, into the points of the crown.</summary>
        Points,

        /// <summary>From the side or behind, a little of it.</summary>
        Grazed,
        Cut,

        /// <summary>It counts for something else than his health: the lantern of the lighthouse, his open hands.</summary>
        Touched,
    }

    /// <summary>A player caught by one of his blows.</summary>
    public readonly struct KeeperHit
    {
        public readonly int Id;
        public readonly KeeperBlow Blow;

        /// <summary>The way it pushes them (x, z).</summary>
        public readonly Vector2 Push;

        public KeeperHit(int id, KeeperBlow blow, Vector2 push)
        {
            Id = id;
            Blow = blow;
            Push = push;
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

        /// <summary>One of the two has struck the lantern.</summary>
        BeamStruck,
        LampLit,
        LampStruck,

        /// <summary>Whoever it burns for has struck it: that does nothing.</summary>
        LampRefused,
        LampOut,
        LampBurnt,
        Pulls,
        HandsClosed,
        Kneels,

        /// <summary>Both have stood beside him.</summary>
        Eased,
        LanternShut,
        CrownDown,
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
        public KeeperLampFor(int number, int owner, Vector2 at, float burns)
        {
            Number = number;
            Owner = owner;
            At = at;
            Burns = Left = burns;
        }

        public int Number { get; }

        /// <summary>Whom it burns for.</summary>
        public int Owner { get; }
        public Vector2 At { get; }
        public float Burns { get; }
        public float Left { get; internal set; }
        public int Blows { get; internal set; }

        /// <summary>What is left of it, and of that player's own light (0 to 1).</summary>
        public float Share => Mathf.Clamp01(Left / Burns);
    }
}
