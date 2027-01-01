using System;
using Echo.Audio;
using Echo.Combat;
using Echo.Enemies;
using Echo.Training;
using UnityEngine;

namespace Echo.Mile
{
    /// <summary>
    /// A violet light that one of the remembered foes carries over its head. As long as it burns its bearer mends; if they fall it stays where
    /// they fell. Only the blow of an echo puts it out, or one from a blade an echo has struck.
    /// </summary>
    public sealed class EchoLamp : MonoBehaviour, IHittable
    {
        const float Over = 1.9f, Floats = 0.12f, Follows = 9f;

        static readonly int ColorId = Shader.PropertyToID("_BaseColor"), AlphaId = Shader.PropertyToID("_Alpha");
        static readonly Color Violet = new Color(0.7f, 0.4f, 1f), Pale = new Color(0.95f, 0.85f, 1f);

        [SerializeField] Renderer _core;
        [SerializeField] Renderer _halo;
        [SerializeField] Collider _reach;

        MaterialPropertyBlock _block;
        Enemy _bearer;
        Vector3 _at;
        float _mends;
        float _since;

        public bool Burns { get; private set; }
        public bool IsFoe => false;

        /// <summary>Just put out, and who did it.</summary>
        public event Action<int> WentOut;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            PutAway();
        }

        /// <param name="mends">So much health does it give them each second.</param>
        public void Light(Enemy bearer, float mends)
        {
            _bearer = bearer;
            _mends = mends;
            _since = 0f;
            _at = bearer.transform.position + Vector3.up * Over;
            Burns = true;
            transform.position = _at;
            Draw();
        }

        public void PutAway()
        {
            Burns = false;
            _bearer = null;
            Draw();
        }

        public bool IsHitBy(in HitInfo hit) => Burns;

        public bool ReceiveHit(in HitInfo hit)
        {
            if (!Burns)
            {
                return false;
            }

            if (!hit.IsEcho && !hit.StruckByEcho)
            {
                PracticeCheer.Refuse(transform.position, hit, Violet);
                return false;
            }

            SoundPlayer.PlayCue(lib => lib.LightSnap, volume: 0.8f, worldPos: transform.position);
            ShardBurst.Spawn(ShardBurst.DefaultMaterial, transform.position, Vector3.up, Violet, Pale, 24, 6f, 0.14f);
            PracticeCheer.Show(transform.position, hit.AttackerIndex, 2.4f);
            PutAway();
            WentOut?.Invoke(hit.AttackerIndex);
            return false;
        }

        void LateUpdate()
        {
            if (!Burns)
            {
                return;
            }

            float dt = Time.deltaTime;
            _since += dt;
            if (_bearer != null && !_bearer.IsDead)
            {
                _at = _bearer.transform.position + Vector3.up * Over;
                _bearer.Health.Heal(_mends * dt);
            }

            Vector3 to = _at + Vector3.up * (Floats * Mathf.Sin(_since * 2.4f));
            transform.position = Vector3.Lerp(transform.position, to, 1f - Mathf.Exp(-Follows * dt));
            Draw();
        }

        void Draw()
        {
            _core.enabled = _halo.enabled = _reach.enabled = Burns;
            if (Burns)
            {
                float breath = 0.5f + 0.5f * Mathf.Sin(_since * 3.1f);
                Paint(_core, Pale, 1f);
                Paint(_halo, Violet, 0.26f + 0.14f * breath);
            }
        }

        void Paint(Renderer part, Color color, float alpha)
        {
            _block.SetColor(ColorId, color);
            _block.SetFloat(AlphaId, alpha);
            part.SetPropertyBlock(_block);
        }
    }
}
