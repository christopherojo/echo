using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Player;
using Echo.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Whole fights with simulated players, to see how long they last and what they cost. Only with -keeperFights: they take minutes.
    /// </summary>
    public class KeeperMeasured : KeeperHands
    {
        /// <summary>
        /// What somebody has usually chosen by then, in the order of <see cref="UpgradeKind"/>: pairs come to him at level 13 to 15, every level
        /// gives one of three, so it is a little of everything. With it a sword does 1.3 times its damage, 1.24 times as fast.
        /// </summary>
        static readonly int[] Usual = { 2, 2, 2, 1, 2, 2, 1, 1, 1 };

        static bool Wanted => Array.IndexOf(Environment.GetCommandLineArgs(), "-keeperFights") >= 0;

        IEnumerator Measure(string name, bool two, float slips, float off, float late, KeeperBot.Way way, int seed, float longest, KeeperPart? from = null)
        {
            if (!Wanted)
            {
                Assert.Ignore("Start Unity with -keeperFights to measure whole fights.");
            }

            yield return Enter(two);

            // Every test starts with attacks that come one by one. A fight is only as long and as hard as it is with his rows, his tricks and his own echo.
            BossChain.Singly = false;
            var chosen = new PlayerUpgrades();
            chosen.SetPicks(Usual, JourneyProgression.Current.Config);
            foreach (PlayerController player in Party.Players)
            {
                player.ApplyUpgrades(chosen, grantNew: true);
            }

            if (from != null)
            {
                yield return Into(from.Value, two: two);
                Fight.ComesAlone = false;
            }
            else
            {
                Fight.SkipTo(KeeperPart.Pole);
                Put(One, On(new Vector2(-1.5f, -4f)));
                if (two)
                {
                    Put(Two, On(new Vector2(1.5f, -4f)));
                }
            }

            var bots = new List<KeeperBot> { new KeeperBot(Fight, two ? Keys : Pad, One, two ? Two : null, 0, slips, off, late, way, seed) };
            if (two)
            {
                bots.Add(new KeeperBot(Fight, Pad, Two, One, 1, slips, off, late, way, seed));
            }

            int players = Party.Players.Count, downs = 0, wipes = 0, his = 0, broken = 0;
            var lost = new float[players];
            var before = Party.Players.Select(Health).ToArray();
            var dead = new bool[players];
            var parts = new List<string>();
            var openings = new int[Enum.GetValues(typeof(KeeperOpening)).Length];
            var acts = new Dictionary<KeeperAct, int>();
            int pieces = Brain.Pieces;
            Fight.Lost += () => wipes++;
            Fight.Happened += one =>
            {
                if (one.Kind == KeeperEventKind.Opened)
                {
                    openings[one.Index]++;
                }
                else if (one.Kind == KeeperEventKind.Winds)
                {
                    acts[(KeeperAct)one.Index] = acts.TryGetValue((KeeperAct)one.Index, out int times) ? times + 1 : 1;
                }

                his += one.Kind == KeeperEventKind.SelfCame ? 1 : 0;
                broken += one.Kind == KeeperEventKind.SelfBreaks ? 1 : 0;
            };
            float time = 0f;
            for (; time < longest && Brain.Stage != KeeperStage.Over && wipes == 0; time += Time.deltaTime)
            {
                foreach (KeeperBot bot in bots)
                {
                    bot.Think(Time.deltaTime);
                }

                for (int i = 0; i < players; i++)
                {
                    PlayerController player = Party.Players[i];
                    float now = Health(player);
                    lost[i] += Mathf.Max(0f, before[i] - now);
                    before[i] = now;
                    downs += player.IsDead && !dead[i] ? 1 : 0;
                    dead[i] = player.IsDead;
                }

                if (Brain.Pieces != pieces)
                {
                    pieces = Brain.Pieces;
                    parts.Add($"{time:F0}");
                }

                yield return Frame();
            }

            string end = Brain.Stage == KeeperStage.Over ? "won" : wipes > 0 ? "all down" : "time over";
            string blows = string.Join(" ", Enum.GetValues(typeof(KeeperBlow)).Cast<KeeperBlow>().Where(blow => Fight.HitsBy[(int)blow] > 0).Select(blow => $"{blow} {Fight.HitsBy[(int)blow]}"));
            string opened = string.Join(" ", Enum.GetValues(typeof(KeeperOpening)).Cast<KeeperOpening>().Where(one => openings[(int)one] > 0).Select(one => $"{one} {openings[(int)one]}"));
            string line = $"[Keeper] {name} #{seed}: {end} after {time:F0} s, pieces fell at {string.Join(" ", parts)}, health lost {string.Join("+", lost.Select(one => one.ToString("F0")))}, downs {downs}, share left {Brain.Share:F2}, " +
                $"parries {string.Join("+", Party.Players.Select(player => player.ParriesLanded))}, echoes {string.Join("+", Party.Players.Select(player => Echoes(player).Ghosts.Sum(ghost => ghost.Swings)))} blows, his came {his} and broke {broken} | opened: {opened} | reached by, parried ones too: {blows} | did: {string.Join(" ", acts.Select(one => $"{one.Key} {one.Value}"))}";
            Debug.Log(line);
            TestContext.WriteLine(line);
            if (way != KeeperBot.Way.Plays)
            {
                Assert.That(Brain.Pieces, Is.GreaterThanOrEqualTo(KeeperBrain.AllPieces - (from == null ? 0 : 2 * (int)from.Value) - 1), "No single move beats him (D48)");
            }
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator SkilledPair([Values(1, 2, 3)] int seed) => Measure("Skilled pair", true, 0.12f, 0.035f, 0.18f, KeeperBot.Way.Plays, seed, 600f);

        [UnityTest, Timeout(3600000)]
        public IEnumerator MiddlingPair([Values(1, 2, 3)] int seed) => Measure("Middling pair", true, 0.4f, 0.06f, 0.3f, KeeperBot.Way.Plays, seed, 600f);

        [UnityTest, Timeout(3600000)]
        public IEnumerator Alone([Values(1, 2, 3)] int seed) => Measure("Alone, skilled", false, 0.1f, 0.035f, 0.18f, KeeperBot.Way.Plays, seed, 600f);

        [UnityTest, Timeout(3600000)]
        public IEnumerator AloneAndMasterly([Values(1, 2, 3)] int seed) => Measure("Alone, masterly", false, 0.03f, 0.02f, 0.12f, KeeperBot.Way.Plays, seed, 600f);

        [UnityTest, Timeout(3600000)]
        public IEnumerator JumpingHeavies([Values] KeeperPart part) => Measure($"Only jumping heavies, {part}", true, 0f, 0f, 0f, KeeperBot.Way.JumpingHeavies, 1, 90f, part);

        [UnityTest, Timeout(3600000)]
        public IEnumerator LightCombo([Values] KeeperPart part) => Measure($"Only the light combo, {part}", true, 0f, 0f, 0f, KeeperBot.Way.LightCombo, 1, 90f, part);
    }
}
