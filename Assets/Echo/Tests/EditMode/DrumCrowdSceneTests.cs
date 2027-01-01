using System;
using System.Linq;
using Echo.Bosses;
using Echo.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Echo.Tests.EditMode
{
    /// <summary>The stands of the Muster Ground as they were built (Echo.Editor.MusterGroundSceneBuilder.Build).</summary>
    public class DrumCrowdSceneTests
    {
        Scene _scene;

        [OneTimeSetUp]
        public void Open() => _scene = EditorSceneManager.OpenScene(MusterGroundSceneBuilder.ScenePath, OpenSceneMode.Additive);

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.CloseScene(_scene, removeScene: true);

        T Only<T>() where T : Component => _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

        Renderer People => (Renderer)new SerializedObject(Only<DrumCrowd>()).FindProperty("_people").objectReferenceValue;

        [Test]
        public void EveryReferenceIsSet()
        {
            foreach (MonoBehaviour part in new MonoBehaviour[] { Only<DrumCrowd>(), Only<DrumMusic>() })
            {
                SerializedProperty property = new SerializedObject(part).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        Assert.That(property.objectReferenceValue, Is.Not.Null, $"{part.GetType().Name}.{property.propertyPath}");
                    }
                }
            }

            Assert.That(new SerializedObject(Only<DrumMusic>()).FindProperty("_marches").arraySize, Is.EqualTo(3), "one for each part of the fight");
        }

        [Test]
        public void TheCrowdIsOneMeshInOneMaterialWithoutAShadow()
        {
            Renderer people = People;
            Assert.That(people.sharedMaterials.Select(material => material.shader.name), Is.EqualTo(new[] { "Echo/Crowd" }));
            Assert.That(people.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(GameObjectUtility.GetStaticEditorFlags(people.gameObject) & StaticEditorFlags.BatchingStatic, Is.EqualTo((StaticEditorFlags)0), "its points are read as they are");
            Assert.That(people.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3, Is.LessThan(90000));
        }

        /// <summary>The shader reads a figure's feet from the mesh, in metres; an import that turned or dropped a channel would tear them all apart.</summary>
        [Test]
        public void EveryPointStandsNearItsOwnFeet()
        {
            var filter = People.GetComponent<MeshFilter>();
            Vector3[] points = filter.sharedMesh.vertices;
            Vector2[] feet = filter.sharedMesh.uv, stands = filter.sharedMesh.uv2, who = filter.sharedMesh.uv3;
            Color[] shades = filter.sharedMesh.colors;
            Assert.That(points, Is.Not.Empty);
            Assert.That(new[] { feet.Length, stands.Length, who.Length, shades.Length }, Is.All.EqualTo(points.Length));
            float aside = 0f, low = 0f, high = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 off = filter.transform.TransformPoint(points[i]) - new Vector3(feet[i].x, stands[i].x, feet[i].y);
                aside = Mathf.Max(aside, new Vector2(off.x, off.z).magnitude);
                low = Mathf.Min(low, off.y);
                high = Mathf.Max(high, off.y);
            }

            Assert.That(aside, Is.LessThan(0.75f));
            Assert.That(low, Is.GreaterThan(-0.05f));
            Assert.That(high, Is.InRange(1.7f, 2.1f));
            Assert.That(stands.Min(one => one.y), Is.GreaterThan(0.6f), "size");
            Assert.That(stands.Max(one => one.y), Is.LessThan(1.1f), "size");
            Assert.That(who.Select(one => (int)Math.Round(one.y)).Distinct(), Is.EquivalentTo(new[] { -1, 0, 1 }), "left arm, body, right arm");
            Assert.That(shades.Average(shade => shade.r), Is.EqualTo(0.5f).Within(0.03f), "evenly many go over at any time");
            Assert.That(feet.Distinct().Count(), Is.InRange(250, 400), "people");
        }

        [Test]
        public void NobodyStandsWherePlayersWalk()
        {
            float nearest = People.GetComponent<MeshFilter>().sharedMesh.uv.Min(one => one.magnitude);
            Assert.That(nearest, Is.GreaterThan(Only<DrumCaptain>().Radius + 1f));
        }
    }
}
