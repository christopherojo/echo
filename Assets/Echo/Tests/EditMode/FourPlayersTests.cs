using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Menus;
using Echo.Progression;
using Echo.Session;
using Echo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Tests.EditMode
{
    /// <summary>The experiment with three and four players: who has which device, colours, corners, numbers, saves, and how hard it gets.</summary>
    public class FourPlayersTests : InputTestFixture
    {
        DifficultyLevel _before;

        public override void Setup()
        {
            base.Setup();
            _before = Difficulty.Level;
            TestingCheats.Reset();
        }

        public override void TearDown()
        {
            Difficulty.Level = _before;
            Difficulty.MostBodies = Difficulty.UsualBodies;
            base.TearDown();
        }

        // ---- Whose device ----------------------------------------------------------------------------------------------------

        static (PlayerDeviceRoster Roster, InputDevice Keys, Gamepad[] Pads) Four(int pads = 3)
        {
            InputDevice keys = InputSystem.AddDevice<Keyboard>();
            Gamepad[] all = Enumerable.Range(0, pads).Select(_ => InputSystem.AddDevice<Gamepad>()).ToArray();
            var roster = new PlayerDeviceRoster();
            roster.StartSolo(all.Prepend(keys));
            foreach (Gamepad pad in all)
            {
                roster.TryJoin(pad, out int _);
            }

            return (roster, keys, all);
        }

        [Test]
        public void FourJoin_EachWithADeviceOfTheirOwn()
        {
            (PlayerDeviceRoster roster, InputDevice keys, Gamepad[] pads) = Four();

            Assert.That(roster.PlayerCount, Is.EqualTo(4));
            Assert.That(roster.DevicesFor(0), Is.EqualTo(new[] { keys }));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(roster.DevicesFor(i + 1), Is.EqualTo(new InputDevice[] { pads[i] }));
            }
        }

        [Test]
        public void ThePadOfOneOfThem_CannotJoinOnceMore()
        {
            (PlayerDeviceRoster roster, _, Gamepad[] pads) = Four(pads: 2);

            Assert.That(roster.TryJoin(pads[0], out int _), Is.False);
            Assert.That(roster.PlayerCount, Is.EqualTo(3));
        }

        [Test]
        public void ThePadThatNobodyHasYet_JoinsAsPlayerThree()
        {
            (PlayerDeviceRoster roster, _, _) = Four(pads: 1);
            Gamepad late = InputSystem.AddDevice<Gamepad>();
            Assert.That(roster.AddDevice(late), Is.Zero, "Whoever has only the keys may use it, until somebody holds Start on it.");
            Gamepad last = InputSystem.AddDevice<Gamepad>();
            Assert.That(roster.AddDevice(last), Is.EqualTo(-1), "Nobody's.");

            Assert.That(roster.TryJoin(late, out int who), Is.True);
            Assert.That(who, Is.EqualTo(2));
            Assert.That(roster.TryJoin(last, out who), Is.True);
            Assert.That(who, Is.EqualTo(3));
        }

        [Test]
        public void WhereTheKeysArePlayerTwos_ALaterPadIsStillForAThird()
        {
            InputDevice keys = InputSystem.AddDevice<Keyboard>();
            Gamepad first = InputSystem.AddDevice<Gamepad>(), late = InputSystem.AddDevice<Gamepad>();
            var roster = new PlayerDeviceRoster { First = first };
            roster.StartSolo(new[] { keys, first });
            Assert.That(roster.TryJoin(keys, out int _), Is.True);
            Assert.That(roster.AddDevice(late), Is.EqualTo(1));

            Assert.That(roster.MayJoin(keys), Is.False, "They joined with those.");
            Assert.That(roster.TryJoin(late, out int who), Is.True);
            Assert.That(who, Is.EqualTo(2));
            Assert.That(roster.DevicesFor(1), Is.EqualTo(new[] { keys }));
        }

        [Test]
        public void WhoeverLeft_CanComeBack_WithTheirPad()
        {
            (PlayerDeviceRoster roster, _, Gamepad[] pads) = Four();
            Assert.That(roster.TryLeave(3), Is.True);
            Assert.That(roster.PlayerCount, Is.EqualTo(3));
            Assert.That(roster.PlayerIndexOf(pads[2]), Is.Zero, "Player 1 has it again.");

            Assert.That(roster.TryJoin(pads[2], out int who), Is.True);
            Assert.That(who, Is.EqualTo(3));
        }

        [Test]
        public void OneWithoutAPad_LeavesNoGap()
        {
            (PlayerDeviceRoster roster, InputDevice keys, Gamepad[] pads) = Four();
            Assert.That(roster.CloseUp(1), Is.False, "They have one.");
            roster.RemoveDevice(pads[0]);

            Assert.That(roster.CloseUp(1), Is.True);
            Assert.That(roster.PlayerCount, Is.EqualTo(3));
            Assert.That(roster.DevicesFor(0), Is.EqualTo(new[] { keys }));
            Assert.That(roster.DevicesFor(1), Is.EqualTo(new InputDevice[] { pads[1] }));
            Assert.That(roster.DevicesFor(2), Is.EqualTo(new InputDevice[] { pads[2] }));
        }

        [Test]
        public void ThroughADoor_AllFourKeepTheirPads()
        {
            (PlayerDeviceRoster roster, _, _) = Four();
            var groups = Enumerable.Range(0, 4).Select(i => (IReadOnlyList<InputDevice>)roster.DevicesFor(i).ToArray()).ToArray();
            var next = new PlayerDeviceRoster();
            next.Restore(groups, InputSystem.devices);

            Assert.That(next.PlayerCount, Is.EqualTo(4));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(next.DevicesFor(i), Is.EqualTo(groups[i]));
            }
        }

        // ---- What they look like ---------------------------------------------------------------------------------------------

        static HashSet<int> Worn(GameSettings settings) => new HashSet<int>(Enumerable.Range(0, 4).Select(settings.CloakOf));

        [Test]
        public void FourNeverWearTheSameCloak([Values(-1, 1)] int direction, [NUnit.Framework.Range(0, 3)] int player)
        {
            var settings = new GameSettings();
            settings.Sanitize();
            var worn = new HashSet<int>();
            for (int i = 0; i < CloakColours.Count * 2; i++)
            {
                settings.StepCloak(player, direction);
                worn.Add(settings.CloakOf(player));
                Assert.That(Worn(settings).Count, Is.EqualTo(4));
            }

            // One and two choose as if they were alone in the world; the others from what is left.
            Assert.That(worn.Count, Is.EqualTo(CloakColours.Count - (player < 2 ? 1 : 3)));
        }

        [Test]
        public void FourCloaksThatCannotBe_ArePutRight()
        {
            var settings = new GameSettings { CloakOne = 2, CloakTwo = 3, CloakThree = 3, CloakFour = 99 };
            settings.Sanitize();

            Assert.That((settings.CloakOne, settings.CloakTwo), Is.EqualTo((2, 3)), "An older file's two stay as they are.");
            Assert.That(Worn(settings).Count, Is.EqualTo(4));
        }

        [Test]
        public void EachHasACorner_WhereNobodyElseIs()
        {
            var page = new GameObject("Page", typeof(RectTransform));
            Vector2[] anchors = Enumerable.Range(0, 4).Select(i => new HudCorner(page.transform, i, $"Player {i + 1}").Root.anchorMin).ToArray();

            Assert.That(anchors, Is.EqualTo(new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) }));
            var below = new HudCorner(page.transform, 3, "Player 4");
            Assert.That(below.At(40f, 30f), Is.EqualTo(new Vector2(-40f, 30f)), "Inwards from the right, and up.");
            Object.DestroyImmediate(page);
        }

        // ---- What they did ---------------------------------------------------------------------------------------------------

        [Test]
        public void NumbersOfFour_StandInColumns_AndTheBestIsAnyOfThem()
        {
            var stats = new StageStats();
            for (int i = 0; i < 4; i++)
            {
                stats.MarkJoined(i);
                stats.RecordDamageDone(i, 10f + i, defeated: i == 2);
            }

            StageStatsSnapshot snap = stats.Snapshot();
            Assert.That(snap.Players.Count(player => player.Participated), Is.EqualTo(4));
            Assert.That(snap.Active, Is.EqualTo(4));
            Assert.That(new StageComparison(snap).Many, Is.True);
            Assert.That(snap.Leader(player => player.DamageDone), Is.EqualTo(3));
            Assert.That(snap.Leader(player => player.EnemiesBeaten), Is.EqualTo(2));
        }

        [Test]
        public void ThePageBetweenTwoStages_HasAColumnForEach([Values(3, 4)] int players)
        {
            var stats = new StageStats();
            for (int i = 0; i < players; i++)
            {
                stats.MarkJoined(i);
                stats.RecordDamageDone(i, 40f + i, defeated: true);
            }

            var canvas = new GameObject("Canvas", typeof(RectTransform));
            StageSummaryPanel panel = StageSummaryPanel.Build(canvas.transform, stats.Snapshot(), null);
            for (int i = 0; i < 300 && !panel.Settled; i++)
            {
                panel.Tick(0.02f);
            }

            var numbers = panel.GetComponentInChildren<PartyNumbers>(true);
            Assert.That(panel.Settled, Is.True);
            Assert.That(numbers, Is.Not.Null);
            Assert.That(numbers.Players, Is.EqualTo(Enumerable.Range(0, players)));
            int[] shown = numbers.GetComponentsInChildren<NumeralGraphic>(true).Select(number => number.Value).ToArray();
            Assert.That(shown, Is.SupersetOf(Enumerable.Range(40, players)));
            Object.DestroyImmediate(canvas);
        }

        [Test]
        public void NumbersOfTwo_StayAsTheyWere()
        {
            var stats = new StageStats();
            stats.MarkJoined(0);
            stats.MarkJoined(1);

            Assert.That(stats.Snapshot().TwoPlayers, Is.True);
            Assert.That(new StageComparison(stats.Snapshot()).Many, Is.False);
        }

        // ---- The journey -----------------------------------------------------------------------------------------------------

        [Test]
        public void ASaveOfFour_BringsBackTheUpgradesOfAllFour()
        {
            int[][] picks = Enumerable.Range(0, 4).Select(i => new[] { i, 1, 4 - i }).ToArray();
            var save = new JourneySaveData();
            save.RecordStageReached(SceneNames.Greenwood, 6, 12, picks);

            Assert.That(JourneySaveData.FromJson(save.ToJson()).Progress().Picks, Is.EqualTo(picks));
        }

        [Test]
        public void ASaveOfTwo_LoadsAsItWas_AndThreeAndFourChooseAnew()
        {
            var config = ScriptableObject.CreateInstance<ProgressionConfig>();
            JourneySaveData old = JourneySaveData.FromJson("{\"Version\":4,\"CurrentStageScene\":\"Greenwood\",\"SharedLevel\":4,\"SharedMemory\":3,\"Picks\":[{\"Counts\":[2,1]},{\"Counts\":[0,3]}]}");
            var party = new SharedProgression(config);
            party.GoBackTo(old.Progress());

            Assert.That(party.Level, Is.EqualTo(4));
            Assert.That(party.UpgradesFor(0).Picks().Take(2), Is.EqualTo(new[] { 2, 1 }));
            Assert.That(party.UpgradesFor(1).Picks().Take(2), Is.EqualTo(new[] { 0, 3 }));
            Assert.That(party.PendingCountFor(2), Is.EqualTo(4), "Four levels, four to choose: they count from nought (D79).");
            Assert.That(party.PendingCountFor(3), Is.EqualTo(4));
            Object.DestroyImmediate(config);
        }

        // ---- How hard it gets ------------------------------------------------------------------------------------------------

        [TestCase(DifficultyLevel.AsMany, 3, 3, 1, 0)]
        [TestCase(DifficultyLevel.AsMany, 4, 4, 2, 0)]
        [TestCase(DifficultyLevel.ForTwo, 4, 4, 2, 0)]
        [TestCase(DifficultyLevel.ForFour, 3, 4, 2, 0)]
        [TestCase(DifficultyLevel.Evil, 3, 5, 2, 1)]
        [TestCase(DifficultyLevel.Evil, 4, 5, 2, 1)]
        [TestCase(DifficultyLevel.Impossible, 3, 6, 2, 2)]
        [TestCase(DifficultyLevel.Impossible, 4, 6, 2, 2)]
        public void WithThreeAndFour_ItGetsDenser_ButNoLongerThanForFour(DifficultyLevel level, int players, int fighters, int beyond, int pressure)
        {
            Difficulty.Level = level;

            Assert.That(Difficulty.Fighters(players), Is.EqualTo(fighters));
            Assert.That(Difficulty.BeyondTwo(players), Is.EqualTo(beyond));
            Assert.That(Difficulty.Pressure(players), Is.EqualTo(pressure));
        }

        [Test]
        public void OneAndTwo_FeelNothingOfIt_UpToAsForFour([Values(DifficultyLevel.AsMany, DifficultyLevel.ForTwo, DifficultyLevel.ForThree, DifficultyLevel.ForFour)] DifficultyLevel level, [Values(1, 2)] int players)
        {
            Difficulty.Level = level;

            Assert.That(Difficulty.Pressure(players), Is.Zero);
            Assert.That(GuardWavePlan.RoomForMany(players, 4), Is.Zero);
            Assert.That(GuardWavePlan.FallenFirst(Difficulty.Pressure(players)), Is.EqualTo(2));
        }

        [Test]
        public void ThreeAndFour_HaveOneMoreAgainstThem_ButNeverMoreThanFive([Values(3, 4)] int players)
        {
            Assert.That(GuardWavePlan.RoomForMany(players, 3), Is.EqualTo(1));
            Assert.That(GuardWavePlan.RoomForMany(players, 4), Is.EqualTo(1));
            Assert.That(GuardWavePlan.RoomForMany(players, 5), Is.Zero);
        }

        [Test]
        public void UnderPressure_TheNextComesForEachWhoFalls()
        {
            Assert.That(GuardWavePlan.ReinforcementsToSpawn(aliveCount: 4, remainingReserve: 3, activeCap: 5), Is.Zero);
            Assert.That(GuardWavePlan.ReinforcementsToSpawn(aliveCount: 4, remainingReserve: 3, activeCap: 5, GuardWavePlan.FallenFirst(1)), Is.EqualTo(1));
        }

        [Test]
        public void InAHurry_AFoeWalksFaster_ButWindsUpAsLongAsEver()
        {
            var config = ScriptableObject.CreateInstance<MeleeEnemyConfig>();
            try
            {
                (float Way, float WindsUp) Of(float hurry)
                {
                    var brain = new MeleeEnemyBrain(config, Vector2.up) { Hurry = hurry };
                    brain.Tick(0.02f, new EnemySenses(true, Vector2.up * 30f, true));
                    float speed = brain.Velocity.magnitude, winds = 0f;
                    for (int i = 0; i < 500 && brain.State != MeleeState.Strike; i++)
                    {
                        brain.Tick(0.02f, new EnemySenses(true, Vector2.up * 0.6f, true));
                        winds += brain.IsTelegraphing ? 0.02f : 0f;
                    }

                    return (speed, winds);
                }

                Assert.That(Of(1.5f).Way, Is.EqualTo(Of(1f).Way * 1.5f).Within(0.01f));
                Assert.That(Of(1.5f).WindsUp, Is.EqualTo(Of(1f).WindsUp).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        // ---- The two bosses --------------------------------------------------------------------------------------------------

        static List<BossTarget> Players(params Vector2[] at) => at.Select((one, i) => new BossTarget(i, new Vector3(one.x, 0f, one.y), true)).ToList();

        static readonly Vector2[] Spread = { new Vector2(-8f, -6f), new Vector2(8f, -6f), new Vector2(-8f, 6f), new Vector2(8f, 6f) };

        [Test]
        public void TheHounds_ForgetNobody([Values(3, 4)] int players)
        {
            var config = ScriptableObject.CreateInstance<HoundsConfig>();
            var brain = new HoundsBrain(config, Vector2.zero, 17.5f) { Home = new Vector2(-10f, 10f), Together = true, Wanted = HoundsFigure.Hunt };
            brain.Begin(again: true);
            List<BossTarget> party = Players(Spread.Take(players).ToArray());
            var gone = new int[players];
            var danger = new bool[2];
            for (float t = 0f; t < 60f; t += 1f / 60f)
            {
                brain.Tick(1f / 60f, party);
                for (int dog = 0; dog < 2; dog++)
                {
                    bool now = brain.Figure == HoundsFigure.Hunt && brain.Dog(dog).IsDangerous;
                    if (now && !danger[dog] && brain.Quarry(dog) >= 0)
                    {
                        gone[brain.Quarry(dog)]++;
                    }

                    danger[dog] = now;
                }
            }

            Assert.That(gone.Min(), Is.GreaterThan(0), $"How often each was gone for: {string.Join(", ", gone)}");
            Assert.That(gone.Max() - gone.Min(), Is.LessThanOrEqualTo(Mathf.Max(3, gone.Sum() / players)), string.Join(", ", gone));
            Object.DestroyImmediate(config);
        }

        [TestCase(2, 0, 0)]
        [TestCase(3, 0, 1)]
        [TestCase(4, 2, 2)]
        public void FromTheStag_PartsAnEcho_ForSomebodyElse(int players, int pressure, int least)
        {
            var config = ScriptableObject.CreateInstance<StagConfig>();
            var brain = new StagBrain(config, new StagCourt(Vector2.zero, 13.5f, new Vector2[0], 0.56f)) { Together = true, Pressure = pressure };
            List<BossTarget> party = Players(Spread.Take(players).ToArray());
            brain.Begin();
            var seen = new HashSet<StagWood.EchoRun>();
            int parted = 0;
            for (float t = 0f; t < 40f; t += 1f / 60f)
            {
                brain.Tick(1f / 60f, party);
                brain.TickWood(1f / 60f, party);
                for (int i = 0; i < StagWood.MostEchoes; i++)
                {
                    StagWood.EchoRun echo = brain.Wood.Echo(i);
                    if (!echo.Used || echo.Hunts < 0)
                    {
                        seen.Remove(echo);
                    }
                    else if (seen.Add(echo))
                    {
                        parted++;
                        Assert.That(echo.Hunts, Is.Not.EqualTo(brain.TargetId), "The stag itself goes for that one.");
                        Assert.That(echo.Age, Is.LessThan(-0.5f), "It stands and scrapes before it runs.");
                    }
                }
            }

            Assert.That(parted, least == 0 ? Is.Zero : (NUnit.Framework.Constraints.IResolveConstraint)Is.GreaterThanOrEqualTo(least));
            Object.DestroyImmediate(config);
        }
    }
}
