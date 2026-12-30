using System;
using System.IO;
using System.Linq;
using Echo.Audio;
using Echo.Capital;
using Echo.Session;
using Echo.Story;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Makes a <see cref="StoryPageConfig"/> of every <c>Art/Blender/Claude/StoryPages/&lt;Stage&gt;/page.json</c>, with its
    /// pictures. Run with -executeMethod Echo.Editor.StoryPageBuilder.Build after a page has come or changed.
    /// </summary>
    public static class StoryPageBuilder
    {
        const string Source = "Art/Blender/Claude/StoryPages";
        const string ConfigFolder = "Assets/Echo/Config/Story";
        const string LinkFolder = "Assets/Echo/Resources/Story";
        const string PictureFolder = "Assets/Echo/Art/Story";
        const string MaterialPath = "Assets/Echo/Materials/StoryPage.mat";

        [MenuItem("Echo/Build Story Pages")]
        public static void Build()
        {
            if (!Directory.Exists(Source))
            {
                Debug.LogWarning($"[Echo] No story pages in {Source}.");
                return;
            }

            foreach (string folder in Directory.GetDirectories(Source).OrderBy(name => name))
            {
                if (File.Exists($"{folder}/page.json"))
                {
                    Build(Path.GetFileName(folder));
                }
            }

            AssetDatabase.SaveAssets();
        }

        static void Build(string stage)
        {
            // JsonUtility reads no arrays in arrays, and corners and moves are just that.
            string json = File.ReadAllText($"{Source}/{stage}/page.json");
            var book = JsonUtility.FromJson<Book>(Flat(json));
            var config = ArenaSceneBuilder.LoadOrCreateAsset<StoryPageConfig>($"{ConfigFolder}/{stage}.asset");
            if (ColorUtility.TryParseHtmlString($"#{book.paper}", out Color paper))
            {
                config.Paper = paper;
            }

            AudioLibrary sounds = AudioLibrary.Load();
            config.Material = Material();
            config.Pages = book.pages.Select(page => new StoryPageConfig.Page
            {
                Panels = page.panels.Select(panel => new StoryPageConfig.Panel
                {
                    Name = panel.name,
                    Shape = Pairs(panel.shape),
                    Enter = (StoryPageConfig.Enter)Enum.Parse(typeof(StoryPageConfig.Enter), panel.enter, ignoreCase: true),
                    Seconds = Mathf.Max(0.1f, panel.seconds),
                    Ink = panel.ink,
                    Shake = panel.shake,
                    Asks = panel.asks,
                    Sound = Sound(sounds, stage, panel),
                    Layers = panel.layers.Select(layer => new StoryPageConfig.Layer
                    {
                        Picture = Picture(stage, layer.file),
                        From = new Vector3(layer.from[0], layer.from[1], layer.from[2]),
                        To = new Vector3(layer.to[0], layer.to[1], layer.to[2]),
                        Adds = layer.blend == "add",
                        Alpha = layer.alpha != null && layer.alpha.Length == 2 ? new Vector2(layer.alpha[0], layer.alpha[1]) : Vector2.one,
                        When = layer.when != null && layer.when.Length == 2 ? new Vector2(layer.when[0], layer.when[1]) : Vector2.zero,
                        Drawn = layer.drawn,
                        Dye = Mathf.Clamp(layer.dye, 0, PlayerDeviceRoster.MaxPlayers),
                        Only = Mathf.Clamp(layer.only, 0, 5),
                        Needs = Mathf.Clamp(layer.needs, 0, WhoIsLeft.Most - 1),
                        Lacks = Mathf.Clamp(layer.lacks, 0, WhoIsLeft.Most - 1),
                    }).ToArray(),
                }).ToArray(),
            }).ToArray();
            EditorUtility.SetDirty(config);
            foreach (string old in Directory.GetFiles($"{PictureFolder}/{stage}", "*.png").Where(path => !File.Exists($"{Source}/{stage}/{Path.GetFileName(path)}")))
            {
                AssetDatabase.DeleteAsset(old.Replace('\\', '/'));
            }

            var link = ArenaSceneBuilder.LoadOrCreateAsset<StoryPageLink>($"{LinkFolder}/{stage}.asset");
            link.Config = config;
            EditorUtility.SetDirty(link);
            Debug.Log($"[Echo] Story of {stage}: {config.Pages.Length} pages, {config.Pages.Sum(page => page.Panels.Length)} panels.");
        }

        /// <summary>[[x,y],[x,y]] becomes [x,y,x,y]; everything else stays.</summary>
        static string Flat(string json)
        {
            string tight = System.Text.RegularExpressions.Regex.Replace(json, @"\s+(?=[\[\]\d\-])|(?<=[\[\],])\s+", "");
            return System.Text.RegularExpressions.Regex.Replace(tight, @"\[\[([-\d.,eE\[\]]*)\]\]", match => $"[{match.Groups[1].Value.Replace("],[", ",")}]");
        }

        static Vector2[] Pairs(float[] numbers)
        {
            var pairs = new Vector2[numbers.Length / 2];
            for (int i = 0; i < pairs.Length; i++)
            {
                pairs[i] = new Vector2(numbers[i * 2], numbers[i * 2 + 1]);
            }

            return pairs;
        }

        static AudioClip Sound(AudioLibrary sounds, string stage, BookPanel panel)
        {
            if (string.IsNullOrEmpty(panel.sound) || sounds == null)
            {
                return null;
            }

            AudioClip clip = sounds.AllEntries().FirstOrDefault(entry => entry.Name == panel.sound).Clip;
            if (clip == null)
            {
                Debug.LogWarning($"[Echo] {stage}/{panel.name}: no sound called {panel.sound}.");
            }

            return clip;
        }

        static Material Material()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Echo/UI/Story"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            return material;
        }

        static Texture2D Picture(string stage, string file)
        {
            string from = $"{Source}/{stage}/{file}";
            string path = $"{PictureFolder}/{stage}/{file}";
            if (!File.Exists(from))
            {
                Debug.LogWarning($"[Echo] {from} is missing.");
                return null;
            }

            // What it was made from is noted beside it: the dates of files say nothing after a checkout.
            byte[] fresh = File.ReadAllBytes(from);
            string made = Hash128.Compute(fresh).ToString();
            if (File.Exists(path) && AssetImporter.GetAtPath(path)?.userData == made)
            {
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            // Sides that four divides can be compressed to a quarter of the memory; two pixels more or less nobody sees.
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            picture.LoadImage(fresh);
            int width = Mathf.Max(4, Mathf.RoundToInt(picture.width / 4f) * 4);
            int height = Mathf.Max(4, Mathf.RoundToInt(picture.height / 4f) * 4);
            string temporary = $"Temp/{stage}_{file}";
            File.WriteAllBytes(temporary, Fitted(picture, width, height).EncodeToPNG());
            Texture2D imported = InterfaceKitBuilder.ImportPicture(temporary, path, 2048);
            File.Delete(temporary);
            AssetImporter.GetAtPath(path).userData = made;
            AssetDatabase.WriteImportSettingsIfDirty(path);
            return imported;
        }

        static Texture2D Fitted(Texture2D picture, int width, int height)
        {
            if (picture.width == width && picture.height == height)
            {
                return picture;
            }

            picture.wrapMode = TextureWrapMode.Clamp;
            var fitted = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = picture.GetPixelBilinear((x + 0.5f) / width, (y + 0.5f) / height);
                }
            }

            fitted.SetPixels(pixels);
            fitted.Apply();
            return fitted;
        }

        // ---- page.json ----------------------------------------------------------------------------------------------

        [Serializable]
        sealed class Book
        {
            public string paper = "";
            public BookPage[] pages = Array.Empty<BookPage>();
        }

        [Serializable]
        sealed class BookPage
        {
            public BookPanel[] panels = Array.Empty<BookPanel>();
        }

        [Serializable]
        sealed class BookPanel
        {
            public string name = "";
            public float[] shape = Array.Empty<float>();
            public string enter = "fade";
            public float seconds = 3f;
            public float ink = 0.007f;
            public BookLayer[] layers = Array.Empty<BookLayer>();
            public float shake;
            public string sound = "";
            public bool asks;
        }

        [Serializable]
        sealed class BookLayer
        {
            public string file = "";
            public float[] from = Array.Empty<float>();
            public float[] to = Array.Empty<float>();
            public string blend = "normal";
            public float[] alpha = Array.Empty<float>();
            public float[] when = Array.Empty<float>();
            public bool drawn;
            public int dye;
            public int only;
            public int needs;
            public int lacks;
        }
    }
}
