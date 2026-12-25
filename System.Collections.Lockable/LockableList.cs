using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;

namespace System.Collections.Lockable
{
    /// <summary>An indexed list with reversible write protection.</summary>
    /// <remarks>Writes throw InvalidOperationException while protected. Reads and enumeration are unsynchronized.</remarks>
    [DebuggerDisplay("Count = {Count}, IsLocked = {IsLocked}")]
    public sealed class LockableList<T> : ObjectLockWritable, IList<T>, IReadOnlyList<T>
    {
        private readonly List<T> items;

        /// <summary>Creates an empty, writable collection.</summary>
        public LockableList() => this.items = [];

        /// <summary>Creates an empty collection with the specified initial capacity.</summary>
        public LockableList(int capacity) => this.items = [with(capacity)];

        /// <summary>Copies the sequence in enumeration order to a writable collection.</summary>
        public LockableList(IEnumerable<T> collection)
        {
            if (GetDirectSource(collection) is { } source)
            {
                this.items = new(source);
                return;
            }

            this.items = new(collection.TryGetNonEnumeratedCount(out int count) ? count : 0);
            foreach (var item in collection) this.items.Add(item);
        }

        /// <summary>Gets the number of elements in the collection.</summary>
        public int Count
        {
            get
            {
                return this.items.Count;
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

        /// <summary>Gets or sets the number of elements that fit without resizing.</summary>
        /// <exception cref="InvalidOperationException">A write was attempted while protected.</exception>
        public int Capacity
        {
            get
            {
                return this.items.Capacity;
            }
            set
            {
                using (this.BeginWrite())
                {
                    this.items.Capacity = value;
                }
            }
        }

        /// <summary>Gets or replaces the element at the given zero-based index.</summary>
        /// <exception cref="InvalidOperationException">A write was attempted while protected.</exception>
        public T this[int index]
        {
            get
            {
                return this.items[index];
            }
            set
            {
                using (this.BeginWrite())
                {
                    this.items[index] = value;
                }
            }
        }

        /// <summary>Appends an element.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Add(T item)
        {
            using (this.BeginWrite())
            {
                this.items.Add(item);
            }
        }

        /// <summary>Appends a sequence in enumeration order. The source may be this list.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void AddRange(IEnumerable<T> collection)
        {
            using (this.BeginWrite())
            {
                this.items.AddRange(GetDirectSource(collection) ?? collection.ToArray());
            }
        }

        /// <summary>Inserts an element at the given zero-based index.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Insert(int index, T item)
        {
            using (this.BeginWrite())
            {
                this.items.Insert(index, item);
            }
        }

        /// <summary>Inserts a sequence at a valid zero-based index. The source may be this list.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void InsertRange(int index, IEnumerable<T> collection)
        {
            using (this.BeginWrite())
            {
                ArgumentNullException.ThrowIfNull(collection);
                ArgumentOutOfRangeException.ThrowIfNegative(index);
                ArgumentOutOfRangeException.ThrowIfGreaterThan(index, this.Count);
                this.items.InsertRange(index, GetDirectSource(collection) ?? collection.ToArray());
            }
        }

        private static IEnumerable<T> GetDirectSource(IEnumerable<T> collection)
        {
            ArgumentNullException.ThrowIfNull(collection);
            // Snapshot arbitrary iterators before modifying the list. Only trusted sources may copy into its backing array.
            if (collection is LockableList<T> list) return list.items;
            if (collection is T[] || collection.GetType() == typeof(List<T>)) return collection;
            return null;
        }

        /// <summary>Removes the first matching element and returns whether a match was found.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public bool Remove(T item)
        {
            using (this.BeginWrite())
            {
                return this.items.Remove(item);
            }
        }

        /// <summary>Removes matching elements and returns the number removed.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public int RemoveAll(Predicate<T> match)
        {
            using (this.BeginWrite())
            {
                return this.items.RemoveAll(match);
            }
        }

        /// <summary>Removes the element at the given zero-based index.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void RemoveAt(int index)
        {
            using (this.BeginWrite())
            {
                this.items.RemoveAt(index);
            }
        }

        /// <summary>Removes the specified range of elements.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void RemoveRange(int index, int count)
        {
            using (this.BeginWrite())
            {
                this.items.RemoveRange(index, count);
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

        /// <summary>Reverses the elements in place.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Reverse()
        {
            using (this.BeginWrite())
            {
                this.items.Reverse();
            }
        }

        /// <summary>Reverses the specified range in place.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Reverse(int index, int count)
        {
            using (this.BeginWrite())
            {
                this.items.Reverse(index, count);
            }
        }

        /// <summary>Sorts the elements in place.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Sort()
        {
            using (this.BeginWrite())
            {
                this.items.Sort();
            }
        }

        /// <summary>Sorts the elements in place.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Sort(IComparer<T> comparer)
        {
            using (this.BeginWrite())
            {
                this.items.Sort(comparer);
            }
        }

        /// <summary>Sorts the elements in place.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Sort(Comparison<T> comparison)
        {
            using (this.BeginWrite())
            {
                this.items.Sort(comparison);
            }
        }

        /// <summary>Sorts the specified range in place.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Sort(int index, int count, IComparer<T> comparer)
        {
            using (this.BeginWrite())
            {
                this.items.Sort(index, count, comparer);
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

        /// <summary>Returns whether the collection contains the specified element.</summary>
        public bool Contains(T item) => this.items.Contains(item);

        /// <summary>Returns the first matching index in the search range, or -1.</summary>
        public int IndexOf(T item) => this.items.IndexOf(item);

        /// <summary>Returns the first matching index in the search range, or -1.</summary>
        public int IndexOf(T item, int index) => this.items.IndexOf(item, index);

        /// <summary>Returns the first matching index in the search range, or -1.</summary>
        public int IndexOf(T item, int index, int count) => this.items.IndexOf(item, index, count);

        /// <summary>Returns the last matching index in the search range, or -1.</summary>
        public int LastIndexOf(T item) => this.items.LastIndexOf(item);

        /// <summary>Returns the last matching index in the search range, or -1.</summary>
        public int LastIndexOf(T item, int index) => this.items.LastIndexOf(item, index);

        /// <summary>Returns the last matching index in the search range, or -1.</summary>
        public int LastIndexOf(T item, int index, int count) => this.items.LastIndexOf(item, index, count);

        /// <summary>Searches sorted elements and returns the index or the bitwise complement of the insertion index.</summary>
        public int BinarySearch(T item) => this.items.BinarySearch(item);

        /// <summary>Searches sorted elements and returns the index or the bitwise complement of the insertion index.</summary>
        public int BinarySearch(T item, IComparer<T> comparer) => this.items.BinarySearch(item, comparer);

        /// <summary>Searches sorted elements and returns the index or the bitwise complement of the insertion index.</summary>
        public int BinarySearch(int index, int count, T item, IComparer<T> comparer) => this.items.BinarySearch(index, count, item, comparer);

        /// <summary>Returns whether any element satisfies the predicate.</summary>
        public bool Exists(Predicate<T> match) => this.items.Exists(match);

        /// <summary>Returns the first matching element, or the default value if none matches.</summary>
        public T Find(Predicate<T> match) => this.items.Find(match);

        /// <summary>Returns the last matching element, or the default value if none matches.</summary>
        public T FindLast(Predicate<T> match) => this.items.FindLast(match);

        /// <summary>Copies all matching elements to a new list.</summary>
        public List<T> FindAll(Predicate<T> match) => this.items.FindAll(match);

        /// <summary>Returns the first index satisfying the predicate, or -1.</summary>
        public int FindIndex(Predicate<T> match) => this.items.FindIndex(match);

        /// <summary>Returns the first index satisfying the predicate, or -1.</summary>
        public int FindIndex(int startIndex, Predicate<T> match) => this.items.FindIndex(startIndex, match);

        /// <summary>Returns the first index satisfying the predicate, or -1.</summary>
        public int FindIndex(int startIndex, int count, Predicate<T> match) => this.items.FindIndex(startIndex, count, match);

        /// <summary>Returns the last index satisfying the predicate, or -1.</summary>
        public int FindLastIndex(Predicate<T> match) => this.items.FindLastIndex(match);

        /// <summary>Returns the last index satisfying the predicate, or -1.</summary>
        public int FindLastIndex(int startIndex, Predicate<T> match) => this.items.FindLastIndex(startIndex, match);

        /// <summary>Returns the last index satisfying the predicate, or -1.</summary>
        public int FindLastIndex(int startIndex, int count, Predicate<T> match) => this.items.FindLastIndex(startIndex, count, match);

        /// <summary>Returns whether all elements satisfy the predicate.</summary>
        public bool TrueForAll(Predicate<T> match) => this.items.TrueForAll(match);

        /// <summary>Invokes the action for each element in order.</summary>
        public void ForEach(Action<T> action) => this.items.ForEach(action);

        /// <summary>Copies the specified range to a new list.</summary>
        public List<T> GetRange(int index, int count) => this.items.GetRange(index, count);

        /// <summary>Copies the requested slice to a new list.</summary>
        public List<T> Slice(int start, int length) => this.items.Slice(start, length);

        /// <summary>Returns a new list of the converted elements.</summary>
        public List<TOutput> ConvertAll<TOutput>(Converter<T, TOutput> converter) => this.items.ConvertAll(converter);

        /// <summary>Returns a read-only view that reflects subsequent changes to this list.</summary>
        public ReadOnlyCollection<T> AsReadOnly() => new(this);

        /// <summary>Copies the elements to a new array in enumeration order.</summary>
        public T[] ToArray() => this.items.ToArray();

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(T[] array) => this.items.CopyTo(array);

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(T[] array, int arrayIndex) => this.items.CopyTo(array, arrayIndex);

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(int index, T[] array, int arrayIndex, int count) => this.items.CopyTo(index, array, arrayIndex, count);

        /// <summary>Returns an enumerator over the collection. Hold a protection scope to prevent concurrent changes.</summary>
        public List<T>.Enumerator GetEnumerator() => this.items.GetEnumerator();
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => this.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
    }
}
