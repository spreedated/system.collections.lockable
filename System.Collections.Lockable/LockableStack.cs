using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace System.Collections.Lockable
{
    /// <summary>A last-in, first-out collection with reversible write protection.</summary>
    /// <remarks>Writes throw InvalidOperationException while protected. Reads and enumeration are unsynchronized.</remarks>
    [DebuggerDisplay("Count = {Count}, IsLocked = {IsLocked}")]
    public sealed class LockableStack<T> : ObjectLockWritable, IReadOnlyCollection<T>
    {
        private readonly Stack<T> items;

        /// <summary>Creates an empty, writable collection.</summary>
        public LockableStack() => this.items = new();

        /// <summary>Creates an empty collection with the specified initial capacity.</summary>
        public LockableStack(int capacity) => this.items = new(capacity);

        /// <summary>Pushes the elements in enumeration order, leaving the last one on top.</summary>
        public LockableStack(IEnumerable<T> collection)
        {
            this.items = new(collection.TryGetNonEnumeratedCount(out int count) ? count : 0);
            foreach (var item in collection) this.items.Push(item);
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

        /// <summary>Places an element on top of the stack.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Push(T item)
        {
            using (this.BeginWrite())
            {
                this.items.Push(item);
            }
        }

        /// <summary>Removes and returns the top element.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public T Pop()
        {
            using (this.BeginWrite())
            {
                return this.items.Pop();
            }
        }

        /// <summary>Removes the top element and returns false if the stack is empty.</summary>
        public bool TryPop([MaybeNullWhen(false)] out T result)
        {
            using (this.BeginWrite())
            {
                return this.items.TryPop(out result);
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

        /// <summary>Returns the next element without removing it.</summary>
        public T Peek() => this.items.Peek();

        /// <summary>Reads the next element without removing it and returns false if empty.</summary>
        public bool TryPeek([MaybeNullWhen(false)] out T result) => this.items.TryPeek(out result);

        /// <summary>Returns whether the collection contains the specified element.</summary>
        public bool Contains(T item) => this.items.Contains(item);

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(T[] array, int arrayIndex) => this.items.CopyTo(array, arrayIndex);

        /// <summary>Copies the elements to a new array in enumeration order.</summary>
        public T[] ToArray() => this.items.ToArray();

        /// <summary>Returns an enumerator over the collection. Hold a protection scope to prevent concurrent changes.</summary>
        public Stack<T>.Enumerator GetEnumerator() => this.items.GetEnumerator();
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => this.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
    }
}
