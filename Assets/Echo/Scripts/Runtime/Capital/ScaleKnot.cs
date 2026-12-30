using System;
using Echo.Audio;
using Echo.CameraRig;
using Echo.Combat;
using Echo.World;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The knot behind a pan. Out of reach it rings and holds; from the risen pan each blow snaps a strand. With three or four players two
    /// have to strike it by turns: of the two lights over it one has the colour of whoever struck last, and the other still waits.
    /// </summary>
    public sealed class ScaleKnot : MonoBehaviour, IHittable
    {
        static readonly Color Pale = new Color(0.86f, 0.74f, 1f), Gold = new Color(1f, 0.82f, 0.45f);

        [SerializeField] CapitalScales _scales;
        [SerializeField] int _pan;
        [SerializeField] GameObject[] _strands = Array.Empty<GameObject>();
        [SerializeField] Transform _heart;
        [SerializeField] RootHeart _beats;
        [SerializeField] Material _debrisMaterial;

        readonly HandLight[] _hands = new HandLight[2];

        public bool IsFoe => false;

        public bool ReceiveHit(in HitInfo hit)
        {
            int before = _scales.Rules.Strands(_pan);
            if (before == 0)
            {
                return false;
            }

            bool cut = _scales.Cut(_pan, hit.AttackerIndex);
            _beats.Wince(hit.Direction, cut);
            if (!cut)
            {
                SoundPlayer.PlayCue(lib => lib.Shield, volume: 0.6f, pitchJitter: 0.05f, cooldown: 0.08f, worldPos: transform.position);
                return false;
            }

            SoundPlayer.PlayCue(lib => lib.GateLatch, volume: 0.9f, pitchJitter: 0.06f, cooldown: 0.05f, worldPos: transform.position);
            ShardBurst.Spawn(_debrisMaterial, _heart.position, -hit.Direction + Vector3.up, Pale, Gold, 16, 5f, 0.2f);
            GreenCore.Spill(_debrisMaterial, _heart.position, -hit.Direction + Vector3.up, 3, 5f, 0.18f);
            CameraShake.Add(0.2f);
            return false;
        }

        void Awake()
        {
            for (int i = 0; i < _hands.Length; i++)
            {
                _hands[i] = new HandLight(transform, 0.42f);
            }
        }

        /// <summary>The one who struck last on their own side of it, and the empty light beside theirs.</summary>
        void ShowHands(bool shows)
        {
            Color? last = _scales.LastAt(_pan);
            Vector3 middle = _heart.position + Vector3.up * _scales.Config.KnotLightsHigh;
            int side = _scales.Rules.Strands(_pan) % 2;
            for (int i = 0; i < _hands.Length; i++)
            {
                _hands[i].Tick(Time.deltaTime, shows, HandLight.InRow(middle, i, _hands.Length, _scales.Config.KnotLightsApart), i == side ? last : null);
            }
        }

        void Update()
        {
            int left = _scales.Rules.Strands(_pan);
            for (int i = 0; i < _strands.Length; i++)
            {
                _strands[i].SetActive(i * _scales.Config.Strands < left * _strands.Length);
            }

            // It beats when somebody could reach it.
            _beats.IsThere = left > 0;
            _beats.IsOpen = left > 0 && _scales.Reaches(_pan);
            ShowHands(_beats.IsOpen && _scales.TakesTurns);
        }
    }
}
