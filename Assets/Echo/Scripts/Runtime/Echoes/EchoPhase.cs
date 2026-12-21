namespace Echo.Echoes
{
    public enum EchoPhase
    {
        Idle,

        /// <summary>The button was pressed; recording starts with the player's first move.</summary>
        Armed,
        Recording,
    }
}
