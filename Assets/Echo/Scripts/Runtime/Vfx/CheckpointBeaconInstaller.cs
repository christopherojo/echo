using System.Collections.Generic;
using Echo.Level;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Vfx
{
    /// <summary>
    /// Ensures EVERY campaign stage — including Fenlight (which uses <see cref="FireSpot"/> beacons) and Awakening
    /// (which sets checkpoints procedurally) — displays consistent shared <see cref="CheckpointCampfireBeacon"/>s
    /// without editing any <c>.unity</c> scene files.
    /// </summary>
    public sealed class CheckpointBeaconInstaller : MonoBehaviour
    {
        // Key Awakening checkpoint landings (matching Awakening.asset LandingCheckpoint & Tutorial.asset Checkpoints).
        static readonly Vector3[] AwakeningCheckpointSpots =
        {
            new Vector3(2.4f, 0f, 12f),
            new Vector3(2.6f, 0f, 34f),
            new Vector3(4.5f, 0f, 96f),
            new Vector3(14.5f, 0f, 118f),
            new Vector3(15.5f, 0f, 150f),
            new Vector3(15.5f, 0f, 187f),
            new Vector3(15.5f, 0f, 219f),
        };

        readonly List<(CheckpointCampfireBeacon Beacon, FireSpot Source)> _fireBindings = new List<(CheckpointCampfireBeacon, FireSpot)>();
        readonly List<CheckpointCampfireBeacon> _proximityBeacons = new List<CheckpointCampfireBeacon>();
        PlayerJoinManager _joinManager;

        public int InstalledCount => _fireBindings.Count + _proximityBeacons.Count;

        public static CheckpointBeaconInstaller Attach(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            if (!host.TryGetComponent(out CheckpointBeaconInstaller installer))
            {
                installer = host.AddComponent<CheckpointBeaconInstaller>();
            }

            return installer;
        }

        void Awake()
        {
            _joinManager = FindAnyObjectByType<PlayerJoinManager>();
            InstallForScene(gameObject.scene);
        }

        public void InstallForScene(Scene scene)
        {
            if (!scene.IsValid())
            {
                return;
            }

            // 1. Fenlight (and any stage with FireSpot checkpoints): place a campfire beside each checkpoint beacon.
            FireSpot[] fires = FindObjectsByType<FireSpot>(FindObjectsSortMode.None);
            for (int i = 0; i < fires.Length; i++)
            {
                FireSpot spot = fires[i];
                if (spot == null || !spot.IsCheckpoint || spot.gameObject.scene != scene)
                {
                    continue;
                }

                Vector3 pos = SnapToGround(spot.ComeBackAt.sqrMagnitude > 0.01f ? spot.ComeBackAt : spot.transform.position + Vector3.right * 1.4f);
                var go = new GameObject($"Checkpoint Campfire ({spot.name})");
                if (go.scene != scene)
                {
                    SceneManager.MoveGameObjectToScene(go, scene);
                }

                go.transform.position = pos;
                CheckpointCampfireBeacon beacon = CheckpointCampfireBeacon.Attach(go);
                beacon.SetLit(spot.Burns);
                spot.Changed += OnFireSpotChanged;
                _fireBindings.Add((beacon, spot));
            }

            // 2. Awakening (uses script-driven checkpoints with 0 Checkpoint components): add sanctuary campfires.
            if (scene.name == SceneNames.Awakening && FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length == 0)
            {
                for (int i = 0; i < AwakeningCheckpointSpots.Length; i++)
                {
                    Vector3 spot = SnapToGround(AwakeningCheckpointSpots[i]);
                    var go = new GameObject($"Awakening Checkpoint Campfire {i + 1}");
                    if (go.scene != scene)
                    {
                        SceneManager.MoveGameObjectToScene(go, scene);
                    }

                    go.transform.position = spot;
                    CheckpointCampfireBeacon beacon = CheckpointCampfireBeacon.Attach(go);
                    beacon.SetLit(false);
                    _proximityBeacons.Add(beacon);
                }
            }
        }

        void OnFireSpotChanged(FireSpot spot)
        {
            for (int i = 0; i < _fireBindings.Count; i++)
            {
                if (_fireBindings[i].Source == spot && _fireBindings[i].Beacon != null)
                {
                    _fireBindings[i].Beacon.SetLit(spot.Burns, triggerFlare: spot.Burns);
                }
            }
        }

        void Update()
        {
            if (_proximityBeacons.Count == 0)
            {
                return;
            }

            if (_joinManager == null)
            {
                _joinManager = FindAnyObjectByType<PlayerJoinManager>();
                if (_joinManager == null)
                {
                    return;
                }
            }

            IReadOnlyList<PlayerController> players = _joinManager.Players;
            for (int b = 0; b < _proximityBeacons.Count; b++)
            {
                CheckpointCampfireBeacon beacon = _proximityBeacons[b];
                if (beacon == null || beacon.IsLit)
                {
                    continue;
                }

                Vector3 bp = beacon.transform.position;
                for (int p = 0; p < players.Count; p++)
                {
                    PlayerController player = players[p];
                    if (player == null || player.IsDead)
                    {
                        continue;
                    }

                    Vector3 delta = player.transform.position - bp;
                    if (Mathf.Abs(delta.y) <= 2.8f && delta.x * delta.x + delta.z * delta.z <= 25f)
                    {
                        beacon.SetLit(true, triggerFlare: true);
                        break;
                    }
                }
            }
        }

        static Vector3 SnapToGround(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.normal.y >= 0.72f)
            {
                return hit.point;
            }

            return position;
        }

        void OnDestroy()
        {
            for (int i = 0; i < _fireBindings.Count; i++)
            {
                if (_fireBindings[i].Source != null)
                {
                    _fireBindings[i].Source.Changed -= OnFireSpotChanged;
                }
            }

            _fireBindings.Clear();
            _proximityBeacons.Clear();
        }
    }
}
