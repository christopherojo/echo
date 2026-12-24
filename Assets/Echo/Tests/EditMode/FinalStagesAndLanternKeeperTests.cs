using System.Collections.Generic;
using System.Linq;
using Echo.Audio;
using Echo.Bosses;
using Echo.Editor;
using Echo.Level;
using Echo.Menus;
using Echo.Valley;
using Echo.Vfx;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Wave 8 Track 6 EditMode verification: LanternKeeperBrain multi-phase combat logic (Phase 1 pole sweeps/thrusts/slams,
    /// parry stagger openings, Phase 2 abyssal afterimages &amp; twin lantern waves, defeat), LostValley &amp; OldCapital scene
    /// integrity, campaign exits (Greenwood -&gt; LostValley -&gt; OldCapital -&gt; Finale), build scene registration,
    /// painted menu previews, and biome audio/VFX mappings.
    /// </summary>
    public sealed class FinalStagesAndLanternKeeperTests
    {
        static LanternKeeperConfig MakeConfig() => ScriptableObject.CreateInstance<LanternKeeperConfig>();

        static List<BossTarget> SingleTarget(Vector2 pos) => new List<BossTarget> { new BossTarget(0, new Vector3(pos.x, 1f, pos.y), true) };

        [Test]
        public void LanternKeeperBrain_BeginsInPhase1_AndCyclesMeasuredAttacks()
        {
            LanternKeeperConfig cfg = MakeConfig();
            try
            {
                var brain = new LanternKeeperBrain(cfg, new Vector2(0f, 198f), 17.5f);
                Assert.That(brain.Phase, Is.EqualTo(LanternKeeperPhase.Dormant));
                Assert.That(brain.Stage, Is.EqualTo(1));

                brain.Begin(playerCount: 2);
                Assert.That(brain.Phase, Is.EqualTo(LanternKeeperPhase.Entrance));
                Assert.That(brain.Together, Is.True);

                List<BossTarget> target = SingleTarget(brain.Position + new Vector2(0f, -2.5f));
                var seenPhases = new HashSet<LanternKeeperPhase>();
                for (int i = 0; i < 400; i++)
                {
                    brain.Tick(0.05f, target);
                    seenPhases.Add(brain.Phase);
                }

                Assert.That(brain.Stage, Is.EqualTo(1));
                Assert.That(seenPhases.Contains(LanternKeeperPhase.SweepStrike), Is.True, "Phase 1 must execute Lantern Sweep.");
                Assert.That(seenPhases.Contains(LanternKeeperPhase.ThrustStrike), Is.True, "Phase 1 must execute Staff Thrust.");
                Assert.That(seenPhases.Contains(LanternKeeperPhase.SlamStrike), Is.True, "Phase 1 must execute Radiant Lantern Slam.");
            }
            finally
            {
                Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void LanternKeeperBrain_ParryOpensBossWithBonusDamageMultiplier()
        {
            LanternKeeperConfig cfg = MakeConfig();
            try
            {
                var brain = new LanternKeeperBrain(cfg, Vector2.zero, 17.5f);
                brain.Begin(1);
                List<BossTarget> target = SingleTarget(brain.Position + new Vector2(0f, -2.2f));
                for (int i = 0; i < 70; i++)
                {
                    brain.Tick(0.05f, target);
                }

                Assert.That(brain.DamageShare(), Is.EqualTo(1f).Within(0.001f));
                brain.Parried();
                Assert.That(brain.Phase, Is.EqualTo(LanternKeeperPhase.Staggered));
                Assert.That(brain.IsOpen, Is.True);
                Assert.That(brain.DamageShare(), Is.EqualTo(cfg.OpenDamageMultiplier).Within(0.001f));

                // Stagger ends cleanly back into Stalk.
                for (int i = 0; i < 60; i++)
                {
                    brain.Tick(0.05f, target);
                }

                Assert.That(brain.Phase, Is.Not.EqualTo(LanternKeeperPhase.Staggered));
            }
            finally
            {
                Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void LanternKeeperBrain_Below55PercentEntersPhase2_WithTwinWavesAndAfterimages()
        {
            LanternKeeperConfig cfg = MakeConfig();
            try
            {
                var brain = new LanternKeeperBrain(cfg, new Vector2(0f, 198f), 17.5f);
                brain.Begin(2);
                List<BossTarget> closeTarget = SingleTarget(brain.Position + new Vector2(0f, -3.0f));
                for (int i = 0; i < 60; i++)
                {
                    brain.Tick(0.05f, closeTarget);
                }

                Assert.That(brain.Stage, Is.EqualTo(1));
                brain.NotifyHealth(0.50f);
                Assert.That(brain.Stage, Is.EqualTo(2));
                Assert.That(brain.Phase, Is.EqualTo(LanternKeeperPhase.PhaseShift));
                Assert.That(brain.IsInvulnerable, Is.True);

                bool sawWave = false;
                bool sawAfterimageSpawn = false;
                bool sawAfterimageStrike = false;

                for (int i = 0; i < 500; i++)
                {
                    brain.Tick(0.05f, closeTarget);
                    if (brain.Waves.Count >= 2)
                    {
                        sawWave = true;
                    }

                    foreach (LanternKeeperEvent ev in brain.Events)
                    {
                        if (ev.Kind == LanternKeeperEventKind.AfterimageSpawned)
                        {
                            sawAfterimageSpawn = true;
                        }
                        else if (ev.Kind == LanternKeeperEventKind.AfterimageStruck)
                        {
                            sawAfterimageStrike = true;
                        }
                    }
                }

                Assert.That(sawWave, Is.True, "Phase 2 must unleash twin lantern waves.");
                Assert.That(sawAfterimageSpawn, Is.True, "Phase 2 must spawn abyssal echo afterimages.");
                Assert.That(sawAfterimageStrike, Is.True, "Spawned afterimages must detonate after delay.");
            }
            finally
            {
                Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void LanternKeeperBrain_ZeroHealthDefeatsAndClearsHazards()
        {
            LanternKeeperConfig cfg = MakeConfig();
            try
            {
                var brain = new LanternKeeperBrain(cfg, Vector2.zero, 17.5f);
                brain.Begin(1);
                List<BossTarget> target = SingleTarget(new Vector2(0f, -10f));
                for (int i = 0; i < 60; i++)
                {
                    brain.Tick(0.05f, target);
                }

                brain.NotifyHealth(0.4f);
                for (int i = 0; i < 80; i++)
                {
                    brain.Tick(0.05f, target);
                }

                brain.NotifyHealth(0f);
                Assert.That(brain.IsDefeated, Is.True);
                Assert.That(brain.Phase, Is.EqualTo(LanternKeeperPhase.Defeated));
                Assert.That(brain.Waves, Is.Empty);
                Assert.That(brain.Afterimages, Is.Empty);
                Assert.That(brain.Events.Any(e => e.Kind == LanternKeeperEventKind.Defeated), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(cfg);
            }
        }

        [Test]
        public void CampaignFlow_LevelsPanel_BuildSettings_Audio_Vfx_AndStagePreviews_IncludeFinalStages()
        {
            Assert.That(LevelsPanel.Stages.Count, Is.EqualTo(10));
            Assert.That(LevelsPanel.Stages[8].Scene, Is.EqualTo(SceneNames.LostValley));
            Assert.That(LevelsPanel.Stages[9].Scene, Is.EqualTo(SceneNames.OldCapital));

            string[] buildPaths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Assert.That(buildPaths, Does.Contain(LostValleySceneBuilder.ScenePath));
            Assert.That(buildPaths, Does.Contain(OldCapitalSceneBuilder.ScenePath));

            Assert.That(Resources.Load<Texture2D>("Menus/Stages/LostValley"), Is.Not.Null, "LostValley stage preview missing.");
            Assert.That(Resources.Load<Texture2D>("Menus/Stages/OldCapital"), Is.Not.Null, "OldCapital stage preview missing.");

            Assert.That(AmbientBedLogic.ForScene(SceneNames.LostValley), Is.EqualTo(BiomeAmbienceKind.MeadowWind));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.OldCapital), Is.EqualTo(BiomeAmbienceKind.MarshNight));
            Assert.That(MusicState.TrackForScene(SceneNames.LostValley), Is.EqualTo(MusicTrack.Awakening));
            Assert.That(MusicState.TrackForScene(SceneNames.OldCapital), Is.EqualTo(MusicTrack.Dusk));

            BiomeAtmosphereProfile lvAtmo = BiomeAtmosphereProfile.ForScene(SceneNames.LostValley);
            BiomeAtmosphereProfile ocAtmo = BiomeAtmosphereProfile.ForScene(SceneNames.OldCapital);
            Assert.That(lvAtmo.TotalMaxParticles, Is.InRange(BiomeAtmosphereProfile.MinBudgetParticles, BiomeAtmosphereProfile.MaxBudgetParticles));
            Assert.That(ocAtmo.TotalMaxParticles, Is.InRange(BiomeAtmosphereProfile.MinBudgetParticles, BiomeAtmosphereProfile.MaxBudgetParticles));

            Assert.That(SunShaftRig.ProfileForScene(SceneNames.LostValley).Alpha, Is.LessThanOrEqualTo(SunShaftRig.MaxSafeAlpha));
            Assert.That(SunShaftRig.ProfileForScene(SceneNames.OldCapital).Alpha, Is.LessThanOrEqualTo(SunShaftRig.MaxSafeAlpha));
        }

        [Test]
        public void Greenwood_LostValley_And_OldCapital_ScenesAreWiredEndToEnd()
        {
            // 1. Greenwood exit points to LostValley.
            EditorSceneManager.OpenScene(GreenwoodSceneBuilder.ScenePath, OpenSceneMode.Single);
            StageExit greenwoodExit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(greenwoodExit, Is.Not.Null, "Greenwood must have a StageExit.");
            Assert.That(greenwoodExit.NextScene, Is.EqualTo(SceneNames.LostValley));

            // 2. LostValley integrity & exit -> OldCapital.
            EditorSceneManager.OpenScene(LostValleySceneBuilder.ScenePath, OpenSceneMode.Single);
            Assert.That(Object.FindAnyObjectByType<ValleyMorning>(), Is.Not.Null, "LostValley must have ValleyMorning.");
            Assert.That(Object.FindAnyObjectByType<HoundsHill>(), Is.Not.Null, "LostValley must have HoundsHill.");
            Assert.That(Object.FindAnyObjectByType<ValleyHounds>(), Is.Not.Null, "LostValley must have ValleyHounds.");
            StageExit valleyExit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(valleyExit, Is.Not.Null, "LostValley must have a StageExit.");
            Assert.That(valleyExit.NextScene, Is.EqualTo(SceneNames.OldCapital));

            // 3. OldCapital integrity, Lantern Keeper court, atmosphere, and finale exit.
            EditorSceneManager.OpenScene(OldCapitalSceneBuilder.ScenePath, OpenSceneMode.Single);
            Assert.That(GameObject.Find("Old Capital Land"), Is.Not.Null, "OldCapital must contain Old Capital Land.");
            Assert.That(Object.FindAnyObjectByType<LanternKeeper>(), Is.Not.Null, "OldCapital must contain LanternKeeper.");
            Assert.That(Object.FindAnyObjectByType<OldCapitalBossCourt>(), Is.Not.Null, "OldCapital must contain OldCapitalBossCourt.");
            Assert.That(Object.FindAnyObjectByType<LocalLampRig>(), Is.Not.Null, "OldCapital must contain LocalLampRig.");
            Assert.That(Object.FindAnyObjectByType<GorgeMist>(), Is.Not.Null, "OldCapital must contain GorgeMist.");
            Assert.That(Object.FindAnyObjectByType<CameraHaze>(), Is.Not.Null, "OldCapital must contain CameraHaze.");
            Assert.That(Object.FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length, Is.GreaterThanOrEqualTo(5));

            StageExit capitalExit = Object.FindAnyObjectByType<StageExit>();
            Assert.That(capitalExit, Is.Not.Null, "OldCapital must have a finale StageExit.");
            Assert.That(capitalExit.NextScene, Is.EqualTo(""));
            var exitSo = new SerializedObject(capitalExit);
            Assert.That(exitSo.FindProperty("_endText").stringValue, Is.EqualTo(OldCapitalSceneBuilder.FinaleMessage));
        }
    }
}
