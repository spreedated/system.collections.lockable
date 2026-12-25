using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Lockable;

namespace UnitTests
{
    [TestFixture]
    public class LLinkListTests
    {
        [Test]
        public void EnumeratorYieldsValuesAndDetectsStructuralChanges()
        {
            LockableLinkedList<string> list = new([null, "two"]);
            using (var iterator = list.GetEnumerator())
            {
                Assert.That(iterator.MoveNext(), Is.True);
                Assert.That(iterator.Current, Is.Null);
                Assert.That(iterator.MoveNext(), Is.True);
                Assert.That(iterator.Current, Is.EqualTo("two"));
                list.AddLast("three");
                Assert.Throws<InvalidOperationException>(() => iterator.MoveNext());
            }

            var boxed = ((IEnumerable)list).GetEnumerator();
            Assert.Throws<InvalidOperationException>(() => _ = boxed.Current);
            Assert.That(boxed.MoveNext(), Is.True);
            Assert.That(boxed.Current, Is.Null);
            Assert.That(boxed.MoveNext(), Is.True);
            Assert.That(boxed.Current, Is.EqualTo("two"));
        }

        [Test]
        public void ExistingNodesAndCollectionInterfacesRespectProtection()
        {
            var list = new LockableLinkedList<int>();
            var first = list.AddFirst(1);
            var last = list.AddAfter(first, 2);
            ICollection<int> api = list;
            list.Lock();

            Assert.That(list, Is.Not.InstanceOf<LinkedList<int>>());
            Assert.That(api.IsReadOnly, Is.True);
            Assert.That(first.Next, Is.SameAs(last));
            Assert.That(last.Previous, Is.SameAs(first));
            Assert.That(list.Find(1), Is.SameAs(first));
            Assert.That(list.FindLast(2), Is.SameAs(last));
            Assert.Throws<InvalidOperationException>(() => first.Value = 3);
            Assert.Throws<InvalidOperationException>(() => list.Last.Value = 3);
            Assert.Throws<InvalidOperationException>(() => api.Add(3));
            Assert.Throws<InvalidOperationException>(() => list.AddFirst(3));
            Assert.Throws<InvalidOperationException>(() => list.AddLast(3));
            Assert.Throws<InvalidOperationException>(() => list.AddBefore(last, 3));
            Assert.Throws<InvalidOperationException>(() => list.AddAfter(first, 3));
            Assert.Throws<InvalidOperationException>(() => list.RemoveFirst());
            Assert.Throws<InvalidOperationException>(() => list.RemoveLast());
            Assert.Throws<InvalidOperationException>(() => api.Remove(1));
            Assert.Throws<InvalidOperationException>(() => list.Remove(last));
            Assert.Throws<InvalidOperationException>(() => api.Clear());
            Assert.That(list, Is.EqualTo(new[] { 1, 2 }));

            list.Unlock();
            first.Value = 3;
            Assert.That(list.Remove(2), Is.True);
            Assert.That(list.First.Value, Is.EqualTo(3));
        }

        [Test]
        public void TransferredNodeFollowsItsNewOwner()
        {
            var original = new LockableLinkedList<int>();
            var node = original.AddFirst(1);
            original.Remove(node);
            original.Lock();
            Assert.That(node.List, Is.Null);
            node.Value = 2;

            var destination = new LockableLinkedList<int>();
            destination.AddLast(node);
            using (destination.AcquireWriteProtection())
            {
                Assert.That(node.List, Is.SameAs(destination));
                Assert.Throws<InvalidOperationException>(() => node.Value = 3);
            }
            destination.Clear();
            Assert.That(node.List, Is.Null);
            node.Value = 4;
        }
    }
}
