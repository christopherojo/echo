using System.Collections.Generic;
using Echo.Menus;
using Echo.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.World
{
    /// <summary>
    /// Curated odd hiding spots for tiny golden hares (D63) per stage, plus automatic placement when a stage loads
    /// without pre-placed hares in its saved scene asset.
    /// </summary>
    public static class GoldenHareStageCatalog
    {
        public const string ResourcePath = "GoldenHare";

        // Curated odd corners in Awakening, each well clear of player spawn (-3, 0, -2) and solid obstacles:
        // 1) Plaza east-southeast open edge (8.2 m from spawn > SightRadius 7.5 m, clear of east/south rails and props)
        // 2) Forgotten Village western market nook between Pear Stalls & Ruin Counter (clear of House West 133 at X <= 7.4)
        // 3) Orchard Crossing south-east corner of the fight court (inside X 5..21, Z 162..182)
        static readonly Vector3[] AwakeningSpots =
        {
            new Vector3(5.2f, 0f, -2.5f),
            new Vector3(8.6f, 0f, 134f),
            new Vector3(19.2f, 0f, 165f),
        };

        static readonly Vector3[] WarFrontSpots =
        {
            new Vector3(17.5f, 0.05f, 232f),
            new Vector3(6.5f, 0.05f, 240f),
        };

        static readonly Vector3[] SaltPansSpots =
        {
            new Vector3(4.5f, 6.05f, 8.5f),
            new Vector3(-6.2f, 6.05f, 14f),
        };

        static readonly Vector3[] TideLockSpots =
        {
            new Vector3(8.5f, 0.05f, 348f),
            new Vector3(15.5f, 0.05f, 351f),
        };

        static readonly Vector3[] HighmarchSpots =
        {
            new Vector3(51.2f, 12.5f, 60.8f), // Watch Rock overlook
            new Vector3(-3.8f, 14.5f, 60.2f), // Frozen Tarn side nook
            new Vector3(14.5f, -7.5f, -20.5f), // Carriers' Camp edge
        };

        static readonly Vector3[] BuriedPassSpots =
        {
            new Vector3(27.5f, -1.5f, 35.5f), // Hollow stone nook
            new Vector3(15.5f, 1.2f, 47.0f), // Windbreak shoulder
            new Vector3(29.0f, 11.4f, 101.0f), // Lee terrace corner
        };

        static readonly Vector3[] AshforgeSpots =
        {
            new Vector3(-16.2f, -3.2f, 13.0f), // Quay overlook
            new Vector3(17.8f, 7.4f, 82.0f), // Smithy terrace
            new Vector3(55.0f, 1.4f, 29.8f), // Main Stone (bottom-main secret!)
        };

        static readonly Vector3[] FenlightSpots =
        {
            new Vector3(-22.5f, 1.0f, 13.0f), // Boat house deck corner
            new Vector3(-24.0f, -2.2f, 68.5f), // Submerged old road nook
            new Vector3(16.5f, 1.0f, 95.5f), // Sluice side landing
        };

        static readonly Vector3[] GreenwoodSpots =
        {
            new Vector3(-10.5f, 4.5f, -10.5f), // Ridge hollow
            new Vector3(18.0f, 2.0f, 32.0f), // Mill road overlook
            new Vector3(53.0f, 15.0f, 193.0f), // Ringwood grove corner
        };

        static readonly Vector3[] LostValleySpots =
        {
            new Vector3(3.5f, 17.05f, -14.0f),
            new Vector3(10.0f, 17.5f, -4.0f),
        };

        static readonly Vector3[] OldCapitalSpots =
        {
            new Vector3(7.5f, 20.85f, -14.0f),
            new Vector3(-2.5f, 20.85f, -10.0f),
        };

        static readonly Vector3[] Empty = new Vector3[0];

        public static IReadOnlyList<Vector3> SpotsFor(string sceneName)
        {
            switch (sceneName)
            {
                case SceneNames.Awakening: return AwakeningSpots;
                case SceneNames.WarFront: return WarFrontSpots;
                case SceneNames.SaltPans: return SaltPansSpots;
                case SceneNames.TideLock: return TideLockSpots;
                case SceneNames.Highmarch: return HighmarchSpots;
                case SceneNames.BuriedPass: return BuriedPassSpots;
                case SceneNames.Ashforge: return AshforgeSpots;
                case SceneNames.Fenlight: return FenlightSpots;
                case SceneNames.Greenwood: return GreenwoodSpots;
                case SceneNames.LostValley: return LostValleySpots;
                case SceneNames.OldCapital: return OldCapitalSpots;
                default: return Empty;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            IReadOnlyList<Vector3> spots = SpotsFor(scene.name);
            if (spots.Count == 0)
            {
                return;
            }

            // If the scene already has golden hares placed by its scene builder, keep them.
            if (Object.FindAnyObjectByType<GoldenHare>() != null)
            {
                return;
            }

            GoldenHare prefab = Resources.Load<GoldenHare>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Echo] GoldenHare prefab missing at Resources/{ResourcePath}.");
                return;
            }

            PlayerJoinManager joinManager = Object.FindAnyObjectByType<PlayerJoinManager>();
            var root = new GameObject("Golden Hares");
            SceneManager.MoveGameObjectToScene(root, scene);

            for (int i = 0; i < spots.Count; i++)
            {
                Vector3 position = SnapToGround(spots[i]);
                GoldenHare hare = Object.Instantiate(prefab, position, Quaternion.Euler(0f, 180f + i * 75f, 0f), root.transform);
                hare.name = $"Golden Hare {i + 1}";
                hare.Bind(joinManager);
            }
        }

        static Vector3 SnapToGround(Vector3 spot)
        {
            if (Physics.Raycast(spot + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return hit.point;
            }

            return spot;
        }
    }
}
