namespace Echo.Player
{
    /// <summary>
    /// Something that has a player by the leg. While it does they stay where they are and can only parry; a roll or a heavy blow they
    /// press is a pull at it, and it decides what comes of that.
    /// </summary>
    public interface IHolder
    {
        /// <summary>They pulled. If that was enough it calls <see cref="PlayerController.Free"/>, and what they pressed happens.</summary>
        void Struggle(PlayerController player);
    }
}
