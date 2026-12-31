using System.Collections.Generic;
using Echo.Audio;
using Echo.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echo.Combat
{
    /// <summary>
    /// Rare golden-jade crystal dropped by heavy/elite enemies and bosses. Pulls toward any living player with room in
    /// their Echo Flask stack and grants +1 storable charge.
    /// </summary>
    public sealed class FlaskPickup : MonoBehaviour
    {
        static readonly Color CrystalColor = new Color(1f, 0.86f, 0.42f, 1f);
        static Material _sharedMaterial;

        const float ScatterTime = 0.42f;
        const float MagnetRange = 10f;
        const float SeekSpeed = 12f;
        const float PickupRadius = 1.15f;
        const float MaxLifetime = 20f;

        IReadOnlyList<PlayerController> _players;
        float _groundY;
        Vector3 _velocity;
        float _age;
        bool _collected;
        bool _once;

        /// <param name="once">Nothing brings it back: a beaten boss, a gift. Then a new try keeps it for whoever took it (N393).</param>
        public static FlaskPickup Spawn(Vector3 origin, IReadOnlyList<PlayerController> players, bool once = false)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 scatter = new Vector3(Mathf.Cos(angle) * 2.1f, 4.4f, Mathf.Sin(angle) * 2.1f);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Echo Flask Pickup";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = origin + Vector3.up * 1.0f;
            go.transform.localScale = new Vector3(0.24f, 0.34f, 0.24f);
            go.transform.rotation = Quaternion.Euler(22f, 45f, 22f);

            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = CrystalMaterial();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var pickup = go.AddComponent<FlaskPickup>();
            pickup._players = players;
            pickup._once = once;
            pickup._groundY = origin.y + 0.6f;
            pickup._velocity = scatter;
            return pickup;
        }

        void Update()
        {
            if (_collected)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _age += dt;
            if (_age >= MaxLifetime)
            {
                Destroy(gameObject);
                return;
            }

            transform.Rotate(0f, 110f * dt, 0f, Space.World);

            if (_age < ScatterTime)
            {
                AdvanceScatter(dt);
                return;
            }

            PlayerController target = FindPlayerWithRoom();
            if (target == null)
            {
                AdvanceScatter(dt);
                float bob = Mathf.Sin(_age * 3.5f) * 0.1f;
                Vector3 p = transform.position;
                if (p.y <= _groundY + 0.2f)
                {
                    p.y = _groundY + 0.15f + bob;
                    transform.position = p;
                }

                return;
            }

            Vector3 goal = target.transform.position + Vector3.up * 1.05f;
            Vector3 toGoal = goal - transform.position;
            float dist = toGoal.magnitude;
            if (dist <= PickupRadius)
            {
                Collect(target);
                return;
            }

            float speed = SeekSpeed * (1f + (_age - ScatterTime) * 0.35f);
            transform.position += toGoal / dist * Mathf.Min(dist, speed * dt);
        }

        void AdvanceScatter(float dt)
        {
            _velocity.y -= 10.5f * dt;
            _velocity.x = Mathf.MoveTowards(_velocity.x, 0f, 3.0f * dt);
            _velocity.z = Mathf.MoveTowards(_velocity.z, 0f, 3.0f * dt);
            transform.position += _velocity * dt;
            if (transform.position.y < _groundY)
            {
                Vector3 p = transform.position;
                p.y = _groundY;
                transform.position = p;
                _velocity.y = Mathf.Abs(_velocity.y) > 0.7f ? Mathf.Abs(_velocity.y) * 0.35f : 0f;
            }
        }

        PlayerController FindPlayerWithRoom()
        {
            if (_players == null)
            {
                return null;
            }

            PlayerController best = null;
            float bestSq = MagnetRange * MagnetRange;
            for (int i = 0; i < _players.Count; i++)
            {
                PlayerController p = _players[i];
                if (p == null || p.IsDead || p.Flask == null || p.Flask.Charges >= p.Flask.MaxCharges)
                {
                    continue;
                }

                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d <= bestSq)
                {
                    bestSq = d;
                    best = p;
                }
            }

            return best;
        }

        void Collect(PlayerController receiver)
        {
            if (_collected)
            {
                return;
            }

            _collected = true;
            if (receiver.AddFlaskCharge(1))
            {
                if (_once)
                {
                    receiver.KeepFlask();
                }

                SoundPlayer.PlayCue(lib => lib.FlaskRefill, volume: 0.72f, pitchJitter: 0.025f, cooldown: 0.06f, worldPos: receiver.transform.position);
                FloatingText.Spawn(receiver.transform.position + Vector3.up * 2.55f, "+1", CrystalColor);
            }

            Destroy(gameObject);
        }

        static Material CrystalMaterial()
        {
            if (_sharedMaterial != null)
            {
                return _sharedMaterial;
            }

            Shader shader = Shader.Find("Echo/Glow") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _sharedMaterial = new Material(shader) { name = "EchoFlaskCrystalGlow" };
            if (_sharedMaterial.HasProperty("_BaseColor"))
            {
                _sharedMaterial.SetColor("_BaseColor", CrystalColor);
            }
            else
            {
                _sharedMaterial.color = CrystalColor;
            }

            if (_sharedMaterial.HasProperty("_Strength"))
            {
                _sharedMaterial.SetFloat("_Strength", 2.0f);
            }

            if (_sharedMaterial.HasProperty("_Alpha"))
            {
                _sharedMaterial.SetFloat("_Alpha", 0.96f);
            }

            return _sharedMaterial;
        }
    }
}
