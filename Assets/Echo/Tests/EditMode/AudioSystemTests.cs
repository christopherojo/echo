using System.Collections.Generic;
using Echo.Audio;
using Echo.Editor;
using Echo.Menus;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class AudioSystemTests
    {
        // ---- CueLimiter -----------------------------------------------------------------------------------------

        [Test]
        public void CueLimiter_BlocksWithinCooldown_AllowsAfterCooldown()
        {
            var limiter = new CueLimiter(defaultCooldown: 0.04f, maxVoicesPerCue: 4);

            Assert.That(limiter.TryAcquire(101, now: 1.00f, duration: 0.2f), Is.True);
            Assert.That(limiter.TryAcquire(101, now: 1.02f, duration: 0.2f), Is.False, "Duplicate co-op hit within 0.04 s should be suppressed.");
            Assert.That(limiter.TryAcquire(101, now: 1.045f, duration: 0.2f), Is.True, "Hit after cooldown should succeed.");
        }

        [Test]
        public void CueLimiter_CapsSimultaneousVoices_AndFreesOnExpiryOrRelease()
        {
            var limiter = new CueLimiter(defaultCooldown: 0.01f, maxVoicesPerCue: 2);

            Assert.That(limiter.TryAcquire(7, now: 0.00f, duration: 0.50f), Is.True);
            Assert.That(limiter.TryAcquire(7, now: 0.05f, duration: 0.50f), Is.True);
            Assert.That(limiter.ActiveVoices(7, now: 0.10f), Is.EqualTo(2));
            Assert.That(limiter.TryAcquire(7, now: 0.10f, duration: 0.50f), Is.False, "Third overlapping voice should be capped.");

            // Early manual stop frees one voice slot immediately.
            limiter.Release(7, now: 0.12f);
            Assert.That(limiter.ActiveVoices(7, now: 0.12f), Is.EqualTo(1));
            Assert.That(limiter.TryAcquire(7, now: 0.15f, duration: 0.20f), Is.True);

            // Once all durations expire, both slots are free again.
            Assert.That(limiter.ActiveVoices(7, now: 1.00f), Is.EqualTo(0));
            Assert.That(limiter.TryAcquire(7, now: 1.00f, duration: 0.20f), Is.True);
        }

        [Test]
        public void CueLimiter_TracksDistinctCuesIndependently()
        {
            var limiter = new CueLimiter(defaultCooldown: 0.10f, maxVoicesPerCue: 1);

            Assert.That(limiter.TryAcquire(1, now: 0f, duration: 0.5f), Is.True);
            Assert.That(limiter.TryAcquire(2, now: 0f, duration: 0.5f), Is.True);
            Assert.That(limiter.TryAcquire(1, now: 0.01f, duration: 0.5f), Is.False);
        }

        // ---- VariantPicker --------------------------------------------------------------------------------------

        [Test]
        public void VariantPicker_NeverRepeatsImmediately_ForMultipleVariants()
        {
            var picker = new VariantPicker(seed: 12345);
            var seen = new HashSet<int>();
            int previous = -1;

            for (int i = 0; i < 120; i++)
            {
                int next = picker.Next(3);
                Assert.That(next, Is.InRange(0, 2));
                Assert.That(next, Is.Not.EqualTo(previous), $"Repeated variant at draw {i}.");
                seen.Add(next);
                previous = next;
            }

            Assert.That(seen.Count, Is.EqualTo(3), "All 3 variants should appear.");
        }

        [Test]
        public void VariantPicker_AlternatesForTwoVariants_AndHandlesEdgeCounts()
        {
            var picker = new VariantPicker(seed: 7);
            int first = picker.Next(2);
            int second = picker.Next(2);
            int third = picker.Next(2);

            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(third, Is.EqualTo(first));

            picker.Reset();
            Assert.That(picker.LastIndex, Is.EqualTo(-1));
            Assert.That(picker.Next(1), Is.EqualTo(0));
            Assert.That(picker.Next(0), Is.EqualTo(-1));
        }

        // ---- AmbienceState --------------------------------------------------------------------------------------

        [Test]
        public void AmbienceState_MapsRegionsToExpectedBedsAndGulls()
        {
            Assert.That(AmbienceState.BedForScene(SceneNames.WarFront), Is.EqualTo(AmbienceBed.Harbour));
            Assert.That(AmbienceState.BedForScene(SceneNames.SaltPans), Is.EqualTo(AmbienceBed.Harbour));
            Assert.That(AmbienceState.BedForScene(SceneNames.Awakening), Is.EqualTo(AmbienceBed.UnderSalt));
            Assert.That(AmbienceState.BedForScene(SceneNames.Fenlight), Is.EqualTo(AmbienceBed.UnderSalt));
            Assert.That(AmbienceState.BedForScene(SceneNames.Highmarch), Is.EqualTo(AmbienceBed.HighWind));
            Assert.That(AmbienceState.BedForScene(SceneNames.BuriedPass), Is.EqualTo(AmbienceBed.HighWind));
            Assert.That(AmbienceState.BedForScene(SceneNames.Ashforge), Is.EqualTo(AmbienceBed.HighWind));
            Assert.That(AmbienceState.BedForScene(SceneNames.Greenwood), Is.EqualTo(AmbienceBed.HighWind));
            Assert.That(AmbienceState.BedForScene(SceneNames.LastSpan), Is.EqualTo(AmbienceBed.HighWind));
            Assert.That(AmbienceState.BedForScene(SceneNames.MusterGround), Is.EqualTo(AmbienceBed.HighWind));
            Assert.That(AmbienceState.BedForScene(SceneNames.TangledMile), Is.EqualTo(AmbienceBed.HighWind));
            Assert.That(AmbienceState.BedForScene(SceneNames.FenFerry), Is.EqualTo(AmbienceBed.UnderSalt));

            Assert.That(AmbienceState.GullsForScene(SceneNames.WarFront), Is.True);
            Assert.That(AmbienceState.GullsForScene(SceneNames.SaltPans), Is.True);
            Assert.That(AmbienceState.GullsForScene(SceneNames.Awakening), Is.False);
            Assert.That(AmbienceState.GullsForScene(SceneNames.Highmarch), Is.False);
        }

        [Test]
        public void AmbienceState_CrossfadesSmoothlyOverOnePointFiveSeconds()
        {
            var state = new AmbienceState(crossfadeDuration: 1.5f, baseVolume: 0.25f, nextUnit: () => 0.5f);
            state.SetBed(AmbienceBed.Harbour, immediate: true);

            Assert.That(state.ToBed, Is.EqualTo(AmbienceBed.Harbour));
            Assert.That(state.ToWeight, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(state.ToVolume, Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(state.FromWeight, Is.EqualTo(0f).Within(1e-4f));

            state.SetBed(AmbienceBed.ReturnHarbour);
            Assert.That(state.FromBed, Is.EqualTo(AmbienceBed.Harbour));
            Assert.That(state.ToBed, Is.EqualTo(AmbienceBed.ReturnHarbour));
            Assert.That(state.FromWeight, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(state.ToWeight, Is.EqualTo(0f).Within(1e-4f));

            state.Tick(0.75f);
            Assert.That(state.FromWeight, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(state.ToWeight, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(state.FromVolume, Is.EqualTo(0.125f).Within(1e-4f));
            Assert.That(state.ToVolume, Is.EqualTo(0.125f).Within(1e-4f));

            state.Tick(0.75f);
            Assert.That(state.FromBed, Is.EqualTo(AmbienceBed.None));
            Assert.That(state.FromWeight, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(state.ToWeight, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(state.ToVolume, Is.EqualTo(0.25f).Within(1e-4f));
        }

        [Test]
        public void AmbienceState_DucksAndRecoversSmoothly()
        {
            var state = new AmbienceState(crossfadeDuration: 1.5f, baseVolume: 0.25f, nextUnit: () => 0.5f);
            state.SetBed(AmbienceBed.Harbour, immediate: true);

            state.Duck(duckFraction: 0.5f, holdSeconds: 0.5f);
            state.Tick(0.25f);
            Assert.That(state.DuckGain, Is.LessThan(0.7f));
            Assert.That(state.ToVolume, Is.LessThan(0.20f));

            // Advance past hold and recovery.
            for (int i = 0; i < 20; i++)
            {
                state.Tick(0.1f);
            }

            Assert.That(state.DuckGain, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(state.ToVolume, Is.EqualTo(0.25f).Within(1e-3f));
        }

        [Test]
        public void AmbienceState_FiresGullsWithinConfiguredWindow_AndRespectsInterrupt()
        {
            // nextUnit = 0.0 -> 15 s; nextUnit = 1.0 -> 35 s.
            float sample = 0f;
            var state = new AmbienceState(nextUnit: () => sample) { GullsEnabled = true };

            Assert.That(state.GullTimer, Is.EqualTo(15f).Within(1e-3f));
            Assert.That(state.Tick(14.5f), Is.False);

            sample = 1f;
            Assert.That(state.Tick(0.6f), Is.True, "Gull should fire once 15 s elapses.");
            Assert.That(state.GullTimer, Is.EqualTo(35f).Within(1e-3f));

            // Interrupting gulls pauses countdown.
            state.InterruptGulls(10f);
            Assert.That(state.Tick(5f), Is.False);
            Assert.That(state.GullTimer, Is.EqualTo(35f).Within(1e-3f));

            state.GullsEnabled = false;
            Assert.That(state.Tick(100f), Is.False, "Disabled gulls never fire.");
        }

        // ---- MusicState -----------------------------------------------------------------------------------------

        [Test]
        public void MusicState_MapsAllCampaignBiomesToExpectedTracks()
        {
            Assert.That(MusicState.TrackForScene(SceneNames.Awakening), Is.EqualTo(MusicTrack.Awakening));
            Assert.That(MusicState.TrackForScene(SceneNames.Highmarch), Is.EqualTo(MusicTrack.Snow));
            Assert.That(MusicState.TrackForScene(SceneNames.BuriedPass), Is.EqualTo(MusicTrack.Snow));
            Assert.That(MusicState.TrackForScene(SceneNames.TangledMile), Is.EqualTo(MusicTrack.Snow));
            Assert.That(MusicState.TrackForScene(SceneNames.Ashforge), Is.EqualTo(MusicTrack.Fire));
            Assert.That(MusicState.TrackForScene(SceneNames.Greenwood), Is.EqualTo(MusicTrack.Grass));
            Assert.That(MusicState.TrackForScene(SceneNames.WarFront), Is.EqualTo(MusicTrack.Coast));
            Assert.That(MusicState.TrackForScene(SceneNames.SaltPans), Is.EqualTo(MusicTrack.Coast));
            Assert.That(MusicState.TrackForScene(SceneNames.Fenlight), Is.EqualTo(MusicTrack.Dusk));
            Assert.That(MusicState.TrackForScene(SceneNames.FenFerry), Is.EqualTo(MusicTrack.Awakening), "The valley's, that they are on the way to.");
            Assert.That(MusicState.TrackForScene(SceneNames.MusterGround), Is.EqualTo(MusicTrack.None), "Her drum is all there is to hear.");
            Assert.That(MusicState.TrackForScene("UnknownScene"), Is.EqualTo(MusicTrack.None));
        }

        [Test]
        public void MusicState_CrossfadesIntoBossThemeAndBackOverOnePointEightSeconds()
        {
            var state = new MusicState(crossfadeDuration: 1.8f, baseVolume: 0.5f, musicVolume: 0.8f);
            state.SetBiomeTrack(MusicTrack.Snow, immediate: true);

            Assert.That(state.BiomeTrack, Is.EqualTo(MusicTrack.Snow));
            Assert.That(state.IsBossFight, Is.False);
            Assert.That(state.ToTrack, Is.EqualTo(MusicTrack.Snow));
            Assert.That(state.ToWeight, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(state.ToVolume, Is.EqualTo(0.40f).Within(1e-4f));

            // Boss fight begins -> crossfade Snow -> Boss over 1.8 s.
            state.SetBossFight(true);
            Assert.That(state.IsBossFight, Is.True);
            Assert.That(state.FromTrack, Is.EqualTo(MusicTrack.Snow));
            Assert.That(state.ToTrack, Is.EqualTo(MusicTrack.Boss));
            Assert.That(state.FromWeight, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(state.ToWeight, Is.EqualTo(0f).Within(1e-4f));

            state.Tick(0.9f);
            Assert.That(state.FromWeight, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(state.ToWeight, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(state.FromVolume, Is.EqualTo(0.20f).Within(1e-4f));
            Assert.That(state.ToVolume, Is.EqualTo(0.20f).Within(1e-4f));

            state.Tick(0.9f);
            Assert.That(state.FromTrack, Is.EqualTo(MusicTrack.None));
            Assert.That(state.ToTrack, Is.EqualTo(MusicTrack.Boss));
            Assert.That(state.ToVolume, Is.EqualTo(0.40f).Within(1e-4f));

            // Boss falls -> crossfade Boss -> Snow over 1.8 s.
            state.SetBossFight(false);
            Assert.That(state.IsBossFight, Is.False);
            Assert.That(state.FromTrack, Is.EqualTo(MusicTrack.Boss));
            Assert.That(state.ToTrack, Is.EqualTo(MusicTrack.Snow));

            state.Tick(1.8f);
            Assert.That(state.FromTrack, Is.EqualTo(MusicTrack.None));
            Assert.That(state.ToTrack, Is.EqualTo(MusicTrack.Snow));
            Assert.That(state.ToWeight, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void MusicState_DucksOnParryAndScalesByMusicVolume()
        {
            var state = new MusicState(crossfadeDuration: 1.8f, baseVolume: 0.5f, musicVolume: 1.0f);
            state.SetBiomeTrack(MusicTrack.Fire, immediate: true);

            state.Duck(duckFraction: 0.4f, holdSeconds: 0.5f);
            state.Tick(0.25f);
            Assert.That(state.DuckGain, Is.LessThan(0.75f));
            Assert.That(state.ToVolume, Is.LessThan(0.38f));

            for (int i = 0; i < 20; i++)
            {
                state.Tick(0.1f);
            }

            Assert.That(state.DuckGain, Is.EqualTo(1f).Within(1e-3f));

            state.MusicVolume = 0f;
            Assert.That(state.ToVolume, Is.EqualTo(0f).Within(1e-5f));
            state.MusicVolume = 0.7f;
            Assert.That(state.ToVolume, Is.EqualTo(0.35f).Within(1e-4f));
        }

        [Test]
        public void GameSettings_SfxAndMusicVolume_SerializeAndSanitize()
        {
            var defaults = new GameSettings();
            Assert.That(defaults.SfxVolume, Is.EqualTo(100));
            Assert.That(defaults.MusicVolume, Is.EqualTo(70));

            defaults.StepSfxVolume(-1);
            defaults.StepMusicVolume(1);
            Assert.That(defaults.SfxVolume, Is.EqualTo(90));
            Assert.That(defaults.MusicVolume, Is.EqualTo(80));

            GameSettings roundTripped = GameSettings.FromJson(defaults.ToJson());
            Assert.That(roundTripped.SfxVolume, Is.EqualTo(90));
            Assert.That(roundTripped.MusicVolume, Is.EqualTo(80));

            // Legacy JSON without SfxVolume/MusicVolume keeps clean defaults; out-of-range values clamp.
            GameSettings legacy = GameSettings.FromJson("{\"MasterVolume\":60}");
            Assert.That(legacy.MasterVolume, Is.EqualTo(60));
            Assert.That(legacy.SfxVolume, Is.EqualTo(100));
            Assert.That(legacy.MusicVolume, Is.EqualTo(70));

            GameSettings clamped = GameSettings.FromJson("{\"SfxVolume\":-25,\"MusicVolume\":145}");
            Assert.That(clamped.SfxVolume, Is.EqualTo(0));
            Assert.That(clamped.MusicVolume, Is.EqualTo(100));
        }

        // ---- AudioLibrary Asset Verification --------------------------------------------------------------------

        [Test]
        public void AudioLibraryAsset_LoadsAllClips_WithExpectedImporterSettings()
        {
            AudioLibrary byPath = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibraryBuilder.LibraryAssetPath);
            AudioLibrary byResource = Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath);

            Assert.That(byPath, Is.Not.Null, $"Expected {AudioLibraryBuilder.LibraryAssetPath} to exist.");
            Assert.That(byResource, Is.SameAs(byPath), "Resources.Load must resolve the same AudioLibrary asset.");

            var seenClips = new HashSet<AudioClip>();
            var stereoBeds = new HashSet<string>
            {
                "Harbour", "HighWind", "UnderSalt", "ReturnHarbour",
                "AmbienceMeadowWind", "AmbienceCoastSurf", "AmbienceAlpineWind", "AmbienceForgeEmbers", "AmbienceMarshNight", "AmbienceFogWind", "AmbienceGorge", "AmbienceMile",
            };
            var musicTracks = new HashSet<string>
            {
                "MusicTitle", "MusicAwakening", "MusicSnow", "MusicFire", "MusicGrass", "MusicCoast", "MusicDusk", "MusicBoss", "MusicLastFight", "MusicWaking", "MusicCredits", "MusicWright",
            };
            int count = 0;

            foreach ((string name, AudioClip clip) in byPath.AllEntries())
            {
                count++;
                Assert.That(clip, Is.Not.Null, $"AudioLibrary.{name} is null.");
                Assert.That(clip.length, Is.GreaterThan(0f), $"AudioLibrary.{name} has zero length.");
                Assert.That(seenClips.Add(clip), Is.True, $"AudioLibrary.{name} duplicates another clip reference.");

                string clipPath = AssetDatabase.GetAssetPath(clip);
                var importer = AssetImporter.GetAtPath(clipPath) as AudioImporter;
                Assert.That(importer, Is.Not.Null, $"Missing AudioImporter for {name} ({clipPath}).");

                if (stereoBeds.Contains(name) || musicTracks.Contains(name))
                {
                    Assert.That(importer.forceToMono, Is.False, $"{name} must stay stereo.");
                    Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.Streaming), $"{name} should stream.");
                    Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), $"{name} should use Vorbis.");
                    Assert.That(clip.channels, Is.EqualTo(2), $"{name} should have 2 stereo channels.");
                    if (musicTracks.Contains(name))
                    {
                        Assert.That(clip.length, Is.GreaterThanOrEqualTo(16f), $"{name} music loop must be at least 16 s long.");
                    }
                }
                else if (name.StartsWith("MusicTense") || name.StartsWith("MusicMile"))
                {
                    Assert.That(importer.forceToMono, Is.False, $"{name} must stay stereo.");
                    Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.CompressedInMemory), $"{name} has to start on the beat, so it isn't streamed.");
                    Assert.That(clip.channels, Is.EqualTo(2), $"{name} should have 2 stereo channels.");
                }
                else
                {
                    Assert.That(importer.forceToMono, Is.True, $"{name} SFX should be mono.");
                    Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), $"{name} SFX should DecompressOnLoad.");
                    Assert.That(clip.channels, Is.EqualTo(1), $"{name} SFX should have 1 mono channel.");
                }
            }

            Assert.That(count, Is.EqualTo(AudioLibrary.ExpectedClipCount), "All clips must be accounted for.");
            Assert.That(byPath.MusicClip(MusicTrack.Menu), Is.SameAs(byPath.MusicTitle));
            Assert.That(byPath.MusicTitle.length, Is.EqualTo(72f).Within(0.05f), "Dedicated title theme should be 72.0 s.");
            Assert.That(byPath.MusicClip(MusicTrack.Awakening), Is.SameAs(byPath.MusicAwakening));
            Assert.That(byPath.MusicClip(MusicTrack.Snow), Is.SameAs(byPath.MusicSnow));
            Assert.That(byPath.MusicClip(MusicTrack.Fire), Is.SameAs(byPath.MusicFire));
            Assert.That(byPath.MusicClip(MusicTrack.Grass), Is.SameAs(byPath.MusicGrass));
            Assert.That(byPath.MusicClip(MusicTrack.Coast), Is.SameAs(byPath.MusicCoast));
            Assert.That(byPath.MusicClip(MusicTrack.Dusk), Is.SameAs(byPath.MusicDusk));
            Assert.That(byPath.MusicClip(MusicTrack.Boss), Is.SameAs(byPath.MusicBoss));
            Assert.That(byPath.MusicClip(MusicTrack.LastFight), Is.SameAs(byPath.MusicLastFight));
            Assert.That(byPath.MusicClip(MusicTrack.Credits), Is.SameAs(byPath.MusicCredits));
            Assert.That(byPath.MusicClip(MusicTrack.None), Is.Null);
            Assert.That(byPath.MenuFocus, Is.Not.Null);
            Assert.That(byPath.MenuConfirm, Is.Not.Null);
            Assert.That(byPath.MenuBack, Is.Not.Null);
            Assert.That(byPath.FlaskDrink, Is.Not.Null);
            Assert.That(byPath.FlaskRefill, Is.Not.Null);
            Assert.That(byPath.HealthMote, Is.Not.Null);
        }
    }
}
