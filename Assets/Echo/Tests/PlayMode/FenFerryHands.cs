using System.Collections;
using System.Collections.Generic;
using Echo.Bosses;
using Echo.Player;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>The fen ferry played with the players' devices: they stand where their weight counts, parry, jump, and strike the Warden while she is open.</summary>
    public abstract class FenFerryHands : HandsOnTests
    {
        const string ScenePath = "Assets/Echo/Scenes/FenFerry.unity";

        protected FerryWarden Warden { get; private set; }
        protected FerryArena Arena { get; private set; }
        protected LeaningWorld Leaning { get; private set; }
        protected FerryWardenBrain Brain => Warden.Brain;
        protected FerryBoat Boat => Warden.Boat;

        /// <summary>The phases she has been in, how often she was wide open, and the steepest the deck has been.</summary>
        protected HashSet<FerryPhase> Seen { get; } = new HashSet<FerryPhase>();
        protected int Openings { get; private set; }
        protected float Steepest { get; private set; }

        readonly float[] _jumpRest = new float[2], _parryRest = new float[2];
        readonly int[] _taps = new int[2];
        bool _wasOpen;

        protected IEnumerator Begin(bool two)
        {
            yield return Load(ScenePath);
            yield return For(0.2f);
            if (two)
            {
                yield return Join();
            }

            Warden = Object.FindAnyObjectByType<FerryWarden>();
            Arena = Object.FindAnyObjectByType<FerryArena>();
            Leaning = Object.FindAnyObjectByType<LeaningWorld>();
            Seen.Clear();
            Openings = 0;
            Steepest = 0f;
            _wasOpen = false;
            for (int i = 0; i < 2; i++)
            {
                _jumpRest[i] = _parryRest[i] = 0f;
            }

            yield return For(0.3f);
        }

        /// <summary>From where they come aboard along the deck, on foot.</summary>
        protected IEnumerator BeginFight(bool two)
        {
            yield return Begin(two);
            Assert.That(Arena.State, Is.EqualTo(CourtState.Waiting), "She waits until somebody comes nearer.");
            for (float t = 0f; t < 6f && Arena.State != CourtState.Fighting; t += Time.deltaTime)
            {
                Keys.Stick = Vector2.right;
                Pad.Stick = two ? Vector2.right : Vector2.zero;
                yield return Frame();
            }

            Keys.Stick = Pad.Stick = Vector2.zero;
            Assert.That(Arena.State, Is.EqualTo(CourtState.Fighting), () => State(One));
        }

        protected void Heal()
        {
            foreach (PlayerController player in Party.Players)
            {
                if (!player.IsDead)
                {
                    player.Life.Health.Set(player.Life.Health.Max);
                }
            }
        }

        protected void Rest()
        {
            Keys.Held = Pad.Held = Act.None;
            Keys.Stick = Pad.Stick = Vector2.zero;
        }

        protected Vector2 OnDeck(PlayerController player) => new Vector2(player.transform.position.x - Warden.Middle.x, player.transform.position.z - Warden.Middle.z);
        protected Vector3 AtDeck(Vector2 at) => Warden.Middle + new Vector3(at.x, 0f, at.y);

        /// <summary>Nobody is under the deck for longer than it takes to be put back.</summary>
        protected void NobodyFalls()
        {
            foreach (PlayerController player in Party.Players)
            {
                Assert.That(player.transform.position.y, Is.GreaterThan(Warden.Middle.y - 2.5f), () => $"Fell through: {State(player)}");
            }
        }

        /// <summary>One frame of the fight for everybody, before it is sent.</summary>
        protected void Fight()
        {
            Seen.Add(Brain.Phase);
            Openings += Brain.IsOpen && !_wasOpen ? 1 : 0;
            _wasOpen = Brain.IsOpen;
            Steepest = Mathf.Max(Steepest, Boat.Lean.Steepness);
            NobodyFalls();
            if (Party.Players.Count > 1)
            {
                Play(Keys, One, 0);
                Play(Pad, Two, 1);
            }
            else
            {
                Play(Pad, One, 0);
            }
        }

        /// <summary>One frame of two who don't fight her: the first stays where they are, the second runs from her.</summary>
        protected void KeepAway()
        {
            Seen.Add(Brain.Phase);
            Steepest = Mathf.Max(Steepest, Boat.Lean.Steepness);
            NobodyFalls();
            Rest();
            Vector2 me = OnDeck(Two), off = me - Brain.Position;
            if (off.magnitude < 8f)
            {
                Vector2 round = new Vector2(-me.y, me.x).normalized * (Vector2.Dot(new Vector2(-me.y, me.x), off) >= 0f ? 1f : -1f);
                Pad.Stick = (round + (Boat.Deck.ToEdge(me) < 2f ? -me.normalized * 0.5f : Vector2.zero)).normalized;
            }
        }

        void Play(TestControls h, PlayerController p, int who)
        {
            h.Held = Act.None;
            h.Stick = Vector2.zero;
            _jumpRest[who] -= Time.deltaTime;
            _parryRest[who] -= Time.deltaTime;
            if (p.IsDead || !Brain.Fighting)
            {
                return;
            }

            if (_jumpRest[who] > 0.75f)
            {
                h.Held = Act.Jump;
                return;
            }

            Vector2 me = OnDeck(p), off = me - Brain.Position;
            var seen = new BossTarget(p.PlayerIndex, AtDeck(me) - Warden.Middle, true);
            float heavy = Brain.TimeToHeavy(seen), blade = Brain.TimeToParry;
            if (blade < 0.13f && off.magnitude < 5f)
            {
                if (_parryRest[who] <= 0f)
                {
                    _parryRest[who] = 0.5f;
                }

                h.Held = _parryRest[who] > 0.35f ? Act.Parry : Act.None;
                h.Stick = -off.normalized * 0.5f;
                return;
            }

            if (Brain.Phase == FerryPhase.Lance && heavy >= 0f)
            {
                // Out of her line, to the nearer side of it.
                var right = new Vector2(Brain.Facing.y, -Brain.Facing.x);
                h.Stick = right * (Vector2.Dot(off, right) >= 0f ? 1f : -1f);
                return;
            }

            if (_jumpRest[who] <= 0f && (heavy >= 0f && heavy < 0.24f || LoadComes(me)))
            {
                h.Held = Act.Jump;
                _jumpRest[who] = 0.95f;
                return;
            }

            if (Brain.IsOpen || Brain.IsBare && off.magnitude < 3.2f)
            {
                Strike(h, p, who, Brain.Position, 1.7f);
                return;
            }

            // Between her and the edge that is nearest to her, side by side but not on one spot: that is where their weight counts.
            Vector2 out_ = Brain.Position.magnitude > 1f ? Brain.Position.normalized : new Vector2(1f, 0f);
            Vector2 stand = Brain.Position + (Vector2)(Quaternion.Euler(0f, 0f, who == 0 ? 32f : -32f) * out_) * 2.6f;
            stand = Boat.Deck.Keep(stand, 0.9f, 0.6f);
            Vector2 to = stand - me;
            if (to.magnitude > 0.7f)
            {
                h.Stick = to.normalized;
            }
            else if (Brain.Phase == FerryPhase.Stalk)
            {
                Strike(h, p, who, Brain.Position, 3f);
            }
        }

        bool LoadComes(Vector2 me)
        {
            foreach (FerryLoad load in Boat.Loads)
            {
                float speed = load.Velocity.magnitude;
                if (load.State != FerryLoadState.Loose || speed < 2.2f)
                {
                    continue;
                }

                Vector2 to = me - load.Position, way = load.Velocity / speed;
                float ahead = Vector2.Dot(to, way);
                if (ahead > 0f && ahead < 1f + speed * 0.2f && Mathf.Abs(way.x * to.y - way.y * to.x) < 1.2f)
                {
                    return true;
                }
            }

            return false;
        }

        void Strike(TestControls h, PlayerController p, int who, Vector2 at, float from)
        {
            Vector2 to = at - OnDeck(p);
            bool faces = Vector2.Angle(new Vector2(p.transform.forward.x, p.transform.forward.z), to) < 40f;
            h.Stick = to.magnitude > from || !faces ? to.normalized : Vector2.zero;
            h.Held = to.magnitude <= from && faces && _taps[who]++ % 6 < 3 ? Act.Light : Act.None;
        }
    }
}
