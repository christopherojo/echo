using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Echo.Bosses;
using Echo.Combat;
using Echo.Enemies;
using Echo.Greenwood;
using Echo.Menus;
using Echo.Player;
using Echo.UI;
using Echo.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Echo.Tests.PlayMode
{
    /// <summary>
    /// Greenwood behind its gate (D60), with the players' own devices: the bar only his axe goes through, the lift the vines
    /// hold, the rafts on the pond, the ringed cedar, and the Belfry Stag in the Root Hall's court.
    /// </summary>
    public class GreenwoodUpperTests : HandsOnTests
    {
        Caption _words;

        static StagArena Arena => Object.FindAnyObjectByType<StagArena>();
        static BelfryStag Stag => Arena.Stag;
        static LogPond Pond => Object.FindAnyObjectByType<LogPond>();
        static RingedTree Tree => Object.FindAnyObjectByType<RingedTree>();

        // The middle of the road, x and z, as in Art/Blender/Claude/Greenwood/land.py.
        static readonly Vector2[] ToTheLift = { P(3.05f, 64f), P(3.1f, 70f), P(-3.6f, 75.4f), P(-9.6f, 77f), P(-16f, 80.4f), P(-22f, 86.4f), P(-22.6f, 93f), P(-21f, 97.4f), P(-18.4f, 99.6f), P(-15.2f, 99.6f), P(-14.6f, 106f), P(-13f, 114f), P(-13f, 119.4f) };
        static readonly Vector2[] OverTheTreetops = { P(-13f, 124f), P(-9.6f, 127.2f), P(-3f, 128.7f), P(3.6f, 131.2f), P(8f, 133f), P(11.6f, 135f), P(13.2f, 136.3f), P(16.4f, 139f), P(19.6f, 143.2f), P(21.4f, 149f) };
        static readonly Vector2[] UpTheClimb = { P(58.6f, 159f), P(64.4f, 167f), P(66f, 176f), P(61.4f, 183.6f), P(55.2f, 188f) };
        static readonly Vector2[] OutOfTheCourt = { P(8.4f, 203f), P(5.6f, 206.9f), P(2.4f, 211f), P(-1.6f, 218f) };

        static Vector2 P(float x, float z) => new Vector2(x, z);

        /// <summary>The ground or the boards there, from no higher than this: over most of it hang trees.</summary>
        static Vector3 On(float x, float z, float from)
        {
            Assert.That(Physics.Raycast(new Vector3(x, from, z), Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore), Is.True, $"Ground at {x}, {z}");
            return hit.point;
        }

        IEnumerator Begin(bool two = false, bool guards = false, bool cutters = false)
        {
            yield return Load(SceneNames.Greenwood);
            yield return For(0.2f);
            _words = Object.FindObjectsByType<Caption>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(caption => caption.name == "Greenwood Message");
            if (!guards)
            {
                // Only those that hold the lift stay.
                foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None).Where(post => post.name != "Lift Wheel Guard"))
                {
                    foreach (Enemy enemy in post.Alive)
                    {
                        Object.Destroy(enemy.gameObject);
                    }

                    Object.Destroy(post.gameObject);
                }
            }

            if (!cutters)
            {
                foreach (Woodcutter cutter in Object.FindObjectsByType<Woodcutter>(FindObjectsSortMode.None))
                {
                    cutter.gameObject.SetActive(false);
                }
            }

            if (two)
            {
                yield return Join();
            }

            yield return Frame();
        }

        IEnumerator Walk(params Vector2[] route)
        {
            foreach (Vector2 place in route)
            {
                yield return WalkTo(Keys, One, new Vector3(place.x, 0f, place.y));
            }
        }

        void Heal()
        {
            foreach (PlayerController player in Party.Players)
            {
                if (!player.IsDead)
                {
                    player.Life.Health.Restore();
                }
            }
        }

        static void Fell(Timber timber)
        {
            while (!timber.IsFelled)
            {
                timber.Chop(timber.transform.position, timber.transform.position);
            }
        }

        // ---- The way itself ----------------------------------------------------------------------------------------------------

        /// <summary>Runs, then jumps, at the edge on both sides of the whole way. Nobody gets out or falls off, not in the treetops either.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator NoEdgeLetsAnybodyOut()
        {
            yield return Begin();
            Fell(Tree.GetComponent<Timber>());
            Arena.gameObject.SetActive(false);
            // Jumping north off OutOfTheCourt tests collision boundaries, not scene travel across the exit arch.
            StageExit exit = Object.FindAnyObjectByType<StageExit>();
            if (exit != null)
            {
                exit.gameObject.SetActive(false);
            }
            foreach (GuardPost post in Object.FindObjectsByType<GuardPost>(FindObjectsSortMode.None))
            {
                foreach (Enemy enemy in post.Alive)
                {
                    Object.Destroy(enemy.gameObject);
                }
            }

            Collider[] edges = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(mesh => mesh.sharedMesh.name.Contains("GU_Edge")).ToArray();
            Assert.That(edges, Is.Not.Empty);
            bool Out(Vector3 from, Vector3 to)
            {
                int crossed = 0;
                from.y = to.y = (from.y + to.y) * 0.5f + 0.4f;
                Vector3 way = (to - from).normalized;
                foreach (Collider edge in edges)
                {
                    Vector3 at = from;
                    for (int i = 0; i < 20 && edge.Raycast(new Ray(at, way), out RaycastHit hit, (to - at).magnitude); i++)
                    {
                        crossed++;
                        at = hit.point + way * 0.01f;
                    }
                }

                return crossed % 2 == 1;
            }

            var ringwood = new[] { P(55.2f, 188f), P(51.6f, 190f), P(47.4f, 190.3f) };
            foreach ((Vector2[] stretch, float above) in new[] { (ToTheLift.Take(ToTheLift.Length - 1).ToArray(), 2.6f), (OverTheTreetops, 2.6f), (UpTheClimb, 2.6f), (ringwood, 2.6f), (OutOfTheCourt, 2.6f) })
            {
                Vector3 last = On(stretch[0].x, stretch[0].y, stretch == OverTheTreetops ? 16f : stretch[0].y < 70f ? 6f : stretch[0].x > 50f && stretch[0].y < 170f ? 9f : 17.5f);
                for (int i = 0; i < stretch.Length; i++)
                {
                    Vector2 along = (stretch[Mathf.Min(i + 1, stretch.Length - 1)] - stretch[Mathf.Max(i - 1, 0)]).normalized;
                    Vector3 place = On(stretch[i].x, stretch[i].y, last.y + above);
                    last = place;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Put(One, place);
                        Keys.Stick = new Vector2(along.y, -along.x) * side;
                        yield return For(0.3f);
                        Keys.Held = Act.Jump;
                        yield return For(0.2f);
                        Keys.Held = Act.None;
                        yield return For(0.55f);
                        Keys.Stick = Vector2.zero;
                        yield return Frame();
                        Vector3 now = One.transform.position;
                        Assert.That(Out(place, now), Is.False, $"Out over the edge from {place}, side {side}: {now}");
                        Assert.That(now.y, Is.GreaterThan(place.y - 2f), $"Fell from {place}, side {side}: {now}");
                    }
                }
            }
        }

        // ---- The gate -----------------------------------------------------------------------------------------------------------

        /// <summary>Whoever stands at the bar and lets him strike at them gets it cut.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator TheBar_GivesWayToHisAxe_AndTheGateOpens()
        {
            yield return Begin(cutters: true);
            var gate = Object.FindAnyObjectByType<TimberGate>();
            var bar = gate.GetComponent<Timber>();
            Assert.That(gate.IsOpen, Is.False);
            Vector3 before = On(3.05f, 61.5f, 6f);
            Woodcutter his = Object.FindObjectsByType<Woodcutter>(FindObjectsSortMode.None).First(cutter => cutter.name == "Woodcutter");
            Put(One, On(-3.6f, 41.6f, 6f));
            yield return Until(() => his.Brain.Hunting, 8f, "He has seen them");
            Put(One, before);
            yield return Until(() =>
            {
                Heal();
                if (One.IsGrounded && !One.IsStunned && (One.transform.position - before).magnitude > 0.8f)
                {
                    Put(One, before);
                }

                return bar.Cuts > 0;
            }, 30f, "His stroke goes into the bar");
            Fell(bar);
            yield return Until(() => gate.IsOpen, 6f, "The gate swings open");
            foreach (Woodcutter cutter in Object.FindObjectsByType<Woodcutter>(FindObjectsSortMode.None))
            {
                cutter.gameObject.SetActive(false);
            }

            Put(One, before);
            yield return Walk(ToTheLift[0], ToTheLift[1]);
        }

        // ---- The lift ----------------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator FromTheGate_ToTheLift_WhichHangsUntilTheVinesLetGo_AndOverTheTreetops()
        {
            yield return Begin();
            Fell(Object.FindAnyObjectByType<TimberGate>().GetComponent<Timber>());
            Put(One, On(3.05f, 60.5f, 6f));
            yield return Until(() => Object.FindAnyObjectByType<TimberGate>().IsOpen, 6f, "The gate swings open");
            var snag = Object.FindAnyObjectByType<LiftSnag>();
            GuardPost holders = GameObject.Find("Lift Wheel Guard").GetComponent<GuardPost>();
            yield return Walk(ToTheLift.Take(ToTheLift.Length - 2).ToArray());
            Assert.That(snag.IsFree, Is.False);

            // Too soon: the vines hold it against their weight, and show it.
            Assert.That(snag.Strain, Is.Zero);
            Vector3 on = On(-13f, 119.4f, 10f);
            yield return Until(() =>
            {
                Heal();
                if (Vector3.ProjectOnPlane(One.transform.position - on, Vector3.up).magnitude > 1.6f)
                {
                    Put(One, on);
                }

                return snag.Held >= 2;
            }, 12f, "The wheel pulls, and slips");
            Assert.That(snag.IsFree, Is.False);
            Assert.That(One.transform.position.y, Is.LessThan(on.y + 1.6f), "It stays where it is.");
            Put(One, On(-14.6f, 106f, 10f));
            yield return Until(() => snag.Strain <= 0f, 2f, "They ease off");
            yield return Until(() =>
            {
                Heal();
                foreach (Enemy one in holders.Alive.Where(enemy => enemy != null).ToArray())
                {
                    one.ReceiveHit(new HitInfo(1000f, AttackKind.Heavy, 0, Vector3.forward, 0f));
                }

                return holders.Cleared;
            }, 40f, "All that held it are gone");
            yield return Until(() => snag.IsFree, 4f, "The wheel turns again");
            yield return Walk(ToTheLift[ToTheLift.Length - 2], ToTheLift[ToTheLift.Length - 1]);
            yield return Until(() =>
            {
                Assert.That(_words.Shown, Is.Empty);
                return One.transform.position.y > 13.4f;
            }, 12f, "It carries them up");
            yield return For(1f);
            yield return Walk(OverTheTreetops);
            Assert.That(One.transform.position.y, Is.EqualTo(6.4f).Within(0.4f), "Down at the river.");
        }

        /// <summary>Nothing sticks out of the boards: there is room for everybody, everywhere on them.</summary>
        [UnityTest]
        public IEnumerator TheLiftsFloor_IsFreeFromEdgeToEdge()
        {
            yield return Begin();
            for (float x = -1.9f; x <= 1.91f; x += 0.475f)
            {
                for (float z = -1.9f; z <= 1.91f; z += 0.475f)
                {
                    Assert.That(On(-13f + x, 119.4f + z, 9.6f).y, Is.EqualTo(7f).Within(0.03f), $"{x}, {z} from its middle");
                }
            }

            foreach (Vector2 corner in new[] { P(0f, 0f), P(-1.4f, -1.4f), P(1.4f, 1.4f) })
            {
                Put(One, new Vector3(-13f + corner.x, 7.05f, 119.4f + corner.y));
                yield return For(0.3f);
                Assert.That(One.IsGrounded, Is.True);
                Assert.That(One.transform.position.y, Is.EqualTo(7f).Within(0.12f));
            }
        }

        // ---- The pond ----------------------------------------------------------------------------------------------------------

        /// <summary>A raft is ground like any other: it carries whoever stands on it, and they can jump from it.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator ARaft_CarriesWhoeverStandsOnIt_AndLetsThemJump()
        {
            yield return Begin();
            Transform raft = Pond.Rafts.Where(one => one.position.z > 154f && one.position.z < 162f).OrderByDescending(one => one.position.z).First();
            Put(One, raft.position + Vector3.up * 0.1f);
            yield return For(0.4f);
            Vector3 stood = raft.InverseTransformPoint(One.transform.position);
            float from = raft.position.z;
            int loose = 0, frames = 0;
            for (float t = 0f; t < 3f && raft.position.z > 143f; t += Time.deltaTime, frames++)
            {
                yield return Frame();
                loose += One.IsGrounded ? 0 : 1;
            }

            Assert.That(from - raft.position.z, Is.GreaterThan(1.5f), "It drifts.");
            Assert.That((raft.InverseTransformPoint(One.transform.position) - stood).magnitude, Is.LessThan(0.35f), "They go with it.");
            Assert.That(loose, Is.LessThan(frames / 20 + 1), $"Off the boards in {loose} of {frames} frames.");
            float height = One.transform.position.y;
            Keys.Held = Act.Jump;
            yield return Until(() => One.transform.position.y > height + 0.6f, 0.5f, "They jump");
            Keys.Held = Act.None;
            Assert.That(Pond.Falls(One), Is.Zero);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WhoeverFallsIn_IsPutBackAshore_Hurt()
        {
            yield return Begin();
            Vector3 shore = On(27f, 154f, 9f);
            Put(One, shore);
            yield return For(0.5f);
            Transform[] rafts = Pond.Rafts.ToArray();
            Vector3 between = default;
            yield return Until(() =>
            {
                IEnumerable<Vector3> free = Enumerable.Range(0, 40).Select(i => new Vector3(34f + i * 0.4f, 6.4f, 156f)).Where(at => rafts.All(raft => (raft.position - at).magnitude > 3.6f));
                between = free.FirstOrDefault();
                return free.Any();
            }, 6f, "Open water");
            Put(One, between);
            yield return Until(() => Pond.Falls(One) == 1, 3f, "The river takes them");
            yield return For(1f);
            Assert.That((One.transform.position - shore).magnitude, Is.LessThan(1.5f));
            Assert.That(One.Life.Health.Fraction, Is.LessThan(1f));
            Assert.That(One.IsDead, Is.False);
        }

        /// <summary>
        /// One step of somebody who crosses the river from raft to raft: to the corner next to the one that lies further up in the
        /// next lane, and over.
        /// </summary>
        /// <param name="onto">The raft they are in the air to, or -1.</param>
        void StepOver(LogPond pond, TestControls hands, PlayerController player, ref int onto)
        {
            Vector3 me = player.transform.position;
            hands.Held = Act.None;
            hands.Stick = Vector2.zero;
            Vector3 Nearest(Transform raft, Vector3 to, float wide, float along)
            {
                Vector3 inside = raft.InverseTransformPoint(to);
                return raft.TransformPoint(new Vector3(Mathf.Clamp(inside.x, -wide, wide), 0f, Mathf.Clamp(inside.z, -along, along)));
            }

            if (!player.IsGrounded)
            {
                Vector3 land = onto >= 0 ? Nearest(pond.Rafts[onto], me, 0.6f, 1.9f) - me : Vector3.right;
                hands.Stick = Vector2.ClampMagnitude(new Vector2(land.x, land.z) * 3f, 1f);
                hands.Held = player.Velocity.y > 0f ? Act.Jump : Act.None; // let go early, and it is only a hop
                return;
            }

            onto = -1;
            Transform under = pond.Rafts.FirstOrDefault(raft => Mathf.Abs(raft.InverseTransformPoint(me).x) < 1.4f && Mathf.Abs(raft.InverseTransformPoint(me).z) < 2.7f);
            Vector3 from = me;
            Vector3 to = me + Vector3.right * 2f;
            if (me.x < 49.4f)
            {
                float best = 0f;
                for (int i = 0; i < pond.Rafts.Count; i++)
                {
                    Transform raft = pond.Rafts[i];
                    float ahead = raft.position.x - (under != null ? under.position.x : 29.4f);
                    if (ahead < 2f || ahead > 7f || raft.position.z < 151f || raft.position.z > 163f || raft.position.z < best)
                    {
                        continue;
                    }

                    Vector3 leave = under != null ? Nearest(under, raft.position, 1.05f, 2.3f) : me;
                    Vector3 land = Nearest(raft, leave, 0.8f, 2f);
                    if (Vector3.ProjectOnPlane(land - leave, Vector3.up).magnitude < 3.3f)
                    {
                        (best, onto, from, to) = (raft.position.z, i, leave, land);
                    }
                }

                if (onto < 0)
                {
                    // On the bank: up to where the first ones come by.
                    Vector3 wait = new Vector3(31f, 0f, 157f) - me;
                    hands.Stick = under == null && new Vector2(wait.x, wait.z).magnitude > 0.3f ? new Vector2(wait.x, wait.z).normalized : Vector2.zero;
                    return;
                }
            }
            else if (under != null)
            {
                from = Nearest(under, me + Vector3.right * 3f, 1.05f, 2.3f);
            }

            bool there = new Vector2(from.x - me.x, from.z - me.z).magnitude < 0.3f;
            Vector3 way = Vector3.ProjectOnPlane((there ? to : from) - me, Vector3.up).normalized;
            hands.Stick = new Vector2(way.x, way.z);
            hands.Held = there && (under != null || onto >= 0) ? Act.Jump : Act.None;
        }

        /// <summary>Nothing holds the rafts still: one jumps from one to the next as they go.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator Alone_JumpingFromRaftToRaft_TheyReachTheOtherBank()
        {
            yield return Begin();
            Put(One, On(28.6f, 156f, 9f));
            int onto = -1;
            float travelled = 0f, last = Pond.Drift.Travel;
            yield return Until(() =>
            {
                Heal();
                travelled += Mathf.Repeat(Pond.Drift.Travel - last, Pond.Drift.Length);
                last = Pond.Drift.Travel;
                StepOver(Pond, Keys, One, ref onto);
                return One.IsGrounded && One.transform.position.x > 53f;
            }, 90f, "Over the river");
            Keys.Held = Act.None;
            Keys.Stick = Vector2.zero;
            Debug.Log($"[Echo] Over the pond after {travelled:0} m of drift, {Pond.Falls(One)} times in the water.");
            Assert.That(travelled, Is.GreaterThan(4f), "They never stopped.");
        }

        /// <summary>A raft carries one of them. Under two it goes down.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Together_OnOneRaft_ItGoesUnderWithThem()
        {
            yield return Begin(two: true);
            Put(One, On(27f, 154f, 9f));
            Put(Two, On(27f, 156f, 9f));
            yield return For(0.5f);
            Transform raft = Pond.Rafts.Where(one => one.position.z > 155f && one.position.z < 162f).OrderByDescending(one => one.position.z).First();
            float lies = raft.position.y;
            Put(One, raft.position + raft.forward * 1.2f + Vector3.up * 0.1f);
            yield return For(1f);
            Assert.That(raft.position.y, Is.GreaterThan(lies - 0.3f), "One is no trouble.");
            Put(One, raft.position + raft.forward * 1.2f + Vector3.up * 0.1f);
            Put(Two, raft.position - raft.forward * 1.2f + Vector3.up * 0.1f);
            yield return Until(() => Pond.Falls(One) + Pond.Falls(Two) > 0, 4f, "It goes down");
        }

        // ---- The ringed cedar --------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator UpTheClimb_AcrossTheFelledCedar_IntoTheCourt()
        {
            yield return Begin();
            Put(One, On(57f, 154.6f, 9f));
            yield return Walk(UpTheClimb);
            Assert.That(One.transform.position.y, Is.EqualTo(15f).Within(0.4f));
            Assert.That(Party.CheckpointOrder, Is.EqualTo(5), "The brink.");
            Fell(Tree.GetComponent<Timber>());
            yield return Until(() => Tree.IsDown, 8f, "It lies across the gorge");
            yield return For(0.5f);
            yield return Walk(P(49.4f, 188.6f), P(47f, 190.3f), P(40f, 190.3f), P(33f, 190.3f), P(28.4f, 190.3f));
            Assert.That(One.transform.position.y, Is.EqualTo(15f).Within(0.4f), "Over the trunk.");
            Keys.Stick = Vector2.left;
            yield return Until(() => Arena.State == CourtState.Fighting, 3f, "Into the court");
            Keys.Stick = Vector2.zero;
        }

        /// <summary>He strikes at whoever stands before the trunk, and it takes the stroke.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator TheCutter_AtTheRingedCedar_CutsIntoIt()
        {
            yield return Begin(cutters: true);
            var timber = Tree.GetComponent<Timber>();
            Vector3 before = On(46.6f, 190.3f, 17f);
            Put(One, before);
            yield return Until(() =>
            {
                Heal();
                if (One.IsGrounded && !One.IsStunned && (One.transform.position - before).magnitude > 0.8f)
                {
                    Put(One, before);
                }

                return timber.Cuts > 0;
            }, 40f, "His stroke goes into the trunk");
            Assert.That(Tree.IsDown, Is.False);
        }

        // ---- Who lives there ---------------------------------------------------------------------------------------------------

        [UnityTest, Timeout(240000)]
        public IEnumerator ATollbell_SetsTheOthersOff()
        {
            yield return Begin(two: true, guards: true);
            Put(One, On(-13f, 101f, 10f));
            Put(Two, On(-15f, 101f, 10f));
            yield return Until(() =>
            {
                Heal();
                return Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Any(enemy => enemy.IsRiled);
            }, 40f, "It tolls, and the others go wild");
        }

        // ---- The Belfry Stag ---------------------------------------------------------------------------------------------------

        IEnumerator BeginFight(bool two = false)
        {
            yield return Begin(two: two);
            Fell(Tree.GetComponent<Timber>());
            Put(One, On(55.4f, 187.4f, 17f));
            yield return Until(() => Tree.IsDown, 8f, "The way over");
            Assert.That(Party.CheckpointOrder, Is.EqualTo(5), "The brink.");
            Put(One, On(28.4f, 190.3f, 17f));
            if (two)
            {
                Put(Two, On(33f, 190.3f, 17f));
            }

            yield return For(0.3f);
            Assert.That(Arena.State, Is.EqualTo(CourtState.Waiting));
            Assert.That(Stag.Brain.Phase, Is.EqualTo(StagPhase.Asleep));
            Keys.Stick = Vector2.left;
            yield return Until(() => Arena.State == CourtState.Fighting, 4f, "Someone walks into the court");
            Keys.Stick = Vector2.zero;
            yield return Until(() => Stag.Brain.Phase == StagPhase.Stalk, 6f, "It gets up");
        }

        Vector2 Here(PlayerController player) => new Vector2(player.transform.position.x, player.transform.position.z);

        /// <summary>Whoever is there every moment with a standing post between them and it.</summary>
        void BehindAPost(PlayerController player)
        {
            StagCourt court = Stag.Court;
            Vector2 at = Stag.Brain.Position;
            int post = Enumerable.Range(0, court.Posts).Where(court.IsStanding).OrderBy(i => -(court.Post(i) - at).magnitude).First();
            Vector2 behind = court.Inside(court.Post(post) + (court.Post(post) - at).normalized * 2.4f, 0.8f);
            if ((Here(player) - behind).magnitude > 0.4f)
            {
                Put(player, new Vector3(behind.x, Stag.Floor + 0.05f, behind.y));
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheStag_WakesWhenSomeoneWalksIn_AndBringsTheOtherAlong()
        {
            yield return BeginFight(two: true);
            Assert.That(Arena.Closed, Is.True);
            Assert.That((Here(Two) - Stag.Court.Middle).magnitude, Is.LessThan(Stag.Court.Radius), "Nobody is left outside.");
            Assert.That(Stag.Health.Max, Is.EqualTo(Stag.Config.MaxHealth + Stag.Config.PartnerHealth));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator APostInItsWay_CatchesItsRack_AndIsTornOut()
        {
            yield return BeginFight();
            yield return Until(() =>
            {
                Heal();
                BehindAPost(One);
                return Stag.Brain.Phase == StagPhase.Snag;
            }, 60f, "Its rack is caught");
            Assert.That(_words.Shown, Is.Empty);
            float before = Stag.Health.Current;
            Vector2 aside = Vector2.Perpendicular(Stag.Brain.Forward);
            Stag.ReceiveHit(new HitInfo(20f, AttackKind.Light, 0, new Vector3(-aside.x, 0f, -aside.y), 0f));
            Assert.That(before - Stag.Health.Current, Is.EqualTo(20f * Stag.Config.SnagFlankShare).Within(0.01f), "The star in its flank.");
            yield return Until(() => Stag.Brain.Phase != StagPhase.Snag, 6f, "It tears itself free");
            Assert.That(Enumerable.Range(0, 4).Count(Stag.Court.IsStanding), Is.EqualTo(3));
            Assert.That(GameObject.Find("Stub"), Is.Not.Null);
        }

        /// <summary>Beaten while its rack is still in a post: the post stands still again, and nothing of it hides the crown's piece.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator BeatenInAPost_ThePostStandsStill_AndItBursts()
        {
            yield return BeginFight();
            yield return Until(() =>
            {
                Heal();
                BehindAPost(One);
                return Stag.Brain.Phase == StagPhase.Snag;
            }, 60f, "Its rack is caught");
            Vector2 aside = Vector2.Perpendicular(Stag.Brain.Forward);
            Stag.ReceiveHit(new HitInfo(100000f, AttackKind.Light, 0, new Vector3(-aside.x, 0f, -aside.y), 0f));
            Assert.That(Stag.IsBeaten, Is.True);
            yield return For(0.2f);
            Transform[] posts = Arena.GetComponentsInChildren<CapsuleCollider>().Where(post => post.name == "Post").Select(post => post.transform).ToArray();
            Assert.That(posts, Is.Not.Empty);
            for (int i = 0; i < 20; i++)
            {
                Assert.That(posts.All(post => Quaternion.Angle(post.localRotation, Quaternion.identity) < 0.01f), Is.True, "It still shakes.");
                yield return Frame();
            }

            BossShatter body = Stag.GetComponentInChildren<BossShatter>();
            yield return Until(() => body.IsGone, 4f, "It bursts");
            Assert.That(body.GetComponentsInChildren<Renderer>().Any(part => part.enabled), Is.False);

            // N312: one can stand where its hips lay. The crown's piece comes only later.
            Vector2 lay = Stag.Brain.Position - Stag.Brain.Forward * 0.8f, off = Stag.Court.Middle - Stag.Brain.Position;
            Put(One, new Vector3(lay.x, Stag.Floor + 0.05f, lay.y));
            yield return For(0.25f);
            Assert.That((Here(One) - lay).magnitude, Is.LessThan(0.15f), "Something of it is still in the way.");
            Vector2 away = Stag.Court.Middle + off.normalized * 5f;
            Put(One, new Vector3(away.x, Stag.Floor + 0.05f, away.y));
            yield return Until(() => Object.FindAnyObjectByType<BossCrownDrop>().IsRevealed, 6f, "The crown's piece is there");
        }

        /// <summary>N310: the two woodcutters east of the court go on with their work while the stag is fought, and that is no blow to parry.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator TheCuttersAtTheirWork_FlashNoParrySign_IntoTheStagsCourt()
        {
            yield return Begin(two: true, cutters: true);
            Woodcutter[] cutters = Object.FindObjectsByType<Woodcutter>(FindObjectsSortMode.None).Where(cutter => cutter.name != "Woodcutter").ToArray();
            Assert.That(cutters.Length, Is.EqualTo(2));
            var middle = new Vector3(Stag.Court.Middle.x, Stag.Floor + 0.05f, Stag.Court.Middle.y);
            Put(One, middle + new Vector3(-6f, 0f, 4f));
            Put(Two, middle + new Vector3(-6f, 0f, -4f));
            yield return Until(() => { Heal(); return cutters.All(cutter => cutter.Swings >= 1); }, 20f, "Both are at work");
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                Heal();
                foreach (Woodcutter cutter in cutters)
                {
                    Assert.That(!cutter.Brain.Hunting && cutter.Glint.gameObject.activeSelf, Is.False, $"{cutter.name} asks for a parry nobody can make.");
                }

                yield return Frame();
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ItsRack_CanBeParried()
        {
            yield return BeginFight();
            float rest = 0f;
            for (float t = 0f; t < 90f && Stag.Brain.Phase != StagPhase.Reel; t += Time.deltaTime)
            {
                Heal();
                rest -= Time.deltaTime;
                Keys.Held = Act.None;
                Keys.Stick = Vector2.zero;
                Vector2 off = Here(One) - Stag.Brain.Position;
                float soon = Stag.Brain.TimeToRack(One.transform.position);
                if (soon > 0f && soon < 0.1f && rest <= 0f)
                {
                    Keys.Held = Act.Parry;
                    rest = 0.5f;
                }
                else if (Stag.Brain.Phase == StagPhase.Stalk && Stag.Brain.Attack == StagAttack.Rake && off.magnitude > 4f)
                {
                    Keys.Stick = -off.normalized;
                }

                yield return Frame();
            }

            Keys.Held = Act.None;
            Keys.Stick = Vector2.zero;
            Assert.That(Stag.Brain.Phase, Is.EqualTo(StagPhase.Reel), $"{Stag.Brain.Attacks(StagAttack.Rake)} times it swung its rack");
            Assert.That(Stag.Brain.IsOpen, Is.True);
        }

        /// <summary>D48: nothing but the jumping smash, again and again, gets nobody anywhere.</summary>
        [UnityTest, Timeout(240000)]
        public IEnumerator TheJumpingHeavyAgainAndAgain_LosesToTheStag()
        {
            yield return BeginFight();
            float time = 0f;
            for (float beat = 0f; !One.IsDead && !Stag.IsBeaten && time < 90f; time += Time.deltaTime)
            {
                beat = (beat + Time.deltaTime) % 1.05f;
                Vector2 to = Stag.Brain.Position - Here(One);
                Keys.Stick = to.normalized;
                Keys.Held = to.magnitude > 4.5f ? Act.None : beat < 0.15f ? Act.Jump : beat > 0.28f && beat < 0.36f ? Act.Heavy : Act.None;
                yield return Frame();
            }

            Keys.Held = Act.None;
            string how = $"{Stag.Health.Fraction:P0} left after {time:0} s, {Stag.Brain.Tosses} times tossed.";
            Debug.Log($"[Echo] Jumping heavy only against the stag: {how}");
            Assert.That(One.IsDead, Is.True, how);
            Assert.That(Stag.Health.Fraction, Is.GreaterThan(0.4f), how);
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Beaten_ItKneels_AndTheWayOnOpens()
        {
            yield return BeginFight(two: true);
            bool echo = false, wings = false;
            float rest = 0f;
            for (float t = 0f; t < 300f && !Stag.IsBeaten; t += Time.deltaTime)
            {
                Heal();
                for (int i = 0; i < StagWood.MostEchoes; i++)
                {
                    StagWood.EchoRun run = Stag.Brain.Wood.Echo(i);
                    echo |= run.Used;
                    if (run.Used && !run.Rakes && run.Age >= 0f && run.Age < 0.1f)
                    {
                        Assert.That(run.Shown, Is.GreaterThan(0.6f), "It is seen long before it runs.");
                    }
                }

                wings |= Arena.Herd.Count > 0;
                if (Stag.Brain.IsThere && Stag.Brain.Phase != StagPhase.Peal && (echo && wings && Stag.Brain.Peals == 2 || Stag.Health.Fraction > (Stag.Brain.Peals < 1 ? 0.6f : 0.3f)) && (rest -= Time.deltaTime) <= 0f)
                {
                    Vector2 aside = Vector2.Perpendicular(Stag.Brain.Forward);
                    Stag.ReceiveHit(new HitInfo(60f, AttackKind.Light, 0, new Vector3(aside.x, 0f, aside.y), 0f));
                    rest = 0.3f;
                }

                yield return Frame();
            }

            Assert.That(Stag.IsBeaten, Is.True, $"{Stag.Health.Fraction:P0} left, {Stag.Brain.Peals} peals, echo {echo}, wings {wings}");
            Assert.That(echo, Is.True, "Its echo ran.");
            Assert.That(wings, Is.True, "Leafwings came down.");
            BossCrownDrop stagDrop = Object.FindAnyObjectByType<BossCrownDrop>();
            Assert.That(stagDrop, Is.Not.Null, "Belfry Stag drops a Crown Piece on defeat.");
            Assert.That(Arena.WayOnOpen, Is.False, "Way on stays shut until Crown Piece is collected.");
            yield return Until(() => stagDrop.IsRevealed, 5f, "The crown's piece lies there");
            if (stagDrop != null && !stagDrop.IsCollected)
            {
                Put(One, stagDrop.transform.position + Vector3.up * 0.1f);
            }
            yield return Until(() => Arena.WayOnOpen, 8f, "The way on opens");
            Assert.That(Arena.Closed, Is.False);
            Assert.That(Arena.Herd, Is.Empty);
            Put(One, new Vector3(11f, Stag.Floor + 0.05f, 201f));
            Put(Two, new Vector3(13f, Stag.Floor + 0.05f, 201f));
            Pad.Stick = Vector2.zero;
            yield return Walk(OutOfTheCourt);
            var exit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(exit.NextScene, Is.EqualTo(Echo.Menus.SceneNames.Highmarch));
            Keys.Stick = Vector2.up;
            // The other one stayed in the court, so it asks for them.
            yield return Until(() => exit.Sign != null || StageTravel.IsTravelling, 3f, "The road leads on");
            Keys.Stick = Vector2.zero;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AWipe_PutsItBackToSleep_WithEveryPostStanding()
        {
            yield return BeginFight();
            yield return Until(() =>
            {
                Heal();
                BehindAPost(One);
                return Enumerable.Range(0, 4).Any(post => !Stag.Court.IsStanding(post));
            }, 80f, "A post is gone");
            yield return Until(() =>
            {
                One.ReceiveHit(new IncomingHit(500f, Vector3.back, 0f));
                return One.IsDead;
            }, 4f, "Dies");
            yield return Until(() => Arena.State == CourtState.Waiting && !One.IsDead, 9f, "Everything as before");
            Assert.That(Stag.Health.Fraction, Is.EqualTo(1f));
            Assert.That(Stag.Brain.Phase, Is.EqualTo(StagPhase.Asleep));
            Assert.That(Enumerable.Range(0, 4).All(Stag.Court.IsStanding), Is.True);
            Assert.That(GameObject.Find("Stub"), Is.Null);
            Assert.That(One.transform.position.x, Is.GreaterThan(27f), "On the other side of the gorge.");
            Assert.That(Tree.IsDown, Is.True, "It stays felled.");
        }
    }
}
