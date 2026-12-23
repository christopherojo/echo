using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// Where the land looks out over the valley: while the whole party stands here, the shared camera draws back and puts
    /// them low in the picture, so that the far side comes into it. The camera's angle doesn't change.
    /// </summary>
    public sealed class LookoutFraming : MonoBehaviour
    {
        [SerializeField] LookoutConfig _config;
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SharedCameraRig _rig;

        [Tooltip("The scene's usual closest distance (m).")]
        [SerializeField, Min(1f)] float _usualDistance = 20.5f;

        /// <summary>How far the picture has opened, 0 to 1.</summary>
        public float Open { get; private set; }

        void Update()
        {
            float open = Mathf.MoveTowards(Open, EveryoneHere(_joinManager.Players) ? 1f : 0f, Time.deltaTime / _config.Time);
            if (Mathf.Approximately(open, Open))
            {
                return;
            }

            Open = open;
            float eased = Mathf.SmoothStep(0f, 1f, open);
            _rig.SetSceneFraming(Mathf.Lerp(_usualDistance, _config.Distance, eased), Vector2.down * (_config.Lower * eased));
        }

        bool EveryoneHere(IReadOnlyList<PlayerController> players)
        {
            bool anyone = false;
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                anyone = true;
                if ((player.transform.position - transform.position).sqrMagnitude > _config.Radius * _config.Radius)
                {
                    return false;
                }
            }

            return anyone;
        }
    }
}
