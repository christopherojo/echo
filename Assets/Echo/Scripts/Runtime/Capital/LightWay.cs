using System.Collections.Generic;
using Echo.Bosses;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>Lights that run along a way, one after the other: they go where one should go, or show what hangs on what. No arrows, no words.</summary>
    public sealed class LightWay : MonoBehaviour
    {
        readonly List<Vector3> _path = new List<Vector3>();
        readonly List<float> _along = new List<float>();
        readonly List<MeshRenderer> _drops = new List<MeshRenderer>();
        MaterialPropertyBlock _block;
        Material _round, _ribbon;
        LineRenderer _line;
        Color _light = KeeperLight.Warm, _heart = KeeperLight.WarmPale;
        float _every, _speed, _size, _ran;

        /// <summary>How brightly it should shine (0 to 1). It gets there by itself.</summary>
        public float Wanted { get; set; }

        /// <summary>How brightly it shines now.</summary>
        public float Shown { get; private set; }

        public float Length => _along.Count > 0 ? _along[_along.Count - 1] : 0f;

        /// <summary>Where it ends.</summary>
        public Vector3 End => _path.Count > 0 ? _path[_path.Count - 1] : transform.position;

        /// <param name="light">Echo/KeeperLight.</param>
        /// <param name="every">So far from one light to the next (m).</param>
        /// <param name="speed">How fast they run (m/s).</param>
        /// <param name="size">How large one is (m).</param>
        public static LightWay Create(Transform parent, string name, Material light, float every, float speed, float size)
        {
            var way = new GameObject(name).AddComponent<LightWay>();
            way.transform.SetParent(parent, false);
            (way._every, way._speed, way._size) = (every, speed, size);
            way._block = new MaterialPropertyBlock();
            way._round = KeeperLight.Made(light, 1, 0.42f, 0f, 0.25f);
            way._ribbon = KeeperLight.Made(light, 0, 0.3f, 0.6f, 0.15f, 0.03f);
            way._line = KeeperLight.Line(way.transform, "Thread", way._ribbon, size * 0.42f);
            return way;
        }

        void OnDestroy()
        {
            Destroy(_round);
            Destroy(_ribbon);
        }

        public void Colour(Color light, Color heart) => (_light, _heart) = (light, heart);

        /// <summary>The way itself, from where they come to where they go. May change every frame.</summary>
        public void Lead(IReadOnlyList<Vector3> path)
        {
            _path.Clear();
            _along.Clear();
            float along = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                along += i > 0 ? Vector3.Distance(path[i - 1], path[i]) : 0f;
                _path.Add(path[i]);
                _along.Add(along);
            }

            _line.positionCount = _path.Count;
            for (int i = 0; i < _path.Count; i++)
            {
                _line.SetPosition(i, _path[i]);
            }
        }

        /// <summary>The place so far along it (m).</summary>
        public Vector3 At(float along)
        {
            for (int i = 1; i < _path.Count; i++)
            {
                if (along <= _along[i])
                {
                    return Vector3.Lerp(_path[i - 1], _path[i], Mathf.InverseLerp(_along[i - 1], _along[i], along));
                }
            }

            return End;
        }

        void LateUpdate()
        {
            Shown = Mathf.MoveTowards(Shown, Wanted, Time.deltaTime * 1.4f);
            float length = Length;
            int count = Shown > 0f && length > 0.1f ? Mathf.Max(1, Mathf.CeilToInt(length / _every)) : 0;
            while (_drops.Count < count)
            {
                _drops.Add(KeeperLight.Halo(transform, "Light", _round));
            }

            _ran = Mathf.Repeat(_ran + Time.deltaTime * _speed, _every);
            for (int i = 0; i < _drops.Count; i++)
            {
                float along = i * _every + _ran;
                bool there = i < count && along < length;
                if (there)
                {
                    // They rise where they begin and sink where they end.
                    float ends = Mathf.Clamp01(Mathf.Min(along, length - along) / Mathf.Min(1.5f, length * 0.25f));
                    KeeperLight.FaceCamera(_drops[i].transform, At(along), _size * (0.7f + 0.3f * ends));
                    KeeperLight.Shine(_drops[i], _block, _light, _heart, 1.9f * Shown * ends);
                }
                else
                {
                    _drops[i].enabled = false;
                }
            }

            KeeperLight.Shine(_line, _block, _light, _heart, count > 0 ? 0.42f * Shown : 0f);
        }
    }
}
