namespace System.Collections.Lockable
{
    /// <summary>Controls manual and scoped write protection on one instance.</summary>
    public interface ILockable
    {
        /// <summary>Gets whether a manual lock or any protection scope is active.</summary>
        bool IsLocked { get; }

        /// <summary>Gets the last manual release reason, or null if no reason was supplied.</summary>
        string UnlockReason { get; }

        /// <summary>Raised after effective protection changes, outside the write gate.</summary>
        event EventHandler<LockStateChangedEventArgs> LockStateChanged;

        /// <summary>Enables manual protection, including during a scope. Repeated calls have no additional effect.</summary>
        void Lock();

        /// <summary>Immediately tries to protect a writable instance. Returns false if busy or already protected.</summary>
        bool TryLock();

        /// <summary>Releases only manual protection. Records the reason only when a manual lock was held.</summary>
        void Unlock(string reason = null);

        /// <summary>Immediately tries to release a manual lock. Returns true on release even when scopes remain active.</summary>
        bool TryUnlock(string reason = null);

        /// <summary>Prevents writes until the returned handle is disposed, independently of manual protection.</summary>
        IDisposable AcquireWriteProtection();
    }
}
