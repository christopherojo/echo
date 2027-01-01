using System;
using System.Collections.Generic;
using System.IO;
using Echo.Audio;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Configures import settings for all Echo WAV cues (DecompressOnLoad PCM for mono SFX/UI, Streaming Vorbis for the
    /// stereo ambient beds and music tracks, Vorbis held in memory for the tense layers, which have to start on the beat) and builds <c>Assets/Echo/Resources/AudioLibrary.asset</c>.
    /// </summary>
    public static class AudioLibraryBuilder
    {
        public const string CombatFolder = "Assets/Echo/Audio/Combat";
        public const string SaltcoastFolder = "Assets/Echo/Audio/Saltcoast";
        public const string UIFolder = "Assets/Echo/Audio/UI";
        public const string MusicFolder = "Assets/Echo/Audio/Music";
        public const string AmbienceFolder = "Assets/Echo/Audio/Ambience";
        public const string SfxFolder = "Assets/Echo/Audio/Sfx";
        public const string FightFolder = "Assets/Echo/Audio/Fight";
        public const string MixAssetPath = "Assets/Echo/Config/SoundMix.asset";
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
            "Ambience_FogWind",
            "Music_Waking",
            "Music_LastFight",
            "Music_Credits",
            "Ambience_Gorge",
            "Music_Wright",
            "Ambience_Mile",
        };

        /// <summary>Stereo loops that are not streamed: they are lined up with another piece to the sample.</summary>
        static readonly string[] InMemoryPrefixes = { "Music_Tense", "Music_Mile" };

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
            ImportFolder(FightFolder, clipsByName);

            AudioLibrary library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryAssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(library, LibraryAssetPath);
            }

            AssignAll(library, clipsByName);
            library.Takes = GatherTakes(clipsByName);
            library.Mix = LoadOrCreateMix();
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
                bool inMemory = Array.Exists(InMemoryPrefixes, prefix => clipName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
                ConfigureImporter(path, inMemory || StereoStreamingCues.Contains(clipName), inMemory);

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                {
                    throw new InvalidOperationException($"Failed to load AudioClip at {path}");
                }

                clipsByName[clipName] = clip;
            }
        }

        static void ConfigureImporter(string assetPath, bool isAmbientBed, bool inMemory)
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
            AudioClipLoadType wantLoadType = inMemory ? AudioClipLoadType.CompressedInMemory : isAmbientBed ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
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
                    throw new FileNotFoundException($"Required WAV '{name}.wav' was not found under {CombatFolder}, {SaltcoastFolder}, {UIFolder}, {MusicFolder}, {AmbienceFolder}, {SfxFolder}, or {FightFolder}.");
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

            // The Last Span
            library.WrightTell = Get("WrightTell");
            library.WrightCast = Get("WrightCast");
            library.WrightHum = Get("WrightHum");
            library.WrightTaut = Get("WrightTaut");
            library.WrightStrain = Get("WrightStrain");
            library.WrightPinLand = Get("WrightPinLand");
            library.WrightPinBlow = Get("WrightPinBlow");
            library.WrightPinFast = Get("WrightPinFast");
            library.WrightPinTorn = Get("WrightPinTorn");
            library.WrightPinDrag = Get("WrightPinDrag");
            library.WrightDrum = Get("WrightDrum");
            library.WrightWinch = Get("WrightWinch");
            library.WrightZip = Get("WrightZip");
            library.WrightRipple = Get("WrightRipple");
            library.WrightBlow = Get("WrightBlow");
            library.WrightStep = Get("WrightStep");
            library.WrightBreath = Get("WrightBreath");
            library.WrightFall = Get("WrightFall");
            library.BridgeUp = Get("BridgeUp");
            library.BridgeRests = Get("BridgeRests");
            library.AmbienceGorge = Get("Ambience_Gorge");
            library.MusicWright = Get("Music_Wright");
            library.MusicTenseWright = Get("Music_TenseWright");

            // The reworked bosses (Art/Audio/Claude/make_bosses.py)
            library.ThornBurst = Get("ThornBurst");
            library.ThornCreep = Get("ThornCreep");
            library.StagTearLoose = Get("StagTearLoose");
            library.RamPerchStomp1 = Get("RamPerchStomp1");
            library.RamPerchStomp2 = Get("RamPerchStomp2");
            library.RamPerchStomp3 = Get("RamPerchStomp3");
            library.RamGale = Get("RamGale");
            library.RamBlast = Get("RamBlast");
            library.RamToll = Get("RamToll");
            library.RamEchoRun = Get("RamEchoRun");
            library.FerryEchoStamp = Get("FerryEchoStamp");
            library.FerryEchoRun = Get("FerryEchoRun");
            library.FerryOarHold = Get("FerryOarHold");
            library.HeronTear = Get("HeronTear");
            library.HeronBuckle = Get("HeronBuckle");
            library.RayFront = Get("RayFront");
            library.LordStagger = Get("LordStagger");
            library.BossSeesYou = Get("BossSeesYou");
            library.DoubleEchoClash = Get("DoubleEchoClash");
            library.DoubleSwordUp = Get("DoubleSwordUp");
            library.DoubleSwap = Get("DoubleSwap");
            library.WrightPinHalf = Get("WrightPinHalf");
            library.WrightEndSlips = Get("WrightEndSlips");
            library.WrightEndGrips = Get("WrightEndGrips");
            library.WrightHoist = Get("WrightHoist");
            library.WrightSwing = Get("WrightSwing");
            library.WrightComesDown = Get("WrightComesDown");
            library.WrightEchoCatch = Get("WrightEchoCatch");
            library.PangolinEchoOut = Get("PangolinEchoOut");
            library.PangolinEchoGathers = Get("PangolinEchoGathers");
            library.PangolinEchoRoll = Get("PangolinEchoRoll");
            library.PangolinPieces = Get("PangolinPieces");
            library.PangolinPaw = Get("PangolinPaw");
            library.PangolinLoose = Get("PangolinLoose");
            library.KeeperCast = Get("KeeperCast");
            library.KeeperCastLands = Get("KeeperCastLands");
            library.KeeperChainDrag = Get("KeeperChainDrag");
            library.KeeperHook = Get("KeeperHook");
            library.KeeperEchoOut = Get("KeeperEchoOut");
            library.KeeperLampDims = Get("KeeperLampDims");
            library.KeeperLampWakes = Get("KeeperLampWakes");

            // The Tangled Mile (Art/Audio/Claude/make_mile.py)
            library.MileLamp1 = Get("MileLamp1");
            library.MileLamp2 = Get("MileLamp2");
            library.MileLamp3 = Get("MileLamp3");
            library.MileGo = Get("MileGo");
            library.MileBell = Get("MileBell");
            library.MileMedalBronze = Get("MileMedalBronze");
            library.MileMedalSilver = Get("MileMedalSilver");
            library.MileMedalGold = Get("MileMedalGold");
            library.MileMissed = Get("MileMissed");
            library.SnatcherSnap = Get("SnatcherSnap");
            library.SnatcherCreak = Get("SnatcherCreak");
            library.KnotBreaks = Get("KnotBreaks");
            library.KnotHolds = Get("KnotHolds");
            library.HammerFalls = Get("HammerFalls");
            library.HammerCreak = Get("HammerCreak");
            library.MilePush = Get("MilePush");
            library.MusicMileBeat = Get("Music_MileBeat");
            library.MusicMileBronze = Get("Music_MileBronze");
            library.MusicMileSilver = Get("Music_MileSilver");
            library.MusicMileGold = Get("Music_MileGold");
            library.AmbienceMile = Get("Ambience_Mile");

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
            library.EchoBreak = Get("Sfx_EchoBurst");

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

            // Claude's sounds, the waking and the tense layers
            library.BowDraw = Get("Sfx_BowDraw");
            library.BowLoose = Get("Sfx_BowLoose");
            library.WaterSpout = Get("Sfx_WaterSpout");
            library.WingSweep = Get("Sfx_WingSweep");
            library.StoneGrind = Get("Sfx_StoneGrind");
            library.StoneSlam = Get("Sfx_StoneSlam");
            library.BellHollow = Get("Sfx_BellHollow");
            library.SwordStuck = Get("Sfx_SwordStuck");
            library.SwordPull = Get("Sfx_SwordPull");
            library.ParryRing = Get("Sfx_ParryRing");
            library.BossFall = Get("Sfx_BossFall");
            library.LastFound = Get("Sfx_LastFound");
            library.SoftDeath = Get("Sfx_SoftDeath");
            library.WakingGather = Get("Sfx_WakingGather");
            library.BladeTell = Get("Sfx_BladeTell");
            library.Gleam = Get("Sfx_Gleam");
            library.LifeDraw = Get("Sfx_LifeDraw");
            library.AmbienceFogWind = Get("Ambience_FogWind");
            library.MusicWaking = Get("Music_Waking");
            library.MusicTenseAwakening = Get("Music_TenseAwakening");
            library.MusicTenseSnow = Get("Music_TenseSnow");
            library.MusicTenseFire = Get("Music_TenseFire");
            library.MusicTenseGrass = Get("Music_TenseGrass");
            library.MusicTenseCoast = Get("Music_TenseCoast");
            library.MusicTenseDusk = Get("Music_TenseDusk");
            library.MusicTenseBoss = Get("Music_TenseBoss");

            // The fighting (Art/Audio/Claude/make_fight.py)
            library.HeavyFull = Get("HeavyFull");
            library.ChargeLevel1 = Get("ChargeLevel1");
            library.ChargeLevel2 = Get("ChargeLevel2");
            library.LungeHeavy = Get("LungeHeavy");
            library.Plunge = Get("Plunge");
            library.ParryRaise = Get("ParryRaise");
            library.Touchdown = Get("Touchdown");
            library.EchoSwing = Get("EchoSwing");
            library.HitHeavy = Get("HitHeavy");
            library.EchoBite = Get("EchoBite");
            library.HurtLight = Get("HurtLight");
            library.HurtHeavy = Get("HurtHeavy");
            library.SpearThrust = Get("SpearThrust");
            library.HollowTell = Get("HollowTell");
            library.ChainTell = Get("ChainTell");
            library.HookFling = Get("HookFling");
            library.HoofTell = Get("HoofTell");
            library.Stampede = Get("Stampede");
            library.SaltTell = Get("SaltTell");
            library.SaltRush = Get("SaltRush");
            library.EmberTell = Get("EmberTell");
            library.EmberRush = Get("EmberRush");
            library.WingTell = Get("WingTell");
            library.WingDive = Get("WingDive");
            library.WoodTell = Get("WoodTell");
            library.WoodLash = Get("WoodLash");
            library.BellTell = Get("BellTell");
            library.BellToll = Get("BellToll");
            library.LightTell = Get("LightTell");
            library.LightSnap = Get("LightSnap");
            library.IceTell = Get("IceTell");
            library.IceShot = Get("IceShot");
            library.PotTell = Get("PotTell");
            library.PotLob = Get("PotLob");
            library.SlagLand = Get("SlagLand");
            library.RamClick = Get("RamClick");
            library.RamRun = Get("RamRun");
            library.RamSweepTell = Get("RamSweepTell");
            library.RamSweep = Get("RamSweep");
            library.RamHooves = Get("RamHooves");
            library.RamCrash = Get("RamCrash");
            library.RamRoar = Get("RamRoar");
            library.StagScrape = Get("StagScrape");
            library.StagRun = Get("StagRun");
            library.StagRakeTell = Get("StagRakeTell");
            library.StagRake = Get("StagRake");
            library.StagHoof = Get("StagHoof");
            library.StagSnag = Get("StagSnag");
            library.StagPeal = Get("StagPeal");
            library.StagCall = Get("StagCall");
            library.PangolinCurl = Get("PangolinCurl");
            library.PangolinRoll = Get("PangolinRoll");
            library.PangolinBounce = Get("PangolinBounce");
            library.PangolinCrack = Get("PangolinCrack");
            library.PangolinRattle = Get("PangolinRattle");
            library.PangolinWhip = Get("PangolinWhip");
            library.PangolinClaw = Get("PangolinClaw");
            library.PangolinThrow = Get("PangolinThrow");
            library.BladeStick = Get("BladeStick");
            library.TooFast = Get("TooFast");
            library.PourTell = Get("PourTell");
            library.PangolinPour = Get("PangolinPour");
            library.HeronTell = Get("HeronTell");
            library.HeronSpear = Get("HeronSpear");
            library.HeronWingsTell = Get("HeronWingsTell");
            library.HeronWings = Get("HeronWings");
            library.HeronCall = Get("HeronCall");
            library.RayTell = Get("RayTell");
            library.RayLash = Get("RayLash");
            library.LordTell = Get("LordTell");
            library.LordLand = Get("LordLand");
            library.MachineTell = Get("MachineTell");
            library.MachineCharge = Get("MachineCharge");
            library.MachineSlamTell = Get("MachineSlamTell");
            library.MachineSlam = Get("MachineSlam");
            library.MachineSpin = Get("MachineSpin");
            library.HareTell = Get("HareTell");
            library.HoundGrowl = Get("HoundGrowl");
            library.HoundSnap = Get("HoundSnap");
            library.HoundLeap = Get("HoundLeap");
            library.HoundHowl = Get("HoundHowl");
            library.KeeperTell = Get("KeeperTell");
            library.KeeperPole = Get("KeeperPole");
            library.DoubleTell = Get("DoubleTell");
            library.AxeTell = Get("AxeTell");
            library.AxeSwing = Get("AxeSwing");
            library.IsleCrash = Get("IsleCrash");
            library.IsleLock = Get("IsleLock");
            library.KeeperFalseEnd = Get("KeeperFalseEnd");
            library.KeeperHeart = Get("KeeperHeart");
            library.KeeperRise = Get("KeeperRise");
            library.ParryStar = Get("ParryStar");
            library.MusicLastFight = Get("Music_LastFight");
            library.MusicCredits = Get("Music_Credits");
        }

        /// <summary>Light1 with Light1_2, Light1_3 ...: the takes stand beside each other by their names.</summary>
        static ClipTakes[] GatherTakes(Dictionary<string, AudioClip> clips)
        {
            var names = new List<string>(clips.Keys);
            names.Sort(StringComparer.Ordinal);
            var all = new List<ClipTakes>();
            foreach (string name in names)
            {
                if (!clips.ContainsKey(name + "_2"))
                {
                    continue;
                }

                var takes = new List<AudioClip> { clips[name] };
                for (int i = 2; clips.TryGetValue(name + "_" + i, out AudioClip take); i++)
                {
                    takes.Add(take);
                }

                all.Add(new ClipTakes { Clips = takes.ToArray() });
            }

            return all.ToArray();
        }

        static SoundMix LoadOrCreateMix()
        {
            var mix = AssetDatabase.LoadAssetAtPath<SoundMix>(MixAssetPath);
            if (mix == null)
            {
                mix = ScriptableObject.CreateInstance<SoundMix>();
                AssetDatabase.CreateAsset(mix, MixAssetPath);
            }

            return mix;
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
