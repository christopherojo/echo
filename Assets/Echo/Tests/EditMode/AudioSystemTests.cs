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

        // ---- AudioLibrary Asset Verification --------------------------------------------------------------------

        [Test]
        public void AudioLibraryAsset_LoadsAll77Clips_WithExpectedImporterSettings()
        {
            AudioLibrary byPath = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibraryBuilder.LibraryAssetPath);
            AudioLibrary byResource = Resources.Load<AudioLibrary>(AudioLibrary.ResourcePath);

            Assert.That(byPath, Is.Not.Null, $"Expected {AudioLibraryBuilder.LibraryAssetPath} to exist.");
            Assert.That(byResource, Is.SameAs(byPath), "Resources.Load must resolve the same AudioLibrary asset.");

            var seenClips = new HashSet<AudioClip>();
            var stereoBeds = new HashSet<string> { "Harbour", "HighWind", "UnderSalt", "ReturnHarbour" };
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

                if (stereoBeds.Contains(name))
                {
                    Assert.That(importer.forceToMono, Is.False, $"{name} ambient bed must stay stereo.");
                    Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.Streaming), $"{name} should stream.");
                    Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis), $"{name} should use Vorbis.");
                    Assert.That(clip.channels, Is.EqualTo(2), $"{name} should have 2 stereo channels.");
                }
                else
                {
                    Assert.That(importer.forceToMono, Is.True, $"{name} SFX should be mono.");
                    Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad), $"{name} SFX should DecompressOnLoad.");
                    Assert.That(clip.channels, Is.EqualTo(1), $"{name} SFX should have 1 mono channel.");
                }
            }

            Assert.That(count, Is.EqualTo(AudioLibrary.ExpectedClipCount), "All 77 WAV clips must be accounted for.");
        }
    }
}
