using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// What can be struck of a boss's echo: a sword goes through it, but an echo of a player meets it (N427). Made by <see cref="BossMemory"/>.
    /// </summary>
    public sealed class MemoryBody : MonoBehaviour, IHittable
    {
        Action _struck;
        CapsuleCollider _shape;

        public static MemoryBody On(Transform root, float radius, float height, Action struck)
        {
            var body = new GameObject("Struck Here").AddComponent<MemoryBody>();
            body.transform.SetParent(root, false);
            body._struck = struck;
            body._shape = body.gameObject.AddComponent<CapsuleCollider>();
            body._shape.isTrigger = true;
            body._shape.radius = radius;
            body._shape.height = Mathf.Max(height, radius * 2f);
            body._shape.center = Vector3.up * (body._shape.height * 0.5f);
            body._shape.enabled = false;
            return body;
        }

        /// <summary>Only what can be seen can be struck.</summary>
        public bool IsThere
        {
            get => _shape.enabled;
            set => _shape.enabled = value;
        }

        public bool IsHitBy(in HitInfo hit) => hit.IsEcho;

        public bool ReceiveHit(in HitInfo hit)
        {
            _struck();
            return true;
        }
    }
}
