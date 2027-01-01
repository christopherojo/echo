using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>A snowball from the stands on its way through the air (heights count from the floor of her ground).</summary>
    public sealed class DrumSnowball
    {
        readonly Vector3 _from;
        readonly float _arch, _rests;
        float _age;

        internal DrumSnowball(Vector3 from, Vector2 to, float flight, float arch, float rests)
        {
            _from = from;
            To = to;
            Flight = flight;
            _arch = arch;
            _rests = rests;
            Place = from;
        }

        /// <summary>Where it comes down.</summary>
        public Vector2 To { get; }

        /// <summary>How long it is in the air, and how long until it lands (s).</summary>
        public float Flight { get; }
        public float Left => Flight - _age;
        public Vector3 Place { get; private set; }

        /// <summary>Somebody has sent it back, and it flies at her.</summary>
        public bool GoesBack { get; internal set; }
        public Vector2 Way => (To - new Vector2(_from.x, _from.z)).normalized;

        internal void Fly(float deltaTime)
        {
            _age += deltaTime;
            float u = Mathf.Clamp01(_age / Flight);
            Place = new Vector3(Mathf.Lerp(_from.x, To.x, u), Mathf.Lerp(_from.y, _rests, u) + 4f * _arch * u * (1f - u), Mathf.Lerp(_from.z, To.y, u));
        }

        /// <summary>True when it is there.</summary>
        internal bool FlyBack(Vector3 at, float step)
        {
            Place = Vector3.MoveTowards(Place, at, step);
            return (Place - at).sqrMagnitude < 0.25f;
        }
    }

    /// <summary>
    /// The Drum Captain and the weather: at her sign the crowd throws snowballs, one leaves with each beat and comes down on a beat, and a
    /// stroke of her drum raises a gale that blows away from her over the court, with which she rushes.
    /// </summary>
    public sealed partial class DrumCaptainBrain
    {
        /// <summary>The wind lets go of people this near the edge, over so many metres, so that nobody is pinned there (m).</summary>
        const float CalmAtEdge = 1.2f, CalmsOver = 2f;

        /// <summary>How quickly the crowd sees where somebody is running (1/s), and how wide a player is for a snowball (m).</summary>
        const float SeesWay = 6f, PlayerWide = 0.35f;

        /// <summary>What comes back at her strikes her this high (m).</summary>
        const float ChestHigh = 1.9f;

        /// <summary>No beat: nothing is missed, no gale blows.</summary>
        const double Never = -99d;

        readonly List<DrumSnowball> _balls = new List<DrumSnowball>();
        readonly Vector2[] _was = new Vector2[MostPlayers], _runs = new Vector2[MostPlayers];
        int _toThrow, _thrownAt = -1;
        double _throwsFrom, _sinceThrow, _sinceGale, _galeFrom = Never, _galeUntil = Never, _missed = Never;
        Vector2 _rushWay = Vector2.up;

        /// <summary>The crowd's snowballs that are in the air now.</summary>
        public IReadOnlyList<DrumSnowball> Snowballs => _balls;

        /// <summary>Where her gale blows, and how strong it is now (0 to 1).</summary>
        public Vector2 Wind { get; private set; } = Vector2.up;
        public float Gale => !Fighting || !Clock.Runs || Clock.Beats <= _galeFrom || Clock.Beats >= _galeUntil ? 0f
            : Mathf.Min(1f, (float)(Clock.Beats - _galeFrom), (float)(_galeUntil - Clock.Beats));

        /// <summary>How fast the gale pushes somebody there now (m/s). It swells with each beat, and lets go of them near the edge.</summary>
        public Vector2 PushAt(Vector2 at)
        {
            float gale = Gale;
            if (gale <= 0f)
            {
                return Vector2.zero;
            }

            float swell = 1f - _config.GaleSwells * (1f - Mathf.Exp(-2.5f * Clock.InBeat));
            return Wind * (_config.GalePush * gale * swell * Mathf.Clamp01((ToEdge(at, Wind) - CalmAtEdge) / CalmsOver));
        }

        /// <summary>How much faster and further something goes that way in her gale (times).</summary>
        float Carry(Vector2 way) => 1f + _config.GaleCarries * Gale * Vector2.Dot(way, Wind);

        /// <summary>Where everybody is running, and who has just begun to drink.</summary>
        void Follow(float deltaTime)
        {
            for (int i = 0; i < _targets.Count && i < MostPlayers; i++)
            {
                Vector2 at = Flat(_targets[i]), step = at - _was[i];
                _was[i] = at;

                // Further in a moment than anybody runs: they were put there.
                bool jumped = deltaTime <= 0f || step.magnitude > 1f;
                _runs[i] = jumped ? Vector2.zero : Vector2.Lerp(_runs[i], step / deltaTime, 1f - Mathf.Exp(-SeesWay * deltaTime));
                SeeDrink(i);
            }
        }

        // ---- snowballs ----------------------------------------------------------------------------------------------------------

        void CallForSnow(double beat)
        {
            _toThrow = At(_config.Snowballs) + BeyondTwo * _config.SnowballsForEach;
            _throwsFrom = beat;
            _sinceThrow = 0d;
        }

        /// <summary>One with each beat, for one after the other; against three and four two at a time.</summary>
        void ThrowBalls(double before, double now)
        {
            for (double beat = Math.Floor(before) + 1d; beat <= now && _toThrow > 0; beat += 1d)
            {
                if (beat < _throwsFrom - 0.01d)
                {
                    continue;
                }

                for (int i = BeyondTwo > 0 ? 2 : 1; i > 0 && _toThrow > 0; i--)
                {
                    _toThrow--;
                    ThrowOne();
                }

                _events.Add(DrumEvent.CrowdThrows);
            }
        }

        void ThrowOne()
        {
            _thrownAt = After(_thrownAt);
            if (_thrownAt < 0)
            {
                return;
            }

            // Where they will be; but one in three is for whoever stops just then.
            float flight = _config.SnowballFlight * Clock.BeatLength, leads = _dice.Next(3) == 0 ? 0f : _config.SnowballLeads;
            Vector2 to = Flat(_targets[_thrownAt]) + (_thrownAt < MostPlayers ? _runs[_thrownAt] : Vector2.zero) * (flight * leads);
            to = _middle + Vector2.ClampMagnitude(to - _middle, _radius - 0.4f);

            // From one side of the stands and then from the other.
            float angle = Mathf.Lerp(_config.StandsArc.x, _config.StandsArc.y, (float)_dice.NextDouble()) * (_toThrow % 2 == 0 ? 1f : -1f) * Mathf.Deg2Rad;
            Vector2 from = _middle + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * _config.StandsRadius;
            _balls.Add(new DrumSnowball(new Vector3(from.x, _config.StandsHeight, from.y), to, flight, _config.SnowballArch, _config.SnowballRadius * 0.6f));
        }

        /// <summary>The next of those who stand, -1 for nobody.</summary>
        int After(int who)
        {
            for (int i = 1; i <= _targets.Count; i++)
            {
                int next = (Mathf.Max(who, -1) + i) % _targets.Count;
                if (_targets[next].Alive)
                {
                    return next;
                }
            }

            return -1;
        }

        void RunBalls(float deltaTime)
        {
            for (int i = _balls.Count - 1; i >= 0; i--)
            {
                if (i >= _balls.Count)
                {
                    // The last one took the beat from her, and the rest went with it.
                    continue;
                }

                DrumSnowball ball = _balls[i];
                if (ball.GoesBack)
                {
                    if (ball.FlyBack(new Vector3(Position.x, ChestHigh + Height, Position.y), _config.SnowballBackSpeed * deltaTime))
                    {
                        _balls.RemoveAt(i);
                        ComesHome(ball);
                    }

                    continue;
                }

                ball.Fly(deltaTime);
                bool lands = ball.Left <= 0f, strikes = false;
                foreach (BossTarget target in _targets)
                {
                    if (Meets(ball, target, lands))
                    {
                        strikes = true;
                        _strikes.Add(new DrumStrike(target.Id, DrumBlow.Snowball, ball.Way, new Vector2(ball.Place.x, ball.Place.z) - ball.Way, ball: ball));
                    }
                }

                if (lands || strikes)
                {
                    _balls.RemoveAt(i);
                }
            }
        }

        /// <summary>It touches them in the air, or bursts on the ground beside them.</summary>
        bool Meets(DrumSnowball ball, BossTarget target, bool lands)
        {
            if (!target.Alive)
            {
                return false;
            }

            Vector3 at = target.Position, off = ball.Place - at;
            off.y = ball.Place.y - Mathf.Clamp(ball.Place.y, at.y + 0.2f, at.y + 1.6f);
            return off.magnitude <= _config.SnowballRadius + PlayerWide || lands && at.y < _config.SnowballRadius && Vector2.Distance(Flat(target), ball.To) <= _config.SnowballBurst;
        }

        /// <summary>How soon the next snowball strikes somebody who stays where they are (s), -1 for none; and which it is.</summary>
        public float TimeToBall(BossTarget player, out DrumSnowball which)
        {
            float soonest = -1f;
            which = null;
            foreach (DrumSnowball ball in _balls)
            {
                if (player.Alive && !ball.GoesBack && (soonest < 0f || ball.Left < soonest) && Vector2.Distance(Flat(player), ball.To) <= _config.SnowballBurst)
                {
                    soonest = Mathf.Max(0.01f, ball.Left);
                    which = ball;
                }
            }

            return soonest;
        }

        /// <summary>A sword has gone through one. True: in the right moment, and it flies back at her. False: it is only snow.</summary>
        public bool CutBall(DrumSnowball ball)
        {
            bool back = ball.GoesBack || ball.Left <= _config.SnowballBackWithin && SendBack(ball);
            if (!back)
            {
                _balls.Remove(ball);
            }

            return back;
        }

        /// <summary>A blade held against it, or swung at it just in time, sends it back; false when there is no fight for it any more.</summary>
        public bool SendBack(DrumSnowball ball)
        {
            if (!Fighting || IsOpen)
            {
                return false;
            }

            ball.GoesBack = true;
            if (!_balls.Contains(ball))
            {
                _balls.Add(ball);
            }

            return true;
        }

        /// <summary>It strikes her: a wrong note, and while she marches the next stroke of her drum is missing too.</summary>
        void ComesHome(DrumSnowball ball)
        {
            _events.Add(DrumEvent.SnowballBack);
            _sinceStruck = 0d;
            if (IsBare || Phase == DrumPhase.Moving && !MindsNotes(Cue.Take))
            {
                return;
            }

            if (Phase == DrumPhase.Marching)
            {
                _missed = Clock.StrokeAfter(Clock.Beats);
                _rest++;
            }

            _lastNote = Clock.Beats;
            Trip(Side(new Vector2(ball.Place.x, ball.Place.z) - ball.Way) < 0f);
        }

        // ---- the gale -----------------------------------------------------------------------------------------------------------

        /// <summary>It will blow from her at whoever she goes for, a little to one side.</summary>
        void RaiseGale(int beat)
        {
            Vector2 way = TargetAt - Position;
            way = way.sqrMagnitude > 0.25f ? way.normalized : Facing;

            // Never out of the court from its edge: over it.
            way = ToEdge(Position, way) < _radius * 0.6f && Position != _middle ? (_middle - Position).normalized : way;
            Wind = Rotate(way, Mathf.Lerp(-25f, 25f, (float)_dice.NextDouble()));
            _galeFrom = beat + 2;
            _galeUntil = _galeFrom + At(_config.GaleBeats);
            _sinceGale = 0d;
        }

        /// <summary>There is enough of the gale left for it, and somebody stands down the wind.</summary>
        bool CanRush => Gale > 0.5f && _galeUntil - Clock.Beats > 3d && (TargetAt - Position).magnitude > 2.5f && Vector2.Angle(Wind, TargetAt - Position) <= _config.RushOff + 10f
            && ToEdge(Position, Wind) > _config.RushLength * 0.6f;

        Vector2 RushAt => Rotate(Wind, Mathf.Clamp(Vector2.SignedAngle(Wind, TargetAt - Position), -_config.RushOff, _config.RushOff));

        void RushOn(double before, double now)
        {
            double from = Cue.Land - 1d;
            if (now < from)
            {
                if (now < from - _config.Lock && TargetAt != Position)
                {
                    _rushWay = RushAt;
                }

                return;
            }

            if (before >= Cue.Land)
            {
                return;
            }

            if (before < from)
            {
                _struck.Clear();
                Facing = _rushWay;
            }

            float was = Mathf.Clamp01((float)(before - from)), is_ = Mathf.Clamp01((float)(now - from));
            MoveBy(_rushWay * (_config.RushLength * (is_ - was)));
            foreach (BossTarget target in _targets)
            {
                Vector2 off = Flat(target) - Position;
                float along = Vector2.Dot(off, _rushWay), aside = Vector2.Dot(off, RightOf(_rushWay));
                if (target.Position.y < _config.BodyHeight * 0.6f && along > -0.5f && along <= _config.RushAhead && Mathf.Abs(aside) <= _config.RushHalfWidth)
                {
                    // Off to the side they were on: out of her way.
                    Strike(target, DrumBlow.Rush, (_rushWay + RightOf(_rushWay) * (aside < 0f ? -0.7f : 0.7f)).normalized, Position);
                }
            }
        }

        /// <summary>On her line, and she hasn't come past yet.</summary>
        bool IsBeforeRush(Vector2 at, out float along)
        {
            Vector2 off = at - Position;
            along = Vector2.Dot(off, _rushWay);
            float left = _config.RushLength * Mathf.Min(1f, (float)(Cue.Land - Clock.Beats));
            return along > -0.5f && along <= left + _config.RushAhead && Mathf.Abs(Vector2.Dot(off, RightOf(_rushWay))) <= _config.RushHalfWidth;
        }
    }
}
