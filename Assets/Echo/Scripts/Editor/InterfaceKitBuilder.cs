using System.IO;
using Echo.UI;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Brings in what <c>Art/Blender/Claude/InterfaceKit</c> draws: the small pictures (<see cref="EchoGlyphs"/>) and the two
    /// guards of the comparison page (<see cref="GuardFigures"/>). Run with -executeMethod Echo.Editor.InterfaceKitBuilder.Build.
    /// </summary>
    public static class InterfaceKitBuilder
    {
        const string Source = "Art/Blender/Claude/InterfaceKit";
        const string Folder = "Assets/Echo/Art/UI/Kit";
        const string Resources = "Assets/Echo/Resources";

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
            glyphs.Moves = new Sprite[6];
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
            glyphs.Glow = Glyph("glow");
            glyphs.Blot = Glyph("blot");
            glyphs.Air = Glyph("air");
            glyphs.Numerals = ImportPicture($"{Source}/glyphs/numerals.png", $"{Folder}/numerals.png", 2048, crisp: true);
            EditorUtility.SetDirty(glyphs);

            var figures = ArenaSceneBuilder.LoadOrCreateAsset<GuardFigures>($"{Resources}/GuardFigures.asset");
            figures.Amber = Figures("amber");
            figures.Teal = Figures("teal");
            EditorUtility.SetDirty(figures);
            AssetDatabase.SaveAssets();
            Debug.Log("[Echo] Interface kit ready.");
        }

        static Texture2D[] Figures(string name)
        {
            int count = 0;
            while (File.Exists($"{Source}/{name}_{count:00}.png"))
            {
                count++;
            }

            var frames = new Texture2D[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = ImportPicture($"{Source}/{name}_{i:00}.png", $"{Folder}/{name}_{i:00}.png", 2048);
            }

            return frames;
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
