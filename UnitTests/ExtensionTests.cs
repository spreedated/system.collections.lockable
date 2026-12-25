using NUnit.Framework;
using System.Collections.Generic;
using System.Collections.Lockable;
using System.Linq;

namespace UnitTests
{
    [TestFixture]
    public class ExtensionTests
    {
        private static readonly string[] Values = ["Hello", "World", "!"];

        [Test]
        public void ListCopiesTheSource()
        {
            var source = new List<string>(Values);
            var list = source.ToLockableList();
            list.Lock();
            source.Clear();
            Assert.That(list, Is.EqualTo(Values));
        }

        [Test]
        public void HashSetKeepsDistinctValues()
        {
            Assert.That(Values.Append("Hello").ToLockableHashSet(), Is.EquivalentTo(Values));
        }

        [Test]
        public void LinkedListEnumeratesOnceAndPreservesOrder()
        {
            int passes = 0;
            IEnumerable<string> Source()
            {
                passes++;
                foreach (var value in Values) yield return value;
            }

            var list = Source().ToLockableLinkedList();
            Assert.That(passes, Is.EqualTo(1));
            Assert.That(list, Is.EqualTo(Values));
            Assert.That(list.First.Value, Is.EqualTo(Values[0]));
            Assert.That(list.Last.Value, Is.EqualTo(Values[^1]));
        }

        [Test]
        public void EmptyLinkedListHasNoNodes()
        {
            var list = Enumerable.Empty<string>().ToLockableLinkedList();
            Assert.That(list, Is.Empty);
            Assert.That(list.First, Is.Null);
            Assert.That(list.Last, Is.Null);
        }

        [Test]
        public void QueuePreservesInputOrder()
        {
            var queue = Values.ToLockableQueue();
            Assert.That(queue, Is.EqualTo(Values));
            foreach (var value in Values) Assert.That(queue.Dequeue(), Is.EqualTo(value));
        }

        [Test]
        public void StackReversesInputOrder()
        {
            var stack = Values.ToLockableStack();
            Assert.That(stack, Is.EqualTo(Values.Reverse()));
            foreach (var value in Values.Reverse()) Assert.That(stack.Pop(), Is.EqualTo(value));
        }

        [Test]
        public void DictionaryUsesOriginalIndicesOfDistinctValuesIncludingNull()
        {
            var dictionary = new[] { "one", null, "one", "two", null }.ToLockableDictionary();
            Assert.That(dictionary.Count, Is.EqualTo(3));
            Assert.That(dictionary[0], Is.EqualTo("one"));
            Assert.That(dictionary[1], Is.Null);
            Assert.That(dictionary[3], Is.EqualTo("two"));
        }
    }
}
