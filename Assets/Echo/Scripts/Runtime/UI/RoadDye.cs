using System;
using UnityEngine;

namespace Echo.UI
{
    /// <summary>
    /// For every picture of a guard on the road between two stages (StageTravelConfig) a second one with only what wears the
    /// player's colour, to lie on top of it in that colour. Made by <c>Art/Blender/Claude/TravelCard/runner.py</c>, put in by InterfaceKitBuilder.
    /// </summary>
    public sealed class RoadDye : ScriptableObject
    {
        public Texture2D[] Running = Array.Empty<Texture2D>();
        public Texture2D[] Standing = Array.Empty<Texture2D>();

        static RoadDye _loaded;

        /// <summary>Null as long as it has not been made.</summary>
        public static RoadDye Load() => _loaded != null ? _loaded : _loaded = Resources.Load<RoadDye>("RoadDye");
    }
}
