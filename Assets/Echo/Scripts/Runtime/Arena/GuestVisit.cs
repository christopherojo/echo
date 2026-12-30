using System;

namespace Echo.Arena
{
    /// <summary>One visit of a boss after the other: it comes, fights, falls and is gone, or it is sent away. Engine-free.</summary>
    public sealed class GuestVisit
    {
        readonly float _arrives;
        readonly float _falls;
        float _time;

        /// <param name="arrives">From being called to its first step (s).</param>
        /// <param name="falls">How long it is still seen after the last blow (s).</param>
        public GuestVisit(float arrives, float falls)
        {
            _arrives = Math.Max(0f, arrives);
            _falls = Math.Max(0f, falls);
        }

        public GuestStage Stage { get; private set; } = GuestStage.Away;
        public bool IsHere => Stage != GuestStage.Away;

        /// <summary>It was beaten since it last came. That stays true when it has gone.</summary>
        public bool IsBeaten { get; private set; }

        /// <summary>False if it is here already.</summary>
        public bool Come()
        {
            if (IsHere)
            {
                return false;
            }

            IsBeaten = false;
            return Enter(GuestStage.Arriving);
        }

        /// <summary>False if it wasn't here.</summary>
        public bool Leave() => IsHere && Enter(GuestStage.Away);

        /// <param name="beaten">Its strength is gone; only asked while it fights.</param>
        /// <returns>True when a new stage begins with this step.</returns>
        public bool Tick(float deltaTime, bool beaten)
        {
            _time += deltaTime;
            switch (Stage)
            {
                case GuestStage.Arriving when _time >= _arrives:
                    return Enter(GuestStage.Fighting);
                case GuestStage.Fighting when beaten:
                    IsBeaten = true;
                    return Enter(GuestStage.Falling);
                case GuestStage.Falling when _time >= _falls:
                    return Enter(GuestStage.Away);
                default:
                    return false;
            }
        }

        bool Enter(GuestStage stage)
        {
            Stage = stage;
            _time = 0f;
            return true;
        }
    }
}
