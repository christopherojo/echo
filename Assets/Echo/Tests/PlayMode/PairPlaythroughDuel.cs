using System.Collections.Generic;
using System.Linq;
using Echo.Capital;
using Echo.Combat;
using Echo.Player;
using UnityEngine;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// They fight each other over the last choice: bursts of blows, and out of the way of the other one's, or a parry. Side against side first, and
    /// then for the crown as long as several want it: it is over when nobody has to fight any more. Each goes for whoever of the others is nearest.
    /// </summary>
    sealed class PairPlaythroughDuel : PairFight
    {
        /// <summary>The border of light round them.</summary>
        const float Ring = 8.8f;

        readonly LastDuel _duel;
        readonly PlayerController[] _party;
        readonly int[] _foe = { -1, -1, -1, -1 };
        DuelBout _first;

        public PairPlaythroughDuel(PairSkill skill, int seed, LastDuel duel, IReadOnlyList<PlayerController> party) : base(skill, seed)
        {
            _duel = duel;
            _party = party.ToArray();
        }

        public override string Name => "Each other";
        public override bool Begun => _duel.IsFighting;
        public override bool Won => _duel.IsDecided;
        public override int Wipes => 0;

        /// <summary>Of whoever will be the next to go down.</summary>
        public override float Left => _duel.Bout != null ? Seats.Where(_duel.Bout.Stands).Select(_duel.Bout.Left).DefaultIfEmpty(0f).Min() : 1f;
        public override bool IsOpen => _party.Any(player => player.IsStunned || player.IsDrinkingFlask);
        public override bool Threatens => _party.Any(player => player.IsAttacking);
        public override string Doing => "the partner";
        public override Vector2 At => _party.Aggregate(Vector2.zero, (sum, player) => sum + Flat(player.transform.position)) / _party.Length;

        IEnumerable<int> Seats => Enumerable.Range(0, Mathf.Min(_party.Length, _duel.Bout.Count));

        public override IDictionary<string, object> More => new Dictionary<string, object>
        {
            ["winner"] = !Won ? 0 : Seats.Where(_duel.Bout.HasWon).DefaultIfEmpty(-1).First() + 1,
            ["king"] = _duel.King + 1,
            ["fights"] = _duel.Bout == null ? 0 : _first != null && _first != _duel.Bout ? 2 : 1,
            ["left"] = _duel.Bout == null ? null : Seats.Select(_duel.Bout.Left).ToArray(),
            ["seconds"] = _duel.Bout?.Time,
            ["echoesPlanted"] = Planted,
        };

        public override void Tick() => _first ??= _duel.Bout;

        /// <summary>The stage's own counts are put away while they fight each other. With more than two it is what all the others have lost.</summary>
        public override int Dealt(int who, int counted) => _duel.Bout != null ? Mathf.RoundToInt(Seats.Where(one => one != who).Sum(one => 1f - _duel.Bout.Left(one)) * 10000f) : counted;

        /// <summary>Whoever of those they fight is nearest, and stays the one until somebody else is much nearer. Null: nobody.</summary>
        PlayerController Foe(PlayerController p, int who)
        {
            float Far(int one) => (_party[one].transform.position - p.transform.position).magnitude - (one == _foe[who] ? 1.5f : 0f);
            bool Fights(int one) => one != who && _duel.Bout.Stands(one) && !_party[one].IsDead && (_duel.Bout.EachForThemselves || _duel.Bout.SideOf(one) != _duel.Bout.SideOf(who));
            _foe[who] = Seats.Where(Fights).OrderBy(Far).DefaultIfEmpty(-1).First();
            return _foe[who] >= 0 ? _party[_foe[who]] : null;
        }

        protected override void Play(TestControls h, PlayerController p, int who, int players)
        {
            Act was = Begin(h, who);
            PlayerController other = _duel.IsFighting && _duel.Bout.Stands(who) && !p.IsDead ? Foe(p, who) : null;
            if (other == null)
            {
                return;
            }

            Eyes[who] = Flat(other.transform.position);

            Vector2 me = Flat(p.transform.position), to = Flat(other.transform.position) - me, middle = Flat(_duel.Middle), aside = new Vector2(to.y, -to.x).normalized;
            float far = to.magnitude;
            ComboState his = other.GetComponent<PlayerCombat>().Combo;
            string swing = $"swing{other.PlayerIndex}.{other.SwingId}";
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

        /// <summary>All but one go down: first the side the first of them isn't on, and if it goes for the crown everybody but that one.</summary>
        public override void Beat()
        {
            if (!_duel.IsFighting)
            {
                return;
            }

            DuelBout bout = _duel.Bout;
            int stays = Seats.First(bout.Stands);
            foreach (int who in Seats)
            {
                if (who != stays && (bout.EachForThemselves || bout.SideOf(who) != bout.SideOf(stays)))
                {
                    bout.Hit(who, 9f);
                }
            }
        }
    }
}
