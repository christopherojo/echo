using Echo.Combat;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>One bramble of the Belfry Stag's in the scene. Swords meet those of a hedge or a ring: a heavy blow cuts through, any other makes them shiver.</summary>
    public sealed class StagBriar : MonoBehaviour, IHittable
    {
        StagBriars _owner;
        MeshFilter _mesh;
        CapsuleCollider _touchable;
        float _shiver;

        /// <summary>Not a foe: it earns no echo charge, and no echo goes after it.</summary>
        public bool IsFoe => false;

        internal static StagBriar Make(StagBriars owner, Transform parent, Material material)
        {
            var bramble = new GameObject("Bramble").AddComponent<StagBriar>();
            bramble.transform.SetParent(parent, false);
            bramble._owner = owner;
            bramble._mesh = bramble.gameObject.AddComponent<MeshFilter>();
            bramble.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            bramble._touchable = bramble.gameObject.AddComponent<CapsuleCollider>();
            bramble._touchable.isTrigger = true;
            bramble._touchable.enabled = false;
            return bramble;
        }

        public bool ReceiveHit(in HitInfo hit)
        {
            _shiver = 1f;
            _owner.Strike(this, hit);
            return false;
        }

        /// <summary>New ones come up here.</summary>
        internal void Begin(Mesh mesh, float radius, float tall)
        {
            _mesh.sharedMesh = mesh;
            _touchable.radius = radius;
            _touchable.height = tall;
            _touchable.center = Vector3.up * (tall * 0.5f);
            _shiver = 0f;
        }

        /// <param name="up">How much of them is out of the earth: 0 none, 1 all.</param>
        /// <param name="shakes">How hard they shake (degrees).</param>
        internal void Show(Vector3 at, float turn, float up, float shakes, bool canBeCut, float dt)
        {
            if (gameObject.activeSelf != up > 0.01f)
            {
                gameObject.SetActive(up > 0.01f);
            }

            _touchable.enabled = canBeCut;
            _shiver = Mathf.MoveTowards(_shiver, 0f, dt * 4f);
            shakes += 6f * _shiver;
            transform.SetPositionAndRotation(at, Quaternion.Euler(shakes * Mathf.Sin(Time.time * 53f + turn), turn, shakes * Mathf.Sin(Time.time * 41f + turn)));

            // They push up out of the earth thin and spread as they come.
            float wide = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(up));
            transform.localScale = new Vector3(wide, Mathf.Max(0.02f, up), wide);
        }
    }
}
