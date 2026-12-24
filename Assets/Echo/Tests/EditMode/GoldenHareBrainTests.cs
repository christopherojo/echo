using System.Collections.Generic;
using Echo.Menus;
using Echo.World;
using NUnit.Framework;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class GoldenHareBrainTests
    {
        GoldenHareConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GoldenHareConfig>();
            GoldenHareTracker.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            GoldenHareTracker.Reset();
        }

        [Test]
        public void StaysIdle_OutsideSightRadius()
        {
            var brain = new GoldenHareBrain(_config, Vector3.zero);
            var players = new[] { new Vector3(_config.SightRadius + 1.5f, 0f, 0f) };

            brain.Tick(0.05f, Vector3.zero, players, out Vector3 velocity);

            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Idle));
            Assert.That(velocity, Is.EqualTo(Vector3.zero));
            Assert.That(brain.CaughtByPlayerIndex, Is.EqualTo(-1));
        }

        [Test]
        public void FleesAway_FromSinglePlayer_WithinSightRadius()
        {
            var brain = new GoldenHareBrain(_config, Vector3.zero);
            var players = new[] { new Vector3(-4f, 0f, 0f) };

            brain.Tick(0.05f, Vector3.zero, players, out Vector3 velocity);

            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Fleeing));
            Assert.That(velocity.x, Is.GreaterThan(0f), "Flees east away from a player to the west.");
            Assert.That(velocity.magnitude, Is.EqualTo(_config.FleeSpeed).Within(0.05f));
            Assert.That(brain.IsCornered, Is.False);
            Assert.That(brain.HopOffset, Is.GreaterThan(0f));
        }

        [Test]
        public void CurvesWithinRoamRadius_AndSoloPlayerChasingCanCatch_CreditsPlayerZero()
        {
            var brain = new GoldenHareBrain(_config, Vector3.zero);
            Vector3 harePos = Vector3.zero;
            Vector3 playerPos = new Vector3(-5f, 0f, 0f);
            const float playerSpeed = 7f;
            const float dt = 1f / 60f;
            float maxDistFromHome = 0f;

            for (int step = 0; step < 600 && brain.State != GoldenHareState.Caught; step++)
            {
                brain.Tick(dt, harePos, new[] { playerPos }, out Vector3 hareVel);
                harePos += hareVel * dt;
                maxDistFromHome = Mathf.Max(maxDistFromHome, new Vector2(harePos.x, harePos.z).magnitude);

                Vector3 toHare = harePos - playerPos;
                toHare.y = 0f;
                if (toHare.sqrMagnitude > 1e-4f)
                {
                    playerPos += toHare.normalized * (playerSpeed * dt);
                }
            }

            Assert.That(maxDistFromHome, Is.LessThanOrEqualTo(_config.RoamRadius + 0.35f),
                "Hare stays bounded within RoamRadius by curving along its tether.");
            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Caught), "A solo player chasing can close and catch it.");
            Assert.That(brain.CaughtByPlayerIndex, Is.EqualTo(0));
        }

        [Test]
        public void TwoOpposingPlayers_CornerAndSlowHare_CreditsCatchingPlayer()
        {
            var brain = new GoldenHareBrain(_config, Vector3.zero);
            Vector3 harePos = Vector3.zero;
            Vector3 p1 = new Vector3(-4f, 0f, 0f);
            Vector3 p2 = new Vector3(4f, 0f, 0f);

            brain.Tick(0.05f, harePos, new[] { p1, p2 }, out Vector3 pinnedVelocity);

            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Fleeing));
            Assert.That(brain.IsCornered, Is.True, "Opposing players pinch/corner the hare.");
            Assert.That(pinnedVelocity.magnitude, Is.LessThanOrEqualTo(_config.FleeSpeed * _config.CornerSpeedFactor + 0.01f),
                "Cornered hare slows by at least CornerSpeedFactor.");

            // Player 2 closes in from the east while Player 1 holds the west side.
            const float dt = 1f / 60f;
            for (int step = 0; step < 300 && brain.State != GoldenHareState.Caught; step++)
            {
                brain.Tick(dt, harePos, new[] { p1, p2 }, out Vector3 vel);
                harePos += vel * dt;

                Vector3 p2ToHare = harePos - p2;
                p2ToHare.y = 0f;
                if (p2ToHare.sqrMagnitude > 1e-4f)
                {
                    p2 += p2ToHare.normalized * (7f * dt);
                }
            }

            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Caught));
            Assert.That(brain.CaughtByPlayerIndex, Is.EqualTo(1), "Player 2 closed in and earned the point.");
        }

        [Test]
        public void ReturnsToIdle_WhenAllPlayersLeaveCalmRadius()
        {
            var brain = new GoldenHareBrain(_config, Vector3.zero);
            brain.Tick(0.05f, Vector3.zero, new[] { new Vector3(-3f, 0f, 0f) }, out _);
            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Fleeing));

            // Still fleeing between SightRadius and CalmRadius (hysteresis).
            brain.Tick(0.05f, Vector3.zero, new[] { new Vector3(-(_config.SightRadius + 1f), 0f, 0f) }, out Vector3 midVel);
            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Fleeing));
            Assert.That(midVel.sqrMagnitude, Is.GreaterThan(0f));

            // Calms down beyond CalmRadius.
            brain.Tick(0.05f, Vector3.zero, new[] { new Vector3(-(_config.CalmRadius + 1f), 0f, 0f) }, out Vector3 calmVel);
            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Idle));
            Assert.That(calmVel, Is.EqualTo(Vector3.zero));
            Assert.That(brain.HopOffset, Is.EqualTo(0f));
        }

        [Test]
        public void ExplicitPlayerIndices_CreditsLivingPlayerTwo_WhenPlayerOneIsAbsent()
        {
            var brain = new GoldenHareBrain(_config, Vector3.zero);
            var positions = new[] { new Vector3(0.4f, 0f, 0f) };
            var indices = new[] { 1 };

            brain.Tick(0.05f, Vector3.zero, positions, indices, out _);

            Assert.That(brain.State, Is.EqualTo(GoldenHareState.Caught));
            Assert.That(brain.CaughtByPlayerIndex, Is.EqualTo(1));
        }

        [Test]
        public void CatchBy_CreditsOnceOnly()
        {
            var brain = new GoldenHareBrain(_config, Vector3.zero);

            Assert.That(brain.CatchBy(1), Is.True);
            Assert.That(brain.CatchBy(0), Is.False);
            Assert.That(brain.CaughtByPlayerIndex, Is.EqualTo(1));
        }

        [Test]
        public void Tracker_TracksPerPlayerCounts_RaisesEvent_AndResetsCleanly()
        {
            int eventPlayer = -1;
            int eventCount = 0;
            void OnCaught(int playerIndex, GoldenHare _)
            {
                eventPlayer = playerIndex;
                eventCount++;
            }

            GoldenHareTracker.Caught += OnCaught;
            try
            {
                GoldenHareTracker.RecordCatch(0, null);
                GoldenHareTracker.RecordCatch(1, null);
                GoldenHareTracker.RecordCatch(1, null);

                Assert.That(GoldenHareTracker.CountFor(0), Is.EqualTo(1));
                Assert.That(GoldenHareTracker.CountFor(1), Is.EqualTo(2));
                Assert.That(GoldenHareTracker.TotalCaught, Is.EqualTo(3));
                Assert.That(eventCount, Is.EqualTo(3));
                Assert.That(eventPlayer, Is.EqualTo(1));

                GoldenHareTracker.Reset();
                Assert.That(GoldenHareTracker.CountFor(0), Is.EqualTo(0));
                Assert.That(GoldenHareTracker.CountFor(1), Is.EqualTo(0));
                Assert.That(GoldenHareTracker.TotalCaught, Is.EqualTo(0));
                Assert.That(GoldenHareTracker.TotalInStage, Is.EqualTo(0));
            }
            finally
            {
                GoldenHareTracker.Caught -= OnCaught;
            }
        }

        [Test]
        public void StageCatalog_AwakeningHasThreeSpots_WellClearOfPlayerSpawn()
        {
            IReadOnlyList<Vector3> spots = GoldenHareStageCatalog.SpotsFor(SceneNames.Awakening);
            Vector3 awakeningSpawn = new Vector3(-3f, 0f, -2f);

            Assert.That(spots.Count, Is.EqualTo(3));
            for (int i = 0; i < spots.Count; i++)
            {
                float dist = Vector3.Distance(new Vector3(spots[i].x, 0f, spots[i].z), awakeningSpawn);
                Assert.That(dist, Is.GreaterThan(_config.SightRadius),
                    $"Awakening golden hare {i + 1} at {spots[i]} must start outside SightRadius from spawn.");
            }
        }
    }
}
