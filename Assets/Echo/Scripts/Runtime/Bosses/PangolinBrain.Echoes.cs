using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What a go of rolls looks like when echoes roll with it.</summary>
    public enum PangolinPair
    {
        /// <summary>It rolls alone.</summary>
        None,

        /// <summary>It comes straight through, and one beat later an echo crosses the same place on a way it has rolled before.</summary>
        Cross,

        /// <summary>It runs round the court along the edge, and echoes cross the middle meanwhile.</summary>
        Round,

        /// <summary>An echo runs round the edge as it did, and keeps everybody in; it comes straight.</summary>
        Ring,
    }

    /// <summary>
    /// The Kiln Pangolin and its echoes (N412). From its first stage on violet balls roll ways again which it has really rolled in this fight,
    /// never what is still to come (D68), and always one fixed beat apart from the real one. A parry sends one to pieces, and the pieces fly
    /// where the player looks: into the real one, which they fell or crack.
    /// </summary>
    public sealed partial class PangolinBrain
    {
        /// <summary>How long it rears up while its echoes step out of it (its waking clip from 46/30 s to the end).</summary>
        public const float SplitTime = 48 / 30f;

        /// <summary>From then on they step out, and so long it takes them (s).</summary>
        const float StepsAt = 0.35f, StepsFor = 0.9f;

        /// <summary>It remembers so many of its last ways, and none shorter than this (m).</summary>
        const int Remembers = 8;
        const float Shortest = 8f;

        /// <summary>Nearer to straight on or head-on than this (degrees) an echo hardly crosses; such a way counts as so many metres worse.</summary>
        const float Crosses = 30f, Along = 2.5f;

        /// <summary>For its tricks with echoes and its answers alone: all the others come as they would without them.</summary>
        readonly System.Random _mix;
        readonly PangolinEchoes _echoes;
        readonly PangolinBlades _echoBlades;
        readonly List<PangolinPath> _paths = new List<PangolinPath>();
        readonly List<(PangolinPath path, float waits)> _sending = new List<(PangolinPath, float)>();

        /// <summary>When something last struck each of them, and when an echo did.</summary>
        readonly Dictionary<int, float> _struckAt = new Dictionary<int, float>(), _echoedAt = new Dictionary<int, float>();

        /// <summary>Where its blades came down since it last began to throw, where they did the time before, and where violet ones shall stand.</summary>
        readonly List<Vector2> _landed = new List<Vector2>(), _spots = new List<Vector2>(), _stands = new List<Vector2>();

        /// <summary>The players of this step.</summary>
        IReadOnlyList<BossTarget> _party = new BossTarget[0];

        /// <summary>The way under way, the last one round the edge, and the one round the edge it is on now with how much of it is behind it (m).</summary>
        PangolinPath _leg, _ring, _runs;
        float _along;

        /// <summary>Rolled up, it waits so much longer for its echo.</summary>
        float _lingers;
        float _clock;

        /// <summary>The pieces of an echo are on their way to it: so long still, of so long in all, from there.</summary>
        float _pieces, _piecesFor;
        Vector2 _piecesFrom;
        PangolinPair _pair;
        int _goes, _nth, _doubles;
        float _splitHeading;
        bool _splits;

        /// <summary>The violet balls, and the violet blades.</summary>
        public PangolinEchoes Echoes => _echoes;
        public PangolinBlades EchoBlades => _echoBlades;

        /// <summary>How the go of rolls under way goes together with its echoes.</summary>
        public PangolinPair Pair => _pair;

        /// <summary>Set by its ground: so many small foes are about. With them there are never more than two extra bodies.</summary>
        public int Crowd { get; set; }

        /// <summary>So many echoes of it may roll at once: one after its first stage, two after the next.</summary>
        public int EchoRoom => Clever ? Mathf.Clamp(PangolinEchoes.Most - Crowd, 0, Stage) : 0;

        /// <summary>So many echoes of its body stand beside it, having just stepped out of it.</summary>
        public int Doubles => Phase == PangolinPhase.Split || Phase == PangolinPhase.Curl ? _doubles : 0;

        /// <summary>Which way they look.</summary>
        public float DoublesHeading => _splitHeading;

        /// <summary>Where each of them stands by now: the first to its right, the second to its left.</summary>
        public Vector2 DoubleAt(int index)
        {
            float gone = Phase == PangolinPhase.Split ? Mathf.SmoothStep(0f, 1f, (PhaseTime - StepsAt) / StepsFor) : 1f;
            Vector2 ahead = Way(_splitHeading), side = new Vector2(ahead.y, -ahead.x) * (index == 0 ? 1f : -1f);
            return _court.Inside(Position + side * (_config.StepsOut * gone), _config.EdgeKeep);
        }

        /// <summary>The pieces of an echo fly at it; where they are, how high up is the owner's affair.</summary>
        public bool PiecesFly => _pieces > 0f;
        public Vector2 PiecesAt => Vector2.Lerp(Position, _piecesFrom, _piecesFor > 0f ? _pieces / _piecesFor : 0f);

        /// <summary>How soon that violet ball reaches a player there; -1 for not at all.</summary>
        public float TimeToEcho(Vector3 player, int index) => _echoes.TimeTo(index, Flat(player));

        /// <summary>A violet ball goes to pieces.</summary>
        /// <param name="facing">The way the player looked who parried it. Null: an echo of a player broke it, and its pieces find the real one by themselves.</param>
        public void BreakEcho(int index, Vector2? facing = null)
        {
            if (!_echoes.IsSeen(index))
            {
                return;
            }

            Vector2 at = _echoes.At(index), to = Position - at;
            _echoes.Break(index);
            _between.Add(new PangolinEvent(PangolinEventKind.EchoBroken, at, index));
            if (to.magnitude > _config.PiecesReach || facing.HasValue && Vector2.Angle(facing.Value, to) > _config.PiecesAngle || !(IsOnItsFeet || Phase == PangolinPhase.Roll))
            {
                return;
            }

            _pieces = _piecesFor = Mathf.Max(0.05f, to.magnitude / _config.PiecesSpeed);
            _piecesFrom = at;
            _between.Add(new PangolinEvent(PangolinEventKind.PiecesFly, at, index));
        }

        /// <summary>A violet blade is parried, or an echo of a player broke it.</summary>
        public void BreakEchoBlade(int index)
        {
            if (index < _echoBlades.Count)
            {
                _echoBlades.Break(index);
            }
        }

        /// <summary>On its feet the pieces fell it for a moment; as a ball they count for one blow that struck it back, and burst it if it was ready.</summary>
        void StruckByPieces()
        {
            if (Phase == PangolinPhase.Roll && !_settles && !IsInAir)
            {
                _events.Add(new PangolinEvent(PangolinEventKind.PiecesStrike, Position));
                bool bursts = IsReady;
                Returns++;
                if (bursts)
                {
                    Burst(_events);
                }
                else
                {
                    _events.Add(new PangolinEvent(PangolinEventKind.Returned, Position, Returns));
                }
            }
            else if (IsOnItsFeet)
            {
                _events.Add(new PangolinEvent(PangolinEventKind.PiecesStrike, Position));
                Chain.End();
                SitBack(_config.EchoOpen);
            }
        }

        /// <summary>Whatever opens it breaks its echoes too.</summary>
        void LoseEchoes()
        {
            for (int i = 0; i < PangolinEchoes.Most; i++)
            {
                if (_echoes.IsSeen(i))
                {
                    _between.Add(new PangolinEvent(PangolinEventKind.EchoBroken, _echoes.At(i), i));
                }
            }

            _echoes.Clear();
            _echoBlades.Clear();
            _pieces = 0f;
            _doubles = 0;
        }

        void ForgetEchoes()
        {
            _echoes.Clear();
            _echoBlades.Clear();
            _paths.Clear();
            _sending.Clear();
            _struckAt.Clear();
            _echoedAt.Clear();
            _landed.Clear();
            _spots.Clear();
            _leg = _ring = _runs = null;
            _along = _lingers = _clock = _pieces = 0f;
            _goes = _nth = _doubles = 0;
            _pair = PangolinPair.None;
            _splits = false;
        }

        void TickEchoes(float dt, IReadOnlyList<BossTarget> players)
        {
            _clock += dt;
            _hits.RemoveAll(hit => hit.Blow == PangolinBlow.Blade && Lately(_echoedAt, hit.Id));
            foreach (PangolinHit hit in _hits)
            {
                _struckAt[hit.Id] = _clock;
            }

            _echoBlades.Floor = _blades.Floor;
            foreach (PangolinHit hit in _echoes.Tick(dt, _blades.Floor, players))
            {
                Catch(hit);
            }

            foreach (BladeHit hit in _echoBlades.Tick(dt, Position, players))
            {
                Catch(new PangolinHit(hit.Id, PangolinBlow.EchoBlade, hit.Push, hit.Blade));
            }

            foreach (int ball in _echoes.Formed)
            {
                _events.Add(new PangolinEvent(PangolinEventKind.EchoForms, _echoes.At(ball), ball));
            }

            foreach (int ball in _echoes.SetOff)
            {
                _events.Add(new PangolinEvent(PangolinEventKind.EchoSetsOff, _echoes.At(ball), ball));
            }

            if (_pieces > 0f)
            {
                _pieces -= dt;
                if (_pieces <= 0f)
                {
                    StruckByPieces();
                }
            }
        }

        bool Lately(Dictionary<int, float> when, int id) => when.TryGetValue(id, out float at) && _clock - at < _config.EchoApart;

        /// <summary>An echo never strikes somebody in the same moment as another echo or the real one, nor just before that one does.</summary>
        void Catch(in PangolinHit hit)
        {
            float comes = -1f;
            foreach (BossTarget player in _party)
            {
                if (player.Id == hit.Id)
                {
                    comes = Mathf.Max(TimeToBlow(player.Position), TimeToHeavy(player.Position));
                }
            }

            if (!Lately(_struckAt, hit.Id) && !(comes > 0f && comes < _config.EchoApart))
            {
                _struckAt[hit.Id] = _echoedAt[hit.Id] = _clock;
                _hits.Add(hit);
            }
        }

        // ---- They step out of it --------------------------------------------------------------------------------------------------

        void Split()
        {
            _splits = _follows = _angry = false;
            _speed = 0f;
            _doubles = EchoRoom;
            _splitHeading = Heading;

            // What everybody has just seen step out of it rolls with it at once. In its last part an echo runs round the edge, or, if it has
            // never run there itself, it does so now.
            _goes = Stage < 2 ? 0 : _ring != null ? 2 : 1;
            Enter(PangolinPhase.Split);
            _events.Add(new PangolinEvent(PangolinEventKind.StepsOut, Position, _doubles));
        }

        void TickSplit(float dt, IReadOnlyList<BossTarget> players)
        {
            if (PhaseTime < SplitTime)
            {
                return;
            }

            if (!Find(players, out _))
            {
                Next(players);
            }

            Curl();
        }

        // ---- Its rolls and theirs ---------------------------------------------------------------------------------------------------

        /// <summary>The way it has just rolled is worth remembering if it was long enough.</summary>
        void Remember()
        {
            if (_leg != null && _leg.Length >= Shortest)
            {
                if (_paths.Count >= Remembers)
                {
                    _paths.RemoveAt(0);
                }

                _paths.Add(_leg);
            }

            _leg = null;
        }

        /// <summary>A new go of rolls: which way they work together this time, one after the other.</summary>
        void PickPair()
        {
            _nth = 0;
            _pair = PangolinPair.None;
            if (EchoRoom > 0)
            {
                int turn = _goes++ % 3;
                _pair = turn == 0 ? PangolinPair.Cross : turn == 1 || _ring == null ? PangolinPair.Round : PangolinPair.Ring;
            }
        }

        /// <summary>With an echo at its side it comes plainly, so that the beat holds; only the last rolls of a go keep their tricks.</summary>
        PangolinTrick WithEchoes(PangolinTrick drawn)
        {
            _nth++;
            switch (_pair)
            {
                case PangolinPair.Cross:
                case PangolinPair.Ring:
                    return _legs > 0 ? PangolinTrick.None : drawn;
                case PangolinPair.Round when _nth == 2:
                    // It has just struck the edge, and runs on along it.
                    Vector2 off = Position - _court.Middle;
                    float far = Mathf.Lerp(_config.RoundLeast, _config.RoundMost, (float)_mix.NextDouble());
                    _runs = PangolinPath.Round(_court.Middle, off.magnitude, Toward(off), _mix.NextDouble() < 0.5 ? far : -far);
                    _along = 0f;
                    return PangolinTrick.Round;
                case PangolinPair.Round when _nth == 1:
                    return PangolinTrick.None;
                default:
                    return drawn;
            }
        }

        /// <summary>How fast it runs round the edge, and its echo after it.</summary>
        float RunsRound => Mathf.Min(Rolls * _config.RoundFaster, _config.FastestRoll);
        float Wide => _config.BallRadius + Touch;

        /// <summary>Sends echoes with its next roll. Returns how long that really waits, so that the beat between them is always the same.</summary>
        /// <param name="wait">How long it would wait without them (s).</param>
        float Accompany(float wait)
        {
            if (_pair == PangolinPair.None || !IsUp(_party, _targetId) || !_lastSeen.TryGetValue(_targetId, out Vector2 at))
            {
                return wait;
            }

            int free = EchoRoom - _echoes.Out;
            if (_pair == PangolinPair.Ring && free > 0 && !_echoes.Has(_ring) && (_legs > 0 || _nth == 1))
            {
                _echoes.Send(_ring, RunsRound, 0f, _config.RingForms);
                free--;
            }

            bool straight = _trick == PangolinTrick.None;
            if (!straight && _trick != PangolinTrick.Round)
            {
                return wait + GivesWay(at, wait);
            }

            // The beat counts from when it is at its target, or from when it sets off round the edge.
            float comes = wait + (straight ? Mathf.Max(0f, (at - Position).magnitude - Wide) / SetsOff : 0f), late = 0f;
            _sending.Clear();
            for (int i = 1; i <= free; i++)
            {
                PangolinPath path = Crossing(at, comes + _config.EchoBeat * i, wait, out float waits);
                if (path == null)
                {
                    break;
                }

                _sending.Add((path, waits));
                late = Mathf.Max(late, -waits);
            }

            late += GivesWay(at, wait + late);
            foreach ((PangolinPath path, float waits) in _sending)
            {
                _echoes.Send(path, Rolls, waits + late, _config.EchoForms);
            }

            return wait + late;
        }

        /// <summary>The way that leads best across a place at that time, among those it remembers; null if none does.</summary>
        /// <param name="due">When the echo shall be there (s from now).</param>
        /// <param name="wait">When the real one sets off.</param>
        /// <param name="waits">So long from now the echo has to begin to gather; below 0 the real one has to wait for it.</param>
        PangolinPath Crossing(Vector2 at, float due, float wait, out float waits)
        {
            PangolinPath best = null;
            float least = float.PositiveInfinity;
            waits = 0f;
            foreach (PangolinPath path in _paths)
            {
                if (_echoes.Has(path) || _sending.Exists(one => one.path == path))
                {
                    continue;
                }

                float along = path.Meets(at, Wide), off = 0f;
                if (along < 0f)
                {
                    off = path.Near(at, out along) - Wide;
                }

                float begins = due - along / Rolls - _config.EchoForms;
                if (begins < -_config.EchoLate || IsNearAnybody(path.Start, _config.EchoStart) || MeetsOthers(path, begins + _config.EchoForms, at, wait))
                {
                    continue;
                }

                float turn = Vector2.Angle(path.Way(along), at - Position), cost = off + (Mathf.Min(turn, 180f - turn) < Crosses ? Along : 0f);
                if (cost < least)
                {
                    least = cost;
                    best = path;
                    waits = begins;
                }
            }

            return best;
        }

        /// <summary>Somebody else than its target would have both at once.</summary>
        /// <param name="rolls">When the echo sets off on that way (s from now).</param>
        bool MeetsOthers(PangolinPath path, float rolls, Vector2 at, float wait)
        {
            foreach (BossTarget player in _party)
            {
                if (!player.Alive || player.Id == _targetId)
                {
                    continue;
                }

                Vector2 place = Flat(player.Position);
                float echo = path.Meets(place, Wide), real = Passes(place, at, wait);
                if (echo >= 0f && real >= 0f && Mathf.Abs(rolls + echo / Rolls - real) < _config.EchoApart)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>When its next roll, straight at a place or round the edge, comes past another one (s from now); -1 for never.</summary>
        float Passes(Vector2 place, Vector2 at, float wait)
        {
            if (_trick == PangolinTrick.Round)
            {
                float touches = _runs.Meets(place, Wide);
                return touches < 0f ? -1f : wait + touches / RunsRound;
            }

            Vector2 way = (at - Position).normalized, off = place - Position;
            float along = Vector2.Dot(off, way), room = Wide * Wide - (off.sqrMagnitude - along * along);
            return along <= 0f || room <= 0f ? -1f : wait + Mathf.Max(0f, along - Mathf.Sqrt(room)) / SetsOff;
        }

        /// <summary>So much longer it waits for echoes that are out already, so that it is at nobody's place in the same moment as one of them.</summary>
        float GivesWay(Vector2 at, float wait)
        {
            float longer = 0f;
            for (int i = 0; i < 6 && Clashes(at, wait + longer); i++)
            {
                longer += 0.15f;
            }

            return longer;
        }

        bool Clashes(Vector2 at, float wait)
        {
            foreach (BossTarget player in _party)
            {
                Vector2 place = Flat(player.Position);
                float real = player.Alive ? Passes(place, at, wait) : -1f;
                for (int i = 0; real >= 0f && i < PangolinEchoes.Most; i++)
                {
                    float echo = _echoes.TimeTo(i, place);
                    if (echo >= 0f && Mathf.Abs(echo - real) < _config.EchoApart)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        bool IsNearAnybody(Vector2 place, float room)
        {
            foreach (BossTarget player in _party)
            {
                if (player.Alive && (Flat(player.Position) - place).magnitude < room)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Along the edge, and at the end it brakes, spins, and comes with nothing more in mind.</summary>
        void TickRound(float dt, IReadOnlyList<BossTarget> players)
        {
            float left = _runs.Length - _along;
            if (left <= _speed * _speed / (2f * _config.Brakes))
            {
                if (!_brakes)
                {
                    Brake();
                }

                _speed = Mathf.Max(0f, _speed - _config.Brakes * dt);
            }

            float step = Mathf.Min(left, _speed * dt);
            Heading = Toward(_runs.Way(_along));
            if (_speed > Gentle && _grace <= 0f)
            {
                Bowl(players, step);
            }

            _along += step;
            Position = _runs.At(_along);
            Burn(step);
            if (left - step > 0.01f && _speed > 0.5f)
            {
                return;
            }

            _ring = _runs;
            if (!Find(players, out _))
            {
                Next(players);
            }

            _spinPick = Other(_spinPick, _config.SpinTimes.Length);
            Spin(_config.SpinTimes.Length > 0 ? _config.SpinTimes[_spinPick] : 0.5f);
        }

        // ---- Its blades and theirs --------------------------------------------------------------------------------------------------

        /// <summary>It begins to throw: where its blades lay the last time is what can be remembered now.</summary>
        void EchoesThrown()
        {
            _spots.Clear();
            _spots.AddRange(_landed);
            _landed.Clear();
        }

        /// <summary>
        /// As the real ones fly out, some of the last throw stand there again, rattle for as long as those do, and come home through the party:
        /// a beat after the real ones, and from the other side.
        /// </summary>
        void StandEchoBlades()
        {
            if (!Clever || Stage == 0)
            {
                return;
            }

            _stands.Clear();
            int count = _spots.Count, most = Stage > 1 ? _config.EchoBladesLate : _config.EchoBlades;
            for (int i = 0; i < count && _stands.Count < most; i++)
            {
                // Every other one first, so that they don't all lie on one side.
                Vector2 spot = _spots[i * 2 % count + (count % 2 == 0 && i * 2 >= count ? 1 : 0)];
                if ((spot - Position).magnitude > _config.EchoStart + 1f && !IsNearAnybody(spot, 1.2f))
                {
                    _stands.Add(spot);
                }
            }

            _spots.Clear();
            if (_stands.Count > 0)
            {
                _echoBlades.Stand(_stands, Position);
                _events.Add(new PangolinEvent(PangolinEventKind.EchoBlades, Position, _stands.Count));
            }
        }
    }
}
