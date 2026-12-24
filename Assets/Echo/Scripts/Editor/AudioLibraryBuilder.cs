using System;
using System.Collections.Generic;
using System.IO;
using Echo.Audio;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Configures import settings for all 97 Echo WAV cues (DecompressOnLoad PCM for mono SFX/UI, Streaming Vorbis for the
    /// 4 legacy + 5 living biome stereo ambient beds and 8 stereo music tracks) and builds <c>Assets/Echo/Resources/AudioLibrary.asset</c>.
    /// </summary>
    public static class AudioLibraryBuilder
    {
        public const string CombatFolder = "Assets/Echo/Audio/Combat";
        public const string SaltcoastFolder = "Assets/Echo/Audio/Saltcoast";
        public const string UIFolder = "Assets/Echo/Audio/UI";
        public const string MusicFolder = "Assets/Echo/Audio/Music";
        public const string AmbienceFolder = "Assets/Echo/Audio/Ambience";
        public const string SfxFolder = "Assets/Echo/Audio/Sfx";
        public const string ResourcesFolder = "Assets/Echo/Resources";
        public const string LibraryAssetPath = "Assets/Echo/Resources/AudioLibrary.asset";

        static readonly HashSet<string> StereoStreamingCues = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Harbour",
            "HighWind",
            "UnderSalt",
            "ReturnHarbour",
            "Ambience_MeadowWind",
            "Ambience_CoastSurf",
            "Ambience_AlpineWind",
            "Ambience_ForgeEmbers",
            "Ambience_MarshNight",
            "Music_Title",
            "Music_Awakening",
            "Music_Snow",
            "Music_Fire",
            "Music_Grass",
            "Music_Coast",
            "Music_Dusk",
            "Music_Boss",
        };

        [MenuItem("Echo/Audio/Build Audio Library")]
        public static void Build()
        {
            EnsureFolder("Assets/Echo", "Resources");

            var clipsByName = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
            ImportFolder(CombatFolder, clipsByName);
            ImportFolder(SaltcoastFolder, clipsByName);
            ImportFolder(UIFolder, clipsByName);
            ImportFolder(MusicFolder, clipsByName);
            ImportFolder(AmbienceFolder, clipsByName);
            ImportFolder(SfxFolder, clipsByName);

            AudioLibrary library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryAssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(library, LibraryAssetPath);
            }

            AssignAll(library, clipsByName);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int populated = 0;
            foreach ((string name, AudioClip clip) in library.AllEntries())
            {
                if (clip == null)
                {
                    throw new InvalidOperationException($"AudioLibrary clip '{name}' is null after build.");
                }

                populated++;
            }

            if (populated != AudioLibrary.ExpectedClipCount)
            {
                throw new InvalidOperationException($"Expected {AudioLibrary.ExpectedClipCount} clips in AudioLibrary, got {populated}.");
            }

            Debug.Log($"[AudioLibraryBuilder] Built {LibraryAssetPath} with all {populated} audio clips.");
        }

        static void ImportFolder(string assetFolder, Dictionary<string, AudioClip> clipsByName)
        {
            if (!AssetDatabase.IsValidFolder(assetFolder))
            {
                throw new DirectoryNotFoundException($"Audio source folder not found in project: {assetFolder}");
            }

            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { assetFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string clipName = Path.GetFileNameWithoutExtension(path);
                ConfigureImporter(path, StereoStreamingCues.Contains(clipName));

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                {
                    throw new InvalidOperationException($"Failed to load AudioClip at {path}");
                }

                clipsByName[clipName] = clip;
            }
        }

        static void ConfigureImporter(string assetPath, bool isAmbientBed)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;
            bool wantMono = !isAmbientBed;
            if (importer.forceToMono != wantMono)
            {
                importer.forceToMono = wantMono;
                dirty = true;
            }

            bool wantLoadInBackground = isAmbientBed;
            if (importer.loadInBackground != wantLoadInBackground)
            {
                importer.loadInBackground = wantLoadInBackground;
                dirty = true;
            }

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            AudioClipLoadType wantLoadType = isAmbientBed ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            AudioCompressionFormat wantFormat = isAmbientBed ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            float wantQuality = isAmbientBed ? 0.7f : 1f;

            if (settings.loadType != wantLoadType
                || settings.compressionFormat != wantFormat
                || settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate
                || (isAmbientBed && Mathf.Abs(settings.quality - wantQuality) > 0.01f))
            {
                settings.loadType = wantLoadType;
                settings.compressionFormat = wantFormat;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.quality = wantQuality;
                importer.defaultSampleSettings = settings;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        static void AssignAll(AudioLibrary library, Dictionary<string, AudioClip> clips)
        {
            AudioClip Get(string name)
            {
                if (!clips.TryGetValue(name, out AudioClip clip) || clip == null)
                {
                    throw new FileNotFoundException($"Required WAV '{name}.wav' was not found under {CombatFolder}, {SaltcoastFolder}, {UIFolder}, {MusicFolder}, {AmbienceFolder}, or {SfxFolder}.");
                }

                return clip;
            }

            // Player swings & movement
            library.Light1 = Get("Light1");
            library.Light2 = Get("Light2");
            library.Finisher = Get("Finisher");
            library.Cut = Get("Cut");
            library.Heavy = Get("Heavy");
            library.Windup = Get("Windup");
            library.Lunge = Get("Lunge");
            library.AirDrop = Get("AirDrop");
            library.Roll = Get("Roll");

            // Footsteps
            library.Stone1 = Get("Stone1");
            library.Stone2 = Get("Stone2");
            library.Stone3 = Get("Stone3");
            library.Deck1 = Get("Deck1");
            library.Deck2 = Get("Deck2");
            library.Deck3 = Get("Deck3");
            library.Shallows1 = Get("Shallows1");
            library.Shallows2 = Get("Shallows2");
            library.Shallows3 = Get("Shallows3");

            // Combat impacts & defense
            library.BladeHit = Get("BladeHit");
            library.Shield = Get("Shield");
            library.ShieldCrack = Get("ShieldCrack");
            library.Parry = Get("Parry");

            // Planted Echo
            library.Record = Get("Record");
            library.Replay = Get("Replay");

            // Lock, Bells, Tide & Yard
            library.BellWest = Get("BellWest");
            library.BellEast = Get("BellEast");
            library.Chain = Get("Chain");
            library.GateLatch = Get("GateLatch");
            library.Winch = Get("Winch");
            library.TideDraw = Get("TideDraw");
            library.Surge = Get("Surge");
            library.FoamFall = Get("FoamFall");

            // Quay Crab
            library.Scuttle = Get("Scuttle");
            library.ClawTell = Get("ClawTell");
            library.ClawSnap = Get("ClawSnap");
            library.ShellFlip = Get("ShellFlip");
            library.StoneSkid = Get("StoneSkid");
            library.ShellShatter = Get("ShellShatter");

            // Growth / Spitter
            library.BudRustle = Get("BudRustle");
            library.SeedFlight = Get("SeedFlight");
            library.SeedImpact = Get("SeedImpact");
            library.RootTear = Get("RootTear");

            // Soldiers & Echoes
            library.EchoRush = Get("EchoRush");
            library.SoldierSweep = Get("SoldierSweep");
            library.SpearBrace = Get("SpearBrace");
            library.PlateClose = Get("PlateClose");
            library.EchoBreak = Get("EchoBreak");

            // Mill Hare
            library.HareDig = Get("HareDig");
            library.HareKick = Get("HareKick");
            library.HareLand = Get("HareLand");
            library.RepeatWarning = Get("RepeatWarning");

            // Customs Machine & Guard-lord
            library.RearBell = Get("RearBell");
            library.Hook = Get("Hook");
            library.HookLow = Get("HookLow");
            library.HookThrust = Get("HookThrust");
            library.WardRise = Get("WardRise");
            library.WardOpen = Get("WardOpen");
            library.GuardDisarm = Get("GuardDisarm");

            // Mirror Ray
            library.DistantCall = Get("DistantCall");
            library.RayDive = Get("RayDive");
            library.RaySkim = Get("RaySkim");
            library.Breach = Get("Breach");
            library.RelayBreak = Get("RelayBreak");
            library.WakeReturn = Get("WakeReturn");
            library.WakeCancel = Get("WakeCancel");

            // Recovery & World
            library.Dissolve = Get("Dissolve");
            library.Reform = Get("Reform");
            library.Shard = Get("Shard");
            library.Travel = Get("Travel");
            library.Refuge = Get("Refuge");
            library.Alarm = Get("Alarm");

            // Ambient Beds & Gulls
            library.Harbour = Get("Harbour");
            library.HighWind = Get("HighWind");
            library.UnderSalt = Get("UnderSalt");
            library.ReturnHarbour = Get("ReturnHarbour");
            library.Gull1 = Get("Gull1");
            library.Gull2 = Get("Gull2");

            // Echo Flask & Healing
            library.FlaskDrink = Get("FlaskDrink");
            library.FlaskRefill = Get("FlaskRefill");
            library.HealthMote = Get("HealthMote");

            // Menu & UI
            library.MenuFocus = Get("MenuFocus");
            library.MenuConfirm = Get("MenuConfirm");
            library.MenuBack = Get("MenuBack");

            // Biome & Boss Music
            library.MusicTitle = Get("Music_Title");
            library.MusicAwakening = Get("Music_Awakening");
            library.MusicSnow = Get("Music_Snow");
            library.MusicFire = Get("Music_Fire");
            library.MusicGrass = Get("Music_Grass");
            library.MusicCoast = Get("Music_Coast");
            library.MusicDusk = Get("Music_Dusk");
            library.MusicBoss = Get("Music_Boss");

            // Living Biome Ambience & Low-HP Heartbeat
            library.AmbienceMeadowWind = Get("Ambience_MeadowWind");
            library.AmbienceCoastSurf = Get("Ambience_CoastSurf");
            library.AmbienceAlpineWind = Get("Ambience_AlpineWind");
            library.AmbienceForgeEmbers = Get("Ambience_ForgeEmbers");
            library.AmbienceMarshNight = Get("Ambience_MarshNight");
            library.SfxHeartbeat = Get("Sfx_Heartbeat");
        }

        static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
