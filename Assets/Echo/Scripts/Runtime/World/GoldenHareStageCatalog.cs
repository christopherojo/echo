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

        static readonly Vector3[] Empty = new Vector3[0];

        public static IReadOnlyList<Vector3> SpotsFor(string sceneName)
        {
            if (sceneName == SceneNames.Awakening)
            {
                return AwakeningSpots;
            }

            return Empty;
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
