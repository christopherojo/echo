using System.Collections.Generic;
using Echo.Combat;
using Echo.Level;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A wall of dry reeds across the way. A sword does nothing to it; the party's light burns it down.</summary>
    public sealed class DryReeds : MonoBehaviour, IStageWork, IRiddle
    {
        static readonly List<DryReeds> All = new List<DryReeds>();
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color Ember = new Color(1f, 0.55f, 0.16f), Ash = new Color(0.2f, 0.17f, 0.24f);

        [SerializeField] FenlightConfig _config;
        [SerializeField] Flame _flame;
        [SerializeField] Transform _model;
        [SerializeField] Collider _wall;

        [Tooltip("Fires that run along it while it burns.")]
        [SerializeField] Transform[] _fires = new Transform[0];
        [SerializeField] Material _debrisMaterial;

        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        float _burnt = -1f;

        public bool IsBurning => _burnt >= 0f && !IsGone;
        public bool IsGone => _burnt >= _config.ReedTime;

        void Awake()
        {
            _renderers = _model.GetComponentsInChildren<Renderer>();
            _block = new MaterialPropertyBlock();
            Show(0f);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Two ways lead round to the west, and one of these stands across either: with one of them burnt nobody needs the other way.</summary>
        public bool IsSolved => All.Exists(one => one._burnt >= 0f);
        public Vector3 Place => transform.position;

        /// <summary>They catch fire without the party's light, all of them, so that it doesn't matter which of the ways it stands on.</summary>
        public void Solve()
        {
            foreach (DryReeds one in All)
            {
                one._burnt = Mathf.Max(0f, one._burnt);
            }
        }

        public int Done => _burnt >= 0f ? 1 : 0;

        public void SetDone(int done)
        {
            _burnt = _config.ReedTime;
            Show(1f);
            _wall.enabled = false;
            _model.gameObject.SetActive(false);
        }

        void Update()
        {
            if (GamePause.IsPaused || IsGone)
            {
                return;
            }

            if (_burnt < 0f)
            {
                Vector3 off = transform.InverseTransformPoint(_flame.Position);
                float beside = Mathf.Max(0f, Mathf.Abs(off.x) - 3f);
                if (_flame.Shines && Mathf.Abs(off.y) < 3.5f && new Vector2(beside, off.z).magnitude < _config.ReedReach)
                {
                    _burnt = 0f;
                }

                return;
            }

            _burnt += Time.deltaTime;
            float share = Mathf.Clamp01(_burnt / _config.ReedTime);
            Show(share);
            if (IsGone)
            {
                _wall.enabled = false;
                _model.gameObject.SetActive(false);
                ShardBurst.Spawn(_debrisMaterial, transform.position + Vector3.up * 0.6f, Vector3.up, Ember, Ash, 40, 4f, 0.12f);
                GreenCore.Spill(_debrisMaterial, transform.position + Vector3.up * 0.6f, Vector3.up, 4, 4f, 0.12f);
            }
        }

        void Show(float share)
        {
            _model.localScale = new Vector3(1f, 1f - 0.86f * share * share, 1f);
            Color tint = Color.Lerp(Ember, Ash, share);
            tint.a = share <= 0f ? 0f : Mathf.Clamp01(share * 2.4f) * 0.9f;
            _block.SetColor(FlashColorId, tint);
            foreach (Renderer part in _renderers)
            {
                part.SetPropertyBlock(_block);
            }

            for (int i = 0; i < _fires.Length; i++)
            {
                float own = Mathf.Clamp01(share * 3f - 0.25f * Mathf.Abs(i - (_fires.Length - 1) * 0.5f)) * Mathf.Clamp01((1f - share) * 4f);
                _fires[i].gameObject.SetActive(own > 0.02f);
                FireSpot.Dance(_fires[i], Vector3.one * (1.9f * own), i * 1.9f);
            }
        }
    }
}
