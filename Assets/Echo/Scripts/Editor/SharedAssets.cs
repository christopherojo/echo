using Echo.Echoes;
using Echo.Enemies;
using Echo.Player;
using Echo.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echo.Editor
{
    /// <summary>Configs, prefabs and materials every generated scene uses (see <see cref="ArenaSceneBuilder.LoadSharedAssets"/>).</summary>
    internal sealed class SharedAssets
    {
        public PartyConfig Party;
        public EchoConfig PlantedEcho;
        public InputActionAsset Controls;
        public PlayerController PlayerPrefab;
        public Enemy LungerPrefab;
        public Enemy SpitterPrefab;
        public Enemy BossPrefab;
        public Enemy CrabPrefab;
        public Material Ground;
        public Material Obstacle;
        public Material StartCircle;
        public Material Danger;
    }
}
