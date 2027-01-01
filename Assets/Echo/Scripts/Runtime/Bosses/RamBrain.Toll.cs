using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The Clockhorn Ram strikes twelve (<see cref="RamToll"/>), from the second part of its fight on, always alone and never within a
    /// row: its spring clicks twelve times, then its horns and its hooves strike in a rhythm that never changes, each bar at somebody
    /// else. It comes on all the while. After the twelfth its spring has run out, and it stands open for long.
    /// </summary>
    public sealed partial class RamBrain
    {
        /// <summary>So near it comes for its horns, and its hooves come down so far short of whom they are for (m).</summary>
        const float HornsAway = 2.9f, HoovesShort = 0.4f;

        int _stroke;
        int _cut;
        int _notch;

        /// <summary>The stroke that comes next, or is under way (0 to 11); 12 once all are over.</summary>
        public int Stroke => _stroke;

        /// <summary>From now until that stroke lands (s).</summary>
        public float StrokeIn => RamToll.At(_config, _stroke) - PhaseTime;

        void ForgetToll()
        {
            _stroke = _notch = 0;
            _cut = -1;
        }

        void Toll()
        {
            Count(RamAttack.Twelve);
            SendEchoAway();
            ForgetToll();
            _near.Clear();
            _temper.Clear();
            _struck.Clear();
            _speed = 0f;
            Enter(RamPhase.Toll);
        }

        void TickToll(float dt, IReadOnlyList<BossTarget> players)
        {
            if (_notch < RamToll.Strokes && PhaseTime >= RamToll.NotchAt(_config, _notch))
            {
                _events.Add(new RamEvent(RamEventKind.Notch, Position, _notch++));
            }

            if (_stroke >= RamToll.Strokes)
            {
                if (PhaseTime >= RamToll.Over(_config))
                {
                    _spent = true;
                    Pant();
                }

                return;
            }

            bool hooves = RamToll.IsHooves(_stroke);
            float left = StrokeIn;
            if (left > (hooves ? 0f : RamToll.HalfSwing))
            {
                ComeOn(dt, left, hooves, players);
                return;
            }

            if (hooves)
            {
                Hoof(players);
                return;
            }

            if (_cut != _stroke)
            {
                _cut = _stroke;
                _struck.Clear();
                _events.Add(new RamEvent(RamEventKind.Stroke, Position, _stroke));
            }

            Cut(players, TollAngle, RamToll.ComesBack(_stroke), RamBlow.TollHorns);
            if (left <= -RamToll.HalfSwing)
            {
                _stroke++;
            }
        }

        void Hoof(IReadOnlyList<BossTarget> players)
        {
            _events.Add(new RamEvent(RamEventKind.Stroke, Hooves, _stroke));
            _stroke++;
            if (_stroke == RamToll.Strokes)
            {
                BothHooves(players);
                return;
            }

            Crush(players, Hooves, _config.TollRadius, RamBlow.TollHooves);
            Next(players);
        }

        /// <summary>Between two strokes it turns to whom it is after and comes nearer; before its hooves strike it bounds.</summary>
        void ComeOn(float dt, float left, bool hooves, IReadOnlyList<BossTarget> players)
        {
            if (!Find(players, out BossTarget target))
            {
                Next(players);
                return;
            }

            if (left < _config.TollLock)
            {
                return;
            }

            Vector2 off = Flat(target.Position) - Position;
            Turn(off, _config.TollAim, dt);
            bool stands = _stroke == 0 && left > _config.TollTurn; // while its spring winds it stays where it is
            float gap = off.magnitude - (hooves ? _config.StampAhead + HoovesShort : HornsAway);
            if (!stands && gap > 0f && Vector2.Angle(Forward, off) < 60f)
            {
                Position = _court.KeepOut(Position + Forward * Mathf.Min(gap, (hooves ? _config.TollLeap : _config.TollStep) * dt), WallRoom, _config.EdgeKeep);
            }
        }

        /// <summary>Where its horns are in the swing that is under way (degrees, to the right of straight ahead).</summary>
        float TollAngle
        {
            get
            {
                float u = Mathf.Clamp01((RamToll.HalfSwing - StrokeIn) / (2f * RamToll.HalfSwing));
                return Mathf.Lerp(_config.SweepAngle, -_config.SweepAngle, RamToll.ComesBack(_stroke) ? 1f - u : u);
            }
        }

        float TimeToTollHorns(Vector2 at)
        {
            if (_stroke >= RamToll.Strokes || RamToll.IsHooves(_stroke) || !InSweep(at, out float angle))
            {
                return -1f;
            }

            float share = Mathf.InverseLerp(_config.SweepAngle, -_config.SweepAngle, angle);
            share = RamToll.ComesBack(_stroke) ? 1f - share : share;
            float left = StrokeIn + Mathf.Lerp(-RamToll.HalfSwing, RamToll.HalfSwing, share);
            return left > 0f ? left : -1f;
        }

        float TimeToTollHooves(Vector2 at)
        {
            if (_stroke >= RamToll.Strokes || !RamToll.IsHooves(_stroke))
            {
                return -1f;
            }

            // It is still bounding: whoever is before it is as good as under them.
            float left = StrokeIn, bound = _config.TollLeap * Mathf.Max(0f, left - _config.TollLock);
            Vector2 off = at - Hooves;
            off -= Forward * Mathf.Clamp(Vector2.Dot(off, Forward), 0f, bound);
            return left > 0f && off.magnitude < (_stroke == RamToll.Strokes - 1 ? _config.StampRadius : _config.TollRadius) ? left : -1f;
        }
    }
}
