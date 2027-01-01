using System;
using System.Collections.Generic;
using System.IO;
using Echo.Audio;
using Echo.Editor;
using Echo.Menus;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    public class AmbientBedAndHeartbeatTests
    {
        static readonly (BiomeAmbienceKind Kind, string FileName, Func<AudioLibrary, AudioClip> Selector)[] BiomeBeds =
        {
            (BiomeAmbienceKind.MeadowWind, "Ambience_MeadowWind.wav", lib => lib.AmbienceMeadowWind),
            (BiomeAmbienceKind.CoastSurf, "Ambience_CoastSurf.wav", lib => lib.AmbienceCoastSurf),
            (BiomeAmbienceKind.AlpineWind, "Ambience_AlpineWind.wav", lib => lib.AmbienceAlpineWind),
            (BiomeAmbienceKind.ForgeEmbers, "Ambience_ForgeEmbers.wav", lib => lib.AmbienceForgeEmbers),
            (BiomeAmbienceKind.MarshNight, "Ambience_MarshNight.wav", lib => lib.AmbienceMarshNight),
        };

        // ---- AudioLibrary & Importer Verification --------------------------------------------------------------

        [Test]
        public void AudioLibrary_ContainsAllFiveBiomeBedsAndHeartbeat_WithPrior91ClipsIntact()
        {
            AudioLibrary library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioLibraryBuilder.LibraryAssetPath);
            Assert.That(library, Is.Not.Null, $"Expected {AudioLibraryBuilder.LibraryAssetPath} to exist.");

            var seen = new HashSet<AudioClip>();
            int total = 0;
            foreach ((string name, AudioClip clip) in library.AllEntries())
            {
                total++;
                Assert.That(clip, Is.Not.Null, $"AudioLibrary.{name} must not be null.");
                Assert.That(seen.Add(clip), Is.True, $"AudioLibrary.{name} must be a distinct AudioClip.");
            }

            Assert.That(total, Is.EqualTo(AudioLibrary.ExpectedClipCount));
            Assert.That(total, Is.GreaterThanOrEqualTo(97), "All 91 prior clips + 6 new Wave 7 clips must be present.");

            foreach ((BiomeAmbienceKind kind, string fileName, Func<AudioLibrary, AudioClip> selector) in BiomeBeds)
            {
                AudioClip clip = selector(library);
                Assert.That(clip, Is.Not.Null, $"{fileName} clip is missing.");
                Assert.That(library.BiomeAmbienceClip(kind), Is.SameAs(clip), $"BiomeAmbienceClip({kind}) mismatch.");
                Assert.That(clip.channels, Is.EqualTo(2), $"{fileName} must remain stereo.");
                Assert.That(clip.length, Is.InRange(12f, 16.05f), $"{fileName} must be 12-16 s.");

                string assetPath = AssetDatabase.GetAssetPath(clip);
                var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                Assert.That(importer, Is.Not.Null);
                Assert.That(importer.forceToMono, Is.False, $"{fileName} must not force to mono.");
                Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.Streaming));
                Assert.That(importer.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.Vorbis));
            }

            Assert.That(library.BiomeAmbienceClip(BiomeAmbienceKind.None), Is.Null);

            Assert.That(library.SfxHeartbeat, Is.Not.Null, "Sfx_Heartbeat clip is missing.");
            Assert.That(library.SfxHeartbeat.channels, Is.EqualTo(1), "Sfx_Heartbeat must be mono.");
            Assert.That(library.SfxHeartbeat.length, Is.InRange(0.70f, 1.00f), "Sfx_Heartbeat should be ~0.85 s.");

            string hbPath = AssetDatabase.GetAssetPath(library.SfxHeartbeat);
            var hbImporter = AssetImporter.GetAtPath(hbPath) as AudioImporter;
            Assert.That(hbImporter, Is.Not.Null);
            Assert.That(hbImporter.forceToMono, Is.True);
            Assert.That(hbImporter.defaultSampleSettings.loadType, Is.EqualTo(AudioClipLoadType.DecompressOnLoad));
            Assert.That(hbImporter.defaultSampleSettings.compressionFormat, Is.EqualTo(AudioCompressionFormat.PCM));
        }

        // ---- Direct WAV DSP Quality Gates (Seam Continuity & Peak Headroom) ------------------------------------

        [Test]
        public void BiomeAmbienceWavs_HaveExactZeroSeamDelta_AndHeadroomBelowMinusTwoDb()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach ((_, string fileName, _) in BiomeBeds)
            {
                string fullPath = Path.Combine(projectRoot, "Assets", "Echo", "Audio", "Ambience", fileName);
                Assert.That(File.Exists(fullPath), Is.True, $"Missing WAV file: {fullPath}");

                WavMetrics wav = ReadWav16(fullPath);
                Assert.That(wav.Channels, Is.EqualTo(2), $"{fileName}: must be stereo.");
                Assert.That(wav.SampleRate, Is.EqualTo(44100), $"{fileName}: must be 44100 Hz.");
                Assert.That(wav.BitsPerSample, Is.EqualTo(16), $"{fileName}: must be 16-bit PCM.");
                Assert.That(wav.DurationSeconds, Is.InRange(12.0, 16.05), $"{fileName}: duration must be 12-16 s.");
                Assert.That(wav.SeamDelta, Is.EqualTo(0.0).Within(1e-7), $"{fileName}: expected exact 0.00000 loop seam delta.");
                Assert.That(wav.PeakDbFs, Is.LessThan(-2.0), $"{fileName}: peak {wav.PeakDbFs:F2} dBFS must be < -2.0 dBFS.");
                Assert.That(wav.PeakDbFs, Is.GreaterThan(-18.0), $"{fileName}: audio should not be silent.");
            }
        }

        [Test]
        public void HeartbeatWav_IsWarmNonClippingMono_WithZeroEdgeClicks()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string fullPath = Path.Combine(projectRoot, "Assets", "Echo", "Audio", "Sfx", "Sfx_Heartbeat.wav");
            Assert.That(File.Exists(fullPath), Is.True, $"Missing WAV file: {fullPath}");

            WavMetrics wav = ReadWav16(fullPath);
            Assert.That(wav.Channels, Is.EqualTo(1), "Sfx_Heartbeat must be mono.");
            Assert.That(wav.SampleRate, Is.EqualTo(44100), "Sfx_Heartbeat must be 44100 Hz.");
            Assert.That(wav.BitsPerSample, Is.EqualTo(16), "Sfx_Heartbeat must be 16-bit PCM.");
            Assert.That(wav.DurationSeconds, Is.InRange(0.70, 1.00), "Sfx_Heartbeat should be ~0.85 s.");
            Assert.That(wav.EdgeDelta, Is.EqualTo(0.0).Within(1e-7), "Sfx_Heartbeat must start/end cleanly at 0.");
            Assert.That(wav.PeakDbFs, Is.LessThan(-2.0), $"Sfx_Heartbeat peak {wav.PeakDbFs:F2} dBFS must be < -2.0 dBFS.");
            Assert.That(wav.PeakDbFs, Is.GreaterThan(-12.0), "Sfx_Heartbeat should have healthy audible level.");
        }

        // ---- AmbientBedLogic (Pure C# Biome Mapping, Fade-In & Pause Ducking) ----------------------------------

        [Test]
        public void AmbientBedLogic_MapsAllGameplayScenes_AndSilencesMenuArenaTraining()
        {
            Assert.That(AmbientBedLogic.ForScene(SceneNames.Awakening), Is.EqualTo(BiomeAmbienceKind.MeadowWind));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.Greenwood), Is.EqualTo(BiomeAmbienceKind.MeadowWind));

            Assert.That(AmbientBedLogic.ForScene(SceneNames.WarFront), Is.EqualTo(BiomeAmbienceKind.CoastSurf));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.SaltPans), Is.EqualTo(BiomeAmbienceKind.CoastSurf));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.TideLock), Is.EqualTo(BiomeAmbienceKind.CoastSurf));

            Assert.That(AmbientBedLogic.ForScene(SceneNames.Highmarch), Is.EqualTo(BiomeAmbienceKind.AlpineWind));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.BuriedPass), Is.EqualTo(BiomeAmbienceKind.AlpineWind));

            Assert.That(AmbientBedLogic.ForScene(SceneNames.Ashforge), Is.EqualTo(BiomeAmbienceKind.ForgeEmbers));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.Fenlight), Is.EqualTo(BiomeAmbienceKind.MarshNight));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.MusterGround), Is.EqualTo(BiomeAmbienceKind.AlpineWind));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.FenFerry), Is.EqualTo(BiomeAmbienceKind.MarshNight));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.TangledMile), Is.EqualTo(BiomeAmbienceKind.PostRoad));

            // Case-insensitive and whitespace-tolerant.
            Assert.That(AmbientBedLogic.ForScene("  ashforge "), Is.EqualTo(BiomeAmbienceKind.ForgeEmbers));
            Assert.That(AmbientBedLogic.ForScene("FENLIGHT"), Is.EqualTo(BiomeAmbienceKind.MarshNight));

            // Non-campaign / menu / sandbox scenes stay silent.
            Assert.That(AmbientBedLogic.ForScene(SceneNames.MainMenu), Is.EqualTo(BiomeAmbienceKind.None));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.Arena), Is.EqualTo(BiomeAmbienceKind.None));
            Assert.That(AmbientBedLogic.ForScene(SceneNames.Training), Is.EqualTo(BiomeAmbienceKind.None));
            Assert.That(AmbientBedLogic.ForScene(string.Empty), Is.EqualTo(BiomeAmbienceKind.None));
            Assert.That(AmbientBedLogic.ForScene(null), Is.EqualTo(BiomeAmbienceKind.None));
            Assert.That(AmbientBedLogic.ForScene("UnknownScene"), Is.EqualTo(BiomeAmbienceKind.None));
        }

        [Test]
        public void AmbientBedLogic_FadesInSmoothlyOverOnePointTwoSeconds_AndScalesByUserVolume()
        {
            var logic = new AmbientBedLogic(BiomeAmbienceKind.MeadowWind);

            Assert.That(logic.HasBed, Is.True);
            Assert.That(logic.FadeProgress, Is.EqualTo(0f));
            Assert.That(logic.ComputeVolume(1f), Is.EqualTo(0f).Within(1e-5f));

            logic.Tick(0.6f, paused: false);
            Assert.That(logic.FadeProgress, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(logic.ComputeVolume(1f), Is.EqualTo(AmbientBedLogic.DefaultBaseVolume * 0.5f).Within(1e-4f));

            logic.Tick(0.6f, paused: false);
            Assert.That(logic.FadeProgress, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(logic.ComputeVolume(1f), Is.EqualTo(AmbientBedLogic.DefaultBaseVolume).Within(1e-4f));
            Assert.That(logic.ComputeVolume(0.5f), Is.EqualTo(AmbientBedLogic.DefaultBaseVolume * 0.5f).Within(1e-4f));
            Assert.That(logic.ComputeVolume(0f), Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void AmbientBedLogic_DucksSmoothlyOnPause_AndRecoversOnResume()
        {
            var logic = new AmbientBedLogic(BiomeAmbienceKind.ForgeEmbers);
            logic.Tick(1.2f, paused: false);
            Assert.That(logic.ComputeVolume(1f), Is.EqualTo(AmbientBedLogic.DefaultBaseVolume).Within(1e-4f));

            // Pausing smoothly ducks toward silence.
            logic.Tick(0.10f, paused: true);
            Assert.That(logic.PauseGain, Is.LessThan(1f).And.GreaterThan(0f));
            Assert.That(logic.ComputeVolume(1f), Is.LessThan(AmbientBedLogic.DefaultBaseVolume));

            for (int i = 0; i < 10; i++)
            {
                logic.Tick(0.05f, paused: true);
            }

            Assert.That(logic.PauseGain, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(logic.ComputeVolume(1f), Is.EqualTo(0f).Within(1e-5f));

            // Resuming smoothly restores full ambient volume.
            for (int i = 0; i < 10; i++)
            {
                logic.Tick(0.05f, paused: false);
            }

            Assert.That(logic.PauseGain, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(logic.ComputeVolume(1f), Is.EqualTo(AmbientBedLogic.DefaultBaseVolume).Within(1e-4f));
        }

        [Test]
        public void AmbientBedLogic_SupportsCombatDucking_AndNoneBedAlwaysStaysSilent()
        {
            var silent = new AmbientBedLogic(BiomeAmbienceKind.None);
            silent.Tick(2f, paused: false);
            Assert.That(silent.HasBed, Is.False);
            Assert.That(silent.ComputeVolume(1f), Is.EqualTo(0f));

            var coastal = new AmbientBedLogic(BiomeAmbienceKind.CoastSurf);
            coastal.Tick(1.5f, paused: false);
            coastal.Duck(duckFraction: 0.5f, holdSeconds: 0.4f);
            coastal.Tick(0.2f, paused: false);
            Assert.That(coastal.DuckGain, Is.LessThan(0.75f));

            for (int i = 0; i < 20; i++)
            {
                coastal.Tick(0.1f, paused: false);
            }

            Assert.That(coastal.DuckGain, Is.EqualTo(1f).Within(1e-3f));
        }

        // ---- LowHealthHeartbeatLogic (Pure C# Gating, Cadence & Stop Behavior) ---------------------------------

        [Test]
        public void LowHealthHeartbeatLogic_GatesStrictlyBelow28Percent_AndStopsOnPauseDeathOrHeal()
        {
            Assert.That(LowHealthHeartbeatLogic.ShouldBeat(0.28f, paused: false), Is.False, "At exact 28% threshold, heartbeat stays off.");
            Assert.That(LowHealthHeartbeatLogic.ShouldBeat(0.50f, paused: false), Is.False);
            Assert.That(LowHealthHeartbeatLogic.ShouldBeat(0.00f, paused: false), Is.False, "Dead player (0 HP) must not beat.");
            Assert.That(LowHealthHeartbeatLogic.ShouldBeat(-1f, paused: false), Is.False, "No living players must not beat.");
            Assert.That(LowHealthHeartbeatLogic.ShouldBeat(0.15f, paused: true), Is.False, "Paused game must not beat.");
            Assert.That(LowHealthHeartbeatLogic.ShouldBeat(0.27f, paused: false), Is.True);
            Assert.That(LowHealthHeartbeatLogic.ShouldBeat(0.05f, paused: false), Is.True);
        }

        [Test]
        public void LowHealthHeartbeatLogic_ScalesIntervalAndVolumeMonotonicallyWithinSpec()
        {
            float mildInterval = LowHealthHeartbeatLogic.ComputeInterval(0.26f);
            float midInterval = LowHealthHeartbeatLogic.ComputeInterval(0.14f);
            float criticalInterval = LowHealthHeartbeatLogic.ComputeInterval(0.03f);

            Assert.That(mildInterval, Is.InRange(LowHealthHeartbeatLogic.MinInterval, LowHealthHeartbeatLogic.MaxInterval));
            Assert.That(midInterval, Is.InRange(LowHealthHeartbeatLogic.MinInterval, LowHealthHeartbeatLogic.MaxInterval));
            Assert.That(criticalInterval, Is.InRange(LowHealthHeartbeatLogic.MinInterval, LowHealthHeartbeatLogic.MaxInterval));
            Assert.That(criticalInterval, Is.LessThan(midInterval));
            Assert.That(midInterval, Is.LessThan(mildInterval));

            float mildVol = LowHealthHeartbeatLogic.ComputeVolume(0.26f);
            float midVol = LowHealthHeartbeatLogic.ComputeVolume(0.14f);
            float criticalVol = LowHealthHeartbeatLogic.ComputeVolume(0.03f);

            Assert.That(mildVol, Is.InRange(LowHealthHeartbeatLogic.MinVolume, LowHealthHeartbeatLogic.MaxVolume));
            Assert.That(midVol, Is.InRange(LowHealthHeartbeatLogic.MinVolume, LowHealthHeartbeatLogic.MaxVolume));
            Assert.That(criticalVol, Is.InRange(LowHealthHeartbeatLogic.MinVolume, LowHealthHeartbeatLogic.MaxVolume));
            Assert.That(criticalVol, Is.GreaterThan(midVol));
            Assert.That(midVol, Is.GreaterThan(mildVol));
        }

        [Test]
        public void LowHealthHeartbeatLogic_EmitsBeatsOnCadence_AndSignalsImmediateStopOnTransition()
        {
            var logic = new LowHealthHeartbeatLogic();

            // Healthy -> no beat, no stop needed.
            Assert.That(logic.Tick(0.016f, 0.80f, paused: false, out float vol, out bool stop), Is.False);
            Assert.That(stop, Is.False);
            Assert.That(logic.IsActive, Is.False);

            // Drop to 14% HP -> immediate opening beat at quiet volume.
            Assert.That(logic.Tick(0.016f, 0.14f, paused: false, out vol, out stop), Is.True);
            Assert.That(stop, Is.False);
            Assert.That(logic.IsActive, Is.True);
            Assert.That(vol, Is.InRange(LowHealthHeartbeatLogic.MinVolume, LowHealthHeartbeatLogic.MaxVolume));

            float expectedInterval = LowHealthHeartbeatLogic.ComputeInterval(0.14f);

            // Halfway through interval -> no duplicate beat.
            Assert.That(logic.Tick(expectedInterval * 0.5f, 0.14f, paused: false, out _, out stop), Is.False);
            Assert.That(stop, Is.False);

            // After full interval -> next beat fires.
            Assert.That(logic.Tick(expectedInterval * 0.55f, 0.14f, paused: false, out vol, out stop), Is.True);
            Assert.That(vol, Is.InRange(LowHealthHeartbeatLogic.MinVolume, LowHealthHeartbeatLogic.MaxVolume));

            // Pause immediately signals stop and deactivates.
            Assert.That(logic.Tick(0.016f, 0.14f, paused: true, out _, out stop), Is.False);
            Assert.That(stop, Is.True, "Pausing while active must immediately stop the playing heartbeat.");
            Assert.That(logic.IsActive, Is.False);

            // Resume at critical HP -> resumes beating cleanly.
            Assert.That(logic.Tick(0.016f, 0.10f, paused: false, out _, out stop), Is.True);
            Assert.That(stop, Is.False);

            // Heal above 28% -> immediately signals stop.
            Assert.That(logic.Tick(0.016f, 0.45f, paused: false, out _, out stop), Is.False);
            Assert.That(stop, Is.True, "Healing above 28% must immediately stop the playing heartbeat.");
            Assert.That(logic.IsActive, Is.False);

            // Drop to critical then die (-1f) -> immediately signals stop.
            Assert.That(logic.Tick(0.016f, 0.08f, paused: false, out _, out _), Is.True);
            Assert.That(logic.Tick(0.016f, -1f, paused: false, out _, out stop), Is.False);
            Assert.That(stop, Is.True, "Player death must immediately stop the playing heartbeat.");
            Assert.That(logic.IsActive, Is.False);
        }

        // ---- Minimal RIFF/WAVE 16-bit PCM Reader ---------------------------------------------------------------

        struct WavMetrics
        {
            public int Channels;
            public int SampleRate;
            public int BitsPerSample;
            public double DurationSeconds;
            public double PeakDbFs;
            public double SeamDelta;
            public double EdgeDelta;
        }

        static WavMetrics ReadWav16(string path)
        {
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);

            string riff = new string(reader.ReadChars(4));
            Assert.That(riff, Is.EqualTo("RIFF"), $"{path}: invalid RIFF header.");
            reader.ReadInt32(); // file size
            string wave = new string(reader.ReadChars(4));
            Assert.That(wave, Is.EqualTo("WAVE"), $"{path}: invalid WAVE header.");

            int channels = 0;
            int sampleRate = 0;
            int bitsPerSample = 0;
            byte[] dataBytes = null;

            while (stream.Position < stream.Length)
            {
                string chunkId = new string(reader.ReadChars(4));
                int chunkSize = reader.ReadInt32();
                if (chunkId == "fmt ")
                {
                    short audioFormat = reader.ReadInt16();
                    Assert.That(audioFormat, Is.EqualTo(1), $"{path}: expected PCM format (1).");
                    channels = reader.ReadInt16();
                    sampleRate = reader.ReadInt32();
                    reader.ReadInt32(); // byteRate
                    reader.ReadInt16(); // blockAlign
                    bitsPerSample = reader.ReadInt16();
                    if (chunkSize > 16)
                    {
                        reader.ReadBytes(chunkSize - 16);
                    }
                }
                else if (chunkId == "data")
                {
                    dataBytes = reader.ReadBytes(chunkSize);
                }
                else
                {
                    reader.ReadBytes(chunkSize);
                }
            }

            Assert.That(dataBytes, Is.Not.Null, $"{path}: missing data chunk.");
            Assert.That(bitsPerSample, Is.EqualTo(16));

            int sampleCount = dataBytes.Length / 2;
            int frames = sampleCount / channels;
            double scale = 1.0 / 32768.0;
            double peak = 0.0;

            short firstL = BitConverter.ToInt16(dataBytes, 0);
            short firstR = channels > 1 ? BitConverter.ToInt16(dataBytes, 2) : firstL;
            short lastL = BitConverter.ToInt16(dataBytes, (frames - 1) * channels * 2);
            short lastR = channels > 1 ? BitConverter.ToInt16(dataBytes, ((frames - 1) * channels + 1) * 2) : lastL;

            for (int i = 0; i < dataBytes.Length; i += 2)
            {
                short s = BitConverter.ToInt16(dataBytes, i);
                double a = Math.Abs(s) * scale;
                if (a > peak)
                {
                    peak = a;
                }
            }

            double seamL = Math.Abs(firstL - lastL) * scale;
            double seamR = Math.Abs(firstR - lastR) * scale;
            double edge = Math.Max(Math.Abs(firstL), Math.Abs(lastL)) * scale;

            return new WavMetrics
            {
                Channels = channels,
                SampleRate = sampleRate,
                BitsPerSample = bitsPerSample,
                DurationSeconds = frames / (double)sampleRate,
                PeakDbFs = 20.0 * Math.Log10(Math.Max(1e-9, peak)),
                SeamDelta = Math.Max(seamL, seamR),
                EdgeDelta = edge,
            };
        }
    }
}
