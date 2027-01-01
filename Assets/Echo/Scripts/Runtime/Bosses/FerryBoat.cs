using System.Collections.Generic;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// The ferry with everything on it: how far it leans, the loads that slide on it, and the Warden. Everything is measured from the middle
    /// of the deck, x along it to where it is going, y (z in the scene) across. Engine-free for tests.
    /// </summary>
    public sealed class FerryBoat
    {
        readonly FerryWardenConfig _config;
        readonly List<FerryLoad> _loads = new List<FerryLoad>();
        readonly List<FerryWeight> _weights = new List<FerryWeight>();
        readonly List<FerryStrike> _strikes = new List<FerryStrike>();
        readonly List<FerryHappening> _events = new List<FerryHappening>();
        readonly Vector2 _post;

        /// <param name="post">Where the Warden stands at the oar, looking <paramref name="front"/>.</param>
        public FerryBoat(FerryWardenConfig config, IReadOnlyList<Vector2> loads, Vector2 post, Vector2 front, int seed = 7)
        {
            _config = config;
            _post = post;
            Deck = new FerryDeck(config.DeckHalf, config.DeckCut, config.MastRadius);
            Lean = new FerryLean(config.DeckHalf, config.LeanFollow, config.LeanDamping, config.LeanMost);
            for (int i = 0; i < loads.Count; i++)
            {
                _loads.Add(new FerryLoad(i, loads[i]));
            }

            Warden = new FerryWardenBrain(config, Deck, Lean, _loads, post, front, _strikes, _events, seed);
            Reset();
        }

        public FerryDeck Deck { get; }
        public FerryLean Lean { get; }
        public FerryWardenBrain Warden { get; }
        public IReadOnlyList<FerryLoad> Loads => _loads;

        /// <summary>What happened in the last tick.</summary>
        public IReadOnlyList<FerryHappening> Events => _events;

        public void Reset()
        {
            Warden.Reset();
            Deck.Mend();
            foreach (FerryLoad load in _loads)
            {
                load.Reset();
            }

            Weigh(null);
            Lean.Reset(Vector2.ClampMagnitude(Lean.Balance(_weights), _config.LeanMost));
        }

        /// <summary>
        /// So much one player weighs just now (degrees at the edge). Of three and four one may be busy elsewhere, with her or with a load: the
        /// others together weigh as much as two do.
        /// </summary>
        public float PlayerWeight(int alive) => alive < 2 ? _config.WeightAlone : _config.WeightTogether * 2f / Mathf.Max(2, alive - 1);

        /// <summary>A player's blow on a load: the first cuts its lashing, the next ones push it.</summary>
        /// <returns>False for one that is gone.</returns>
        public bool StrikeLoad(int id, Vector2 way, bool heavy)
        {
            FerryLoad load = _loads[id];
            if (load.State == FerryLoadState.Gone)
            {
                return false;
            }

            if (load.State == FerryLoadState.Lashed)
            {
                load.State = FerryLoadState.Loose;
                _events.Add(new FerryHappening(FerryEvent.LoadLoose, load.Position, id));
            }

            load.Velocity += way.normalized * (heavy ? _config.LoadStruck.y : _config.LoadStruck.x);
            return true;
        }

        /// <param name="dt">Time for the ferry and what lies on it (s).</param>
        /// <param name="wardenDt">Time for the Warden, who may be quicker, or stand still under a blow (s).</param>
        /// <param name="targets">Players, measured from the middle of the deck.</param>
        public IReadOnlyList<FerryStrike> Tick(float dt, float wardenDt, IReadOnlyList<BossTarget> targets)
        {
            _strikes.Clear();
            // What players did to loads since the last tick is told with this one's.
            _told = _toTell;
            _toTell = 0;
            _events.RemoveRange(0, Mathf.Min(_told, _events.Count));
            Weigh(targets);
            Lean.Tick(dt, _weights, Warden.Push);
            Warden.Tick(wardenDt, targets);
            for (float left = dt; left > 0f; left -= 1f / 60f)
            {
                Slide(Mathf.Min(left, 1f / 60f), targets);
            }

            _toTell = _events.Count;
            return _strikes;
        }

        int _told, _toTell;

        void Weigh(IReadOnlyList<BossTarget> targets)
        {
            _weights.Clear();
            _weights.Add(new FerryWeight(Warden.Position, Warden.Weight));
            if (Warden.EchoWeight > 0f)
            {
                _weights.Add(new FerryWeight(Warden.Stamper.At, Warden.EchoWeight));
            }

            foreach (FerryLoad load in _loads)
            {
                if (load.State != FerryLoadState.Gone)
                {
                    _weights.Add(new FerryWeight(load.Position, _config.WeightLoad));
                }
            }

            int alive = 0;
            for (int i = 0; targets != null && i < targets.Count; i++)
            {
                alive += targets[i].Alive ? 1 : 0;
            }

            for (int i = 0; targets != null && i < targets.Count; i++)
            {
                var at = new Vector2(targets[i].Position.x, targets[i].Position.z);
                if (targets[i].Alive && targets[i].Position.y > -0.5f && Deck.ToEdge(at) > -0.5f)
                {
                    _weights.Add(new FerryWeight(at, PlayerWeight(alive)));
                }
            }
        }

        // ---- loads --------------------------------------------------------------------------------------------------------------

        readonly List<int> _keys = new List<int>();

        void Slide(float dt, IReadOnlyList<BossTarget> targets)
        {
            foreach (FerryLoad load in _loads)
            {
                if (load.State != FerryLoadState.Loose)
                {
                    continue;
                }

                Spare(load, dt);
                Vector2 pull = Lean.Downhill * (Lean.Steepness * _config.LoadPull), speed = load.Velocity;
                float hold = _config.LoadHold * _config.LoadPull;
                if (load.Sent > 0f)
                {
                    pull *= 0.15f; // it goes where she sent it, however the deck leans
                }

                if (speed.sqrMagnitude < 0.0025f)
                {
                    speed = pull.magnitude > hold ? speed + pull.normalized * ((pull.magnitude - hold) * dt) : Vector2.zero;
                }
                else
                {
                    speed += pull * dt;
                    speed = Vector2.MoveTowards(speed, Vector2.zero, hold * dt);
                }

                load.Sent = speed.magnitude < 3f ? 0f : Mathf.Max(0f, load.Sent - dt);
                if (load.Sent <= 0f && speed.magnitude > _config.LoadFastest)
                {
                    speed = Vector2.MoveTowards(speed, speed.normalized * _config.LoadFastest, 14f * dt);
                }

                load.Velocity = speed;
                load.Position += speed * dt;
                AtMast(load);
                AtRail(load);
                if (load.State == FerryLoadState.Loose)
                {
                    AtWarden(load);
                }

                if (load.State == FerryLoadState.Loose)
                {
                    AtPlayers(load, targets);
                }
            }

            for (int i = 0; i < _loads.Count; i++)
            {
                for (int k = i + 1; k < _loads.Count; k++)
                {
                    Meet(_loads[i], _loads[k]);
                }
            }
        }

        void Spare(FerryLoad load, float dt)
        {
            _keys.Clear();
            _keys.AddRange(load.Spared.Keys);
            foreach (int key in _keys)
            {
                if ((load.Spared[key] -= dt) <= 0f)
                {
                    load.Spared.Remove(key);
                }
            }
        }

        void Thump(FerryLoad load, float speed)
        {
            if (speed > 1.2f)
            {
                _events.Add(new FerryHappening(FerryEvent.LoadThumps, load.Position, load.Id));
            }
        }

        void AtMast(FerryLoad load)
        {
            float clear = Deck.MastRadius + _config.LoadRadius;
            if (load.Position.magnitude >= clear)
            {
                return;
            }

            Vector2 out_ = load.Position.sqrMagnitude > 0.0001f ? load.Position.normalized : Vector2.right;
            load.Position = out_ * clear;
            Bounce(load, out_);
        }

        void Bounce(FerryLoad load, Vector2 out_)
        {
            float into = -Vector2.Dot(load.Velocity, out_);
            if (into > 0f)
            {
                Thump(load, into);
                load.Velocity += out_ * (into * 1.2f);
                load.Sent = 0f;
            }
        }

        void AtRail(FerryLoad load)
        {
            for (int again = 0; again < 2; again++)
            {
                float left = Deck.ToEdge(load.Position, out int side) - _config.LoadRadius;
                if (left >= 0f)
                {
                    return;
                }

                FerryRail rail = Deck.RailAt(load.Position, side);
                if (rail.Broken)
                {
                    // Through the gap and into the water, once its middle is past the edge.
                    if (left < -_config.LoadRadius)
                    {
                        load.State = FerryLoadState.Gone;
                        _events.Add(new FerryHappening(FerryEvent.LoadOver, load.Position, load.Id));
                    }

                    return;
                }

                load.Position += rail.Out * left;
                Bounce(load, -rail.Out);
            }
        }

        void AtWarden(FerryLoad load)
        {
            if (Warden.Height > 0.6f || Warden.Phase == FerryPhase.Beaten)
            {
                return;
            }

            Vector2 off = load.Position - Warden.Position;
            float inside = _config.BodyRadius + _config.LoadRadius - off.magnitude;
            if (inside <= 0f)
            {
                return;
            }

            Vector2 out_ = off.sqrMagnitude > 0.0001f ? off.normalized : Vector2.right;
            float into = -Vector2.Dot(load.Velocity, out_);
            if (into > _config.LoadFells && load.Sent <= 0f && Warden.Fell(load))
            {
                load.State = FerryLoadState.Gone;
                _events.Add(new FerryHappening(FerryEvent.LoadBroke, load.Position, load.Id));
                return;
            }

            load.Position += out_ * inside;
            Bounce(load, out_);
        }

        void AtPlayers(FerryLoad load, IReadOnlyList<BossTarget> targets)
        {
            if (load.Velocity.magnitude < _config.LoadHurts)
            {
                return;
            }

            foreach (BossTarget one in targets)
            {
                Vector2 off = new Vector2(one.Position.x, one.Position.z) - load.Position;
                if (!one.Alive || one.Position.y > _config.LoadHeight - 0.2f || off.magnitude > _config.LoadRadius + 0.4f || Vector2.Dot(off, load.Velocity) < 0f || load.Spared.ContainsKey(one.Id))
                {
                    continue;
                }

                load.Spared[one.Id] = 0.9f;
                _strikes.Add(new FerryStrike(one.Id, load.Sent > 0f ? FerryBlow.Shoved : FerryBlow.Load, load.Velocity.normalized, load.Position));
                load.Velocity *= 0.7f;
            }
        }

        void Meet(FerryLoad a, FerryLoad b)
        {
            if (a.State == FerryLoadState.Gone || b.State == FerryLoadState.Gone || a.State == FerryLoadState.Lashed && b.State == FerryLoadState.Lashed)
            {
                return;
            }

            Vector2 off = b.Position - a.Position;
            float inside = _config.LoadRadius * 2f - off.magnitude;
            if (inside <= 0f)
            {
                return;
            }

            Vector2 out_ = off.sqrMagnitude > 0.0001f ? off.normalized : Vector2.right;
            float into = Vector2.Dot(a.Velocity - b.Velocity, out_);
            if (a.State == FerryLoadState.Lashed || b.State == FerryLoadState.Lashed)
            {
                FerryLoad moves = a.State == FerryLoadState.Lashed ? b : a;
                Vector2 away = moves == a ? -out_ : out_;
                moves.Position += away * inside;
                Bounce(moves, away);
                return;
            }

            a.Position -= out_ * (inside * 0.5f);
            b.Position += out_ * (inside * 0.5f);
            if (into > 0f)
            {
                Thump(a, into);
                a.Velocity -= out_ * (into * 0.55f);
                b.Velocity += out_ * (into * 0.55f);
            }
        }
    }
}
