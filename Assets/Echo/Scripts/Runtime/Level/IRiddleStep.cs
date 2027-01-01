namespace Echo.Level
{
    /// <summary>A riddle that knows itself when it comes, where several of one kind stand along a way that turns back.</summary>
    public interface IRiddleStep : IRiddle
    {
        /// <summary>From 1 on (<see cref="RiddleSpot.Step"/>).</summary>
        int Step { get; }
    }
}
