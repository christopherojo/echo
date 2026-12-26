using System;
using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>What a blade meets of the great lantern while it sticks in the floor.</summary>
    public sealed class KeeperStuckLantern : MonoBehaviour, IHittable
    {
        SphereCollider _reach;
        Func<HitInfo, bool> _struck;

        public static KeeperStuckLantern Create(Transform parent, int layer, Func<HitInfo, bool> struck)
        {
            var made = new GameObject("Stuck Lantern") { layer = layer };
            made.transform.SetParent(parent, false);
            var lantern = made.AddComponent<KeeperStuckLantern>();
            lantern._struck = struck;
            lantern._reach = made.AddComponent<SphereCollider>();
            lantern._reach.isTrigger = true;
            lantern._reach.radius = 1.3f;
            lantern._reach.enabled = false;
            return lantern;
        }

        public bool ReceiveHit(in HitInfo hit) => _struck(hit);

        public void Present(Vector3 at, bool sticks)
        {
            transform.position = at + Vector3.up * 0.3f;
            _reach.enabled = sticks;
        }
    }
}
