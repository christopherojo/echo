using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>What the Belfry Stag's own echoes do, and what those of the players do to it (N408, N426, N427).</summary>
    public partial class StagBrainTests
    {
        // ---- Its own ------------------------------------------------------------------------------------------------------------

        [Test]
        public void OutOfThePeal_ItsEchoStays_AndBothRun_OneShortlyAfterTheOther()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(-9f, -7f), new Vector2(9f, -7f));
            _brain.Together = true;
            _brain.Begin();
            _brain.HealthLeft = 0.5f;
            Until(() => _brain.Peals == 1, players);
            StagWood.EchoRun echo = Echoes().Single();
            Assert.IsTrue(echo.Waits);
            Assert.Less(echo.From.magnitude, 1f);
            Assert.AreEqual(1, _events.Count(one => one.Kind == StagEventKind.Parted));
            Until(() => _brain.Pairs == 1, players);
            Assert.Greater(echo.Shown, 0.6f, "It is seen long before it runs.");
            Assert.AreNotEqual(_brain.TargetId, echo.Hunts, "Each has somebody else.");
            _hits.Clear();
            float now = 0f, ran = -1f, followed = -1f;
            Until(() => ran >= 0f && followed >= 0f, () =>
            {
                ran = ran < 0f && _hits.Any(hit => hit.Blow == StagBlow.Run) ? now : ran;
                followed = followed < 0f && _hits.Any(hit => hit.Blow == StagBlow.Echo) ? now : followed;
                now += Step;
                return players;
            }, 4f);
            Assert.That(followed - ran, Is.InRange(0.45f, 1.3f));
        }

        [Test]
        public void LaterTheyRunTogetherAgain_AndThereAreNeverMoreThanTwoEchoes()
        {
            Build(posts: false);
            var at = new[] { new Vector2(-9f, -7f), new Vector2(9f, -7f) };
            After(1, () => Players(at));
            for (int i = 0; i < 60 * 120; i++)
            {
                float turn = i * Step * 0.5f;
                at[0] = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * 10f;
                at[1] = new Vector2(Mathf.Sin(-turn * 0.7f), Mathf.Cos(-turn * 0.7f)) * 9f;
                Tick(Players(at));
                Assert.LessOrEqual(Echoes().Count(), 2);
            }

            Assert.GreaterOrEqual(_brain.Pairs, 2);
        }

        [Test]
        public void ARakeNobodyParried_IsSwungOnceMore_AndAParryBreaksThatEcho()
        {
            _config.HoldChance = _config.DigChance = 0f;
            After(1, () => Before());
            Until(() => Echoes().Any(one => one.Rakes), () => Before());
            StagWood.EchoRun echo = Echoes().First(one => one.Rakes);
            List<BossTarget> stands = Players(_court.Inside(echo.From + echo.Way * 3f, 0.4f));
            float said = _brain.Wood.TimeToEchoRack(stands[0].Position, out int which);
            Assert.AreSame(echo, _brain.Wood.Echo(which));
            Assert.Greater(said, 0.6f, "It draws its rack back again first.");
            _hits.Clear();
            Until(() => _hits.Any(hit => hit.Blow == StagBlow.EchoRake), stands, 4f);
            Assert.AreEqual(which, _hits.First(hit => hit.Blow == StagBlow.EchoRake).Echo);
            _brain.Wood.Break(which);
            Assert.IsFalse(echo.Used);
            Assert.IsTrue(echo.Broken, "It goes to pieces and doesn't just fade.");
        }

        [Test]
        public void AnEchoThatIsBroken_StrikesNobody()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, 2f));
            _brain.Wood.Again(new Vector2(0f, -8f), Vector2.up, 14f);
            _brain.Wood.Break(0);
            for (float t = 0f; t < 3f; t += Step)
            {
                Tick(players);
            }

            Assert.IsEmpty(_hits);
        }

        [Test]
        public void ItsEchoHoldsOn_RatherThanStrikeSomebodyInTheSameMoment()
        {
            Build(posts: false);
            var at = new Vector2(0f, -10f);
            List<BossTarget> players = Players(at);
            Wake(players);
            Until(() => _brain.Phase == StagPhase.Scrape && _brain.PhaseTime > 0.5f && _brain.TimeToHeavy(players[0].Position) > 0f, players);

            // From aside, so that both would be there at once.
            float own = _brain.TimeToHeavy(players[0].Position);
            float far = (own + 0.1f - _config.EchoDelay) * _config.RunSpeed + _config.RunReach;
            Vector2 way = Vector2.Perpendicular(_brain.Forward);
            _brain.Wood.Again(at - way * Mathf.Max(3f, far), way, 14f);
            Assert.That(_brain.Wood.TimeUntil(Echoes().Single(), players[0].Position), Is.EqualTo(own).Within(_config.EchoApart - 0.05f));
            _hits.Clear();
            float now = 0f, ran = -1f, followed = -1f;
            Until(() => ran >= 0f && followed >= 0f, () =>
            {
                ran = ran < 0f && _hits.Any(hit => hit.Blow == StagBlow.Run) ? now : ran;
                followed = followed < 0f && _hits.Any(hit => hit.Blow == StagBlow.Echo) ? now : followed;
                now += Step;
                return players;
            }, 6f);
            Assert.Greater(Mathf.Abs(followed - ran), _config.EchoApart - 0.06f);
        }

        // ---- Those of the players -----------------------------------------------------------------------------------------------

        [Test]
        public void AnEcho_GetsPastItsRack_AndMeetsItWhereNoSwordDoes()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            Wake(players);
            Assert.AreEqual(_config.EchoShare, _brain.Share(_brain.Forward, false, echo: true));
            Until(() => _brain.Phase == StagPhase.Run, players);
            Assert.AreEqual(_config.EchoMeetsShare, _brain.Share(_brain.Forward, false, echo: true));
            Until(() => _brain.IsLeaping && !_brain.IsThere, players, 90f);
            Assert.AreEqual(0f, _brain.Share(_brain.Forward, false));
            Assert.AreEqual(_config.EchoMeetsShare, _brain.Share(_brain.Forward, false, echo: true));
        }

        [Test]
        public void Strain_OpensIt_WhateverItDoesOnItsFeet([Values(StagPhase.Stalk, StagPhase.Scrape, StagPhase.Rake, StagPhase.Slam, StagPhase.Stomp)] StagPhase phase)
        {
            Build(posts: false);
            InRows(of: 3);
            _brain.Begin();
            Until(() => _brain.Phase == phase, Wanderer(), 120f);
            Assert.IsTrue(_brain.CanYield);
            Assert.IsTrue(_brain.Yield());
            Assert.AreEqual(StagPhase.Reel, _brain.Phase);
            Assert.IsTrue(_brain.IsOpen);
            Assert.IsFalse(_brain.Chain.GoesOn);
            Assert.AreEqual(1f, _brain.Share(_brain.Forward, false));
        }

        [Test]
        public void Strain_HasToWait([Values(StagPhase.Asleep, StagPhase.Rise, StagPhase.Run, StagPhase.Leap, StagPhase.Gather, StagPhase.Peal, StagPhase.Reel, StagPhase.Kneel)] StagPhase phase)
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            if (phase != StagPhase.Asleep)
            {
                _brain.Begin();
            }

            if (phase == StagPhase.Reel || phase == StagPhase.Kneel)
            {
                Until(() => _brain.Phase == StagPhase.Stalk, players);
                if (phase == StagPhase.Reel)
                {
                    Assert.IsTrue(_brain.Yield());
                }
                else
                {
                    _brain.Kneel();
                }
            }

            if (phase == StagPhase.Gather || phase == StagPhase.Peal)
            {
                _brain.HealthLeft = 0.5f;
            }

            Until(() => _brain.Phase == phase, players, 90f);
            Assert.IsFalse(_brain.CanYield);
            Assert.IsFalse(_brain.Yield());
            Assert.AreEqual(phase, _brain.Phase);
        }

        [Test]
        public void Strain_DoesNotStandInTheWayOfItsBells()
        {
            Build(posts: false);
            Wake(Players(new Vector2(0f, -10f)));
            _brain.HealthLeft = _config.Stages[0];
            Assert.IsFalse(_brain.Yield(), "Its next part is due, that comes first.");
        }

        // ---- How much an opening costs it ---------------------------------------------------------------------------------------

        [Test]
        public void OneOpening_CostsItOnlySoMuch_ThenItTearsItselfLoose()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, -10f));
            Wake(players);
            Assert.IsTrue(_brain.Yield());
            Assert.AreEqual(0.2f, _brain.Bears(0.2f), 0.0001f);
            _brain.HealthLeft = 0.8f;
            Assert.IsTrue(_brain.IsOpen);
            Assert.AreEqual(_config.OpenMost - 0.2f, _brain.Bears(0.5f), 0.0001f);
            Assert.IsTrue(_brain.IsTearingLoose);
            Assert.IsFalse(_brain.IsOpen);
            float held = 0f;
            Until(() => _brain.Phase != StagPhase.Reel, () => { held += Step; return players; });
            Assert.That(held, Is.EqualTo(_config.ReelOpen / _config.LooseSpeed).Within(0.05f));
            Assert.IsFalse(_brain.IsTearingLoose);
        }

        [Test]
        public void NoBlow_SkipsAPartOfTheFight()
        {
            Build(posts: false);
            List<BossTarget> players = Players(new Vector2(0f, -12f));
            Wake(players);
            Assert.AreEqual(1f - _config.Stages[0], _brain.Bears(0.9f), 0.0001f);
            _brain.HealthLeft = _config.Stages[0];
            Assert.AreEqual(1, _brain.Stage);
            Assert.AreEqual(0f, _brain.Bears(0.9f), 0.0001f, "Its bells come first.");
            Until(() => _brain.Phase == StagPhase.Peal, players);
            Assert.AreEqual(_config.Stages[0] - _config.Stages[1], _brain.Bears(0.9f), 0.0001f);
            _brain.HealthLeft = _config.Stages[1];
            Until(() => _brain.Peals == 1, players);
            Until(() => _brain.Phase == StagPhase.Peal, players);
            Assert.AreEqual(_config.Stages[1], _brain.Bears(0.9f), 0.0001f, "In its last part there is nothing left to stop it.");
        }
    }
}
