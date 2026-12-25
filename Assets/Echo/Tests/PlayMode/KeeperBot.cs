using System;
using Echo.Bosses;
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

        /// <param name="slips">How often something isn't answered at all (0 to 1).</param>
        /// <param name="off">By how much a parry is mistimed (s, one standard deviation).</param>
        /// <param name="late">How long it takes them to see that he does something else (s).</param>
        public KeeperBot(KeeperFight fight, TestControls hands, PlayerController me, PlayerController other, int id, float slips, float off, float late, Way way, int seed)
        {
            (_fight, _hands, _me, _other, _id, _slips, _off, _late, _way) = (fight, hands, me, other, id, slips, off, late, way);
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
            if (Helps())
            {
                return;
            }

            if (He.Stage == KeeperStage.Vigil)
            {
                Go(Off(0.3f, Alone ? 1.5f : _id == 0 ? 1.5f : -1.5f), 0.15f);
                return;
            }

            if (He.Stage != KeeperStage.Fight)
            {
                Go(Off(4f, _id == 0 ? 1.5f : -1.5f));
                return;
            }

            if (He.Time < _late && He.Act != KeeperAct.Stalk)
            {
                Lean(He.Position);
                return;
            }

            Fight();
        }

        /// <summary>A fallen partner comes first, unless something is about to strike.</summary>
        bool Helps()
        {
            if (Alone || !_other.IsDead || He.Stage != KeeperStage.Fight)
            {
                return false;
            }

            Go(Other, 0.6f);
            Parry();
            return true;
        }

        /// <summary>The gold glint, and a moment later the parry.</summary>
        bool Parry()
        {
            float time = He.TimeToBlow(_id, Me);
            if (time <= 0f || time > 0.6f)
            {
                return false;
            }

            if (_answers && time <= 0.095f + _error)
            {
                Press(Act.Parry);
            }

            return true;
        }

        void Strike(bool heavy = false)
        {
            if (Far < 2.1f)
            {
                Lean(He.Position);
                Press(heavy ? Act.Heavy : Act.Light);
            }
        }

        void Fight()
        {
            switch (He.Act)
            {
                case KeeperAct.Open:
                    Go(Off(1.15f, _id == 0 ? 0.6f : -0.6f), 0.35f);
                    Strike();
                    return;
                case KeeperAct.Swing:
                case KeeperAct.SwingBack:
                    if (!Parry())
                    {
                        if (He.TargetId == _id || Alone)
                        {
                            // Where only the lantern reaches.
                            Vector2 off = Me - He.Position;
                            Go(He.Position + (off.sqrMagnitude > 0.01f ? off.normalized : He.Forward) * 2.8f, 0.15f);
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
                    Parry();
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
                case KeeperAct.Shut:
                    FromTheArcs();
                    return;
                case KeeperAct.Snatch:
                    if (_answers && Far < 3f && He.Time > KeeperMoves.SnatchFrom - 0.16f + _error && He.Time < KeeperMoves.SnatchFrom)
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
                    Go(Off(4f, _id == 0 ? 2f : -2f));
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
            if (He.PieceLeft > 0.55f && !Alone)
            {
                Go(Off(-1.4f, 0f), 0.4f);
                Strike();
            }
            else
            {
                Go(Off(4.2f, _id == 0 ? 2f : -2f), 0.4f);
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
            float near = Mathf.Abs(turn) < 40f ? 1.5f : Mathf.Max(2.4f, Mathf.Min(off.magnitude, 4f));
            Go(He.Position + Turned(now + Mathf.Clamp(turn, -50f, 50f)) * near, 0.15f);
            bool both = Alone || (Other - He.Position).magnitude < 2f && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2((Other - He.Position).x, (Other - He.Position).y) * Mathf.Rad2Deg, He.BeamHeading - side)) < 60f;
            if (He.Act == KeeperAct.Beam && both && Far < 1.95f && Mathf.Abs(turn) < 50f && He.Time > 0.4f + (_answers ? 0f : 2.5f))
            {
                Strike();
            }
        }

        bool Lamp()
        {
            foreach (KeeperLampFor lamp in He.Lamps)
            {
                if ((lamp.Owner != _id || Alone) && lamp.Burns - lamp.Left > 0.5f + (_answers ? 0f : 2f))
                {
                    Go(lamp.At, 0.8f);
                    if ((lamp.At - Me).magnitude < 1.5f)
                    {
                        Lean(lamp.At);
                        Press(Act.Light);
                    }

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

            float from = Alone ? KeeperMoves.HandsClose - _fight.Config.GraspLast + 0.1f : 2.2f + Mathf.Abs(_error);
            if (He.Time > from && Far < 2.1f)
            {
                Strike();
            }
        }
    }
}
