using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What a player's echo can strike of the Mirror Ray while its relays are shut, also high over the water: swords go through this and
    /// ring on the shell, but an echo goes for it and leaves its splinters (N427).
    /// </summary>
    public sealed class RayMark : MonoBehaviour, IHittable
    {
        // As long and as thick as its body; its wings are not worth going for (m).
        const float Radius = 1.3f, Length = 7f, Middle = 1f, Ahead = 0.4f;

        /// <summary>What an echo's blow does.</summary>
        public delegate void Blow(in HitInfo hit);

        Blow _struck;
        CapsuleCollider _shape;

        public static RayMark On(Transform body, Blow struck)
        {
            var mark = new GameObject("Echoes Strike Here").AddComponent<RayMark>();
            mark.transform.SetParent(body, false);
            mark._struck = struck;
            mark._shape = mark.gameObject.AddComponent<CapsuleCollider>();
            mark._shape.isTrigger = true;
            mark._shape.direction = 2;
            mark._shape.radius = Radius;
            mark._shape.height = Length;
            mark._shape.center = new Vector3(0f, Middle, Ahead);
            mark._shape.enabled = false;
            return mark;
        }

        /// <summary>It can be struck now.</summary>
        public bool IsThere
        {
            get => _shape.enabled;
            set => _shape.enabled = value;
        }

        public bool IsHitBy(in HitInfo hit) => hit.IsEcho;

        public bool ReceiveHit(in HitInfo hit)
        {
            _struck(hit);
            return false;
        }
    }
}
