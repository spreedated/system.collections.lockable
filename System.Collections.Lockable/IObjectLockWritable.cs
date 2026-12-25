namespace System.Collections.Lockable
{
    /// <summary>Compatibility interface for the simple locking API. Prefer <see cref="ILockable"/> for new code.</summary>
    public interface IObjectLockWritable : ILockable
    {
        /// <summary>Enables manual protection, just like <see cref="ILockable.Lock"/>.</summary>
        void SimpleLock();

        /// <summary>Releases the manual lock and returns whether the instance was writable at that point.</summary>
        bool SimpleUnlock(string reason);
    }
}
