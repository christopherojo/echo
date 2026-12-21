using System.Collections.Generic;

namespace Echo.Enemies
{
    /// <summary>
    /// Whose turn it is to attack one player: a limited number of enemies at once, with a short gap before a finished
    /// turn is free again. Each player has one set for melee and one for shots, so in co-op each player gets their own
    /// attackers.
    /// </summary>
    public sealed class AttackTurns
    {
        readonly List<object> _owners = new List<object>();
        readonly List<float> _freeAt = new List<float>();
        float _lastStart = float.NegativeInfinity;

        /// <summary>True if <paramref name="enemy"/> may start an attack at time <paramref name="now"/> (s).</summary>
        /// <param name="limit">How many may attack at once.</param>
        /// <param name="spacing">Least time between two attacks starting (s).</param>
        public bool MayAttack(object enemy, float now, int limit = 1, float spacing = 0f)
        {
            if (_owners.Contains(enemy))
            {
                return true;
            }

            _freeAt.RemoveAll(time => now >= time);
            return _owners.Count + _freeAt.Count < limit && now >= _lastStart + spacing;
        }

        /// <summary>Takes a turn. Call only when <see cref="MayAttack"/> allows it.</summary>
        public void Claim(object enemy, float now)
        {
            if (!_owners.Contains(enemy))
            {
                _owners.Add(enemy);
                _lastStart = now;
            }
        }

        /// <summary>Ends a turn; it is free again <paramref name="gap"/> seconds later. Ignored unless the enemy holds one.</summary>
        public void Release(object enemy, float now, float gap)
        {
            if (_owners.Remove(enemy))
            {
                _freeAt.Add(now + gap);
            }
        }
    }
}
