using System.Collections.Generic;
using System.Linq;

namespace System.Collections.Lockable
{
    /// <summary>Creates independent, initially writable collections from sequences.</summary>
    public static class Extensions
    {
        /// <summary>Copies the sequence to a linked list in enumeration order.</summary>
        public static LockableLinkedList<T> ToLockableLinkedList<T>(this IEnumerable<T> obj) => new(obj);

        /// <summary>Copies the sequence to a list in enumeration order.</summary>
        public static LockableList<T> ToLockableList<T>(this IEnumerable<T> obj) => new(obj);

        /// <summary>Copies distinct elements, preserving a recognized source set's equality comparer.</summary>
        public static LockableHashSet<T> ToLockableHashSet<T>(this IEnumerable<T> obj) => new(obj);

        /// <summary>Copies distinct elements using the supplied equality comparer.</summary>
        public static LockableHashSet<T> ToLockableHashSet<T>(this IEnumerable<T> obj, IEqualityComparer<T> comparer) => new(obj, comparer);

        /// <summary>Copies the sequence into a queue with the first element at the front.</summary>
        public static LockableQueue<T> ToLockableQueue<T>(this IEnumerable<T> obj) => new(obj);

        /// <summary>Pushes the sequence onto a stack with the last element on top.</summary>
        public static LockableStack<T> ToLockableStack<T>(this IEnumerable<T> obj) => new(obj);

        /// <summary>Copies key/value pairs and preserves the equality comparer of recognized dictionaries.</summary>
        public static LockableDictionary<TKey, TValue> ToLockableDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source)
            where TKey : notnull => new(source);

        /// <summary>Copies key/value pairs with the specified key comparer. Duplicate keys throw.</summary>
        public static LockableDictionary<TKey, TValue> ToLockableDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source, IEqualityComparer<TKey> comparer)
            where TKey : notnull => new(source, comparer);

        /// <summary>Maps each selected key to its source element. Duplicate keys throw.</summary>
        public static LockableDictionary<TKey, TSource> ToLockableDictionary<TSource, TKey>(
            this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey> comparer = null)
            where TKey : notnull
        {
            return source.ToLockableDictionary(keySelector, static item => item, comparer);
        }

        /// <summary>Projects elements to keys and values in one pass. Duplicate keys throw.</summary>
        public static LockableDictionary<TKey, TValue> ToLockableDictionary<TSource, TKey, TValue>(
            this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector, IEqualityComparer<TKey> comparer = null)
            where TKey : notnull
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(keySelector);
            ArgumentNullException.ThrowIfNull(elementSelector);
            return LockableDictionary<TKey, TValue>.Create(source, keySelector, elementSelector, comparer);
        }

        /// <summary>Compatibility overload for plain values. Prefer ToIndexedLockableDictionary for explicit index keys.</summary>
        public static LockableDictionary<int, T> ToLockableDictionary<T>(this IEnumerable<T> obj) => obj.ToIndexedLockableDictionary();

        /// <summary>Maps the first zero-based index of each distinct value to that value. Duplicate values leave gaps.</summary>
        public static LockableDictionary<int, T> ToIndexedLockableDictionary<T>(this IEnumerable<T> source, IEqualityComparer<T> comparer = null)
        {
            ArgumentNullException.ThrowIfNull(source);
            // The input count is only an upper bound when duplicates are present.
            int capacity = source.TryGetNonEnumeratedCount(out int count) ? Math.Min(count, 4096) : 0;
            return new(IndexedValues(source, comparer, capacity), null, capacity);
        }

        private static IEnumerable<KeyValuePair<int, T>> IndexedValues<T>(IEnumerable<T> source, IEqualityComparer<T> comparer, int capacity)
        {
            HashSet<T> seen = new(capacity, comparer);
            int index = 0;
            foreach (T item in source)
            {
                if (seen.Add(item)) yield return new(index, item);
                index++;
            }
        }
    }
}
