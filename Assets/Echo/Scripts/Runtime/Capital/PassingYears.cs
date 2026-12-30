using System;
using System.Collections.Generic;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// What the hall shows while nobody decides (<see cref="LongWait"/>): the sun goes round it, it is evening, night and morning, faster and
    /// faster; the crown loses its shine; and moss grows round the feet of whoever stands still. As soon as they have decided it is day again.
    /// The same darkness falls for a moment when the crown sinks down between those who will fight for it.
    /// </summary>
    public sealed class PassingYears : MonoBehaviour
    {
        /// <summary>How fast it follows the time, and how fast it is day again (1/s).</summary>
        const float Follows = 3f, Returns = 1.4f;

        static readonly int GloomId = Shader.PropertyToID("_EchoGloom");
        static readonly int[] GoldIds =
        {
            Shader.PropertyToID("_Light"), Shader.PropertyToID("_Shade"), Shader.PropertyToID("_Inside"), Shader.PropertyToID("_Deep"),
            Shader.PropertyToID("_Edge"), Shader.PropertyToID("_Stone"), Shader.PropertyToID("_StoneLight"),
        };

        [SerializeField] Light _sun;
        [SerializeField] Camera _camera;

        [Tooltip("The crown on its stand, in Echo/KeeperGold.")]
        [SerializeField] Renderer[] _crown = Array.Empty<Renderer>();

        [Tooltip("The moss of each player.")]
        [SerializeField] Transform[] _moss = Array.Empty<Transform>();

        [Header("Night")]
        [Tooltip("What is left of the light, how much of the night there is, and what is left of the sun.")]
        [SerializeField] Color _gloom = new Color(0.2f, 0.25f, 0.6f);
        [SerializeField, Range(0f, 1f)] float _share = 0.9f;
        [SerializeField, Range(0f, 1f)] float _sunLeft = 0.14f;
        [SerializeField] Color _nightAir = new Color(0.08f, 0.09f, 0.26f);

        [Header("Evening and morning")]
        [SerializeField] Color _eveningAir = new Color(0.98f, 0.62f, 0.5f);
        [SerializeField] Color _eveningSun = new Color(1f, 0.62f, 0.36f);

        [Tooltip("From noon to its setting the sun goes so far round (degrees).")]
        [SerializeField] float _round = 75f;

        [Tooltip("When the crown sinks down between them it gets as dark as this.")]
        [SerializeField, Range(0f, 1f)] float _dark = 0.85f;

        [Tooltip("The gold when it has lost its shine, in the order of its shader: light, shade, inside, deep inside, edges, stones, lit stones.")]
        [SerializeField] Color[] _dull =
        {
            new Color(0.44f, 0.41f, 0.35f), new Color(0.27f, 0.26f, 0.25f), new Color(0.2f, 0.18f, 0.17f), new Color(0.12f, 0.11f, 0.11f),
            new Color(0.52f, 0.5f, 0.45f), new Color(0.24f, 0.21f, 0.28f), new Color(0.33f, 0.3f, 0.38f),
        };

        readonly float[] _height = new float[PlayerDeviceRoster.MaxPlayers];
        Color[] _gold;
        MaterialPropertyBlock _block;
        Color _air, _sunlight;
        Quaternion _stands;
        float _strength;
        float _turn;
        bool _known;

        /// <summary>How dark it is, how far the crown is dull, and how much moss somebody has, 0 to 1.</summary>
        public float Night { get; private set; }
        public float Dull { get; private set; }
        public float MossOf(int who) => who < _moss.Length && _moss[who].gameObject.activeSelf ? _moss[who].localScale.y / 1.3f : 0f;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            foreach (Transform moss in _moss)
            {
                moss.gameObject.SetActive(false);
            }
        }

        /// <summary>The next stage has its own light; only this is everybody's.</summary>
        void OnDisable()
        {
            if (_known)
            {
                Shader.SetGlobalVector(GloomId, Vector4.zero);
            }
        }

        /// <summary>Goes on by a frame.</summary>
        /// <param name="runs">Nobody has decided. Otherwise all of it goes back to what it was.</param>
        /// <param name="dark">The crown sinks down between them.</param>
        public void Show(LongWait wait, bool runs, bool dark, IReadOnlyList<PlayerController> players, float dt)
        {
            float night = Night, turn = _turn, dull = Dull, sun = runs ? wait.Sun : 0f;
            Night = Mathf.MoveTowards(Night, runs ? wait.Night : dark ? _dark : 0f, dt * (runs ? Follows : Returns));

            // In the middle of the night it is on the other side at once: nobody sees that.
            _turn = runs && Mathf.Abs(sun - _turn) > 1f ? sun : Mathf.MoveTowards(_turn, sun, dt * (runs ? Follows : Returns));
            Dull = Mathf.MoveTowards(Dull, runs ? wait.Dull : 0f, dt * Returns);
            if (night != Night || turn != _turn)
            {
                Turn();
            }

            if (dull != Dull)
            {
                Tarnish();
            }

            for (int i = 0; i < _moss.Length; i++)
            {
                Grow(i, wait, runs, i < players.Count ? players[i] : null, dt);
            }
        }

        void Turn()
        {
            if (!_known)
            {
                _known = true;
                _air = RenderSettings.fogColor;
                (_sunlight, _strength, _stands) = (_sun.color, _sun.intensity, _sun.transform.rotation);
            }

            // Between day and night it is red for a while.
            float evening = 4f * Night * (1f - Night);
            Color air = Color.Lerp(Color.Lerp(_air, _nightAir, Night), _eveningAir, 0.45f * evening);
            RenderSettings.fogColor = air;
            if (_camera != null)
            {
                _camera.backgroundColor = air;
            }

            _sun.color = Color.Lerp(_sunlight, _eveningSun, 0.8f * evening);
            _sun.intensity = _strength * Mathf.Lerp(1f, _sunLeft, Night);
            _sun.transform.rotation = Quaternion.AngleAxis(_turn * _round, Vector3.up) * _stands;
            Color gloom = _gloom.linear;
            Shader.SetGlobalVector(GloomId, new Vector4(gloom.r, gloom.g, gloom.b, _share * Night));
        }

        void Tarnish()
        {
            foreach (Renderer part in _crown)
            {
                if (part == null)
                {
                    continue;
                }

                if (Dull <= 0f)
                {
                    part.SetPropertyBlock(null);
                    continue;
                }

                _gold ??= Array.ConvertAll(GoldIds, id => part.sharedMaterial.GetColor(id));
                part.GetPropertyBlock(_block);
                for (int i = 0; i < GoldIds.Length && i < _dull.Length; i++)
                {
                    _block.SetColor(GoldIds[i], Color.Lerp(_gold[i], _dull[i], Dull));
                }

                part.SetPropertyBlock(_block);
            }
        }

        void Grow(int who, LongWait wait, bool runs, PlayerController player, float dt)
        {
            float grown = 0f;
            if (player != null)
            {
                Vector3 at = player.transform.position;
                wait.Stand(who, new Vector2(at.x, at.z), runs, dt);
                grown = runs ? wait.Moss(who) : Mathf.MoveTowards(MossOf(who), 0f, dt * Returns);
                if (MossOf(who) < 0.02f)
                {
                    _height[who] = at.y;
                }
            }

            Transform moss = _moss[who];
            if (moss.gameObject.activeSelf != grown > 0.01f)
            {
                moss.gameObject.SetActive(grown > 0.01f);
            }

            if (grown > 0.01f)
            {
                // From their feet outwards, and up a little.
                float wide = 0.5f + 1.4f * grown;
                Vector2 place = wait.MossAt(who);
                moss.position = new Vector3(place.x, _height[who], place.y);
                moss.localScale = new Vector3(wide, 1.3f * grown, wide);
            }
        }
    }
}
