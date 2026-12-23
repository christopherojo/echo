using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One of the Kiln Pangolin's blades in the scene. While it stands in the floor swords can break it.</summary>
    public sealed class PangolinBlade : MonoBehaviour, IHittable
    {
        [SerializeField] Collider _touchable;

        /// <summary>How high it leaves the pangolin's back, how high it flies home, and how deep it stands in the floor (m).</summary>
        const float From = 2.8f, Home = 0.9f, Sunk = 0.62f;

        /// <summary>How steeply it stands (degrees).</summary>
        const float Leans = 66f;

        KilnPangolin _owner;
        float _shiver;

        /// <summary>Not a foe: it earns no echo charge.</summary>
        public bool IsFoe => false;

        internal void Belong(KilnPangolin owner) => _owner = owner;

        /// <summary>It was struck and holds.</summary>
        internal void Shiver() => _shiver = 1f;

        public bool ReceiveHit(in HitInfo hit)
        {
            _owner.StrikeBlade(this, hit);
            return false;
        }

        /// <param name="share">How much of its flight out is behind it.</param>
        internal void Show(BladeState state, Vector3 at, Vector2 way, float share, float time, float dt)
        {
            if (gameObject.activeSelf != (state != BladeState.Gone))
            {
                gameObject.SetActive(state != BladeState.Gone);
            }

            if (state == BladeState.Gone)
            {
                return;
            }

            var ahead = new Vector3(way.x, 0f, way.y);
            bool stands = state == BladeState.Stands || state == BladeState.Rattles;
            _touchable.enabled = stands;
            _shiver = Mathf.MoveTowards(_shiver, 0f, dt * 4f);
            if (state == BladeState.Flies)
            {
                float down = Mathf.Lerp(8f, Leans, share * share);
                transform.SetPositionAndRotation(at + Vector3.up * Mathf.Lerp(From, Sunk, share * share), Quaternion.LookRotation(ahead) * Quaternion.Euler(down, 0f, 0f));
            }
            else if (stands)
            {
                float shake = state == BladeState.Rattles ? 9f : 7f * _shiver;
                transform.SetPositionAndRotation(at + Vector3.up * (Sunk + (state == BladeState.Rattles ? 0.3f * time : 0f)),
                    Quaternion.LookRotation(ahead) * Quaternion.Euler(Leans + shake * Mathf.Sin(Time.time * 61f), 0f, shake * Mathf.Sin(Time.time * 47f)));
            }
            else
            {
                transform.SetPositionAndRotation(at + Vector3.up * Home, Quaternion.LookRotation(ahead) * Quaternion.Euler(0f, 0f, Time.time * 900f % 360f));
            }
        }
    }
}
