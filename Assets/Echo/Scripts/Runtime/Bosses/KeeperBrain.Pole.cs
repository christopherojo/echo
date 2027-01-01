using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>First part: he holds on to every stroke. The pole, the lantern on its chain, and the arcs it leaves in the air.</summary>
    public sealed partial class KeeperBrain
    {
        const int ArcPoints = 23;

        readonly List<KeeperArc> _arcs = new List<KeeperArc>();
        readonly List<KeeperArc> _toCut = new List<KeeperArc>();
        int _arcsDrawn;
        int _cutter = -1;
        float _arcsAge;
        Vector2 _aim;
        bool _leftArc;

        /// <summary>Those that hang in the air, in the order he drew them.</summary>
        public IReadOnlyList<KeeperArc> Arcs => _arcs;

        /// <summary>Arcs cut loose since he last shut the lantern: so many of its panes are cracked.</summary>
        public int Cracks { get; private set; }

        /// <summary>How far he has shut the lantern (0 to 1).</summary>
        public float LanternShut => Act == KeeperAct.Shut ? Mathf.Clamp01((Time - 0.5f) / 0.5f) : 0f;

        void ClearPole()
        {
            _arcs.Clear();
            _toCut.Clear();
            Cracks = 0;
            _cutter = -1;
            _arcsAge = 0f;
        }

        void StalkWithPole(in BossTarget target, float dt)
        {
            Vector2 off = Flat(target) - Position;
            float far = off.magnitude;
            Face(Flat(target), _config.PoleTurn, dt);
            bool shuts = _arcs.Count >= _config.ArcsForShut || _arcs.Count > 0 && _arcsAge >= _config.ArcsTime;
            if (_pause <= 0f && shuts && (Wanted == null || Wanted == KeeperAct.Shut))
            {
                Attack(KeeperAct.Shut);
                _toCut.Clear();
                _toCut.AddRange(_arcs);
                return;
            }

            if (_pause <= 0f && Vector2.Angle(Forward, off) < 40f)
            {
                KeeperAct? next = Pick((KeeperAct.Swing, far < 4.2f ? far > _config.Inside ? 3f : 2f : 0f), (KeeperAct.Drop, far > 1f && far < 3.8f ? 2f : 0f),
                    (KeeperAct.Prod, far < _config.Prod.Reach ? far < 1.4f ? 4f : 1f : 0f), (KeeperAct.Cast, IsForCasting(far) && (Wanted == KeeperAct.Cast || Runs(target)) ? Wile(KeeperAct.Cast, 3f) : 0f));
                if (next != null)
                {
                    _leftArc = false;
                    Attack(next.Value);
                    return;
                }
            }

            // He comes when he wants to strike or they are far off; otherwise he keeps his distance and goes round them.
            bool rests = _pause > 0f && !Chain.IsRunning;
            float wish = _config.PoleDistance + (rests ? 0.5f : -0.4f);
            Vector2 toward = far > 0.01f ? off / far : Forward;
            if (far > wish + 0.3f)
            {
                Walk(toward * (far > 5f || !rests ? _config.StrideSpeed : _config.WalkSpeed), dt);
            }
            else if (far < wish - 0.7f && rests)
            {
                Walk(-toward * 1.4f, dt);
            }
            else
            {
                Walk(new Vector2(toward.y, -toward.x) * (_sideWay * 1.2f), dt);
            }
        }

        void TickPole(float dt)
        {
            bool found = TryFind(TargetId, out BossTarget target);
            switch (Act)
            {
                case KeeperAct.Swing:
                case KeeperAct.SwingBack:
                    TickSwing(target, found, dt);
                    break;
                case KeeperAct.Drop:
                    if (found && Time < KeeperMoves.DropFrom - 0.22f)
                    {
                        Face(Flat(target), _config.PoleTurn * 0.8f, dt);
                    }

                    if (found && Time > 0.45f && Time < 0.95f && !IsHolding)
                    {
                        StepTo(target, 1.8f, 1.9f, dt);
                    }

                    TickDrop();
                    break;
                case KeeperAct.Prod:
                    if (found && Time < KeeperMoves.ProdFrom - 0.1f)
                    {
                        Face(Flat(target), _config.PoleTurn * 1.4f, dt);
                    }

                    if (Passed(KeeperMoves.ProdFrom))
                    {
                        Say(KeeperEventKind.Came);
                    }

                    if (During(new Vector2(KeeperMoves.ProdFrom, KeeperMoves.ProdTo)))
                    {
                        foreach (BossTarget player in _players)
                        {
                            if (Reaches(player, _config.Prod.Reach, ProdWide(player)))
                            {
                                Catch(player, KeeperBlow.Prod, 0, Flat(player) - Position);
                            }
                        }
                    }

                    if (HasWiles && found && Time >= KeeperMoves.ProdTo + 0.12f && _arcs.Count < _config.ArcsForShut && Reaches(target, 3.6f, 80f))
                    {
                        // That only made room for the real one.
                        _leftArc = false;
                        LinksTo(Luck() < 0.55f ? KeeperAct.Swing : KeeperAct.Drop);
                        return;
                    }

                    EndsAfter(KeeperMoves.ProdTo, _config.Prod.After);
                    break;
                case KeeperAct.Cast:
                    TickCast(target, found, dt);
                    break;
                case KeeperAct.Shut:
                    TickShut();
                    break;
                case KeeperAct.Ward:
                    TickWard();
                    break;
            }
        }

        /// <summary>The end of the pole is as wide as it is, however near they stand (degrees to each side).</summary>
        float ProdWide(in BossTarget player) => Mathf.Max(_config.ProdWide, Mathf.Atan2(0.15f + BodyReach, (Flat(player) - Position).magnitude) * Mathf.Rad2Deg);

        /// <summary>All round him, and nothing to parry: get away while the points of his crown stand up.</summary>
        void TickWard()
        {
            if (Passed(KeeperMoves.WardAt))
            {
                Say(KeeperEventKind.Warded);
                foreach (BossTarget player in _players)
                {
                    if (Reaches(player, _config.Ward.Reach, 180f))
                    {
                        Catch(player, KeeperBlow.Ward, 0, Flat(player) - Position);
                    }
                }
            }

            EndsAfter(KeeperMoves.WardAt, _config.Ward.After);
        }

        // ---- The lantern thrown ---------------------------------------------------------------------------------------------

        bool IsForCasting(float far) => far >= _config.CastNear && far <= _config.Cast.Reach;

        /// <summary>Where the thrown lantern lands, and where it is on its way home (from the middle of the floor).</summary>
        public Vector2 CastTo => _aim;
        public Vector2 CastAt => Vector2.Lerp(_aim, Position + Forward * 1.1f, KeeperMoves.CastComes(Time));

        /// <summary>Where they are going to be when it lands: whoever only runs on runs into it.</summary>
        Vector2 CastAim(in BossTarget target)
        {
            float lands = Mathf.Min(KeeperMoves.CastLands - KeeperMoves.CastLeaves, KeeperMoves.CastLands - Time);
            Vector2 way = Flat(target) + Vector2.ClampMagnitude(_going[target.Id], 7f) * lands - Position;
            return Kept(Position + way.normalized * Mathf.Clamp(way.magnitude, _config.CastNear - 1f, _config.Cast.Reach));
        }

        void TickCast(in BossTarget target, bool found, float dt)
        {
            if (Time < KeeperMoves.CastLeaves || _before <= 0f)
            {
                if (found)
                {
                    Face(Flat(target), _config.PoleTurn, dt);
                    _aim = CastAim(target);
                }
                else if (_before <= 0f)
                {
                    _aim = Position + Forward * _config.CastNear;
                }
            }

            if (Passed(KeeperMoves.CastLands))
            {
                Say(KeeperEventKind.Came, _aim, 3);
                foreach (BossTarget player in _players)
                {
                    Vector2 off = Flat(player) - _aim;
                    if (player.Alive && off.magnitude <= _config.CastHalf + BodyReach)
                    {
                        Catch(player, KeeperBlow.Cast, 0, Flat(player) - Position);
                    }
                }
            }

            if (Passed(KeeperMoves.CastHauls))
            {
                Say(KeeperEventKind.Hauls, _aim, 0);
            }

            if (Time >= KeeperMoves.CastHauls && _before < KeeperMoves.CastHome)
            {
                foreach (BossTarget player in _players)
                {
                    if (player.Alive && player.Position.y < _config.HaulHeight && OffLine(Flat(player), Vector2.Lerp(_aim, Position + Forward * 1.1f, KeeperMoves.CastComes(_before)), CastAt) <= _config.Haul.Reach + BodyReach)
                    {
                        Catch(player, KeeperBlow.Haul, 1, Position - _aim);
                    }
                }
            }

            if (!_leftArc && Time >= KeeperMoves.CastHome)
            {
                LeaveLine();
            }

            EndsAfter(KeeperMoves.CastHome, _config.Cast.After);
        }

        /// <summary>The way it came home stays in the air as well, at the height of a chest.</summary>
        void LeaveLine()
        {
            Vector2 from = _aim, to = Position + Forward * 1.1f;
            var points = new Vector3[ArcPoints];
            for (int i = 0; i < ArcPoints; i++)
            {
                float share = i / (ArcPoints - 1f);
                Vector2 at = Vector2.Lerp(from, to, share);
                points[i] = new Vector3(at.x, 0.95f + 0.25f * Mathf.Sin(share * Mathf.PI), at.y);
            }

            Leave(points, upright: false);
        }

        /// <summary>How far somebody stands from the line between two places.</summary>
        static float OffLine(Vector2 place, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            float share = way.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(place - a, way) / way.sqrMagnitude) : 0f;
            return (place - a - way * share).magnitude;
        }

        /// <summary>He can act again so long after a blow, and almost at once if it isn't the last of a row.</summary>
        /// <param name="least">What he has thrown needs so long in any case until he has it back (s).</param>
        void EndsAfter(float blow, float after, float least = 0f)
        {
            float soon = Mathf.Min(after, _config.TurnsAfter);
            if (Chain.GoesOn)
            {
                soon = Mathf.Max(least, Part == KeeperPart.Echo ? Mathf.Min(after, _config.EchoRowAfter) : soon);
            }

            if (Time >= blow + (Chain.GoesOn || _turnsOn ? soon : after))
            {
                Rests(0f, after, _turnsOn);
            }
        }

        void TickSwing(in BossTarget target, bool found, float dt)
        {
            float pace = _config.SwingPace, poleAt = KeeperMoves.ActTime(Act, KeeperMoves.PoleFrames(Act).x / 30f, pace);
            if (found && Time < poleAt - 0.1f)
            {
                Face(Flat(target), _config.PoleTurn * 0.7f, dt);
                if (Time > poleAt - 0.45f && !IsHolding)
                {
                    // Only the lantern reaches whoever stands their ground; who comes nearer than that gets the pole as well.
                    StepTo(target, 3.4f, _config.Pole.Reach + 0.4f, dt);
                }
            }

            // The pole first. It only pushes them about; whoever is just parrying isn't hurt by it.
            float frame = KeeperMoves.ClipTime(Act, Time, pace) * 30f, frameBefore = KeeperMoves.ClipTime(Act, _before, pace) * 30f;
            Vector2 poleSpan = KeeperMoves.PoleFrames(Act);
            if (Passed(poleAt))
            {
                Say(KeeperEventKind.PoleSwept);
            }

            if (frame >= poleSpan.x && frameBefore <= poleSpan.y)
            {
                Sweep(KeeperBlow.Pole, 0, _config.Pole.Reach, KeeperMoves.PoleBearing(Act, Mathf.Max(frameBefore, poleSpan.x)), KeeperMoves.PoleBearing(Act, Mathf.Min(frame, poleSpan.y)));
            }

            // Then the lantern, which hangs back on its chain.
            float at = KeeperMoves.LanternFrame(Act, Time, pace, _config.LanternBehind), before = KeeperMoves.LanternFrame(Act, _before, pace, _config.LanternBehind);
            Vector2 span = KeeperMoves.LanternFrames(Act);
            if (before < span.x && at >= span.x)
            {
                Say(KeeperEventKind.LanternSwept);
                Remembers(KeeperSelfKind.Swing);
            }

            if (at >= span.x && before <= span.y)
            {
                Sweep(KeeperBlow.Lantern, 1, _config.Lantern.Reach, KeeperMoves.Bearing(KeeperMoves.Lantern(Act, Mathf.Max(before, span.x))), KeeperMoves.Bearing(KeeperMoves.Lantern(Act, Mathf.Min(at, span.y))));
            }

            if (!_leftArc && at >= KeeperMoves.ArcFrames(Act).y)
            {
                LeaveArc();
            }

            // Still somebody there: at once back again. The one who has parried it always gets that: it is the one that opens him.
            if (Act == KeeperAct.Swing && Passed(KeeperMoves.ActTime(Act, KeeperMoves.SwingGoesBack, pace)) && (_checked || _arcs.Count < _config.ArcsForShut && Wanted == null && SomebodyBefore(3.7f, 110f)))
            {
                _leftArc = false;
                if (!_checked && HasWiles && Luck() < _config.SwingDrops)
                {
                    // The same string, and it ends otherwise: whoever waits for the way back stands under it.
                    LinksTo(KeeperAct.Drop);
                    return;
                }

                Attack(KeeperAct.SwingBack);
                return;
            }

            float over = KeeperMoves.ActTime(Act, Act == KeeperAct.Swing ? KeeperMoves.SwingNext : KeeperMoves.SwingBackNext, pace);
            EndsAfter(over - _config.Lantern.After, _config.Lantern.After);
        }

        bool SomebodyBefore(float distance, float angle)
        {
            foreach (BossTarget player in _players)
            {
                if (Reaches(player, distance, angle))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The pole has come across them in this swing, before the lantern.</summary>
        public bool PoleMet(int player) => KeeperMoves.IsSwing(Act) && _caught.Contains(CaughtAs(player, 0));

        /// <summary>Everybody between two ways he sweeps over (degrees, to his right).</summary>
        void Sweep(KeeperBlow blow, int which, float reach, float from, float to)
        {
            Vector2 along = Way(Heading + to + (to > from ? 70f : -70f));
            foreach (BossTarget player in _players)
            {
                Vector2 off = Flat(player) - Position;
                float far = off.magnitude;
                // The lantern swings past over whoever stands close; the pole doesn't.
                if (!player.Alive || blow == KeeperBlow.Lantern && far < _config.Inside || far > reach + BodyReach)
                {
                    continue;
                }

                float bearing = Mathf.DeltaAngle(Heading, HeadingOf(off)), beside = Mathf.Atan2(0.3f, far) * Mathf.Rad2Deg;
                if (bearing >= Mathf.Min(from, to) - beside && bearing <= Mathf.Max(from, to) + beside)
                {
                    Catch(player, blow, which, along + off / far * 0.6f);
                }
            }
        }

        void TickDrop()
        {
            if (Passed(KeeperMoves.DropFrom))
            {
                Say(KeeperEventKind.Came, Position + Forward * 2.4f, 0);
                Remembers(KeeperSelfKind.Drop);
            }

            if (During(new Vector2(KeeperMoves.DropFrom, KeeperMoves.DropTo)))
            {
                foreach (BossTarget player in _players)
                {
                    Vector2 off = Flat(player) - Position;
                    float ahead = Vector2.Dot(off, Forward), aside = Mathf.Abs(Vector2.Dot(off, Right));
                    if (player.Alive && ahead > 0.6f && ahead <= _config.Drop.Reach + BodyReach && aside <= _config.DropHalf + BodyReach)
                    {
                        Catch(player, KeeperBlow.Drop, 0, Forward);
                    }
                }
            }

            if (!_leftArc && Time >= KeeperMoves.DropTo)
            {
                LeaveArc();
            }

            EndsAfter(KeeperMoves.DropTo, _config.Drop.After);
        }

        /// <summary>The way the lantern went stays in the air.</summary>
        void LeaveArc()
        {
            Vector2 span = KeeperMoves.ArcFrames(Act), ahead = Forward, right = Right;
            bool upright = Act == KeeperAct.Drop;
            var points = new Vector3[ArcPoints];
            for (int i = 0; i < ArcPoints; i++)
            {
                Vector3 local = KeeperMoves.Lantern(Act, Mathf.Lerp(span.x, span.y, i / (ArcPoints - 1f)));
                Vector2 at = Position + right * local.x + ahead * local.z;
                // Those of the two swings hang at the height of a chest.
                points[i] = new Vector3(at.x, upright ? Below(Mathf.Max(local.y, 0.35f)) : Mathf.Lerp(local.y, 1.15f, 0.65f), at.y);
            }

            Leave(points, upright);
        }

        void Leave(Vector3[] points, bool upright)
        {
            _leftArc = true;
            if (_arcs.Count == 0)
            {
                _arcsAge = 0f;
            }

            _arcs.Add(new KeeperArc(_arcsDrawn++, points, upright));
            Say(KeeperEventKind.ArcLeft, _arcs[_arcs.Count - 1].Number);
        }

        /// <summary>The top of an upright arc stays below 3 m, without a corner in it.</summary>
        static float Below(float height) => height < 1.6f ? height : 1.6f + 1.4f * (1f - Mathf.Exp((1.6f - height) / 1.4f));

        void TickArcs(float dt)
        {
            _arcsAge += _arcs.Count > 0 ? dt : 0f;
            foreach (KeeperArc arc in _arcs)
            {
                arc.Age += dt;
                arc.Flare = Act == KeeperAct.Shut ? FlareOf(_toCut.IndexOf(arc)) : 0f;
            }
        }

        float CutsAt(int place) => KeeperMoves.ShutAt + _config.ArcEvery * place;

        /// <summary>First the light runs through all of them once in their order, softly; then each one flares before it cuts.</summary>
        float FlareOf(int place)
        {
            if (place < 0)
            {
                return 0f;
            }

            float shows = 0.45f * Mathf.Clamp01(1f - Mathf.Abs(Time - 0.3f - _config.ArcEvery * place) / 0.2f);
            return Mathf.Max(shows, Mathf.Clamp01((Time - CutsAt(place) + _config.ArcFlare) / Mathf.Max(0.01f, _config.ArcFlare)));
        }

        void TickShut()
        {
            for (int i = 0; i < _toCut.Count; i++)
            {
                KeeperArc arc = _toCut[i];
                if (!Passed(CutsAt(i)) || !_arcs.Contains(arc))
                {
                    continue;
                }

                foreach (BossTarget player in _players)
                {
                    if (player.Alive && arc.Away(Flat(player)) <= _config.Arc.Reach * 0.5f + BodyReach + 0.1f)
                    {
                        Catch(player, KeeperBlow.Arc, 10 + i, Flat(player) - Position);
                    }
                }

                _arcs.Remove(arc);
                Say(KeeperEventKind.ArcCut, arc.Number);
            }

            if (Time >= CutsAt(Mathf.Max(0, _toCut.Count - 1)) + _config.Arc.After)
            {
                _toCut.Clear();
                Cracks = 0;
                Rests(0f, _config.Arc.After);
            }
        }

        /// <summary>A blow on a hanging arc: its light goes home into the lantern, and he turns to whoever it was.</summary>
        public bool CutLoose(int number, int player)
        {
            KeeperArc arc = _arcs.Find(one => one.Number == number);
            if (arc == null || Stage != KeeperStage.Fight)
            {
                return false;
            }

            _arcs.Remove(arc);
            Cracks++;
            _cutter = player;
            Say(KeeperEventKind.ArcLoosed, number);
            if (Cracks >= _config.CutsToBurst(Together, Beyond) && Act != KeeperAct.Open)
            {
                Burst();
            }

            return true;
        }

        void Burst()
        {
            _arcs.Clear();
            _toCut.Clear();
            Cracks = 0;
            Say(KeeperEventKind.Burst);
            OpenUp(KeeperOpening.Burst);
        }
    }
}
