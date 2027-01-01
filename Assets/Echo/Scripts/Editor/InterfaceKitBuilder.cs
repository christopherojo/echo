using System.IO;
using System.Linq;
using Echo.Menus;
using Echo.UI;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Brings in what <c>Art/Blender/Claude/InterfaceKit</c> draws: the small pictures (<see cref="EchoGlyphs"/>) and the
    /// guard of the comparison page (<see cref="GuardFigures"/>); what is dyed of the guards on the road (<see cref="RoadDye"/>) and
    /// the bosses under their cross (<see cref="BossSigns"/>); then the crown and the cloak (<see cref="CrownAndCloakBuilder"/>). Run with -executeMethod Echo.Editor.InterfaceKitBuilder.Build.
    /// </summary>
    public static class InterfaceKitBuilder
    {
        const string Source = "Art/Blender/Claude/InterfaceKit";
        const string Folder = "Assets/Echo/Art/UI/Kit";
        const string Resources = "Assets/Echo/Resources";
        const string RoadSource = "Art/Blender/Claude/TravelCard";
        const string RoadFolder = "Assets/Echo/Art/UI/Travel";
        const string BossSource = "Art/Blender/Claude/BossSigns";

        /// <summary>Whose picture stands for the last blow of a stage.</summary>
        static readonly (string scene, string picture)[] Bosses =
        {
            (SceneNames.Awakening, "MillHare"),
            (SceneNames.WarFront, "GuardLord"),
            (SceneNames.SaltPans, "MirrorRay"),
            (SceneNames.Greenwood, "BelfryStag"),
            (SceneNames.MusterGround, "DrumCaptain"),
            (SceneNames.BuriedPass, "ClockhornRam"),
            (SceneNames.Ashforge, "KilnPangolin"),
            (SceneNames.LastSpan, "Cablewright"),
            (SceneNames.Fenlight, "LanternHeron"),
            (SceneNames.FenFerry, "FerryWarden"),
            (SceneNames.LostValley, "ValleyHounds"),
            (SceneNames.OldCapital, "LanternKeeper"),
        };

        /// <summary>One picture for each UpgradeKind, in its order.</summary>
        static readonly string[] Gains = { "gain_blade", "gain_life", "gain_speed", "gain_long", "gain_echo", "gain_run", "gain_roll", "gain_guard", "gain_drop" };

        [MenuItem("Echo/Build Interface Kit")]
        public static void Build()
        {
            var glyphs = ArenaSceneBuilder.LoadOrCreateAsset<EchoGlyphs>($"{Resources}/EchoGlyphs.asset");
            glyphs.Deal = Glyph("deal");
            glyphs.Take = Glyph("take");
            glyphs.Mask = Glyph("mask");
            glyphs.Fall = Glyph("fall");
            glyphs.Hand = Glyph("hand");
            glyphs.Hare = Glyph("hare");
            glyphs.Guard = Glyph("guard");
            glyphs.Shard = Glyph("shard");
            glyphs.Arrow = Glyph("arrow");
            glyphs.Seal = Glyph("seal");
            glyphs.PadSouth = Glyph("pad_south");
            glyphs.PadWest = Glyph("pad_west");
            glyphs.PadNorth = Glyph("pad_north");
            glyphs.PadTrigger = Glyph("pad_trigger");
            glyphs.PadShoulder = Glyph("pad_shoulder");
            glyphs.KeySpace = Glyph("space");
            glyphs.KeyShift = Glyph("key_shift");
            glyphs.KeyJ = Glyph("key_j");
            glyphs.KeyK = Glyph("key_k");
            glyphs.KeyE = Glyph("key_e");
            glyphs.PadBumper = Glyph("pad_bumper");
            glyphs.CrossUp = Glyph("cross_up");
            glyphs.CrossDown = Glyph("cross_down");
            glyphs.CrossLeft = Glyph("cross_left");
            glyphs.CrossRight = Glyph("cross_right");
            glyphs.KeyQ = Glyph("key_q");
            glyphs.KeyTab = Glyph("key_tab");
            glyphs.KeyNumbers = new[] { Glyph("key_1"), Glyph("key_2"), Glyph("key_3") };
            glyphs.KeysArrows = Glyph("keys_arrows");
            glyphs.Pressed = Directory.GetFiles($"{Source}/glyphs", "press_*.png").Select(file => Path.GetFileNameWithoutExtension(file).Substring("press_".Length))
                .OrderBy(name => name, System.StringComparer.Ordinal)
                .Select(name => new EchoGlyphs.ButtonPicture { Name = name, Picture = Glyph($"press_{name}") }).ToArray();
            // A path of the input system has a / where the name of the file has a _.
            glyphs.PlayStation = Directory.GetFiles($"{Source}/glyphs", "ps_*.png").Select(file => Path.GetFileNameWithoutExtension(file).Substring("ps_".Length))
                .OrderBy(name => name, System.StringComparer.Ordinal)
                .Select(name => new EchoGlyphs.ButtonPicture { Name = name.Replace('_', '/'), Picture = Glyph($"ps_{name}") }).ToArray();
            glyphs.Flask = Glyph("flask");
            glyphs.FlaskFull = Glyph("flask_full");
            glyphs.Gains = Gains.Select(Glyph).ToArray();
            glyphs.Moves = new Sprite[System.Enum.GetValues(typeof(Echo.Tutorial.PlayerAbility)).Length];
            for (int i = 0; i < glyphs.Moves.Length; i++)
            {
                glyphs.Moves[i] = Glyph($"move_{i}");
            }

            glyphs.Petal = Glyph("petal");
            glyphs.Heart = Glyph("heart");
            glyphs.Twig = Glyph("twig");
            glyphs.Rule = Glyph("rule");
            glyphs.Stroke = Glyph("stroke");
            glyphs.Board = Glyph("board");
            glyphs.Diamond = Glyph("diamond");
            glyphs.Ring = Glyph("ring");
            glyphs.TooFast = Glyph("too_fast");
            glyphs.Glow = Glyph("glow");
            glyphs.Blot = Glyph("blot");
            glyphs.Air = Glyph("air");
            glyphs.Blossom = Glyph("blossom");
            glyphs.Numerals = ImportPicture($"{Source}/glyphs/numerals.png", $"{Folder}/numerals.png", 2048, crisp: true);
            glyphs.Title = Glyph("title");
            glyphs.TitleEcho = Glyph("title_echo");
            glyphs.Letters = Letters();
            EditorUtility.SetDirty(glyphs);

            var figures = ArenaSceneBuilder.LoadOrCreateAsset<GuardFigures>($"{Resources}/GuardFigures.asset");
            figures.Frames = Pictures(Source, "guard", Folder, 2048);
            figures.Dyes = Pictures(Source, "guard_dye", Folder, 2048);
            EditorUtility.SetDirty(figures);

            // The pictures these lie on come with the road (WarFrontSceneBuilder).
            var road = ArenaSceneBuilder.LoadOrCreateAsset<RoadDye>($"{Resources}/RoadDye.asset");
            road.Running = Pictures(RoadSource, "run_dye", RoadFolder, 512);
            road.Standing = Pictures(RoadSource, "stand_dye", RoadFolder, 512);
            EditorUtility.SetDirty(road);

            var signs = ArenaSceneBuilder.LoadOrCreateAsset<BossSigns>($"{Resources}/BossSigns.asset");
            signs.Signs = Bosses.Select(boss => new BossSigns.Sign { Scene = boss.scene, Picture = BossPicture(boss.picture) }).ToArray();
            signs.Cross = BossPicture("cross");
            signs.CrossEdge = BossPicture("cross_edge");
            EditorUtility.SetDirty(signs);
            CrownAndCloakBuilder.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Echo] Interface kit ready.");
        }

        /// <summary>The handwriting: its picture, and from letters.json which sign is where in it.</summary>
        static Handwriting Letters()
        {
            LetterList list = JsonUtility.FromJson<LetterList>(File.ReadAllText($"{Source}/glyphs/letters.json"));
            return new Handwriting
            {
                Picture = ImportPicture($"{Source}/glyphs/letters.png", $"{Folder}/letters.png", 2048, crisp: true),
                Order = list.order,
                Across = list.across,
                Rows = list.rows,
                From = list.from,
                To = list.to,
            };
        }

        [System.Serializable]
        sealed class LetterList
        {
            public string order;
            public int across;
            public int rows;
            public float[] from;
            public float[] to;
        }

        /// <summary>All pictures called name_00.png and on.</summary>
        static Texture2D[] Pictures(string source, string name, string folder, int size)
        {
            int count = 0;
            while (File.Exists($"{source}/{name}_{count:00}.png"))
            {
                count++;
            }

            var frames = new Texture2D[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = ImportPicture($"{source}/{name}_{i:00}.png", $"{folder}/{name}_{i:00}.png", size);
            }

            return frames;
        }

        static Sprite BossPicture(string name)
        {
            string path = $"{Folder}/boss_{name}.png";
            ImportPicture($"{BossSource}/{name}.png", path, 256, crisp: true, sprite: true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite Glyph(string name)
        {
            string from = $"{Source}/glyphs/{name}.png";
            if (!File.Exists(from))
            {
                Debug.LogWarning($"[Echo] {from} is missing; that sign stays empty.");
                return null;
            }

            string path = $"{Folder}/{name}.png";
            ImportPicture(from, path, 2048, crisp: true, sprite: true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Copies a picture into the project, if it is new or has changed, and imports it for the interface.
        /// </summary>
        /// <param name="crisp">Small and drawn: not compressed, and with smaller versions for when it is shown smaller.</param>
        internal static Texture2D ImportPicture(string from, string path, int size, bool crisp = false, bool sprite = false)
        {
            ArenaSceneBuilder.EnsureFolder(Path.GetDirectoryName(path));
            byte[] fresh = File.ReadAllBytes(from);
            if (!File.Exists(path) || !Same(fresh, File.ReadAllBytes(path)))
            {
                File.WriteAllBytes(path, fresh);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterType type = sprite ? TextureImporterType.Sprite : TextureImporterType.GUI;
            TextureImporterCompression compression = crisp ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            if (importer.textureType != type || importer.maxTextureSize != size || importer.textureCompression != compression)
            {
                importer.textureType = type;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = crisp;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = size;
                importer.textureCompression = compression;
                if (sprite)
                {
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMode = (int)SpriteImportMode.Single;
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                }

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
