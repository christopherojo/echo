using System.Collections.Generic;
using System.Linq;
using System.Text;
using Echo.Echoes;
using Echo.Mile;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    enum MileTask
    {
        /// <summary>Runs there; where the floor is missing on the way, jumps.</summary>
        Run,

        /// <summary>From an edge over to another, or from and to a moving piece of the road.</summary>
        Leap,

        /// <summary>Runs there and rolls under every snatcher on the way.</summary>
        Under,

        /// <summary>Leaves an echo to the lesson's snatchers, or follows their partner through.</summary>
        Decoy,

        /// <summary>Breaks the knot nearest to there and goes on behind it.</summary>
        Cut,

        /// <summary>The first player holds both hammers, the others wait beside them.</summary>
        Hold,

        /// <summary>Rings the bell.</summary>
        Ring,
    }

    /// <summary>One thing after another that the way asks for.</summary>
    sealed class MileLeg
    {
        public MileTask Task;

        /// <summary>Where one stands then.</summary>
        public Vector3 To;

        /// <summary>A leap's two edges.</summary>
        public Vector3 Off, Over;

        /// <summary>The moving pieces one leaps from and onto: their edges go with them. -1: none.</summary>
        public int OffPiece = -1, OnPiece = -1;
    }

    /// <summary>
    /// Somebody who runs along the Tangled Mile with the buttons a player has: the course, and the way through the stage before and behind it.
    /// It sees what a player sees (edges, moving pieces, what the snatchers and hammers do) and is never slow to see it, so its time is that of
    /// somebody who knows the course well. Whoever falls goes on from where they are put.
    /// </summary>
    sealed class MileRunner
    {
        /// <summary>It jumps so near to an edge (m), and calls its echo so long after that (s).</summary>
        const float Edge = 0.13f, PushesAfter = 0.36f;

        /// <summary>After so long at one thing it begins anew where it came from (s).</summary>
        const float Patience = 9f;

        /// <summary>So near is a partner who stands still in the way that one goes round them (m).</summary>
        const float GoesRound = 1.25f;

        /// <summary>Half as long as a moving piece is (m), and how long a jump onto one takes (s).</summary>
        const float HalfPiece = 1.8f, Flight = 0.5f;

        readonly TestControls _hands;
        readonly PlayerController _me;
        readonly EchoCaster _echoes;
        readonly bool _pushes;
        readonly MileCourse _course = Object.FindAnyObjectByType<MileCourse>();
        readonly RoadPieces _road = Object.FindAnyObjectByType<RoadPieces>();
        readonly TwoHammers _hammers = Object.FindAnyObjectByType<TwoHammers>();
        readonly RootKnot[] _knots = Object.FindObjectsByType<RootKnot>(FindObjectsSortMode.None);
        readonly RootSnatchers[] _snatchers = Object.FindObjectsByType<RootSnatchers>(FindObjectsSortMode.None);
        readonly EchoSpring[] _springs = Object.FindObjectsByType<EchoSpring>(FindObjectsSortMode.None);
        readonly Vector3[] _decks;
        readonly Vector3[] _deckSpeeds;
        readonly StringBuilder _splits = new StringBuilder();
        IReadOnlyList<MileLeg> _way = new MileLeg[0];
        Vector3 _from;
        int _now;
        int _frame;
        int _teleports;
        int _helps;
        int _called;
        float _since;
        float _air;
        float _level;
        float _blow;
        float _rests;
        bool _flies;
        bool _wantsPush;

        /// <param name="pushes">False for somebody who never uses an echo on the course.</param>
        public MileRunner(TestControls hands, PlayerController me, bool pushes = true)
        {
            (_hands, _me, _pushes) = (hands, me, pushes);
            _echoes = me.GetComponent<EchoCaster>();
            _helps = _echoes.Helps;
            _decks = Enumerable.Range(0, _road.Count).Select(_road.DeckAt).ToArray();
            _deckSpeeds = new Vector3[_decks.Length];
        }

        public bool IsThere => _now >= _way.Count;

        /// <summary>How often they were put back onto the road, and how often they stood somewhere and got no further.</summary>
        public int Falls { get; private set; }
        public int Stuck { get; private set; }
        public int Helps => _echoes.Helps - _helps;

        /// <summary>When each thing was done, on the course's clock.</summary>
        public string Splits => _splits.ToString();
        public string Told => IsThere ? "there" : $"at {At}, {_since:F1} s at thing {_now} ({_way[_now].Task} to {_way[_now].To}), {Falls} falls, {Stuck} times stuck, {_echoes.Charges.Parts} parts of echoes";

        Vector3 At => _me.transform.position;

        public void Take(params MileLeg[] way)
        {
            _way = way;
            _now = 0;
            _from = At;
            _teleports = _me.TeleportCount;
            _splits.Clear();
            Begin();
        }

        void Begin()
        {
            _since = 0f;
            _blow = -1f;
            _flies = false;
        }

        public void Tick(float dt)
        {
            _hands.Stick = Vector2.zero;
            _hands.Held = Act.None;
            _frame++;
            for (int i = 0; i < _decks.Length && dt > 0f; i++)
            {
                Vector3 deck = _road.DeckAt(i);
                _deckSpeeds[i] = (deck - _decks[i]) / dt;
                _decks[i] = deck;
            }

            if (IsThere || _me.IsDead || dt <= 0f)
            {
                return;
            }

            _since += dt;
            if (_me.TeleportCount != _teleports)
            {
                _teleports = _me.TeleportCount;
                Falls++;
                GoBack();
            }
            else if (_since > Patience)
            {
                Stuck++;
                Debug.Log($"[Mile] Player {_me.PlayerIndex + 1} got no further: {Told}; {Held}");
                GoBack();
                // Everything let go for a moment, as anybody does before they try again.
                return;
            }

            bool done = Does(_way[_now], dt);
            GoRoundPartner();
            BreakWhatBars(dt);
            if (done)
            {
                _splits.Append($" {(_course.RunOf(_me.PlayerIndex)?.Time ?? 0f):F1}");
                _now++;
                Begin();
            }
        }

        /// <summary>Two bodies don't pass through one another: round whoever stands still right before them, on the side the way leans to.</summary>
        void GoRoundPartner()
        {
            var way = new Vector3(_hands.Stick.x, 0f, _hands.Stick.y);
            foreach (PlayerController other in _me.Party)
            {
                if (other == null || other == _me || _flies || way == Vector3.zero || Level(other.Velocity).magnitude > 1f || Mathf.Abs(other.transform.position.y - At.y) > 1.2f)
                {
                    continue;
                }

                Vector3 to = Level(other.transform.position - At);
                if (to.magnitude < GoesRound && Vector3.Dot(to.normalized, way.normalized) > 0.5f)
                {
                    Vector3 aside = Vector3.Cross(Vector3.up, to.normalized);
                    Steer((Vector3.Dot(aside, way) < 0f ? -aside : aside) + way.normalized * 0.3f);
                }
            }
        }

        /// <summary>Crates and barrels stand about on the road (N433): one blow at whatever is right before them, and on.</summary>
        void BreakWhatBars(float dt)
        {
            _rests -= dt;
            var way = new Vector3(_hands.Stick.x, 0f, _hands.Stick.y);
            if (_rests > 0f || _flies || way == Vector3.zero || _hands.Held != Act.None || !_me.IsGrounded || _me.IsRolling || _me.IsAttacking)
            {
                return;
            }

            bool bars = Physics.OverlapSphere(At + Vector3.up * 0.6f + way.normalized * 0.8f, 0.55f, ~0, QueryTriggerInteraction.Ignore)
                .Select(one => one.GetComponentInParent<BreakableCrate>()).Any(one => one != null && !one.IsBroken);
            if (bars)
            {
                _hands.Held = Act.Light;
                _rests = 0.45f;
            }
        }

        /// <summary>What could keep them where they are, for the log.</summary>
        string Held
        {
            get
            {
                Transform view = Camera.main != null ? Camera.main.transform : _me.transform;
                string beside = string.Join(", ", Physics.OverlapCapsule(At + Vector3.up * 0.5f, At + Vector3.up * 1.4f, 0.6f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(one => !one.transform.IsChildOf(_me.transform)).Select(one => $"{(one.transform.parent != null ? one.transform.parent.name : "-")}/{one.name} {one.bounds.center} {one.bounds.size}"));
                return $"moves {_me.Velocity}, {(_me.IsGrounded ? "stands" : "in the air")}{(_me.IsRolling ? ", rolls" : "")}{(_me.IsStunned ? ", stunned" : "")}{(_me.IsAttacking ? ", strikes" : "")}"
                    + $"{(_me.IsRidingPlatform ? ", rides" : "")}{(_me.Holder != null ? ", held" : "")}{(_me.Load != null ? ", carries" : "")}{(_flies ? ", thinks it flies" : "")}, stick {_me.InputSource.Move} on {_me.InputSource.Devices.Count} devices"
                    + $"{(_me.InputSource.Scripted != null ? " (led)" : "")}{(GamePause.BlocksGameplayInput ? ", paused" : "")}, the camera looks {view.forward}, beside them: {(beside.Length > 0 ? beside : "nothing")}";
            }
        }

        /// <summary>To the last thing that begins near where they stand now.</summary>
        void GoBack()
        {
            float nearest = float.PositiveInfinity;
            for (int i = 0, last = _now; i <= last; i++)
            {
                if (i > 0 && _way[i - 1].OnPiece >= 0)
                {
                    continue;
                }

                float away = Vector3.Distance(At, i == 0 ? _from : _way[i - 1].To);
                if (away <= nearest)
                {
                    nearest = away;
                    _now = i;
                }
            }

            Begin();
        }

        bool Does(MileLeg leg, float dt)
        {
            switch (leg.Task)
            {
                case MileTask.Leap:
                    return Leap(leg, dt);
                case MileTask.Under:
                    Run(leg.To, dt);
                    RollUnder(leg.To);
                    return Away(leg.To) < 0.6f && !_flies;
                case MileTask.Decoy:
                    return Decoy(leg, dt);
                case MileTask.Cut:
                    return Cut(leg, dt);
                case MileTask.Hold:
                    return Hold(leg, dt);
                case MileTask.Ring:
                    return Ring(dt);
                default:
                    Run(leg.To, dt);
                    // Two can't stand on the same spot at the end.
                    return Away(leg.To) < (_now == _way.Count - 1 ? 1.3f : 0.6f) && !_flies;
            }
        }

        // ---- Running and jumping ---------------------------------------------------------------------------------------------

        static Vector3 Level(Vector3 way) => new Vector3(way.x, 0f, way.z);
        float Away(Vector3 place) => Level(place - At).magnitude;
        bool Has(int parts) => _echoes.Charges.Parts >= parts;
        static bool Floor(Vector3 at, float deep) => Physics.Raycast(at + Vector3.up * 0.6f, Vector3.down, 0.6f + deep, ~0, QueryTriggerInteraction.Ignore);

        void Steer(Vector3 way) => _hands.Stick = new Vector2(way.x, way.z).normalized;

        void Run(Vector3 to, float dt)
        {
            Vector3 way = Level(to - At);
            if (_flies)
            {
                Fly(to, dt);
                return;
            }

            if (way.magnitude > 0.25f)
            {
                Steer(way);
            }

            if (_me.IsGrounded && !_me.IsRolling && way.magnitude > 1.2f && !Floor(At + way.normalized * 0.5f, 1.3f))
            {
                TakeOff(pushed: false, At.y);
            }
        }

        void TakeOff(bool pushed, float level)
        {
            (_flies, _wantsPush, _level, _air) = (true, pushed, level, 0f);
            _hands.Held = Act.Jump;
        }

        /// <summary>In the air: on to there, slowing down in time, and with an echo's push if it was meant to be one or if they would fall short.</summary>
        void Fly(Vector3 to, float dt)
        {
            _air += dt;
            if (_air > 0.2f && _me.IsGrounded)
            {
                _flies = false;
                return;
            }

            Vector3 way = Level(to - At);
            float speed = Level(_me.Velocity).magnitude;
            bool tooShort = _pushes && _me.Velocity.y < 0f && At.y < _level + 0.3f && !Floor(At, 2.6f);
            bool calls = (_wantsPush || tooShort) && _air >= PushesAfter && _air < 1.2f && Has(1);
            _hands.Held = calls && _frame % 2 == 0 ? Act.Echo : _air < 0.32f ? Act.Jump : Act.None;
            if (calls || way.magnitude > speed * speed / 60f + 0.1f)
            {
                Steer(way);
            }

            _wantsPush &= _air < PushesAfter + 0.1f;
        }

        /// <summary>The edge of a moving piece on that side, as it will be in so many seconds.</summary>
        Vector3 EdgeOf(int piece, Vector3 side, float ahead) => _decks[piece] + _deckSpeeds[piece] * ahead + side * HalfPiece;

        bool Leap(MileLeg leg, float dt)
        {
            Vector3 to = leg.OnPiece >= 0 ? _decks[leg.OnPiece] : leg.To;
            Vector3 way = Level(to - (leg.OffPiece >= 0 ? _decks[leg.OffPiece] : leg.Off)).normalized;
            Vector3 off = leg.OffPiece >= 0 ? EdgeOf(leg.OffPiece, way, 0f) : leg.Off;
            Vector3 over = leg.OnPiece >= 0 ? EdgeOf(leg.OnPiece, -way, Flight) : leg.Over;
            if (_flies)
            {
                Fly(to, dt);
                // Whoever landed on the near side tries again.
                return !_flies && (leg.OnPiece >= 0 ? Away(_decks[leg.OnPiece]) < HalfPiece + 0.9f : Vector3.Dot(Level(At - over), way) > -0.6f);
            }

            float left = Vector3.Dot(off - At, way), wide = Level(over - off).magnitude, rise = over.y - At.y;
            bool plain = rise <= 1.05f && wide <= 3.5f - 0.5f * Mathf.Max(0f, rise);
            bool far = !plain && rise <= 1.6f && wide <= 7.2f - 0.6f * Mathf.Max(0f, rise) && (leg.OnPiece < 0 || wide > 2.6f);
            if (!plain && leg.OnPiece < 0 && leg.OffPiece < 0 && !Has(1))
            {
                Fetch(dt);
                return false;
            }

            bool goes = plain || far && Has(1) && (_pushes || leg.OnPiece < 0 && leg.OffPiece < 0);
            if (left <= Edge && goes && _me.IsGrounded)
            {
                Steer(way);
                TakeOff(far, over.y);
            }
            else if (left > 0.6f || goes)
            {
                // First into line with the leap, then straight at the edge.
                Steer(left > 1.2f ? off - At : way);
            }

            return false;
        }

        /// <summary>Without an echo: to the nearest spring, until there is one.</summary>
        void Fetch(float dt)
        {
            Vector3 spring = _springs.OrderBy(one => (one.transform.position - At).sqrMagnitude).First().transform.position;
            if (Away(spring) > 1.5f || _flies)
            {
                Run(spring, dt);
            }
        }

        // ---- What stands in the way ------------------------------------------------------------------------------------------

        bool Pressed => _frame % 6 < 3;

        void RollUnder(Vector3 to)
        {
            Vector3 way = Level(to - At).normalized;
            bool near = _snatchers.Any(pair => pair.IsOnCourse && Away(pair.Place) < 2.6f && Vector3.Dot(pair.Place - At, way) is > -0.7f and < 1.2f);
            if (near && Away(to) > 3.5f && !_flies && Pressed)
            {
                _hands.Held = Act.Roll;
            }
        }

        bool Decoy(MileLeg leg, float dt)
        {
            RootSnatchers roots = _snatchers.Single(one => !one.IsOnCourse);
            if (!roots.State.IsBarred)
            {
                Run(leg.To, dt);
                return Away(leg.To) < 0.6f;
            }

            Vector3 lane = Level(leg.To - roots.Place).normalized;
            float before = Vector3.Dot(roots.Place - At, lane), aside = (Level(roots.Place - At) - lane * before).magnitude;
            if (_blow < 0f)
            {
                if (!Has(1))
                {
                    Fetch(dt);
                }
                else if (before is > 2.2f and < 3.2f && aside < 0.9f && roots.State.Phase == SnatcherPhase.Open)
                {
                    (_blow, _called) = (0f, _echoes.Helps);
                }
                else
                {
                    Run(roots.Place - lane * 2.7f, dt);
                }

                return false;
            }

            _blow += dt;
            Steer(lane);
            _hands.Held = _me.IsRolling ? _echoes.Helps == _called ? Act.Echo : Act.None : _blow < 0.15f ? Act.Roll : Act.None;
            _blow = _blow > 1.2f ? -1f : _blow;
            return false;
        }

        bool Cut(MileLeg leg, float dt)
        {
            RootKnot knot = _knots.OrderBy(one => (one.Place - leg.To).sqrMagnitude).First();
            if (knot.State.IsBroken)
            {
                Run(leg.To, dt);
                // Two can't stand on the same spot at the end.
                return Away(leg.To) < (_now == _way.Count - 1 ? 1.3f : 0.6f);
            }

            Vector3 way = Level(knot.transform.forward).normalized;
            bool withEcho = !knot.IsOnCourse || _pushes && Has(2);
            if (_blow < 0f)
            {
                float before = Vector3.Dot(knot.Place - At, way), aside = (Level(knot.Place - At) - way * before).magnitude;
                if (withEcho && !Has(2))
                {
                    Fetch(dt);
                }
                else if (before is > 1f and < 2.3f && aside < 0.9f && _me.IsGrounded && !_me.IsAttacking)
                {
                    _blow = 0f;
                }
                else
                {
                    Run(knot.Place - way * 1.9f, dt);
                }

                return false;
            }

            // The blade goes back, and the echo strikes it.
            _blow += dt;
            if (_blow < 0.1f)
            {
                Steer(way);
            }

            _hands.Held = _blow < 0.07f || _blow >= 0.2f ? Act.None : withEcho && _blow >= 0.15f ? Act.Heavy | Act.Echo : Act.Heavy;
            _blow = _blow > 0.6f && !_me.IsAttacking ? -1f : _blow;
            return false;
        }

        bool Hold(MileLeg leg, float dt)
        {
            if (_hammers.IsOpen)
            {
                Run(leg.To, dt);
                return Away(leg.To) < 1.3f;
            }

            if (_me.PlayerIndex > 0)
            {
                Run(_hammers.Place + new Vector3(-1f, 0f, 3f), dt);
                return false;
            }

            bool raising = _hammers.State.Phase == HammerPhase.Raising;
            float left = _hammers.State.TimeToBlow;
            if (!raising && !Has(2))
            {
                Fetch(dt);
            }
            else if (Away(_hammers.Place) > 0.4f)
            {
                Run(_hammers.Place, dt);
            }
            else if (raising)
            {
                // Up with the blade, an echo takes that over, and up again for the other one.
                _hands.Held = left is > 0.85f and <= 1f || left is > 0.02f and <= 0.17f ? Act.Parry : left is > 0.6f and <= 0.72f ? Act.Echo : Act.None;
            }

            return false;
        }

        bool Ring(float dt)
        {
            if (!_course.IsRunning(_me.PlayerIndex))
            {
                return true;
            }

            if (Away(_course.BellAt) > 1.1f || _flies)
            {
                Run(_course.BellAt, dt);
            }

            _hands.Held |= Away(_course.BellAt) < 2f && _frame % 24 < 5 ? Act.Light : Act.None;
            return false;
        }
    }
}
