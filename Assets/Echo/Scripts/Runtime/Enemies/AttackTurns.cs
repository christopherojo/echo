namespace Echo.Enemies
{
    /// <summary>
    /// Whose turn it is to attack one player: one enemy at a time, with a short gap before the next. Each player has one
    /// set for melee and one for shots, so in co-op each player gets their own attackers.
    /// </summary>
    public sealed class AttackTurns
    {
        object _owner;
        float _freeAt = float.NegativeInfinity;

        /// <summary>True if <paramref name="enemy"/> may start an attack at time <paramref name="now"/> (s).</summary>
        public bool MayAttack(object enemy, float now)
        {
            return _owner == enemy || (_owner == null && now >= _freeAt);
        }

        /// <summary>Takes the turn. Does nothing if another enemy holds it.</summary>
        public void Claim(object enemy)
        {
            _owner ??= enemy;
        }

        /// <summary>Ends the turn; the next attack may start <paramref name="gap"/> seconds later. Ignored unless it holds the turn.</summary>
        public void Release(object enemy, float now, float gap)
        {
            if (_owner == enemy)
            {
                _owner = null;
                _freeAt = now + gap;
            }
        }
    }
}
