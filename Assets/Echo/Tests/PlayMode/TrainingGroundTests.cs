using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Arena;
using Echo.Combat;
using Echo.Progression;
using Echo.Training;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The training ground (N383 to N390): every place takes what it teaches and is ready again by itself, the ring's panel calls and sends
    /// away, and the course is run from the gate to the bell, by several at once. Skipped as long as the scene hasn't been built.
    /// </summary>
    public class TrainingGroundTests : PartyHands
    {
        const string ScenePath = "Assets/Echo/Scenes/TrainingGround.unity", RecordsKey = "Echo.TrainingCourse";

        string _records;

        public override void Setup()
        {
            base.Setup();
            // The best times of whoever plays on this machine are theirs.
            _records = PlayerPrefs.GetString(RecordsKey, null);
            PlayerPrefs.DeleteKey(RecordsKey);
        }

        public override void TearDown()
        {
            Time.captureFramerate = 0;
            if (string.IsNullOrEmpty(_records))
            {
                PlayerPrefs.DeleteKey(RecordsKey);
            }
            else
            {
                PlayerPrefs.SetString(RecordsKey, _records);
            }

            PlayerPrefs.Save();
            base.TearDown();
        }

        IEnumerator Enter(int players = 1)
        {
            if (!File.Exists(ScenePath))
            {
                Assert.Ignore("The training ground hasn't been built yet.");
            }

            Time.captureFramerate = 60;
            yield return LoadFor(ScenePath, players);
            yield return AllFor(0.5f);
        }

        static T The<T>() where T : Object
        {
            var one = Object.FindAnyObjectByType<T>();
            Assert.That(one, Is.Not.Null, typeof(T).Name);
            return one;
        }

        static T[] All<T>() where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsSortMode.None).OrderBy(one => one.transform.position.x).ToArray();

        static HitInfo Blow(AttackKind kind, int player = 0, int step = 0, int charge = 0, bool echo = false) =>
            new HitInfo(10f, kind, step, Vector3.forward, 0f, isFinisher: kind == AttackKind.Light && step == 2, attackerIndex: player, chargeLevel: charge, isEcho: echo);

        static float Flat(Vector3 way) => new Vector2(way.x, way.z).magnitude;

        // ---- The hub, the strikes and the leaps --------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator Jars_GiveWhatTheirLightSays_AndGrowBack()
        {
            yield return Enter();
            GiftHolder[] jars = All<GiftHolder>();
            Assert.That(jars.Select(jar => jar.Gift).Distinct().Count(), Is.EqualTo(3));

            GiftHolder life = jars.First(jar => jar.Gift == PracticeGift.Life);
            One.Life.Health.Set(One.Life.Health.Max * 0.4f);
            Put(One, life.transform.position + new Vector3(0f, 0f, -1.3f));
            yield return AllFor(0.2f);
            float before = One.Life.Health.Current;
            life.ReceiveHit(Blow(AttackKind.Light));
            yield return AllUntil(() => One.Life.Health.Current > before, 5f, "The life in it goes to whoever stands there.");

            GiftHolder echo = jars.First(jar => jar.Gift == PracticeGift.Echo);
            int had = Echoes(One).Charges.Ready;
            echo.ReceiveHit(Blow(AttackKind.Light));
            Assert.That(Echoes(One).Charges.Ready, Is.EqualTo(Mathf.Min(had + 1, Echoes(One).Charges.Max)));

            Put(One, new Vector3(0f, 0f, -4f));
            foreach (GiftHolder jar in jars)
            {
                jar.ReceiveHit(Blow(AttackKind.Light));
                Assert.That(jar.State.IsWhole, Is.False);
            }

            yield return AllUntil(() => jars.All(jar => jar.State.IsWhole), 16f, "All of them stand there again.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhatIsToBeStruck_TakesItsMoveOnly_AndIsWholeAgain()
        {
            yield return Enter();
            var right = new Dictionary<string, HitInfo>
            {
                ["Barricade"] = Blow(AttackKind.Heavy),
                ["Wall"] = Blow(AttackKind.Heavy, charge: 2),
                ["High Lantern"] = Blow(AttackKind.Aerial),
                ["Stake"] = Blow(AttackKind.AerialHeavy),
                ["Course Gong"] = Blow(AttackKind.Aerial),
            };
            PracticeTarget[] targets = All<PracticeTarget>();
            Assert.That(targets.Select(target => target.name).Distinct(), Is.EquivalentTo(right.Keys));
            foreach (PracticeTarget target in targets)
            {
                target.ReceiveHit(Blow(AttackKind.Light));
                Assert.That(target.State.IsWhole, Is.True, $"{target.name} wants another blow.");
                target.ReceiveHit(right[target.name]);
                Assert.That(target.State.IsWhole, Is.False, target.name);
            }

            yield return AllUntil(() => targets.All(target => target.State.IsWhole), 6f, "All of it is whole again.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheChain_LightsTheDummysLights_ByHand()
        {
            yield return Enter();
            ChainDummy dummy = All<ChainDummy>()[1];
            Put(One, dummy.transform.position + new Vector3(0f, 0f, -1.4f));
            yield return For(0.2f);
            ComboState combo = One.GetComponent<PlayerCombat>().Combo;
            for (int cut = 0; cut < 3; cut++)
            {
                int now = cut;
                yield return Do(Keys, Act.Light, () => combo.IsAttacking && combo.StepIndex == now, $"Cut {now + 1}");
                yield return Until(() => dummy.Lit == now + 1, 0.6f, $"Light {now + 1}");
                yield return Until(() => combo.Elapsed > 0.42f, 1f, "Not too early: whoever hammers on it gets no chain.");
            }

            Assert.That(dummy.Chains, Is.EqualTo(1), "Three light blows in their time make a chain.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheQuickRow_IsRunByEachOnTheirOwn()
        {
            yield return Enter(2);
            QuickRow row = The<QuickRow>();
            StrikePlate[] targets = row.GetComponentsInChildren<StrikePlate>();
            int last = targets.Length - 1;
            for (int i = 0; i < last; i++)
            {
                targets[i].ReceiveHit(Blow(AttackKind.Light, player: 0));
                yield return AllFor(0.1f);
                Assert.That(row.State.Next(0), Is.EqualTo(i + 1));
                Assert.That(row.State.Next(1), Is.Zero, "The other one hasn't begun.");
            }

            targets[last].ReceiveHit(Blow(AttackKind.Light, player: 0));
            Assert.That(row.TimesDone, Is.Zero, "The last one takes only a blow out of a roll.");
            targets[last].ReceiveHit(Blow(AttackKind.Dash, player: 0));
            Assert.That(row.TimesDone, Is.EqualTo(1));

            targets[0].ReceiveHit(Blow(AttackKind.Light, player: 1));
            Assert.That(row.State.Next(1), Is.EqualTo(1));
            yield return AllUntil(() => row.State.Next(1) == 0 && row.State.Next(0) == 0, 4f, "Too slow: it goes out, and begins again.");
        }

        // ---- The echo ----------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator TheGate_OpensToTheEchoAndTheBladeTogether_AndShutsAgain()
        {
            yield return Enter();
            PracticeGate gate = The<PracticeGate>();
            StrikePlate[] discs = gate.GetComponentsInChildren<StrikePlate>();
            discs[0].ReceiveHit(Blow(AttackKind.Light));
            discs[1].ReceiveHit(Blow(AttackKind.Light, echo: true));
            Assert.That(gate.IsOpen, Is.False, "One wants the echo, the other the blade.");
            yield return AllFor(0.2f);
            discs[0].ReceiveHit(Blow(AttackKind.Light, echo: true));
            discs[1].ReceiveHit(Blow(AttackKind.Light));
            Assert.That(gate.IsOpen, Is.True);
            yield return AllUntil(() => !gate.IsOpen, 8f, "It shuts again.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheShell_OpensForWhoeverStandsOnThePlate_AndTakesOnlyAnEcho()
        {
            yield return Enter(2);
            foreach (EchoStand stand in All<EchoStand>())
            {
                StrikePlate heart = stand.GetComponentInChildren<StrikePlate>();
                heart.ReceiveHit(Blow(AttackKind.Light, echo: true));
                Assert.That(stand.TimesDone, Is.Zero, "It is shut.");
                Put(Player(1), stand.PlateAt);
                yield return AllUntil(() => stand.IsOpen, 2f, "Somebody stands on the plate.");
                heart.ReceiveHit(Blow(AttackKind.Light));
                Assert.That(stand.TimesDone, Is.Zero, "No living blade.");
                heart.ReceiveHit(Blow(AttackKind.Light, player: 1, echo: true));
                Assert.That(stand.TimesDone, Is.EqualTo(1));
                Put(Player(1), new Vector3(0f, 0f, -4f));
                yield return AllUntil(() => !stand.IsOpen, 2f, "Nobody stands there any more.");
            }
        }

        // ---- Timing ------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(180000)]
        public IEnumerator TheParry_IsPractised_AtThreeSpeeds()
        {
            yield return Enter();
            ParrySparring partner = The<ParrySparring>();
            Put(One, partner.transform.position);
            for (int swing = 0; swing < 9 && partner.Streak.Now(0) < 3; swing++)
            {
                yield return Until(() => partner.TimeToBlow(0) > 0.01f && partner.TimeToBlow(0) < 0.1f, 5f, $"The blade is about to land ({swing}).");
                // Each blow comes from another side: only whoever looks at it parries.
                One.transform.rotation = Quaternion.LookRotation(partner.BlowFrom(0));
                Keys.Held = Act.Parry;
                yield return Frame();
                yield return Frame();
                Keys.Held = Act.None;
                yield return Until(() => partner.TimeToBlow(0) <= 0.01f || partner.TimeToBlow(0) > 0.2f, 2f, "It has landed.");
                yield return Frame();
            }

            Assert.That(partner.Streak.Best(0), Is.GreaterThanOrEqualTo(3), "Three in a row.");

            StrikePlate[] posts = partner.GetComponentsInChildren<StrikePlate>();
            posts[2].ReceiveHit(Blow(AttackKind.Light));
            Assert.That(partner.SpeedOf(0), Is.EqualTo(2));
            Assert.That(partner.Streak.Now(0), Is.Zero, "Another speed is another streak.");
            Assert.That(partner.Streak.Best(0), Is.GreaterThanOrEqualTo(3), "The best stays.");

            One.Life.Health.Set(8f);
            yield return For(7f);
            Assert.That(One.IsDead, Is.False, "It hurts, but it never kills.");
            Assert.That(One.Life.Health.Current, Is.InRange(0.9f, 7.9f));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheThrust_IsRolledClearOf()
        {
            yield return Enter();
            DodgeSparring partner = The<DodgeSparring>();
            Vector3 place = partner.transform.position + new Vector3(-1f, 0f, -1.2f);
            for (int thrust = 0; thrust < 6 && partner.Streak.Best(0) < 2; thrust++)
            {
                Put(One, place);
                yield return Until(() => partner.TimeToThrust(0) > 0.6f, 5f, "It takes aim.");
                yield return Until(() => partner.TimeToThrust(0) > 0.01f && partner.TimeToThrust(0) < 0.3f, 5f, "It is about to land.");
                // It comes from the north: a roll to the east leaves its line.
                Keys.Stick = Vector2.right;
                Keys.Held = Act.Roll;
                yield return For(0.1f);
                Keys.Held = Act.None;
                yield return For(0.4f);
                Keys.Stick = Vector2.zero;
                yield return Frame();
            }

            Assert.That(partner.Streak.Best(0), Is.GreaterThanOrEqualTo(2));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheBeam_IsJumpedOver_AndQuickens()
        {
            yield return Enter();
            SweepBeam beam = All<SweepBeam>().Single(one => one.Rack != null);
            Vector3 place = beam.transform.position + new Vector3(0f, 0f, -1.9f);
            Put(One, place);
            yield return Until(() => beam.HitsDealt > 0, 5f, "Whoever only stands there is hit.");
            yield return For(0.5f);
            float slow = Mathf.Abs(beam.Speed);
            for (float t = 0f; t < 25f && beam.Rack.Streak.Now(0) < 3; t += Time.deltaTime)
            {
                Vector3 offset = One.transform.position - beam.transform.position;
                float comes = beam.State.TimeTo(new Vector2(offset.x, offset.z), beam.Speed);
                if (One.IsGrounded && Flat(One.transform.position - place) > 0.5f)
                {
                    Put(One, place);
                }

                // Held until it has gone by, as for a whole jump.
                Keys.Held = comes < 0.27f || comes > 180f / Mathf.Abs(beam.Speed) - 0.15f ? Act.Jump : Act.None;
                yield return Frame();
            }

            Assert.That(beam.Rack.Streak.Now(0), Is.GreaterThanOrEqualTo(3));
            yield return For(0.2f);
            Assert.That(Mathf.Abs(beam.Speed), Is.GreaterThan(slow));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheArrows_HitWhoeverStands_AndGoOverWhoeverRolls()
        {
            yield return Enter();
            ArrowLane lane = All<ArrowLane>().Single(one => one.Rack != null);
            Vector3 place = lane.transform.position;
            Put(One, place);
            yield return Until(() => lane.HitsDealt > 0, 6f, "Whoever stands in the lane is hit.");
            for (int volley = 0; volley < 6 && lane.Rack.Streak.Best(0) < 1; volley++)
            {
                yield return Until(() => lane.Lane.Drawing > 0.1f, 6f, "The strings go back.");
                Put(One, place);
                yield return Until(() => lane.Lane.Flying && (One.transform.position.x - lane.Lane.ArrowX) * lane.Lane.Way < 2.6f, 4f, "They fly.");
                Keys.Stick = Vector2.left * lane.Lane.Way;
                Keys.Held = Act.Roll;
                yield return For(0.1f);
                Keys.Held = Act.None;
                Keys.Stick = Vector2.zero;
                yield return For(0.5f);
            }

            Assert.That(lane.Rack.Streak.Best(0), Is.GreaterThanOrEqualTo(1));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheBows_RestWhileNobodyIsAtTheirLane()
        {
            yield return Enter();
            foreach (ArrowLane lane in All<ArrowLane>())
            {
                var strip = new Bounds(lane.transform.position, new Vector3(Mathf.Abs(lane.Lane.ToX - lane.Lane.FromX), 1f, lane.Lane.Depth));
                Put(One, new Vector3(strip.center.x, strip.center.y, strip.max.z + 3.2f));
                int before = lane.Lane.Volley;
                yield return AllFor(3f);
                Assert.That(lane.Lane.Volley, Is.EqualTo(before), $"{lane.name}: not for somebody who only walks by.");
                Put(One, new Vector3(strip.center.x, strip.center.y, strip.max.z + 1f));
                yield return Until(() => lane.Lane.Volley > before, 4f, "Right beside it they see how it goes.");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Four_PractiseBesideEachOther()
        {
            yield return Enter(4);
            ParrySparring parry = The<ParrySparring>();
            DodgeSparring dodge = The<DodgeSparring>();
            foreach (Vector3 mat in new[] { parry.transform.position, dodge.transform.position })
            {
                bool parries = mat == parry.transform.position;
                for (int i = 0; i < 4; i++)
                {
                    Put(Player(i), mat + Quaternion.Euler(0f, 45f + 90f * i, 0f) * Vector3.forward * 1.5f);
                }

                var had = new HashSet<int>();
                yield return AllUntil(() =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        if ((parries ? parry.TimeToBlow(i) : dodge.TimeToThrust(i)) > 0f)
                        {
                            had.Add(i);
                        }
                    }

                    return had.Count == 4;
                }, 5f, "Everybody has a partner of their own.");
            }
        }

        // ---- Upgrades to try out -----------------------------------------------------------------------------------------

        [UnityTest, Timeout(120000)]
        public IEnumerator TheUpgradeStone_GivesNoneSomeOrAll_ToWhoeverOpensIt_AndNothingOfItIsKept()
        {
            yield return Enter(2);
            UpgradeBench bench = The<UpgradeBench>();
            int[] came = bench.PicksOf(0);
            float health = Player(0).Life.Health.Max, other = Player(1).Life.Health.Max;
            StrikePlate stone = bench.GetComponentInChildren<StrikePlate>();
            stone.ReceiveHit(Blow(AttackKind.Light, player: 0, echo: true));
            Assert.That(bench.IsOpen, Is.False, "An echo opens nothing.");
            stone.ReceiveHit(Blow(AttackKind.Light, player: 0));
            bench.Press((int)UpgradeSet.All);
            Assert.That(bench.SetOf(0), Is.EqualTo(UpgradeSet.All));
            Assert.That(Player(0).Life.Health.Max, Is.GreaterThan(health));
            float most = Player(0).Life.Health.Max;
            bench.Press((int)UpgradeSet.Some);
            Assert.That(Player(0).Life.Health.Max, Is.GreaterThan(health).And.LessThan(most));
            Assert.That(Player(1).Life.Health.Max, Is.EqualTo(other), "Each has their own.");
            bench.Press((int)UpgradeSet.None);
            Assert.That(bench.PicksOf(0), Is.All.Zero);
            Assert.That(Player(0).Life.Health.Current, Is.LessThanOrEqualTo(Player(0).Life.Health.Max));
            bench.Close();
            yield return AllFrame();

            stone.ReceiveHit(Blow(AttackKind.Light, player: 1));
            bench.Press((int)UpgradeSet.All);
            Object.Destroy(bench.gameObject);
            yield return AllFrame();
            Assert.That(JourneyProgression.Current.UpgradesFor(0).Picks(), Is.EqualTo(came), "They go on with what they came with.");
            Assert.That(JourneyProgression.Current.UpgradesFor(1).Picks(), Is.EqualTo(came));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheUpgradeStone_ShowsWhereOneIs_AndCustomStaysWhatItWas([Values(0, 1)] int who)
        {
            yield return Enter(2);
            UpgradeBench bench = The<UpgradeBench>();
            Put(Player(who), bench.StoneAt + new Vector3(0f, 0f, 1.6f));
            bench.GetComponentInChildren<StrikePlate>().ReceiveHit(Blow(AttackKind.Light, player: who));
            yield return AllFor(0.4f);
            int health = UpgradeBench.CellOf(UpgradeKind.MaxHealth);
            bench.Press(health);
            bench.Press(health);
            int[] mixture = bench.PicksOf(who);
            Assert.That(bench.SetOf(who), Is.EqualTo(UpgradeSet.Custom));
            Assert.That(mixture.Sum(), Is.EqualTo(2));

            bench.Press((int)UpgradeSet.None);
            for (int cell = 0; cell <= (int)UpgradeSet.Custom; cell++)
            {
                if (cell > 0)
                {
                    Hands[who].Stick = Vector2.right;
                    yield return AllUntil(() => bench.Cursor == cell, 1f, "One step to the right.");
                    Hands[who].Stick = Vector2.zero;
                    yield return AllFor(0.1f);
                }

                Assert.That(LitCells(), Is.EqualTo(new[] { cell }), "One sees where one is.");
                Assert.That(bench.PicksOf(who), Is.All.Zero, "Going over them takes nothing.");
            }

            Hands[who].Held = Act.Light;
            yield return AllUntil(() => bench.SetOf(who) == UpgradeSet.Custom, 1f, "Taken.");
            Hands[who].Held = Act.None;
            Assert.That(bench.PicksOf(who), Is.EqualTo(mixture), "Theirs is what it was, and not all of them.");
            bench.Press((int)UpgradeSet.All);
            bench.Press((int)UpgradeSet.Custom);
            Assert.That(bench.PicksOf(who), Is.EqualTo(mixture), "Also after all of them.");
        }

        /// <summary>The cells of the open panel whose board is in somebody's colour where one can see it.</summary>
        static int[] LitCells() => Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None)
            .Where(board => board.name == "Board" && board.transform.parent.name.StartsWith("Cell ") && board.color.a > 0.5f
                && board.rectTransform.anchoredPosition.sqrMagnitude < 100f && board.rectTransform.rect.width > 40f)
            .Select(board => int.Parse(board.transform.parent.name.Substring(5))).ToArray();

        [UnityTest, Timeout(120000)]
        public IEnumerator TheUpgradeStone_GivesOneMoreOrLessOfEach_AndTheOtherPlayerGoesOn([Values(0, 1)] int who)
        {
            yield return Enter(2);
            UpgradeBench bench = The<UpgradeBench>();
            Put(Player(who), bench.StoneAt + new Vector3(0f, 0f, 1.6f));
            yield return AllFor(0.2f);
            bench.GetComponentsInChildren<StrikePlate>().Single(plate => plate.name == "Upgrade Stone").ReceiveHit(Blow(AttackKind.Light, player: who));
            Assert.That(bench.Opener, Is.EqualTo(who));
            yield return AllFor(0.4f);
            int damage = UpgradeBench.CellOf(UpgradeKind.SwordDamage);
            Hands[who].Stick = Vector2.down;
            yield return AllUntil(() => bench.Cursor == damage, 2f, "One step down.");
            Hands[who].Stick = Vector2.zero;
            yield return AllFor(0.3f);
            Hands[who].Stick = Vector2.right;
            yield return AllUntil(() => bench.PicksOf(who)[(int)UpgradeKind.SwordDamage] == 1, 2f, "One more.");
            Hands[who].Stick = Vector2.zero;
            yield return AllFor(0.3f);
            Assert.That(bench.Cursor, Is.EqualTo(damage), "They stay on its line.");
            Hands[who].Stick = Vector2.left;
            yield return AllUntil(() => bench.PicksOf(who)[(int)UpgradeKind.SwordDamage] == 0, 2f, "One less.");
            Hands[who].Stick = Vector2.zero;
            yield return AllFor(0.3f);

            int most = JourneyProgression.Current.Config.MostOf(UpgradeKind.SwordDamage);
            for (int i = 1; i <= most; i++)
            {
                bench.Press(damage);
                Assert.That(bench.PicksOf(who)[(int)UpgradeKind.SwordDamage], Is.EqualTo(i));
            }

            bench.Press(damage);
            Assert.That(bench.PicksOf(who)[(int)UpgradeKind.SwordDamage], Is.Zero, "After the most it begins anew.");
            bench.Press((int)UpgradeSet.All);
            Assert.That(bench.SetOf(who), Is.EqualTo(UpgradeSet.All));
            Assert.That(bench.PicksOf(1 - who), Is.All.Zero, "The other one's are theirs.");
            Hands[who].Held = who == 0 ? Act.Heavy : Act.Parry;
            yield return AllUntil(() => !bench.IsOpen, 1f, "Back.");
            Hands[who].Held = Act.None;
            yield return AllFor(0.2f);
            Assert.That(Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Any(canvas => canvas.name == "Upgrade Panel"), Is.False);
        }

        // ---- The ring ----------------------------------------------------------------------------------------------------

        static readonly Vector3 InRing = new Vector3(0f, -1f, -26f);

        [UnityTest, Timeout(120000)]
        public IEnumerator ThePanel_IsSteeredByWhoeverOpenedIt([Values(0, 1)] int who)
        {
            yield return Enter(2);
            CallPanel panel = The<CallPanel>();
            RingCaller ring = The<RingCaller>();
            Assert.That(ring.IsQuiet, Is.True, "Nobody is there until somebody is called.");
            int other = 1 - who;
            Put(Player(who), panel.StoneAt + new Vector3(0f, 0f, 1.4f));
            Put(Player(other), panel.StoneAt + new Vector3(-3f, 0f, 1.4f));
            yield return AllFor(0.2f);
            panel.GetComponentInChildren<StrikePlate>().ReceiveHit(Blow(AttackKind.Light, player: who));
            Assert.That(panel.Opener, Is.EqualTo(who));
            yield return AllFor(0.4f);

            // Down from the first number to the first foe, while the other one runs on.
            Vector3 stood = Player(who).transform.position, ran = Player(other).transform.position;
            Hands[other].Stick = Vector2.left;
            Hands[who].Stick = Vector2.down;
            yield return AllUntil(() => panel.Cursor == panel.CellOfFoe(0), 2f, "One step down.");
            Hands[who].Stick = Vector2.zero;
            yield return AllFor(0.3f);
            Hands[other].Stick = Vector2.zero;
            Assert.That(LitCells(), Is.EqualTo(new[] { panel.CellOfFoe(0) }), "One sees where one is.");
            Assert.That(Flat(Player(who).transform.position - stood), Is.LessThan(0.3f));
            Assert.That(Flat(Player(other).transform.position - ran), Is.GreaterThan(0.5f));

            Hands[who].Held = Act.Jump;
            yield return AllUntil(() => ring.FoesHere == 1, 1f, "One of them comes.");
            Hands[who].Held = Act.None;
            yield return AllFor(0.1f);
            Assert.That(panel.IsOpen, Is.True, "One may want more of them.");

            Hands[who].Held = who == 0 ? Act.Heavy : Act.Parry;
            yield return AllUntil(() => !panel.IsOpen, 1f, "Back.");
            Hands[who].Held = Act.None;
            yield return AllFor(0.3f);
            Hands[who].Stick = Vector2.up;
            yield return AllUntil(() => Flat(Player(who).transform.position - stood) > 0.4f, 2f, "They are let go.");
            Hands[who].Stick = Vector2.zero;
            ring.SendAway();
            yield return AllFrame();
            Assert.That(ring.IsQuiet, Is.True);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator EveryFoeAndEveryBoss_CanBeCalled_AndSentAway()
        {
            yield return Enter();
            RingCaller ring = The<RingCaller>();
            RingEdge edge = The<RingEdge>();
            Put(One, InRing);
            Assert.That(ring.Foes.Count, Is.GreaterThanOrEqualTo(20));
            Assert.That(ring.Bosses.Count, Is.GreaterThanOrEqualTo(8));
            for (int i = 0; i < ring.Foes.Count; i++)
            {
                int came = ring.CallFoe(i, 5);
                Assert.That(came, Is.InRange(1, 5), ring.Foes[i].Name);
                came += ring.CallFoe(0, 5);
                Assert.That(ring.FoesHere, Is.EqualTo(came).And.LessThanOrEqualTo(5));
                yield return AllFor(0.1f);
                Assert.That(edge.IsShut, Is.False, "Small ones shut nobody in.");
                ring.SendAway();
                Assert.That(ring.IsQuiet, Is.True);
                yield return AllFrame();
            }

            for (int i = 0; i < ring.Bosses.Count; i++)
            {
                ring.MakeWhole();
                ring.CallFoe(0, 2);
                Assert.That(ring.CallBoss(i), Is.True);
                Assert.That(ring.FoesHere, Is.Zero, "A boss comes alone.");
                yield return AllFor(0.5f);
                Assert.That(ring.Boss, Is.SameAs(ring.Bosses[i]), ring.Bosses[i].Title);
                Assert.That(edge.IsShut, Is.True, ring.Bosses[i].Title);
                ring.SendAway();
                yield return AllFrame();
                yield return AllFrame();
                Assert.That(ring.IsQuiet, Is.True, ring.Bosses[i].Title);
                Assert.That(edge.IsShut, Is.False, "It opens at once.");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WithABossThere_NobodyStandsOutsideTheMist_ButWhoeverPractisesElsewhereIsLeftAlone()
        {
            yield return Enter(2);
            RingCaller ring = The<RingCaller>();
            RingEdge edge = The<RingEdge>();
            Vector3 middle = ring.transform.position;
            Put(Player(0), InRing);
            Put(Player(1), middle + new Vector3(0f, 0.4f, 15.6f));
            yield return AllFor(0.3f);
            ring.CallBoss(0);
            yield return AllUntil(() => edge.IsShut && Flat(Player(1).transform.position - middle) < 13.5f, 1f, "Whoever stands at the mist is taken in.");
            ring.SendAway();
            yield return AllFrame();
            yield return AllFrame();
            Assert.That(edge.IsShut, Is.False);

            var elsewhere = new Vector3(0f, 0f, -11f);
            Put(Player(1), elsewhere);
            yield return AllFor(0.2f);
            ring.MakeWhole();
            ring.CallBoss(0);
            yield return AllFor(1f);
            Assert.That(edge.IsShut, Is.True);
            Assert.That(Flat(Player(1).transform.position - elsewhere), Is.LessThan(1f));
            ring.SendAway();
            yield return AllFrame();
        }

        // ---- The course --------------------------------------------------------------------------------------------------

        ObstacleCourse Course => The<ObstacleCourse>();

        IEnumerator SetOut(params int[] players)
        {
            ObstacleCourse course = Course;
            foreach (int player in players)
            {
                Put(Player(player), course.Places[0] + Vector3.forward * (0.8f * player));
            }

            yield return AllUntil(() => players.All(player => course.RunOf(player)?.Phase == CoursePhase.Ready), 2f, "In the gate the clock is set.");
        }

        IEnumerator Go(int player, int to)
        {
            ObstacleCourse course = Course;
            CourseRun run = course.RunOf(player);
            // Beside each other, not into one another.
            Put(Player(player), course.Places[to] + Vector3.right * (0.7f * player));
            yield return AllUntil(() => run.Reached >= to, 2f, $"Player {player + 1} is at place {to} ({State(Player(player))}).");
        }

        IEnumerator Leave(int player)
        {
            CourseRun run = Course.RunOf(player);
            Put(Player(player), Course.Places[0] + new Vector3(2.2f, 0f, -0.4f));
            yield return AllUntil(() => run.Phase == CoursePhase.Running, 1f, "Out of the gate the clock runs.");
        }

        static void Ring(int player) => The<StrikerMast>().GetComponentInChildren<StrikePlate>().ReceiveHit(Blow(AttackKind.AerialHeavy, player));

        [UnityTest, Timeout(120000)]
        public IEnumerator TheCourse_IsRunFromTheGateToTheBell()
        {
            yield return Enter();
            ObstacleCourse course = Course;
            yield return SetOut(0);
            CourseRun run = course.RunOf(0);
            Assert.That(run.Time, Is.Zero);
            yield return Leave(0);
            Ring(0);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Running), "The bell alone is no way.");
            for (int i = 1; i < course.Places.Count; i++)
            {
                yield return Go(0, i);
            }

            Assert.That(The<CourseClocks>().IsShown(0), Is.True);
            The<StrikerMast>().GetComponentInChildren<StrikePlate>().ReceiveHit(Blow(AttackKind.Heavy));
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Running), "Only the plunge sends the light up to the bell.");
            Ring(0);
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Done));
            Assert.That(course.Records.Best[0], Is.EqualTo(run.Time).And.GreaterThan(0f));
            float time = run.Time;
            yield return AllFor(1f);
            Assert.That(run.Time, Is.EqualTo(time), "It stands.");
            yield return SetOut(0);
            Assert.That(course.Records.Best[0], Is.EqualTo(time), "The best stays while one runs again.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverFalls_StandsAtTheLastPlaceAMomentLater()
        {
            yield return Enter();
            ObstacleCourse course = Course;
            yield return SetOut(0);
            yield return Leave(0);
            CourseRun run = course.RunOf(0);
            for (int i = 1; i <= 2; i++)
            {
                yield return Go(0, i);
            }

            Put(One, new Vector3(38.6f, 0f, 13.2f));
            yield return AllFrame();
            yield return AllUntil(() => Flat(One.transform.position - run.Back) < 1.6f, 1.3f, "Out of the pond.");
            Assert.That(run.Phase, Is.EqualTo(CoursePhase.Running), "The clock runs on.");
            for (int i = 3; i <= 5; i++)
            {
                yield return Go(0, i);
            }

            yield return AllFor(0.3f);
            Put(One, new Vector3(20f, 2.4f, 39f));
            yield return AllFrame();
            yield return AllUntil(() => Flat(One.transform.position - run.Back) < 1.6f, 1.3f, "Out of the ravine.");
            Assert.That(run.Reached, Is.EqualTo(5));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Two_RunAtOnce_EachWithTheirOwnClock()
        {
            yield return Enter(2);
            ObstacleCourse course = Course;
            yield return SetOut(0, 1);
            yield return Leave(0);
            yield return AllFor(1f);
            Assert.That(course.RunOf(1).Phase, Is.EqualTo(CoursePhase.Ready));
            yield return Leave(1);
            for (int i = 1; i < course.Places.Count; i++)
            {
                yield return Go(1, i);
                yield return Go(0, i);
            }

            Ring(1);
            Assert.That(course.RunOf(0).Phase, Is.EqualTo(CoursePhase.Running), "It rang for the other one.");
            yield return AllFor(0.3f);
            Ring(0);
            Assert.That(course.RunOf(0).Time, Is.GreaterThan(course.RunOf(1).Time + 1f));
            Assert.That(course.Records.Fastest, Is.EqualTo(1));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheStones_ComeWhenTheGongCalls_AndOneSinksUnderWhoeverDawdles()
        {
            yield return Enter();
            SteppingStones stones = The<SteppingStones>();
            Assert.That(stones.State(2).IsUp, Is.False);
            stones.Gong.ReceiveHit(Blow(AttackKind.Aerial));
            yield return AllUntil(() => stones.State(2).IsUp && stones.State(3).IsUp, 2f, "They come up.");
            for (int i = 0; i < stones.Count; i++)
            {
                Put(One, stones.TopOf(i));
                yield return AllFor(0.25f);
                Assert.That(One.transform.position.y, Is.EqualTo(stones.TopOf(i).y).Within(0.2f), $"Stone {i + 1} bears them.");
            }

            Put(One, stones.TopOf(1));
            yield return AllUntil(() => stones.State(1).Down > 0.9f, 6f, "It goes down under them.");
            Put(One, new Vector3(0f, 0f, -4f));
            yield return AllUntil(() => stones.State(1).IsUp && !stones.State(2).IsUp, 14f, "It comes back, and the called ones go.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheRafts_CarryWhoeverStandsOnThem()
        {
            yield return Enter();
            MovingPlatformRiders rafts = The<MovingPlatformRiders>();
            StrikePlate disc = Object.FindObjectsByType<StrikePlate>(FindObjectsSortMode.None).OrderBy(one => Vector3.Distance(one.transform.position, rafts.DiscAt)).First();
            Put(One, rafts.DeckAt(0));
            yield return AllFor(0.3f);
            float from = One.transform.position.x;
            disc.ReceiveHit(Blow(AttackKind.Light));
            Assert.That(rafts.State(0).Phase, Is.EqualTo(RaftPhase.Here), "No living blade calls it.");
            disc.ReceiveHit(Blow(AttackKind.Light, echo: true));
            yield return AllUntil(() => rafts.State(0).Phase == RaftPhase.There, 5f, "It crosses.");
            Assert.That(One.transform.position.x, Is.LessThan(from - 2.5f));
            Assert.That(Flat(One.transform.position - rafts.DeckAt(0)), Is.LessThan(0.6f));
            Assert.That(One.transform.position.y, Is.EqualTo(rafts.DeckAt(0).y).Within(0.2f));

            Put(One, rafts.DeckAt(1));
            yield return AllFor(5f);
            Assert.That(Flat(One.transform.position - rafts.DeckAt(1)), Is.LessThan(0.8f), "The other one goes to and fro with them.");
            yield return AllUntil(() => rafts.State(0).Phase == RaftPhase.Here, 6f, "The first one waits on its side again.");
        }
    }
}
