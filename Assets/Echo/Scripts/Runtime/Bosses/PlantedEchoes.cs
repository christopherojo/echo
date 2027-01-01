using System.Collections.Generic;
using Echo.Echoes;
using Echo.Player;
using UnityEngine;

namespace Echo.Bosses
{
    /// <summary>The players' planted echoes, for a boss that can take one of them for a player.</summary>
    public sealed class PlantedEchoes
    {
        readonly List<EchoGhost> _acting = new List<EchoGhost>(), _struck = new List<EchoGhost>();
        readonly Dictionary<EchoGhost, int> _swings = new Dictionary<EchoGhost, int>();

        /// <summary>Those that replay now or stand there as a bait, and those of them that have swung their sword since the last look.</summary>
        public IReadOnlyList<EchoGhost> Acting => _acting;
        public IReadOnlyList<EchoGhost> Struck => _struck;

        /// <summary>Once in each frame.</summary>
        public void Look(IReadOnlyList<PlayerController> players)
        {
            _acting.Clear();
            _struck.Clear();
            foreach (PlayerController player in players)
            {
                if (player == null || !player.TryGetComponent(out EchoCaster caster))
                {
                    continue;
                }

                foreach (EchoGhost ghost in caster.Ghosts)
                {
                    LookAt(ghost);
                }
            }
        }

        void LookAt(EchoGhost ghost)
        {
            bool known = _swings.TryGetValue(ghost, out int swings);
            _swings[ghost] = ghost.Swings;
            if (ghost.IsReplaying || ghost.IsBait)
            {
                _acting.Add(ghost);
                if (known && ghost.Swings != swings)
                {
                    _struck.Add(ghost);
                }
            }
        }

        /// <summary>The one of them nearest to a place (x, z), no farther off than this; null for none.</summary>
        public EchoGhost Nearest(Vector2 to, float within)
        {
            EchoGhost nearest = null;
            foreach (EchoGhost ghost in _acting)
            {
                float far = (Flat(ghost) - to).magnitude;
                if (far <= within)
                {
                    within = far;
                    nearest = ghost;
                }
            }

            return nearest;
        }

        public static Vector2 Flat(EchoGhost ghost) => new Vector2(ghost.transform.position.x, ghost.transform.position.z);
    }
}
