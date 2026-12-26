using System.Linq;
using Echo.Editor;
using Echo.Tutorial;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>The ways round every boss's ground are shut by mist that one sees, not by a pane or a line.</summary>
    public class MistGateTests
    {
        static readonly object[] Grounds =
        {
            new object[] { WarFrontSceneBuilder.ScenePath, new[] { "Court Barrier" } },
            new object[] { SaltPansSceneBuilder.ScenePath, new[] { "Way Back", "Way On", "Crown Gate" } },
            new object[] { BuriedPassSceneBuilder.ScenePath, new[] { "Way Back", "Court Side" } },
            new object[] { AshforgeSceneBuilder.ScenePath, new[] { "Way Back", "Way On" } },
            new object[] { FenlightSceneBuilder.ScenePath, new[] { "Way Back", "Way On" } },
            new object[] { GreenwoodSceneBuilder.ScenePath, new[] { "Way Back", "Way On" } },
            new object[] { LostValleySceneBuilder.ScenePath, new[] { "Way Back", "Way On" } },
        };

        [TestCaseSource(nameof(Grounds))]
        public void TheWaysOfABossGround_AreShutByMist(string scene, string[] names)
        {
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            foreach (string name in names)
            {
                MistGate[] gates = Object.FindObjectsByType<MistGate>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(one => one.name == name).ToArray();
                Assert.That(gates, Has.Length.EqualTo(1), name);

                var solid = gates[0].GetComponent<BoxCollider>();
                Assert.That(solid != null && !solid.isTrigger && solid.size.y >= 3f, Is.True, $"{name} stops whoever walks or jumps into it.");

                MeshRenderer[] sheets = gates[0].GetComponentsInChildren<MeshRenderer>(true);
                Assert.That(sheets, Has.Length.InRange(2, 3), $"{name}: more than a pane, and few to draw.");
                Assert.That(sheets.Select(one => one.sharedMaterial).Distinct().Count(), Is.EqualTo(1), $"{name}: one material.");
                foreach (MeshRenderer sheet in sheets)
                {
                    Assert.That(sheet.sharedMaterial.shader.name, Is.EqualTo("Echo/Mist"), name);
                    Assert.That((GameObjectUtility.GetStaticEditorFlags(sheet.gameObject) & StaticEditorFlags.BatchingStatic) == 0, Is.True,
                        $"{name}: a sheet measures itself by its own size, which a static batch would take from it.");
                }
            }
        }
    }
}
