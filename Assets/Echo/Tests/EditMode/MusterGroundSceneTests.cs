using System;
using System.Linq;
using Echo.Bosses;
using Echo.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echo.Tests.EditMode
{
    /// <summary>The Muster Ground as it was built: everything wired, painted and heard.</summary>
    public class MusterGroundSceneTests
    {
        Scene _scene;

        [OneTimeSetUp]
        public void Open() => _scene = EditorSceneManager.OpenScene(MusterGroundSceneBuilder.ScenePath, OpenSceneMode.Additive);

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.CloseScene(_scene, removeScene: true);

        T[] All<T>() where T : Component => _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        [TestCase(typeof(DrumCaptain))]
        [TestCase(typeof(DrumCaptainArena))]
        [TestCase(typeof(DrumCompany))]
        [TestCase(typeof(DrumGhost))]
        [TestCase(typeof(BeatCloth))]
        [TestCase(typeof(Echo.CameraRig.CameraOverlook))]
        [TestCase(typeof(Echo.Session.PlayerJoinManager))]
        public void EveryReferenceIsSet(Type type)
        {
            Component[] parts = All<MonoBehaviour>().Where(one => one != null && one.GetType() == type).ToArray<Component>();
            Assert.That(parts, Is.Not.Empty, $"The Muster Ground has no {type.Name}.");
            foreach (Component part in parts)
            {
                var serialized = new SerializedObject(part);
                SerializedProperty property = serialized.GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script")
                    {
                        Assert.That(property.objectReferenceValue, Is.Not.Null, $"{part.name}: {type.Name}.{property.propertyPath}");
                    }
                }
            }
        }

        [Test]
        public void EverythingIsPainted()
        {
            string[] plain = All<Renderer>().Where(one => one.sharedMaterials.Any(material => material == null || AssetDatabase.GetAssetPath(material).EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)))
                .Select(one => one.name).Distinct().ToArray();
            Assert.That(plain, Is.Empty, string.Join(", ", plain));
        }

        [Test]
        public void EverySoundIsThere()
        {
            var sounds = AssetDatabase.LoadAssetAtPath<DrumSounds>("Assets/Echo/Config/DrumCaptainSounds.asset");
            Assert.That(sounds.Voices.Select(voice => voice.Sound), Is.EquivalentTo(Enum.GetValues(typeof(DrumSound))));
            foreach (DrumSounds.Voice voice in sounds.Voices)
            {
                Assert.That(voice.Takes, Is.Not.Empty, voice.Sound.ToString());
                Assert.That(voice.Takes, Has.None.Null, voice.Sound.ToString());
            }
        }

        [Test]
        public void TheBanners_CanBeMoved()
        {
            BeatCloth cloth = All<BeatCloth>().Single(one => AssetDatabase.GetAssetPath(one.GetComponent<MeshFilter>().sharedMesh).EndsWith("MG_Cloth.fbx"));
            Mesh mesh = cloth.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.isReadable, Is.True);
            Assert.That(mesh.uv.Max(uv => uv.x), Is.GreaterThan(0.7f), "How loose each point is comes with the model.");
            Assert.That(GameObjectUtility.GetStaticEditorFlags(cloth.gameObject) & StaticEditorFlags.BatchingStatic, Is.EqualTo((StaticEditorFlags)0));
        }

        [Test]
        public void SheHasEveryTakeSheNeeds()
        {
            var clips = new SerializedObject(All<DrumCaptain>().Single()).FindProperty("_clips");
            string[] names = Enumerable.Range(0, clips.arraySize).Select(i => clips.GetArrayElementAtIndex(i).objectReferenceValue.name).Select(name => name.Substring(name.LastIndexOf('|') + 1)).ToArray();
            foreach (string take in new[]
            {
                "Tired", "Halt", "Face", "March", "Mark", "TripR", "TripL", "StrokeR", "StrokeL", "Downbeat", "Broadside", "Roll", "Slam", "AboutTurn", "AboutTurnL", "Call", "CallL",
                "Lost", "Reel", "Find", "Parried", "Knee", "Rise", "Stamp", "LetGo",
            })
            {
                Assert.That(names, Does.Contain(take));
            }
        }
    }
}
