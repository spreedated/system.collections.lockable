using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Collections.Lockable;

namespace UnitTests
{
    [TestFixture]
    public class LListTests
    {
        [Test]
        public void LockedListRejectsDirectAndInterfaceWrites()
        {
            var list = new LockableList<int> { 3, 1, 2 };
            IList<int> viaInterface = list;
            ICollection<int> collection = list;
            var view = list.AsReadOnly();
            list.Lock();

            Assert.That(list, Is.Not.InstanceOf<List<int>>());
            Assert.That(collection.IsReadOnly, Is.True);
            Assert.Throws<InvalidOperationException>(() => list[0] = 4);
            Assert.Throws<InvalidOperationException>(() => viaInterface[1] = 4);
            Assert.Throws<InvalidOperationException>(() => collection.Add(4));
            Assert.Throws<InvalidOperationException>(() => viaInterface.Insert(0, 4));
            Assert.Throws<InvalidOperationException>(() => viaInterface.RemoveAt(0));
            Assert.Throws<InvalidOperationException>(() => collection.Remove(1));
            Assert.Throws<InvalidOperationException>(() => collection.Clear());
            Assert.Throws<InvalidOperationException>(() => list.AddRange([4]));
            Assert.Throws<InvalidOperationException>(() => list.InsertRange(1, [4]));
            Assert.Throws<InvalidOperationException>(() => list.RemoveAll(_ => true));
            Assert.Throws<InvalidOperationException>(() => list.RemoveRange(0, 1));
            Assert.Throws<InvalidOperationException>(() => list.Reverse());
            Assert.Throws<InvalidOperationException>(() => list.Reverse(0, 2));
            Assert.Throws<InvalidOperationException>(() => list.Sort());
            Assert.Throws<InvalidOperationException>(() => list.Sort(Comparer<int>.Default));
            Assert.Throws<InvalidOperationException>(() => list.Sort((a, b) => a.CompareTo(b)));
            Assert.Throws<InvalidOperationException>(() => list.Sort(0, 2, null));
            Assert.Throws<InvalidOperationException>(() => list.Capacity = 50);
            Assert.Throws<InvalidOperationException>(() => list.EnsureCapacity(50));
            Assert.Throws<InvalidOperationException>(() => list.TrimExcess());
            Assert.That(list[0], Is.EqualTo(3));
            Assert.That(view, Is.EqualTo(new[] { 3, 1, 2 }));

            list.Unlock();
            Assert.That(collection.IsReadOnly, Is.False);
            viaInterface[0] = 5;
            list.Sort();
            Assert.That(list.Remove(5), Is.True);
            Assert.That(list.RemoveAll(x => x == 2), Is.EqualTo(1));
            Assert.That(view, Is.EqualTo(new[] { 1 }));
        }

        [Test]
        public void RangeOperationsHandleTheSameListAsInput()
        {
            var list = new LockableList<int> { 1, 2 };
            list.AddRange(list);
            list.InsertRange(1, list);
            Assert.That(list, Is.EqualTo(new[] { 1, 1, 2, 1, 2, 2, 1, 2 }));
        }
    }
}
