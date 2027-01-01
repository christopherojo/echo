using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// The Belfry Stag in a round court round the origin, as large as in the scene and with its four posts. What its thorns, its echoes and its
    /// single blows do is in StagThornsTests, StagEchoesTests and StagBlowsTests.
    /// </summary>
    public partial class StagBrainTests
    {
        const float Step = 1f / 60f;
        const float Radius = 13.5f;
        static readonly Vector2[] Posts = { new Vector2(5.42f, 6.02f), new Vector2(-5.42f, 6.02f), new Vector2(-5.42f, -6.02f), new Vector2(5.42f, -6.02f) };

        StagConfig _config;
        StagCourt _court;
        StagBrain _brain;
        readonly List<StagHit> _hits = new List<StagHit>();
        readonly List<StagEvent> _events = new List<StagEvent>();

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<StagConfig>();
            Build();
        }

        void Build(bool posts = true)
        {
            _court = new StagCourt(Vector2.zero, Radius, posts ? Posts : new Vector2[0], 0.56f);
            _brain = new StagBrain(_config, _court);
            _hits.Clear();
            _events.Clear();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        static List<BossTarget> Players(params Vector2[] positions) => positions.Select((at, i) => new BossTarget(i, new Vector3(at.x, 0f, at.y), true)).ToList();

        void Tick(List<BossTarget> players)
        {
            _hits.AddRange(_brain.Tick(Step, players));
            _events.AddRange(_brain.Events);
            _hits.AddRange(_brain.TickWood(Step, players));
        }

        void Until(System.Func<bool> so, System.Func<List<BossTarget>> players, float longest = 40f)
        {
            for (float t = 0f; t < longest; t += Step)
            {
                if (so())
                {
                    return;
                }

                Tick(players());
            }

            Assert.Fail($"It didn't happen in {longest} s ({_brain.Phase}, {_brain.Attack}).");
        }

        void Until(System.Func<bool> so, List<BossTarget> players, float longest = 40f) => Until(so, () => players, longest);

        void Wake(List<BossTarget> players)
        {
            _brain.Begin();
            Until(() => _brain.Phase == StagPhase.Stalk, players);
        }

        // ---- Asleep, awake --------------------------------------------------------------------------------------------------

        [Test]
        public void Asleep_NothingTouchesIt_AndItStays()
        {
            List<BossTarget> players = Players(new Vector2(2f, 0f));
            for (int i = 0; i < 300; i++)
            {
                Tick(players);
            }

            Assert.AreEqual(StagPhase.Asleep, _brain.Phase);
            Assert.IsFalse(_brain.IsThere);
            Assert.AreEqual(0f, _brain.Share(Vector2.right, false));
            Assert.IsEmpty(_hits);
        }

        [Test]
        public void ItsFirstAttackIsARun()
        {
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            Wake(players);
            Until(() => _brain.Phase != StagPhase.Stalk, players);
            Assert.AreEqual(StagPhase.Scrape, _brain.Phase);
        }

        // ---- Running ----------------------------------------------------------------------------------------------------------

        [Test]
        public void Run_HitsWhoeverStandsInItsWay_Once()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            Wake(players);
            Until(() => _brain.Phase == StagPhase.Brake, players);
            Assert.AreEqual(1, _hits.Count(hit => hit.Blow == StagBlow.Run));
        }

        [Test]
        public void Run_ItsLineIsFixedBeforeItStarts_SoAStepAsideAtTheEndIsEnough()
        {
            Build(posts: false);
            var at = new Vector2(0f, -10f);
            Wake(Players(at));
            Until(() => _brain.Phase == StagPhase.Scrape && _brain.PhaseTime >= _config.ScrapeTime - _config.AimLock + 0.02f, () => Players(at));
            Vector2 aside = Vector2.Perpendicular(_brain.Forward);
            Until(() => _brain.Phase == StagPhase.Brake, () => Players(at += aside * (7f * Step)));
            Assert.AreEqual(0, _hits.Count(hit => hit.Blow == StagBlow.Run));
        }

        [Test]
        public void Run_IntoAPost_ItIsCaughtForLong_ThenThePostIsGone()
        {
            _brain.Begin();
            Vector2 post = Posts[2];

            // Always on the far side of that post.
            System.Func<List<BossTarget>> behind = () => Players(_court.Inside(post + (post - _brain.Position).normalized * 2.6f, 0.5f));
            Until(() => _brain.Phase == StagPhase.Snag, behind);
            Assert.IsTrue(_brain.IsOpen);
            Assert.AreEqual(1, _brain.Snags);
            Assert.AreEqual(_config.SnagFlankShare, _brain.Share(Vector2.Perpendicular(_brain.Forward), false));
            Assert.AreEqual(_config.SnagShare, _brain.Share(_brain.Forward, false));
            int caught = _events.First(one => one.Kind == StagEventKind.Snagged).Index;
            Assert.IsTrue(_court.IsStanding(caught));
            float gap = (_court.Post(caught) - _brain.Position).magnitude;
            Assert.That(gap, Is.InRange(_config.RackReach - 0.3f, _config.RackReach + 1.6f), "Its rack is in the post, not its shoulders.");
            Until(() => _brain.Phase != StagPhase.Snag, behind);
            Assert.IsFalse(_court.IsStanding(caught));
            Assert.AreEqual(1, _events.Count(one => one.Kind == StagEventKind.PostTorn));
        }

        [Test]
        public void AfterAPostHasCaughtIt_ItDoesNotRunAtSomebodyBehindTheNextOne()
        {
            _brain.Begin();
            System.Func<List<BossTarget>> behind = () =>
            {
                Vector2 post = Enumerable.Range(0, 4).Where(_court.IsStanding).Select(_court.Post).OrderBy(at => (at - new Vector2(0f, -12f)).sqrMagnitude).First();
                return Players(_court.Inside(post + (post - _brain.Position).normalized * 2.6f, 0.5f));
            };
            Until(() => _brain.Phase == StagPhase.Stalk && _brain.Snags == 1, behind);
            for (float t = 0f; t < _config.WaryTime - 1.5f; t += Step)
            {
                Tick(behind());
            }

            Assert.AreEqual(1, _brain.Snags);
        }

        [Test]
        public void NothingItDoesTakesItOutOfTheCourt([Values(1, 2, 3)] int seed)
        {
            var random = new System.Random(seed);
            var at = new Vector2[] { new Vector2(0f, -10f), new Vector2(8f, 3f) };
            var way = new Vector2[2];
            _brain.Together = true;
            _brain.Begin();
            for (int i = 0; i < 60 * 240; i++)
            {
                for (int k = 0; k < 2; k++)
                {
                    if (i % 40 == k * 20)
                    {
                        double angle = random.NextDouble() * System.Math.PI * 2.0;
                        way[k] = new Vector2((float)System.Math.Cos(angle), (float)System.Math.Sin(angle));
                    }

                    at[k] = _court.Inside(at[k] + way[k] * (7f * Step), 0.4f);
                }

                _brain.HealthLeft = Mathf.Max(0.1f, 1f - i / 6000f);
                Tick(Players(at));
                Assert.LessOrEqual(_brain.Position.magnitude, Radius - _config.EdgeKeep + 0.01f);
                for (int p = 0; p < Posts.Length; p++)
                {
                    if (_court.IsStanding(p) && _brain.Height < 0.1f)
                    {
                        Assert.Greater((_brain.Position - Posts[p]).magnitude, 1.4f, $"It stood in a post ({_brain.Phase}).");
                    }
                }
            }

            foreach (StagAttack attack in System.Enum.GetValues(typeof(StagAttack)))
            {
                Assert.Greater(_brain.Attacks(attack), 1, $"{attack}");
            }

            Assert.AreEqual(2, _brain.Peals);
        }

        [Test]
        public void ItIsHardlyEverStillOnItsGuard()
        {
            Build(posts: false);
            var at = new Vector2(0f, -10f);
            Wake(Players(at));
            float still = 0f, longest = 0f;
            for (int i = 0; i < 60 * 60; i++)
            {
                Vector2 was = _brain.Position;
                Tick(Players(at = _court.Inside(new Vector2(9f * Mathf.Sin(i * 0.01f), 9f * Mathf.Cos(i * 0.013f)), 1f)));
                still = _brain.Phase == StagPhase.Stalk && (_brain.Position - was).magnitude < 0.5f * Step ? still + Step : 0f;
                longest = Mathf.Max(longest, still);
            }

            Assert.Less(longest, 0.35f);
        }

        // ---- What a sword does --------------------------------------------------------------------------------------------------

        [Test]
        public void OnItsGuard_ItsRackTakesBlowsFromTheFront_AndItsBellsThoseFromAbove()
        {
            Wake(Players(new Vector2(0f, -10f)));
            Vector2 ahead = _brain.Forward, aside = Vector2.Perpendicular(ahead);
            Assert.AreEqual(_config.FrontShare, _brain.Share(ahead, false));
            Assert.AreEqual(_config.FlankShare, _brain.Share(aside, false));
            Assert.AreEqual(_config.ElsewhereShare, _brain.Share(-ahead, false));
            Assert.AreEqual(0f, _brain.Share(aside, true));
        }

        [Test]
        public void WhoeverPlungesAtIt_IsTossed()
        {
            var above = new BossTarget(0, new Vector3(0f, 1.5f, -10f), true);
            Wake(new List<BossTarget> { above });
            Until(() => _brain.Phase == StagPhase.Toss, () =>
            {
                Vector2 near = _brain.Position + _brain.Forward * 1.5f;
                return new List<BossTarget> { new BossTarget(0, new Vector3(near.x, 1.5f, near.y), true, plunging: true) };
            }, 3f);
            Until(() => _brain.Phase != StagPhase.Toss, () =>
            {
                Vector2 near = _brain.Position + _brain.Forward * 1.5f;
                return Players(near);
            }, 3f);
            Assert.AreEqual(1, _hits.Count(hit => hit.Blow == StagBlow.Toss));
        }

        [Test]
        public void WhoeverStaysBehindIt_IsKicked()
        {
            _brain.Begin();
            Until(() => _hits.Any(hit => hit.Blow == StagBlow.Kick), () => Players(_court.Inside(_brain.Position - _brain.Forward * 3f, 0.4f)), 30f);
            Assert.GreaterOrEqual(_brain.Kicks, 1);
        }

        [Test]
        public void ParryingItsRack_LeavesItOpen()
        {
            var near = new Vector2(0f, -3f);
            _brain.Begin();
            Until(() => _brain.Phase == StagPhase.Rake, () => Players(_court.Inside(_brain.Position + _brain.Forward * 3f, 0.4f)));
            Assert.Greater(_brain.TimeToRack(new Vector3(_brain.Position.x + _brain.Forward.x * 3f, 0f, _brain.Position.y + _brain.Forward.y * 3f)), 0f);
            _brain.Parried();
            Assert.IsTrue(_brain.IsOpen);
            Until(() => _brain.Phase != StagPhase.Reel, Players(near), _config.ReelOpen + 0.1f);
        }

        /// <summary>In the form after so many peals, against two.</summary>
        void After(int peals, System.Func<List<BossTarget>> players)
        {
            _brain.Together = true;
            _brain.GoOnFrom(_config.Stages[peals - 1]);
            _brain.Begin();
            Until(() => _brain.Peals == peals && _brain.Phase == StagPhase.Stalk, players);
        }

        List<BossTarget> Before(float far = 3f) => Players(_court.Inside(_brain.Position + _brain.Forward * far, 0.4f));

        [Test]
        public void WithTwoSwings_AParryOfTheFirstOnlyHoldsItOff_AndOneOfTheSecondOpensIt()
        {
            _brain.Together = true;
            _brain.Begin();
            Until(() => _brain.Phase == StagPhase.Rake, () => Before());
            Vector2 stands = _brain.Position + _brain.Forward * 3f;
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.Blow == StagBlow.Rake), Players(stands), 2f);
            _brain.Parried();
            Assert.AreEqual(StagPhase.Rake, _brain.Phase, "It swings on.");
            Assert.IsFalse(_brain.IsOpen);
            Assert.AreEqual(1, _brain.Stops);
            Assert.AreEqual(1, _brain.Events.Count(one => one.Kind == StagEventKind.Stopped), "Its head is seen to fly back.");
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.Blow == StagBlow.Rake), Players(stands), 2f);
            _brain.Parried();
            Assert.AreEqual(StagPhase.Reel, _brain.Phase);
            Assert.IsTrue(_brain.IsOpen);
        }

        [Test]
        public void ItSaysWhenItsRunArrives_AsABlowNoParryHolds()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            Wake(players);
            Until(() => _brain.Phase == StagPhase.Scrape && _brain.PhaseTime >= _brain.ScrapeFor - _config.AimLock + 0.02f, players);
            float said = _brain.TimeToHeavy(players[0].Position), waited = 0f;
            Assert.Greater(said, 0f);
            Assert.AreEqual(-1f, _brain.TimeToRack(players[0].Position), "No gold sign for this one.");
            Vector2 aside = (Vector2)Vector2.Perpendicular(_brain.Forward) * (_config.RunHalfWidth + 0.5f);
            Assert.AreEqual(-1f, _brain.TimeToHeavy(new Vector3(aside.x, 0f, -10f + aside.y)), "It misses whoever is out of its line.");
            Until(() => _hits.Any(hit => hit.Blow == StagBlow.Run), () => { waited += Step; return players; }, 3f);
            Assert.That(waited, Is.EqualTo(said).Within(0.06f));
        }

        [Test]
        public void NoBlowShowsBothSigns()
        {
            var at = new[] { new Vector2(-6f, -5f), new Vector2(5f, 6f) };
            After(1, () => Players(at));
            int gold = 0, heavy = 0;
            for (int i = 0; i < 60 * 90; i++)
            {
                at[0] = _court.Inside(_brain.Position + _brain.Forward * 3f, 0.4f);
                at[1] = _court.Inside(_brain.Position - _brain.Forward * (i % 1200 < 600 ? 3f : 9f), 0.4f);
                List<BossTarget> players = Players(at);
                Tick(players);
                bool parry = players.Any(player => _brain.TimeToRack(player.Position) > 0f), dodge = players.Any(player => _brain.TimeToHeavy(player.Position) > 0f);
                Assert.IsFalse(parry && dodge, $"{_brain.Phase}");
                gold += parry ? 1 : 0;
                heavy += dodge ? 1 : 0;
            }

            Assert.Greater(gold, 0);
            Assert.Greater(heavy, 0);
        }

        [Test]
        public void AfterItsFirstPeal_WhoeverIsBehindItAsItsRackStops_IsKickedAtOnce()
        {
            After(1, () => Before());
            Until(() => _brain.Phase == StagPhase.Rake && _brain.PhaseTime > 1.85f, () => Before());
            Until(() => _brain.Phase != StagPhase.Rake, () => Before(-3f), 2f);
            Assert.AreEqual(StagPhase.Kick, _brain.Phase);
        }

        [Test]
        public void NearTheEnd_ALastRunSometimesIsNotTheLast_ButNeverTwiceRunning()
        {
            Build(posts: false);
            _config.ChainChance = 1f;
            List<BossTarget> players = Players(new Vector2(-9f, -7f), new Vector2(9f, -7f));
            After(2, () => players);
            var rows = new List<int>();
            int runs = 0;
            StagPhase was = _brain.Phase;
            for (int i = 0; i < 60 * 120; i++)
            {
                Tick(players);
                runs += _brain.Events.Count(one => one.Kind == StagEventKind.Launch);
                if (_brain.Phase != was && _brain.Phase == StagPhase.Brake)
                {
                    rows.Add(runs);
                }

                runs = _brain.Phase == StagPhase.Stalk ? 0 : runs;
                was = _brain.Phase;
            }

            int usual = _config.Runs[2];
            rows.RemoveAll(row => row < usual); // those that came out of a swing
            CollectionAssert.Contains(rows, usual);
            CollectionAssert.Contains(rows, usual + 1);
            Assert.AreEqual(usual, rows[0], "The first is as it was.");
            Assert.LessOrEqual(rows.Max(), usual + 1);
            Assert.IsFalse(Enumerable.Range(1, rows.Count - 1).Any(i => rows[i] > usual && rows[i - 1] > usual));
        }

        [Test]
        public void EveryRowOfRuns_StillEndsWithTimeToStrike([Values(0, 1, 2)] int peals)
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            if (peals > 0)
            {
                After(peals, () => players);
            }
            else
            {
                _brain.Begin();
            }

            Until(() => _brain.Phase == StagPhase.Brake, players);
            float open = 0f;
            Until(() => _brain.Phase != StagPhase.Brake, () => { open += _brain.IsOpen ? Step : 0f; return players; });
            Assert.Greater(open, 0.8f);
        }

        // ---- The wood ----------------------------------------------------------------------------------------------------------

        [Test]
        public void ItsEchoSaysWhenItArrives_ButOnlyOnceItRuns()
        {
            StagWood wood = _brain.Wood;
            var at = new Vector3(0f, 0f, 2f);
            wood.Again(new Vector2(0f, -8f), Vector2.up, 14f);
            Assert.AreEqual(-1f, wood.TimeToEcho(at, out _));
            var players = new List<BossTarget> { new BossTarget(0, at, true) };
            float said = -1f, waited = 0f;
            for (float t = 0f; t < 3f; t += Step)
            {
                bool caught = wood.Tick(Step, players).Count > 0;
                waited += said > 0f ? Step : 0f;
                if (caught)
                {
                    break;
                }

                said = said > 0f ? said : wood.TimeToEcho(at, out _);
            }

            Assert.Greater(said, 0f);
            Assert.That(waited, Is.EqualTo(said).Within(0.05f));
        }

        [Test]
        public void ABoughCatchesOnlyWhoeverStandsUnderIt_WhenItLands()
        {
            StagWood wood = _brain.Wood;
            List<BossTarget> players = Players(new Vector2(3f, 3f), new Vector2(3f + _config.BoughRadius + 0.2f, 3f));
            wood.Drop(new Vector2(3f, 3f));
            for (float t = Step; t < _config.FallTime - Step; t += Step)
            {
                Assert.IsEmpty(wood.Tick(Step, players));
            }

            var caught = new List<StagHit>();
            for (int i = 0; i < 5; i++)
            {
                caught.AddRange(wood.Tick(Step, players));
            }

            Assert.AreEqual(1, caught.Count);
            Assert.AreEqual(0, caught[0].Id);
        }

        [Test]
        public void RootsReachTheEdgeOneAfterTheOther_AndTwoStepsAsideAreEnough()
        {
            StagWood wood = _brain.Wood;
            wood.Split(new Vector2(-8f, 0f), Vector2.right);
            List<BossTarget> players = Players(new Vector2(6f, 0f), new Vector2(6f, 1.6f));
            var broke = new List<float>();
            var caught = new List<StagHit>();
            for (float t = 0f; t < 3f; t += Step)
            {
                caught.AddRange(wood.Tick(Step, players));
                broke.AddRange(wood.Broken.Select(root => wood.Root(root).At.x));
            }

            CollectionAssert.IsOrdered(broke);
            Assert.Greater(broke.Last(), 11f);
            Assert.IsTrue(caught.Count > 0 && caught.All(hit => hit.Id == 0));
        }

        [Test]
        public void GoingOnInItsLastForm_ItRingsItsBellsOnlyOnceMore()
        {
            _brain.GoOnFrom(1f);
            Assert.AreEqual(0, _brain.Peals);
            _brain.GoOnFrom(_config.Stages[1]);
            Assert.AreEqual(2, _brain.Stage);
            Assert.AreEqual(1, _brain.Peals, "The one that ends the first form isn't played again.");
            _brain.Begin();
            List<BossTarget> far = Players(new Vector2(0f, -13f));
            Until(() => _brain.Phase == StagPhase.Peal, far);
            Until(() => _brain.Peals == 2, far);
        }

        [Test]
        public void InEveryWaveOfThePeal_FreeGroundIsNearEnough([Values(0, 1)] int peal)
        {
            _brain.Together = true;
            _brain.Begin();
            List<BossTarget> nobodyNear = Players(new Vector2(0f, -13f));
            _brain.HealthLeft = _config.Stages[0] - 0.01f;
            Until(() => _brain.Phase == StagPhase.Peal, nobodyNear);
            if (peal == 1)
            {
                Until(() => _brain.Peals == 1, nobodyNear);
                _brain.HealthLeft = _config.Stages[1] - 0.01f;
                Until(() => _brain.Phase == StagPhase.Peal, nobodyNear);
            }

            int waves = 0;
            while (_brain.Phase == StagPhase.Peal)
            {
                _events.Clear();
                Tick(nobodyNear);
                if (!_events.Any(one => one.Kind == StagEventKind.Rang))
                {
                    continue;
                }

                waves++;
                List<Vector2> coming = Enumerable.Range(0, StagWood.MostBoughs).Select(_brain.Wood.Bough).Where(bough => bough.Used && bough.Age < _config.FallTime).Select(bough => bough.At).ToList();
                Assert.Greater(coming.Count, 12);
                bool Free(Vector2 at) => coming.All(bough => (bough - at).magnitude > _config.BoughRadius);
                int under = 0, all = 0;
                for (float x = -13f; x <= 13f; x += 0.5f)
                {
                    for (float z = -13f; z <= 13f; z += 0.5f)
                    {
                        var from = new Vector2(x, z);
                        if (from.magnitude > Radius - 0.4f)
                        {
                            continue;
                        }

                        all++;
                        under += Free(from) ? 0 : 1;
                        // Half of what one runs while they fall.
                        bool saved = Enumerable.Range(0, 48).Any(i => Free(_court.Inside(from + new Vector2(Mathf.Sin(i * 0.262f), Mathf.Cos(i * 0.262f)) * (i < 24 ? 2.4f : 3.5f), 0.4f)));
                        Assert.IsTrue(Free(from) || saved, $"No way out from {from} in wave {waves}.");
                    }
                }

                Assert.Greater(under, all / 4, "It is hardly a threat.");
            }

            Assert.AreEqual(_config.Waves[peal], waves);
        }

        // ---- Later ----------------------------------------------------------------------------------------------------------------

        [Test]
        public void AtTwoSharesOfItsHealth_ItRings_ThePostsStandAgain_AndItsEchoRuns()
        {
            _brain.Begin();
            Vector2 post = Posts[2];
            System.Func<List<BossTarget>> behind = () => Players(_court.Inside(post + (post - _brain.Position).normalized * 2.6f, 0.5f));
            Until(() => _events.Any(one => one.Kind == StagEventKind.PostTorn), behind);
            Assert.IsFalse(Enumerable.Range(0, StagWood.MostEchoes).Any(i => _brain.Wood.Echo(i).Used), "Before the first peal there is no echo.");
            _brain.HealthLeft = 0.5f;
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            Until(() => _brain.Phase == StagPhase.Peal, players);
            Assert.IsTrue(Enumerable.Range(0, 4).All(_court.IsStanding));
            Until(() => _brain.Peals == 1, players);
            Assert.AreEqual(3, _events.Count(one => one.Kind == StagEventKind.Rang));

            Until(() => _brain.Phase == StagPhase.Run, players);
            StagWood.EchoRun echo = Echoes().Single();
            Assert.Less(echo.From.magnitude, 1f, "The first one stayed where the bells rang.");
            Until(() => !Echoes().Any(), players);
            Until(() => Echoes().Any(one => one.Hunts < 0 && !one.Rakes), players);
            echo = Echoes().First(one => one.Hunts < 0 && !one.Rakes);
            Assert.AreEqual(StagPhase.Run, _brain.Phase);
            Assert.Less(Vector2.Angle(echo.Way, _brain.Forward), 0.1f, "From then on it runs its runs again.");
            _hits.Clear();
            Vector2 onItsWay = echo.From + echo.Way * 6f;
            Until(() => echo.Age > 0f, Players(new Vector2(0f, 13f)));
            Until(() => !echo.Used, Players(onItsWay));
            Assert.AreEqual(1, _hits.Count(hit => hit.Blow == StagBlow.Echo));
        }

        /// <summary>Those that are there now.</summary>
        IEnumerable<StagWood.EchoRun> Echoes() => Enumerable.Range(0, StagWood.MostEchoes).Select(_brain.Wood.Echo).Where(echo => echo.Used);

        [Test]
        public void AgainstTwo_ItRunsMoreOftenInARow_AtOneAndThenTheOther()
        {
            Build(posts: false);
            _brain.Together = true;
            _brain.Begin();
            var at = new[] { new Vector2(-9f, -7f), new Vector2(9f, -7f) };
            _brain.HealthLeft = 0.5f;
            Until(() => _brain.Peals == 1, Players(at));
            _events.Clear();
            Until(() => _brain.Phase == StagPhase.Run, Players(at));
            int first = _brain.TargetId;
            Until(() => _brain.Phase == StagPhase.Turn, Players(at));
            Until(() => _brain.Phase == StagPhase.Run, Players(at));
            Assert.AreNotEqual(first, _brain.TargetId);
            Until(() => _brain.Phase == StagPhase.Brake, Players(at));
            Assert.AreEqual(_config.Runs[1], _events.Count(one => one.Kind == StagEventKind.Launch));
        }

        [Test]
        public void Beaten_ItKneels_AndNothingMoreFalls()
        {
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            Wake(players);
            _brain.Wood.Drop(new Vector2(0f, -10f));
            _brain.Kneel();
            for (int i = 0; i < 300; i++)
            {
                Tick(players);
            }

            Assert.AreEqual(StagPhase.Kneel, _brain.Phase);
            Assert.IsEmpty(_hits);
            _brain.Reset();
            Assert.AreEqual(StagPhase.Asleep, _brain.Phase);
        }

        // ---- A planted echo ---------------------------------------------------------------------------------------------------

        /// <summary>A sword rings there as soon as it stalks and is far enough from it.</summary>
        void Ring(Vector2 at, List<BossTarget> players)
        {
            Until(() => _brain.Phase == StagPhase.Stalk && (_brain.Position - at).magnitude > _config.BaitLeast + 0.5f, players);
            _events.Clear();
            _brain.Heard(at);
            Tick(players);
        }

        [Test]
        public void AnEchosSword_DrawsItsRun_AndNotThePlayer()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(-9f, -9f));
            var at = new Vector2(9f, -7f);
            Wake(players);
            Ring(at, players);
            Assert.AreEqual(StagPhase.Scrape, _brain.Phase, "It still scrapes: everybody sees it coming.");
            Assert.IsTrue(_brain.IsLured);
            _hits.Clear();
            Until(() => _brain.Phase == StagPhase.Run, players);
            Assert.Less(Vector2.Angle(_brain.Forward, at - _brain.Position), 4f);
            float open = 0f;
            Until(() => _brain.Phase == StagPhase.Stalk, () => { open += _brain.IsOpen ? Step : 0f; return players; });
            Assert.IsTrue(_events.Any(one => one.Kind == StagEventKind.Fooled), "It has run through it.");
            Assert.AreEqual(0, _hits.Count(hit => hit.Blow == StagBlow.Run));
            Assert.That(open, Is.InRange(1.5f, 2.5f));
            Assert.IsFalse(_brain.IsLured);
        }

        [Test]
        public void AnEchoBehindAPost_LeadsItIntoThePost_ButForLessThanAPlayerDoes()
        {
            List<BossTarget> players = Players(new Vector2(0f, -12f));
            Wake(players);
            Vector2 post = Posts[0];
            Until(() => _brain.Phase == StagPhase.Stalk && (_brain.Position - post).magnitude > 5f && Clear(post), players);
            Vector2 behind = post + (post - _brain.Position).normalized * 2.4f;
            _brain.Heard(behind);
            Until(() => _brain.Phase == StagPhase.Snag, players, 6f);
            Assert.AreEqual(1, _brain.Lures);
            Assert.AreEqual(_config.BaitSnag, _brain.OpenFor);
            Assert.Less(_config.BaitSnag, _config.SnagOpen);
            float held = 0f;
            Until(() => _brain.Phase != StagPhase.Snag, () => { held += Step; return players; });
            Assert.That(held, Is.EqualTo(_config.BaitSnag).Within(0.05f));
            Assert.AreEqual(1, _events.Count(one => one.Kind == StagEventKind.PostTorn), "That costs the court a post, like any other.");
        }

        /// <summary>No other post is on the way there.</summary>
        bool Clear(Vector2 post) => Posts.Where(other => other != post).All(other =>
        {
            Vector2 way = post - _brain.Position, to = other - _brain.Position;
            float along = Vector2.Dot(to, way.normalized);
            return along < 0f || along > way.magnitude || (to - way.normalized * along).magnitude > 3f;
        });

        [Test]
        public void OnceFooled_ItListensToNoEchoForAWhile()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(-9f, -9f));
            Wake(players);
            Ring(new Vector2(9f, -7f), players);
            Assert.AreEqual(1, _brain.Lures);
            float since = 0f;
            Until(() => _brain.Lures == 2, () =>
            {
                since += Step;
                _brain.Heard(_brain.Position.y > 0f ? new Vector2(9f, -7f) : new Vector2(9f, 7f));
                return players;
            });
            Assert.That(since, Is.GreaterThanOrEqualTo(_config.BaitRest - 0.1f));
        }

        [Test]
        public void AnEchosSwordCloseBy_IsLostInItsOwnBells()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            Wake(players);
            _brain.Heard(_brain.Position + _brain.Forward * 2f);
            Tick(players);
            Assert.AreEqual(0, _brain.Lures);
        }

        // ---- Several attacks in a row (N351) ----------------------------------------------------------------------------------

        /// <summary>Always so many, whatever the dice say.</summary>
        void InRows(int of)
        {
            var chances = new float[of];
            chances[of - 1] = 1f;
            _brain.Chain.Set(chances, 0.2f, 0.2f);
        }

        /// <summary>What it did between one opening and the next, each run and each leap by itself. None of it may come sooner than it always does.</summary>
        List<List<string>> Rows(float seconds, System.Func<List<BossTarget>> players)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            StagPhase was = _brain.Phase;
            float since = 0f;
            bool open = _brain.IsOpen;
            for (float t = 0f; t < seconds; t += Step)
            {
                int before = _hits.Count;
                Tick(players());
                since += Step;
                foreach (StagEvent one in _brain.Events)
                {
                    switch (one.Kind)
                    {
                        case StagEventKind.Launch:
                            Assert.That(since, Is.GreaterThan((was == StagPhase.Scrape ? _brain.ScrapeFor : _config.TurnTimeLate) - 0.02f), $"{was}");
                            row.Add("Run");
                            break;
                        case StagEventKind.Leapt:
                            Assert.That(since, Is.GreaterThan(StagBrain.LeapUp - 0.02f));
                            row.Add("Leap");
                            break;
                        case StagEventKind.Hoof when one.Index == 2:
                            Assert.That(since, Is.GreaterThan(StagBrain.SlamAt - 0.02f));
                            break;
                        case StagEventKind.Hoof when one.Index == 1:
                            Assert.That(since, Is.GreaterThan(20 / 30f - 0.02f));
                            break;
                    }
                }

                foreach (StagHit hit in _hits.Skip(before).Where(hit => hit.Blow == StagBlow.Rake || hit.Blow == StagBlow.Kick))
                {
                    Assert.That(since, Is.GreaterThan((hit.Blow == StagBlow.Rake ? 18 / 30f : 16 / 30f) - 0.02f), $"{hit.Blow}");
                }

                if (_brain.Phase != was)
                {
                    // What takes the place of its second swing is not an attack of its own.
                    bool dug = was == StagPhase.Rake && _brain.Phase == StagPhase.Snare;
                    was = _brain.Phase;
                    since = 0f;
                    if (was == StagPhase.Rake || was == StagPhase.Slam || was == StagPhase.Stomp || was == StagPhase.Snare && !dug)
                    {
                        row.Add(_brain.Attack.ToString());
                    }
                    else if (was == StagPhase.Kick || was == StagPhase.Toss)
                    {
                        row.Add(was.ToString());
                    }
                }

                if (_brain.IsOpen && !open)
                {
                    rows.Add(row);
                    row = new List<string>();
                }

                open = _brain.IsOpen;
            }

            return rows;
        }

        static string Told(IEnumerable<List<string>> rows) => string.Join(" | ", rows.Select(row => string.Join(" ", row)));

        /// <summary>Somebody who goes about the whole court.</summary>
        System.Func<List<BossTarget>> Wanderer()
        {
            int i = 0;
            return () =>
            {
                i++;
                return Players(_court.Inside(new Vector2(9f * Mathf.Sin(i * 0.01f), 9f * Mathf.Cos(i * 0.013f)), 1f));
            };
        }

        [Test]
        public void InRowsOfThree_ItAttacksThreeTimes_BeforeItStandsOpen()
        {
            Build(posts: false);
            InRows(of: 3);
            _brain.Begin();
            List<List<string>> rows = Rows(90f, () => Before());
            Assert.Greater(rows.Count, 5);
            Assert.IsTrue(rows.All(row => row.Count == 3), Told(rows));
            Assert.IsTrue(rows.All(row => row[0] != row[1] && row[1] != row[2]), "Something else fits every time. " + Told(rows));
        }

        [Test]
        public void AfterARow_ItIsOpenForLonger_AndNotBefore()
        {
            Build(posts: false);
            InRows(of: 3);
            _brain.Begin();
            Until(() => _brain.IsOpen, () => Before());
            Assert.AreEqual(StagPhase.Pant, _brain.Phase, "Neither its rack nor its hooves leave an opening of their own.");
            Assert.That(_brain.OpenFor, Is.EqualTo(_config.BrakeOpen * 1.4f).Within(0.001f));
            float held = _brain.PhaseTime;
            Until(() => _brain.Phase != StagPhase.Pant, () => { held += Step; return Before(); });
            Assert.That(held, Is.EqualTo(_brain.OpenFor).Within(0.05f));
            Assert.AreEqual(StagPhase.Stalk, _brain.Phase);
            Assert.IsFalse(_brain.Chain.GoesOn);
        }

        [Test]
        public void InARow_NothingComesAThirdTime()
        {
            Build(posts: false);
            InRows(of: 5);
            _brain.Begin();
            List<List<string>> rows = Rows(150f, Wanderer());
            Assert.AreEqual(5, rows.Max(row => row.Count), Told(rows));
            foreach (List<string> row in rows)
            {
                Assert.IsFalse(Enumerable.Range(2, Mathf.Max(0, row.Count - 2)).Any(i => row[i] == row[i - 1] && row[i] == row[i - 2]), Told(rows));
            }
        }

        [Test]
        public void NearTheEnd_ItsOwnRunsAndLeapsCountInTheRow_AndItNeverGetsLongerThanFive()
        {
            Build(posts: false);
            _config.ChainChance = 1f;
            List<BossTarget> players = Players(new Vector2(-9f, -7f), new Vector2(9f, -7f));
            After(2, () => players);
            InRows(of: 5);
            List<List<string>> rows = Rows(150f, () => players);
            Assert.AreEqual(5, rows.Max(row => row.Count), Told(rows));
            Assert.IsTrue(rows.Any(row => row.Count(what => what == "Run") >= _config.Runs[2]), Told(rows));
        }

        [Test]
        public void AParryThatOpensIt_EndsTheRow_AndItReelsAsLongAsEver()
        {
            InRows(of: 5);
            _brain.Begin();
            Until(() => _brain.Phase == StagPhase.Rake, () => Before());
            Assert.IsTrue(_brain.Chain.GoesOn);
            _brain.Parried();
            Assert.IsTrue(_brain.IsOpen);
            Assert.IsFalse(_brain.Chain.GoesOn);
            float held = 0f;
            Until(() => _brain.Phase != StagPhase.Reel, () => { held += Step; return Before(); });
            Assert.That(held, Is.EqualTo(_config.ReelOpen).Within(0.05f));
            Assert.AreEqual(StagPhase.Stalk, _brain.Phase);
        }

        [Test]
        public void APostInItsWay_EndsTheRow_AndHoldsItAsLongAsEver()
        {
            InRows(of: 5);
            _brain.Begin();
            Vector2 post = Posts[2];
            System.Func<List<BossTarget>> behind = () => Players(_court.Inside(post + (post - _brain.Position).normalized * 2.6f, 0.5f));
            Until(() => _brain.Phase == StagPhase.Snag, behind);
            Assert.IsFalse(_brain.Chain.GoesOn);
            Assert.AreEqual(_config.SnagOpen, _brain.OpenFor);
            Until(() => _brain.Phase != StagPhase.Snag, behind);
            Assert.AreEqual(StagPhase.Stalk, _brain.Phase);
        }

        [Test]
        public void ANewPart_EndsTheRow_AndItStillStandsOpenFirst()
        {
            Build(posts: false);
            InRows(of: 5);
            _brain.Begin();
            Until(() => _brain.Phase == StagPhase.Shift, () => Before());
            Assert.IsFalse(_brain.IsOpen);
            _brain.HealthLeft = _config.Stages[0] - 0.01f;
            Until(() => _brain.IsOpen, () => Before(), 1f);
            Assert.IsFalse(_brain.Chain.GoesOn);
            Until(() => _brain.Phase != StagPhase.Pant, () => Before());
            Assert.AreEqual(StagPhase.Gather, _brain.Phase, "Its bells are next.");
        }

        [Test]
        public void AnEchosSword_EndsTheRow()
        {
            Build(posts: false);
            InRows(of: 5);
            List<BossTarget> players = Players(new Vector2(-9f, -9f));
            Wake(players);
            Until(() => _brain.Phase == StagPhase.Shift, players);
            Vector2 stands = _brain.Position.normalized;
            players = Players(Vector2.Perpendicular(stands) * 10f);
            _brain.Heard(stands * -8f);
            Until(() => _brain.IsLured, players, 1f);
            Assert.IsFalse(_brain.Chain.GoesOn);
            Until(() => _brain.Phase == StagPhase.Brake, players, 5f);
            Assert.AreEqual(_config.BaitOpen, _brain.OpenFor);
        }

        [Test]
        public void WithoutRows_EveryAttackStandsAlone()
        {
            Build(posts: false);
            _brain.Begin();
            System.Func<List<BossTarget>> players = Wanderer();
            for (float t = 0f; t < 90f; t += Step)
            {
                Tick(players());
                Assert.IsFalse(_brain.Phase == StagPhase.Shift || _brain.Phase == StagPhase.Pant || _brain.Chain.GoesOn, $"{_brain.Phase}");
            }

            Assert.AreEqual(_config.BrakeOpen, _brain.OpenFor);
        }
    }
}
