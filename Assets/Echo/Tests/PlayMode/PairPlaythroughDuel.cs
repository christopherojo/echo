using System.Collections.Generic;
using System.Linq;
using Echo.Capital;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>The two against each other over the last choice: bursts of blows, and out of the way of the other one's, or a parry.</summary>
    sealed class PairPlaythroughDuel : PairFight
    {
        /// <summary>The border of light round them.</summary>
        const float Ring = 8.8f;

        readonly LastDuel _duel;
        readonly PlayerController[] _party;

        public PairPlaythroughDuel(PairSkill skill, int seed, LastDuel duel, IReadOnlyList<PlayerController> party) : base(skill, seed)
        {
            _duel = duel;
            _party = party.ToArray();
        }

        public override string Name => "Each other";
        public override bool Begun => _duel.IsFighting;
        public override bool Won => _duel.Winner >= 0;
        public override int Wipes => 0;
        public override float Left => _duel.Bout != null ? Mathf.Min(_duel.Bout.Left(0), _duel.Bout.Left(1)) : 1f;
        public override bool IsOpen => _party.Any(player => player.IsStunned || player.IsDrinkingFlask);
        public override bool Threatens => _party.Any(player => player.IsAttacking);
        public override string Doing => "the partner";
        public override Vector2 At => (Flat(_party[0].transform.position) + Flat(_party[1].transform.position)) * 0.5f;

        public override IDictionary<string, object> More => new Dictionary<string, object>
        {
            ["winner"] = _duel.Winner + 1,
            ["left"] = _duel.Bout == null ? null : new[] { _duel.Bout.Left(0), _duel.Bout.Left(1) },
            ["seconds"] = _duel.Bout?.Time,
            ["echoesPlanted"] = Planted,
        };

        /// <summary>The stage's own counts are put away while they fight each other.</summary>
        public override int Dealt(int who, int counted) => _duel.Bout != null ? Mathf.RoundToInt((1f - _duel.Bout.Left(1 - who)) * 10000f) : counted;

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = Begin(h, who);
            PlayerController other = _party[1 - who];
            if (p.IsDead || other.IsDead)
            {
                return;
            }

            Vector2 me = Flat(p.transform.position), to = Flat(other.transform.position) - me, middle = Flat(_duel.Middle), aside = new Vector2(to.y, -to.x).normalized;
            float far = to.magnitude;
            ComboState his = other.GetComponent<PlayerCombat>().Combo;
            string swing = "swing" + other.SwingId;
            aside *= Will(who, swing + "side", 0.5f) ? 1f : -1f;

            // The first blow of a row comes faster than anybody sees it; the next ones are expected.
            bool faces = Vector2.Angle(Flat(other.transform.forward), -to) < 70f, seen = his.StepIndex > 0 || his.Elapsed > React;
            if (his.IsAttacking && far < 3.2f && faces && seen && Will(who, swing, Skill))
            {
                if (Will(who, swing + "parry", 0.35f))
                {
                    Parry(h, who);
                }
                else if (Will(who, swing + "roll", 0.55f))
                {
                    Roll(h, who, was, Safe(me, aside, middle, Ring));
                }
                else
                {
                    h.Stick = Safe(me, -to, middle, Ring).normalized;
                }

                return;
            }

            if (Planting(h, p, who, was, to))
            {
                return;
            }

            int turn = Mathf.FloorToInt((Time.time + who * 0.7f) / 1.3f);
            if (other.IsDrinkingFlask || Will(who, "burst" + turn, Bold + 0.1f))
            {
                if (far > 1.7f)
                {
                    Go(h, me, me + to, 1.4f);
                }
                else if (!MayPlant(p, who, "duel" + turn / 6, 0.5f) || !Planting(h, p, who, was, to))
                {
                    Strike(h, p, was, to, Will(who, "heavy" + turn, 0.2f) ? Act.Heavy : Act.Light);
                }

                return;
            }

            // Round each other, out of reach.
            Vector2 round = aside + to.normalized * Mathf.Clamp(far - 3.2f, -1f, 1f);
            h.Stick = Safe(me, round, middle, Ring).normalized;
        }

        public override void Beat()
        {
            if (_duel.IsFighting)
            {
                _duel.Bout.Hit(1, 5f);
            }
        }
    }
}
