namespace System.Collections.Lockable
{
    /// <summary>Describes the effective protection state at the time of a transition.</summary>
    public sealed class LockStateChangedEventArgs : EventArgs
    {
        internal LockStateChangedEventArgs(bool isLocked)
        {
            this.IsLocked = isLocked;
        }

        /// <summary>Gets whether this transition enabled write protection.</summary>
        public bool IsLocked { get; }
    }
}
