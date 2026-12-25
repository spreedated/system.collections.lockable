using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Collections.Lockable;

namespace UnitTests
{
    [TestFixture]
    public class LHashSetTests
    {
        [Test]
        public void LockedSetAllowsComparisonsButRejectsAllMutations()
        {
            var set = new LockableHashSet<int> { 1, 2 };
            ISet<int> api = set;
            ICollection<int> collection = set;
            using (set.AcquireWriteProtection())
            {
                Assert.That(set, Is.Not.InstanceOf<HashSet<int>>());
                Assert.That(api.IsReadOnly, Is.True);
                Assert.That(set.SetEquals([2, 1]), Is.True);
                Assert.That(api.IsSubsetOf([1, 2, 3]), Is.True);
                Assert.That(set.Overlaps([1]), Is.True);
                Assert.Throws<InvalidOperationException>(() => collection.Add(3));
                Assert.Throws<InvalidOperationException>(() => api.Add(3));
                Assert.Throws<InvalidOperationException>(() => api.Remove(1));
                Assert.Throws<InvalidOperationException>(() => set.RemoveWhere(_ => true));
                Assert.Throws<InvalidOperationException>(() => api.UnionWith([3]));
                Assert.Throws<InvalidOperationException>(() => api.ExceptWith([1]));
                Assert.Throws<InvalidOperationException>(() => api.IntersectWith([1]));
                Assert.Throws<InvalidOperationException>(() => api.SymmetricExceptWith([1]));
                Assert.Throws<InvalidOperationException>(() => set.EnsureCapacity(10));
                Assert.Throws<InvalidOperationException>(() => set.TrimExcess());
                Assert.Throws<InvalidOperationException>(() => set.TrimExcess(10));
                Assert.Throws<InvalidOperationException>(() => api.Clear());
                Assert.That(set, Is.EquivalentTo(new[] { 1, 2 }));
            }

            Assert.That(set.Add(3), Is.True);
            Assert.That(set.RemoveWhere(x => x == 1), Is.EqualTo(1));
            api.SymmetricExceptWith(set);
            Assert.That(set, Is.Empty);
        }
    }
}
