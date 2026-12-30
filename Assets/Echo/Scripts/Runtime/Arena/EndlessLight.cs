using System.Collections.Generic;
using Echo.World;
using UnityEngine;

namespace Echo.Arena
{
    /// <summary>
    /// The time of the day over the endless arena. The scene's own light is the morning; evening, night with its lamps and the first
    /// light follow (<see cref="EndlessConfig.Looks"/>), so that one sees how long they have held out.
    /// </summary>
    [DefaultExecutionOrder(550)] // After LocalLampRig, which lays the lamps' light on the ground.
    public sealed class EndlessLight : MonoBehaviour
    {
        static readonly int GloomId = Shader.PropertyToID("_EchoGloom");

        /// <summary>From this much dark on the lamps burn.</summary>
        const float LampsFrom = 0.33f;

        [SerializeField] EndlessConfig _config;
        [SerializeField] Light _sun;
        [SerializeField] Camera _camera;
        [SerializeField] WarmLight[] _lamps = new WarmLight[0];

        EndlessConfig.Look _own, _from, _to, _now;
        float _gone;

        /// <summary>0 the scene's own light, then the looks of the config in their order.</summary>
        public int Hour { get; private set; }
        public bool LampsBurn => _now.Dark >= LampsFrom;
        public float Dark => _now.Dark;

        void Awake()
        {
            _own = new EndlessConfig.Look
            {
                Haze = RenderSettings.fogColor, Sky = RenderSettings.ambientSkyColor, Equator = RenderSettings.ambientEquatorColor, Ground = RenderSettings.ambientGroundColor,
                Sun = _sun != null ? _sun.color : Color.white, SunStrength = _sun != null ? _sun.intensity : 1f,
                SunFrom = _sun != null ? (Vector2)_sun.transform.eulerAngles : new Vector2(45f, 45f),
            };
            _from = _to = _now = _own;
            _gone = _config.LightTime;
        }

        void OnDisable() => Shader.SetGlobalVector(GloomId, Vector4.zero);

        /// <summary>What time it is in a wave: another one after every few, round and round.</summary>
        public static int HourOf(int wave, int every, int looks) => Mathf.Max(0, wave - 1) / Mathf.Max(1, every) % (looks + 1);

        public void Show(int wave, bool atOnce = false)
        {
            int hour = HourOf(wave, _config.LightEvery, _config.Looks.Length);
            if (hour != Hour)
            {
                Hour = hour;
                _from = _now;
                _to = hour == 0 ? _own : _config.Looks[hour - 1];
                _gone = 0f;
            }

            if (atOnce)
            {
                _gone = _config.LightTime;
            }
        }

        void LateUpdate()
        {
            _gone = Mathf.Min(_config.LightTime, _gone + Time.deltaTime);
            float t = Mathf.SmoothStep(0f, 1f, _gone / _config.LightTime);
            _now = new EndlessConfig.Look
            {
                Haze = Color.Lerp(_from.Haze, _to.Haze, t), Sky = Color.Lerp(_from.Sky, _to.Sky, t), Equator = Color.Lerp(_from.Equator, _to.Equator, t), Ground = Color.Lerp(_from.Ground, _to.Ground, t),
                Sun = Color.Lerp(_from.Sun, _to.Sun, t), SunStrength = Mathf.Lerp(_from.SunStrength, _to.SunStrength, t),
                SunFrom = new Vector2(Mathf.LerpAngle(_from.SunFrom.x, _to.SunFrom.x, t), Mathf.LerpAngle(_from.SunFrom.y, _to.SunFrom.y, t)),
                Dark = Mathf.Lerp(_from.Dark, _to.Dark, t),
            };
            RenderSettings.fogColor = _now.Haze;
            RenderSettings.ambientSkyColor = _now.Sky;
            RenderSettings.ambientEquatorColor = _now.Equator;
            RenderSettings.ambientGroundColor = _now.Ground;
            if (_camera != null)
            {
                _camera.backgroundColor = _now.Haze;
            }

            if (_sun != null)
            {
                _sun.color = _now.Sun;
                _sun.intensity = _now.SunStrength;
                _sun.transform.rotation = Quaternion.Euler(_now.SunFrom.x, _now.SunFrom.y, 0f);
            }

            Color night = _config.Night.linear;
            Shader.SetGlobalVector(GloomId, new Vector4(night.r, night.g, night.b, _now.Dark));
            foreach (WarmLight lamp in _lamps)
            {
                if (LampsBurn && !lamp.Burns)
                {
                    lamp.Kindle();
                }
                else if (!LampsBurn && lamp.Burns)
                {
                    lamp.PutOut();
                }
            }
        }
    }
}
