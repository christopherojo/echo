using UnityEngine;

namespace Echo.World
{
    public enum TidePhase
    {
        /// <summary>Dry: cross now.</summary>
        Dry,

        /// <summary>It swells out in the sea and rolls in, faster and higher, until it is at the channel. Harmless.</summary>
        Rising,

        /// <summary>Crossing the channel: the only time it hits.</summary>
        Sweeping,

        /// <summary>It rolls on out of the channel and sinks back into the sea.</summary>
        Falling,
    }

    /// <summary>One wave that sweeps a channel over and over, engine-free. A new one only rises while it is <see cref="Wanted"/>.</summary>
    public sealed class TideCycle
    {
        // How fast it goes when it first shows, and how much of its speed it loses while it sinks (shares of its speed across).
        const float FirstSpeed = 0.45f, SpeedLost = 0.5f;

        readonly DryTideConfig _config;
        readonly Rect _channel;
        readonly float _fromX;
        readonly float _toX;
        readonly float _floor;

        /// <param name="channel">Where it can hit (x, z).</param>
        /// <param name="fromX">Where the crest comes in and where it goes out; both beyond the channel's sides.</param>
        /// <param name="floor">Height of the channel's floor.</param>
        public TideCycle(DryTideConfig config, Rect channel, float fromX, float toX, float floor)
        {
            _config = config;
            _channel = channel;
            _fromX = fromX;
            _toX = toX;
            _floor = floor;
        }

        /// <summary>Somebody is near. A wave already on its way still finishes.</summary>
        public bool Wanted { get; private set; }
        public TidePhase Phase { get; private set; }

        /// <summary>Seconds into the current phase.</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Waves that have crossed.</summary>
        public int Sweeps { get; private set; }

        /// <summary>This wave is only a demonstration.</summary>
        public bool Harmless => Sweeps < _config.HarmlessSweeps;

        /// <summary>One movement from the sea on this side to the sea on that side: it never stands still, and its speed never jumps.</summary>
        public float CrestX
        {
            get
            {
                float speed = (_toX - _fromX) / _config.SweepTime;
                switch (Phase)
                {
                    case TidePhase.Sweeping:
                        return Mathf.Lerp(_fromX, _toX, PhaseTime / _config.SweepTime);
                    case TidePhase.Falling:
                        float gone = Mathf.Clamp01(PhaseTime / _config.FallTime);
                        return _toX + speed * _config.FallTime * (gone - 0.5f * SpeedLost * gone * gone);
                    default:
                        float come = Phase == TidePhase.Rising ? Mathf.Clamp01(PhaseTime / _config.WarningTime) : 0f;
                        return _fromX - speed * _config.WarningTime * (FirstSpeed * (1f - come) + (1f - FirstSpeed) * 0.5f * (1f - come * come));
                }
            }
        }

        /// <summary>How far the wave stands up: 0 gone, 1 full.</summary>
        public float Height => Phase == TidePhase.Rising ? Mathf.Clamp01(PhaseTime / _config.WarningTime)
            : Phase == TidePhase.Sweeping ? 1f
            : Phase == TidePhase.Falling ? 1f - Mathf.Clamp01(PhaseTime / _config.FallTime) : 0f;

        /// <param name="wanted">Whether anybody is near. The first wave rises as soon as somebody is.</param>
        public void Tick(float deltaTime, bool wanted)
        {
            Wanted = wanted;
            PhaseTime += deltaTime;
            switch (Phase)
            {
                case TidePhase.Dry when wanted && (Sweeps == 0 || PhaseTime >= _config.DryTime):
                    Enter(TidePhase.Rising);
                    break;
                case TidePhase.Rising when PhaseTime >= _config.WarningTime:
                    Enter(TidePhase.Sweeping, PhaseTime - _config.WarningTime);
                    break;
                case TidePhase.Sweeping when PhaseTime >= _config.SweepTime:
                    Enter(TidePhase.Falling, PhaseTime - _config.SweepTime);
                    break;
                case TidePhase.Falling when PhaseTime >= _config.FallTime:
                    Sweeps++;
                    Enter(TidePhase.Dry);
                    break;
            }
        }

        /// <summary>Whether it catches a player (feet here, this wide) at this moment. The ledges beyond the channel are always safe.</summary>
        public bool Catches(Vector3 feet, float radius)
        {
            return Phase == TidePhase.Sweeping && !Harmless
                && feet.z > _channel.yMin && feet.z < _channel.yMax && feet.x > _channel.xMin - radius && feet.x < _channel.xMax + radius
                && Mathf.Abs(feet.x - CrestX) <= _config.CrestHalfWidth + radius
                && feet.y - _floor < _config.CrestHeight;
        }

        /// <param name="already">What is over of the time of the phase before, so that the wave doesn't halt for a frame.</param>
        void Enter(TidePhase phase, float already = 0f)
        {
            Phase = phase;
            PhaseTime = already;
        }
    }
}
