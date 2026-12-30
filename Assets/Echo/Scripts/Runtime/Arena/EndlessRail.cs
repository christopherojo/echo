using Echo.Bosses;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Arena
{
    /// <summary>Shuts the round floor while a boss is on it: nobody gets off, and a thin ring of light shows where it ends.</summary>
    public sealed class EndlessRail : MonoBehaviour
    {
        const int Walls = 28, Steps = 96;
        const float High = 9f, Thick = 0.6f, ShowTime = 0.8f, Clear = 0.06f;

        /// <summary>Whoever is this much nearer to the middle than the rail is in (m).</summary>
        const float Inside = 0.8f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Glow = new Color(1f, 0.74f, 0.26f);

        [SerializeField] PlayerJoinManager _joinManager;
        [SerializeField, Min(1f)] float _radius = 14.2f;

        [Tooltip("An Echo/Glow material that lets the ground through.")]
        [SerializeField] Material _ringMaterial;

        GameObject _walls;
        LineRenderer _line;
        MaterialPropertyBlock _block;
        float _shown;

        public bool IsShut => _walls.activeSelf;

        public bool IsInside(Vector3 at)
        {
            Vector3 off = at - transform.position;
            return new Vector2(off.x, off.z).magnitude <= _radius - Inside;
        }

        void Awake()
        {
            _walls = new GameObject("Walls");
            _walls.transform.SetParent(transform, false);
            _walls.SetActive(false);
            float wide = 2f * (_radius + Thick) * Mathf.Tan(Mathf.PI / Walls) + 0.05f;
            for (int i = 0; i < Walls; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 360f * i / Walls, 0f);
                var wall = new GameObject("Wall").AddComponent<BoxCollider>();
                wall.transform.SetParent(_walls.transform, false);
                wall.transform.SetLocalPositionAndRotation(turn * new Vector3(0f, High * 0.5f - 1f, _radius + Thick * 0.5f), turn);
                wall.size = new Vector3(wide, High, Thick);
            }

            _block = new MaterialPropertyBlock();
            _line = new GameObject("Ring").AddComponent<LineRenderer>();
            _line.transform.SetParent(transform, false);
            _line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _line.sharedMaterial = _ringMaterial;
            _line.useWorldSpace = true;
            _line.alignment = LineAlignment.TransformZ;
            _line.loop = true;
            _line.positionCount = Steps;
            _line.widthMultiplier = 0.1f;
            _line.shadowCastingMode = ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.enabled = false;
            for (int i = 0; i < Steps; i++)
            {
                float angle = Mathf.PI * 2f * i / Steps;
                _line.SetPosition(i, transform.position + new Vector3(Mathf.Sin(angle) * _radius, Clear, Mathf.Cos(angle) * _radius));
            }
        }

        /// <summary>Brings everybody onto the floor who isn't, and shuts it.</summary>
        public void Shut()
        {
            if (!PartyFight.Anyone(_joinManager.Players, IsInside))
            {
                BringOneIn();
            }

            PartyFight.BringEveryoneIn(_joinManager.Players, IsInside, transform.position);
            _walls.SetActive(true);
        }

        public void Open() => _walls.SetActive(false);

        /// <summary>All of them are up in the hills: the first comes down to the edge they are nearest to.</summary>
        void BringOneIn()
        {
            foreach (PlayerController player in _joinManager.Players)
            {
                if (!player.IsDead)
                {
                    Vector3 off = player.transform.position - transform.position;
                    off.y = 0f;
                    player.PlaceAt(transform.position + Vector3.ClampMagnitude(off, _radius - 2f * Inside));
                    return;
                }
            }
        }

        void Update()
        {
            _shown = Mathf.MoveTowards(_shown, IsShut ? 1f : 0f, Time.deltaTime / ShowTime);
            _line.enabled = _shown > 0.01f;
            if (_line.enabled)
            {
                _block.SetColor(ColorId, Glow);
                _block.SetFloat(AlphaId, _shown * (0.34f + 0.1f * Mathf.Sin(Time.time * 2f)));
                _line.SetPropertyBlock(_block);
            }
        }
    }
}
