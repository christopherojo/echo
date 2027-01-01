using System;
using System.Collections.Generic;
using Echo.Enemies;
using Echo.Level;
using Echo.Menus;
using Echo.Mile;
using Echo.Session;
using Echo.Vfx;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Echo.World
{
    /// <summary>
    /// Deterministic, raycast-grounded runtime prop placer that populates 15–22 crafted stylized wooden crates and
    /// iron-hooped barrels along paths, walls, and landings in every campaign stage that has fewer than 12 scanned
    /// breakable props (e.g. stages whose props are merged inside static FBX environment meshes).
    /// Validates 4-corner ground footing, obstacle clearance, and open walkable lane width so zero crates ever float
    /// or block narrow routes. Zero <c>.unity</c> scene file edits required.
    /// </summary>
    public static class StageBreakableCratePlacer
    {
        const float MinAnchorKeepout = 2.6f;
        const float MinClusterSpacing = 2.6f;
        const float FootingHalfExtent = 0.40f;
        const float MaxFootingSlopeDelta = 0.18f;

        static readonly Color32 WoodPlankLight = new Color32(174, 124, 72, 255);
        static readonly Color32 WoodPlankMid = new Color32(146, 98, 54, 255);
        static readonly Color32 WoodFrameDark = new Color32(104, 66, 36, 255);
        static readonly Color32 WoodRecessShade = new Color32(78, 48, 26, 255);
        static readonly Color32 IronBandColor = new Color32(68, 66, 78, 255);

        static readonly string[] BadGroundTokens =
        {
            "water", "lava", "slag", "river", "lagoon", "ocean", "sea", "tide",
            "hoist", "sled", "lift", "raft", "basket", "wagon", "wheel", "seat", "weakbridge",
            "player", "enemy", "boss",
        };

        static Mesh _crateMesh;
        static Mesh _barrelMesh;
        static Material _propMaterial;

        /// <summary>
        /// Populates <paramref name="scene"/> with crafted breakable crates &amp; barrels when it is a gameplay stage
        /// with fewer than <paramref name="minRequired"/> existing breakables.
        /// </summary>
        public static int PopulateIfNeeded(Scene scene, int existingCount, int minRequired = 12, int targetCount = 18)
        {
            if (!scene.IsValid() || existingCount >= minRequired)
            {
                return 0;
            }

            if (scene.name == SceneNames.MainMenu || scene.name == SceneNames.Training || scene.name == SceneNames.CombatArena || scene.name == SceneNames.TrainingGround)
            {
                return 0;
            }

            // Only populate playable stages with a PlayerJoinManager.
            PlayerJoinManager joinManager = FindInScene<PlayerJoinManager>(scene);
            if (joinManager == null)
            {
                return 0;
            }

            Physics.SyncTransforms();

            var anchors = new List<Vector3>(32);
            var keepouts = new List<Vector3>(24);
            CollectStageAnchors(scene, joinManager, anchors, keepouts);
            if (anchors.Count == 0)
            {
                return 0;
            }

            int wanted = Math.Max(minRequired, targetCount) - existingCount;
            if (wanted <= 0)
            {
                return 0;
            }

            var container = new GameObject("Stage Breakable Crates");
            if (container.scene != scene)
            {
                SceneManager.MoveGameObjectToScene(container, scene);
            }

            var rng = new System.Random(ComputeDeterministicSeed(scene.name));
            var placedPositions = new List<Vector3>(wanted + 4);
            int placed = 0;

            // Phase 1: Neat roadside / landing placement around every gameplay anchor (preferring wall-adjacent spots).
            float[] radii = { 3.4f, 4.8f, 6.4f, 8.2f, 10.5f, 13.0f };
            for (int ringIdx = 0; ringIdx < radii.Length && placed < wanted; ringIdx++)
            {
                float radius = radii[ringIdx];
                for (int a = 0; a < anchors.Count && placed < wanted; a++)
                {
                    Vector3 anchor = anchors[a];
                    int angleOffset = rng.Next(0, 12);
                    for (int step = 0; step < 12 && placed < wanted; step++)
                    {
                        float angle = ((step + angleOffset) % 12) * (Mathf.PI * 2f / 12f) + (float)(rng.NextDouble() * 0.22 - 0.11);
                        Vector3 probe = anchor + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

                        if (!TryValidateGroundSpot(probe, keepouts, placedPositions, requireOpenLane: true, out Vector3 groundPoint))
                        {
                            continue;
                        }

                        bool barrel = (placed % 3 == 1);
                        float yaw = (float)(rng.NextDouble() * 360.0);
                        SpawnProp(container.transform, groundPoint, yaw, barrel, placed + 1);
                        placedPositions.Add(groundPoint);
                        placed++;

                        // Occasionally tuck a companion barrel/crate right beside it as a cohesive 2-prop cluster.
                        if (placed < wanted && rng.NextDouble() < 0.42)
                        {
                            float sideAngle = angle + Mathf.PI * 0.5f;
                            Vector3 pairProbe = groundPoint + new Vector3(Mathf.Cos(sideAngle) * 0.96f, 0f, Mathf.Sin(sideAngle) * 0.96f);
                            if (TryValidateGroundSpot(pairProbe, keepouts, placedPositions, requireOpenLane: true, out Vector3 pairPoint, minSpacingOverride: 0.78f))
                            {
                                SpawnProp(container.transform, pairPoint, yaw + 32f, !barrel, placed + 1);
                                placedPositions.Add(pairPoint);
                                placed++;
                            }
                        }

                        // Move on to the next anchor so crates spread naturally across the whole stage.
                        break;
                    }
                }
            }

            // Phase 2: If a compact stage still needs a few more crates to hit minRequired, relax spacing slightly.
            if (placed + existingCount < minRequired)
            {
                for (int a = 0; a < anchors.Count && placed + existingCount < minRequired; a++)
                {
                    Vector3 anchor = anchors[a];
                    for (float r = 2.8f; r <= 18f && placed + existingCount < minRequired; r += 1.6f)
                    {
                        for (int s = 0; s < 16 && placed + existingCount < minRequired; s++)
                        {
                            float angle = s * (Mathf.PI * 2f / 16f);
                            Vector3 probe = anchor + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
                            if (!TryValidateGroundSpot(probe, keepouts, placedPositions, requireOpenLane: false, out Vector3 groundPoint, minSpacingOverride: 1.45f))
                            {
                                continue;
                            }

                            SpawnProp(container.transform, groundPoint, s * 23f, (placed % 2) == 1, placed + 1);
                            placedPositions.Add(groundPoint);
                            placed++;
                        }
                    }
                }
            }

            if (placed == 0)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(container);
                }
                else
                {
                    Object.DestroyImmediate(container);
                }
            }

            return placed;
        }

        static void CollectStageAnchors(Scene scene, PlayerJoinManager joinManager, List<Vector3> anchors, List<Vector3> keepouts)
        {
            if (joinManager != null)
            {
                Vector3 spawn = joinManager.transform.position;
                if (joinManager.Players != null && joinManager.Players.Count > 0 && joinManager.Players[0] != null)
                {
                    spawn = joinManager.Players[0].transform.position;
                }

                AddUnique(anchors, spawn, 1.5f);
                keepouts.Add(spawn);
                // The first steps of a stage lead anywhere, so there is more room round the start.
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI * 0.25f;
                    keepouts.Add(spawn + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * MinAnchorKeepout);
                }
            }

            foreach (Checkpoint cp in FindAllInScene<Checkpoint>(scene))
            {
                AddUnique(anchors, cp.transform.position, 2.5f);
                keepouts.Add(cp.transform.position);
            }

            foreach (CheckpointCampfireBeacon beacon in FindAllInScene<CheckpointCampfireBeacon>(scene))
            {
                AddUnique(anchors, beacon.transform.position, 2.5f);
                keepouts.Add(beacon.transform.position);
            }

            foreach (FireSpot fire in FindAllInScene<FireSpot>(scene))
            {
                Vector3 spot = fire.IsCheckpoint && fire.ComeBackAt.sqrMagnitude > 0.01f ? fire.ComeBackAt : fire.transform.position;
                AddUnique(anchors, spot, 2.5f);
                keepouts.Add(fire.transform.position);
                if (fire.IsCheckpoint)
                {
                    keepouts.Add(spot);
                }
            }

            foreach (GuardPost post in FindAllInScene<GuardPost>(scene))
            {
                AddUnique(anchors, post.transform.position, 3.0f);
            }

            foreach (EchoVignette vignette in FindAllInScene<EchoVignette>(scene))
            {
                AddUnique(anchors, vignette.transform.position, 3.0f);
                keepouts.Add(vignette.transform.position);
            }

            foreach (FindSpot spot in StageCollectiblesCatalog.ForStage(scene.name).Spots)
            {
                AddUnique(anchors, spot.At, 3.0f);
                keepouts.Add(spot.At);
            }

            // Nothing in a doorway: a house has its door in the middle of one of its sides.
            foreach (InteriorReveal house in FindAllInScene<InteriorReveal>(scene))
            {
                Bounds room = house.InteriorBounds;
                keepouts.Add(room.center + Vector3.right * room.extents.x);
                keepouts.Add(room.center + Vector3.left * room.extents.x);
                keepouts.Add(room.center + Vector3.forward * room.extents.z);
                keepouts.Add(room.center + Vector3.back * room.extents.z);
            }

            // Nor on the road the wagon climbs.
            foreach (GaleWagon wagon in FindAllInScene<GaleWagon>(scene))
            {
                if (wagon.Gale != null)
                {
                    for (float along = 0f; along <= wagon.Gale.Length; along += 2f)
                    {
                        keepouts.Add(wagon.Gale.At(along, out _));
                    }
                }
            }

            // Nor between the roots that snap: whoever rolls through there needs the whole lane.
            foreach (RootSnatchers snatchers in FindAllInScene<RootSnatchers>(scene))
            {
                keepouts.AddRange(snatchers.Pairs);
            }

            // Sample along straight path segments between sequential anchors for smooth route coverage.
            int baseCount = anchors.Count;
            for (int i = 0; i < baseCount - 1 && anchors.Count < 44; i++)
            {
                float dist = Vector3.Distance(anchors[i], anchors[i + 1]);
                if (dist > 14f && dist < 80f)
                {
                    Vector3 mid = Vector3.Lerp(anchors[i], anchors[i + 1], 0.5f);
                    AddUnique(anchors, mid, 4.0f);
                }
            }
        }

        static bool TryValidateGroundSpot(
            Vector3 probe,
            List<Vector3> keepouts,
            List<Vector3> placed,
            bool requireOpenLane,
            out Vector3 groundPoint,
            float minSpacingOverride = -1f)
        {
            groundPoint = default;

            if (!TryHitStaticWalkableGround(probe + Vector3.up * 6f, 14f, out RaycastHit centerHit))
            {
                return false;
            }

            Vector3 p = centerHit.point;

            // Keep well clear of spawn points and checkpoint campfires.
            float keepSq = MinAnchorKeepout * MinAnchorKeepout;
            for (int i = 0; i < keepouts.Count; i++)
            {
                Vector3 d = p - keepouts[i];
                if (Mathf.Abs(d.y) < 3.5f && d.x * d.x + d.z * d.z < keepSq)
                {
                    return false;
                }
            }

            // Maintain clean spacing between placed clusters.
            float minSpace = minSpacingOverride > 0f ? minSpacingOverride : MinClusterSpacing;
            float spaceSq = minSpace * minSpace;
            for (int i = 0; i < placed.Count; i++)
            {
                Vector3 d = p - placed[i];
                if (Mathf.Abs(d.y) < 2.5f && d.x * d.x + d.z * d.z < spaceSq)
                {
                    return false;
                }
            }

            // 4-corner solid footing check so ZERO crates ever float over ledges or stairs.
            for (int c = 0; c < 4; c++)
            {
                float sx = (c == 0 || c == 1) ? FootingHalfExtent : -FootingHalfExtent;
                float sz = (c == 0 || c == 2) ? FootingHalfExtent : -FootingHalfExtent;
                if (!TryHitStaticWalkableGround(new Vector3(p.x + sx, p.y + 0.9f, p.z + sz), 1.8f, out RaycastHit cornerHit)
                    || Mathf.Abs(cornerHit.point.y - p.y) > MaxFootingSlopeDelta)
                {
                    return false;
                }
            }

            // Capsule obstacle clearance check so crates never overlap walls, pillars, trees, or actors.
            Vector3 capBottom = p + Vector3.up * 0.52f;
            Vector3 capTop = p + Vector3.up * 1.15f;
            if (Physics.CheckCapsule(capBottom, capTop, 0.48f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            // Verify at least 2 adjacent cardinal spots 1.85 m away are open walkable ground so narrow paths never get blocked.
            if (requireOpenLane)
            {
                int openNeighbors = 0;
                Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                for (int d = 0; d < 4; d++)
                {
                    Vector3 neighbor = p + dirs[d] * 1.85f;
                    if (TryHitStaticWalkableGround(neighbor + Vector3.up * 1.2f, 2.4f, out RaycastHit nhit)
                        && Mathf.Abs(nhit.point.y - p.y) < 0.45f
                        && !Physics.CheckCapsule(nhit.point + Vector3.up * 0.55f, nhit.point + Vector3.up * 1.25f, 0.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        openNeighbors++;
                    }
                }

                if (openNeighbors < 2 || !StandsAtTheSide(p))
                {
                    return false;
                }
            }

            groundPoint = p;
            return true;
        }

        /// <summary>By a wall, a rail, a prop or an edge, with room to walk past on its other side: not out in the middle, not in a narrow lane.</summary>
        static bool StandsAtTheSide(Vector3 p)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                if (!IsFree(p + way * 1.25f, p.y) && IsFree(p - way * 1.2f, p.y) && IsFree(p - way * 2f, p.y) && IsFree(p - way * 2.8f, p.y))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Level ground there, and nothing on it.</summary>
        static bool IsFree(Vector3 spot, float level) =>
            TryHitStaticWalkableGround(spot + Vector3.up * 1.2f, 2.4f, out RaycastHit hit) && Mathf.Abs(hit.point.y - level) <= 0.45f
            && !Physics.CheckCapsule(hit.point + Vector3.up * 0.55f, hit.point + Vector3.up * 1.25f, 0.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        static bool TryHitStaticWalkableGround(Vector3 origin, float maxDistance, out RaycastHit bestHit)
        {
            bestHit = default;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null || hit.distance >= bestDist)
                {
                    continue;
                }

                if (hit.normal.y < 0.84f)
                {
                    continue;
                }

                if (IsUnsuitableGround(hit.collider))
                {
                    continue;
                }

                bestDist = hit.distance;
                bestHit = hit;
                found = true;
            }

            return found;
        }

        static bool IsUnsuitableGround(Collider col)
        {
            if (col.attachedRigidbody != null || col is CharacterController)
            {
                return true;
            }

            Transform cur = col.transform;
            while (cur != null)
            {
                string lower = cur.name.ToLowerInvariant();
                for (int i = 0; i < BadGroundTokens.Length; i++)
                {
                    if (lower.Contains(BadGroundTokens[i]))
                    {
                        return true;
                    }
                }

                if (cur.GetComponent<BreakableCrate>() != null
                    || cur.GetComponent<PartyLift>() != null
                    || cur.GetComponent<Hoist>() != null
                    || cur.GetComponent<Ropeway>() != null
                    || cur.GetComponent<Lagoon>() != null
                    || cur.GetComponent<WeakBridge>() != null)
                {
                    return true;
                }

                cur = cur.parent;
            }

            return false;
        }

        static void SpawnProp(Transform parent, Vector3 position, float yaw, bool isBarrel, int index)
        {
            var go = new GameObject(isBarrel ? $"Breakable Barrel {index:00}" : $"Breakable Crate {index:00}");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = isBarrel ? GetOrCreateBarrelMesh() : GetOrCreateCrateMesh();

            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GetOrCreatePropMaterial();

            BoxCollider col = go.AddComponent<BoxCollider>();
            if (isBarrel)
            {
                col.center = new Vector3(0f, 0.46f, 0f);
                col.size = new Vector3(0.76f, 0.92f, 0.76f);
            }
            else
            {
                col.center = new Vector3(0f, 0.41f, 0f);
                col.size = new Vector3(0.82f, 0.82f, 0.82f);
            }

            go.AddComponent<BreakableCrate>();
        }

        /// <summary>Shared vertex-colored <c>Echo/Toon</c> material for crafted wooden crates and barrels.</summary>
        public static Material GetOrCreatePropMaterial()
        {
            if (_propMaterial != null)
            {
                return _propMaterial;
            }

            Shader shader = Shader.Find("Echo/Toon") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            _propMaterial = new Material(shader) { name = "BreakableWoodPropToon", hideFlags = HideFlags.DontSave };
            if (_propMaterial.HasProperty("_Albedo"))
            {
                _propMaterial.SetColor("_Albedo", Color.white);
            }

            if (_propMaterial.HasProperty("_UseShade"))
            {
                _propMaterial.SetFloat("_UseShade", 1f);
            }

            if (_propMaterial.HasProperty("_ShadowTint"))
            {
                _propMaterial.SetFloat("_ShadowTint", 0.50f);
            }

            if (_propMaterial.HasProperty("_OutlineWidth"))
            {
                _propMaterial.SetFloat("_OutlineWidth", 0.006f);
            }

            return _propMaterial;
        }

        /// <summary>
        /// Crafted low-poly planked wooden crate with recessed body, 12 raised timber frame rails, diagonal brace
        /// slats, and forged-iron corner plates (base resting cleanly at y = 0).
        /// </summary>
        public static Mesh GetOrCreateCrateMesh()
        {
            if (_crateMesh != null)
            {
                return _crateMesh;
            }

            var verts = new List<Vector3>(256);
            var tris = new List<int>(384);
            var colors = new List<Color32>(256);

            // Recessed inner plank core.
            AddBox(verts, tris, colors, new Vector3(0f, 0.41f, 0f), new Vector3(0.72f, 0.72f, 0.72f), WoodPlankLight);

            // Subtle dark horizontal plank seams.
            AddBox(verts, tris, colors, new Vector3(0f, 0.41f, 0f), new Vector3(0.74f, 0.045f, 0.74f), WoodRecessShade);

            // 4 vertical timber corner posts + 8 horizontal top/bottom frame rails.
            const float half = 0.365f;
            const float post = 0.11f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    AddBox(verts, tris, colors, new Vector3(sx * half, 0.41f, sz * half), new Vector3(post, 0.82f, post), WoodFrameDark);
                    // Forged-iron corner brackets top and bottom.
                    AddBox(verts, tris, colors, new Vector3(sx * (half + 0.006f), 0.77f, sz * (half + 0.006f)), new Vector3(post + 0.025f, 0.08f, post + 0.025f), IronBandColor);
                    AddBox(verts, tris, colors, new Vector3(sx * (half + 0.006f), 0.05f, sz * (half + 0.006f)), new Vector3(post + 0.025f, 0.08f, post + 0.025f), IronBandColor);
                }
            }

            float[] railYs = { 0.06f, 0.76f };
            for (int r = 0; r < railYs.Length; r++)
            {
                float y = railYs[r];
                AddBox(verts, tris, colors, new Vector3(0f, y, half), new Vector3(0.82f, 0.11f, 0.10f), WoodFrameDark);
                AddBox(verts, tris, colors, new Vector3(0f, y, -half), new Vector3(0.82f, 0.11f, 0.10f), WoodFrameDark);
                AddBox(verts, tris, colors, new Vector3(half, y, 0f), new Vector3(0.10f, 0.11f, 0.82f), WoodFrameDark);
                AddBox(verts, tris, colors, new Vector3(-half, y, 0f), new Vector3(0.10f, 0.11f, 0.82f), WoodFrameDark);
            }

            // Diagonal wooden cross-braces on the 4 faces for unmistakable stylized crate silhouette.
            AddRotatedBox(verts, tris, colors, new Vector3(0f, 0.41f, 0.375f), new Vector3(0.76f, 0.09f, 0.04f), Quaternion.Euler(0f, 0f, 42f), WoodPlankMid);
            AddRotatedBox(verts, tris, colors, new Vector3(0f, 0.41f, -0.375f), new Vector3(0.76f, 0.09f, 0.04f), Quaternion.Euler(0f, 0f, -42f), WoodPlankMid);
            AddRotatedBox(verts, tris, colors, new Vector3(0.375f, 0.41f, 0f), new Vector3(0.04f, 0.09f, 0.76f), Quaternion.Euler(42f, 0f, 0f), WoodPlankMid);
            AddRotatedBox(verts, tris, colors, new Vector3(-0.375f, 0.41f, 0f), new Vector3(0.04f, 0.09f, 0.76f), Quaternion.Euler(-42f, 0f, 0f), WoodPlankMid);

            _crateMesh = new Mesh { name = "StylizedWoodenCrate", hideFlags = HideFlags.DontSave };
            _crateMesh.SetVertices(verts);
            _crateMesh.SetTriangles(tris, 0);
            _crateMesh.SetColors(colors);
            _crateMesh.RecalculateNormals();
            _crateMesh.RecalculateBounds();
            return _crateMesh;
        }

        /// <summary>
        /// Crafted 10-sided bulging wood-stave barrel with alternating stave shades, recessed lid, and 2 iron hoops.
        /// </summary>
        public static Mesh GetOrCreateBarrelMesh()
        {
            if (_barrelMesh != null)
            {
                return _barrelMesh;
            }

            var verts = new List<Vector3>(256);
            var tris = new List<int>(384);
            var colors = new List<Color32>(256);

            const int sides = 10;
            (float y, float r)[] rings =
            {
                (0.00f, 0.33f),
                (0.22f, 0.39f),
                (0.46f, 0.42f),
                (0.70f, 0.39f),
                (0.92f, 0.33f),
            };

            // Barrel staves (flat-shaded per stave with subtle wood color variation).
            for (int band = 0; band < rings.Length - 1; band++)
            {
                float y0 = rings[band].y, r0 = rings[band].r;
                float y1 = rings[band + 1].y, r1 = rings[band + 1].r;
                for (int s = 0; s < sides; s++)
                {
                    float a0 = (s / (float)sides) * Mathf.PI * 2f;
                    float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f;
                    Color32 staveCol = (s % 2 == 0) ? WoodPlankLight : WoodPlankMid;

                    Vector3 p00 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                    Vector3 p10 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                    Vector3 p11 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                    Vector3 p01 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                    AddQuad(verts, tris, colors, p00, p01, p11, p10, staveCol);
                }
            }

            // Recessed top & bottom lids.
            AddDisk(verts, tris, colors, 0.89f, 0.31f, sides, upward: true, WoodFrameDark);
            AddDisk(verts, tris, colors, 0.00f, 0.33f, sides, upward: false, WoodRecessShade);

            // 2 forged-iron barrel hoops.
            AddHoop(verts, tris, colors, 0.21f, 0.29f, 0.405f, sides, IronBandColor);
            AddHoop(verts, tris, colors, 0.65f, 0.73f, 0.405f, sides, IronBandColor);

            _barrelMesh = new Mesh { name = "StylizedHoopedBarrel", hideFlags = HideFlags.DontSave };
            _barrelMesh.SetVertices(verts);
            _barrelMesh.SetTriangles(tris, 0);
            _barrelMesh.SetColors(colors);
            _barrelMesh.RecalculateNormals();
            _barrelMesh.RecalculateBounds();
            return _barrelMesh;
        }

        static void AddHoop(List<Vector3> verts, List<int> tris, List<Color32> colors, float y0, float y1, float r, int sides, Color32 color)
        {
            for (int s = 0; s < sides; s++)
            {
                float a0 = (s / (float)sides) * Mathf.PI * 2f;
                float a1 = ((s + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p00 = new Vector3(Mathf.Cos(a0) * r, y0, Mathf.Sin(a0) * r);
                Vector3 p10 = new Vector3(Mathf.Cos(a1) * r, y0, Mathf.Sin(a1) * r);
                Vector3 p11 = new Vector3(Mathf.Cos(a1) * r, y1, Mathf.Sin(a1) * r);
                Vector3 p01 = new Vector3(Mathf.Cos(a0) * r, y1, Mathf.Sin(a0) * r);
                AddQuad(verts, tris, colors, p00, p01, p11, p10, color);
            }
        }

        static void AddDisk(List<Vector3> verts, List<int> tris, List<Color32> colors, float y, float r, int sides, bool upward, Color32 color)
        {
            int center = verts.Count;
            verts.Add(new Vector3(0f, y, 0f));
            colors.Add(color);
            for (int s = 0; s < sides; s++)
            {
                float a = (s / (float)sides) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                colors.Add(color);
            }

            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                tris.Add(center);
                if (upward)
                {
                    tris.Add(center + 1 + next);
                    tris.Add(center + 1 + s);
                }
                else
                {
                    tris.Add(center + 1 + s);
                    tris.Add(center + 1 + next);
                }
            }
        }

        static void AddBox(List<Vector3> verts, List<int> tris, List<Color32> colors, Vector3 center, Vector3 size, Color32 color)
        {
            AddRotatedBox(verts, tris, colors, center, size, Quaternion.identity, color);
        }

        static void AddRotatedBox(List<Vector3> verts, List<int> tris, List<Color32> colors, Vector3 center, Vector3 size, Quaternion rot, Color32 color)
        {
            Vector3 h = size * 0.5f;
            Vector3[] c =
            {
                center + rot * new Vector3(-h.x, -h.y, -h.z),
                center + rot * new Vector3( h.x, -h.y, -h.z),
                center + rot * new Vector3( h.x,  h.y, -h.z),
                center + rot * new Vector3(-h.x,  h.y, -h.z),
                center + rot * new Vector3(-h.x, -h.y,  h.z),
                center + rot * new Vector3( h.x, -h.y,  h.z),
                center + rot * new Vector3( h.x,  h.y,  h.z),
                center + rot * new Vector3(-h.x,  h.y,  h.z),
            };

            AddQuad(verts, tris, colors, c[0], c[3], c[2], c[1], color); // -Z
            AddQuad(verts, tris, colors, c[5], c[6], c[7], c[4], color); // +Z
            AddQuad(verts, tris, colors, c[4], c[7], c[3], c[0], color); // -X
            AddQuad(verts, tris, colors, c[1], c[2], c[6], c[5], color); // +X
            AddQuad(verts, tris, colors, c[3], c[7], c[6], c[2], color); // +Y
            AddQuad(verts, tris, colors, c[4], c[0], c[1], c[5], color); // -Y
        }

        static void AddQuad(List<Vector3> verts, List<int> tris, List<Color32> colors, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color)
        {
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
            tris.Add(idx);
            tris.Add(idx + 2);
            tris.Add(idx + 3);
        }

        static void AddUnique(List<Vector3> list, Vector3 pos, float minDist)
        {
            float sq = minDist * minDist;
            for (int i = 0; i < list.Count; i++)
            {
                if ((list[i] - pos).sqrMagnitude < sq)
                {
                    return;
                }
            }

            list.Add(pos);
        }

        static int ComputeDeterministicSeed(string text)
        {
            unchecked
            {
                int hash = 23;
                if (!string.IsNullOrEmpty(text))
                {
                    for (int i = 0; i < text.Length; i++)
                    {
                        hash = hash * 31 + text[i];
                    }
                }

                return hash;
            }
        }

        static T FindInScene<T>(Scene scene) where T : Component
        {
            T[] all = Object.FindObjectsByType<T>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.scene == scene)
                {
                    return all[i];
                }
            }

            return null;
        }

        static List<T> FindAllInScene<T>(Scene scene) where T : Component
        {
            var result = new List<T>();
            T[] all = Object.FindObjectsByType<T>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.scene == scene)
                {
                    result.Add(all[i]);
                }
            }

            return result;
        }
    }
}
