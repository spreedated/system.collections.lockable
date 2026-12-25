using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Collections.Lockable;

namespace UnitTests
{
    [TestFixture]
    public class LStackTests
    {
        [Test]
        public void LockedStackAllowsPeekingAndPreservesOrder()
        {
            var items = new LockableStack<int>([1, 2]);
            items.Lock();
            Assert.That(items, Is.Not.InstanceOf<Stack<int>>());
            Assert.Throws<InvalidOperationException>(() => items.Push(3));
            Assert.Throws<InvalidOperationException>(() => items.Pop());
            Assert.Throws<InvalidOperationException>(() => items.TryPop(out _));
            Assert.Throws<InvalidOperationException>(() => items.EnsureCapacity(20));
            Assert.Throws<InvalidOperationException>(() => items.TrimExcess());
            Assert.Throws<InvalidOperationException>(() => items.TrimExcess(3));
            Assert.Throws<InvalidOperationException>(() => items.Clear());
            Assert.That(items.TryPeek(out int value), Is.True);
            Assert.That(value, Is.EqualTo(2));
            Assert.That(items.Peek(), Is.EqualTo(2));
            Assert.That(items, Is.EqualTo(new[] { 2, 1 }));

            items.Unlock();
            Assert.That(items.TryPop(out value), Is.True);
            Assert.That(value, Is.EqualTo(2));
            Assert.That(items.Pop(), Is.EqualTo(1));
            Assert.That(items.TryPop(out _), Is.False);
            items.Push(3);
            Assert.That(items.Peek(), Is.EqualTo(3));
        }
    }
}
