using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The three stages kept by a guard who has a clasp of the crown, as links of the journey: how the party comes in, that the way
    /// on is shut until the guard is beaten and the clasp is taken, how it is shown and where it leads. The fights have tests of
    /// their own.
    /// </summary>
    public sealed class GuardStagesPlayTests : PartyHands
    {
        const string Drum = SceneNames.MusterGround, Span = SceneNames.LastSpan, Ferry = SceneNames.FenFerry;

        /// <summary>The middle of the way out, a step above it.</summary>
        static Vector3 WayOut(string stage) => stage == Drum ? new Vector3(0.4f, 3f, 28f) : stage == Span ? new Vector3(0f, 13f, 142f) : new Vector3(25f, 3f, 0f);

        static Vector3 Ground(Vector3 above)
        {
            Assert.That(Physics.Raycast(above, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore), Is.True, $"Ground under {above}");
            return hit.point;
        }

        /// <summary>All of them side by side round a place on the ground.</summary>
        void PutAll(Vector3 above)
        {
            for (int i = 0; i < Party.Players.Count; i++)
            {
                Put(Player(i), Ground(above + new Vector3((i % 2 - 0.5f) * 1.4f, 0f, (i / 2 - 0.5f) * 1.4f)));
            }
        }

        static CrownPull Light() => Object.FindAnyObjectByType<CrownPull>();

        [UnityTest, Timeout(120000)]
        public IEnumerator TheyComeIn_OnGoodGround_AndTheFightWaits([Values(Drum, Span, Ferry)] string stage, [Values(1, 2, 3, 4)] int players)
        {
            yield return LoadFor(stage, players);
            yield return AllFor(1f);
            foreach (PlayerController player in Party.Players)
            {
                Assert.That(player.IsGrounded && !player.IsDead, Is.True, State(player));
            }

            Assert.That(Object.FindAnyObjectByType<BossGround>().State, Is.EqualTo(CourtState.Waiting), "The fight waits for them.");
            var exit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(exit.IsOpen, Is.False);
            Assert.That(exit.NextScene, Is.EqualTo(stage == Drum ? SceneNames.BuriedPass : stage == Span ? SceneNames.Fenlight : SceneNames.LostValley));
            if (stage != Span)
            {
                // Down the gorge there are three, and the way to them has tests of its own.
                Assert.That(Object.FindAnyObjectByType<Checkpoint>().IsReached, Is.True, "The fire before the fight burns.");
                Assert.That(Party.CheckpointOrder, Is.EqualTo(1));
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator BeforeTheGuardIsBeaten_TheWayOutLeadsNowhere([Values(Drum, Span)] string stage)
        {
            yield return LoadFor(stage, 1);
            yield return AllFor(0.3f);
            PutAll(WayOut(stage));
            yield return AllFor(2f);
            Assert.That(Object.FindAnyObjectByType<StageExit>().Gate.Contains(One.transform.position), Is.True, State(One));
            Assert.That(StageTravel.IsTravelling, Is.False, "Not even for somebody who gets behind the guard.");
            Assert.That(Light(), Is.Null);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Beaten_TheLightFliesOnce_AndTheyGoOn([Values(Drum, Span, Ferry)] string stage, [Values(1, 4)] int players)
        {
            yield return LoadFor(stage, players);
            yield return AllFor(0.3f);
            var exit = Object.FindAnyObjectByType<StageExit>();
            string next = exit.NextScene;
            Object.FindAnyObjectByType<BossGround>().SetDone(2);
            yield return AllUntil(() => Light() != null, 4f, "The light shows them the way.");
            Assert.That(exit.IsOpen, Is.True);
            yield return AllUntil(() => Light() == null, 12f, "It goes out.");
            yield return AllFor(1.5f);
            Assert.That(Light(), Is.Null, "Once.");
            Assert.That(Object.FindAnyObjectByType<OnwardLight>().HasFlown, Is.True);

            PutAll(WayOut(stage));
            yield return AllUntil(() => StageTravel.IsTravelling, 3f, "The way out leads on.");
            yield return OnTheWay.GoOn(() => SceneManager.GetActiveScene().name == next && !StageTravel.IsTravelling, 90f, $"On to {next}", Devices.ToArray());
            Assert.That(Object.FindAnyObjectByType<PlayerJoinManager>().Players.Count, Is.EqualTo(players), "All of them.");
        }

        /// <summary>Somebody left the game after the guard had fallen and before anybody had the clasp: after Continue it lies there.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator BeatenBefore_TheClaspLiesThere_AndTheWayOpensWhenItIsTaken([Values(Drum, Span, Ferry)] string stage, [Values(1, 2)] int players)
        {
            CrownProgressOverlay.ResetProgress();
            yield return LoadFor(stage, players);
            yield return AllFor(0.3f);
            var exit = Object.FindAnyObjectByType<StageExit>();
            var ground = Object.FindAnyObjectByType<BossGround>();
            ground.SetDone(1);
            yield return AllFor(2f);
            Assert.That(ground.Done, Is.EqualTo(1));
            Assert.That(exit.IsOpen, Is.False, "Not without it.");
            Assert.That(Light(), Is.Null);
            var clasp = Object.FindAnyObjectByType<BossCrownDrop>();
            Assert.That(clasp != null && clasp.IsShown, Is.True, "It hangs there.");
            Vector3 at = clasp.transform.position;
            Assert.That(Vector3.Distance(Ground(at + Vector3.up), at), Is.LessThan(0.25f), $"On open ground, at {at}");
            if (ground is FerryArena ferry)
            {
                Assert.That(ferry.Warden.Travelled, Is.EqualTo(ferry.Warden.Crossing), "It is across,");
                Assert.That(ferry.HasLanded, Is.False, "but the ramp stays up as well.");
            }

            Put(One, at);
            yield return AllUntil(() => clasp.IsCollected, 3f, "They take it.");
            CrownProgressOverlay crown = CrownProgressOverlay.Current;
            Assert.That(crown.DisplayedShardNumber, Is.EqualTo(stage == Drum ? 10 : stage == Span ? 11 : 12));
            Assert.That(crown.NextPart, Is.EqualTo(stage == Drum ? 5 : stage == Span ? 7 : 8), "The next land's piece.");
            yield return AllUntil(() =>
            {
                Assert.That(Light() == null || !CrownProgressOverlay.IsShowing, Is.True, "It doesn't fly under the crown.");
                return !CrownProgressOverlay.IsShowing;
            }, 8f, "The crown shows it, and goes.");
            Assert.That(ground.Done, Is.EqualTo(2));
            Assert.That(exit.IsOpen, Is.True);
            yield return AllUntil(() => Light() != null, 4f, "The light shows them the way.");
            Assert.That(Object.FindObjectsByType<CrownPull>(FindObjectsSortMode.None).Length, Is.EqualTo(1), "One, not two.");
        }

        /// <summary>Beside the ferry's ramp there is only the marsh.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator BesideTheRampAndTheLanding_NobodyFallsOff([Values(-1f, 1f)] float side)
        {
            yield return LoadFor(Ferry, 1);
            yield return AllFor(0.3f);
            Object.FindAnyObjectByType<StageExit>().enabled = false;
            Object.FindAnyObjectByType<BossGround>().SetDone(2);
            yield return AllFor(0.3f);
            foreach (float x in new[] { 15f, 16.5f, 18.5f, 20f, 23f, 27f })
            {
                yield return Push(new Vector3(x, 3f, 0f), new Vector2(0f, side), new Vector2(-0.7f, side * 0.7f), new Vector2(0.7f, side * 0.7f));
                Assert.That(One.transform.position.y, Is.GreaterThan(1f), $"On the boards: {State(One)}");
            }
        }

        /// <summary>The ramp up to the muster ground, the pass behind it, and the great bridge: closed on every side.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator AtTheEnds_NobodyWalksOut([Values(Drum, Span)] string stage)
        {
            yield return LoadFor(stage, 1);
            yield return AllFor(0.3f);
            SendGuardsAway();
            Object.FindAnyObjectByType<StageExit>().enabled = false;
            Object.FindAnyObjectByType<BossGround>().SetDone(2);
            yield return AllFor(0.3f);
            Vector2[] round = { Vector2.up, Vector2.one * 0.7f, Vector2.right, new Vector2(0.7f, -0.7f), Vector2.down, Vector2.one * -0.7f, Vector2.left, new Vector2(-0.7f, 0.7f) };
            yield return Push(WayOut(stage), round);
            if (stage == Drum)
            {
                yield return Push(new Vector3(0f, 0f, -25f), round);
            }
        }

        /// <summary>Runs and jumps that way from there, every time anew. Whoever falls off the land is put back, but hurt.</summary>
        IEnumerator Push(Vector3 above, params Vector2[] ways)
        {
            Vector3 from = Ground(above);
            foreach (Vector2 way in ways)
            {
                One.Life.Health.Restore();
                Put(One, from);
                for (float t = 0f; t < 1.3f; t += Time.deltaTime)
                {
                    Keys.Stick = way;
                    Keys.Held = Time.frameCount % 30 < 4 ? Act.Jump : Act.None;
                    yield return AllFrame();
                }

                Keys.Stick = Vector2.zero;
                Keys.Held = Act.None;
                yield return AllUntil(() => One.IsGrounded, 3f, $"Down again from {from}, {way}: {State(One)}");
                Assert.That(One.IsDead, Is.False);
                Assert.That(One.Life.Health.Fraction, Is.EqualTo(1f), $"Fell off from {from}, {way}: {State(One)}");
            }
        }
    }
}
