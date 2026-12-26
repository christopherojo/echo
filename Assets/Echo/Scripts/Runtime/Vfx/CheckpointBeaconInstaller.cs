using System.Collections.Generic;
using Echo.Level;
using Echo.Menus;
using Echo.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echo.Vfx
{
    /// <summary>
    /// Awakening's checkpoints are set by a script and most of them are never seen. Two get a sign (<see cref="CheckpointMark"/>): the
    /// one at the pear gate and the one before the mill court. Fenlight's beacons are their own sign.
    /// </summary>
    public sealed class CheckpointBeaconInstaller : MonoBehaviour
    {
        /// <summary>Where, and from which order on it burns (Tutorial.asset, Checkpoints).</summary>
        static readonly (Vector3 At, int Order)[] AwakeningMarks = { (new Vector3(13f, 0f, 150f), 3), (new Vector3(13f, 0f, 197.5f), 4) };

        readonly List<(CheckpointMark Mark, int Order)> _marks = new List<(CheckpointMark, int)>();
        PlayerJoinManager _joinManager;

        public int InstalledCount => _marks.Count;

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

        void Start()
        {
            _joinManager = FindAnyObjectByType<PlayerJoinManager>();
            Scene scene = gameObject.scene;
            if (scene.name != SceneNames.Awakening)
            {
                return;
            }

            foreach ((Vector3 at, int order) in AwakeningMarks)
            {
                CheckpointMark mark = CheckpointMark.Put(at, scene);
                if (mark != null)
                {
                    _marks.Add((mark, order));
                }
            }
        }

        void Update()
        {
            if (_joinManager == null)
            {
                return;
            }

            foreach ((CheckpointMark mark, int order) in _marks)
            {
                if (!mark.IsLit && _joinManager.CheckpointOrder >= order)
                {
                    mark.SetLit(true, flare: true);
                }
            }
        }
    }
}
