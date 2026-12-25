using System.Threading;

namespace System.Collections.Lockable
{
    /// <summary>Coordinates manual and scoped write protection. Reads of collection contents are unsynchronized.</summary>
    public class ObjectLockWritable : IObjectLockWritable
    {
        private static readonly LockStateChangedEventArgs Locked = new(true);
        private static readonly LockStateChangedEventArgs Unlocked = new(false);
        private readonly Lock gate = new();
        private bool manualLock;
        private int activeScopes;
        private string unlockReason;

        /// <summary>Raised synchronously outside the gate when the first lock starts or the last lock ends.</summary>
        public event EventHandler<LockStateChangedEventArgs> LockStateChanged;

        /// <summary>Gets whether a manual lock or any protection scope is active.</summary>
        public bool IsLocked
        {
            get
            {
                lock (this.gate) return this.manualLock || this.activeScopes != 0;
            }
        }

        /// <summary>Gets the reason supplied on the last manual release, or null if none was supplied.</summary>
        public string UnlockReason
        {
            get
            {
                lock (this.gate) return this.unlockReason;
            }
        }

        /// <summary>Waits for the current write and enables manual protection, even inside a scope.</summary>
        public void Lock()
        {
            this.RejectReentrancy();
            this.ChangeManualLock(enable: true, reason: null, nonBlocking: false, out _);
        }

        /// <summary>Attempts to lock immediately. Returns false if a write is in progress or protection already exists.</summary>
        public bool TryLock()
        {
            return this.ChangeManualLock(enable: true, reason: null, nonBlocking: true, out _);
        }

        /// <summary>Releases manual protection and records the reason. Active scopes remain in effect.</summary>
        public void Unlock(string reason = null)
        {
            this.ChangeManualLock(enable: false, reason, nonBlocking: false, out _);
        }

        /// <summary>Returns true if a manual lock was released without waiting. Scoped protection may still be active.</summary>
        public bool TryUnlock(string reason = null)
        {
            return this.ChangeManualLock(enable: false, reason, nonBlocking: true, out _);
        }

        private bool ChangeManualLock(bool enable, string reason, bool nonBlocking, out bool writable)
        {
            writable = false;
            if (nonBlocking)
            {
                if (this.gate.IsHeldByCurrentThread || !this.gate.TryEnter()) return false;
            }
            else
            {
                this.gate.Enter();
            }

            bool notify;
            try
            {
                bool hasScopes = this.activeScopes != 0;
                writable = !this.manualLock && !hasScopes;
                if (this.manualLock == enable) return false;
                if (nonBlocking && enable && hasScopes) return false;

                this.manualLock = enable;
                if (!enable) this.unlockReason = reason;
                notify = !hasScopes;
                writable = !enable && !hasScopes;
            }
            finally
            {
                this.gate.Exit();
            }

            if (notify) this.LockStateChanged?.Invoke(this, enable ? Locked : Unlocked);
            return true;
        }

        /// <summary>Protects the instance until the returned handle is disposed. Scopes may overlap and end in any order.</summary>
        public IDisposable AcquireWriteProtection()
        {
            this.RejectReentrancy();
            var scope = new ProtectionScope(this);
            bool notify;
            lock (this.gate)
            {
                this.activeScopes = checked(this.activeScopes + 1);
                notify = !this.manualLock && this.activeScopes == 1;
            }

            // A throwing subscriber must not leave the caller with a scope it cannot dispose.
            try
            {
                if (notify) this.LockStateChanged?.Invoke(this, Locked);
                return scope;
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }

        private void ReleaseWriteProtection()
        {
            lock (this.gate)
            {
                this.activeScopes--;
                if (this.manualLock || this.activeScopes != 0) return;
            }
            this.LockStateChanged?.Invoke(this, Unlocked);
        }

        /// <summary>Enables manual protection, just like <see cref="Lock"/>.</summary>
        public void SimpleLock() => this.Lock();

        /// <summary>Releases manual protection and returns whether the instance was writable at the point of release.</summary>
        public bool SimpleUnlock(string reason)
        {
            this.ChangeManualLock(enable: false, reason, nonBlocking: false, out bool writable);
            return writable;
        }

        /// <summary>Hold the returned scope with using for the entire synchronous mutation, including calls to user code.</summary>
        /// <exception cref="InvalidOperationException">Protection is active or this is a reentrant write.</exception>
        protected Lock.Scope BeginWrite()
        {
            this.RejectReentrancy();
            var scope = this.gate.EnterScope();
            if (!this.manualLock && this.activeScopes == 0) return scope;

            scope.Dispose();
            throw new InvalidOperationException("The collection is write-protected.");
        }

        private void RejectReentrancy()
        {
            // Lock is recursive. A comparer, predicate or iterator must not lock or mutate midway through a write.
            if (this.gate.IsHeldByCurrentThread)
            {
                throw new InvalidOperationException("A write is already in progress on this collection.");
            }
        }

        private sealed class ProtectionScope : IDisposable
        {
            private ObjectLockWritable owner;

            internal ProtectionScope(ObjectLockWritable owner)
            {
                this.owner = owner;
            }

            public void Dispose()
            {
                Interlocked.Exchange(ref this.owner, null)?.ReleaseWriteProtection();
            }
        }
    }
}
