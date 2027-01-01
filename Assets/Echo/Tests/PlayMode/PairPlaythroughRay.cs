using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Player;
using Echo.World;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The Mirror Ray, fought by a pair who jump its low wing and are where its relays come to rest before it is, each on a side of its
    /// own. Between two attacks one of them plants an echo: its waves break the reflection, or draw the Ray down where nobody stands.
    /// </summary>
    sealed class PairPlaythroughRay : PairFight
    {
        readonly MirrorRay _ray = Object.FindAnyObjectByType<MirrorRay>();
        readonly RayPool _pool = Object.FindAnyObjectByType<RayPool>();

        // Where both were a frame ago, and who is on their feet: they share out the sides by that.
        readonly Vector2[] _at = new Vector2[2];
        readonly bool[] _stands = new bool[2];
        int _shared = -1;
        bool _crossed;

        // Seen from outside: how many openings there were, what they brought, and how much was left at the end of each lost try.
        readonly List<string> _tries = new List<string>();
        int _openings, _before, _lures, _lost, _since;
        float _left = 1f, _done;
        bool _wasLured;

        MirrorRayBrain B => _ray.Brain;
        protected override BossChain Chain => B?.Chain;

        public PairPlaythroughRay(PairSkill skill, int seed) : base(skill, seed)
        {
        }

        public override string Name => "Mirror Ray";
        public override bool LeavesPiece => true;
        public override bool Begun => _pool.State == CourtState.Fighting;
        public override bool Won => _ray.IsSettled;
        public override int Wipes => _pool.Wipes;
        public override float Left => _ray.Charge.Fraction;
        public override bool IsOpen => B.IsOpen(0) || B.IsOpen(1);
        public override bool Threatens => B.Phase == RayPhase.Strike || B.Phase == RayPhase.Aim || B.Phase == RayPhase.Lash || B.Phase == RayPhase.Under || B.Phase == RayPhase.Swell || B.Phase == RayPhase.Deep || B.Phase == RayPhase.Leap || B.EchoFlight != null || _ray.Waves.Count > 0;
        public override string Doing => B.EchoFlight != null ? $"Echo of {B.EchoAttack}" : $"{B.Phase} {B.Attack}";
        public override Vector2 At => B.Pose.Position;

        public override IDictionary<string, object> More => new Dictionary<string, object>
        {
            ["openings"] = _openings, ["chargePerOpening"] = Mathf.RoundToInt(_done * _ray.Charge.Max / Mathf.Max(1, _openings)), ["leftAtEachWipe"] = _tries,
            ["echoesPlanted"] = Planted, ["lured"] = B.Lures, ["reflectionsBroken"] = B.Broken,
        };

        public override void Tick()
        {
            if (_pool.Wipes != _lost)
            {
                _lost = _pool.Wipes;
                _tries.Add($"{_left:P0} after {_since} openings");
                (_since, _left) = (0, 1f);
            }

            if (B.Openings != _before)
            {
                // It doesn't fall for an echo twice running.
                _wasLured = B.Lures > _lures;
                (_before, _lures) = (B.Openings, B.Lures);
                _openings++;
                _since++;
            }

            if (Begun)
            {
                _done += Mathf.Max(0f, _left - Left);
                _left = Left;
            }
        }

        public override void Beat()
        {
            for (int side = 0; side < 2; side++)
            {
                _ray.StrikeRelay(side, Crushing(B.Pose.Forward));
            }
        }

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = h.Held;
            h.Held = Act.None;
            h.Stick = Vector2.zero;
            float dt = Time.deltaTime;
            _rollRest[who] -= dt;
            _jumpRest[who] -= dt;
            _parryRest[who] -= dt;
            Vector2 me = Flat(p.transform.position);
            (_at[who], _stands[who]) = (me, !p.IsDead);
            if (p.IsDead)
            {
                return;
            }

            // Over a wave they go on to where they want to be.
            Vector2? place = Place(who, players);
            Vector2 on = place.HasValue && (place.Value - me).magnitude > 0.7f ? (place.Value - me).normalized : Vector2.zero;
            if (_jumpRest[who] > 0.15f)
            {
                h.Held = Act.Jump;
                h.Stick = _overWave[who] ? on : Vector2.zero;
                return;
            }

            _overWave[who] = false;
            RayPose pose = B.Pose;
            Vector2 seen = pose.Seen(me);
            string stamp = $"{B.Attacks(RayAttack.Rake) + B.Attacks(RayAttack.Skip) * 100 + B.Attacks(RayAttack.Breach) * 10000 + B.Attacks(RayAttack.Plunge) * 1000000}";
            void Jump()
            {
                if (_jumpRest[who] <= 0f)
                {
                    h.Held = Act.Jump;
                    _jumpRest[who] = JumpRest;
                }
            }

            void Roll(Vector2 way)
            {
                h.Stick = way.normalized;
                if (_rollRest[who] <= 0f && was != Act.Roll)
                {
                    h.Held = Act.Roll;
                    _rollRest[who] = 0.75f;
                }
            }

            // Rings of water: jumped when they are about to arrive, and whoever runs against one meets it sooner.
            float wave = 9f;
            foreach ((RingWaves waves, float speed) in new[] { (_ray.Waves, _ray.Config.WaveSpeed), (_ray.Ripples, _ray.Config.WaveSpeed) })
            {
                for (int i = 0; i < waves.Count; i++)
                {
                    Vector2 to = waves.Centre(i) - me;
                    float gap = to.magnitude - waves.Radius(i), comes = (gap - _ray.Config.WaveHalfWidth) / Mathf.Max(1f, speed + Vector2.Dot(Flat(p.Velocity), to.normalized));
                    if (gap < 0f || !Will(who, "wave" + waves.Centre(i), Skill))
                    {
                        continue;
                    }

                    wave = Mathf.Min(wave, comes);
                    if (comes < 0.18f)
                    {
                        Jump();
                        _overWave[who] = true;
                        h.Stick = on;
                        return;
                    }
                }
            }

            // The straight ones off its wings the same way.
            float front = _ray.Fronts.TimeTo(me);
            if (front > 0f && Will(who, "front" + stamp + B.Slaps, Skill))
            {
                wave = Mathf.Min(wave, front);
                if (front < 0.18f)
                {
                    Jump();
                    _overWave[who] = true;
                    h.Stick = on;
                    return;
                }
            }

            // The low wing, its own and its reflection's.
            float wing = B.TimeToWing(p.transform.position), echo = B.EchoTimeToWing(p.transform.position);
            foreach ((float t, string name, RayPose comes) in new[] { (wing, "rake" + stamp, pose), (echo, "echo" + B.Echoes, B.EchoPose) })
            {
                if (t > 0f && t < 0.28f)
                {
                    // Against the way the wing sweeps: its body is already beside them by then.
                    Eyes[who] = me - comes.Forward * 5f;
                    if (Will(who, "parry" + name, Skill > 0.75f ? 0.6f : 0.4f))
                    {
                        if (t < 0.17f && Will(who, name, Skill * 0.8f) && _parryRest[who] <= 0f)
                        {
                            h.Held = Act.Parry;
                            _parryRest[who] = 0.5f;
                        }

                        return;
                    }

                    if (Will(who, name, Skill))
                    {
                        if (t < 0.25f)
                        {
                            Jump();
                        }

                        return;
                    }
                }
            }

            // Out of the way of its body.
            foreach ((RayFlight f, RayPose at, float time, string name) in new[] { (B.Flight, B.Pose, B.PhaseTime, "body" + stamp), (B.EchoFlight, B.EchoPose, 1f, "ebody" + B.Echoes) })
            {
                bool aims = f == null && name[0] == 'b' && B.Phase == RayPhase.Aim && B.PhaseTime > React && B.Attack == RayAttack.Skip || f == null && name[0] == 'e' && B.EchoUp && B.EchoAttack == RayAttack.Skip && (1f - B.EchoRise) * _ray.Config.EchoTell < 0.4f;
                if (f == null && !aims || f != null && (f.Attack == RayAttack.Breach || f.Attack == RayAttack.Plunge))
                {
                    continue;
                }

                Vector2 s = at.Seen(me);
                if (s.y > -1f && Mathf.Abs(s.x) < 2.7f && s.y < 26f && Will(who, name, Skill))
                {
                    Vector2 way = at.Right * (s.x >= 0f ? 1f : -1f);
                    if (_ray.Pool.Share(me + way * 2.5f) > 1f)
                    {
                        way = -way;
                    }

                    if (f != null && s.y < 9f)
                    {
                        Roll(way);
                    }
                    else
                    {
                        h.Stick = way;
                    }

                    return;
                }
            }

            // Out of the leap it falls: as its shadow grows under them they roll out of it.
            if (B.Phase == RayPhase.Strike && B.Attack == RayAttack.Plunge && B.Flight != null && B.PhaseTime > Mathf.Min(React, 0.2f))
            {
                Vector2 off = me - B.Flight.End;
                if (off.magnitude < _ray.Config.PlungeRadius + 0.5f && Will(who, "plunge" + stamp, Skill))
                {
                    Vector2 way = off.magnitude > 0.3f ? off.normalized : (_ray.Pool.Centre - me).normalized;
                    Roll(_ray.Pool.Share(me + way * 2.5f) > 1f ? (way + (_ray.Pool.Centre - me).normalized).normalized : way);
                    return;
                }
            }

            // From under it as it comes up, and out of where its reflection will.
            if ((B.Phase == RayPhase.Under || B.Phase == RayPhase.Swell || B.Phase == RayPhase.Strike && B.Attack == RayAttack.Breach && B.PhaseTime < 0.1f) && (me - pose.Position).magnitude < 5f)
            {
                Vector2 away = me - pose.Position;
                Vector2 middle = _ray.Pool.Centre - me;
                if (away.magnitude < 0.3f)
                {
                    away = middle;
                }

                Vector2 run = (away.normalized + middle * 0.09f).normalized;
                if (B.Phase == RayPhase.Under)
                {
                    if (B.TargetId == who)
                    {
                        h.Stick = run;
                    }
                    else
                    {
                        h.Stick = away.magnitude < 4f ? run : Vector2.zero;
                    }

                    return;
                }

                if (B.PhaseTime > React && Will(who, "burst" + stamp, Skill))
                {
                    Roll(run);
                    return;
                }
            }

            // The shadow of the reflection comes after whoever the Ray isn't after, a little faster than they run, until just before it bursts:
            // only whoever runs as soon as they see it gets away. And it comes down again a few metres on.
            if (B.EchoUp && B.EchoAttack == RayAttack.Breach && B.EchoRise * _ray.Config.EchoTell > React && Will(who, "eburst" + B.Echoes, Skill))
            {
                bool mine = players < 2 || !_stands[1 - who] || B.TargetId != who, flies = B.EchoFlight != null;
                float left = (1f - B.EchoRise) * _ray.Config.EchoTell;
                Vector2 off = me - (flies ? B.EchoFlight.End : B.EchoFrom);
                if (off.magnitude < (flies || !mine ? 3.7f : 6f))
                {
                    Vector2 run = off.magnitude > 0.3f ? off.normalized : (_ray.Pool.Centre - me).normalized;
                    run = _ray.Pool.Share(me + run * 2.5f) > 0.95f ? (run + (_ray.Pool.Centre - me).normalized).normalized : run;
                    if (!flies && left < 0.3f && off.magnitude < 4f)
                    {
                        Roll(run);
                    }
                    else
                    {
                        h.Stick = run;
                    }

                    return;
                }
            }

            if (B.Phase == RayPhase.Strike && B.Attack == RayAttack.Breach && (me - B.Flight.End).magnitude < 3.6f)
            {
                h.Stick = ((me - B.Flight.End).normalized + on * 0.6f).normalized;
                return;
            }

            // Its tail.
            if (B.Phase == RayPhase.Lash && B.LashShare < 1f && seen.magnitude < 9.2f)
            {
                float mine = Mathf.Atan2(seen.x, -seen.y) * Mathf.Rad2Deg, tail = B.TailAngle;
                if (Mathf.Abs(mine) < 100f && Will(who, "tail" + B.Lashes, Skill))
                {
                    if (B.LashShare >= 0f && Mathf.Abs(Mathf.DeltaAngle(mine, tail)) < 125f)
                    {
                        Jump();
                    }
                    else if (B.LashShare < 0f)
                    {
                        h.Stick = (me - pose.Position).normalized;
                    }

                    return;
                }
            }

            // An open relay: there, and strike.
            if (IsOpen && place.HasValue)
            {
                Vector2 hub = Relay(pose, SideOf(who, players));
                if (B.PhaseTime > React && (hub - me).magnitude < 2.1f)
                {
                    // No blow that a wave would meet them in: nobody can jump out of one.
                    Eyes[who] = hub;
                    if (wave > 0.55f)
                    {
                        Strike(h, p, was, hub - me);
                    }
                }
                else
                {
                    h.Stick = on;
                }

                return;
            }

            // While it strikes elsewhere: to where its relays will come to rest.
            if (place.HasValue && B.Phase == RayPhase.Strike)
            {
                h.Stick = on;
                return;
            }

            // Before its next attack whoever it isn't after plants an echo, away from both of them.
            Vector2 aside = me - _ray.Pool.Centre;
            aside = aside.sqrMagnitude > 1f ? aside.normalized : Vector2.right;
            if (B.Phase == RayPhase.Glide && B.PhaseTime > React && !_wasLured && !B.IsLured && B.TargetId != p.PlayerIndex)
            {
                MayPlant(p, who, "ray" + _openings, 0.8f);
            }

            if (Planting(h, p, who, was, aside))
            {
                return;
            }

            // Otherwise about seven metres from it, nearer the middle.
            Vector2 goal = _ray.Pool.Centre + new Vector2(who == 0 ? 4f : -4f, -2f);
            Vector2 go = goal - me;
            if (B.Phase == RayPhase.Drift || B.Phase == RayPhase.Strike)
            {
                go = pose.Position - pose.Forward * 6f - me;
            }

            h.Stick = go.magnitude > 1f ? go.normalized : Vector2.zero;
        }

        readonly bool[] _overWave = new bool[2];

        static Vector2 Relay(in RayPose pose, int side) => pose.Position + pose.Right * (side == 0 ? -1.62f : 1.62f) - pose.Forward * 2.35f;

        /// <summary>Beside a relay, clear of its body. Two at the same one stand one behind the other.</summary>
        Vector2 Beside(in RayPose pose, int side, int who, bool both)
        {
            float back = !both ? 0.5f : who == 0 ? 1.1f : -0.1f;
            return Relay(pose, side) + pose.Right * (side == 0 ? -1.55f : 1.55f) - pose.Forward * back;
        }

        /// <summary>Where this one has to be: beside an open relay, or where one will come to rest; null while nobody can know that.</summary>
        Vector2? Place(int who, int players)
        {
            if (IsOpen)
            {
                return Beside(B.Pose, SideOf(who, players), who, B.IsOpen(0) != B.IsOpen(1) && players > 1);
            }

            // Only somebody good runs along with it before it has come down.
            if (Skill <= 0.75f || B.Phase != RayPhase.Strike || B.Flight == null || B.Flight.Attack == RayAttack.Plunge)
            {
                return null;
            }

            var rests = new RayPose { Position = B.Flight.End, Heading = B.Flight.Heading };
            bool rakes = B.Flight.Attack == RayAttack.Rake;
            return Beside(rests, rakes ? B.Side < 0 ? 0 : 1 : Shared(rests, who, players), who, rakes && players > 1);
        }

        /// <summary>The relay this one goes for. When only one is open, both go for that.</summary>
        int SideOf(int who, int players) => B.IsOpen(0) != B.IsOpen(1) ? B.IsOpen(0) ? 0 : 1 : Shared(B.Pose, who, players);

        /// <summary>Each a side of their own, so that nobody has to go round it, and it stays that one until it is up again.</summary>
        int Shared(in RayPose pose, int who, int players)
        {
            float To(in RayPose at, int side, int one) => (Beside(at, side, one, false) - _at[one]).magnitude;
            if (players < 2 || !_stands[1 - who])
            {
                return To(pose, 0, who) <= To(pose, 1, who) ? 0 : 1;
            }

            if (_shared != B.Openings)
            {
                _shared = B.Openings;
                _crossed = To(pose, 1, 0) + To(pose, 0, 1) < To(pose, 0, 0) + To(pose, 1, 1);
            }

            return _crossed ? 1 - who : who;
        }
    }
}
