using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace System.Collections.Lockable
{
    /// <summary>A set of distinct elements with reversible write protection.</summary>
    /// <remarks>Writes throw InvalidOperationException while protected. Reads and enumeration are unsynchronized.</remarks>
    [DebuggerDisplay("Count = {Count}, IsLocked = {IsLocked}")]
    public sealed class LockableHashSet<T> : ObjectLockWritable, ISet<T>, IReadOnlySet<T>
    {
        private readonly HashSet<T> items;

        /// <summary>Creates an empty, writable collection.</summary>
        public LockableHashSet() => this.items = new();

        /// <summary>Creates an empty collection with the specified equality comparer.</summary>
        public LockableHashSet(IEqualityComparer<T> comparer) => this.items = new(comparer);

        /// <summary>Creates an empty collection with the specified initial capacity.</summary>
        public LockableHashSet(int capacity, IEqualityComparer<T> comparer = null) => this.items = new(capacity, comparer);

        /// <summary>Copies unique values, using the source set comparer when recognized unless one is supplied.</summary>
        public LockableHashSet(IEnumerable<T> collection, IEqualityComparer<T> comparer = null)
        {
            comparer ??= collection switch
            {
                HashSet<T> set => set.Comparer,
                LockableHashSet<T> set => set.Comparer,
                FrozenSet<T> set => set.Comparer,
                ImmutableHashSet<T> set => set.KeyComparer,
                _ => null
            };
            this.items = new(collection, comparer);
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
        public IEqualityComparer<T> Comparer
        {
            get
            {
                return this.items.Comparer;
            }
        }

        void ICollection<T>.Add(T item) => this.Add(item);

        /// <summary>Adds the element and returns whether it was new to the set.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public bool Add(T item)
        {
            using (this.BeginWrite())
            {
                return this.items.Add(item);
            }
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
        public int RemoveWhere(Predicate<T> match)
        {
            using (this.BeginWrite())
            {
                return this.items.RemoveWhere(match);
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

        /// <summary>Adds all elements from the other sequence.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void UnionWith(IEnumerable<T> other)
        {
            using (this.BeginWrite())
            {
                this.items.UnionWith(ReferenceEquals(other, this) ? this.items : other);
            }
        }

        /// <summary>Retains only elements present in the other sequence.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void IntersectWith(IEnumerable<T> other)
        {
            using (this.BeginWrite())
            {
                this.items.IntersectWith(ReferenceEquals(other, this) ? this.items : other);
            }
        }

        /// <summary>Removes all elements present in the other sequence.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void ExceptWith(IEnumerable<T> other)
        {
            using (this.BeginWrite())
            {
                this.items.ExceptWith(ReferenceEquals(other, this) ? this.items : other);
            }
        }

        /// <summary>Keeps elements present in exactly one of the two sets.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void SymmetricExceptWith(IEnumerable<T> other)
        {
            using (this.BeginWrite())
            {
                this.items.SymmetricExceptWith(ReferenceEquals(other, this) ? this.items : other);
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

        /// <summary>Returns whether the collection contains the specified element.</summary>
        public bool Contains(T item) => this.items.Contains(item);

        /// <summary>Retrieves the equal element stored in this set and returns whether it was found.</summary>
        public bool TryGetValue(T equalValue, [MaybeNullWhen(false)] out T actualValue) => this.items.TryGetValue(equalValue, out actualValue);

        /// <summary>Returns whether both sets contain exactly the same distinct elements.</summary>
        public bool SetEquals(IEnumerable<T> other) => this.items.SetEquals(other);

        /// <summary>Returns whether all elements occur in the other sequence.</summary>
        public bool IsSubsetOf(IEnumerable<T> other) => this.items.IsSubsetOf(other);

        /// <summary>Returns whether this set is a subset with fewer distinct elements.</summary>
        public bool IsProperSubsetOf(IEnumerable<T> other) => this.items.IsProperSubsetOf(other);

        /// <summary>Returns whether this set contains every element in the other sequence.</summary>
        public bool IsSupersetOf(IEnumerable<T> other) => this.items.IsSupersetOf(other);

        /// <summary>Returns whether this set is a superset with more distinct elements.</summary>
        public bool IsProperSupersetOf(IEnumerable<T> other) => this.items.IsProperSupersetOf(other);

        /// <summary>Returns whether the sequences share an element.</summary>
        public bool Overlaps(IEnumerable<T> other) => this.items.Overlaps(other);

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(T[] array) => this.items.CopyTo(array);

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(T[] array, int arrayIndex) => this.items.CopyTo(array, arrayIndex);

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(T[] array, int arrayIndex, int count) => this.items.CopyTo(array, arrayIndex, count);

        /// <summary>Returns an enumerator over the collection. Hold a protection scope to prevent concurrent changes.</summary>
        public HashSet<T>.Enumerator GetEnumerator() => this.items.GetEnumerator();
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => this.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
    }
}
