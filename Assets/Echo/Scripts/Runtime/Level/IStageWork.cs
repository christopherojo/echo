namespace Echo.Level
{
    /// <summary>
    /// Something of a stage that can be done and stays done: a gate, a riddle, a lift, a boss. The save keeps how far each of
    /// them is at the last checkpoint, and Continue puts them there again (<see cref="StageWorks"/>).
    /// </summary>
    public interface IStageWork
    {
        /// <summary>0 as long as nothing of it is done. What else the number means only the thing itself knows.</summary>
        int Done { get; }

        /// <summary>
        /// Is at once as far as <see cref="Done"/> once said: no scene, no sound, nobody hurt, nothing given. Asked for before the
        /// first frame of the stage, when everything has started that is switched on; a thing that lies switched off hasn't.
        /// </summary>
        void SetDone(int done);
    }
}
