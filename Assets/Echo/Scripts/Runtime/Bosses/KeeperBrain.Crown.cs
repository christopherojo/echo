using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// Third part: he holds on to the moment. He floats and looks at somebody in the light in the middle of the hall: the lighthouse, a lamp
    /// that burns for one of them, his open hands, the lantern on its short chain. And he is the king: his foot comes down, and he leaps at
    /// them. When the last piece of it falls, it looks as if he were dead.
    /// </summary>
    public sealed partial class KeeperBrain
    {
        readonly List<KeeperLampFor> _lamps = new List<KeeperLampFor>();
        readonly Dictionary<int, float> _inBeam = new Dictionary<int, float>();
        readonly Dictionary<int, float> _against = new Dictionary<int, float>();
        readonly List<float> _turnsAt = new List<float>();
        KeeperAct _next;
        float _chase;
        float _beamRest;
        float _lampRest;
        float _graspRest;
        float _beamWay;
        float _undisturbed;
        int _lampsLit;
        int _lampNumber;
        int _flames;
        float _lampFeeds = 1f;
        bool _turnedBack;

        /// <summary>Where somebody is seen in the light.</summary>
        public Vector2 Outline => new Vector2(0f, 1.9f);

        /// <summary>How clearly (0 to 1).</summary>
        public float Clearness { get; private set; }

        /// <summary>How often the outline has grown clearer since he was last opened.</summary>
        public int ClearSteps { get; private set; }

        /// <summary>The way the first beam points (degrees, 0 toward +z), how fast it turns, and how many there are.</summary>
        public float BeamHeading { get; private set; }
        public float BeamSpeed { get; private set; }
        public int BeamCount => Together ? 2 : 1;

        /// <summary>How bright the lighthouse shines (0 to 1).</summary>
        public float BeamLight => Act == KeeperAct.BeamStart ? Mathf.Clamp01((Time - 0.4f) / 0.8f) * 0.35f : Act == KeeperAct.Beam ? 1f : Act == KeeperAct.BeamEnd ? 1f - Time / KeeperMoves.BeamEnd : 0f;

        /// <summary>
        /// The flames of the light he is using: of the lantern while it is a lighthouse, or of his open hands. Every blow on him puts one out,
        /// and with the last one he is open.
        /// </summary>
        public int Flames => Act == KeeperAct.BeamStart || Act == KeeperAct.Beam || Act == KeeperAct.Grasp && Time < KeeperMoves.HandsClose || IsStuck ? _flames : 0;

        /// <summary>With how many he began.</summary>
        public int FlamesLit { get; private set; }

        /// <summary>How much of the light he used last still burned at the end of it (0 to 1).</summary>
        public float FlamesShare => FlamesLit > 0 ? _flames / (float)FlamesLit : 1f;

        /// <summary>The lamps that burn for one of them.</summary>
        public IReadOnlyList<KeeperLampFor> Lamps => _lamps;

        /// <summary>One sip of a lamp, as a share of its owner's whole health.</summary>
        public float SipShare => _config.LampDrinks * _config.LampSip / (Together ? _config.LampTime : _config.LampTimeAlone);

        /// <summary>What is left of a player's own light while a lamp burns for them.</summary>
        public float LightOf(int player)
        {
            foreach (KeeperLampFor lamp in _lamps)
            {
                if (lamp.Owner == player)
                {
                    return lamp.Share;
                }
            }

            return 1f;
        }

        /// <summary>How strongly his hands draw them in (0 to 1).</summary>
        public float Pulling => Act == KeeperAct.Grasp && Time >= KeeperMoves.PullFrom && Time < KeeperMoves.HandsClose ? Mathf.Clamp01((Time - KeeperMoves.PullFrom) / 0.35f) : 0f;

        void ClearCrown()
        {
            _lamps.Clear();
            _inBeam.Clear();
            _against.Clear();
            _flames = FlamesLit = 0;
            _next = KeeperAct.BeamStart;
            _chase = _undisturbed = _beamRest = 0f;
            _lampRest = 6f;
            _graspRest = 4f;
            _lampsLit = 0;
            ClearSteps = 0;
            BeamSpeed = 0f;
        }

        void Disturbed()
        {
            _undisturbed = 0f;
            ClearSteps = 0;
        }

        /// <summary>As long as nobody disturbs him, somebody in the light grows clearer.</summary>
        void TickOutline(float dt)
        {
            if (Part != KeeperPart.Crown)
            {
                Clearness = Mathf.MoveTowards(Clearness, 0f, dt * 0.5f);
                return;
            }

            _beamRest -= dt;
            _lampRest -= dt;
            _graspRest -= dt;
            _undisturbed += Act == KeeperAct.Open || Act == KeeperAct.Rise ? 0f : dt;
            if (_undisturbed >= _config.OutlineTime && ClearSteps < _config.OutlineSteps)
            {
                _undisturbed = 0f;
                ClearSteps++;
            }

            float wanted = Act == KeeperAct.Rise && Time < KeeperMoves.RiseShreds ? 0f : Act == KeeperAct.Open ? 0.08f : 0.3f + 0.7f * ClearSteps / _config.OutlineSteps;
            Clearness = Mathf.MoveTowards(Clearness, wanted, dt * (Act == KeeperAct.Open ? 0.8f : 0.3f));
        }

        // ---- Between two attacks --------------------------------------------------------------------------------------------

        void StalkInTheAir(in BossTarget target, float dt)
        {
            if (LongestAlone > LeavesAlone && Wanted == null && !TakesHisTime)
            {
                _pause = Mathf.Min(_pause, 0.25f);
            }

            if (_pause > 0f && Chain.IsRunning)
            {
                Face(Flat(target), _config.CrownTurn, dt);
                StepTo(target, _config.DriftFast, 1.4f * Size, dt);
                return;
            }

            if (_pause > 0f)
            {
                // He drifts round whoever he sees there and hardly looks at them.
                Vector2 off = Position - Outline;
                Vector2 round = off.sqrMagnitude > 0.01f ? off.normalized : Vector2.down;
                Vector2 side = new Vector2(round.y, -round.x) * _sideWay;
                Walk((side + round * Mathf.Clamp(2.4f + Size - off.magnitude, -1f, 1f)) * (_config.DriftSpeed * 0.6f), dt);
                Face(Outline, _config.CrownTurn * 0.6f, dt);
                _next = NextInTheAir();
                _chase = 0f;
                return;
            }

            _chase += dt;
            Vector2 way;
            switch (_next)
            {
                case KeeperAct.BeamStart:
                    way = -Position;
                    if (way.magnitude < 0.12f)
                    {
                        StartBeam();
                        return;
                    }

                    Walk(way.normalized * Mathf.Min(_config.DriftFast, way.magnitude / dt), dt);
                    Face(Vector2.zero, _config.CrownTurn, dt);
                    return;
                case KeeperAct.LightLamp:
                    Face(Flat(target), _config.CrownTurn, dt);
                    if (Vector2.Angle(Forward, Flat(target) - Position) < 12f)
                    {
                        Attack(KeeperAct.LightLamp);
                    }

                    return;
                case KeeperAct.Grasp:
                    way = Between() - Position;
                    if (EnoughWithin(_config.PullReach - 1f))
                    {
                        _graspRest = 11f;
                        _against.Clear();
                        Kindle(_config.GraspFlames, _config.GraspFlamesAlone);
                        Attack(KeeperAct.Grasp);
                        return;
                    }

                    Walk(way.normalized * _config.DriftFast, dt);
                    Face(Between(), _config.CrownTurn, dt);
                    _next = _chase > 4f ? KeeperAct.Flail : _next;
                    return;
                case KeeperAct.Stomp:
                case KeeperAct.Pounce:
                    way = Flat(target) - Position;
                    Face(Flat(target), _config.CrownTurn, dt);
                    if (way.magnitude > (_next == KeeperAct.Stomp ? _config.Stomp.Reach - 2f : _config.PounceFar))
                    {
                        StepTo(target, _config.DriftFast, 1.4f * Size, dt);
                    }
                    else if (Vector2.Angle(Forward, way) < 30f)
                    {
                        Attack(_next);
                    }

                    return;
            }

            way = Flat(target) - Position;
            Face(Flat(target), _config.CrownTurn, dt);
            if (way.magnitude < 2.9f + Size && (way.magnitude < 0.8f * Size || Vector2.Angle(Forward, way) < 45f))
            {
                Attack(KeeperAct.Flail);
                return;
            }

            StepTo(target, _config.DriftFast, 1.4f * Size, dt);
        }

        KeeperAct NextInTheAir()
        {
            if (Wanted != null)
            {
                return Wanted.Value;
            }

            foreach (BossTarget player in _players)
            {
                if (player.Alive && _helper < 0 && _alone[player.Id] > LeavesAlone)
                {
                    TargetId = player.Id;
                    return KeeperAct.Flail;
                }
            }

            if ((HasRows || _next != KeeperAct.Flail) && _chase == 0f && Time > 0.05f)
            {
                return _next;
            }

            return PickInTheAir(0f) ?? KeeperAct.Flail;
        }

        /// <param name="far">How far off whoever he is after is, which only counts in a row (m).</param>
        KeeperAct? PickInTheAir(float far)
        {
            // While one of them is down there is no lamp and there are no hands: both are meant for everybody. The lighthouse stands in the middle: there he goes first.
            float drifts = _config.DriftFast;
            bool within = !Chain.IsRunning || EnoughWithin(_config.PullReach - 1f);
            return Pick((KeeperAct.Flail, Gets(far, 2.9f + Size, drifts) ? 1.6f : 0f), (KeeperAct.Pounce, Gets(far, _config.PounceFar, drifts) ? 1.5f : 0f), (KeeperAct.Stomp, Gets(far, _config.Stomp.Reach - 2f, drifts) ? 1.1f : 0f),
                (KeeperAct.BeamStart, !Chain.IsRunning && _beamRest <= 0f && _lamps.Count == 0 && LongestAlone < LeavesForTheLight ? 4f : 0f),
                (KeeperAct.LightLamp, !OneIsDown && !OwesOne && _lampRest <= 0f && _lamps.Count == 0 ? Last(4f) : 0f), (KeeperAct.Grasp, !OneIsDown && !OwesOne && within && _graspRest <= 0f && _lamps.Count == 0 ? Last(3f) : 0f));
        }

        /// <summary>How long the one he has left alone longest has been untouched (s).</summary>
        float LongestAlone
        {
            get
            {
                float longest = 0f;
                foreach (BossTarget player in _players)
                {
                    longest = Mathf.Max(longest, player.Alive ? _alone[player.Id] : 0f);
                }

                return longest;
            }
        }

        /// <summary>His hands get to all of them; of three or four to all but one, and after a while two are enough. Whoever is left out has his flames for themselves.</summary>
        bool EnoughWithin(float distance)
        {
            int within = 0;
            foreach (BossTarget player in _standing)
            {
                within += (Flat(player) - Position).magnitude <= distance ? 1 : 0;
            }

            return within >= (Beyond == 0 ? _standing.Count : _chase > 2f ? 2 : _standing.Count - 1);
        }

        void TickCrown(float dt)
        {
            bool found = TryFind(TargetId, out BossTarget target);
            switch (Act)
            {
                case KeeperAct.Rise:
                    if (Passed(KeeperMoves.RiseDropsHooks))
                    {
                        Say(KeeperEventKind.HooksDropped);
                    }

                    if (Passed(KeeperMoves.RiseShreds))
                    {
                        Say(KeeperEventKind.ShredsOn);
                    }

                    SayGrown();
                    if (Time >= KeeperMoves.Rise)
                    {
                        Stalk(0f);
                        _next = KeeperAct.BeamStart;
                        _pause = 0f;
                    }

                    break;
                case KeeperAct.BeamStart:
                    if (Time >= KeeperMoves.BeamStart)
                    {
                        Do(KeeperAct.Beam);
                        Say(KeeperEventKind.BeamLit);
                    }

                    break;
                case KeeperAct.Beam:
                    TickBeam(dt);
                    break;
                case KeeperAct.BeamEnd:
                    if (Time >= KeeperMoves.BeamEnd)
                    {
                        Rests();
                    }

                    break;
                case KeeperAct.LightLamp:
                    if (Passed(KeeperMoves.LampUp) && !OneIsDown)
                    {
                        LightLamps();
                    }

                    EndsAfter(KeeperMoves.LampUp, _config.LampAfter);
                    break;
                case KeeperAct.Grasp:
                    TickGrasp(dt);
                    break;
                case KeeperAct.Flail:
                    TickFlail(target, found, dt);
                    break;
                case KeeperAct.Stomp:
                    TickStomp(target, found, dt);
                    break;
                case KeeperAct.Pounce:
                    TickPounce(target, found, dt);
                    break;
                case KeeperAct.FalseEnd:
                    TickFalseEnd(dt);
                    break;
            }
        }

        // ---- The lighthouse -------------------------------------------------------------------------------------------------

        void StartBeam()
        {
            _beamRest = 15f;
            _turnedBack = false;
            Kindle(_config.BeamFlames, _config.BeamFlamesAlone);
            _inBeam.Clear();
            Position = Vector2.zero;
            // It lights up beside them, never on them.
            Vector2 way = Between();
            BeamHeading = Beyond > 0 ? BesideAll() : HeadingOf(way.sqrMagnitude > 0.01f ? way : Vector2.down) + (Together ? 90f : 150f);
            Heading = BeamHeading;
            _beamWay = Together ? _sideWay : -1f;
            BeamSpeed = 0f;
            _turnsAt.Clear();
            _turnsAt.Add((Together ? Mathf.Lerp(0.3f, 0.45f, Roll()) : Mathf.Lerp(0.55f, 0.7f, Roll())) * _config.BeamTime);
            if (Together && Roll() < 0.6f)
            {
                _turnsAt.Add(Mathf.Lerp(0.65f, 0.8f, Roll()) * _config.BeamTime);
            }

            Attack(KeeperAct.BeamStart);
        }

        /// <summary>How fast it turns at its fastest.</summary>
        public float BeamTurns => _config.BeamTurn * (1f + _config.BeamFaster * ClearSteps);

        void TickBeam(float dt)
        {
            float lead = 0f;
            foreach (float turn in _turnsAt)
            {
                if (Passed(turn))
                {
                    _beamWay = -_beamWay;
                    Say(KeeperEventKind.BeamTurned);
                }

                if (Time < turn && Time > turn - _config.BeamWarns)
                {
                    lead = -_beamWay * 42f;
                }
            }

            BeamSpeed = Mathf.MoveTowards(BeamSpeed, _beamWay * BeamTurns, 130f * dt);
            BeamHeading += BeamSpeed * dt;
            Heading = Mathf.MoveTowardsAngle(Heading, BeamHeading + lead, (Mathf.Abs(BeamSpeed) + 110f) * dt);
            foreach (BossTarget player in _players)
            {
                InBeam(player, dt);
            }

            if (Time >= _config.BeamTime)
            {
                // That was for all of them.
                TakesTurns(KeeperAct.BeamStart);
                Do(KeeperAct.BeamEnd);
            }
        }

        void InBeam(in BossTarget player, float dt)
        {
            Vector2 at = Flat(player) - Position;
            bool inside = false;
            for (int i = 0; i < BeamCount && player.Alive; i++)
            {
                Vector2 way = Way(BeamHeading + 180f * i);
                float along = Vector2.Dot(at, way);
                inside |= along > 0.6f && along <= _config.Beam.Reach && Mathf.Abs(Cross(way, at)) <= _config.BeamWidth * 0.5f + BodyReach;
            }

            float left = _inBeam.TryGetValue(player.Id, out float rest) ? rest - dt : 0f;
            if (inside && left <= 0f)
            {
                _alone[player.Id] = 0f;
                _hits.Add(new KeeperHit(player.Id, KeeperBlow.Beam, at.sqrMagnitude > 0.01f ? at.normalized : Forward));
                left = 0.9f;
            }

            _inBeam[player.Id] = left;
        }

        void Kindle(int together, int alone) => _flames = FlamesLit = Together ? ForAll(together) : alone;

        /// <summary>A blow on him while he uses his light: some of its flames go out, and with the last one all of it.</summary>
        bool PutOut(bool heavy)
        {
            if (Flames <= 0)
            {
                return false;
            }

            _flames = Mathf.Max(0, _flames - (heavy ? _config.HeavyPutsOut : 1));
            Say(KeeperEventKind.FlameOut, _flames);
            if (_flames == 0)
            {
                OpenUp(Act == KeeperAct.Grasp ? KeeperOpening.Grasp : Act == KeeperAct.Stamp ? KeeperOpening.Stuck : KeeperOpening.Beam);
            }
            else if (Act == KeeperAct.Beam && Together && !_turnedBack && _flames * 2 <= FlamesLit)
            {
                // Half of them are out, and he turns the light back against whoever walks along with it. His body goes first, as always.
                _turnedBack = true;
                _turnsAt.RemoveAll(turn => turn > Time && turn < Time + 2f);
                _turnsAt.Add(Time + _config.BeamWarns);
            }

            return true;
        }

        // ---- A lamp for you -------------------------------------------------------------------------------------------------

        void LightLamps()
        {
            _lampRest = 14f;
            _lampsLit++;
            if (Together && _lampsLit > 1)
            {
                foreach (BossTarget player in _standing)
                {
                    LightFor(player);
                }
            }
            else if (TryFind(TargetId, out BossTarget target) && target.Alive)
            {
                // The first time only one, so that they see what it is; for three or four one more.
                LightFor(target);
                if (Beyond > 0)
                {
                    LightFor(OtherThan(target.Id));
                }
            }

            // However many burn, together they never give him more than two of them would.
            _lampFeeds = Mathf.Min(1f, 2f / Mathf.Max(1, _lamps.Count));
            _lampsHoldTogether = _lamps.Count == 2 && Beyond == 0;
        }

        /// <summary>Two of them, in two corners of the hall, burn for each other: one alone can't be put out for good.</summary>
        bool _lampsHoldTogether;

        /// <summary>It hangs far from whoever it burns for, and from the other lamp.</summary>
        void LightFor(in BossTarget player)
        {
            Vector2 from = Flat(player), best = Vector2.zero;
            float most = float.MinValue;
            for (int i = 0; i < 24; i++)
            {
                Vector2 at = Vector2.ClampMagnitude(from + Way(i * 15f) * _config.LampAway, _radius - 2f);
                float worth = Mathf.Min((at - from).magnitude, _config.LampAway) * 2f + Mathf.Min((at - Position).magnitude, 5f);
                foreach (KeeperLampFor lamp in _lamps)
                {
                    worth += Mathf.Min((at - lamp.At).magnitude, 14f);
                }

                foreach (BossTarget other in _players)
                {
                    worth += other.Id != player.Id ? Mathf.Min((at - Flat(other)).magnitude, 9f) * 0.5f : 0f;
                }

                if (worth > most)
                {
                    most = worth;
                    best = at;
                }
            }

            var lit = new KeeperLampFor(_lampNumber++, player.Id, best, Together ? _config.LampTime : _config.LampTimeAlone, _config.LampFlames);
            _lamps.Add(lit);
            IsNotLeftAlone(player.Id);
            Say(KeeperEventKind.LampLit, best, lit.Number);
        }

        void TickLamps(float dt)
        {
            for (int i = _lamps.Count - 1; i >= 0; i--)
            {
                KeeperLampFor lamp = _lamps[i];
                if (OneIsDown || _players.Count > 2 && !Stands(lamp.Owner))
                {
                    // He burns nobody's light while one of two is down, and never that of somebody who lies there.
                    _lamps.RemoveAt(i);
                    Say(KeeperEventKind.LampOut, lamp.At, lamp.Number);
                    continue;
                }

                if (lamp.Dark > 0f)
                {
                    lamp.Dark -= dt;
                    if (lamp.Dark <= 0f)
                    {
                        // Nobody has put out the other one in time.
                        lamp.Dark = 0f;
                        lamp.Flames = Mathf.Max(1, _config.LampFlames - 1);
                        Say(KeeperEventKind.LampBurnsAgain, lamp.At, lamp.Number);
                    }

                    continue;
                }

                // Struck, it chokes for a moment and drinks nothing.
                if (lamp.Chokes > 0f)
                {
                    lamp.Chokes -= dt;
                    continue;
                }

                // It drinks of its owner as long as it burns. What it has drunk is his in the end.
                lamp.Left -= dt;
                if (lamp.Burns - lamp.Left >= (lamp.Sips + 1) * _config.LampSip)
                {
                    lamp.Sips++;
                    _hits.Add(new KeeperHit(lamp.Owner, KeeperBlow.Lamp, Vector2.zero));
                }

                if (lamp.Left <= 0f)
                {
                    _lamps.RemoveAt(i);
                    PieceLeft = Pieces > 0 ? Mathf.Min(1f, PieceLeft + _config.LampFeedsHim * _lampFeeds) : 0f;
                    Say(KeeperEventKind.LampBurnt, lamp.At, lamp.Number);
                }
            }
        }

        /// <summary>Anybody's blow puts out one of its flames, a heavy one more. When the last lamp goes out, so does his own light: he is open.</summary>
        public bool StrikeLamp(int number, bool heavy)
        {
            KeeperLampFor lamp = _lamps.Find(one => one.Number == number);
            if (lamp == null || Stage != KeeperStage.Fight || lamp.Dark > 0f)
            {
                return false;
            }

            lamp.Flames = Mathf.Max(0, lamp.Flames - (heavy ? _config.HeavyPutsOut : 1));
            lamp.Chokes = _config.LampChokes;
            if (lamp.Flames > 0)
            {
                Say(KeeperEventKind.LampStruck, lamp.At, number);
                return true;
            }

            KeeperLampFor other = _lampsHoldTogether ? _lamps.Find(one => one != lamp) : null;
            if (other != null && other.Dark <= 0f)
            {
                lamp.Dark = _config.LampGlimmers;
                Say(KeeperEventKind.LampDims, lamp.At, number);
                return true;
            }

            if (other != null)
            {
                _lamps.Remove(other);
                Say(KeeperEventKind.LampOut, other.At, other.Number);
            }

            _lamps.Remove(lamp);
            Say(KeeperEventKind.LampOut, lamp.At, number);
            if (_lamps.Count == 0 && Act != KeeperAct.Open)
            {
                OpenUp(KeeperOpening.Lamp);
            }

            return true;
        }

        /// <summary>Whoever stands nearest to a lamp that burns, or -1: he goes for them.</summary>
        int ClosestToALamp()
        {
            int closest = -1;
            float least = _config.LampGuards;
            foreach (KeeperLampFor lamp in _lamps)
            {
                foreach (BossTarget player in _players)
                {
                    float far = (Flat(player) - lamp.At).magnitude;
                    if (player.Alive && far < least)
                    {
                        least = far;
                        closest = player.Id;
                    }
                }
            }

            return closest;
        }

        // ---- His hands ------------------------------------------------------------------------------------------------------

        void TickGrasp(float dt)
        {
            if (OneIsDown)
            {
                Stalk(0f);
                return;
            }

            Face(Between(), _config.CrownTurn * 0.3f, dt);
            if (Passed(KeeperMoves.PullFrom))
            {
                Say(KeeperEventKind.Pulls);
            }

            if (Pulling > 0f)
            {
                foreach (BossTarget player in _players)
                {
                    DrawIn(player, dt);
                }
            }

            if (Passed(KeeperMoves.HandsClose))
            {
                Say(KeeperEventKind.HandsClosed);
            }

            if (During(new Vector2(KeeperMoves.HandsClose, KeeperMoves.HandsClosed)))
            {
                foreach (BossTarget player in _players)
                {
                    if (Reaches(player, _config.Hands.Reach, 180f))
                    {
                        Catch(player, KeeperBlow.Hands, 0, Flat(player) - Position);
                    }
                }
            }

            EndsAfter(KeeperMoves.HandsClosed, _config.Hands.After);
        }

        void DrawIn(in BossTarget player, float dt)
        {
            Vector2 way = Position - Flat(player);
            float far = way.magnitude;
            if (!player.Alive || far > _config.PullReach || far < 0.01f)
            {
                return;
            }

            way /= far;
            // Only what they do themselves counts as running against it.
            if (Vector2.Dot(_step[player.Id], -way) > 2f * dt)
            {
                float time = (_against.TryGetValue(player.Id, out float before) ? before : 0f) + dt;
                if (time >= 0.5f)
                {
                    time -= 0.5f;
                    _hits.Add(new KeeperHit(player.Id, KeeperBlow.Pull, way));
                }

                _against[player.Id] = time;
            }

            Pull(player.Id, way * Mathf.Min(_config.PullSpeed * Pulling * dt, Mathf.Max(0f, far - 1.35f * Size)));
        }

        // ---- The lantern on its short chain ---------------------------------------------------------------------------------

        void TickFlail(in BossTarget target, bool found, float dt)
        {
            // He comes after them, but stands still for each stroke: it falls where he looked just before, and in one moment.
            float left = NextStroke;
            if (found && left > KeeperMoves.FlailSets)
            {
                Face(Flat(target), Time < 0.4f ? _config.CrownTurn : FlailTurn, dt);
            }

            if (found && left > KeeperMoves.FlailPlants && Time > FlailWaits)
            {
                StepTo(target, FlailSpeed, 1.3f * Size, dt);
            }

            float[] strokes = KeeperMoves.Flail;
            for (int i = 0; i < strokes.Length; i++)
            {
                if (!Passed(strokes[i]))
                {
                    continue;
                }

                Say(KeeperEventKind.Came, i);
                foreach (BossTarget player in _players)
                {
                    if (Reaches(player, _config.Flail.Reach, 85f))
                    {
                        Catch(player, KeeperBlow.Flail, i, Flat(player) - Position);
                    }
                }
            }

            if (_breaksAfter >= 0 && Time >= strokes[_breaksAfter] + 0.14f)
            {
                // The same strokes, and suddenly they are something else: his foot, or he is in the air.
                KeeperAct instead = _breaksAfter == 1 ? KeeperAct.Stomp : KeeperAct.Pounce;
                _breaksAfter = -1;
                LinksTo(instead);
                return;
            }

            EndsAfter(strokes[strokes.Length - 1], _config.Flail.After);
        }

        const float FlailWaits = 0.3f;
        float FlailTurn => _config.CrownTurn * 0.7f;
        float FlailSpeed => Together ? _config.FlailSpeed : _config.FlailSpeedAlone;

        /// <summary>Until the next stroke (s); less than nothing after the last one.</summary>
        float NextStroke
        {
            get
            {
                foreach (float stroke in KeeperMoves.Flail)
                {
                    if (stroke > Time)
                    {
                        return stroke - Time;
                    }
                }

                return -1f;
            }
        }

        // ---- The king leaps at them -----------------------------------------------------------------------------------------

        /// <summary>Where he lands if he leaps from there at somebody there: the lantern before them.</summary>
        Vector2 PounceTo(Vector2 from, Vector2 aim)
        {
            Vector2 way = aim - from;
            return Kept(from + way.normalized * Mathf.Clamp(way.magnitude - 1.2f * Size, 0f, _config.PounceFar));
        }

        /// <summary>Where they will be soon if they only go on.</summary>
        Vector2 PounceAim(in BossTarget target) => Flat(target) + Vector2.ClampMagnitude(_going.TryGetValue(target.Id, out Vector2 going) ? going * _config.PounceLeads : Vector2.zero, 3f);

        /// <summary>Where the lantern strikes when he lands there: as far before his feet as it swings out.</summary>
        Vector2 PounceStrikes(Vector2 from, Vector2 aim) => PounceTo(from, aim) + (aim - from).normalized * (PounceAhead * Size);

        /// <summary>For a man of his size of the first part (m).</summary>
        const float PounceAhead = 1.19f;

        void TickPounce(in BossTarget target, bool found, float dt)
        {
            if (found && Time < KeeperMoves.PounceAims)
            {
                _aim = PounceAim(target);
                Face(_aim, _config.CrownTurn, dt);
            }

            if (Time < KeeperMoves.PounceUp)
            {
                _leapFrom = Position;
            }
            else if (Time < KeeperMoves.PounceAt)
            {
                Position = Vector2.Lerp(_leapFrom, PounceTo(_leapFrom, _aim), (Time - KeeperMoves.PounceUp) / (KeeperMoves.PounceAt - KeeperMoves.PounceUp));
            }

            if (Passed(KeeperMoves.PounceUp))
            {
                Say(KeeperEventKind.LeapsUp, Position, 0);
            }

            if (Passed(KeeperMoves.PounceAt))
            {
                Position = PounceTo(_leapFrom, _aim);
                Vector2 strikes = PounceStrikes(_leapFrom, _aim);
                Say(KeeperEventKind.Lands, strikes, 0);
                foreach (BossTarget player in _players)
                {
                    if (player.Alive && (Flat(player) - strikes).magnitude <= _config.Pounce.Reach + BodyReach)
                    {
                        Catch(player, KeeperBlow.Pounce, 0, Flat(player) - Position);
                    }
                }
            }

            if (Passed(KeeperMoves.PounceAt + KeeperMoves.PounceSticks) && _caught.Count == 0 && !Chain.GoesOn)
            {
                // All that weight into the empty floor: they got out of its way, and now it is their turn. In the middle of a row he is up again at once.
                OpenUp(KeeperOpening.Missed);
                return;
            }

            EndsAfter(KeeperMoves.PounceAt, _config.Pounce.After);
        }

        float TimeToPounce(Vector2 place)
        {
            float left = KeeperMoves.PounceAt - Time;
            Vector2 aim = Time < KeeperMoves.PounceAims && TryFind(TargetId, out BossTarget target) ? PounceAim(target) : _aim, from = Time < KeeperMoves.PounceUp ? Position : _leapFrom;
            return left > 0f && (place - PounceStrikes(from, aim)).magnitude <= _config.Pounce.Reach + BodyReach ? left : -1f;
        }

        // ---- It looks like the end ------------------------------------------------------------------------------------------

        /// <summary>The last piece of the third part is gone. Nobody can know that there is more to come.</summary>
        void SeemsOver()
        {
            Chain.End();
            BreakSelf();
            ClearCrown();
            ClearEcho();
            _givesWay = Vector2.zero;
            _temper.Clear();
            Do(KeeperAct.FalseEnd);
            Say(KeeperEventKind.SeemsOver);
        }

        void TickFalseEnd(float dt)
        {
            if (Passed(KeeperMoves.GoesDark))
            {
                Say(KeeperEventKind.GoesDark);
            }

            if (Passed(KeeperMoves.HeartAt) || Passed(KeeperMoves.HeartAt + KeeperMoves.HeartAgain))
            {
                Say(KeeperEventKind.HeartBeats, Time < KeeperMoves.HeartAt + KeeperMoves.HeartAgain ? 0 : 1);
            }

            // The lamps round the hall go back to what they were, as they do when all of it is over; and then they turn again.
            LampsTurned = Mathf.MoveTowards(LampsTurned, Time > KeeperMoves.GoesDark && Time < KeeperMoves.HeartAt ? 0f : 1f, dt / 1.6f);
            if (Passed(KeeperMoves.PulledAt))
            {
                TearsHimself();
                Say(KeeperEventKind.PulledUp);
            }

            if (Time > KeeperMoves.PulledAt + 0.5f)
            {
                Heading = Mathf.Repeat(Mathf.MoveTowardsAngle(Heading, ManHeading, 130f * dt), 360f);
            }

            if (Time >= KeeperMoves.FalseEnd)
            {
                LampsTurned = 1f;
                NextPart();
            }
        }

        // ---- To be seen -----------------------------------------------------------------------------------------------------

        /// <summary>Seconds until a blow that can be parried reaches somebody there, or -1.</summary>
        public float TimeToBlow(int id, Vector2 place)
        {
            float soonest = OwnBlow(id, place);
            foreach (KeeperPast past in _pasts)
            {
                float left = past.TimeToBlow(place, id);
                soonest = left > 0f && (soonest < 0f || left < soonest) ? left : soonest;
            }

            float own = TimeToSelf(id, place, heavy: false);
            return own > 0f && (soonest < 0f || own < soonest) ? own : soonest;
        }

        /// <summary>And of his own weapons only, without any echoes.</summary>
        public float OwnBlow(int id, Vector2 place)
        {
            // In the attack's own time, which may run faster than theirs.
            float left = Held(NextBlow(id, place));
            return left > 0f ? left / Pace : left;
        }

        float NextBlow(int id, Vector2 place)
        {
            Vector2 off = place - Position;
            float far = off.magnitude;
            switch (Act)
            {
                case KeeperAct.Swing:
                case KeeperAct.SwingBack:
                    if (far > _config.Lantern.Reach + BodyReach || far < _config.Inside)
                    {
                        return -1f;
                    }

                    float bearing = Mathf.DeltaAngle(Heading, HeadingOf(off));
                    Vector2 span = KeeperMoves.LanternFrames(Act);
                    float first = KeeperMoves.Bearing(KeeperMoves.Lantern(Act, span.x)), sign = Mathf.Sign(KeeperMoves.Bearing(KeeperMoves.Lantern(Act, span.y)) - first);
                    if ((first - bearing) * sign > Mathf.Atan2(0.3f, far) * Mathf.Rad2Deg)
                    {
                        // Beside or behind him, where the lantern doesn't come past.
                        return -1f;
                    }

                    for (float t = Time; t < Time + 1.4f; t += 1f / 60f)
                    {
                        float frame = KeeperMoves.LanternFrame(Act, t, _config.SwingPace, _config.LanternBehind);
                        if (frame > span.y)
                        {
                            return -1f;
                        }

                        if (frame >= span.x && (KeeperMoves.Bearing(KeeperMoves.Lantern(Act, frame)) - bearing) * sign >= 0f)
                        {
                            return t - Time;
                        }
                    }

                    return -1f;
                case KeeperAct.Prod:
                    return WillReach(place, _config.Prod.Reach * Size, _config.ProdWide + 6f, 0f, 0f, 60f) ? KeeperMoves.ProdFrom - Time : -1f;
                case KeeperAct.Cast:
                    return (place - _aim).magnitude <= _config.CastHalf + BodyReach + 0.15f ? KeeperMoves.CastLands - Time : -1f;
                case KeeperAct.Both:
                case KeeperAct.Fetch:
                    float soonest = -1f;
                    foreach (Hook hook in _hooks)
                    {
                        float left = hook.LandsAt - Time;
                        if (hook.Id == id && left > 0f && (soonest < 0f || left < soonest))
                        {
                            soonest = left;
                        }
                    }

                    return soonest;
                case KeeperAct.Dance:
                    return TimeToCut(id, place);
                case KeeperAct.Flail:
                    if (_breaksAfter >= 0 && Time >= KeeperMoves.Flail[_breaksAfter])
                    {
                        return -1f;
                    }

                    float stroke = NextStroke, runs = Mathf.Max(0f, stroke - KeeperMoves.FlailPlants - Mathf.Max(0f, FlailWaits - Time));
                    return stroke > 0f && WillReach(place, _config.Flail.Reach * Size, 85f, FlailSpeed * runs / Pace, 1.3f * Size, FlailTurn * Mathf.Max(0f, stroke - KeeperMoves.FlailSets) / Pace) ? stroke : -1f;
                case KeeperAct.Reap:
                    return TimeToReap(id, off);
                case KeeperAct.Mirror:
                    return TimeToMirror(id);
                default:
                    return -1f;
            }
        }
    }
}
