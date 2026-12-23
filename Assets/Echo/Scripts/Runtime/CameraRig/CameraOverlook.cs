using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>
    /// A place with a view: while the whole party stands near it, the shared camera sinks and looks up, so that what lies
    /// ahead is seen from afar before the path hides it again. A partner further off keeps the ordinary view.
    /// </summary>
    public sealed class CameraOverlook : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SharedCameraRig _rig;
        [SerializeField] OverlookConfig _config;

        CameraHaze _haze;
        Quaternion _level;
        float _distance;
        float _speed;

        /// <summary>0: the ordinary view. 1: the overlook's.</summary>
        public float Blend { get; private set; }

        /// <summary>False: the ordinary view even here, until it is wanted again (a boss's arena before and after its fight).</summary>
        public bool On { get; set; } = true;

        void Start()
        {
            _level = _rig.transform.rotation;
            _distance = _rig.Closest;
            _haze = Camera.main != null ? Camera.main.GetComponent<CameraHaze>() : null;
        }

        void LateUpdate()
        {
            float wanted = On ? Wanted(_joinManager.Players) : 0f;
            if (wanted <= 0f && Blend <= 0f)
            {
                return;
            }

            Blend = Mathf.SmoothDamp(Blend, wanted, ref _speed, _config.Smoothing);
            if (wanted <= 0f && Blend < 0.002f)
            {
                Blend = 0f;
                _speed = 0f;
            }

            Vector3 angles = _level.eulerAngles;
            _rig.transform.rotation = Quaternion.Euler(Mathf.Lerp(angles.x, _config.Pitch, Blend), angles.y, angles.z);
            _rig.SetSceneFraming(Mathf.Lerp(_distance, _config.Distance, Blend), new Vector2(0f, -_config.Below * Blend));
            if (_haze != null)
            {
                _haze.Further = _config.ClearAir * Blend;
            }
        }

        /// <summary>The ordinary view at once: the party has been put somewhere else.</summary>
        public void Stop()
        {
            On = false;
            Blend = _speed = 0f;
            _rig.transform.rotation = _level;
            _rig.SetSceneFraming(_distance, Vector2.zero);
            if (_haze != null)
            {
                _haze.Further = 0f;
            }
        }

        float Wanted(IReadOnlyList<PlayerController> players)
        {
            float least = 1f;
            bool anyone = false;
            foreach (PlayerController player in players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                anyone = true;
                Vector3 away = player.transform.position - transform.position;
                least = Mathf.Min(least, Share(new Vector2(away.x, away.z).magnitude, _config.Inner, _config.Outer));
            }

            return anyone ? least : 0f;
        }

        /// <summary>1 up to the inner distance, 0 from the outer one on, and evenly eased between.</summary>
        public static float Share(float distance, float inner, float outer) =>
            distance <= inner ? 1f : distance >= outer ? 0f : Mathf.SmoothStep(1f, 0f, (distance - inner) / (outer - inner));
    }
}
