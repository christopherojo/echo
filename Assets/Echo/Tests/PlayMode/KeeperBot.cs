using System;
using Echo.Bosses;
using Echo.Echoes;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Somebody who fights the Lantern Keeper with a controller and only sees what can be seen: what he does and since when. How often they
    /// miss it, and by how much they mistime a parry, is what makes them good.
    /// </summary>
    sealed class KeeperBot
    {
        public enum Way
        {
            Plays,

            /// <summary>Only jumps and strikes down on him.</summary>
            JumpingHeavies,

            /// <summary>Only runs up to him and strikes, light, light, light.</summary>
            LightCombo,
        }

        readonly TestControls _hands;
        readonly PlayerController _me;
        readonly PlayerController _other;
        readonly KeeperFight _fight;
        readonly EchoCaster _caster;
        readonly int _id;
        readonly float _slips;
        readonly float _off;
        readonly float _late;
        readonly Way _way;
        readonly System.Random _random;

        KeeperAct _act;
        int _times;
        bool _answers = true;
        float _error;
        int _tap;
        Echo.Tests.PlayMode.Act _tapped;
        float _rests;
        float _side = 1f;
        bool _sends;
        bool _records;

        /// <param name="slips">How often something isn't answered at all (0 to 1).</param>
        /// <param name="off">By how much a parry is mistimed (s, one standard deviation).</param>
        /// <param name="late">How long it takes them to see that he does something else (s).</param>
        public KeeperBot(KeeperFight fight, TestControls hands, PlayerController me, PlayerController other, int id, float slips, float off, float late, Way way, int seed)
        {
            (_fight, _hands, _me, _other, _id, _slips, _off, _late, _way) = (fight, hands, me, other, id, slips, off, late, way);
            _caster = me.GetComponent<EchoCaster>();
            _random = new System.Random(seed * 31 + id);
            _side = id == 0 ? 1f : -1f;
        }

        KeeperBrain He => _fight.Brain;
        Vector2 Me => Flat(_me.transform.position);
        Vector2 Other => Flat(_other.transform.position);
        Vector2 Flat(Vector3 at) => new Vector2(at.x - _fight.Middle.x, at.z - _fight.Middle.z);
        float Far => (Me - He.Position).magnitude;
        bool Alone => _other == null;
        Vector2 Off(float ahead, float right) => He.Position + He.Forward * ahead + He.Right * right;
        static Vector2 Turned(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));

        float Noise()
        {
            double a = 1.0 - _random.NextDouble(), b = _random.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(a)) * Math.Cos(2.0 * Math.PI * b));
        }

        // ---- Hands ----------------------------------------------------------------------------------------------------------

        /// <summary>A high jump: the button is held.</summary>
        void Leap()
        {
            if (_tap <= 3)
            {
                _tapped = Act.Jump;
                _tap = 19;
            }
        }

        void Press(Act act)
        {
            if (_tap <= 0)
            {
                _tapped = act;
                _tap = 6;
            }
        }

        void Go(Vector2 place, float near = 0.25f)
        {
            Vector2 way = place - Me;
            _hands.Stick = way.magnitude > near ? way.normalized * Mathf.Clamp01(way.magnitude * 1.6f) : Vector2.zero;
        }

        void Lean(Vector2 place)
        {
            Vector2 way = place - Me;
            _hands.Stick = way.sqrMagnitude > 0.01f ? way.normalized * 0.4f : Vector2.zero;
        }

        /// <summary>Turns there and stays where they are: the stick goes back as soon as they look that way.</summary>
        void LooksAt(Vector2 place) => _hands.Stick = KeeperHands.Turns(_me, place - Me);

        public void Think(float dt)
        {
            _hands.Held = Act.None;
            _hands.Stick = Vector2.zero;
            if (_tap > 0)
            {
                _tap--;
                _hands.Held = _tap >= 3 ? _tapped : Act.None;
            }

            if (_me.IsDead)
            {
                return;
            }

            if (He.Act != _act || He.Times(He.Act) != _times)
            {
                _act = He.Act;
                _times = He.Times(_act);
                _answers = _random.NextDouble() >= _slips;
                _error = Noise() * _off;
                _side = _random.NextDouble() < 0.5 ? 1f : -1f;
            }

            if (_way == Way.JumpingHeavies)
            {
                Go(He.Position, 0.5f);
                Press(Far < 2.4f && _me.IsGrounded ? Act.Jump : !_me.IsGrounded ? Act.Heavy : Act.None);
                return;
            }

            if (_way == Way.LightCombo)
            {
                Go(He.Position, 1.1f);
                if (Far < 2f)
                {
                    Press(Act.Light);
                }

                return;
            }

            _rests -= dt;
            if (Jumps() || Helps() || Foe())
            {
                return;
            }

            if (He.Stage != KeeperStage.Fight)
            {
                Go(Off(4f, _id == 0 ? 1.5f : -1.5f));
                return;
            }

            if (He.Time < _late && He.Act != KeeperAct.Stalk)
            {
                LooksAt(He.Position);
                return;
            }

            if (Leaves() || Dodges() || HisEcho())
            {
                return;
            }

            Fight();
        }

        /// <summary>Over every ring that comes.</summary>
        bool Jumps()
        {
            foreach (KeeperRing ring in He.Rings)
            {
                float comes = ((Me - ring.At).magnitude - ring.Radius) / _fight.Config.RingSpeed + _error;
                if (_answers && comes > 0.03f && comes < 0.25f && _me.IsGrounded)
                {
                    Leap();
                    return true;
                }
            }

            return false;
        }

        /// <summary>Out from under whatever comes down.</summary>
        bool Leaves()
        {
            Vector2 off = Me - He.ShadowAt;
            if (He.Act == KeeperAct.Leap)
            {
                // There is only time for a roll, as soon as they have seen it.
                if (_answers && He.ShadowDark > 0f && off.magnitude < _fight.Config.Leap.Reach + 0.6f)
                {
                    _hands.Stick = off.sqrMagnitude > 0.01f ? off.normalized : Turned(_side * 90f);
                    Press(He.Time - He.LeapDives(He.LeapNow) > _late * 0.8f + Mathf.Abs(_error) ? Act.Roll : Act.None);
                    return true;
                }

                return false;
            }

            if (!_answers || He.ShadowDark < 0.6f || off.magnitude > He.ShadowWide + 0.8f)
            {
                return false;
            }

            _hands.Stick = off.sqrMagnitude > 0.01f ? off.normalized : Turned(_side * 90f);
            return true;
        }

        /// <summary>Parries the echo of a beaten boss, or gets out of its way.</summary>
        bool Dodges()
        {
            // What comes with its whole body, once it can't turn after them any more: across its way.
            foreach (KeeperPast past in He.Pasts)
            {
                float meets = past.TimeToMeet(_id, Me);
                if (_answers && meets > 0f && meets + _error < (past.Kind == KeeperPastKind.Hare ? 0.72f : 0.45f))
                {
                    Vector2 off = Me - past.At, way = Turned(past.Heading), across = new Vector2(way.y, -way.x);
                    float side = Vector2.Dot(off, across);
                    across *= Mathf.Abs(side) > 0.3f ? Mathf.Sign(side) : _side;
                    RollTo(Vector2.Dot(across, Me) > 12f ? -across : across);
                    return true;
                }
            }

            foreach (KeeperPast past in He.Pasts)
            {
                float blow = past.TimeToBlow(Me, _id);
                if (past.CanBeParried && !past.Broken && (blow > 0f || past.TargetId == _id && past.BlowAt - past.Time < 1.2f && !past.Strikes))
                {
                    LooksAt(past.At);
                    Parry();
                    return true;
                }
            }

            return false;
        }

        /// <summary>The echo of himself that is after them: an own echo at it if there is still time; else they parry its blow, or roll out from under the one from above.</summary>
        bool HisEcho()
        {
            KeeperSelf self = He.Self;
            if (self == null || self.Struck || !_answers || self.Time < _late)
            {
                _sends = false;
                return false;
            }

            if (SendsAt(self))
            {
                return true;
            }

            float falls = He.TimeToSelf(_id, Me, heavy: true), cuts = He.TimeToSelf(_id, Me, heavy: false);
            if (falls > 0f && falls < 0.6f)
            {
                if (falls + _error < 0.25f)
                {
                    Vector2 way = Turned(self.Heading), across = new Vector2(way.y, -way.x);
                    RollTo(Vector2.Dot(Me - self.At, across) >= 0f ? across : -across);
                }

                return true;
            }

            return cuts > 0f && Parry();
        }

        /// <summary>The button, one cut, the button again: so short an echo gets there before his strikes.</summary>
        bool SendsAt(KeeperSelf self)
        {
            float left = self.StrikesAt - self.Time;
            if (!_sends)
            {
                // It seeks whoever is nearest to it, and nothing else may be about to strike them.
                _sends = left > 1f && HasEcho && (self.At - Me).sqrMagnitude < (He.Position - Me).sqrMagnitude && He.OwnBlow(_id, Me) <= 0f && He.TimeToHeavy(_id, Me) <= 0f;
                _records = false;
            }

            bool records = _caster.Phase == EchoPhase.Recording;
            if (!_sends || left < 0.5f || _records && !records)
            {
                _sends = false;
                return false;
            }

            _records = records;
            Lean(self.At);
            Press(records && _caster.Recording.FirstHit < 0f ? Act.Light : Act.Echo);
            return true;
        }

        /// <summary>One is earned, and the button would record it: in the middle of a jump, a roll or a parry it only lends a hand.</summary>
        bool HasEcho => _caster.Charges.Ready > 0 && _caster.Phase == EchoPhase.Idle && _me.IsGrounded && !_me.IsRolling && !_me.Parry.IsBusy;

        void RollTo(Vector2 way)
        {
            _hands.Stick = way;
            Press(Act.Roll);
        }

        /// <summary>A fallen partner comes first, unless something is about to strike that no blade holds.</summary>
        bool Helps()
        {
            float falls = He.TimeToHeavy(_id, Me);
            if (Alone || !_other.IsDead || He.Stage != KeeperStage.Fight || _answers && falls > 0f && falls < 0.7f)
            {
                return false;
            }

            Go(Other, 0.6f);
            Parry();
            return true;
        }

        /// <summary>The gold glint: they turn to what strikes, for only that can be parried, and a moment later comes the parry.</summary>
        bool Parry()
        {
            float time = He.TimeToBlow(_id, Me);
            if (time <= 0f || time > 0.6f)
            {
                return false;
            }

            if (time > 0.12f)
            {
                LooksAt(ComesFrom());
            }

            if (_answers && time <= 0.095f + _error)
            {
                Press(Act.Parry);
            }

            return true;
        }

        /// <summary>Whose blow is the next one: his own, one of his echoes', or that of somebody he has called.</summary>
        Vector2 ComesFrom()
        {
            float own = He.OwnBlow(_id, Me), cuts = He.TimeToSelf(_id, Me, heavy: false), soonest = own > 0f ? own : float.MaxValue;
            Vector2 from = He.Position;
            if (He.Act == KeeperAct.Mirror)
            {
                float first = float.MaxValue;
                foreach (KeeperMirror mirror in He.Mirrors)
                {
                    if (mirror.Player == _id && !mirror.Struck && mirror.StrikesAt < first)
                    {
                        (first, from) = (mirror.StrikesAt, mirror.At);
                    }
                }
            }

            if (He.Self != null && cuts > 0f && cuts < soonest)
            {
                (soonest, from) = (cuts, He.Self.At);
            }

            foreach (KeeperPast past in He.Pasts)
            {
                float blow = past.TimeToBlow(Me, _id);
                if (blow > 0f && blow < soonest)
                {
                    (soonest, from) = (blow, past.At);
                }
            }

            return from;
        }

        /// <summary>With an echo first, if one is earned: it repeats the blows that come now.</summary>
        void Strike()
        {
            if (Far < 1.7f + 0.42f * He.Size)
            {
                Lean(He.Position);
                Press(HasEcho ? Act.Echo : Act.Light);
            }
        }

        /// <summary>Over what he drags home along the floor, as it comes past.</summary>
        void LeapsOver()
        {
            float comes = He.TimeToHeavy(_id, Me);
            if (_answers && comes > 0f && comes + _error < 0.22f && _me.IsGrounded)
            {
                Leap();
            }
        }

        /// <summary>Somebody who has joined him and stands close; whoever he isn't after goes to meet them.</summary>
        bool Foe()
        {
            if (He.Stage != KeeperStage.Fight || He.IsOpen || He.TimeToBlow(_id, Me) > 0f)
            {
                return false;
            }

            float nearest = He.Act == KeeperAct.Away ? 30f : He.Act == KeeperAct.Stalk && (Alone || He.TargetId != _id) ? 9f : 2.4f;
            Vector2 at = default;
            bool any = false;
            foreach (Echo.Enemies.Enemy foe in _fight.Company)
            {
                Vector2 place = foe != null ? Flat(foe.transform.position) : default;
                if (foe != null && !foe.IsDead && (place - Me).magnitude < nearest)
                {
                    nearest = (place - Me).magnitude;
                    at = place;
                    any = true;
                }
            }

            if (any)
            {
                Go(at, 1.1f);
                if (nearest < 1.9f)
                {
                    Lean(at);
                    Press(Act.Light);
                }
            }

            return any;
        }

        void Fight()
        {
            switch (He.Act)
            {
                case KeeperAct.Open:
                    Go(Off(0.75f + 0.42f * He.Size, _id == 0 ? 0.6f : -0.6f), 0.35f);
                    Strike();
                    return;
                case KeeperAct.Spin:
                    Spin();
                    return;
                case KeeperAct.Swing:
                case KeeperAct.SwingBack:
                    if (!Parry())
                    {
                        if (He.TargetId == _id || Alone)
                        {
                            // They stand their ground. A step back would turn their back on him.
                            LooksAt(He.Position);
                        }
                        else
                        {
                            FromBehind();
                        }
                    }

                    return;
                case KeeperAct.Prod:
                case KeeperAct.Flail:
                    if (!Parry() && Far < 4f)
                    {
                        // Not theirs: a step back, or a blow from behind.
                        FromBehind();
                    }
                    else if (Far > 3.2f)
                    {
                        CutArcs();
                    }

                    return;
                case KeeperAct.Dance:
                    if (Far < 4.5f)
                    {
                        Parry();
                    }

                    return;
                case KeeperAct.Both:
                case KeeperAct.Fetch:
                    Parry();
                    return;
                case KeeperAct.Cast:
                    // The lantern as it comes flying; if nobody has held it, over it as he hauls it home.
                    if (!Parry())
                    {
                        LeapsOver();
                    }

                    return;
                case KeeperAct.Rake:
                    LeapsOver();
                    return;
                case KeeperAct.Drop:
                    Vector2 way = Me - He.Position;
                    float aside = Vector2.Dot(way, He.Right);
                    if (_answers && Far < 4f && Mathf.Abs(aside) < 1.3f && Vector2.Dot(way, He.Forward) > 0f && He.Time > KeeperMoves.DropFrom - 0.32f)
                    {
                        Go(Me + He.Right * (aside >= 0f ? 2f : -2f));
                    }
                    else
                    {
                        CutArcs();
                    }

                    return;
                case KeeperAct.Ward:
                    if (_answers && Far < 3.4f)
                    {
                        Go(Me + (Me - He.Position).normalized * 2f);
                    }

                    return;
                case KeeperAct.Shut:
                    FromTheArcs();
                    return;
                case KeeperAct.Snatch:
                    if (_answers && Far < 3f * He.Size && He.Time > KeeperMoves.SnatchFrom - 0.16f + _error && He.Time < KeeperMoves.SnatchFrom)
                    {
                        Press(Act.Jump);
                    }
                    else if (He.IsTied && He.Time > KeeperMoves.SnatchTo)
                    {
                        Trip();
                    }

                    return;
                case KeeperAct.BeamStart:
                case KeeperAct.Beam:
                    Lighthouse();
                    return;
                case KeeperAct.Grasp:
                    Hands();
                    return;
                case KeeperAct.Break:
                case KeeperAct.Rise:
                case KeeperAct.Tear:
                    Go(Off(3f + 1.4f * He.Size, _id == 0 ? 2.5f : -2.5f));
                    return;
                case KeeperAct.Stamp:
                    Stamp();
                    return;
                case KeeperAct.Palm:
                    Palm();
                    return;
                case KeeperAct.Pounce:
                    // Past him, once he can't aim any more; he stands open for a moment where he came down on nobody.
                    float falls = He.TimeToHeavy(_id, Me);
                    if (_answers && falls > 0f && falls + _error < KeeperMoves.PounceAt - KeeperMoves.PounceAims)
                    {
                        RollTo(He.Right * _side);
                    }

                    return;
                case KeeperAct.Reap:
                case KeeperAct.Mirror:
                    LooksAt(ComesFrom());
                    Parry();
                    return;
            }

            if (He.Part == KeeperPart.Echo)
            {
                Go(Off(1.75f * He.Size, _id == 0 ? 2.6f : -2.6f), 0.4f);
                return;
            }

            if (Lamp())
            {
                return;
            }

            if (He.IsTied && He.Part == KeeperPart.Hooks)
            {
                Trip();
                return;
            }

            if (He.Part == KeeperPart.Pole && He.TargetId != _id && CutArcs() || Alone && He.Arcs.Count > 0 && _rests < 0f && CutArcs())
            {
                return;
            }

            // In front of him, near enough that he strikes.
            Go(Off(He.TargetId == _id || Alone ? 2.4f : 2.6f, _id == 0 ? 1f : -1.6f), 0.4f);
        }

        void FromBehind()
        {
            if (!Alone)
            {
                Go(Off(-1.4f, 0f), 0.4f);
                Strike();
            }
            else
            {
                Go(Off(4.2f, _id == 0 ? 2f : -2f), 0.4f);
            }
        }

        // ---- The great echo -------------------------------------------------------------------------------------------------

        /// <summary>Out of the lantern's way, over the rings, and at the lantern while it sticks in the floor.</summary>
        void Stamp()
        {
            LanternKeeperConfig his = _fight.Config;
            float aside = Vector2.Dot(Me - He.Position, He.Right), side = aside >= 0f ? 1f : -1f, far = (Me - He.StuckAt).magnitude;
            Go(He.IsStuck ? He.StuckAt : He.StuckAt + He.Right * (side * 2.6f), He.IsStuck ? 1.2f : 0.3f);
            if (_answers)
            {
                foreach (float sent in He.IsLast ? new[] { KeeperMoves.StampAt, KeeperMoves.StampAt + his.RingAgain } : new[] { KeeperMoves.StampAt })
                {
                    float comes = sent + far / his.RingSpeed - He.Time + _error;
                    if (comes > 0.03f && comes < 0.25f && _me.IsGrounded)
                    {
                        Leap();
                        return;
                    }
                }
            }

            if (He.IsStuck && far < 2.3f)
            {
                Lean(He.StuckAt);
                Press(Act.Light);
            }
        }

        /// <summary>The hand comes low over the floor: over it, as it passes.</summary>
        void Palm()
        {
            Vector2 off = Me - He.Position;
            float bearing = Mathf.DeltaAngle(He.Heading, Mathf.Atan2(off.x, off.y) * Mathf.Rad2Deg) * He.SweepWay, there = (bearing / KeeperMoves.PalmTurn + 0.5f) * KeeperMoves.PalmTakes;
            foreach (float passes in new[] { KeeperMoves.PalmFrom + there, KeeperMoves.PalmFrom + 2f * KeeperMoves.PalmTakes + KeeperMoves.PalmWaits - there })
            {
                float comes = passes - He.Time + _error;
                if (_answers && comes > 0.05f && comes < 0.28f && _me.IsGrounded)
                {
                    Leap();
                    return;
                }
            }

            Strike();
        }

        /// <summary>Out of its reach if there is time for it, or over it each time it comes past.</summary>
        void Spin()
        {
            Vector2 off = Me - He.Position;
            float reach = _fight.Config.Spin.Reach * He.Size + 0.6f;
            if (!_answers || off.magnitude > reach)
            {
                return;
            }

            if (off.magnitude > reach - 6f * Mathf.Max(0f, KeeperMoves.SpinFrom - He.Time))
            {
                _hands.Stick = off.sqrMagnitude > 0.01f ? off.normalized : Turned(_side * 90f);
            }

            // It goes round to his left.
            float comes = Mathf.Max(0f, KeeperMoves.SpinFrom - He.Time) + Mathf.Repeat(He.SpinHeading - Mathf.Atan2(off.x, off.y) * Mathf.Rad2Deg, 360f) / 360f * KeeperMoves.SpinRound;
            if (He.Time + comes < He.SpinEnds && comes / He.Pace + _error < 0.22f && _me.IsGrounded)
            {
                Leap();
            }
        }

        // ---- The arcs -------------------------------------------------------------------------------------------------------

        bool CutArcs()
        {
            KeeperArc nearest = null;
            foreach (KeeperArc arc in He.Arcs)
            {
                nearest = nearest == null || arc.Away(Me) < nearest.Away(Me) ? arc : nearest;
            }

            if (nearest == null || !_answers)
            {
                return false;
            }

            Vector3 middle = nearest.Points[nearest.Points.Length / 2];
            var at = new Vector2(middle.x, middle.z);
            Go(at, 0.7f);
            if (nearest.Away(Me) < 1.2f)
            {
                Lean(at);
                Press(Act.Light);
            }

            return true;
        }

        void FromTheArcs()
        {
            if (!_answers)
            {
                return;
            }

            Vector2 best = Vector2.zero;
            float most = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                Vector2 way = Turned(i * 22.5f), at = Me + way * 1.6f;
                float least = 3f;
                foreach (KeeperArc arc in He.Arcs)
                {
                    least = Mathf.Min(least, arc.Away(at));
                }

                if (least > most && at.magnitude < _fight.Radius)
                {
                    most = least;
                    best = way;
                }
            }

            float now = 3f;
            foreach (KeeperArc arc in He.Arcs)
            {
                now = Mathf.Min(now, arc.Away(Me));
            }

            if (now < 1.3f)
            {
                Go(Me + best * 2f);
            }
            else if (He.Arcs.Count > 0 && He.Time < KeeperMoves.ShutAt - 0.4f)
            {
                CutArcs();
            }
        }

        // ---- Tied -----------------------------------------------------------------------------------------------------------

        /// <summary>To both sides of him, and when he has struck, past him with the chain between them.</summary>
        void Trip()
        {
            if (!_answers)
            {
                Parry();
                return;
            }

            if (Alone)
            {
                // Round him.
                Vector2 off = Me - He.Position;
                float turn = Mathf.Atan2(off.x, off.y) * Mathf.Rad2Deg + 70f;
                Go(He.Position + Turned(turn) * 2.3f, 0.1f);
                return;
            }

            Vector2 middle = (Me + Other) * 0.5f, way = He.Position - middle;
            bool busy = He.Act == KeeperAct.Snatch && He.Time > KeeperMoves.SnatchTo || He.Act == KeeperAct.Dance && He.Time > KeeperMoves.Dance[2].y || He.Act == KeeperAct.Both && He.Time > KeeperMoves.BothLands ||
                He.Act == KeeperAct.Stalk && He.Time < _fight.Config.TripGrace;
            if (busy && way.magnitude < 3f)
            {
                _rests = 0.6f;
                _rush = way.sqrMagnitude > 0.04f ? way.normalized : He.Forward * -1f;
            }

            if (_rests > 0f)
            {
                _hands.Stick = _rush;
                return;
            }

            Go(Off(1.6f, _id == 0 ? 1.7f : -1.7f), 0.3f);
        }

        Vector2 _rush;

        // ---- Third part -----------------------------------------------------------------------------------------------------

        void Lighthouse()
        {
            // On the dark side, and with it.
            Vector2 off = Me - He.Position;
            float now = Mathf.Atan2(off.x, off.y) * Mathf.Rad2Deg, side = Alone ? 180f : _id == 0 ? 90f : -90f;
            if (!_answers && He.Time < 3f)
            {
                side += 60f;
            }

            float ahead = He.BeamSpeed * 0.12f, wanted = He.BeamHeading + side + ahead, turn = Mathf.DeltaAngle(now, wanted);
            float near = Mathf.Abs(turn) < 40f ? 1.6f : Mathf.Max(2.4f, Mathf.Min(off.magnitude, 4f));
            Go(He.Position + Turned(now + Mathf.Clamp(turn, -50f, 50f)) * near, 0.15f);
            if (He.Act == KeeperAct.Beam && Far < 2.1f && Mathf.Abs(turn) < 50f && He.Time > 0.4f + (_answers ? 0f : 2.5f))
            {
                Strike();
            }
        }

        bool Lamp()
        {
            foreach (KeeperLampFor lamp in He.Lamps)
            {
                // Whoever is nearer; one each while two of them burn.
                bool mine = Alone || _other.IsDead || (He.Lamps.Count > 1 ? lamp.Owner != _id : (lamp.At - Me).magnitude <= (lamp.At - Other).magnitude);
                if (mine && lamp.Dark <= 0f && lamp.Burns - lamp.Left > 0.5f + (_answers ? 0f : 2f))
                {
                    Go(lamp.At, 0.8f);
                    if ((lamp.At - Me).magnitude < 1.5f && !WaitsWithTheLast(lamp))
                    {
                        Lean(lamp.At);
                        Press(Act.Light);
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>Two lamps have to go out together: the last flame of one waits until the other is as far, but not until it has drunk them empty.</summary>
        bool WaitsWithTheLast(KeeperLampFor lamp)
        {
            if (Alone || _other.IsDead || lamp.Flames > 1 || lamp.Left < 3f)
            {
                return false;
            }

            foreach (KeeperLampFor other in He.Lamps)
            {
                if (other != lamp && other.Dark <= 0f && other.Flames > 1)
                {
                    return true;
                }
            }

            return false;
        }

        void Hands()
        {
            Lean(He.Position);
            if (!_answers)
            {
                // Runs against it.
                _hands.Stick = (Me - He.Position).normalized;
                return;
            }

            if (He.Time > 0.8f + Mathf.Abs(_error) && Far < 2.4f)
            {
                Strike();
            }
        }
    }
}
