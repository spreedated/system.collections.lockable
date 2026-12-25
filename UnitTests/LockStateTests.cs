using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Collections.Lockable;
using System.Threading;
using System.Threading.Tasks;

namespace UnitTests
{
    [TestFixture]
    public class LockStateTests
    {
        [Test]
        public void TryOperationsInsideAWriteCannotChangeState()
        {
            LockableList<int> list = new() { 1 };
            list.RemoveAll(_ =>
            {
                Assert.That(list.TryLock(), Is.False);
                Assert.That(list.TryUnlock(), Is.False);
                return false;
            });
            Assert.That(list.IsLocked, Is.False);
            Assert.That(list.UnlockReason, Is.Null);
        }

        [Test]
        public void EventsOnlyDescribeEffectiveChanges()
        {
            ILockable list = new LockableList<int>();
            List<bool> states = [];
            list.LockStateChanged += (sender, args) =>
            {
                Assert.That(sender, Is.SameAs(list));
                states.Add(args.IsLocked);
            };

            Assert.That(list.TryUnlock("Ignored"), Is.False);
            Assert.That(list.TryLock(), Is.True);
            Assert.That(list.TryLock(), Is.False);
            list.Lock();
            using (list.AcquireWriteProtection())
            {
                Assert.That(list.TryUnlock("Manual"), Is.True);
                Assert.That(list.IsLocked, Is.True);
                Assert.That(list.TryLock(), Is.False);
                Assert.That(list.TryUnlock("Ignored"), Is.False);
                using (list.AcquireWriteProtection())
                {
                    Assert.That(states, Is.EqualTo(new[] { true }));
                }
            }

            Assert.That(list.UnlockReason, Is.EqualTo("Manual"));
            using (list.AcquireWriteProtection())
            {
                list.Lock();
            }
            Assert.That(list.IsLocked, Is.True);
            list.Unlock();
            list.Unlock();
            Assert.That(states, Is.EqualTo(new[] { true, false, true, false }));
        }

        [Test]
        public void SimpleUnlockCapturesItsResultBeforeAHandlerRelocks()
        {
            LockableList<int> list = new();
            list.Lock();
            list.LockStateChanged += (_, args) =>
            {
                if (!args.IsLocked) list.Lock();
            };

            Assert.That(list.SimpleUnlock("Edit"), Is.True);
            Assert.That(list.IsLocked, Is.True);
            Assert.That(list.UnlockReason, Is.EqualTo("Edit"));
        }

        [Test]
        public void ThrowingHandlerCannotStrandAProtectionScope()
        {
            LockableList<int> list = new();
            list.LockStateChanged += (_, args) =>
            {
                if (args.IsLocked) throw new FormatException();
            };

            Assert.Throws<FormatException>(() => list.AcquireWriteProtection());
            Assert.That(list.IsLocked, Is.False);
            list.Add(1);
        }

        [Test]
        public void ConcurrentDisposalsReleaseOnlyOneScope()
        {
            LockableList<int> list = new();
            int transitions = 0;
            list.LockStateChanged += (_, _) => Interlocked.Increment(ref transitions);
            using (list.AcquireWriteProtection())
            {
                using (var inner = list.AcquireWriteProtection())
                {
                    Parallel.For(0, 32, _ => inner.Dispose());
                }
                Assert.That(list.IsLocked, Is.True);
            }

            Assert.That(transitions, Is.EqualTo(2));
            Assert.That(list.IsLocked, Is.False);
        }

        [Test]
        public async Task TryOperationsReturnImmediatelyWhileAnotherThreadWrites()
        {
            LockableList<int> list = new() { 1 };
            using (ManualResetEventSlim writing = new(), release = new())
            {
                var timeout = TimeSpan.FromSeconds(5);
                var writer = Task.Run(() => list.RemoveAll(_ =>
                {
                    writing.Set();
                    if (!release.Wait(timeout)) throw new TimeoutException();
                    return false;
                }));
                try
                {
                    Assert.That(writing.Wait(timeout), Is.True);
                    Assert.That(list.TryLock(), Is.False);
                    Assert.That(list.TryUnlock(), Is.False);
                }
                finally
                {
                    release.Set();
                    await writer.WaitAsync(timeout);
                }
                Assert.That(list.TryLock(), Is.True);
                Assert.That(list.TryUnlock(), Is.True);
            }
        }
    }
}
