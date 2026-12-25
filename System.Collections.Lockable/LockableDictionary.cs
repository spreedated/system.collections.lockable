using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace System.Collections.Lockable
{
    /// <summary>A key/value collection with reversible write protection.</summary>
    /// <remarks>Writes throw InvalidOperationException while protected. Reads and enumeration are unsynchronized.</remarks>
    [DebuggerDisplay("Count = {Count}, IsLocked = {IsLocked}")]
    public sealed class LockableDictionary<TKey, TValue> : ObjectLockWritable, IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>
        where TKey : notnull
    {
        private readonly Dictionary<TKey, TValue> items;

        private ICollection<KeyValuePair<TKey, TValue>> Entries
        {
            get
            {
                return this.items;
            }
        }

        /// <summary>Creates an empty, writable collection.</summary>
        public LockableDictionary() : this(0, null) { }

        /// <summary>Creates an empty collection with the specified equality comparer.</summary>
        public LockableDictionary(IEqualityComparer<TKey> comparer) : this(0, comparer) { }

        /// <summary>Creates an empty collection with the specified initial capacity.</summary>
        public LockableDictionary(int capacity, IEqualityComparer<TKey> comparer = null)
        {
            this.items = new(capacity, comparer);
            this.Keys = new ReadOnlyView<TKey>(this.items.Keys);
            this.Values = new ReadOnlyView<TValue>(this.items.Values);
        }

        /// <summary>Copies key/value pairs. Without an explicit comparer, recognized dictionary comparers are preserved.</summary>
        public LockableDictionary(IEnumerable<KeyValuePair<TKey, TValue>> collection, IEqualityComparer<TKey> comparer = null)
            : this(collection, comparer ?? GetSourceComparer(collection), collection.TryGetNonEnumeratedCount(out int count) ? count : 0)
        {
        }

        internal LockableDictionary(IEnumerable<KeyValuePair<TKey, TValue>> source, IEqualityComparer<TKey> comparer, int capacity)
            : this(capacity, comparer)
        {
            foreach (var pair in source) this.items.Add(pair.Key, pair.Value);
        }

        private static IEqualityComparer<TKey> GetSourceComparer(IEnumerable<KeyValuePair<TKey, TValue>> source)
        {
            return source switch
            {
                Dictionary<TKey, TValue> dictionary => dictionary.Comparer,
                LockableDictionary<TKey, TValue> dictionary => dictionary.Comparer,
                OrderedDictionary<TKey, TValue> dictionary => dictionary.Comparer,
                ConcurrentDictionary<TKey, TValue> dictionary => dictionary.Comparer,
                FrozenDictionary<TKey, TValue> dictionary => dictionary.Comparer,
                ImmutableDictionary<TKey, TValue> dictionary => dictionary.KeyComparer,
                _ => null
            };
        }

        internal static LockableDictionary<TKey, TValue> Create<TSource>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector,
            Func<TSource, TValue> elementSelector, IEqualityComparer<TKey> comparer)
        {
            LockableDictionary<TKey, TValue> result = new(source.TryGetNonEnumeratedCount(out int count) ? count : 0, comparer);
            foreach (TSource item in source) result.items.Add(keySelector(item), elementSelector(item));
            return result;
        }

        /// <summary>Gets the number of elements in the collection.</summary>
        public int Count
        {
            get
            {
                return this.items.Count;
            }
        }

        /// <summary>Gets the number of elements that fit without resizing.</summary>
        public int Capacity
        {
            get
            {
                return this.items.Capacity;
            }
        }

        /// <summary>Gets whether the collection currently rejects writes.</summary>
        public bool IsReadOnly
        {
            get
            {
                return this.IsLocked;
            }
        }

        /// <summary>Gets the equality comparer used for lookups.</summary>
        public IEqualityComparer<TKey> Comparer
        {
            get
            {
                return this.items.Comparer;
            }
        }

        /// <summary>Gets a live, read-only view of the keys.</summary>
        public ICollection<TKey> Keys { get; }
        /// <summary>Gets a live, read-only view of the values.</summary>
        public ICollection<TValue> Values { get; }

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys
        {
            get
            {
                return this.Keys;
            }
        }

        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values
        {
            get
            {
                return this.Values;
            }
        }

        /// <summary>Gets a mapped value or adds or replaces a mapping. A missing key throws on read.</summary>
        /// <exception cref="InvalidOperationException">A write was attempted while protected.</exception>
        public TValue this[TKey key]
        {
            get
            {
                return this.items[key];
            }
            set
            {
                using (this.BeginWrite())
                {
                    this.items[key] = value;
                }
            }
        }

        void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => this.Add(item.Key, item.Value);

        bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
        {
            using (this.BeginWrite())
            {
                return this.Entries.Remove(item);
            }
        }

        /// <summary>Adds a mapping. A duplicate key throws ArgumentException.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Add(TKey key, TValue value)
        {
            using (this.BeginWrite())
            {
                this.items.Add(key, value);
            }
        }

        /// <summary>Adds a new mapping and returns false if the key already exists.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public bool TryAdd(TKey key, TValue value)
        {
            using (this.BeginWrite())
            {
                return this.items.TryAdd(key, value);
            }
        }

        /// <summary>Removes a mapping and returns whether the key was found.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public bool Remove(TKey key)
        {
            using (this.BeginWrite())
            {
                return this.items.Remove(key);
            }
        }

        /// <summary>Removes a mapping, returning its value and whether the key was found.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public bool Remove(TKey key, [MaybeNullWhen(false)] out TValue value)
        {
            using (this.BeginWrite())
            {
                return this.items.Remove(key, out value);
            }
        }

        /// <summary>Removes all elements.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Clear()
        {
            using (this.BeginWrite())
            {
                this.items.Clear();
            }
        }

        /// <summary>Ensures room for at least the requested number of elements and returns the resulting capacity.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public int EnsureCapacity(int capacity)
        {
            using (this.BeginWrite())
            {
                return this.items.EnsureCapacity(capacity);
            }
        }

        /// <summary>Reduces unused storage when possible.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void TrimExcess()
        {
            using (this.BeginWrite())
            {
                this.items.TrimExcess();
            }
        }

        /// <summary>Reduces unused storage when possible.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void TrimExcess(int capacity)
        {
            using (this.BeginWrite())
            {
                this.items.TrimExcess(capacity);
            }
        }

        /// <summary>Returns whether the key has a mapping.</summary>
        public bool ContainsKey(TKey key) => this.items.ContainsKey(key);

        /// <summary>Returns whether a mapping has the specified value.</summary>
        public bool ContainsValue(TValue value) => this.items.ContainsValue(value);

        /// <summary>Retrieves the value for the key and returns whether it was found.</summary>
        public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value) => this.items.TryGetValue(key, out value);

        /// <summary>Returns whether the key and value match an existing mapping.</summary>
        public bool Contains(KeyValuePair<TKey, TValue> item) => this.Entries.Contains(item);

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) => this.Entries.CopyTo(array, arrayIndex);

        /// <summary>Returns an enumerator over the collection. Hold a protection scope to prevent concurrent changes.</summary>
        public Dictionary<TKey, TValue>.Enumerator GetEnumerator() => this.items.GetEnumerator();
        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() => this.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();

        // Keep the backing dictionary private even through the non-generic ICollection.SyncRoot on its views.
        private sealed class ReadOnlyView<T>(ICollection<T> source) : ICollection<T>, IReadOnlyCollection<T>
        {
            public int Count
            {
                get
                {
                    return source.Count;
                }
            }

            public bool IsReadOnly
            {
                get
                {
                    return true;
                }
            }

            public bool Contains(T item) => source.Contains(item);
            public void CopyTo(T[] array, int arrayIndex) => source.CopyTo(array, arrayIndex);
            public IEnumerator<T> GetEnumerator() => source.GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
            void ICollection<T>.Add(T item) => throw new NotSupportedException();
            bool ICollection<T>.Remove(T item) => throw new NotSupportedException();
            void ICollection<T>.Clear() => throw new NotSupportedException();
        }
    }
}
