using System.Collections;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Menus;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// The Buried Pass on its own sculpted ground, played with the players' devices: the way over the hollow, the wagon and the
    /// gale, and the Clockhorn Ram's court. The guards are sent away except where a test is about them.
    /// </summary>
    public class BuriedPassTests : HandsOnTests
    {
        static readonly Vector3 Causeway = new Vector3(30.6f, 13.2f, 116f);

        GaleWagon Wagon => Object.FindAnyObjectByType<GaleWagon>();
        RamArena Arena => Object.FindAnyObjectByType<RamArena>();
        ClockhornRam Ram => Object.FindAnyObjectByType<ClockhornRam>();
        static Vector3 WagonAt => GameObject.Find("Wagon").transform.position;

        IEnumerator Begin(bool guards = false, bool two = false)
        {
            yield return Load(SceneNames.BuriedPass);
            yield return For(0.2f);
            if (two)
            {
                yield return Join();
            }

            if (!guards)
            {
                foreach (Enemy guard in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                {
                    Object.Destroy(guard.gameObject);
                }
            }

            yield return For(0.2f);
        }

        IEnumerator BeginFight(bool two = false)
        {
            yield return Begin(two: two);
            Put(One, new Vector3(30f, 13.6f, 124.4f));
            if (two)
            {
                Put(Two, Causeway);
            }

            yield return For(0.2f);
            Assert.That(Arena.State, Is.EqualTo(CourtState.Waiting));
            Pad.Stick = two ? Vector2.zero : Vector2.up;
            Keys.Stick = Vector2.up;
            yield return Until(() => Arena.State == CourtState.Fighting, 4f, "Someone walks into the court");
            Pad.Stick = Keys.Stick = Vector2.zero;
        }

        IEnumerator Walk(params (float x, float y, float z)[] way)
        {
            foreach ((float x, float y, float z) in way)
            {
                yield return WalkTo(Pad, One, new Vector3(x, y, z), 6f);
                Assert.That(One.transform.position.y, Is.EqualTo(y).Within(0.6f), $"The ground at ({x}, {z})");
            }
        }

        void Heal()
        {
            foreach (Echo.Player.PlayerController player in Party.Players)
            {
                player.Life.Health.Set(player.Life.Health.Max);
            }
        }

        // ---- the way -----------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheWay_LeadsFromTheKeepsDoor_OverTheHollow_ToTheWagon()
        {
            yield return Begin();
            yield return Walk((0f, 0f, 3f), (4f, 0f, 6f), (11f, -0.5f, 11.6f), (18f, -1.2f, 17f), (26f, -1.6f, 23f), (33f, -1.6f, 28.6f), (33.6f, -1.6f, 33f), (29f, -1.6f, 37f),
                (24.4f, -0.6f, 42.6f), (17.6f, 1f, 45.6f), (11f, 2.6f, 48.4f), (8f, 3f, 49f));
            Assert.That(Wagon.Gale.Share, Is.LessThan(0.2f));
            float share = Wagon.Gale.Share;
            yield return For(1f);
            Assert.That(Wagon.Gale.Share, Is.GreaterThan(share), "It rolls as soon as it has company.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator BehindTheWagon_NobodyIsHurt_AndItOpensTheWayAtTheTop()
        {
            yield return Begin();
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                post.enabled = false;
            }

            GaleRoad road = Wagon.Gale;
            Put(One, new Vector3(8.6f, 3.1f, 48.6f));
            bool blew = false;
            for (float t = 0f; t < 90f && !Wagon.IsThrough; t += Time.deltaTime)
            {
                foreach (Enemy guard in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                {
                    Object.Destroy(guard.gameObject);
                }

                Vector3 behind = road.At(road.Wagon - 3.6f, out _) - One.transform.position;
                behind.y = 0f;
                Pad.Stick = behind.magnitude > 0.25f ? new Vector2(behind.x, behind.z).normalized * Mathf.Clamp(behind.magnitude, 0.35f, 1f) : Vector2.zero;
                blew |= road.Blows && road.Share > 0.2f;
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Assert.That(Wagon.IsThrough, Is.True, $"At {road.Share:P0} of the way");
            Assert.That(blew, Is.True, "The gale blew on the way.");
            Assert.That(Wagon.Bites, Is.Zero, "In the lee nobody is bitten.");
            Assert.That(One.Life.Health.Fraction, Is.EqualTo(1f));
            Vector3 at = WagonAt;
            yield return Walk((14.4f, 10.8f, 98f), (21f, 11.3f, 99.6f), (26.6f, 11.4f, 100f), (29.6f, 11.4f, 102.4f), (31f, 12.8f, 113f), (30.2f, 13.5f, 119.6f), (30f, 13.5f, 123f));
            Assert.That(WagonAt, Is.EqualTo(at), "It stands where it broke through.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator InTheOpen_TheGalePushesDownTheRoad_AndBites()
        {
            yield return Begin();
            Put(One, new Vector3(-2f, 7f, 74f));
            yield return Until(() => Wagon.Gale.Blows, 12f, "The gale comes");
            float z = One.transform.position.z;
            yield return For(1.2f);
            Assert.That(One.transform.position.z, Is.LessThan(z - 3f));
            Assert.That(Wagon.Bites, Is.GreaterThan(0));
            Assert.That(One.Life.Health.Fraction, Is.LessThan(1f));
            Pad.Stick = Vector2.up;
            z = One.transform.position.z;
            yield return For(1f);
            Pad.Stick = Vector2.zero;
            Assert.That(One.transform.position.z, Is.LessThan(z + 3.4f), "Nobody runs far against it.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheSnowAcrossTheTop_CannotBePassedWithoutTheWagon()
        {
            yield return Begin();
            Wagon.enabled = false;
            Put(One, new Vector3(13f, 10.7f, 94.4f));
            Pad.Stick = new Vector2(0.9f, 0.44f);
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                Pad.Held = Mathf.Repeat(t, 1f) < 0.3f ? Act.Jump : Act.None;
                yield return Frame();
            }

            Assert.That(One.transform.position.x, Is.LessThan(20f), () => State(One));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheWagonsGuards_ComeWhenItGetsToThem()
        {
            yield return Begin();
            Assert.That(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None), Is.Empty);
            Put(One, new Vector3(8.6f, 3.1f, 48.6f));
            for (float t = 0f; t < 30f && Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Length == 0; t += Time.deltaTime)
            {
                Vector3 behind = Wagon.Gale.At(Wagon.Gale.Wagon - 3.6f, out _) - One.transform.position;
                Pad.Stick = Vector2.ClampMagnitude(new Vector2(behind.x, behind.z), 1f);
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Assert.That(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Length, Is.EqualTo(2));
            Assert.That(Wagon.Gale.Share, Is.LessThan(0.3f));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WithTwo_SnowballsCrossTheRoad_AndTheWagonRollsBackWhenItIsLeft()
        {
            yield return Begin(two: true);
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                post.enabled = false;
            }

            GaleRoad road = Wagon.Gale;
            SnowballRun run = null;
            bool came = false;
            for (float t = 0f; t < 40f && !came; t += Time.deltaTime)
            {
                Heal();
                run = Object.FindAnyObjectByType<GaleSnowballs>().Run;
                Put(One, road.At(road.Wagon - 3.6f, out _) + Vector3.up * 0.2f);
                Put(Two, road.At(road.Wagon - 4.6f, out _) + Vector3.up * 0.2f);
                came = run != null && run.Balls.Any(ball => ball.Rolls && ball.Aside > 0f);
                yield return Frame();
            }

            Assert.That(came, Is.True, "A snowball crosses the road.");
            Put(One, new Vector3(8f, 3.1f, 49f));
            Put(Two, new Vector3(6f, 3.1f, 49f));
            yield return For(2f);
            float left = road.Wagon;
            yield return For(1.5f);
            Assert.That(road.Wagon, Is.LessThan(left), "Nobody holds it.");
        }

        // ---- the ram ------------------------------------------------------------------------------------------------------

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheRam_WakesWhenSomeoneWalksIn_AndBringsTheOtherAlong()
        {
            yield return BeginFight(two: true);
            yield return For(0.4f);
            Assert.That(Arena.Closed, Is.True);
            Assert.That(Two.transform.position.z, Is.GreaterThan(121.5f), "Nobody is left outside.");
            Assert.That(Ram.Health.Max, Is.EqualTo(Ram.Config.MaxHealth + Ram.Config.PartnerHealth));
            Assert.That(Ram.Brain.Phase, Is.EqualTo(RamPhase.Rise));
            Assert.That(Ram.GetComponentsInChildren<SkinnedMeshRenderer>().All(renderer => renderer.isVisible || renderer.enabled), Is.True);
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator TheRam_IsBeatenOnlyWhileItIsOpenOrFromItsSide_AndThenTheArchOpens()
        {
            yield return BeginFight();
            int blows = 0, avalanches = 0;
            float rest = 0f;
            for (float t = 0f; t < 200f && !Ram.IsFolded; t += Time.deltaTime)
            {
                Heal();
                RamBrain brain = Ram.Brain;
                Vector3 ahead = new Vector3(brain.Forward.x, 0f, brain.Forward.y);
                if (brain.IsThere)
                {
                    float before = Ram.Health.Current;
                    if (!brain.IsOpen)
                    {
                        Ram.ReceiveHit(new HitInfo(30f, AttackKind.Heavy, 0, -ahead, 0f));
                        Ram.ReceiveHit(new HitInfo(30f, AttackKind.AerialHeavy, 0, Vector3.Cross(Vector3.up, ahead), 0f));
                        Assert.That(Ram.Health.Current, Is.EqualTo(before), "Its horns and its back turn blades.");
                    }
                    else if ((rest -= Time.deltaTime) <= 0f)
                    {
                        Ram.ReceiveHit(new HitInfo(30f, AttackKind.Light, 0, ahead, 0f));
                        Assert.That(Ram.Health.Current, Is.LessThan(before));
                        blows++;
                        rest = 0.4f;
                    }
                }

                avalanches = Mathf.Max(avalanches, brain.Avalanches);
                yield return Frame();
            }

            Assert.That(Ram.IsFolded, Is.True, $"Beaten after {blows} blows ({Ram.Health.Fraction:P0} left)");
            Assert.That(avalanches, Is.EqualTo(2), "It called the avalanche twice.");
            Assert.That(Ram.IsFolded && !Arena.WayOnOpen, Is.True, "Way on stays shut until Crown Piece is collected.");
            yield return Until(() => Object.FindAnyObjectByType<BossCrownDrop>() != null, 5f, "It bursts and leaves its piece of the crown");
            yield return For(0.5f);
            BossCrownDrop ramDrop = Object.FindAnyObjectByType<BossCrownDrop>();
            Assert.That(ramDrop, Is.Not.Null);
            Put(One, ramDrop.transform.position + Vector3.up * 0.1f);
            yield return Until(() => Arena.WayOnOpen, 6f, "The way on opens");
            Assert.That(Arena.Closed, Is.False);
            Put(One, new Vector3(16.4f, 13.6f, 146.4f));
            yield return Walk((11f, 13.8f, 151.4f), (6.4f, 14.8f, 156.4f), (2f, 16f, 161.4f));
            Assert.That(Object.FindAnyObjectByType<StageExit>().NextScene, Is.EqualTo(SceneNames.TangledMile), "The arch leads on.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AWipeInTheCourt_BuriesItAgain()
        {
            yield return BeginFight();
            yield return Until(() => Ram.Brain.Phase == RamPhase.Stalk, 8f, "It is up");
            Ram.ReceiveHit(new HitInfo(80f, AttackKind.Light, 0, new Vector3(Ram.Brain.Forward.x, 0f, Ram.Brain.Forward.y), 0f));
            Ram.Court.Break(1);
            yield return Until(() =>
            {
                One.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                return One.IsDead;
            }, 4f, "Dies");
            yield return Until(() => Arena.State == CourtState.Waiting && !One.IsDead, 9f, "Everything as before");
            Assert.That(Ram.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Ram.Brain.Phase, Is.EqualTo(RamPhase.Buried));
            Assert.That(Ram.Court.StandingWalls, Is.EqualTo(3));
            Assert.That(Arena.Closed, Is.False);
            Assert.That(One.transform.position.z, Is.LessThan(114f), "Back on the causeway.");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator ItsRun_BreaksTheWallInItsWay_AndTheAvalancheRaisesItAgain()
        {
            yield return BeginFight();
            GameObject[] Walls() => Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(box => box.name == "Low Wall").Select(box => box.gameObject).ToArray();
            Assert.That(Walls().Length, Is.EqualTo(3));
            for (float t = 0f; t < 60f && Ram.Brain.Phase != RamPhase.Jam; t += Time.deltaTime)
            {
                Heal();
                // Behind the wall in the north, as it sees it.
                Vector2 wall = Ram.Court.Centre(2), from = (wall - Ram.Brain.Position).normalized;
                Vector2 to = wall + from * 2.6f - new Vector2(One.transform.position.x, One.transform.position.z);
                Pad.Stick = to.magnitude > 0.4f ? to.normalized : Vector2.zero;
                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Assert.That(Ram.Brain.Phase, Is.EqualTo(RamPhase.Jam));
            yield return For(0.2f);
            Assert.That(Walls().Length, Is.LessThan(3));
            Ram.Health.Damage(Ram.Health.Max * 0.4f);
            Ram.Brain.HealthLeft = Ram.Health.Fraction;
            yield return Until(() =>
            {
                Heal();
                return Ram.Brain.Phase == RamPhase.Above;
            }, 30f, "It climbs the slope");
            yield return Until(() =>
            {
                Heal();
                return Walls().Length == 3;
            }, 4f, "Boulders come down in place of what is broken");
            Assert.That(Ram.transform.position.y, Is.GreaterThan(20f));
            float before = One.Life.Health.Current;
            Put(One, new Vector3(30f, 13.6f, 136f));
            yield return Until(() => One.Life.Health.Current < before, 8f, "The snow catches whoever stands in the open");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AParryOfItsHorns_FellsIt()
        {
            yield return BeginFight();
            float rest = 0f;
            for (float t = 0f; t < 120f && Ram.Brain.Phase != RamPhase.Reel; t += Time.deltaTime)
            {
                Heal();
                rest -= Time.deltaTime;
                Pad.Held = Act.None;
                Vector2 before = Ram.Brain.Position + Ram.Brain.Forward * 3.4f - new Vector2(One.transform.position.x, One.transform.position.z);
                bool sweeps = Ram.Brain.Phase == RamPhase.Sweep;
                Pad.Stick = !sweeps && before.magnitude > 0.5f ? before.normalized : Vector2.zero;
                float horns = Ram.Brain.TimeToHorns(One.transform.position);
                if (horns > 0f && horns < 0.1f && rest <= 0f)
                {
                    Pad.Held = Act.Parry;
                    rest = 0.6f;
                }

                yield return Frame();
            }

            Pad.Stick = Vector2.zero;
            Pad.Held = Act.None;
            Assert.That(Ram.Brain.Phase, Is.EqualTo(RamPhase.Reel), $"{One.ParriesLanded} parries");
            Assert.That(Ram.Brain.IsOpen, Is.True);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AgainstTwo_ItsHerdComesAfterTheAvalanche_AndGoesWithIt()
        {
            yield return BeginFight(two: true);
            yield return Until(() => Ram.Brain.Phase == RamPhase.Stalk, 8f, "It is up");
            Ram.Health.Damage(Ram.Health.Max * 0.4f);
            Ram.Brain.HealthLeft = Ram.Health.Fraction;
            yield return Until(() =>
            {
                Heal();
                return Arena.Herd.Count > 0;
            }, 60f, "The herd comes");
            Assert.That(Arena.Herd.Count, Is.EqualTo(2));
            Ram.Health.Damage(Ram.Health.Current - 1f);
            yield return Until(() =>
            {
                Heal();
                if (Ram.Brain.IsThere && Ram.Brain.IsOpen)
                {
                    Ram.ReceiveHit(new HitInfo(30f, AttackKind.Light, 0, Vector3.forward, 0f));
                }

                return Ram.IsFolded;
            }, 40f, "The last blow");
            yield return For(0.3f);
            Assert.That(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Where(calf => !calf.IsDead), Is.Empty);
        }
    }
}
