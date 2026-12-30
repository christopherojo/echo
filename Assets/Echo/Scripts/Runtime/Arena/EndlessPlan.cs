using System;
using System.Collections.Generic;
using System.Linq;
using Echo.Enemies;
using Echo.Session;

namespace Echo.Arena
{
    /// <summary>
    /// What each wave of the endless arena brings. Every few waves a boss, each once before any comes again; otherwise two or three
    /// kinds of foes that go together, never the same ones twice running, for as much as the wave is worth. Later waves are harder by
    /// what comes, how fast it follows and how dense the fight is, never by more health.
    /// </summary>
    public sealed class EndlessPlan
    {
        /// <summary>From this weight on it is a heavy one: only one such kind in a wave, if there is a choice.</summary>
        const int Heavy = 3;

        /// <summary>Those who strike from afar get only this share of what another kind in the wave gets.</summary>
        const float ShootersShare = 0.6f;

        /// <summary>Of a kind that only few of may stand at a time, no more come in a wave than so many times that: they would come one by one at its end.</summary>
        const int TurnsOfFew = 4;
        const int Tries = 24;

        readonly EndlessConfig _config;
        readonly FoeList.Foe[] _foes;
        readonly int _bosses;
        readonly int _seed;
        readonly HashSet<FoeList.Foe> _met = new HashSet<FoeList.Foe>();
        List<FoeList.Foe> _last = new List<FoeList.Foe>();

        /// <param name="bosses">How many there are.</param>
        /// <param name="seed">The same one gives the same waves.</param>
        /// <param name="firstWave">Whoever would have come before that is no news any more.</param>
        public EndlessPlan(EndlessConfig config, IEnumerable<FoeList.Foe> foes, int bosses, int seed, int firstWave = 1)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _foes = foes.OrderBy(foe => foe.FromWave).ThenBy(foe => foe.Weight).ToArray();
            _bosses = Math.Max(0, bosses);
            _seed = seed;
            _met.UnionWith(_foes.Where(foe => foe.FromWave < firstWave));
        }

        public bool IsBossWave(int wave) => _bosses > 0 && wave > 0 && wave % _config.BossEvery == 0;

        /// <summary>How often all bosses have come before this wave.</summary>
        public int RoundOf(int wave) => _bosses == 0 ? 0 : Math.Max(0, wave / _config.BossEvery - 1) / _bosses;

        /// <summary>Which boss comes in this wave, or -1.</summary>
        public int BossOf(int wave) => IsBossWave(wave) ? OrderOf(RoundOf(wave))[(wave / _config.BossEvery - 1) % _bosses] : -1;

        /// <summary>A new order each time round, that never begins with the one who came last.</summary>
        int[] OrderOf(int round)
        {
            int last = -1;
            int[] order = null;
            for (int r = 0; r <= round; r++)
            {
                var random = new Random(unchecked(_seed + r * 7919));
                order = Enumerable.Range(0, _bosses).ToArray();
                for (int i = _bosses - 1; i > 0; i--)
                {
                    int with = random.Next(i + 1);
                    (order[i], order[with]) = (order[with], order[i]);
                }

                if (_bosses > 1 && order[0] == last)
                {
                    (order[0], order[1]) = (order[1], order[0]);
                }

                last = order[_bosses - 1];
            }

            return order;
        }

        /// <summary>The next wave. Ask once for each, in their order: it remembers whom the party has met and what came last.</summary>
        /// <param name="players">How many really play now.</param>
        public EndlessWave Next(int number, int players)
        {
            var random = new Random(unchecked(_seed ^ number * 486187739));
            bool together = Difficulty.Together(players);
            var wave = new EndlessWave
            {
                Number = number,
                Boss = BossOf(number),
                Shooters = _config.MostShooters,
                Pressure = PressureOf(number, players),
                Follow = Math.Max(_config.FollowLeast, _config.FollowFirst - _config.FollowPerWave * (number - 1)),
            };
            wave.FallenFirst = GuardWavePlan.FallenFirst(wave.Pressure);
            if (wave.HasBoss)
            {
                wave.Foes = Helpers(number, together, random);
                wave.AtOnce = wave.Foes.Count;
                return wave;
            }

            float worth = Math.Min(_config.MostBudget, _config.FirstBudget + _config.BudgetPerWave * (number - 1)) * (together ? 1f : _config.AloneShare);
            wave.AtOnce = AtOnce(number, players, together);
            List<FoeList.Foe> mix = Mix(number, wave.AtOnce, random);
            List<FoeList.Foe> foes = Fill(mix, worth, _config.MostFoes);
            int forTwo = foes.Count;
            for (int i = 0, more = foes.Count == 0 ? 0 : Difficulty.More(forTwo, players); i < more; i++)
            {
                foes.Add(foes[i % forTwo]);
            }

            wave.Foes = foes;
            wave.MemoryShare = Difficulty.ShareOf(forTwo, foes.Count);
            _met.UnionWith(mix);
            _last = mix;
            return wave;
        }

        int AtOnce(int number, int players, bool together)
        {
            int most = Math.Min(_config.MostAtOnce, _config.FirstAtOnce + (number - 1) / _config.OneMoreEvery);
            if (!together)
            {
                most = Math.Min(most, _config.AloneAtOnce);
            }

            return Math.Min(GuardWavePlan.HardActiveCeilingTogether, most + GuardWavePlan.RoomForMany(players, most));
        }

        int PressureOf(int number, int players)
        {
            int own = number >= _config.DensestFrom ? 2 : number >= _config.DenserFrom ? 1 : 0;
            return Math.Min(2, own + Difficulty.Pressure(players));
        }

        /// <summary>One or two light ones beside a boss, from the second time round.</summary>
        List<FoeList.Foe> Helpers(int number, bool together, Random random)
        {
            int count = Math.Min(RoundOf(number), together ? _config.MostHelpers : Math.Min(1, _config.MostHelpers));
            FoeList.Foe[] light = _foes.Where(foe => foe.FromWave <= number && !foe.Shoots && foe.Weight < Heavy).ToArray();
            var helpers = new List<FoeList.Foe>();
            for (int i = 0; i < count && light.Length > 0; i++)
            {
                helpers.Add(light[random.Next(light.Length)]);
            }

            return helpers;
        }

        // ---- Who comes together ------------------------------------------------------------------------------------------

        List<FoeList.Foe> Mix(int number, int atOnce, Random random)
        {
            List<FoeList.Foe> all = _foes.Where(foe => foe.FromWave <= number).ToList();
            if (all.Count == 0 && _foes.Length > 0)
            {
                all.Add(_foes[0]);
            }

            int kinds = Math.Min(all.Count, number >= _config.ThreeKindsFrom && random.Next(2) == 0 ? 3 : 2);
            List<FoeList.Foe> mix = Draw(all, kinds, random);
            for (int i = 0; i < Tries && (IsLast(mix) || RoomOf(mix) < atOnce); i++)
            {
                mix = Draw(all, kinds, random);
            }

            if (IsLast(mix) && all.Count > mix.Count)
            {
                // Always the same: whoever wasn't there last time takes the place of the last one.
                mix[mix.Count - 1] = all.First(foe => !_last.Contains(foe));
            }
            else if (IsLast(mix) && mix.Count > 1)
            {
                mix.RemoveAt(mix.Count - 1);
            }

            return mix;
        }

        /// <summary>So many of these may stand at the same time.</summary>
        int RoomOf(List<FoeList.Foe> mix)
        {
            int Most(FoeList.Foe foe) => foe.Most > 0 ? foe.Most : _config.MostFoes;
            return mix.Where(foe => !foe.Shoots).Sum(Most) + Math.Min(_config.MostShooters, mix.Where(foe => foe.Shoots).Sum(Most));
        }

        bool IsLast(List<FoeList.Foe> mix) => mix.Count == _last.Count && mix.All(_last.Contains);

        /// <summary>One nobody has met yet, if there is one, then others that go with it: somebody who fights near, one kind at most that strikes from afar, one heavy one at most.</summary>
        List<FoeList.Foe> Draw(List<FoeList.Foe> all, int kinds, Random random)
        {
            var mix = new List<FoeList.Foe>();
            FoeList.Foe news = all.FirstOrDefault(foe => !_met.Contains(foe));
            if (news != null)
            {
                mix.Add(news);
            }

            while (mix.Count < kinds)
            {
                bool needsNear = mix.Count == kinds - 1 && mix.All(foe => foe.Shoots);
                FoeList.Foe[] free = all.Where(foe => !mix.Contains(foe)).ToArray();
                FoeList.Foe[] fit = free.Where(foe => Fits(foe, mix, needsNear)).ToArray();
                FoeList.Foe[] known = fit.Where(_met.Contains).ToArray();
                FoeList.Foe[] near = free.Where(foe => !foe.Shoots).ToArray();
                FoeList.Foe[] from = known.Length > 0 ? known : fit.Length > 0 ? fit : near.Length > 0 ? near : free;
                mix.Add(from[random.Next(from.Length)]);
            }

            return mix;
        }

        static bool Fits(FoeList.Foe foe, List<FoeList.Foe> mix, bool needsNear) =>
            !(foe.Shoots && (needsNear || mix.Any(one => one.Shoots))) && !(foe.Weight >= Heavy && mix.Any(one => one.Weight >= Heavy));

        /// <summary>
        /// As many as the wave is worth: first one of each kind, so that those who come first are already a mix, then on in turns. No
        /// kind is ever more than about two thirds of them, also where only the heavier ones would use up what it is worth.
        /// </summary>
        static List<FoeList.Foe> Fill(List<FoeList.Foe> mix, float worth, int most)
        {
            var foes = new List<FoeList.Foe>();
            var spent = new float[mix.Count];
            var count = new int[mix.Count];
            float left = worth;
            for (int i = 0; i < mix.Count; i++)
            {
                if (foes.Count == 0 || mix[i].Weight <= left)
                {
                    Take(i);
                }
            }

            while (foes.Count < most)
            {
                // With so few places left the light ones wouldn't use up what it is worth.
                float needed = left / (most - foes.Count);
                int next = -1;
                for (int i = 0; i < mix.Count; i++)
                {
                    if (mix[i].Weight > left || mix.Count > 1 && (count[i] >= 2 * (foes.Count - count[i] + 1) || mix[i].Most > 0 && count[i] >= TurnsOfFew * mix[i].Most))
                    {
                        continue;
                    }

                    bool heavier = next >= 0 && mix[next].Weight < needed && mix[i].Weight > mix[next].Weight;
                    bool enough = next < 0 || mix[next].Weight < needed || mix[i].Weight >= needed;
                    if (next < 0 || heavier || enough && spent[i] < spent[next])
                    {
                        next = i;
                    }
                }

                if (next < 0)
                {
                    break;
                }

                Take(next);
            }

            return foes;

            void Take(int kind)
            {
                foes.Add(mix[kind]);
                count[kind]++;
                left -= mix[kind].Weight;
                spent[kind] += mix[kind].Weight / (mix[kind].Shoots ? ShootersShare : 1f);
            }
        }
    }
}
