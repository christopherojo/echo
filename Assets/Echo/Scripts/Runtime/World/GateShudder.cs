using UnityEngine;

namespace Echo.World
{
    /// <summary>
    /// How a gate answers while it is not open yet: every bell makes it shake, and the more of them sound at once the harder it
    /// shakes and the further it gives, until it settles back. Plain logic; <see cref="TideLock"/> moves the gate by it.
    /// </summary>
    public sealed class GateShudder
    {
        const float Rate = 17f;
        readonly float _shake;
        readonly float _give;
        readonly float _time;
        float _strength;
        float _given;
        float _age;

        /// <param name="shake">To either side at the most (m).</param>
        /// <param name="give">How far it sinks when nearly everything sounds (m).</param>
        /// <param name="time">How long a shake takes to die away (s).</param>
        public GateShudder(float shake, float give, float time)
        {
            _shake = shake;
            _give = give;
            _time = Mathf.Max(0.05f, time);
        }

        /// <summary>How hard it shakes now (0 to 1).</summary>
        public float Strength => _strength;

        /// <summary>From where it stands.</summary>
        public Vector3 Offset => new Vector3(
            _shake * _strength * Mathf.Sin(_age * Rate * Mathf.PI * 2f), -_give * _given, _shake * 0.4f * _strength * Mathf.Sin(_age * Rate * 1.37f * Mathf.PI * 2f));

        /// <summary>A bell was struck.</summary>
        /// <param name="share">How much of what it takes sounds now (0 to 1).</param>
        public void Knock(float share)
        {
            _strength = Mathf.Max(_strength, Mathf.Clamp01(share));
        }

        /// <param name="share">How much of what it takes still sounds (0 to 1): it stays down that far.</param>
        public void Tick(float deltaTime, float share)
        {
            _age += deltaTime;
            _strength = Mathf.MoveTowards(_strength, 0f, deltaTime / _time);
            _given = Mathf.MoveTowards(_given, share * share, deltaTime * (share * share > _given ? 9f : 3f));
        }
    }
}
