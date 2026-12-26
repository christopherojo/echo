using System.Collections.Generic;
using System.IO;
using System.Linq;
using Echo.Editor;
using Echo.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Echo.Tests.EditMode
{
    /// <summary>Crates that were modelled in one piece with the land come out of it as things of their own.</summary>
    public class LooseGoodsTests
    {
        readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object one in _made)
            {
                Object.DestroyImmediate(one);
            }

            _made.Clear();
        }

        static Mesh Cube(Vector3 foot, Vector3 size, float yaw)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh mesh = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(cube);
            mesh.vertices = mesh.vertices.Select(at => foot + Quaternion.Euler(0f, yaw, 0f) * Vector3.Scale(at + Vector3.up * 0.5f, size)).ToArray();
            return mesh;
        }

        [Test]
        public void ACrateIsCutOut_WithWhatStandsOnIt_AndTheLandKeepsTheRest()
        {
            var parts = new[]
            {
                Cube(new Vector3(0f, -1f, 0f), new Vector3(20f, 1f, 20f), 0f), Cube(new Vector3(3f, 0f, 2f), Vector3.one * 0.8f, 30f),
                Cube(new Vector3(3.1f, 0.8f, 2.05f), Vector3.one * 0.5f, 0f), Cube(new Vector3(-4f, 0f, 1f), Vector3.one * 0.8f, 0f),
            };
            var land = new Mesh();
            land.CombineMeshes(parts.Select(part => new CombineInstance { mesh = part, transform = Matrix4x4.identity }).ToArray());
            var holder = new GameObject("Land", typeof(MeshFilter), typeof(MeshRenderer));
            holder.GetComponent<MeshFilter>().sharedMesh = land;
            _made.Add(land);
            _made.Add(holder);
            _made.AddRange(parts);

            List<GameObject> goods = LooseGoods.Cut(holder.GetComponent<MeshFilter>(), Matrix4x4.identity,
                new[] { LooseGoods.Spot.Crate(3f, 2f, 0.8f), LooseGoods.Spot.Crate(3.1f, 2.05f, 0.5f), LooseGoods.Spot.Crate(9f, 9f, 0.8f) });
            _made.AddRange(goods.Select(good => good.GetComponent<MeshFilter>().sharedMesh));

            Assert.That(goods.Count, Is.EqualTo(2), "Two that stand there, none where nothing is.");
            Assert.That(Vector3.Distance(goods[0].transform.position, new Vector3(3f, 0f, 2f)), Is.LessThan(0.01f), "Its foot is where it stood.");
            Assert.That(Vector3.Distance(goods[0].GetComponent<LooseGood>().Box.size, Vector3.one * 0.8f), Is.LessThan(0.02f), "Its box is turned as it is.");
            Assert.That(goods[1].transform.position.y, Is.EqualTo(0.8f).Within(0.01f), "The one on top is one of its own.");
            Assert.That(land.triangles.Length, Is.EqualTo(2 * 36), "The ground and the crate nobody asked for.");
        }

        [Test]
        public void EveryCrateThatIsListed_IsFoundInTheModels()
        {
            var missing = new List<string>();
            foreach (IGrouping<LooseGoods.Spot[], string> land in LooseGoods.Places.GroupBy(place => place.Value, place => place.Key))
            {
                int found = 0;
                foreach (string start in land)
                {
                    string folder = Path.GetDirectoryName(start)?.Replace('\\', '/');
                    foreach (string path in Directory.GetFiles(folder, Path.GetFileName(start) + "*.fbx").Select(path => path.Replace('\\', '/')))
                    {
                        found += AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<LooseGood>(true).Length;
                    }
                }

                if (found != land.Key.Length)
                {
                    missing.Add($"{string.Join(", ", land)}: {found} of {land.Key.Length}");
                }
            }

            Assert.That(missing, Is.Empty, () => string.Join("\n", missing));
        }
    }
}
