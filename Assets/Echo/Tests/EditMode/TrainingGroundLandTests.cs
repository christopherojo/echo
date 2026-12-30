using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// The land of the training ground keeps what its plan promises, measured on the ground people walk on: what stands on it is put
    /// there by numbers, without a look at the land. Skipped as long as the scene hasn't been built.
    /// </summary>
    public class TrainingGroundLandTests
    {
        /// <summary>What a player gets up onto with ease (m); a slope steeper than this many degrees throws them off.</summary>
        const float Jump = 1.35f, Holds = 48f;

        const float Water = 0.6f, Bank = 1.4f, Rise = 1.2f, Landing = 2f, CragTop = 6.8f, HillEdge = 7.4f, HillTop = 7.6f;

        // The crag's ledges lie on a bow: its middle and radius, the bearing it begins at.
        static readonly Vector2 Bow = new Vector2(16.57f, 19.53f);
        const float BowRadius = 21.15f, BowFrom = 15f;

        Scene _scene;
        HashSet<Collider> _ground;
        Collider[] _rail;

        [OneTimeSetUp]
        public void Open()
        {
            if (!File.Exists(TrainingGroundSceneBuilder.ScenePath))
            {
                Assert.Ignore("The training ground hasn't been built yet.");
            }

            _scene = EditorSceneManager.OpenScene(TrainingGroundSceneBuilder.ScenePath, OpenSceneMode.Additive);
            Transform land = _scene.GetRootGameObjects().Single(root => root.name == TrainingGroundSceneBuilder.LandName).transform;
            Collider[] Of(string module) => land.Cast<Transform>().Where(part => part.name.StartsWith(module)).SelectMany(part => part.GetComponentsInChildren<Collider>()).ToArray();
            _ground = new HashSet<Collider>(Of("TG_Land"));
            _rail = Of("TG_Rail");
            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, removeScene: true);
            }
        }

        // ---- Places --------------------------------------------------------------------------------------------------------

        [TestCase("Hub", 0f, 0f, 9f, 0f)]
        [TestCase("Strikes", -23f, -2f, 10f, 1f)]
        [TestCase("Leaps", -21f, 23f, 9f, 2.2f)]
        [TestCase("Echo", 0f, 25f, 8f, 1.2f)]
        [TestCase("Timing", 21f, 21f, 9.5f, 0.6f)]
        [TestCase("Ring", 0f, -31f, 14f, -1f)]
        [TestCase("Low sweeps", 37f, 0f, 5f, 1f)]
        [TestCase("Hill top", 3f, 41f, 5f, HillTop)]
        public void ARoundPlace_IsFlatAndAtItsHeight(string name, float x, float z, float radius, float height)
        {
            for (float r = 0f; r < radius; r += 0.45f)
            {
                for (float bearing = 0f; bearing < 360f; bearing += 15f)
                {
                    Vector2 at = new Vector2(x, z) + Toward(bearing) * r;
                    Assert.That(Height(at.x, at.y), Is.EqualTo(height).Within(0.03f), $"{name} at {at}");
                }
            }
        }

        [TestCase("Start", 11f, 17f, -8f, -2f, 0f)]
        [TestCase("Arrow lane", 18f, 31f, -9.2f, -4.8f, 0.3f)]
        [TestCase("Landing", 34f, 40f, 19.7f, 24f, Landing)]
        public void ASquarePlace_IsFlatAndAtItsHeight(string name, float west, float east, float south, float north, float height)
        {
            for (float x = west + 0.05f; x < east; x += 0.45f)
            {
                for (float z = south + 0.05f; z < north; z += 0.45f)
                {
                    Assert.That(Height(x, z), Is.EqualTo(height).Within(0.03f), $"{name} at ({x}, {z})");
                }
            }
        }

        [TestCase("Hub to Strikes", 0f, 0f, -23f, -2f)]
        [TestCase("Hub to Echo", 0f, 0f, 0f, 25f)]
        [TestCase("Hub to Timing", 0f, 0f, 21f, 21f)]
        [TestCase("Hub to Ring", 0f, 0f, 0f, -31f)]
        [TestCase("Strikes to Leaps", -23f, -2f, -21f, 23f)]
        [TestCase("Leaps to Echo", -21f, 23f, 0f, 25f)]
        [TestCase("Echo to Timing", 0f, 25f, 21f, 21f)]
        public void AWay_IsBroadAndGentle(string name, float x0, float z0, float x1, float z1)
        {
            Vector2 from = new Vector2(x0, z0), to = new Vector2(x1, z1), along = (to - from).normalized, aside = new Vector2(-along.y, along.x);
            for (float far = 0f; far < (to - from).magnitude; far += 0.25f)
            {
                for (float off = -1.9f; off < 2f; off += 0.38f)
                {
                    Vector2 at = from + along * far + aside * off;
                    Assert.That(Vector3.Angle(Ground(at.x, at.y).normal, Vector3.up), Is.LessThan(21f), $"{name} at {at}");
                }
            }
        }

        // ---- The course ----------------------------------------------------------------------------------------------------

        [TestCase(-2.5f)]
        [TestCase(-1f)]
        [TestCase(0.5f)]
        [TestCase(2.5f)]
        public void TheCrag_HasFourLedges_EachAJumpHigh_AndDeepEnoughToLandOn(float aside)
        {
            const float Step = 0.02f;
            var profile = new List<float>();
            for (float far = -1.2f; far < 11.8f; far += Step)
            {
                float bearing = BowFrom + far / BowRadius * Mathf.Rad2Deg;
                Vector2 at = Bow + Toward(bearing) * (BowRadius + aside);
                profile.Add(Height(at.x, at.y));
            }

            for (int ledge = 1; ledge <= 4; ledge++)
            {
                float level = Landing + Rise * ledge;
                float deep = profile.Count(height => Mathf.Abs(height - level) < 0.06f) * Step;
                Assert.That(deep, Is.GreaterThan(2.35f), $"The ledge at {level} m, {aside} m beside the middle");
            }

            Assert.That(profile.Max(), Is.EqualTo(CragTop).Within(0.06f));
        }

        [Test]
        public void ThePond_IsAllWater_BetweenItsTwoBanks([Values(33.8f, 35.4f, 37f, 38.6f, 40.2f)] float x)
        {
            for (float z = 6.3f; z < 17.75f; z += 0.15f)
            {
                Assert.That(Height(x, z), Is.InRange(Water - 1.1f, Water - 0.1f), $"Nobody drowns and nobody stands dry at ({x}, {z})");
            }

            Assert.That(Height(x, 5.9f), Is.EqualTo(Bank).Within(0.06f));
            Assert.That(Height(x, 18.1f), Is.EqualTo(Bank).Within(0.08f));
        }

        [Test]
        public void TheRavine_IsTooWideToJump_AndFarBelow()
        {
            Vector2 crag = new Vector2(28f, 37f), hill = new Vector2(12f, 41f);
            float below = 0f;
            for (float share = 0f; share < 1f; share += 0.005f)
            {
                Vector2 at = Vector2.Lerp(crag, hill, share);
                float height = Height(at.x, at.y);
                below += height < 2.4f ? 0.005f * (hill - crag).magnitude : 0f;
            }

            Assert.That(below, Is.GreaterThan(12.5f), "How much of the way over is floor of the ravine (m)");
            Vector2 back = (crag - hill).normalized;
            Assert.That(Height(crag.x + back.x * 0.3f, crag.y + back.y * 0.3f), Is.EqualTo(CragTop).Within(0.05f));
            Assert.That(Height(hill.x - back.x * 0.3f, hill.y - back.y * 0.3f), Is.EqualTo(HillEdge).Within(0.05f));
        }

        [Test]
        public void TheSlide_LeadsDownFromTheHillTop_WithoutAStepUp()
        {
            Vector2[] way = { new Vector2(-2.6f, 39f), new Vector2(-4.4f, 38.5f), new Vector2(-7.6f, 37f), new Vector2(-9.2f, 34.2f), new Vector2(-8.5f, 31.6f), new Vector2(-6.6f, 29.6f) };
            float last = HillTop;
            foreach (Vector2 at in way)
            {
                float height = Height(at.x, at.y);
                Assert.That(height, Is.LessThan(last - 0.15f), $"At {at}");
                last = height;
            }

            Assert.That(last, Is.EqualTo(1.2f).Within(0.35f), "It ends beside the Echo pad.");
        }

        // ---- Nobody is lost ------------------------------------------------------------------------------------------------

        [Test]
        public void TheRail_RunsAllTheWayRound()
        {
            Assert.That(_rail, Is.Not.Empty);
            foreach (Vector2 from in new[] { new Vector2(0f, 5f), new Vector2(0f, -31f), new Vector2(3f, 41f), new Vector2(37f, 0f), new Vector2(-23f, 10f) })
            {
                for (float bearing = 0f; bearing < 360f; bearing += 1.5f)
                {
                    Vector2 toward = Toward(bearing);
                    float far = Rail(from, toward, 3f, 140f); // the rail is there under the ground too
                    Assert.That(far, Is.LessThan(140f), $"From {from}, bearing {bearing}");
                    Vector2 inside = from + toward * (far - 0.6f);
                    float ground = Height(inside.x, inside.y);
                    foreach (float up in new[] { 0.2f, 1.2f, 2.4f, 4f })
                    {
                        Assert.That(Rail(inside, toward, ground + up, 2.5f), Is.LessThan(2.5f), $"A hole in the rail {up} m above the ground beside {inside}");
                    }
                }
            }
        }

        [Test]
        public void FromEveryPlaceInTheValley_AWayLeadsBackToTheHub()
        {
            // A little off the round numbers: a ray that starts right on a corner of the rail doesn't find it.
            const float Step = 0.5f, West = -40.07f, South = -52.07f;
            const int Wide = 180, Deep = 206;
            var height = new float[Wide, Deep];
            var firm = new bool[Wide, Deep];
            var inside = new bool[Wide, Deep];
            Vector2 At(Vector2Int cell) => new Vector2(West + cell.x * Step, South + cell.y * Step);
            for (int i = 0; i < Wide; i++)
            {
                for (int k = 0; k < Deep; k++)
                {
                    Vector2 at = At(new Vector2Int(i, k));
                    RaycastHit hit = Ground(at.x, at.y);
                    height[i, k] = hit.point.y;
                    firm[i, k] = Vector3.Angle(hit.normal, Vector3.up) < Holds;
                }
            }

            Vector2Int hub = new Vector2Int(Mathf.RoundToInt(-West / Step), Mathf.RoundToInt(-South / Step));
            Vector2Int[] beside = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

            // Everything the rail runs round. Where it doesn't hold, the way out is told.
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            int all = Flood(hub, inside, (from, to) =>
            {
                Vector2 a = At(from), b = At(to);
                return Rail(a, (b - a).normalized, Mathf.Max(height[from.x, from.y], height[to.x, to.y]) + 0.5f, Step) >= Step;
            });
            var way = new List<string>();
            for (Vector2Int at = Vector2Int.zero; inside[0, 0] && at != hub; at = cameFrom[at])
            {
                Vector2 here = At(at);
                float ahead = Rail(here, (At(cameFrom[at]) - here).normalized, height[at.x, at.y] + 0.5f, 3f);
                way.Add($"({here.x:0.#}, {here.y:0.#}) at {height[at.x, at.y]:0.0}{(ahead < 3f ? $" rail in {ahead:0.0}" : "")}");
            }

            Assert.That(all * Step * Step, Is.InRange(4500f, 6500f), $"The size of the valley (square metres); the way out, backwards: {string.Join("; ", way)}");
            cameFrom.Clear();

            // Backwards from the hub: where one could have come from.
            var back = new bool[Wide, Deep];
            Flood(hub, back, (to, from) => inside[from.x, from.y] && height[to.x, to.y] - height[from.x, from.y] < (firm[from.x, from.y] ? Jump : 0.05f));
            var lost = new List<string>();
            for (int i = 0; i < Wide; i++)
            {
                for (int k = 0; k < Deep; k++)
                {
                    if (inside[i, k] && !back[i, k])
                    {
                        lost.Add($"{At(new Vector2Int(i, k))} at {height[i, k]:0.0} m");
                    }
                }
            }

            Assert.That(lost, Is.Empty, $"{lost.Count} places nobody gets back from, such as {string.Join(", ", lost.Take(8))}");

            int Flood(Vector2Int start, bool[,] reached, Func<Vector2Int, Vector2Int, bool> passes)
            {
                var open = new Queue<Vector2Int>();
                open.Enqueue(start);
                reached[start.x, start.y] = true;
                int count = 0;
                while (open.Count > 0)
                {
                    Vector2Int one = open.Dequeue();
                    count++;
                    foreach (Vector2Int side in beside)
                    {
                        Vector2Int next = one + side;
                        if (next.x >= 0 && next.y >= 0 && next.x < Wide && next.y < Deep && !reached[next.x, next.y] && passes(one, next))
                        {
                            reached[next.x, next.y] = true;
                            cameFrom[next] = one;
                            open.Enqueue(next);
                        }
                    }
                }

                return count;
            }
        }

        // ---- The looks -----------------------------------------------------------------------------------------------------

        [Test]
        public void EverythingOfTheLand_IsPainted()
        {
            Transform land = _scene.GetRootGameObjects().Single(root => root.name == TrainingGroundSceneBuilder.LandName).transform;
            string[] plain = land.GetComponentsInChildren<Renderer>(true)
                .Where(one => one.sharedMaterials.Any(material => material == null || AssetDatabase.GetAssetPath(material).EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)))
                .Select(one => one.name).Distinct().ToArray();
            Assert.That(plain, Is.Empty, string.Join(", ", plain));
        }

        [Test]
        public void TheLand_StaysWithinItsBudget()
        {
            Transform land = _scene.GetRootGameObjects().Single(root => root.name == TrainingGroundSceneBuilder.LandName).transform;
            long triangles = land.Cast<Transform>().Where(part => part.name.StartsWith("TG_")).SelectMany(part => part.GetComponentsInChildren<MeshFilter>()).Sum(part => (long)part.sharedMesh.GetIndexCount(0) / 3);
            Assert.That(triangles, Is.LessThan(250000));
        }

        // ---- Measuring -----------------------------------------------------------------------------------------------------

        static Vector2 Toward(float bearing) => new Vector2(Mathf.Cos(bearing * Mathf.Deg2Rad), Mathf.Sin(bearing * Mathf.Deg2Rad));

        float Height(float x, float z) => Ground(x, z).point.y;

        RaycastHit Ground(float x, float z)
        {
            RaycastHit best = default;
            bool any = false;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 60f, z), Vector3.down, 90f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (_ground.Contains(hit.collider) && (!any || hit.point.y > best.point.y))
                {
                    best = hit;
                    any = true;
                }
            }

            Assert.That(any, Is.True, $"There is no ground at ({x}, {z}).");
            return best;
        }

        /// <summary>How far it is to the rail from a place at this height; no more than the reach.</summary>
        float Rail(Vector2 from, Vector2 toward, float height, float reach)
        {
            var ray = new Ray(new Vector3(from.x, height, from.y), new Vector3(toward.x, 0f, toward.y));
            float least = reach;
            foreach (Collider part in _rail)
            {
                if (part.Raycast(ray, out RaycastHit hit, reach))
                {
                    least = Mathf.Min(least, hit.distance);
                }
            }

            return least;
        }
    }
}
