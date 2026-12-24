using Echo.Bosses;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>
    /// Verifies pure boss entrance reveal timing/skip/once-per-boss logic and all seven painted StageTravelConfig assets.
    /// </summary>
    public class StoryAndEntranceTests
    {
        static readonly string[] TravelConfigPaths =
        {
            "Assets/Echo/Config/WarFrontTravel.asset",
            "Assets/Echo/Config/SaltPansTravel.asset",
            "Assets/Echo/Config/HighmarchTravel.asset",
            "Assets/Echo/Config/BuriedPassTravel.asset",
            "Assets/Echo/Config/AshforgeTravel.asset",
            "Assets/Echo/Config/FenlightTravel.asset",
            "Assets/Echo/Config/GreenwoodTravel.asset",
        };

        [Test]
        public void BossEntranceState_PlaysOnce_FadesInAndOut_AndFinishesAtDuration()
        {
            var state = new BossEntranceState();

            Assert.That(state.HasPlayed, Is.False);
            Assert.That(state.IsActive, Is.False);
            Assert.That(state.LetterboxAlpha, Is.EqualTo(0f));
            Assert.That(state.TitleAlpha, Is.EqualTo(0f));
            Assert.That(state.CameraFocusWeight, Is.EqualTo(0f));

            Assert.That(state.TryBegin(), Is.True, "First encounter should start the entrance.");
            Assert.That(state.HasPlayed, Is.True);
            Assert.That(state.IsActive, Is.True);
            Assert.That(state.TryBegin(), Is.False, "Re-triggering while active must be ignored.");

            state.Tick(0.6f);
            Assert.That(state.IsActive, Is.True);
            Assert.That(state.LetterboxAlpha, Is.GreaterThan(0.95f), "Letterbox should be fully open mid-reveal.");
            Assert.That(state.TitleAlpha, Is.GreaterThan(0.95f), "Boss title should be fully visible mid-reveal.");
            Assert.That(state.CameraFocusWeight, Is.GreaterThan(0.95f), "Camera focus blend should peak mid-reveal.");

            state.Tick(1.0f);
            Assert.That(state.IsActive, Is.True);
            Assert.That(state.LetterboxAlpha, Is.LessThan(0.9f), "Letterbox should ease out near the end.");
            Assert.That(state.CameraFocusWeight, Is.LessThan(0.6f), "Camera focus should release smoothly back to players.");

            state.Tick(0.3f);
            Assert.That(state.IsActive, Is.False, "Entrance should complete after 1.8 s.");
            Assert.That(state.WasSkipped, Is.False);
            Assert.That(state.LetterboxAlpha, Is.EqualTo(0f));
            Assert.That(state.TitleAlpha, Is.EqualTo(0f));
            Assert.That(state.CameraFocusWeight, Is.EqualTo(0f));

            Assert.That(state.TryBegin(), Is.False, "Checkpoint retry after wipe must never replay the boss entrance.");
        }

        [Test]
        public void BossEntranceState_RespectsSkipDelay_ThenSkipsImmediately()
        {
            var state = new BossEntranceState();
            Assert.That(state.TryBegin(), Is.True);

            state.Tick(0.15f, skipPressed: true);
            Assert.That(state.IsActive, Is.True, "Skip input before 0.25 s must not prematurely cancel the reveal.");
            Assert.That(state.CanSkip, Is.False);
            Assert.That(state.TrySkip(), Is.False);

            state.Tick(0.12f, skipPressed: false);
            Assert.That(state.IsActive, Is.True);
            Assert.That(state.CanSkip, Is.True, "Skip should unlock at 0.25 s.");

            state.Tick(0.01f, skipPressed: true);
            Assert.That(state.IsActive, Is.False, "Pressing any action after 0.25 s should skip immediately.");
            Assert.That(state.WasSkipped, Is.True);
            Assert.That(state.LetterboxAlpha, Is.EqualTo(0f));
            Assert.That(state.CameraFocusWeight, Is.EqualTo(0f));
            Assert.That(state.TryBegin(), Is.False, "Skipped entrance still counts as played.");
        }

        [Test]
        public void AllSevenStageTravelConfigs_HaveValidPicture_Runners_AndRoadPath()
        {
            foreach (string path in TravelConfigPaths)
            {
                StageTravelConfig config = AssetDatabase.LoadAssetAtPath<StageTravelConfig>(path);
                Assert.That(config, Is.Not.Null, $"Expected StageTravelConfig at {path}.");
                Assert.That(config.Title, Is.Not.Null.And.Not.Empty, $"{path} should have a stage title.");
                Assert.That(config.Picture, Is.Not.Null, $"{path} should have a painted road Picture.");
                Assert.That(config.Picture.width, Is.GreaterThanOrEqualTo(960), $"{path} Picture should be full HD / high-res.");
                Assert.That(config.Runner, Is.Not.Null.And.Length.GreaterThanOrEqualTo(10), $"{path} should have all 10 runner frames.");
                for (int i = 0; i < config.Runner.Length; i++)
                {
                    Assert.That(config.Runner[i], Is.Not.Null, $"{path} Runner[{i}] must not be null.");
                }

                Assert.That(config.Path, Is.Not.Null.And.Length.GreaterThanOrEqualTo(4), $"{path} should have projected road waypoints.");
                for (int i = 0; i < config.Path.Length; i++)
                {
                    Vector3 pt = config.Path[i];
                    Assert.That(pt.x, Is.InRange(-0.05f, 1.05f), $"{path} Path[{i}].x out of picture bounds.");
                    Assert.That(pt.y, Is.InRange(-0.1f, 1.05f), $"{path} Path[{i}].y out of picture bounds.");
                    Assert.That(pt.z, Is.InRange(0.02f, 0.2f), $"{path} Path[{i}].z runner height out of range.");
                }

                Vector3 start = config.At(0f);
                Vector3 mid = config.At(0.5f);
                Vector3 end = config.At(1f);
                Assert.That(Vector2.Distance(start, end), Is.GreaterThan(0.15f), $"{path} road should span visibly across the map.");
                Assert.That(mid.z, Is.GreaterThan(0f));

                if (!path.EndsWith("WarFrontTravel.asset"))
                {
                    float spanX = Mathf.Abs(end.x - start.x);
                    Assert.That(spanX, Is.GreaterThanOrEqualTo(0.60f), $"{path} bespoke connecting road should span across the full frame (got {start.x:F3}..{end.x:F3}).");
                    Assert.That(start.x, Is.InRange(0.06f, 0.22f), $"{path} should start near the left exit landmark.");
                    Assert.That(end.x, Is.InRange(0.76f, 0.94f), $"{path} should end near the right entrance landmark.");
                }
            }
        }
    }
}
