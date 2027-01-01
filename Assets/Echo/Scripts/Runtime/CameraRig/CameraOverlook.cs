using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.CameraRig
{
    /// <summary>
    /// A place with a view: while the whole party stands near it, the shared camera sinks and looks up, so that what lies
    /// ahead is seen from afar before the path hides it again. A partner further off keeps the ordinary view. Where several
    /// of them want the camera at once, the rig's <see cref="OverlookMixer"/> makes one picture of them.
    /// </summary>
    public sealed class CameraOverlook : MonoBehaviour
    {
        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] SharedCameraRig _rig;
        [SerializeField] OverlookConfig _config;

        [Tooltip("Half of the ground round it that is all inside, along x and z (m): for a whole stretch of the way. 0: only the place itself.")]
        [SerializeField] Vector2 _half;

        OverlookMixer _mixer;
        OverlookMix.View _view;
        float _speed;

        /// <summary>0: the ordinary view. 1: the overlook's.</summary>
        public float Blend { get; private set; }

        /// <summary>False: the ordinary view even here, until it is wanted again (a boss's arena before and after its fight).</summary>
        public bool On { get; set; } = true;

        void Start()
        {
            _mixer = OverlookMixer.For(_rig);
            _view = _mixer.Mix.Add();
        }

        void OnDestroy()
        {
            if (_mixer != null)
            {
                _mixer.LetGo(_view, _config.Smoothing);
            }
        }

        void LateUpdate()
        {
            float wanted = On ? Wanted(_joinManager.Players) : 0f;
            _view.Wanted = wanted > 0f;
            _view.Off = !On;
            if (wanted <= 0f && Blend <= 0f)
            {
                return;
            }

            Blend = Mathf.SmoothDamp(Blend, wanted, ref _speed, _mixer.Pace(_config.Smoothing));
            if (wanted <= 0f && Blend < 0.002f)
            {
                Blend = 0f;
                _speed = 0f;
            }

            _view.Picture = new OverlookPicture(_config.Pitch, _config.Distance, _config.Below, _config.ClearAir);
            _view.Share = Blend;
            _mixer.Mix.Tick(_view, Time.deltaTime);
            _mixer.Show();
        }

        /// <summary>The ordinary view at once: the party has been put somewhere else.</summary>
        public void Stop()
        {
            On = false;
            Blend = _speed = 0f;
            _view.Share = 0f;
            _mixer.Show();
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
                least = Mathf.Min(least, Share(Beyond(new Vector2(away.x, away.z), _half), _config.Inner, _config.Outer));
            }

            return anyone ? least : 0f;
        }

        /// <summary>How far outside a ground of this size somebody is who stands so far from its middle (m).</summary>
        public static float Beyond(Vector2 away, Vector2 half) => new Vector2(Mathf.Max(0f, Mathf.Abs(away.x) - half.x), Mathf.Max(0f, Mathf.Abs(away.y) - half.y)).magnitude;

        /// <summary>1 up to the inner distance, 0 from the outer one on, and evenly eased between.</summary>
        public static float Share(float distance, float inner, float outer) =>
            distance <= inner ? 1f : distance >= outer ? 0f : Mathf.SmoothStep(1f, 0f, (distance - inner) / (outer - inner));
    }
}
