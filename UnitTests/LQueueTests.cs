using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Collections.Lockable;

namespace UnitTests
{
    [TestFixture]
    public class LQueueTests
    {
        [Test]
        public void LockedQueueAllowsPeekingAndPreservesOrder()
        {
            var items = new LockableQueue<int>([1, 2]);
            items.Lock();
            Assert.That(items, Is.Not.InstanceOf<Queue<int>>());
            Assert.Throws<InvalidOperationException>(() => items.Enqueue(3));
            Assert.Throws<InvalidOperationException>(() => items.Dequeue());
            Assert.Throws<InvalidOperationException>(() => items.TryDequeue(out _));
            Assert.Throws<InvalidOperationException>(() => items.EnsureCapacity(20));
            Assert.Throws<InvalidOperationException>(() => items.TrimExcess());
            Assert.Throws<InvalidOperationException>(() => items.TrimExcess(3));
            Assert.Throws<InvalidOperationException>(() => items.Clear());
            Assert.That(items.TryPeek(out int value), Is.True);
            Assert.That(value, Is.EqualTo(1));
            Assert.That(items.Peek(), Is.EqualTo(1));
            Assert.That(items, Is.EqualTo(new[] { 1, 2 }));

            items.Unlock();
            Assert.That(items.TryDequeue(out value), Is.True);
            Assert.That(value, Is.EqualTo(1));
            Assert.That(items.Dequeue(), Is.EqualTo(2));
            Assert.That(items.TryDequeue(out _), Is.False);
            items.Enqueue(3);
            Assert.That(items.Peek(), Is.EqualTo(3));
        }
    }
}
