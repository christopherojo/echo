using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>The knot behind a pan. Out of reach it rings and holds; from the risen pan each blow snaps a strand.</summary>
    public sealed class ScaleKnot : MonoBehaviour, IHittable
    {
        static readonly Color Pale = new Color(0.86f, 0.74f, 1f), Gold = new Color(1f, 0.82f, 0.45f);

        [SerializeField] CapitalScales _scales;
        [SerializeField] int _pan;
        [SerializeField] GameObject[] _strands = Array.Empty<GameObject>();
        [SerializeField] Transform _heart;
        [SerializeField] Material _debrisMaterial;

        float _shaken;

        public bool IsFoe => false;

        public bool ReceiveHit(in HitInfo hit)
        {
            int before = _scales.Rules.Strands(_pan);
            if (before == 0)
            {
                return false;
            }

            _shaken = 1f;
            if (!_scales.Cut(_pan))
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.08f, worldPos: transform.position);
                return false;
            }

            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0.06f, cooldown: 0.05f, worldPos: transform.position);
            ShardBurst.Spawn(_debrisMaterial, _heart.position, -hit.Direction + Vector3.up, Pale, Gold, 16, 5f, 0.2f);
            CameraShake.Add(0.2f);
            return false;
        }

        void Update()
        {
            int left = _scales.Rules.Strands(_pan);
            for (int i = 0; i < _strands.Length; i++)
            {
                _strands[i].SetActive(i * _scales.Config.Strands < left * _strands.Length);
            }

            // Its heart beats when somebody could reach it.
            bool near = left > 0 && _scales.Reaches(_pan);
            _shaken = Mathf.MoveTowards(_shaken, 0f, Time.deltaTime * 4f);
            float beat = near ? 1.1f + 0.22f * Mathf.Sin(Time.time * 7f) : 0.7f;
            _heart.localScale = Vector3.one * (left == 0 ? 0f : beat + 0.3f * _shaken);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 45f) * 5f * _shaken);
        }
    }
}
