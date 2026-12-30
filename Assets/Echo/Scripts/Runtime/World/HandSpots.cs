using System;
using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Places on the ground of which each wants one pair of hands (<see cref="HandPlaces"/>): a ring of light round each and a small
    /// light over it (<see cref="HandLight"/>), pale until somebody stands there and then in the colour of their cloak.
    /// </summary>
    public sealed class HandSpots
    {
        const int Steps = 36;
        const float Clear = 0.07f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Gold = new Color(1f, 0.74f, 0.26f);

        readonly HandPlaces _places;
        readonly HandLight[] _lights;
        readonly LineRenderer[] _rings;
        readonly PlayerController[] _holders;
        readonly float[] _shown;
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly float _reach, _high;

        /// <param name="reach">So near one has to stand; the ring is as wide (m).</param>
        /// <param name="high">So far over the ground the light hangs (m).</param>
        public HandSpots(Transform parent, float reach, float high = 2.5f, int most = PlayerDeviceRoster.MaxPlayers)
        {
            _reach = reach;
            _high = high;
            _places = new HandPlaces(most);
            _holders = new PlayerController[most];
            _shown = new float[most];
            _lights = new HandLight[most];
            _rings = new LineRenderer[most];
            for (int i = 0; i < most; i++)
            {
                _lights[i] = new HandLight(parent, 0.34f);
                _rings[i] = Ring(parent);
            }
        }

        public int Wanted => _places.Wanted;
        public int Held => _places.Held;

        /// <summary>Everybody who is wanted is there; also where nobody is wanted.</summary>
        public bool AreAllHeld => _places.AreAllHeld;

        /// <summary>Who stands there, or null.</summary>
        public PlayerController HolderOf(int place) => _holders[place];
        public bool Has(PlayerController player) => player != null && Array.IndexOf(_holders, player) >= 0;

        /// <param name="wanted">The first so many places want somebody; the others are dark.</param>
        /// <param name="at">Where they are, on the ground.</param>
        /// <param name="may">Who can be there at all; everybody, if it isn't said.</param>
        public void Tick(float dt, int wanted, IReadOnlyList<Vector3> at, IReadOnlyList<PlayerController> players, Func<PlayerController, bool> may = null)
        {
            _places.Tick(Mathf.Min(wanted, at.Count), players.Count, (one, place) => IsAt(players[one], at[place]) && (may == null || may(players[one])));
            for (int i = 0; i < _lights.Length; i++)
            {
                bool shows = i < _places.Wanted;
                int holder = _places.HolderOf(i);
                _holders[i] = holder == HandPlaces.Nobody ? null : players[holder];
                Vector3 ground = i < at.Count ? at[i] : Vector3.zero;
                Color? cloak = _holders[i] != null ? _holders[i].Color : (Color?)null;
                _lights[i].Tick(dt, shows, ground + Vector3.up * _high, cloak);
                _shown[i] = Mathf.MoveTowards(_shown[i], shows ? 1f : 0f, dt * 3f);
                Draw(_rings[i], ground + Vector3.up * Clear, cloak, _shown[i]);
            }
        }

        bool IsAt(PlayerController player, Vector3 place)
        {
            // Whoever carries something has no hand free.
            if (player == null || player.IsDead || player.Load != null)
            {
                return false;
            }

            Vector3 off = player.transform.position - place;
            float up = off.y;
            off.y = 0f;
            return Mathf.Abs(up) < 1.6f && off.sqrMagnitude < _reach * _reach;
        }

        void Draw(LineRenderer ring, Vector3 middle, Color? cloak, float shown)
        {
            ring.enabled = shown > 0.01f;
            if (!ring.enabled)
            {
                return;
            }

            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.4f);
            float radius = _reach * (cloak.HasValue ? 0.82f : 0.9f + 0.05f * breath);
            for (int i = 0; i < Steps; i++)
            {
                float angle = Mathf.PI * 2f * i / (Steps - 1);
                ring.SetPosition(i, middle + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius);
            }

            ring.widthMultiplier = cloak.HasValue ? 0.12f : 0.06f;
            _block.SetColor(ColorId, cloak ?? Gold);
            _block.SetFloat(AlphaId, shown * (cloak.HasValue ? 1f : Mathf.Lerp(0.35f, 0.7f, breath)));
            ring.SetPropertyBlock(_block);
        }

        static LineRenderer Ring(Transform parent)
        {
            var thing = new GameObject("Hand Spot");
            thing.transform.SetParent(parent, false);
            thing.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = thing.AddComponent<LineRenderer>();
            line.sharedMaterial = HandLight.Glow;
            line.useWorldSpace = true;
            line.alignment = LineAlignment.TransformZ;
            line.positionCount = Steps;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
