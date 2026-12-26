using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// There are no golden hares any more (docs/design/things-to-find.md). This only takes away those that a scene built before
    /// still holds; once all scenes are built anew it and its prefab can go.
    /// </summary>
    public sealed class GoldenHare : MonoBehaviour
    {
        void Awake()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
