using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Collections.Lockable;
using System.Threading;
using System.Threading.Tasks;

namespace UnitTests
{
    [TestFixture]
    public class WriteProtectionTests
    {
        private static IEnumerable<TestCaseData> Collections()
        {
            yield return new TestCaseData(new LockableList<int>()).SetName("ListTransitions");
            yield return new TestCaseData(new LockableLinkedList<int>()).SetName("LinkedListTransitions");
            yield return new TestCaseData(new LockableHashSet<int>()).SetName("SetTransitions");
            yield return new TestCaseData(new LockableDictionary<int, int>()).SetName("DictionaryTransitions");
            yield return new TestCaseData(new LockableQueue<int>()).SetName("QueueTransitions");
            yield return new TestCaseData(new LockableStack<int>()).SetName("StackTransitions");
        }

        [TestCaseSource(nameof(Collections))]
        public void ManualLocksAreIdempotent(ILockable collection)
        {
            Assert.That(collection.IsLocked, Is.False);
            Assert.That(collection.UnlockReason, Is.Null);
            collection.Lock();
            collection.Lock();
            Assert.That(collection.IsLocked, Is.True);

            collection.Unlock("Reload");
            collection.Unlock("No change");
            Assert.That(collection.IsLocked, Is.False);
            Assert.That(collection.UnlockReason, Is.EqualTo("Reload"));

            collection.Lock();
            collection.Unlock();
            Assert.That(collection.UnlockReason, Is.Null);
        }

        [Test]
        public void ScopesCanBeReleasedOutOfOrderAndOnlyOnce()
        {
            var list = new LockableList<int>();
            using (IDisposable first = list.AcquireWriteProtection(), second = list.AcquireWriteProtection())
            {
                first.Dispose();
                first.Dispose();
                list.Unlock("Ignored");
                Assert.That(list.UnlockReason, Is.Null);
                Assert.Throws<InvalidOperationException>(() => list.Add(1));
                second.Dispose();
                list.Add(1);
                Assert.That(list, Is.EqualTo(new[] { 1 }));
            }
        }

        [Test]
        public void ManualAndScopedLocksAreIndependent()
        {
            var list = new LockableList<int>();
            list.SimpleLock();
            using (list.AcquireWriteProtection())
            {
                Assert.That(list.SimpleUnlock("Reload"), Is.False);
                Assert.That(list.UnlockReason, Is.EqualTo("Reload"));
                Assert.Throws<InvalidOperationException>(() => list.Clear());
                list.Lock();
            }
            Assert.That(list.IsLocked, Is.True);
            Assert.That(list.SimpleUnlock(null), Is.True);
        }

        [Test]
        public void ScopeIsReleasedWhenTheBodyThrows()
        {
            var list = new LockableList<int>();
            Assert.Throws<InvalidOperationException>(() =>
            {
                using (list.AcquireWriteProtection())
                {
                    list.Add(1);
                }
            });
            list.Add(2);
            Assert.That(list, Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void CallbackCannotLockOrWriteMidMutation()
        {
            var list = new LockableList<int> { 1 };
            list.RemoveAll(value =>
            {
                Assert.Throws<InvalidOperationException>(() => list.Lock());
                Assert.Throws<InvalidOperationException>(() => list.AcquireWriteProtection());
                Assert.Throws<InvalidOperationException>(() => list.Clear());
                return false;
            });
            Assert.Throws<FormatException>(() => list.RemoveAll(_ => throw new FormatException()));
            list.Lock();
            Assert.That(list, Is.EqualTo(new[] { 1 }));
            Assert.Throws<InvalidOperationException>(() => list.Add(2));
        }

        [Test]
        public async Task LockWaitsForAnInProgressWrite()
        {
            var list = new LockableList<int> { 1 };
            using (ManualResetEventSlim writing = new(), release = new(), locking = new())
            {
                var timeout = TimeSpan.FromSeconds(5);
                var writer = Task.Run(() => list.RemoveAll(_ =>
                {
                    writing.Set();
                    if (!release.Wait(timeout)) throw new TimeoutException();
                    return true;
                }));

                try
                {
                    Assert.That(writing.Wait(timeout), Is.True);
                    var locker = Task.Run(() =>
                    {
                        locking.Set();
                        list.Lock();
                    });
                    Assert.That(locking.Wait(timeout), Is.True);
                    Assert.That(locker.IsCompleted, Is.False);
                    release.Set();
                    await locker.WaitAsync(timeout);
                }
                finally
                {
                    release.Set();
                    await writer.WaitAsync(timeout);
                }

                Assert.That(list, Is.Empty);
                Assert.Throws<InvalidOperationException>(() => list.Add(2));
            }
        }
    }
}
