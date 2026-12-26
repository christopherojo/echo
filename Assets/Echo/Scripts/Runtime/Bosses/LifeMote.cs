using System;
using Echo.Session;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// A drop of somebody's light on its way from one place to another, with two smaller ones behind it: what a lamp drinks, what it gives back,
    /// and where the Keeper's own light goes in the end.
    /// </summary>
    public sealed class LifeMote : MonoBehaviour
    {
        const float Behind = 0.09f;

        readonly MeshRenderer[] _drops = new MeshRenderer[3];
        MaterialPropertyBlock _block;
        Vector3 _from, _over;
        Func<Vector3> _to;
        Action _arrives;
        Color _light, _heart;
        float _time, _takes, _size;

        /// <param name="material">From <see cref="KeeperLight.Made"/>, round.</param>
        /// <param name="to">Asked every frame: who it flies to may walk.</param>
        /// <param name="high">How high its way arches (m).</param>
        /// <param name="waits">Begins after so long (s).</param>
        public static LifeMote Fly(Transform parent, Material material, Vector3 from, Func<Vector3> to, float takes, float size, Color light, Color heart, float high = 1.2f, float waits = 0f, Action arrives = null)
        {
            var mote = new GameObject("Life").AddComponent<LifeMote>();
            mote.transform.SetParent(parent, false);
            mote._block = new MaterialPropertyBlock();
            (mote._from, mote._to, mote._takes, mote._size, mote._light, mote._heart) = (from, to, Mathf.Max(0.05f, takes), size, light, heart);
            mote._over = Vector3.up * high + Quaternion.Euler(0f, UnityEngine.Random.value * 360f, 0f) * Vector3.forward * (high * 0.35f);
            mote._time = -waits;
            mote._arrives = arrives;
            for (int i = 0; i < mote._drops.Length; i++)
            {
                mote._drops[i] = KeeperLight.Halo(mote.transform, "Drop", material);
                mote._drops[i].enabled = false;
            }

            return mote;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                return;
            }

            _time += Time.deltaTime;
            Vector3 to = _to();
            for (int i = 0; i < _drops.Length; i++)
            {
                float t = _time / _takes - i * Behind, eased = Mathf.SmoothStep(0f, 1f, t);
                bool flies = t > 0f && t < 1f;
                KeeperLight.FaceCamera(_drops[i].transform, Vector3.Lerp(_from, to, eased) + _over * (4f * eased * (1f - eased) * 0.5f), _size * (1f - 0.28f * i));
                KeeperLight.Shine(_drops[i], _block, _light, _heart, flies ? 1.5f - 0.4f * i : 0f);
            }

            if (_arrives != null && _time >= _takes)
            {
                Action arrives = _arrives;
                _arrives = null;
                arrives();
            }

            if (_time >= _takes * (1f + Behind * _drops.Length))
            {
                Destroy(gameObject);
            }
        }
    }
}
