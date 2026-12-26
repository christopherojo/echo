using Echo.Audio;
using System.Collections.Generic;
using Echo.CameraRig;
using Echo.Combat;
using Echo.Player;
using Echo.Session;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>A lump of molten metal in the air. It comes down where it was aimed, whoever stands there now, and leaves a burning pool.</summary>
    public sealed class SlagLump : MonoBehaviour
    {
        public static readonly Color Bright = new Color(1f, 0.72f, 0.3f);
        public static readonly Color Dull = new Color(0.72f, 0.26f, 0.12f);

        const float Size = 0.62f;

        /// <summary>It looks for the floor from this far above where it was aimed, and as far below (m).</summary>
        const float FloorAbove = 1.5f, FloorBelow = 5f;

        static Mesh _ball;

        IReadOnlyList<PlayerController> _players;
        RangedEnemyConfig _config;
        Material _molten;
        Material _debris;
        Vector3 _from;
        Vector3 _to;
        bool _floor;

        /// <summary>A floor that moves (the hoist), and where on it this comes down.</summary>
        Transform _moving;
        Vector3 _place;
        float _age;

        /// <summary>Where it will come down.</summary>
        public Vector3 Landing => _to;

        public static SlagLump Throw(Material molten, Material glow, Material debris, Vector3 from, Vector3 to, RangedEnemyConfig config, IReadOnlyList<PlayerController> players)
        {
            var root = new GameObject("Slag Lump");
            root.transform.position = from;
            root.AddComponent<MeshFilter>().sharedMesh = Ball();
            root.AddComponent<MeshRenderer>().sharedMaterial = glow;
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = glow;
            trail.time = 0.28f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, Size * 0.75f, 1f, 0f);
            trail.minVertexDistance = 0.1f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var lump = root.AddComponent<SlagLump>();
            lump._players = players;
            lump._config = config;
            lump._molten = molten;
            lump._debris = debris;
            lump._from = from;
            lump._to = to;
            foreach (RaycastHit hit in Physics.RaycastAll(to + Vector3.up * FloorAbove, Vector3.down, FloorAbove + FloorBelow, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                // The highest floor, not the head of whoever stands there.
                if (!(hit.collider is CharacterController) && (!lump._floor || hit.point.y > lump._to.y))
                {
                    lump._to = hit.point;
                    lump._floor = true;
                    lump._moving = hit.collider.gameObject.isStatic ? null : hit.collider.transform;
                }
            }

            if (lump._moving != null)
            {
                lump._place = lump._moving.InverseTransformPoint(lump._to);
            }

            return lump;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            if (_moving != null)
            {
                _to = _moving.TransformPoint(_place);
            }

            _age += Time.deltaTime;
            float t = _age / _config.LobTime;
            if (t >= 1f)
            {
                Land();
                return;
            }

            transform.position = Vector3.Lerp(_from, _to, t) + Vector3.up * (4f * _config.LobHeight * t * (1f - t));
            float swell = 1f + 0.12f * Mathf.Sin(_age * 26f);
            transform.localScale = new Vector3(Size / swell, Size * swell, Size / swell);
        }

        void Land()
        {
            foreach (PlayerController player in _players)
            {
                if (player == null || player.IsDead)
                {
                    continue;
                }

                Vector3 off = player.transform.position - _to;
                float above = off.y;
                off.y = 0f;
                if (off.magnitude <= _config.LobRadius && Mathf.Abs(above) < 1.6f)
                {
                    player.ReceiveHit(new IncomingHit(_config.LaserDamage, off.sqrMagnitude > 0.01f ? off.normalized : Vector3.back, _config.PlayerKnockbackSpeed));
                }
            }

            if (_floor)
            {
                MoltenPool.Spawn(_molten, _to, _config.PoolRadius, _config.PoolTime, _config.PoolDamage, _players);
            }

            SoundPlayer.PlayCue(lib => lib.SlagLand, volume: 0.9f, pitchJitter: 0.05f, cooldown: 0.05f, worldPos: _to);
            ShardBurst.Spawn(_debris, _to + Vector3.up * 0.2f, Vector3.up, Bright, Dull, 16, 6f, 0.16f);
            CameraShake.Add(0.15f);
            Destroy(gameObject);
        }

        static Mesh Ball()
        {
            if (_ball == null)
            {
                GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _ball = shape.GetComponent<MeshFilter>().sharedMesh;
                Destroy(shape);
            }

            return _ball;
        }
    }
}
