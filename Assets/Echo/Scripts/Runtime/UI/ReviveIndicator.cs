using Echo.Player;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// World-space revive indicator shown over a downed player while waiting on a co-op partner (D63).
    /// Displays an editorial dark-ink track framed with warm-gold hairlines and flanking gold diamond crests
    /// that fills from 0 to 1 over the 2 s partner revive.
    /// </summary>
    public sealed class ReviveIndicator : MonoBehaviour
    {
        const float BarWidth = 1.35f;
        const float BarHeight = 0.16f;
        const float HeightOffset = 1.65f;
        const float BackPaddingX = 0.12f;
        const float BackPaddingY = 0.07f;
        const float HairlineHeight = 0.022f;
        const float CrestSize = 0.075f;
        const float CrestOffsetX = BarWidth * 0.5f + 0.085f;

        static readonly Color32 BackColor = new Color32(0x06, 0x0E, 0x1D, 0xD6);
        static readonly Color32 GoldHairlineColor = new Color32(0xDE, 0xB7, 0x78, 0xD8);
        static readonly Color32 CrestDiamondColor = new Color32(0xFF, 0xEC, 0xA2, 0xE6);
        static readonly Color IdleBeacon = new Color(0.97f, 0.82f, 0.44f, 0.90f);
        static readonly Color RevivingFill = new Color(0.32f, 0.96f, 0.64f, 0.96f);

        PlayerController _player;
        Transform _root;
        Transform _fill;
        Material _backMat;
        Material _fillMat;
        Material _hairlineMat;
        Material _crestMat;

        /// <summary>Root transform of the world-space indicator ("Revive Indicator").</summary>
        public Transform Root => _root;

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            EnsureVisuals();
        }

        /// <summary>Builds the editorial dark-ink and warm-gold indicator visuals once (safe in EditMode and PlayMode).</summary>
        public void EnsureVisuals()
        {
            if (_root != null)
            {
                return;
            }

            _root = new GameObject("Revive Indicator").transform;
            _root.SetParent(transform, false);
            _root.localPosition = new Vector3(0f, HeightOffset, 0f);

            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _backMat = CreateMaterial(shader, BackColor);
            _fillMat = CreateMaterial(shader, IdleBeacon);
            _hairlineMat = CreateMaterial(shader, GoldHairlineColor);
            _crestMat = CreateMaterial(shader, CrestDiamondColor);

            float backWidth = BarWidth + BackPaddingX;
            float backHeight = BarHeight + BackPaddingY;

            CreateQuad("Back", Vector3.zero, new Vector3(backWidth, backHeight, 1f), Quaternion.identity, _backMat);

            GameObject fill = CreateQuad("Fill", new Vector3(0f, 0f, -0.01f), new Vector3(BarWidth, BarHeight, 1f), Quaternion.identity, _fillMat);
            _fill = fill.transform;

            float hairlineY = backHeight * 0.5f;
            CreateQuad("Gold Border Top", new Vector3(0f, hairlineY, -0.015f), new Vector3(backWidth * 0.96f, HairlineHeight, 1f), Quaternion.identity, _hairlineMat);
            CreateQuad("Gold Border Bottom", new Vector3(0f, -hairlineY, -0.015f), new Vector3(backWidth * 0.96f, HairlineHeight, 1f), Quaternion.identity, _hairlineMat);

            Quaternion diamondRot = Quaternion.Euler(0f, 0f, 45f);
            CreateQuad("Crest Left", new Vector3(-CrestOffsetX, 0f, -0.018f), new Vector3(CrestSize, CrestSize, 1f), diamondRot, _crestMat);
            CreateQuad("Crest Right", new Vector3(CrestOffsetX, 0f, -0.018f), new Vector3(CrestSize, CrestSize, 1f), diamondRot, _crestMat);

            _root.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (_player == null || _player.Life == null || _root == null)
            {
                return;
            }

            PlayerLife life = _player.Life;
            bool show = life.IsDead && life.WaitingForPartner;
            if (_root.gameObject.activeSelf != show)
            {
                _root.gameObject.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                _root.rotation = cam.transform.rotation;
            }

            if (life.IsBeingRevived)
            {
                float progress = Mathf.Clamp01(life.ReviveProgress);
                float width = Mathf.Max(0.02f, BarWidth * progress);
                _fill.localScale = new Vector3(width, BarHeight, 1f);
                _fill.localPosition = new Vector3((width - BarWidth) * 0.5f, 0f, -0.01f);
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 12f);
                _fillMat.color = RevivingFill * pulse;
                if (_crestMat != null)
                {
                    _crestMat.color = Color.Lerp(CrestDiamondColor, RevivingFill, 0.45f) * pulse;
                }
            }
            else
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f);
                float width = BarWidth * (0.28f + 0.14f * pulse);
                _fill.localScale = new Vector3(width, BarHeight * 0.8f, 1f);
                _fill.localPosition = new Vector3(0f, 0f, -0.01f);
                _fillMat.color = Color.Lerp(IdleBeacon * 0.65f, IdleBeacon, pulse);
                if (_crestMat != null)
                {
                    _crestMat.color = Color.Lerp((Color)CrestDiamondColor * 0.72f, CrestDiamondColor, pulse);
                }
            }
        }

        void OnDestroy()
        {
            DestroySafe(_backMat);
            DestroySafe(_fillMat);
            DestroySafe(_hairlineMat);
            DestroySafe(_crestMat);
            _backMat = null;
            _fillMat = null;
            _hairlineMat = null;
            _crestMat = null;
        }

        GameObject CreateQuad(string quadName, Vector3 localPosition, Vector3 localScale, Quaternion localRotation, Material material)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = quadName;
            Collider collider = quad.GetComponent<Collider>();
            if (collider != null)
            {
                DestroySafe(collider);
            }

            quad.transform.SetParent(_root, false);
            quad.transform.localPosition = localPosition;
            quad.transform.localScale = localScale;
            quad.transform.localRotation = localRotation;

            Renderer renderer = quad.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return quad;
        }

        static Material CreateMaterial(Shader shader, Color color)
        {
            return new Material(shader)
            {
                color = color,
                hideFlags = HideFlags.DontSave,
            };
        }

        static void DestroySafe(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
