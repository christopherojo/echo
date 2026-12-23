using UnityEngine;

namespace Echo.World
{
    public enum TidePhase
    {
        /// <summary>Dry: cross now.</summary>
        Dry,

        /// <summary>The wave stands up at the channel's edge. Harmless.</summary>
        Rising,

        /// <summary>Crossing the channel: the only time it hits.</summary>
        Sweeping,
        Falling,
    }

    /// <summary>One wave that sweeps a channel over and over, engine-free. A new one only rises while it is <see cref="Wanted"/>.</summary>
    public sealed class TideCycle
    {
        readonly DryTideConfig _config;
        readonly Rect _channel;
        readonly float _fromX;
        readonly float _toX;
        readonly float _floor;

        /// <param name="channel">Where it can hit (x, z).</param>
        /// <param name="fromX">Where the crest rises and where it falls again; both beyond the channel's sides.</param>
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

        public float CrestX => Phase == TidePhase.Sweeping ? Mathf.Lerp(_fromX, _toX, PhaseTime / _config.SweepTime)
            : Phase == TidePhase.Falling ? _toX : _fromX;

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
                    Enter(TidePhase.Sweeping);
                    break;
                case TidePhase.Sweeping when PhaseTime >= _config.SweepTime:
                    Enter(TidePhase.Falling);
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

        void Enter(TidePhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }
    }
}
