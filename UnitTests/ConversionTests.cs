using NUnit.Framework;
using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.Lockable;
using System.Linq;

namespace UnitTests
{
    [TestFixture]
    public class ConversionTests
    {
        [Test]
        public void DictionaryOverloadPreservesKeysAndComparer()
        {
            Dictionary<string, int> original = new(StringComparer.OrdinalIgnoreCase) { ["One"] = 1 };
            LockableDictionary<string, int> copy = original.ToLockableDictionary();
            original.Clear();
            Assert.That(copy["ONE"], Is.EqualTo(1));
            copy.Lock();
            LockableDictionary<string, int> second = copy.ToLockableDictionary();
            Assert.That(second.IsLocked, Is.False);
            Assert.That(second.ContainsKey("one"), Is.True);
            Assert.That(copy.ToLockableDictionary(StringComparer.Ordinal).ContainsKey("one"), Is.False);
            Assert.That(new LockableDictionary<string, int>(copy).ContainsKey("one"), Is.True);
        }

        [Test]
        public void ComparerIsPreservedThroughEnumerableReferences()
        {
            var comparer = StringComparer.OrdinalIgnoreCase;
            Dictionary<string, int> original = new(comparer) { ["One"] = 1 };
            IEnumerable<KeyValuePair<string, int>>[] sources =
            [
                original, new OrderedDictionary<string, int>(comparer) { ["One"] = 1 },
                new ConcurrentDictionary<string, int>(original, comparer), original.ToFrozenDictionary(comparer),
                original.ToImmutableDictionary(comparer)
            ];
            foreach (var source in sources)
            {
                LockableDictionary<string, int> copy = source.ToLockableDictionary();
                Assert.That(copy["one"], Is.EqualTo(1));
            }
        }

        [Test]
        public void SelectorsProjectValuesOnceAndRejectDuplicateKeys()
        {
            var users = new[] { (Id: 7, Name: "Anna"), (Id: 9, Name: "Ben") };
            int calls = 0;
            var byId = users.ToLockableDictionary(user => user.Id);
            var byName = users.ToLockableDictionary(user => user.Name, user =>
            {
                calls++;
                return user.Id;
            }, StringComparer.OrdinalIgnoreCase);
            Assert.That(calls, Is.EqualTo(2));
            Assert.That(byId[7], Is.EqualTo(users[0]));
            Assert.That(byName["BEN"], Is.EqualTo(9));
            Assert.Throws<ArgumentException>(() => new[] { "A", "a" }.ToLockableDictionary(x => x, StringComparer.OrdinalIgnoreCase));
            Assert.Throws<ArgumentNullException>(() => users.ToLockableDictionary(x => x.Id, (Func<(int Id, string Name), string>)null));
            Assert.Throws<ArgumentNullException>(() => users.ToLockableDictionary((Func<(int Id, string Name), int>)null));
        }

        [Test]
        public void ExplicitIndexedConversionPreservesGaps()
        {
            var result = new[] { "A", "a", "B", null, null }.ToIndexedLockableDictionary(StringComparer.OrdinalIgnoreCase);
            Assert.That(result.Keys, Is.EquivalentTo(new[] { 0, 2, 3 }));
            Assert.That(result[0], Is.EqualTo("A"));
            Assert.That(result[3], Is.Null);
        }

        [Test]
        public void SetConversionsPreserveOrOverrideEquality()
        {
            var comparer = StringComparer.OrdinalIgnoreCase;
            var values = new[] { "A", "a" };
            var set = values.ToLockableHashSet(comparer);
            Assert.That(set.Count, Is.EqualTo(1));
            Assert.That(set.ToLockableHashSet().Contains("a"), Is.True);
            Assert.That(set.ToLockableHashSet(StringComparer.Ordinal).Contains("a"), Is.False);
            Assert.That(values.ToHashSet(comparer).ToLockableHashSet().Add("a"), Is.False);
            Assert.That(values.ToFrozenSet(comparer).ToLockableHashSet().Add("a"), Is.False);
            Assert.That(values.ToImmutableHashSet(comparer).ToLockableHashSet().Add("a"), Is.False);
        }

        [Test]
        public void NullSequencesAreRejectedConsistently()
        {
            IEnumerable<string> source = null;
            IEnumerable<KeyValuePair<int, string>> pairs = null;
            Assert.Throws<ArgumentNullException>(() => source.ToLockableList());
            Assert.Throws<ArgumentNullException>(() => source.ToLockableLinkedList());
            Assert.Throws<ArgumentNullException>(() => source.ToLockableQueue());
            Assert.Throws<ArgumentNullException>(() => source.ToLockableStack());
            Assert.Throws<ArgumentNullException>(() => source.ToLockableHashSet());
            Assert.Throws<ArgumentNullException>(() => source.ToIndexedLockableDictionary());
            Assert.Throws<ArgumentNullException>(() => pairs.ToLockableDictionary());
        }

        [Test]
        public void InvalidOrProtectedInsertsNeverReadTheInput()
        {
            int calls = 0;
            IEnumerable<int> Source()
            {
                calls++;
                yield return 2;
                throw new FormatException();
            }

            LockableList<int> list = new() { 1 };
            Assert.Throws<ArgumentOutOfRangeException>(() => list.InsertRange(-1, Source()));
            Assert.Throws<ArgumentOutOfRangeException>(() => list.InsertRange(2, Source()));
            using (list.AcquireWriteProtection())
            {
                Assert.Throws<InvalidOperationException>(() => list.AddRange(Source()));
                Assert.Throws<InvalidOperationException>(() => list.InsertRange(0, Source()));
            }

            Assert.That(calls, Is.Zero);
            Assert.Throws<FormatException>(() => list.InsertRange(0, Source()));
            Assert.Throws<FormatException>(() => list.AddRange(Source()));
            Assert.That(list, Is.EqualTo(new[] { 1 }));
            list.InsertRange(1, new List<int> { 2, 3 });
            list.AddRange(new[] { 4 });
            Assert.That(list, Is.EqualTo(new[] { 1, 2, 3, 4 }));
        }

        [Test]
        public void SnapshotIsIndependentOfLaterChanges()
        {
            LockableList<string> list = new() { "Hello" };
            ImmutableArray<string> snapshot;
            using (list.AcquireWriteProtection())
            {
                snapshot = list.ToImmutableArray();
            }

            list.Clear();
            Assert.That(snapshot, Is.EqualTo(new[] { "Hello" }));
        }
    }
}
