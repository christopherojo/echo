using System.Collections.Generic;
using System.Linq;
using Echo.Arena;
using Echo.Bosses;
using Echo.Editor;
using Echo.Enemies;
using Echo.Session;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Tests.EditMode
{
    /// <summary>The bosses and the small foes that can be called onto open round ground: who is among them, and what their builder makes.</summary>
    public class BossGuestsTests
    {
        const float Step = 1f / 60f;

        // ---- a visit ----------------------------------------------------------------------------------------------------

        [Test]
        public void AVisit_Comes_Fights_Falls_AndIsGone()
        {
            var visit = new GuestVisit(1f, 2f);
            Assert.That(visit.IsHere, Is.False);
            Assert.That(visit.Come(), Is.True);
            Assert.That(visit.Come(), Is.False, "It is here already.");
            Assert.That(visit.Tick(0.6f, beaten: false), Is.False);
            Assert.That(visit.Tick(0.6f, beaten: false), Is.True);
            Assert.That(visit.Stage, Is.EqualTo(GuestStage.Fighting));
            Assert.That(visit.Tick(60f, beaten: false), Is.False, "It fights for as long as it takes.");
            Assert.That(visit.IsBeaten, Is.False);
            Assert.That(visit.Tick(Step, beaten: true), Is.True);
            Assert.That((visit.Stage, visit.IsBeaten, visit.IsHere), Is.EqualTo((GuestStage.Falling, true, true)));
            Assert.That(visit.Tick(2.1f, beaten: true), Is.True);
            Assert.That((visit.Stage, visit.IsBeaten, visit.IsHere), Is.EqualTo((GuestStage.Away, true, false)), "Gone, and it stays beaten until it is called again.");
            Assert.That(visit.Come(), Is.True);
            Assert.That(visit.IsBeaten, Is.False);
        }

        [Test]
        public void AVisitCutShort_IsNoVictory()
        {
            var visit = new GuestVisit(1f, 2f);
            Assert.That(visit.Leave(), Is.False, "Nobody is here.");
            visit.Come();
            visit.Tick(1.1f, beaten: false);
            Assert.That(visit.Leave(), Is.True);
            Assert.That((visit.IsHere, visit.IsBeaten), Is.EqualTo((false, false)));
            Assert.That(visit.Tick(5f, beaten: true), Is.False, "Nothing happens to one who isn't here.");
        }

        // ---- the small foes ---------------------------------------------------------------------------------------------

        static IEnumerable<Enemy> EveryFoe() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Echo/Prefabs" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(prefab => prefab.TryGetComponent(out Enemy _) && !BossGuestBuilder.NoFoes.Contains(prefab.name))
            .Select(prefab => prefab.GetComponent<Enemy>());

        [Test]
        public void EveryFoeThereIs_IsOnTheList_Once()
        {
            IReadOnlyList<FoeList.Foe> foes = BossGuestBuilder.Foes().Foes;
            Assert.That(foes.Select(foe => foe.Prefab), Has.None.Null);
            Assert.That(foes.Select(foe => foe.Prefab.name), Is.EquivalentTo(EveryFoe().Select(prefab => prefab.name)));
            Assert.That(foes.Select(foe => foe.Name), Has.None.Null.And.None.Empty.And.Unique);
        }

        [Test]
        public void TheFoes_BeginEasy_AndTheHardestComeLate()
        {
            IReadOnlyList<FoeList.Foe> foes = BossGuestBuilder.Foes().Foes;
            Assert.That(foes.Count(foe => foe.FromWave == 1 && foe.Weight == 1 && !foe.Shoots), Is.GreaterThanOrEqualTo(2), "Two kinds for the very first wave.");
            Assert.That(foes.Count(foe => foe.FromWave <= 3), Is.GreaterThanOrEqualTo(4));
            foreach (FoeList.Foe foe in foes)
            {
                Assert.That(foe.Weight, Is.InRange(1, 4), foe.Name);
                Assert.That(foe.FromWave, foe.Weight == 4 ? Is.GreaterThanOrEqualTo(12) : Is.GreaterThanOrEqualTo(1), foe.Name);
                Assert.That(foe.Shoots, Is.EqualTo(foe.Prefab.Config is RangedEnemyConfig), $"{foe.Name}: whoever throws or shoots is one of those there may be only two of.");
                if (FoeList.IsRooted(foe.Prefab))
                {
                    Assert.That(foe.Most, Is.InRange(1, 2), $"{foe.Name} can't make room for others of its kind.");
                }
            }
        }

        [Test]
        public void TheList_KeepsWhatSomebodyHasTuned()
        {
            FoeList list = BossGuestBuilder.Foes();
            FoeList.Foe first = list.Foes[0];
            (int count, int wave, string name) = (list.Foes.Count, first.FromWave, first.Name);
            try
            {
                first.FromWave = 7;
                first.Name = "Somebody";
                BossGuestBuilder.Foes();
                Assert.That((list.Foes.Count, list.Foes[0].FromWave, list.Foes[0].Name), Is.EqualTo((count, 7, "Somebody")));
            }
            finally
            {
                list.Foes[0].FromWave = wave;
                list.Foes[0].Name = name;
                EditorUtility.SetDirty(list);
                AssetDatabase.SaveAssetIfDirty(list);
            }
        }

        // ---- the bosses -------------------------------------------------------------------------------------------------

        [Test]
        public void TheBuilder_MakesEveryGuest_Unseen_WhereverTheGroundIs()
        {
            // The tests begin in a scene that was never saved, and beside such a one there can't be another.
            Scene before = SceneManager.GetActiveScene();
            bool alone = string.IsNullOrEmpty(before.path);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, alone ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var land = new GameObject("Land");
                var hud = new GameObject("HUD", typeof(RectTransform));
                var party = new GameObject("Party").AddComponent<PlayerJoinManager>();
                var middle = new Vector3(0f, -1f, -31f);
                BossGuests guests = BossGuestBuilder.Build(land.transform, middle, 14f, party, hud);

                Assert.That(guests.All.Select(guest => guest.Title), Is.EqualTo(new[]
                {
                    "Mill Hare", "Bulwark", "Customs Machine", "Guard-lord", "Belfry Stag", "Drum Captain", "Clockhorn Ram", "Kiln Pangolin", "Valley Hounds", "The Double",
                }), "In the order of the journey.");
                Assert.That(guests.Here, Is.Null);
                Assert.That(guests.GetComponentsInChildren<Renderer>(), Is.Empty, "None is seen.");
                Assert.That(guests.GetComponentsInChildren<Collider>(), Is.Empty, "Nor can anybody run into one.");
                Assert.That(hud.GetComponentsInChildren<UnityEngine.UI.Graphic>(), Is.Empty, "No bar is shown.");
                Assert.That(scene.GetRootGameObjects().Select(root => root.name), Is.EquivalentTo(new[] { "Land", "HUD", "Party" }), "All of it lies with the guests.");
                foreach (BossGuest guest in guests.All.Cast<BossGuest>())
                {
                    var rig = (GameObject)new SerializedObject(guest).FindProperty("_rig").objectReferenceValue;
                    Assert.That(rig.activeSelf, Is.False, guest.Title);
                    Assert.That(guest.Body.position, Is.EqualTo(middle), guest.Title);
                    foreach (Collider solid in rig.GetComponentsInChildren<Collider>(true).Where(one => one.transform.position != Vector3.zero))
                    {
                        Vector3 off = solid.transform.position - middle;
                        Assert.That(new Vector2(off.x, off.z).magnitude, Is.LessThan(14f), $"{guest.Title}: {solid.name} stands on the floor.");
                    }
                }
            }
            finally
            {
                if (alone)
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
                else
                {
                    SceneManager.SetActiveScene(before);
                    EditorSceneManager.CloseScene(scene, removeScene: true);
                }
            }
        }

        // ---- away from home ---------------------------------------------------------------------------------------------

        static List<BossTarget> Players(params Vector3[] at) => at.Select((place, i) => new BossTarget(i, place, true)).ToList();

        [Test]
        public void TheRam_OnOpenGround_NeverLeavesForASlope_AndStillGetsItsBoulders()
        {
            var config = ScriptableObject.CreateInstance<RamConfig>();
            try
            {
                var court = new RamCourt(Vector2.zero, 13.7f, new[] { new Vector2(-7.4f, -3.8f), new Vector2(7.9f, -4.8f), new Vector2(0.5f, 6.6f) }, new[] { 2.7f, 2.7f, 2.7f }, new[] { 12f, -14f, 3f });
                var brain = new RamBrain(config, court, new Vector2(0f, 14f), 0f) { StaysDown = true, Together = true };
                brain.Reset();
                Assert.That(court.StandingWalls, Is.Zero, "Nobody has built a wall there.");
                brain.HealthLeft = 1f;
                brain.Begin();
                List<BossTarget> players = Players(new Vector3(0f, 0f, -9f), new Vector3(5f, 0f, -8f));
                var called = 0;
                var most = 0;
                for (float t = 0f; t < 80f; t += Step)
                {
                    brain.HealthLeft = t < 25f ? 1f : t < 50f ? 0.5f : 0.2f;
                    brain.Tick(Step, players);
                    called += brain.Events.Count(one => one.Kind == RamEventKind.BouldersCalled);
                    most = Mathf.Max(most, court.StandingWalls);
                    Assert.That(brain.Phase, Is.Not.EqualTo(RamPhase.Leave).And.Not.EqualTo(RamPhase.Above), $"At {t:F1} s");
                    Assert.That(brain.Position.magnitude, Is.LessThan(14.5f), $"At {t:F1} s");
                }

                Assert.That(brain.Stage, Is.EqualTo(config.Stages.Length));
                Assert.That(brain.Avalanches, Is.EqualTo(brain.Stage), "It has gone on as if each had come down.");
                Assert.That(called, Is.GreaterThanOrEqualTo(2));
                Assert.That(most, Is.EqualTo(court.Walls), "They have fallen, and it can run into them.");
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void TheLord_WithoutBells_RaisesNoWard_AndGrowsHarderAllTheSame()
        {
            var config = ScriptableObject.CreateInstance<GuardLordConfig>();
            try
            {
                var brain = new GuardLordBrain(config, Rect.MinMaxRect(-9f, -9f, 9f, 9f), Vector3.zero, Vector3.back) { HasBells = false };
                brain.Begin();
                List<BossTarget> players = Players(new Vector3(0f, 0f, -5f));
                for (float t = 0f; t < 60f; t += Step)
                {
                    brain.ResolveLeft = Mathf.Lerp(1f, 0.05f, t / 45f);
                    brain.Tick(Step, players);
                    Assert.That(brain.Phase, Is.Not.EqualTo(LordPhase.Ward), $"At {t:F1} s");
                }

                Assert.That(brain.Stage, Is.EqualTo(config.Stages.Length));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
