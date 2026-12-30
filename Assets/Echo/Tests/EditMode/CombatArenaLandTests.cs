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
    /// <summary>The combat arena's land as it was built, held against what the fight on it counts on: where one can stand, walk and climb.</summary>
    public class CombatArenaLandTests
    {
        /// <summary>The floor, and how far out the unseen rail runs (m).</summary>
        const float Radius = 14f, Rail = 24.3f;

        /// <summary>What a player's jump clears with something to spare (m), and what a foe can still walk up (degrees).</summary>
        const float Jump = 1.35f, Steepest = 25f;

        /// <summary>How finely the land is felt (m).</summary>
        const float Cell = 0.5f;

        static readonly Vector2 Hollow = new Vector2(0f, -20f);
        static readonly Vector2[] Mouths = { new Vector2(-20f, 8f), new Vector2(20f, 8f), new Vector2(-20f, -7f), new Vector2(20f, -7f), new Vector2(-9f, 21f), new Vector2(9f, 21f) };
        static readonly Vector2[] Stones =
        {
            new Vector2(0f, 0f), new Vector2(-7f, 5f), new Vector2(7f, 5f), new Vector2(-8f, -4f), new Vector2(8f, -4f), new Vector2(0f, 9.5f), new Vector2(-4.4f, -9.4f), new Vector2(4.4f, -9.4f),
        };

        Scene _scene;
        Transform _land;
        Collider[] _ground, _raised;

        [OneTimeSetUp]
        public void Open()
        {
            if (!File.Exists(CombatArenaSceneBuilder.ScenePath))
            {
                Assert.Ignore("The combat arena hasn't been built yet (Echo.Editor.CombatArenaSceneBuilder.Build).");
            }

            _scene = EditorSceneManager.OpenScene(CombatArenaSceneBuilder.ScenePath, OpenSceneMode.Additive);
            _land = _scene.GetRootGameObjects().Single(root => root.name == CombatArenaSceneBuilder.LandName).transform;
            _ground = _land.Find("AR_Land").GetComponentsInChildren<Collider>();
            _raised = new[] { "AR_Land_Arch", "AR_Land_Seats" }.SelectMany(module => _land.Find(module).GetComponentsInChildren<Collider>()).ToArray();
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

        /// <summary>The highest of these at a place, or null where there is none.</summary>
        static float? Height(IEnumerable<Collider> of, float x, float z)
        {
            float? best = null;
            foreach (Collider one in of)
            {
                if (one.Raycast(new Ray(new Vector3(x, 40f, z), Vector3.down), out RaycastHit hit, 80f) && (best == null || hit.point.y > best))
                {
                    best = hit.point.y;
                }
            }

            return best;
        }

        float Ground(Vector2 at)
        {
            float? height = Height(_ground, at.x, at.y);
            Assert.That(height, Is.Not.Null, $"There is no ground at {at}.");
            return height.Value;
        }

        [Test]
        public void TheFloor_IsFlat()
        {
            var bumps = new List<string>();
            for (float x = -Radius; x <= Radius; x += Cell)
            {
                for (float z = -Radius; z <= Radius; z += Cell)
                {
                    var at = new Vector2(x, z);
                    if (at.magnitude <= Radius && Mathf.Abs(Ground(at)) > 0.02f)
                    {
                        bumps.Add($"{at}: {Ground(at):0.000}");
                    }
                }
            }

            Assert.That(bumps, Is.Empty, string.Join(", ", bumps));
        }

        [Test]
        public void EveryWayToTheFloor_CanBeWalkedByAFoe([NUnit.Framework.Range(0, 6)] int which)
        {
            // Six mouths, and the hollow the party comes from. Four metres wide, straight to the middle.
            Vector2 from = which < Mouths.Length ? Mouths[which] : Hollow, inward = -from.normalized, aside = new Vector2(-inward.y, inward.x);
            float most = Mathf.Tan(Steepest * Mathf.Deg2Rad) * Cell;
            foreach (float side in new[] { -2f, -1f, 0f, 1f, 2f })
            {
                float last = Ground(from + aside * side);
                Assert.That(last, Is.InRange(-0.05f, 0.65f), "A mouth lies hardly higher than the floor.");
                for (float gone = Cell; gone <= from.magnitude - Radius + 1f; gone += Cell)
                {
                    Vector2 at = from + aside * side + inward * gone;
                    float here = Ground(at);
                    Assert.That(Mathf.Abs(here - last), Is.LessThanOrEqualTo(most), $"Too steep at {at}.");
                    last = here;
                    if (Mathf.Abs(side) > 1f)
                    {
                        continue;
                    }

                    // Nothing in the way, and room for a tall one's head under the arches.
                    Vector3 foot = new Vector3(at.x, here, at.y);
                    Collider[] hit = Physics.OverlapCapsule(foot + Vector3.up * 0.95f, foot + Vector3.up * 1.9f, 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    Assert.That(hit.Where(one => one.transform.IsChildOf(_land)).Select(one => one.name), Is.Empty, $"Something stands in the way at {at}.");
                }
            }
        }

        [Test]
        public void EveryTerrace_CanBeReached()
        {
            // Water that flows uphill as far as somebody can jump: whatever stays dry can't be reached.
            int half = Mathf.FloorToInt((Rail - 0.8f) / Cell);
            var heights = new Dictionary<(int, int), float>();
            for (int i = -half; i <= half; i++)
            {
                for (int j = -half; j <= half; j++)
                {
                    float x = i * Cell, z = j * Cell;
                    if (new Vector2(x, z).magnitude <= Rail - 0.8f)
                    {
                        heights[(i, j)] = Mathf.Max(Ground(new Vector2(x, z)), Height(_raised, x, z) ?? float.MinValue);
                    }
                }
            }

            var start = (0, Mathf.RoundToInt(Hollow.y / Cell));
            var reached = new HashSet<(int, int)> { start };
            var open = new Queue<(int, int)>(reached);
            while (open.Count > 0)
            {
                (int i, int j) = open.Dequeue();
                foreach ((int, int) next in new[] { (i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1) })
                {
                    if (heights.TryGetValue(next, out float up) && up - heights[(i, j)] <= Jump && reached.Add(next))
                    {
                        open.Enqueue(next);
                    }
                }
            }

            foreach (float terrace in new[] { 1.2f, 2.4f, 3.4f })
            {
                (int, int)[] cells = heights.Where(cell => Mathf.Abs(cell.Value - terrace) < 0.2f).Select(cell => cell.Key).ToArray();
                Assert.That(cells.Length * Cell * Cell, Is.GreaterThan(15f), $"Hardly anything is {terrace} m high.");
                (int, int)[] dry = cells.Where(cell => !reached.Contains(cell)).ToArray();
                Assert.That(dry, Is.Empty, $"{terrace} m, can't be reached: " + string.Join(", ", dry.Select(cell => $"({cell.Item1 * Cell}, {cell.Item2 * Cell})")));
            }
        }

        [Test]
        public void TheEightStones_LieLevelWithTheFloor_AndCanMove([NUnit.Framework.Range(1, 8)] int number)
        {
            Transform stone = _land.Find($"AR_Stone{number}");
            Assert.That(stone, Is.Not.Null, $"AR_Stone{number} is missing.");
            Vector2 place = Stones[number - 1];
            Assert.That(Vector3.Distance(stone.position, new Vector3(place.x, 0f, place.y)), Is.LessThan(0.05f), "It lies somewhere else.");

            var solid = stone.GetComponentInChildren<MeshCollider>();
            Assert.That(solid, Is.Not.Null, "One has to be able to stand on it.");
            foreach (Bounds bounds in new[] { solid.bounds, stone.GetComponentInChildren<Renderer>().bounds })
            {
                Assert.That(bounds.max.y, Is.EqualTo(0f).Within(0.02f), "Its top is level with the floor.");
                Assert.That(bounds.min.y, Is.LessThan(-3f), "It has to reach the ground when it has risen.");
                Assert.That(Mathf.Max(bounds.size.x, bounds.size.z), Is.InRange(2.7f, 3.7f));
            }

            foreach (Transform part in stone.GetComponentsInChildren<Transform>(true))
            {
                Assert.That(GameObjectUtility.GetStaticEditorFlags(part.gameObject) & StaticEditorFlags.BatchingStatic, Is.EqualTo((StaticEditorFlags)0), $"{part.name} is baked into the land.");
            }
        }

        [Test]
        public void TheRail_IsClosedAllRound()
        {
            Collider[] rail = _land.Find("AR_Rail").GetComponentsInChildren<Collider>();
            Assert.That(_land.Find("AR_Rail").GetComponentsInChildren<Renderer>().Any(one => one.enabled), Is.False, "Nobody should see it.");
            var gaps = new List<string>();
            foreach (float height in new[] { 0.3f, 2f, 4.5f, 8f })
            {
                for (int angle = 0; angle < 360; angle++)
                {
                    var ray = new Ray(new Vector3(0f, height, 0f), Quaternion.Euler(0f, angle, 0f) * Vector3.forward);
                    if (!rail.Any(one => one.Raycast(ray, out RaycastHit hit, 60f) && Mathf.Abs(hit.distance - Rail) < 0.3f))
                    {
                        gaps.Add($"{angle} degrees, {height} m up");
                    }
                }
            }

            Assert.That(gaps, Is.Empty, string.Join(", ", gaps));
        }

        [Test]
        public void EverythingIsPainted()
        {
            string[] plain = _land.GetComponentsInChildren<Renderer>(true)
                .Where(one => one.sharedMaterials.Any(material => material == null || AssetDatabase.GetAssetPath(material).EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)))
                .Select(one => one.name).Distinct().ToArray();
            Assert.That(plain, Is.Empty, string.Join(", ", plain));
        }
    }
}
