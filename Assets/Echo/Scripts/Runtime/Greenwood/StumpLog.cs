using Echo.Combat;
using Echo.Session;
using UnityEngine;

namespace Echo.Greenwood
{
    /// <summary>
    /// What the woodcutter works at while nobody disturbs him: a banded log like the gate's bar on his stump. As many strokes as the
    /// bar takes go through it; its halves roll off, and the next one lies there. Whoever watches him has seen what his axe is good for.
    /// </summary>
    public sealed class StumpLog : MonoBehaviour
    {
        const float RollTime = 0.45f, LieTime = 1.5f, NextTime = 0.35f;

        static readonly Color Pale = new Color(0.98f, 0.9f, 0.74f), Heart = new Color(0.86f, 0.62f, 0.4f), Brass = new Color(1f, 0.8f, 0.36f);

        [SerializeField] GreenwoodConfig _config;

        [Tooltip("The two halves, lying to the left and the right of here as he sees them.")]
        [SerializeField] Transform[] _halves = new Transform[0];
        [SerializeField] Material _debrisMaterial;

        Vector3[] _places;
        Quaternion[] _lies;
        Vector3 _size;
        int _cuts;
        float _apart = -1f;
        float _jolt;

        /// <summary>Logs he has cut through since the scene began.</summary>
        public int Done { get; private set; }

        void Awake()
        {
            _places = System.Array.ConvertAll(_halves, half => half.localPosition);
            _lies = System.Array.ConvertAll(_halves, half => half.localRotation);
            _size = transform.localScale;
        }

        /// <summary>His axe comes down on it.</summary>
        public void Strike()
        {
            if (_apart >= 0f)
            {
                return;
            }

            _cuts++;
            _jolt = 1f;
            ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.15f, Vector3.up, Heart, Pale, 12, 4.5f, 0.15f);
            if (_cuts >= _config.BarStrokes)
            {
                _cuts = 0;
                _apart = 0f;
                Done++;
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.15f, Vector3.up, Brass, Pale, 8, 5.5f, 0.12f);
            }
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _jolt = Mathf.MoveTowards(_jolt, 0f, Time.deltaTime / 0.3f);
            float roll = 0f, there = 1f;
            if (_apart >= 0f)
            {
                _apart += Time.deltaTime;
                float next = (_apart - RollTime - LieTime) / NextTime;
                roll = next < 0f ? Mathf.Clamp01(_apart / RollTime) : 0f;
                there = next < 0f ? 1f : Mathf.Clamp01(next);
                if (next >= 1f)
                {
                    _apart = -1f;
                }
            }

            transform.localScale = _size * Mathf.Max(0.02f, Mathf.SmoothStep(0f, 1f, there));
            for (int i = 0; i < _halves.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                _halves[i].localPosition = _places[i] + new Vector3(side * (0.05f * _cuts + 0.55f * roll), 0.06f * _jolt - 0.34f * roll * roll, 0.1f * side * _cuts);
                _halves[i].localRotation = Quaternion.Euler(0f, 5f * _cuts + 16f * roll * side, -side * 14f * roll) * _lies[i];
            }
        }
    }
}
