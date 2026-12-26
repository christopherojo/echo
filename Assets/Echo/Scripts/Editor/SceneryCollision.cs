using System.Collections.Generic;
using UnityEngine;

namespace Echo.Editor
{
    /// <summary>
    /// Gives the Blender scenery solid collision by module name, so players can't run through stalls, wells, carts,
    /// posts, counters, house walls or tree trunks. Props get an upright box (so nobody walks up a cart wheel); shaped
    /// pieces (arches, house shells, stalls, canopies) get their own mesh, so doorways and arch openings stay open; trees
    /// and posts get only a pole at their pivot, so branches and sign arms don't wall off a path. Paving, grass, petals,
    /// edge markers, memories, the background aqueduct and valley, overhead and tiny pieces get nothing: the invisible
    /// floors and rails already own the walkable space. Whatever can be broken (crates, barrels, baskets) has its body on itself,
    /// never in a separate unseen box: that box would stay when the crate is gone.
    /// </summary>
    internal static class SceneryCollision
    {
        /// <summary>Props a player bumps into: an upright box round the mesh.</summary>
        static readonly string[] Boxed =
        {
            "AW_Table", "AW_Well", "AW_Wall", "AW_WallBreak",
            "AX_Barrel", "AX_Bench", "AX_BoundWall", "AX_Bucket", "AX_Cookfire", "AX_Crate", "AX_Fence", "AX_Handcart", "AX_Harvest",
            "AX_Logs", "AX_Wheel",
            "FV_Counter", "FV_Dough", "FV_Handcart", "FV_Hearth", "FV_Picket", "FV_Supper", "FV_Pears",
            "OC_HarvestBasket", "OC_MillWheel", "MC_LowWall", "WF_Stakes", "WF_CartWheel",
            "SM_Cart", "SM_Table", "SM_Baskets", "SM_Barrels", "SM_Pot", "TL_SealedCargo",
        };

        /// <summary>Pieces with openings: their own mesh.</summary>
        static readonly string[] Shaped =
        {
            "AW_ArchLeft", "AW_ArchRight", "AW_HouseRuin", "AX_Stall", "FB_MarketCanopy", "FB_ValleyHouse", "FV_Shell", "FV_Remains",
            "FV_BlueArch",
        };

        /// <summary>Trees and posts: a pole at the pivot (radius).</summary>
        static readonly (string Module, float Radius)[] Poles =
        {
            ("AW_PearTree", 0.4f), ("MC_Blossom", 0.4f), ("AX_Waypost", 0.15f), ("AX_LanternPost", 0.15f), ("FB_MemoryPost", 0.2f),
            ("WF_BannerGold", 0.12f), ("WF_BannerTide", 0.12f),
        };

        const float PoleHeight = 2.4f;

        /// <summary>Pieces shorter than this are stepped over or ignored.</summary>
        const float MinHeight = 0.25f;

        /// <summary>Pieces whose underside is higher than this over their own foot are overhead, however high the ground is they stand on.</summary>
        const float OverheadFrom = 2.1f;

        /// <summary>Adds collision under each root; returns how many pieces got some.</summary>
        public static int Add(IEnumerable<GameObject> roots, ICollection<GameObject> skip = null)
        {
            int count = 0;
            foreach (GameObject root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    GameObject piece = filter.gameObject;
                    if (filter.sharedMesh == null || (skip != null && skip.Contains(piece)) || piece.GetComponent<Collider>() != null)
                    {
                        continue;
                    }

                    string module = ModuleOf(piece.transform);
                    if (module == null)
                    {
                        continue;
                    }

                    Bounds bounds = piece.GetComponent<Renderer>().bounds;
                    if (TryPole(module, out float radius))
                    {
                        var pole = piece.AddComponent<CapsuleCollider>();
                        // Local space: the pole stands on the piece's pivot, upright in the world.
                        Vector3 up = piece.transform.InverseTransformDirection(Vector3.up);
                        pole.direction = MajorAxis(up);
                        float scale = piece.transform.lossyScale.x;
                        pole.radius = radius / scale;
                        pole.height = PoleHeight / scale;
                        pole.center = up * (PoleHeight * 0.5f / scale);
                        count++;
                        continue;
                    }

                    if (bounds.size.y < MinHeight || bounds.min.y - piece.transform.position.y > OverheadFrom)
                    {
                        continue;
                    }

                    if (Any(Boxed, module))
                    {
                        var box = piece.AddComponent<BoxCollider>();
                        box.center = filter.sharedMesh.bounds.center;
                        box.size = filter.sharedMesh.bounds.size;
                        count++;
                    }
                    else if (Any(Shaped, module))
                    {
                        piece.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>The Blender module name (e.g. "FV_Counter") from the piece or its nearest named parent, without ".001".</summary>
        static string ModuleOf(Transform piece)
        {
            for (Transform t = piece; t != null; t = t.parent)
            {
                string name = t.name;
                int dot = name.IndexOf('.');
                if (dot > 0)
                {
                    name = name.Substring(0, dot);
                }

                if (name.Length > 3 && name[2] == '_' && char.IsUpper(name[0]))
                {
                    return name;
                }
            }

            return null;
        }

        static bool Any(string[] prefixes, string module)
        {
            foreach (string prefix in prefixes)
            {
                if (Matches(module, prefix))
                {
                    return true;
                }
            }

            return false;
        }

        static bool TryPole(string module, out float radius)
        {
            foreach ((string prefix, float r) in Poles)
            {
                if (Matches(module, prefix))
                {
                    radius = r;
                    return true;
                }
            }

            radius = 0f;
            return false;
        }

        /// <summary>"AW_Wall" matches "AW_Wall" and "AW_Wall_03" but not "AW_WallBreak".</summary>
        static bool Matches(string module, string prefix)
        {
            return module == prefix || (module.StartsWith(prefix) && module.Length > prefix.Length && !char.IsLetter(module[prefix.Length]));
        }

        static int MajorAxis(Vector3 direction)
        {
            Vector3 a = new Vector3(Mathf.Abs(direction.x), Mathf.Abs(direction.y), Mathf.Abs(direction.z));
            return a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2;
        }
    }
}
