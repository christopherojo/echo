using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.UI;
using Echo.World;
using UnityEditor;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Brings in the nine pieces of the crown and its three clasps (<see cref="CrownArt"/>, from <c>Art/Blender/Claude/Crown</c>)
    /// and cuts the cloth out of the guard's body so that it can be dyed (<see cref="CloakArt"/>). Part of
    /// InterfaceKitBuilder.Build; run that again whenever the guard's model has changed.
    /// </summary>
    public static class CrownAndCloakBuilder
    {
        const string CrownSource = "Art/Blender/Claude/Crown";
        const string CrownFolder = "Assets/Echo/Art/UI/Crown";
        const string CloakSource = "Art/Blender/Claude/InterfaceKit/cloak.json";
        const string Resources = "Assets/Echo/Resources";

        [MenuItem("Echo/Build Crown And Cloak")]
        public static void Build()
        {
            BuildCrown();
            BuildCloak();
            AssetDatabase.SaveAssets();
        }

        static void BuildCrown()
        {
            ArenaSceneBuilder.EnsureFolder(CrownFolder);
            string model = $"{CrownFolder}/Crown.fbx";
            File.Copy($"{CrownSource}/Crown.fbx", model, true);
            AssetDatabase.ImportAsset(model, ImportAssetOptions.ForceUpdate);
            var importer = (ModelImporter)AssetImporter.GetAtPath(model);
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.isReadable = true;
            importer.SaveAndReimport();

            var art = ArenaSceneBuilder.LoadOrCreateAsset<CrownArt>($"{Resources}/CrownArt.asset");
            Material gold = MillToSaltcoastBuilder.PaintedMaterial("CR_painted", outlined: true, CrownFolder);
            Material stone = Coloured("CR_light", "Echo/Glow", new Color(1f, 0.81f, 0.45f), 2.6f);
            art.Metal = new[] { gold, stone };
            art.Veil = Coloured("CR_veil", "Echo/Trail", new Color(1f, 0.77f, 0.38f), 1.6f);
            art.Veil.SetFloat("_Alpha", 1f);
            art.Models = new Mesh[CrownArt.Parts];
            art.Pictures = new Sprite[CrownArt.Parts];
            art.Lines = new Sprite[CrownArt.Parts];
            art.Places = Places();
            GameObject whole = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            for (int i = 0; i < CrownArt.Parts; i++)
            {
                art.Models[i] = Upright(whole, $"Piece_{i + 1}");
                art.Pictures[i] = Picture($"piece_{i + 1}");
                art.Lines[i] = Picture($"line_{i + 1}");
            }

            EditorUtility.SetDirty(art);
            Debug.Log("[Echo] The crown's nine pieces and three clasps are ready.");
        }

        static Material Coloured(string name, string shader, Color color, float strength)
        {
            Material material = MillToSaltcoastBuilder.ModelMaterial(name, shader, CrownFolder);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Strength", strength);
            return material;
        }

        static Sprite Picture(string name)
        {
            string path = $"{CrownFolder}/{name}.png";
            InterfaceKitBuilder.ImportPicture($"{CrownSource}/pictures/{name}.png", path, 2048, crisp: true, sprite: true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>One piece as a mesh that stands by itself: the model's turning and size worked in, its metal first and its stones second.</summary>
        static Mesh Upright(GameObject whole, string name)
        {
            MeshFilter filter = whole.GetComponentsInChildren<MeshFilter>(true).First(one => one.name == name);
            Material[] materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
            Matrix4x4 place = whole.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            place.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
            var parts = new List<CombineInstance>();
            foreach (string wanted in new[] { "CR_painted", "CR_light" })
            {
                int slot = Array.FindIndex(materials, one => one != null && one.name.StartsWith(wanted, StringComparison.Ordinal));
                if (slot < 0 || slot >= filter.sharedMesh.subMeshCount)
                {
                    throw new InvalidOperationException($"{name} has no {wanted}.");
                }

                parts.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = slot, transform = place });
            }

            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(parts.ToArray(), mergeSubMeshes: false, useMatrices: true);
            mesh.RecalculateBounds();
            return Saved(mesh, $"{CrownFolder}/{name}.asset");
        }

        /// <summary>Into the asset at <paramref name="path"/>; one that is there already keeps its links.</summary>
        static Mesh Saved(Mesh mesh, string path)
        {
            var there = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (there == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, there);
            EditorUtility.SetDirty(there);
            UnityEngine.Object.DestroyImmediate(mesh);
            return there;
        }

        /// <summary>The middles of the parts out of Crown.json: "places":{"1":[x,y], ...}.</summary>
        static Vector2[] Places()
        {
            string json = File.ReadAllText($"{CrownSource}/Crown.json");
            var places = new Vector2[CrownArt.Parts];
            string list = json.Substring(json.IndexOf("\"places\"", StringComparison.Ordinal));
            for (int i = 0; i < places.Length; i++)
            {
                int from = list.IndexOf($"\"{i + 1}\"", StringComparison.Ordinal);
                int open = list.IndexOf('[', from) + 1;
                string[] pair = list.Substring(open, list.IndexOf(']', open) - open).Split(',');
                places[i] = new Vector2(Number(pair[0]), Number(pair[1]));
            }

            return places;
        }

        static float Number(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        // ---- the cloak -----------------------------------------------------------------------------------------------

        [Serializable]
        sealed class Cloth
        {
            public float[] points;
        }

        /// <summary>
        /// Copies the guard's body and moves the triangles of its cloth into a part of their own. Which they are is known from
        /// Blender as places in the body's box, so it does not matter how the import has ordered and turned them.
        /// </summary>
        static void BuildCloak()
        {
            Mesh plain = Body();
            var painted = AssetDatabase.LoadAssetAtPath<Material>($"{CharacterBuilder.MaterialsFolder}/EG_painted.mat");
            if (plain == null || painted == null)
            {
                Debug.LogWarning("[Echo] No guard to dye; the cloaks stay as they are.");
                return;
            }

            var importer = (ModelImporter)AssetImporter.GetAtPath(CharacterBuilder.ModelPath);
            bool readable = importer.isReadable;
            if (!readable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
                plain = Body();
            }

            try
            {
                Mesh dyed = CutOut(plain, JsonUtility.FromJson<Cloth>(File.ReadAllText(CloakSource)).points);
                if (dyed == null)
                {
                    return;
                }

                var art = ArenaSceneBuilder.LoadOrCreateAsset<CloakArt>($"{Resources}/CloakArt.asset");
                art.Body = Saved(dyed, $"{CharacterBuilder.Folder}/EchoGuard_Cloak.asset");
                art.Cloth = painted;
                EditorUtility.SetDirty(art);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (!readable)
                {
                    importer.isReadable = false;
                    importer.SaveAndReimport();
                }
            }

            var made = AssetDatabase.LoadAssetAtPath<CloakArt>($"{Resources}/CloakArt.asset");
            made.Undyed = Body();
            EditorUtility.SetDirty(made);
            Debug.Log("[Echo] The guard's cloak can be dyed.");
        }

        /// <summary>The one that bends; the sword is a mesh of its own.</summary>
        static Mesh Body()
        {
            return AssetDatabase.LoadAllAssetsAtPath(CharacterBuilder.ModelPath).OfType<Mesh>().Where(mesh => mesh.bindposeCount > 0).OrderByDescending(mesh => mesh.vertexCount).FirstOrDefault();
        }

        static Mesh CutOut(Mesh plain, float[] points)
        {
            Vector3[] at = plain.vertices;
            var least = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var most = -least;
            foreach (Vector3 v in at)
            {
                least = Vector3.Min(least, v);
                most = Vector3.Max(most, v);
            }

            Vector3 size = most - least;
            var share = new Vector3[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                share[i] = new Vector3((at[i].x - least.x) / size.x, (at[i].y - least.y) / size.y, (at[i].z - least.z) / size.z);
            }

            // Blender's x, y, z as the import may have turned them: height in y or in z, each of the others looking either way.
            bool[] best = null;
            float bestShare = 0f;
            for (int way = 0; way < 8; way++)
            {
                bool heightInY = (way & 1) == 0;
                var places = new HashSet<Vector3Int>();
                for (int i = 0; i < points.Length; i += 3)
                {
                    float x = (way & 2) == 0 ? points[i] : 1f - points[i];
                    float depth = (way & 4) == 0 ? points[i + 1] : 1f - points[i + 1];
                    places.Add(Cell(heightInY ? new Vector3(x, points[i + 2], depth) : new Vector3(x, depth, points[i + 2])));
                }

                var cloth = new bool[at.Length];
                var found = new HashSet<Vector3Int>();
                for (int i = 0; i < at.Length; i++)
                {
                    cloth[i] = Near(places, share[i], found);
                }

                float hit = (float)found.Count / places.Count;
                if (hit > bestShare)
                {
                    bestShare = hit;
                    best = cloth;
                }
            }

            if (bestShare < 0.95f)
            {
                Debug.LogWarning($"[Echo] Only {bestShare:P0} of the cloak was found in the guard's model; the cloaks stay as they are. Run Art/Blender/Claude/InterfaceKit/cloak.py again.");
                return null;
            }

            Mesh dyed = UnityEngine.Object.Instantiate(plain);
            dyed.name = "EchoGuard_Cloak";
            int parts = plain.subMeshCount;
            var cut = new List<int>();
            dyed.subMeshCount = parts + 1;
            for (int part = 0; part < parts; part++)
            {
                int[] corners = plain.GetTriangles(part);
                var rest = new List<int>(corners.Length);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    bool isCloth = best[corners[i]] && best[corners[i + 1]] && best[corners[i + 2]];
                    List<int> into = isCloth ? cut : rest;
                    into.Add(corners[i]);
                    into.Add(corners[i + 1]);
                    into.Add(corners[i + 2]);
                }

                dyed.SetTriangles(rest, part);
            }

            dyed.SetTriangles(cut, parts);
            return dyed;
        }

        const float Cells = 1500f;

        static Vector3Int Cell(Vector3 share) => Vector3Int.RoundToInt(share * Cells);

        /// <summary>In this cell or one beside it: rounding may put the same place on either side of a border.</summary>
        static bool Near(HashSet<Vector3Int> places, Vector3 share, HashSet<Vector3Int> found)
        {
            Vector3Int cell = Cell(share);
            bool any = false;
            for (int i = 0; i < 27; i++)
            {
                Vector3Int beside = cell + new Vector3Int(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1);
                if (places.Contains(beside))
                {
                    found.Add(beside);
                    any = true;
                }
            }

            return any;
        }
    }
}
