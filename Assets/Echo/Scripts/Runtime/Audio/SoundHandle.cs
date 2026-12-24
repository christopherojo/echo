namespace Echo.Audio
{
    /// <summary>
    /// Lightweight handle to a single playing voice on <see cref="SoundPlayer"/>, allowing callers to cancel pending
    /// warning cues (such as <see cref="AudioLibrary.RepeatWarning"/> or <see cref="AudioLibrary.WakeReturn"/>) cleanly.
    /// </summary>
    public readonly struct SoundHandle
    {
        readonly SoundPlayer _owner;
        readonly int _slot;
        readonly int _token;

        internal SoundHandle(SoundPlayer owner, int slot, int token)
        {
            _owner = owner;
            _slot = slot;
            _token = token;
        }

        public bool IsPlaying => _owner != null && _owner.IsSlotPlaying(_slot, _token);

        /// <summary>Stops this voice immediately if it is still the same playback instance.</summary>
        public void Stop()
        {
            if (_owner != null)
            {
                _owner.StopSlot(_slot, _token);
            }
        }
    }
}
