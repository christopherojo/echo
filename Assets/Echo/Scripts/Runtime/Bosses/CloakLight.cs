using System.Collections.Generic;
using Echo.Echoes;
using Echo.Player;
using Echo.World;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>
    /// One player's own light in a dark court, in the colour of their cloak: a small pool on the ground round them and a bright edge on
    /// the figure, so that everybody finds themselves at once. While their planted echo acts, that shines too, brighter.
    /// </summary>
    public sealed class CloakLight
    {
        /// <summary>It hangs over their head and a little toward the camera, or the side of them that is seen would stay dark (m).</summary>
        static readonly Vector3 Hangs = new Vector3(0f, 2.6f, -0.9f);

        /// <summary>It comes and goes in so long (s), and so much white is in it: in a blue night a pure colour hardly shows (share).</summary>
        const float FadeTime = 0.8f, White = 0.22f;

        static readonly int RimColorId = Shader.PropertyToID("_RimColor"), RimStrengthId = Shader.PropertyToID("_RimStrength");

        readonly EchoCaster _caster;
        readonly SmallLight _light, _echo;
        readonly List<Renderer> _figure = new List<Renderer>();
        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public CloakLight(PlayerController player, Transform parent)
        {
            Player = player;
            player.TryGetComponent(out _caster);
            _light = Hang("Cloak Light", parent);
            _echo = Hang("Echo Light", parent);
            foreach (Renderer part in player.GetComponentsInChildren<Renderer>(true))
            {
                if (part.sharedMaterial != null && part.sharedMaterial.HasProperty(RimStrengthId))
                {
                    _figure.Add(part);
                }
            }
        }

        public PlayerController Player { get; }

        /// <summary>They have left the game.</summary>
        public bool IsGone => Player == null;

        /// <summary>How bright it is now, and their planted echo's (0 to 1).</summary>
        public float Glow { get; private set; }
        public float EchoGlow => _echo.Glow;

        static SmallLight Hang(string name, Transform parent)
        {
            var light = new GameObject(name).AddComponent<SmallLight>();
            light.transform.SetParent(parent, false);
            light.Glow = 0f;
            return light;
        }

        /// <param name="share">How bright it should be: 0 while there is light enough.</param>
        public void Show(float share, HeronConfig config, float deltaTime)
        {
            if (IsGone)
            {
                return;
            }

            bool was = Glow > 0f;
            Glow = Mathf.MoveTowards(Glow, share, deltaTime / FadeTime);
            Color color = Color.Lerp(Player.Color, Color.white, White);
            Shine(_light, Player.transform.position, Glow, color * config.CloakStrength, config.CloakReach);
            EchoGhost ghost = _caster != null ? _caster.Ghost : null;
            bool acts = ghost != null && (ghost.IsReplaying || ghost.IsHeld);
            Shine(_echo, acts ? ghost.transform.position : _echo.transform.position - Hangs, Mathf.MoveTowards(_echo.Glow, acts ? Glow : 0f, deltaTime * 4f),
                color * (config.CloakStrength * config.EchoShines), config.CloakReach);
            if (was || Glow > 0f)
            {
                Edge(color, Glow * config.CloakEdge);
            }
        }

        static void Shine(SmallLight light, Vector3 at, float glow, Color color, float reach)
        {
            light.transform.position = at + Hangs;
            light.Glow = glow;
            light.SetColor(color);
            light.SetReach(reach);
        }

        /// <summary>Whatever else has been set on the figure stays: a flash, the fade behind scenery.</summary>
        void Edge(Color color, float share)
        {
            foreach (Renderer part in _figure)
            {
                if (part == null || part.sharedMaterial == null)
                {
                    continue;
                }

                Material own = part.sharedMaterial;
                part.GetPropertyBlock(_block);
                _block.SetColor(RimColorId, Color.Lerp(own.GetColor(RimColorId), color, Mathf.Clamp01(share * 4f)));
                _block.SetFloat(RimStrengthId, Mathf.Max(own.GetFloat(RimStrengthId), share));
                part.SetPropertyBlock(_block);
            }
        }

        public void Remove()
        {
            if (!IsGone && Glow > 0f)
            {
                Glow = 0f;
                Edge(Color.white, 0f);
            }

            foreach (SmallLight light in new[] { _light, _echo })
            {
                if (light != null)
                {
                    Object.Destroy(light.gameObject);
                }
            }
        }
    }
}
