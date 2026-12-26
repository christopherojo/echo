using System.Collections.Generic;
using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// Lays the friend's own lights on the ground in stages where nothing else does so by day (<see cref="LocalLampRig"/> would light
    /// every small light there is). While a cave is dark, its own lamps are left alone.
    /// </summary>
    [DefaultExecutionOrder(600)]
    public sealed class FriendLights : MonoBehaviour
    {
        const int MostLamps = 24;
        const float Seen = 55f;

        static readonly int GloomId = Shader.PropertyToID("_EchoGloom"), CountId = Shader.PropertyToID("_EchoLampCount"),
            LampsId = Shader.PropertyToID("_EchoLamps"), LightId = Shader.PropertyToID("_EchoLampLight");

        readonly Vector4[] _places = new Vector4[MostLamps], _lights = new Vector4[MostLamps];
        bool _on;

        void OnDisable()
        {
            if (_on)
            {
                Shader.SetGlobalFloat(CountId, 0f);
                _on = false;
            }
        }

        void LateUpdate()
        {
            Camera camera = Camera.main;
            if (camera == null || Shader.GetGlobalVector(GloomId).w > 0f)
            {
                _on = false;
                return;
            }

            int count = 0;
            Vector3 eye = camera.transform.position;
            IReadOnlyList<SmallLight> all = SmallLight.Everywhere;
            for (int i = 0; i < all.Count && count < MostLamps; i++)
            {
                SmallLight lamp = all[i];
                Vector3 at = lamp.transform.position;
                if (lamp.Glow <= 0.01f || (at - eye).sqrMagnitude > Seen * Seen || !lamp.transform.IsChildOf(transform))
                {
                    continue;
                }

                _places[count] = new Vector4(at.x, at.y, at.z, lamp.Reach);
                _lights[count] = lamp.Color * lamp.Glow;
                count++;
            }

            if (count == 0 && !_on)
            {
                return;
            }

            _on = count > 0;
            Shader.SetGlobalFloat(CountId, count);
            Shader.SetGlobalVectorArray(LampsId, _places);
            Shader.SetGlobalVectorArray(LightId, _lights);
        }
    }
}
