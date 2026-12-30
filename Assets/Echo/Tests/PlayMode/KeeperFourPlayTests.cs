using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Player;
using Echo.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>Three and four in the Lantern Keeper's hall: what he does to each of them is there to be seen, and nothing breaks on the way through his parts.</summary>
    public class KeeperFourPlayTests : PartyHands
    {
        DifficultyLevel _before;
        KeeperFight _fight;

        KeeperBrain Brain => _fight.Brain;

        public override void Setup()
        {
            base.Setup();
            _before = Difficulty.Level;
            Difficulty.Level = DifficultyLevel.AsMany;
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            Difficulty.Level = _before;
            _fight = null;
            base.TearDown();
        }

        /// <summary>Into one part of his fight, all of them about him, against only one of his attacks if so wanted.</summary>
        IEnumerator Into(int players, KeeperPart part, KeeperAct? only = null, int fewer = 0)
        {
            if (_fight == null)
            {
                yield return LoadFor("Assets/Echo/Scenes/KeeperHall.unity", players);
                Time.captureFramerate = 60;
                _fight = Object.FindAnyObjectByType<KeeperFight>();
            }

            Heal();
            _fight.ComesAlone = true;
            _fight.SkipTo(part, fewer);
            Brain.Wanted = only;
            PutAbout();
            yield return AllFrame();
        }

        void PutAbout()
        {
            var places = new[] { new Vector2(-2f, -2.2f), new Vector2(2f, -2.2f), new Vector2(-2f, 2.2f), new Vector2(2f, 2.2f) };
            for (int i = 0; i < Party.Players.Count; i++)
            {
                Vector2 at = Brain.Position + places[i];
                Put(Player(i), _fight.Middle + new Vector3(at.x, 0f, at.y));
            }
        }

        void Heal()
        {
            foreach (PlayerController player in Party.Players.Where(player => !player.IsDead))
            {
                player.Life.Health.Restore();
            }
        }

        /// <summary>So many of the chains between them can be seen.</summary>
        int Chains() => _fight.GetComponentsInChildren<Transform>().Where(one => one.name == "Between Them").Count(one => one.GetComponentsInChildren<MeshRenderer>().Length > 0);

        string Now() => $"{Brain.Stage} {Brain.Part} {Brain.Act} {Brain.Time:F2} s at {Brain.Position}, after {Brain.TargetId}";

        [UnityTest, Timeout(180000)]
        public IEnumerator Hooks_OneForEachOfThem([Values(3, 4)] int players)
        {
            yield return Into(players, KeeperPart.Hooks, KeeperAct.Both);
            yield return AllUntil(() => Brain.Act == KeeperAct.Both, 25f, "He throws");
            Heal();
            var caught = new HashSet<int>();
            yield return AllUntil(() =>
            {
                for (int i = 0; i < players; i++)
                {
                    if (Player(i).Life.Health.Fraction < 1f)
                    {
                        caught.Add(i);
                    }
                }

                return Brain.Act != KeeperAct.Both;
            }, 5f, "And is done");
            Assert.That(caught.Count, Is.EqualTo(players), string.Join(" ", caught));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Chains_TwoOfThem_AndNobodyIsLeftOut([Values(3, 4)] int players)
        {
            yield return Into(players, KeeperPart.Hooks, KeeperAct.Bind);
            Assert.That(Chains(), Is.Zero);
            yield return AllUntil(() => Brain.IsTied, 25f, "He ties them");
            yield return AllFrame();
            Assert.That(Brain.Ties.Count, Is.EqualTo(2));
            Assert.That(Brain.Ties.SelectMany(tie => new[] { tie.A, tie.B }).Where(id => id >= 0), Is.EquivalentTo(Enumerable.Range(0, players)));
            Assert.That(Brain.Ties.Count(tie => tie.ToEcho), Is.EqualTo(players == 3 ? 1 : 0));
            Assert.That(Chains(), Is.EqualTo(2));
            yield return AllUntil(() => !Brain.IsTied, 12f, "And lets them go");
            yield return AllFrame();
            Assert.That(Chains(), Is.Zero);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Lamps_FirstTwo_ThenOneForEach([Values(3, 4)] int players)
        {
            yield return Into(players, KeeperPart.Crown, KeeperAct.LightLamp);
            foreach (int lamps in new[] { 2, players })
            {
                yield return AllUntil(() => { Heal(); return Brain.Lamps.Count > 0; }, 60f, "He lights them");
                yield return AllFrame();
                Assert.That(Brain.Lamps.Count, Is.EqualTo(lamps));
                Assert.That(Brain.Lamps.Select(lamp => lamp.Owner).Distinct().Count(), Is.EqualTo(lamps));
                Assert.That(Brain.Lamps.All(lamp => _fight.Burning.ContainsKey(lamp.Number)), "Each hangs there");
                foreach (int number in Brain.Lamps.Select(lamp => lamp.Number).ToArray())
                {
                    Brain.StrikeLamp(number, heavy: true);
                    Brain.StrikeLamp(number, heavy: true);
                }

                Assert.That(Brain.Opening, Is.EqualTo(KeeperOpening.Lamp));
                yield return AllFrame();
            }
        }

        /// <summary>They walk round him and take it. An error or an exception on the way fails the test by itself.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryPart_GoesOnWithoutAFault_AndHeGoesForEachOfThem([Values(3, 4)] int players)
        {
            foreach ((KeeperPart part, int fewer) in new[] { (KeeperPart.Pole, 0), (KeeperPart.Hooks, 0), (KeeperPart.Crown, 0), (KeeperPart.Echo, 0), (KeeperPart.Echo, 1) })
            {
                yield return Into(players, part, null, fewer);
                var after = new HashSet<int>();
                float time = 0f;
                yield return AllUntil(() =>
                {
                    time += Time.deltaTime;
                    Heal();
                    for (int i = 0; i < players; i++)
                    {
                        float turn = time * 0.5f + i * Mathf.PI * 2f / players;
                        Vector3 way = _fight.Middle + new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * 7f - Player(i).transform.position;
                        Hands[i].Stick = Vector2.ClampMagnitude(new Vector2(way.x, way.z), 1f);
                    }

                    if (Brain.Act != KeeperAct.Stalk && Brain.TargetId >= 0)
                    {
                        after.Add(Brain.TargetId);
                    }

                    return time > 45f && after.Count == players || time > 90f;
                }, 100f, $"{part}: {Now()}");
                foreach (TestControls hands in Hands)
                {
                    hands.Stick = Vector2.zero;
                }

                Assert.That(Party.Players.All(player => !player.IsDead), $"{part}: {Now()}");
                Assert.That(after.Count, Is.EqualTo(players), $"{part}: {string.Join(" ", after)}");
            }
        }
    }
}
