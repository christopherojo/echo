using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Feeds up to 24 nearest <see cref="SmallLight"/> pools into <c>Echo/Toon</c> in daytime scenes that do not use
    /// <see cref="Dusk"/> (such as Awakening's network seals and Forgotten Village's cottage hearth).
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class LocalLampRig : MonoBehaviour
    {
        const int MaxLamps = 24;
        static readonly int GloomId = Shader.PropertyToID("_EchoGloom");
        static readonly int CountId = Shader.PropertyToID("_EchoLampCount");
        static readonly int LampsId = Shader.PropertyToID("_EchoLamps");
        static readonly int LightId = Shader.PropertyToID("_EchoLampLight");

        readonly Vector4[] _places = new Vector4[MaxLamps];
        readonly Vector4[] _lights = new Vector4[MaxLamps];
        readonly List<(float Far, Vector4 Place, Color Light)> _near = new List<(float, Vector4, Color)>();

        void OnEnable()
        {
            Shader.SetGlobalVector(GloomId, Vector4.zero);
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat(CountId, 0f);
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            Vector3 focus = cam != null ? cam.transform.position + cam.transform.forward * 18f : Vector3.zero;
            _near.Clear();
            IReadOnlyList<SmallLight> all = SmallLight.Everywhere;
            for (int i = 0; i < all.Count; i++)
            {
                SmallLight lamp = all[i];
                if (lamp == null || lamp.Glow <= 0.01f || lamp.Reach <= 0.01f)
                {
                    continue;
                }

                Vector3 p = lamp.transform.position;
                _near.Add(((p - focus).sqrMagnitude, new Vector4(p.x, p.y, p.z, lamp.Reach), lamp.Color * lamp.Glow));
            }

            _near.Sort((a, b) => a.Far.CompareTo(b.Far));
            int count = Mathf.Min(MaxLamps, _near.Count);
            for (int i = 0; i < count; i++)
            {
                _places[i] = _near[i].Place;
                _lights[i] = _near[i].Light;
            }

            Shader.SetGlobalFloat(CountId, count);
            if (count > 0)
            {
                Shader.SetGlobalVectorArray(LampsId, _places);
                Shader.SetGlobalVectorArray(LightId, _lights);
            }
        }
    }
}
