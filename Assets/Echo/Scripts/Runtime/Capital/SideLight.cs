using Echo.Bosses;
using UnityEngine;

namespace Echo.Capital
{
    /// <summary>
    /// The light of a side round the feet of whoever fights for it, once there are more than two of them: gold and pointed like a crown for the
    /// throne, green and round like petals for the tree. If everybody fights for themselves it has the same points and the colour of their own
    /// cloak. Outside of it a ring in the colour of whoever has just struck them, which runs out while the blows of the others don't reach them.
    /// </summary>
    public sealed class SideLight : MonoBehaviour
    {
        const int Points = 65;

        /// <summary>How far out the two rings lie, and how high above the ground (m).</summary>
        const float Near = 0.78f, Far = 1.12f, Above = 0.06f;

        static readonly Color Throne = new Color(1f, 0.8f, 0.38f), Tree = new Color(0.45f, 1f, 0.5f);

        readonly Vector3[] _points = new Vector3[Points];
        LineRenderer _side, _turn;
        Material _own, _whose;
        MaterialPropertyBlock _block;
        Side _for;
        Color _color;
        float _shown;

        /// <summary>The light of a side, wherever more than two want something.</summary>
        public static Color Of(Side side) => side == Side.HoldOn ? Throne : Tree;

        /// <summary>How much of it is there, and its colour, for tests.</summary>
        public float Shown => _shown;
        public Color Color => _color;

        /// <param name="light">Echo/KeeperLight.</param>
        /// <param name="own">The colour of their cloak, if they are on nobody's side.</param>
        public static SideLight Create(Transform parent, Material light, Side side, Color? own = null)
        {
            var made = new GameObject($"Side {side}").AddComponent<SideLight>();
            made.transform.SetParent(parent, false);
            made._for = side;
            made._color = own ?? Of(side);
            made._block = new MaterialPropertyBlock();
            made._own = KeeperLight.Made(light, 0, 0.55f, 0f, 0.7f, 0f);
            made._whose = KeeperLight.Made(light, 0, 0.7f, 0f, 0.7f, 0f);
            made._side = made.Ring(made._own, 0.17f);
            made._turn = made.Ring(made._whose, 0.12f);
            return made;
        }

        LineRenderer Ring(Material material, float width)
        {
            LineRenderer line = KeeperLight.Line(transform, "Ring", material, width);
            line.alignment = LineAlignment.TransformZ;
            line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            line.enabled = false;
            return line;
        }

        void OnDestroy()
        {
            Destroy(_own);
            Destroy(_whose);
        }

        /// <summary>Goes on by a frame.</summary>
        /// <param name="on">They stand; whoever is down has none.</param>
        /// <param name="feet">The ground below them.</param>
        /// <param name="whose">The colour of whoever's turn it is to strike them.</param>
        /// <param name="turn">How much of that turn is left, 0 for nobody's.</param>
        public void Tick(bool on, Vector3 feet, Color whose, float turn, float dt)
        {
            _shown = Mathf.MoveTowards(_shown, on ? 1f : 0f, dt * 3f);
            feet += Vector3.up * Above;
            if (_shown > 0f)
            {
                Lay(_side, feet, Near, 1f, true);
            }

            KeeperLight.Shine(_side, _block, _color, Color.Lerp(_color, Color.white, 0.5f), _shown * (1.05f + 0.12f * Mathf.Sin(Time.time * 2.6f)));
            float left = on ? turn : 0f;
            if (left > 0f)
            {
                Lay(_turn, feet, Far, left, false);
            }

            KeeperLight.Shine(_turn, _block, whose, Color.Lerp(whose, Color.white, 0.5f), left > 0f ? 1.3f * _shown : 0f);
        }

        void Lay(LineRenderer line, Vector3 middle, float radius, float share, bool shaped)
        {
            for (int i = 0; i < Points; i++)
            {
                float turn = i / (Points - 1f) * share;
                float far = radius * (shaped ? Shape(_for, turn) : 1f);
                _points[i] = middle + new Vector3(-Mathf.Sin(turn * 2f * Mathf.PI) * far, 0f, -Mathf.Cos(turn * 2f * Mathf.PI) * far);
            }

            line.positionCount = Points;
            line.SetPositions(_points);
        }

        /// <summary>Eight points of a crown, or five petals.</summary>
        /// <param name="turn">How far round, 0 to 1.</param>
        static float Shape(Side side, float turn) => side == Side.HoldOn
            ? 0.9f + 0.26f * (1f - Mathf.Abs(2f * Mathf.Repeat(turn * 8f, 1f) - 1f))
            : 0.86f + 0.22f * Mathf.Abs(Mathf.Sin(turn * 5f * Mathf.PI));
    }
}
