using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>How the Ray hangs in the air at one moment. Angles in degrees.</summary>
    public struct RayPose
    {
        /// <summary>Under the middle of its body (x, z).</summary>
        public Vector2 Position;

        /// <summary>Clockwise from +Z, seen from above.</summary>
        public float Heading;

        /// <summary>Its belly above the water (m).</summary>
        public float Height;

        /// <summary>Nose up.</summary>
        public float Pitch;

        /// <summary>Right side down.</summary>
        public float Roll;

        /// <summary>Each wing up from its shoulder, and its outer half up from the inner.</summary>
        public float WingL, WingR, CurlL, CurlR;

        /// <summary>The tail to the right, and up.</summary>
        public float Tail, TailUp;

        public readonly Vector2 Forward => Way(Heading);
        public readonly Vector2 Right => new Vector2(Forward.y, -Forward.x);

        /// <summary>A point as it sees it: to its right, ahead.</summary>
        public readonly Vector2 Seen(Vector2 point)
        {
            Vector2 off = point - Position;
            return new Vector2(Vector2.Dot(off, Right), Vector2.Dot(off, Forward));
        }

        public static Vector2 Way(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        public static float HeadingOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
    }

    public enum RayAttack
    {
        /// <summary>One wing low past its target. Jump the wing, pass on its raised side, or parry its edge.</summary>
        Rake,

        /// <summary>Up out of the water under its target. All of its body: no blade holds that.</summary>
        Breach,

        /// <summary>Across the whole pool, touching the water like a flat stone. Too heavy for a parry as well.</summary>
        Skip,

        /// <summary>Out of the deep, up, and down on a place it chooses only up there: this is the fall. Too heavy as well.</summary>
        Plunge,
    }

    /// <summary>What part of it a player ran into.</summary>
    public enum RayBlow
    {
        Wing,
        Body,
        Burst,
        Landing,
        Tail,
    }

    /// <summary>The oval pool it lives in (x, z).</summary>
    public readonly struct PoolShape
    {
        public readonly Vector2 Centre;
        public readonly Vector2 Radii;

        public PoolShape(Vector2 centre, Vector2 radii)
        {
            Centre = centre;
            Radii = radii;
        }

        /// <summary>0 in the middle, 1 at the edge.</summary>
        public float Share(Vector2 at)
        {
            Vector2 off = at - Centre;
            return new Vector2(off.x / Radii.x, off.y / Radii.y).magnitude;
        }

        /// <summary>The nearest spot within that share of it, straight toward the middle.</summary>
        public Vector2 Keep(Vector2 at, float share)
        {
            float now = Share(at);
            return now <= share ? at : Centre + (at - Centre) * (share / now);
        }

        /// <summary>The spot on the oval of that share in this direction from the middle.</summary>
        public Vector2 Rim(Vector2 way, float share)
        {
            way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector2.up;
            return Centre + way * (share / new Vector2(way.x / Radii.x, way.y / Radii.y).magnitude);
        }

        /// <summary>How far one can go from here before leaving that share of it; 0 from outside looking out.</summary>
        public float Exit(Vector2 from, Vector2 way, float share)
        {
            Vector2 p = from - Centre;
            var a = new Vector2(way.x / Radii.x, way.y / Radii.y);
            var b = new Vector2(p.x / Radii.x, p.y / Radii.y);
            float aa = Vector2.Dot(a, a), ab = Vector2.Dot(a, b), c = Vector2.Dot(b, b) - share * share;
            float under = ab * ab - aa * c;
            return under <= 0f ? 0f : Mathf.Max(0f, (-ab + Mathf.Sqrt(under)) / aa);
        }
    }

    /// <summary>
    /// One strike of the Ray from its first moment to its last, engine-free: fixed once begun, so that anyone can see where
    /// it goes, and the same for the Ray and for its reflection.
    /// </summary>
    public sealed class RayFlight
    {
        // Shares of a run spent picking up speed and braking.
        const float SpeedUp = 0.1f, Brake = 0.22f;

        // The wing's line lies a little ahead of the body's middle.
        const float WingAhead = 0.3f;
        const float PlayerRadius = 0.4f;
        const float BodyHalfWidth = 1.2f, BodyHalfLength = 3.6f, BodyTall = 1.9f;

        // Out of the water it can be hit by for this long.
        const float BurstTime = 0.16f, LandTime = 0.12f, PlungeLandTime = 0.03f;

        /// <summary>Whoever is this near to where it comes out or down is warned as well (m).</summary>
        const float Near = 0.8f;

        // How the wings are held as a rake begins, and as it cuts.
        public const float RaisedWing = 44f, LowWing = -40f, LowCurl = 38f, HighWing = 34f;
        public const float RakeHeight = 0.5f, SkipHeight = 0.7f, FoldedWing = 52f;

        readonly MirrorRayConfig _config;
        readonly int _touches;
        readonly float _turnsFrom;

        RayFlight(MirrorRayConfig config, RayAttack attack, Vector2 from, float heading, int side, float distance, float length, float? turnsFrom = null)
        {
            _turnsFrom = turnsFrom ?? heading;
            _config = config;
            Attack = attack;
            From = from;
            Heading = heading;
            Side = side;
            Distance = distance;
            Length = length;
            _touches = attack == RayAttack.Skip ? Mathf.Max(1, Mathf.RoundToInt(distance / config.SkipStep)) : 0;
        }

        public RayAttack Attack { get; }
        public Vector2 From { get; }
        public float Heading { get; }

        /// <summary>The low wing: 1 right, -1 left.</summary>
        public int Side { get; }
        public float Distance { get; }

        /// <summary>How long it takes (s).</summary>
        public float Length { get; }

        public static RayFlight Rake(MirrorRayConfig config, Vector2 from, float heading, int side, float distance) =>
            new RayFlight(config, RayAttack.Rake, from, heading, side, distance, RunTime(distance, config.RakeSpeed));

        public static RayFlight Skip(MirrorRayConfig config, Vector2 from, float heading, float distance) =>
            new RayFlight(config, RayAttack.Skip, from, heading, 1, distance, RunTime(distance, config.SkipSpeed));

        public static RayFlight Breach(MirrorRayConfig config, Vector2 from, float heading) =>
            new RayFlight(config, RayAttack.Breach, from, heading, 1, config.BreachDistance, config.BreachTime);

        /// <summary>The fall, from the top of its leap onto a place.</summary>
        /// <param name="heading">It looked this way as it came up; on its way down it turns to where it lands.</param>
        public static RayFlight Plunge(MirrorRayConfig config, Vector2 from, Vector2 to, float heading)
        {
            Vector2 way = to - from;
            return new RayFlight(config, RayAttack.Plunge, from, way.sqrMagnitude > 0.01f ? RayPose.HeadingOf(way) : heading, 1, way.magnitude, config.PlungeFalls, heading);
        }

        /// <summary>The heading from which the middle of the low wing passes over a target.</summary>
        public static float RakeHeading(MirrorRayConfig config, Vector2 from, Vector2 target, int side)
        {
            Vector2 to = target - from;
            float aside = Mathf.Asin(Mathf.Clamp(config.RakeAim / Mathf.Max(to.magnitude, 0.01f), 0f, 0.98f)) * Mathf.Rad2Deg;
            return RayPose.HeadingOf(to) - side * aside;
        }

        static float RunTime(float distance, float speed) => distance / (speed * (1f - (SpeedUp + Brake) * 0.5f));

        /// <summary>Share of the way covered after a share of the time.</summary>
        static float Run(float u)
        {
            u = Mathf.Clamp01(u);
            float whole = 1f - (SpeedUp + Brake) * 0.5f;
            if (u < SpeedUp)
            {
                return u * u / (2f * SpeedUp) / whole;
            }

            float left = 1f - u;
            return left < Brake ? 1f - left * left / (2f * Brake) / whole : (u - SpeedUp * 0.5f) / whole;
        }

        Vector2 At(float t) => From + RayPose.Way(Heading) * (Distance * Over(Mathf.Clamp01(t / Length)));

        /// <summary>A plunge goes over its place first, and then only down.</summary>
        float Over(float u) => Attack == RayAttack.Plunge ? u * (2f - u) : Run(u);

        public Vector2 End => At(Length);

        /// <summary>When a skip touches the water: each time, and at its end.</summary>
        public int TouchesBy(float t) => Attack != RayAttack.Skip ? 0 : Mathf.FloorToInt(Run(t / Length) * _touches + 0.0001f);
        public int Touches => _touches;

        public RayPose Pose(float t)
        {
            t = Mathf.Clamp(t, 0f, Length);
            var pose = new RayPose { Position = At(t), Heading = Heading };
            float u = t / Length;
            switch (Attack)
            {
                case RayAttack.Rake:
                {
                    // The raised wing comes down as it starts and scrapes along; the other goes up.
                    float drop = Mathf.SmoothStep(0f, 1f, t / 0.16f);
                    float low = Mathf.Lerp(RaisedWing, LowWing, drop), curl = Mathf.Lerp(12f, LowCurl, drop);
                    float high = Mathf.Lerp(-6f, HighWing, drop);
                    pose.WingR = Side > 0 ? low : high;
                    pose.WingL = Side > 0 ? high : low;
                    pose.CurlR = Side > 0 ? curl : 8f;
                    pose.CurlL = Side > 0 ? 8f : curl;
                    pose.Height = Mathf.Lerp(0.9f, RakeHeight, drop);
                    pose.Roll = Side * Mathf.Lerp(-16f, 9f, drop);
                    pose.TailUp = 8f;
                    break;
                }

                case RayAttack.Skip:
                {
                    float arc = Mathf.Abs(Mathf.Sin(Mathf.PI * Run(u) * _touches));
                    float falling = Mathf.Cos(Mathf.PI * Run(u) * _touches) * (Mathf.FloorToInt(Run(u) * _touches) % 2 == 0 ? 1f : -1f);
                    pose.Height = Mathf.Lerp(SkipHeight, 0f, u * 6f) + 1.1f * arc;
                    pose.Pitch = 14f * falling * (u < 0.98f ? 1f : 0f);
                    pose.WingL = pose.WingR = Mathf.Lerp(FoldedWing, FoldedWing - 16f, arc);
                    pose.CurlL = pose.CurlR = -26f;
                    pose.TailUp = 14f * arc;
                    break;
                }

                case RayAttack.Breach:
                {
                    // Up on its tail, over, and flat on its belly.
                    float up = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f));
                    pose.Height = -1.6f * (1f - Mathf.Clamp01(u * 7f)) + _config.BreachHeight * up;
                    pose.Pitch = Mathf.Lerp(74f, -14f, Mathf.SmoothStep(0f, 1f, u * 1.12f)) * Mathf.Clamp01((1f - u) * 10f);
                    float spread = Mathf.SmoothStep(0f, 1f, (u - 0.15f) / 0.5f);
                    pose.WingL = pose.WingR = Mathf.Lerp(-48f, 30f, spread) * Mathf.Clamp01((1f - u) * 6f);
                    pose.CurlL = pose.CurlR = Mathf.Lerp(-30f, 14f, spread);
                    pose.TailUp = Mathf.Lerp(-10f, 22f, u);
                    break;
                }

                case RayAttack.Plunge:
                {
                    // Nose down, faster and faster. The air presses its wings up; as it hits the water they slap down.
                    float flat = Mathf.Clamp01((1f - u) * 9f);
                    pose.Heading = Mathf.LerpAngle(_turnsFrom, Heading, u * 2.5f);
                    pose.Height = _config.PlungeHigh * (1f - u * u);
                    pose.Pitch = Mathf.Lerp(LeapEnds, -42f, Mathf.SmoothStep(0f, 1f, u * 1.6f)) * flat;
                    pose.WingL = pose.WingR = Mathf.Lerp(LeapWing, 60f, u * 2.2f) * flat;
                    pose.CurlL = pose.CurlR = 14f;
                    pose.TailUp = Mathf.Lerp(-8f, 26f, u);
                    break;
                }
            }

            return pose;
        }

        // How it hangs at the top of its leap, where its fall begins.
        const float LeapEnds = 8f, LeapWing = 20f;

        /// <summary>How it shoots up out of the water before a <see cref="Plunge"/>.</summary>
        /// <param name="u">0 as it breaks through, 1 at the top.</param>
        public static RayPose Leap(MirrorRayConfig config, Vector2 at, float heading, float u)
        {
            u = Mathf.Clamp01(u);
            float up = 1f - (1f - u) * (1f - u);
            float wing = Mathf.Lerp(-48f, LeapWing, Mathf.SmoothStep(0f, 1f, u));
            return new RayPose
            {
                Position = at,
                Heading = heading,
                Height = Mathf.Lerp(-1.6f, config.PlungeHigh, up),
                Pitch = Mathf.Lerp(78f, LeapEnds, u * u),
                WingL = wing,
                WingR = wing,
                CurlL = Mathf.Lerp(-30f, 14f, u),
                CurlR = Mathf.Lerp(-30f, 14f, u),
                TailUp = Mathf.Lerp(-16f, -8f, u),
            };
        }

        /// <summary>Whether it catches a player between two moments of it, and with what.</summary>
        public bool Catches(float before, float now, Vector3 player, float floor, out RayBlow blow)
        {
            blow = RayBlow.Body;
            var at = new Vector2(player.x, player.z);
            float feet = player.y - floor;
            RayPose was = Pose(before), is_ = Pose(now);
            if (Attack == RayAttack.Plunge)
            {
                blow = RayBlow.Landing;
                return now >= Length - PlungeLandTime && (at - End).magnitude < _config.PlungeRadius && feet < 1.4f;
            }

            if (Attack == RayAttack.Breach)
            {
                if (before <= BurstTime && (at - From).magnitude < _config.BurstRadius + PlayerRadius * 0.5f && feet < 3f)
                {
                    blow = RayBlow.Burst;
                    return true;
                }

                blow = RayBlow.Landing;
                return now >= Length - LandTime && (at - End).magnitude < _config.LandRadius && feet < 1.4f;
            }

            Vector2 seen = is_.Seen(at);
            float aheadBefore = was.Seen(at).y;
            if (Attack == RayAttack.Skip)
            {
                return Mathf.Abs(seen.x) < _config.SkipHalfWidth && seen.y < BodyHalfLength + PlayerRadius && aheadBefore > -BodyHalfLength * 0.6f
                    && feet < is_.Height + BodyTall;
            }

            if (now > Length * 0.93f)
            {
                return false; // braked: it only pushes
            }

            if (Mathf.Abs(seen.x) < BodyHalfWidth && seen.y < BodyHalfLength && aheadBefore > -1.5f)
            {
                return feet < is_.Height + BodyTall;
            }

            blow = RayBlow.Wing;
            float out_ = seen.x * Side;
            float half = _config.RakeHalfDepth + PlayerRadius;
            return out_ >= BodyHalfWidth && out_ < _config.RakeReach + PlayerRadius * 0.5f && feet < _config.RakeHeight && seen.y - WingAhead < half && aheadBefore - WingAhead > -half;
        }

        /// <summary>When the low wing of a rake reaches someone (s from its start); -1 if it passes them by.</summary>
        public float WingReaches(Vector3 player)
        {
            if (Attack != RayAttack.Rake)
            {
                return -1f;
            }

            Vector2 seen = Pose(0f).Seen(new Vector2(player.x, player.z));
            float out_ = seen.x * Side, along = seen.y - WingAhead - _config.RakeHalfDepth;
            return out_ < BodyHalfWidth || out_ > _config.RakeReach + 0.3f || along > Distance ? -1f : When(along);
        }

        /// <summary>When its body itself reaches someone, or comes down on them (s from its start); -1 if it doesn't.</summary>
        public float BodyReaches(Vector3 player)
        {
            var at = new Vector2(player.x, player.z);
            if (Attack == RayAttack.Breach || Attack == RayAttack.Plunge)
            {
                bool plunges = Attack == RayAttack.Plunge;
                return (at - End).magnitude < (plunges ? _config.PlungeRadius : _config.LandRadius) + Near ? Length - (plunges ? PlungeLandTime : LandTime) : -1f;
            }

            Vector2 seen = Pose(0f).Seen(at);
            float along = seen.y - BodyHalfLength - PlayerRadius;
            return Mathf.Abs(seen.x) > (Attack == RayAttack.Skip ? _config.SkipHalfWidth : BodyHalfWidth) || along <= 0f || along > Distance ? -1f : When(along);
        }

        /// <summary>When it has come so far (s from its start).</summary>
        float When(float along)
        {
            float low = 0f, high = 1f;
            for (int i = 0; i < 14; i++)
            {
                float middle = (low + high) * 0.5f;
                if (Run(middle) * Distance < along)
                {
                    low = middle;
                }
                else
                {
                    high = middle;
                }
            }

            return high * Length;
        }
    }
}
