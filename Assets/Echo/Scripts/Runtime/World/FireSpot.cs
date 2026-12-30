using System;
using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// A bowl for a fire: the market's shrine, a beacon, a lantern in the drowned court. One that burns gives the party a light; one that
    /// doesn't takes theirs, and may then be the place where they come back.
    /// </summary>
    public sealed class FireSpot : MonoBehaviour, IStageWork, IRiddle
    {
        static readonly List<FireSpot> All = new List<FireSpot>();
        static readonly Color Spark = new Color(1f, 0.72f, 0.28f);
        const float GrowTime = 0.5f;

        /// <summary>A wick about to catch again is this big beside a fire.</summary>
        const float EmberSize = 0.4f;

        [Tooltip("What burns in it, its foot at its origin.")]
        [SerializeField] Transform _fire;
        [SerializeField] bool _burnsFirst;
        [SerializeField] Material _debrisMaterial;

        [Tooltip("Lit by the party, it is the checkpoint with this order from then on. -1: it is none.")]
        [SerializeField] int _checkpoint = -1;
        [SerializeField] Vector3 _comeBackAt;
        [SerializeField] PlayerJoinManager _joinManager;

        [Tooltip("How far its light reaches, and how far what it stands on keeps people off its middle (m).")]
        [SerializeField, Min(0f)] float _reach = 9f;
        [SerializeField, Min(0f)] float _foot = 0.7f;

        [Tooltip("On the ground beside it, where the party's lantern stands while nobody carries it. All 0: in front of it.")]
        [SerializeField] Vector3 _lanternAt;

        Vector3 _size;
        float _grown;

        public static IReadOnlyList<FireSpot> Everywhere => All;
        public bool Burns { get; private set; }
        public bool IsCheckpoint => _checkpoint >= 0;
        public Vector3 ComeBackAt => _comeBackAt;

        /// <summary>The middle of its fire.</summary>
        public Vector3 Heart => _fire.position + Vector3.up * 0.45f;
        public float Reach => _reach;
        public float Foot => _foot;
        public Vector3 LanternAt => _lanternAt != Vector3.zero ? _lanternAt : transform.position + Vector3.back * (_foot + 0.95f);

        /// <summary>Whoever comes to it while it burns may take a light from it.</summary>
        public bool Gives { get; set; } = true;

        /// <summary>Out, but about to catch again by itself (0 to 1): its wick glows, and grows brighter.</summary>
        public float Ember { get; set; }

        /// <summary>0 out, 1 burning high.</summary>
        public float Glow => _grown;
        public event Action<FireSpot> Changed;

        void Awake()
        {
            _size = _fire.localScale;
            Burns = _burnsFirst;
            _grown = Burns ? 1f : 0f;
            Show();
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>The party's light has lit it.</summary>
        public int Done => Burns && !_burnsFirst ? 1 : 0;

        public void SetDone(int done)
        {
            Burns = true;
            _grown = 1f;
            Show();
        }

        /// <summary>Only the beacons bar the way as long as they are out.</summary>
        public bool IsSolved => Burns || !IsCheckpoint;
        public Vector3 Place => transform.position;

        /// <summary>It catches fire without the party's light, which stays with whoever carries it.</summary>
        public void Solve() => Kindle();

        public void Kindle()
        {
            if (Burns)
            {
                return;
            }

            Burns = true;
            CameraShake.Add(0.12f);
            ShardBurst.Spawn(_debrisMaterial, Heart, Vector3.up, Spark, Color.white, 26, 5f, 0.13f);
            if (_checkpoint >= 0)
            {
                _joinManager.SetCheckpoint(_comeBackAt, _checkpoint);
            }

            Changed?.Invoke(this);
        }

        public void PutOut()
        {
            if (!Burns)
            {
                return;
            }

            Burns = false;
            ShardBurst.Spawn(_debrisMaterial, Heart, Vector3.up, new Color(0.5f, 0.5f, 0.66f), new Color(0.8f, 0.82f, 0.95f), 18, 3f, 0.2f);
            Changed?.Invoke(this);
        }

        /// <summary>It spits sparks: here is a light to be had.</summary>
        public void Beckon() => ShardBurst.Spawn(_debrisMaterial, Heart, Vector3.up, Spark, Color.white, 34, 6.5f, 0.14f);

        void Update()
        {
            _grown = Mathf.MoveTowards(_grown, Burns ? 1f : EmberSize * Ember, Time.deltaTime / GrowTime);
            Show();
        }

        void Show()
        {
            _fire.gameObject.SetActive(_grown > 0.01f);
            Dance(_fire, _size * Mathf.SmoothStep(0f, 1f, _grown), GetInstanceID() * 0.37f);
        }

        /// <summary>Flames are one shape: they lean, stretch and turn a little.</summary>
        internal static void Dance(Transform fire, Vector3 size, float seed)
        {
            float t = Time.time * 5.3f + seed;
            float tall = 1f + 0.13f * Mathf.Sin(t) + 0.07f * Mathf.Sin(t * 2.7f);
            fire.localScale = new Vector3(size.x * (2f - tall), size.y * tall, size.z * (2f - tall));
            fire.localRotation = Quaternion.Euler(5f * Mathf.Sin(t * 0.83f), t * 9f, 5f * Mathf.Sin(t * 1.21f));
        }
    }
}
