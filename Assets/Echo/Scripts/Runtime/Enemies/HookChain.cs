using System.Collections.Generic;
using UnityEngine;

namespace Echo.Enemies
{
    /// <summary>What is seen of a thrown hook: the hook itself, turning as it flies, and link after link of chain back to the hand.</summary>
    public sealed class HookChain
    {
        const float LinkEvery = 0.125f, Spin = 900f, Home = 0.25f;

        readonly Transform _held;
        readonly Transform _holder;
        readonly Transform _flying;
        readonly Renderer[] _heldRenderers;
        readonly List<Transform> _links = new List<Transform>();
        readonly Mesh _link;
        readonly Material _material;
        Quaternion _loosed;
        float _turned;
        bool _outward;

        public HookChain(Transform owner, Transform held, Mesh link, Material material)
        {
            _held = held;
            _link = link;
            _material = material;
            _heldRenderers = held.GetComponentsInChildren<Renderer>();
            _holder = new GameObject("Chain").transform;
            _holder.SetParent(owner, false);
            _flying = Object.Instantiate(held.gameObject, _holder).transform;
            _flying.name = "Thrown Hook";
            _holder.gameObject.SetActive(false);
        }

        public bool IsOut { get; private set; }
        public Vector3 Tip { get; private set; }

        /// <summary>It is on its way out, and has come this far.</summary>
        public void Fly(Vector3 tip)
        {
            if (!IsOut)
            {
                IsOut = true;
                _turned = 0f;
                _loosed = _held.rotation;
                Vector3 size = _held.lossyScale, around = _holder.lossyScale;
                _flying.localScale = new Vector3(size.x / around.x, size.y / around.y, size.z / around.z);
                _holder.gameObject.SetActive(true);
                Hold(false);
            }

            _outward = true;
            Tip = tip;
        }

        /// <summary>It comes back to the hand at that speed (m/s), low over the ground.</summary>
        public void Haul(float speed, float dt)
        {
            if (!IsOut)
            {
                return;
            }

            _outward = false;
            Tip = Vector3.MoveTowards(Tip, _held.position, speed * dt);
            if ((Tip - _held.position).sqrMagnitude < Home * Home)
            {
                IsOut = false;
                _holder.gameObject.SetActive(false);
                Hold(true);
            }
        }

        void Hold(bool held)
        {
            foreach (Renderer part in _heldRenderers)
            {
                part.enabled = held;
            }
        }

        public void Show()
        {
            if (!IsOut)
            {
                return;
            }

            if (_outward)
            {
                _turned += Spin * Time.deltaTime;
            }

            _flying.SetPositionAndRotation(Tip, Quaternion.AngleAxis(_turned, Vector3.up) * _loosed);

            // Going out the chain whips in a wave; coming back it hangs.
            Vector3 from = _held.position, way = Tip - from;
            float length = way.magnitude;
            int count = Mathf.Max(1, Mathf.CeilToInt(length / LinkEvery));
            Vector3 aside = Vector3.Cross(Vector3.up, way).normalized;
            Vector3 before = from;
            for (int i = 0; i < Mathf.Max(count, _links.Count); i++)
            {
                if (i >= _links.Count)
                {
                    var made = new GameObject("Link");
                    made.transform.SetParent(_holder, false);
                    made.AddComponent<MeshFilter>().sharedMesh = _link;
                    made.AddComponent<MeshRenderer>().sharedMaterial = _material;
                    _links.Add(made.transform);
                }

                Transform link = _links[i];
                link.gameObject.SetActive(i < count);
                if (i >= count)
                {
                    continue;
                }

                float t = (i + 1f) / count, slack = Mathf.Sin(t * Mathf.PI);
                Vector3 at = from + way * t + (_outward
                    ? aside * (Mathf.Sin(t * 9f + length * 2f) * 0.13f * slack)
                    : Vector3.down * (0.32f * slack * Mathf.Min(1f, length * 0.3f)));
                Vector3 along = at - before;
                link.SetPositionAndRotation((at + before) * 0.5f, along.sqrMagnitude > 1e-6f
                    ? Quaternion.LookRotation(along) * Quaternion.Euler(0f, 0f, i % 2 * 90f) : Quaternion.identity);
                before = at;
            }
        }
    }
}
