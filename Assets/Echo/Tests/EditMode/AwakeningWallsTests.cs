using System.Linq;
using Echo.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Tests
{
    /// <summary>What holds a player in Awakening can be seen: the wall of the jump, and the hidden rail between the gardens.</summary>
    public class AwakeningWallsTests
    {
        [Test]
        public void WhatStopsAPlayer_CanBeSeen()
        {
            Scene scene = EditorSceneManager.OpenScene(AwakeningSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Transform land = scene.GetRootGameObjects().Single(root => root.name == AwakeningSceneBuilder.LandName).transform;
                Bounds wall = land.Find("WK_Hurdle").GetComponentInChildren<Renderer>().bounds;
                Rect solid = TutorialStretchBuilder.Hurdle;
                Assert.That(wall.min.x, Is.LessThan(solid.xMin + 0.1f), "The fallen wall is as wide as what one runs into.");
                Assert.That(wall.max.x, Is.GreaterThan(solid.xMax - 0.1f));
                Assert.That(wall.center.z, Is.EqualTo(solid.center.y).Within(0.3f));
                Assert.That(wall.max.y, Is.EqualTo(TutorialStretchBuilder.HurdleHeight).Within(0.35f), "And as high as one has to jump.");

                // Masonry, stones and blossom have no solids of their own; for this look they get some.
                foreach (MeshFilter filter in land.GetComponentsInChildren<MeshFilter>()
                             .Where(filter => new[] { "WK_Stone", "WK_Verge", "WK_Hedge" }.Any(name => filter.name.StartsWith(name) || filter.transform.parent.name.StartsWith(name))))
                {
                    if (!filter.TryGetComponent(out MeshCollider _))
                    {
                        filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                    }
                }

                Physics.SyncTransforms();
                Transform rail = land.Find("WK_Rail");
                // Straight on from the herb garden, the training ring and the water garden: there the way seemed to go on.
                foreach (Vector3 from in new[] { new Vector3(1.5f, 0.6f, 41f), new Vector3(2.5f, 0.6f, 59f), new Vector3(1f, 0.6f, 77f) })
                {
                    RaycastHit[] hits = Physics.RaycastAll(from, Vector3.forward, 8f);
                    Assert.That(hits.Any(hit => hit.collider.transform.IsChildOf(rail)), Is.True, $"The rail north of {from}.");
                    float stopped = hits.Where(hit => hit.collider.transform.IsChildOf(rail)).Min(hit => hit.distance);
                    Assert.That(hits.Any(hit => !hit.collider.transform.IsChildOf(rail) && hit.collider is MeshCollider && Mathf.Abs(hit.distance - stopped) < 1f), Is.True,
                        $"North of {from} one runs into something one can see.");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }
    }
}
