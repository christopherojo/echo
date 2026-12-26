using System;
using Echo.Session;
using UnityEngine;

namespace Echo.World
{
    /// <summary>A line of lamps on a pipe or a chain, from what drives something to what it drives (<see cref="LampWave"/>).</summary>
    public sealed class LampRun : MonoBehaviour
    {
        static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        static readonly Color Out = new Color(0.1f, 0.08f, 0.12f, 0.9f);

        [Tooltip("From the source to the end.")]
        [SerializeField] Renderer[] _lamps = new Renderer[0];

        [SerializeField, ColorUsage(false, true)] Color _color = new Color(2f, 1.3f, 0.5f);

        [Tooltip("Lamps a second.")]
        [SerializeField, Min(0.1f)] float _speed = 11f;

        MaterialPropertyBlock _block;
        bool _arrived;

        public LampWave Wave { get; private set; }

        /// <summary>The light has reached the end. Raised once.</summary>
        public event Action Arrived;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            Wave = new LampWave(_lamps.Length, _speed);
            Show();
        }

        /// <summary>All of it burns, as if it always had.</summary>
        public void LightUp()
        {
            Wave.Finish();
            _arrived = true;
            Show();
        }

        void Update()
        {
            if (GamePause.IsPaused || !Wave.Runs && !Wave.IsCalling)
            {
                return;
            }

            Wave.Tick(Time.deltaTime);
            Show();
            if (Wave.HasArrived && !_arrived)
            {
                _arrived = true;
                Arrived?.Invoke();
            }
        }

        void Show()
        {
            for (int i = 0; i < _lamps.Length; i++)
            {
                float glow = Wave.Glow(i);
                Color color = Color.Lerp(Out, _color, glow);
                color.a = Out.a;
                _block.SetColor(FlashColorId, color);
                _lamps[i].SetPropertyBlock(_block);
            }
        }
    }
}
