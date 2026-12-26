using System;
using Echo.Level;
using Echo.Player;
using Echo.Session;
using Echo.World;
using UnityEngine;

namespace Echo.Valley
{
    /// <summary>
    /// Long before anybody meets them, the two Hounds are seen: they run along a ridge, always a way ahead, and are light at its end.
    /// Once, when somebody comes by.
    /// </summary>
    public sealed class HoundsRun : MonoBehaviour, IStageWork
    {
        const float Turning = 9f, Heart = 1f, Drawn = 11f; // the ground speed its run was drawn for (m/s)

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField] ValleyConfig _config;

        [Tooltip("Their way over the land, a place every metre or so.")]
        [SerializeField] Vector3[] _places = Array.Empty<Vector3>();

        [Tooltip("Somebody this near to this object sets them off (m).")]
        [Min(1f)] [SerializeField] float _reach = 8f;

        [SerializeField] Animator[] _hounds = Array.Empty<Animator>();
        [SerializeField] Color[] _lights = Array.Empty<Color>();
        [SerializeField] AnimationClip _run;
        [SerializeField] Material _moteMaterial;

        RunWay _way;
        ClipPoser[] _posers = Array.Empty<ClipPoser>();
        LightStream _stream;
        float _since = -1f;

        public bool HasBegun => _since >= 0f;
        public bool IsOver { get; private set; }

        void Awake()
        {
            _way = new RunWay(_places);
            foreach (Animator hound in _hounds)
            {
                hound.gameObject.SetActive(false);
            }
        }

        public int Done => HasBegun || IsOver ? 1 : 0;

        public void SetDone(int done) => IsOver = true;

        void Update()
        {
            if (GamePause.IsPaused || IsOver)
            {
                return;
            }

            if (_since < 0f)
            {
                if (SomebodyIsNear())
                {
                    Begin();
                }

                return;
            }

            _since += Time.deltaTime;
            _stream.Tick(Time.deltaTime);
            bool running = false;
            for (int i = 0; i < _hounds.Length; i++)
            {
                running |= Run(i, (_since - i * _config.HoundsGap) * _config.HoundsSpeed);
            }

            IsOver = !running && !_stream.Flows;
        }

        void OnDestroy()
        {
            foreach (ClipPoser poser in _posers)
            {
                poser?.Destroy();
            }
        }

        bool SomebodyIsNear()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                Vector3 off = player.transform.position - transform.position;
                if (!player.IsDead && new Vector2(off.x, off.z).magnitude < _reach)
                {
                    return true;
                }
            }

            return false;
        }

        void Begin()
        {
            _since = 0f;
            _posers = new ClipPoser[_hounds.Length];
            _stream = new LightStream(transform, _moteMaterial, 90 * _hounds.Length);
        }

        /// <returns>False once it has come to the end.</returns>
        bool Run(int hound, float far)
        {
            Transform body = _hounds[hound].transform.parent;
            GameObject shown = _hounds[hound].gameObject;
            if (far < 0f)
            {
                return true;
            }

            Vector3 at = _way.At(far, out Vector3 way);
            float size = body.localScale.y;
            if (far >= _way.Length)
            {
                if (shown.activeSelf)
                {
                    shown.SetActive(false);
                    _stream.Flow(at + Vector3.up * (Heart * size), 0.9f * size, at + way * 7f + Vector3.up * 5f, 2.2f, 1.5f, 55, _lights[hound], Color.Lerp(_lights[hound], Color.white, 0.6f));
                }

                return false;
            }

            Quaternion turn = Quaternion.LookRotation(way);
            body.SetPositionAndRotation(at, shown.activeSelf ? Quaternion.Slerp(body.rotation, turn, 1f - Mathf.Exp(-Turning * Time.deltaTime)) : turn);
            if (!shown.activeSelf)
            {
                shown.SetActive(true);
                _posers[hound] = new ClipPoser(_hounds[hound], "Hounds Run");
                // Out of light, as they go into it again at the end.
                _stream.Flow(at + Vector3.up * 2.5f, 1.8f, at + way * 3f + Vector3.up * (Heart * size), 0.8f, 0.7f, 35, _lights[hound], Color.white);
            }

            _posers[hound].Pose(_run, Mathf.Repeat(far / (Drawn * size) + hound * 0.21f, _run.length));
            return true;
        }
    }
}
