using UnityEngine;

namespace Echo.Valley
{
    /// <summary>The mill's wheel: the race drives it too fast to ride, the brake slows it, and it lets go by and by.</summary>
    public sealed class WheelWork
    {
        readonly ValleyConfig _config;

        public WheelWork(ValleyConfig config)
        {
            _config = config;
            Speed = config.FreeSpin;
        }

        /// <summary>Degrees per second.</summary>
        public float Speed { get; private set; }

        /// <summary>Degrees, 0 to 360.</summary>
        public float Angle { get; private set; }

        public bool Throws => Speed > _config.ThrowSpin;

        public void Tick(float dt, bool held, bool atRest)
        {
            float wanted = atRest ? _config.RestSpin : held ? _config.HeldSpin : _config.FreeSpin;
            Speed = Mathf.MoveTowards(Speed, wanted, (wanted < Speed ? _config.BrakeGrip : _config.WaterPush) * dt);
            Angle = Mathf.Repeat(Angle + Speed * dt, 360f);
        }

        /// <summary>
        /// Whether the brake is on: somebody holds it, or there is nobody left up there who could. Then driftwood jams the wheel just as
        /// well, so that nobody is ever stuck below.
        /// </summary>
        public static bool Brake(bool held, int above, int below) => held || (above == 0 && below > 0);
    }
}
