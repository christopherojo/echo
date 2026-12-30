using System.Collections.Generic;
using System.Linq;
using Echo.Editor;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Tests.EditMode
{
    /// <summary>The bridge that a winch brings out: the same part of it with each blow, one blow after the other, and it never goes back.</summary>
    public class BridgeHaulTests
    {
        const float HaulTime = 0.5f, Step = 0.01f;
        const int Rows = 6;

        BridgeHaul _haul;

        [SetUp]
        public void SetUp() => _haul = new BridgeHaul(3, HaulTime);

        void Wait(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                _haul.Tick(Step);
            }
        }

        [Test]
        public void EveryBlow_BringsTheSamePart()
        {
            for (int blow = 1; blow <= 3; blow++)
            {
                Assert.That(_haul.CanStrike, Is.True, $"Blow {blow}: the lever is up.");
                Assert.That(_haul.Strike(), Is.True);
                Assert.That(_haul.Strokes, Is.EqualTo(blow));
                Assert.That(_haul.IsMoving, Is.True);
                Assert.That(_haul.IsOut, Is.False);
                Wait(HaulTime + 0.05f);
                Assert.That(_haul.Out, Is.EqualTo(blow / 3f).Within(1e-4f));
                Assert.That(_haul.RowsLying(Rows), Is.EqualTo(blow * 2));
            }

            Assert.That(_haul.IsHauled && _haul.IsOut, Is.True);
            Assert.That(_haul.CanStrike, Is.False, "Nothing glows any more.");
            Assert.That(_haul.Strike(), Is.False);
        }

        [Test]
        public void WhileThePlanksRun_NoBlowCounts()
        {
            _haul.Strike();
            Wait(HaulTime * 0.5f);
            Assert.That(_haul.CanStrike, Is.False);
            Assert.That(_haul.Strike(), Is.False);
            Assert.That(_haul.Strokes, Is.EqualTo(1));
            Wait(HaulTime * 0.6f);
            Assert.That(_haul.CanStrike, Is.True, "Then the lever comes up again.");
        }

        [Test]
        public void WithoutABlow_NothingMoves()
        {
            Wait(5f);
            Assert.That(_haul.Out, Is.Zero);
            Assert.That(_haul.RowsLying(Rows), Is.Zero);
            Assert.That(_haul.CanStrike, Is.True);
        }

        [Test]
        public void TheRowsComeOneAfterTheOther_FromTheNearEnd()
        {
            _haul.HaulAll();
            Assert.That(_haul.IsHauled, Is.True, "No blow is missing,");
            Assert.That(_haul.IsOut, Is.False, "but it isn't there yet.");
            Assert.That(_haul.CanStrike, Is.False);
            int lying = 0;
            for (int i = 0; !_haul.IsOut; i++)
            {
                Assert.That(i, Is.LessThan(1000), "It comes to an end.");
                _haul.Tick(Step);
                Assert.That(_haul.RowsLying(Rows), Is.InRange(lying, lying + 1));
                lying = _haul.RowsLying(Rows);
                Assert.That(Enumerable.Range(0, Rows).Count(row => _haul.Row(row, Rows) > 0.001f && _haul.Row(row, Rows) < 0.999f), Is.LessThanOrEqualTo(1), "One at a time.");
                for (int row = 1; row < Rows; row++)
                {
                    Assert.That(_haul.Row(row, Rows), Is.LessThanOrEqualTo(_haul.Row(row - 1, Rows)));
                }
            }

            Assert.That(lying, Is.EqualTo(Rows));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        [TestCase(int.MaxValue)]
        public void FromASave_ItLiesThereAtOnce(int strokes)
        {
            _haul.Finish(strokes);
            int kept = Mathf.Min(3, strokes);
            Assert.That(_haul.Strokes, Is.EqualTo(kept));
            Assert.That(_haul.IsMoving, Is.False);
            Assert.That(_haul.RowsLying(Rows), Is.EqualTo(kept * 2));
            Assert.That(_haul.IsOut, Is.EqualTo(kept == 3));
            _haul.Finish(0);
            Assert.That(_haul.Strokes, Is.EqualTo(kept), "It never goes back.");
        }

        /// <summary>The road is open where the planks come, all of it, and the unseen block is as wide as what stands beside it.</summary>
        [Test]
        public void InTheStage_TheRoadHasAHole_AndThePlanksFillIt()
        {
            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                BridgeWinch winch = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BridgeWinch>(true)).Single();
                Transform land = scene.GetRootGameObjects().Single(root => root.name == AwakeningSceneBuilder.LandName).transform;
                Matrix4x4 here = winch.transform.worldToLocalMatrix;
                const float inside = 0.9f; // a slab may reach over the edge
                foreach (MeshFilter filter in land.GetComponentsInChildren<MeshFilter>().Where(filter => filter.sharedMesh != null && filter.TryGetComponent(out Renderer drawn) && drawn.enabled))
                {
                    if (!filter.GetComponent<Renderer>().bounds.Intersects(new Bounds(winch.transform.position, Vector3.one * 12f)))
                    {
                        continue;
                    }

                    Vector3[] at = System.Array.ConvertAll(filter.sharedMesh.vertices, (here * filter.transform.localToWorldMatrix).MultiplyPoint3x4);
                    int[] faces = filter.sharedMesh.triangles;
                    for (int i = 0; i < faces.Length; i += 3)
                    {
                        Vector3 middle = (at[faces[i]] + at[faces[i + 1]] + at[faces[i + 2]]) / 3f;
                        bool over = Mathf.Abs(middle.x) < 3f && middle.z > inside && middle.z < BridgeWinchBuilder.Length - inside && Mathf.Abs(middle.y) < 0.1f;
                        Assert.That(over, Is.False, $"{filter.name} still has some of its floor at {winch.transform.TransformPoint(middle)}.");
                    }
                }

                var planks = new List<Bounds>();
                foreach (MeshFilter filter in winch.GetComponentsInChildren<MeshFilter>(true).Where(filter => filter.name == "Plank"))
                {
                    var box = new Bounds(here.MultiplyPoint3x4(filter.transform.TransformPoint(filter.sharedMesh.vertices[0])), Vector3.zero);
                    foreach (Vector3 point in filter.sharedMesh.vertices)
                    {
                        box.Encapsulate(here.MultiplyPoint3x4(filter.transform.TransformPoint(point)));
                    }

                    planks.Add(box);
                }

                Assert.That(planks.Count, Is.EqualTo(12));
                Assert.That(planks.Min(box => box.min.z), Is.EqualTo(0f).Within(0.2f));
                Assert.That(planks.Max(box => box.max.z), Is.EqualTo(BridgeWinchBuilder.Length).Within(0.2f));
                Assert.That(planks.Min(box => box.min.x), Is.LessThan(-3.7f));
                Assert.That(planks.Max(box => box.max.x), Is.GreaterThan(3.7f));
                Assert.That(planks.Max(box => box.max.y), Is.InRange(-0.05f, 0.12f), "As high as the road.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }
    }
}
