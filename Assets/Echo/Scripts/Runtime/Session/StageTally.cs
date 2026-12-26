using System;

namespace Echo.Session
{
    /// <summary>One stage of the journey behind them.</summary>
    [Serializable]
    public sealed class StageTally
    {
        public string Scene = "";
        public int Found;
        public int Total;
        public int Level;
        public PlayerTally[] Players = Array.Empty<PlayerTally>();

        /// <summary>Everything there was to find in it was found on this journey.</summary>
        public bool Complete => Total > 0 && Found >= Total;

        public StageTally Copy() => new StageTally
        {
            Scene = Scene,
            Found = Found,
            Total = Total,
            Level = Level,
            Players = Array.ConvertAll(Players ?? Array.Empty<PlayerTally>(), player => player != null ? player.Copy() : new PlayerTally()),
        };
    }
}
