using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace System.Collections.Lockable
{
    /// <summary>A first-in, first-out collection with reversible write protection.</summary>
    /// <remarks>Writes throw InvalidOperationException while protected. Reads and enumeration are unsynchronized.</remarks>
    [DebuggerDisplay("Count = {Count}, IsLocked = {IsLocked}")]
    public sealed class LockableQueue<T> : ObjectLockWritable, IReadOnlyCollection<T>
    {
        private readonly Queue<T> items;

        /// <summary>Creates an empty, writable collection.</summary>
        public LockableQueue() => this.items = new();

        /// <summary>Creates an empty collection with the specified initial capacity.</summary>
        public LockableQueue(int capacity) => this.items = new(capacity);

        /// <summary>Copies the sequence in enumeration order to a writable collection.</summary>
        public LockableQueue(IEnumerable<T> collection)
        {
            this.items = new(collection.TryGetNonEnumeratedCount(out int count) ? count : 0);
            foreach (var item in collection) this.items.Enqueue(item);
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

        /// <summary>Adds an element to the back of the queue.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Enqueue(T item)
        {
            using (this.BeginWrite())
            {
                this.items.Enqueue(item);
            }
        }

        /// <summary>Removes and returns the front element.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public T Dequeue()
        {
            using (this.BeginWrite())
            {
                return this.items.Dequeue();
            }
        }

        /// <summary>Removes the front element and returns false if the queue is empty.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public bool TryDequeue([MaybeNullWhen(false)] out T result)
        {
            using (this.BeginWrite())
            {
                return this.items.TryDequeue(out result);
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
        public Queue<T>.Enumerator GetEnumerator() => this.items.GetEnumerator();
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => this.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
    }
}
