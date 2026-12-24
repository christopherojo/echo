using Echo.Player;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// World-space revive indicator shown over a downed player while waiting on a co-op partner (D63).
    /// Displays a beacon bar above the fallen body that fills from 0 to 1 over the 2 s partner revive.
    /// </summary>
    public sealed class ReviveIndicator : MonoBehaviour
    {
        const float BarWidth = 1.35f;
        const float BarHeight = 0.16f;
        const float HeightOffset = 1.65f;

        static readonly Color IdleBeacon = new Color(0.95f, 0.78f, 0.35f, 0.85f);
        static readonly Color RevivingFill = new Color(0.32f, 1f, 0.62f, 0.95f);
        static readonly Color BackColor = new Color(0.08f, 0.06f, 0.12f, 0.78f);

        PlayerController _player;
        Transform _root;
        Transform _fill;
        Renderer _fillRenderer;
        Material _backMat;
        Material _fillMat;

        void Awake()
        {
            _player = GetComponent<PlayerController>();
            BuildVisuals();
        }

        void BuildVisuals()
        {
            _root = new GameObject("Revive Indicator").transform;
            _root.SetParent(transform, false);
            _root.localPosition = new Vector3(0f, HeightOffset, 0f);

            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _backMat = new Material(shader) { color = BackColor };
            _fillMat = new Material(shader) { color = IdleBeacon };

            GameObject back = GameObject.CreatePrimitive(PrimitiveType.Quad);
            back.name = "Back";
            Destroy(back.GetComponent<Collider>());
            back.transform.SetParent(_root, false);
            back.transform.localScale = new Vector3(BarWidth + 0.08f, BarHeight + 0.06f, 1f);
            Renderer backRenderer = back.GetComponent<Renderer>();
            backRenderer.sharedMaterial = _backMat;
            backRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fill.name = "Fill";
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(_root, false);
            fill.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            fill.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);
            _fillRenderer = fill.GetComponent<Renderer>();
            _fillRenderer.sharedMaterial = _fillMat;
            _fillRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _fill = fill.transform;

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
            }
            else
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f);
                float width = BarWidth * (0.28f + 0.14f * pulse);
                _fill.localScale = new Vector3(width, BarHeight * 0.8f, 1f);
                _fill.localPosition = new Vector3(0f, 0f, -0.01f);
                _fillMat.color = Color.Lerp(IdleBeacon * 0.65f, IdleBeacon, pulse);
            }
        }

        void OnDestroy()
        {
            if (_backMat != null)
            {
                Destroy(_backMat);
            }

            if (_fillMat != null)
            {
                Destroy(_fillMat);
            }
        }
    }
}
