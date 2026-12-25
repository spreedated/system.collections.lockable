using System.Collections.Generic;
using System.Diagnostics;

namespace System.Collections.Lockable
{
    /// <summary>A doubly linked list whose nodes respect the current write protection.</summary>
    /// <remarks>Writes throw InvalidOperationException while protected. Reads and enumeration are unsynchronized.</remarks>
    [DebuggerDisplay("Count = {Count}, IsLocked = {IsLocked}")]
    public sealed class LockableLinkedList<T> : ObjectLockWritable, ICollection<T>, IReadOnlyCollection<T>
    {
        // Use the framework's node membership for navigation, removal and transfers between lists.
        internal sealed class Storage(LockableLinkedList<T> owner) : LinkedList<LockableLinkedListNode<T>>
        {
            internal LockableLinkedList<T> Owner
            {
                get
                {
                    return owner;
                }
            }
        }

        private readonly Storage items;

        /// <summary>Creates an empty, writable collection.</summary>
        public LockableLinkedList() => this.items = new(this);

        /// <summary>Copies the sequence in enumeration order to a writable collection.</summary>
        public LockableLinkedList(IEnumerable<T> collection) : this()
        {
            ArgumentNullException.ThrowIfNull(collection);
            foreach (var value in collection) this.items.AddLast(new LockableLinkedListNode<T>(value).Link);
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

        /// <summary>Gets the first node, or null if the list is empty.</summary>
        public LockableLinkedListNode<T> First
        {
            get
            {
                return this.items.First?.Value;
            }
        }

        /// <summary>Gets the last node, or null if the list is empty.</summary>
        public LockableLinkedListNode<T> Last
        {
            get
            {
                return this.items.Last?.Value;
            }
        }

        void ICollection<T>.Add(T item) => this.AddLast(item);

        internal void SetValue(LockableLinkedListNode<T> node, T value)
        {
            using (this.BeginWrite())
            {
                if (node.List != this) throw new InvalidOperationException("The node no longer belongs to this list.");
                node.Item = value;
            }
        }

        /// <summary>Inserts a node at the beginning of the list.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public LockableLinkedListNode<T> AddFirst(T value)
        {
            var newNode = new LockableLinkedListNode<T>(value);
            this.AddFirst(newNode);
            return newNode;
        }

        /// <summary>Inserts a node at the beginning of the list.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void AddFirst(LockableLinkedListNode<T> newNode)
        {
            using (this.BeginWrite())
            {
                ArgumentNullException.ThrowIfNull(newNode);
                this.items.AddFirst(newNode.Link);
            }
        }

        /// <summary>Inserts a node at the end of the list.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public LockableLinkedListNode<T> AddLast(T value)
        {
            var newNode = new LockableLinkedListNode<T>(value);
            this.AddLast(newNode);
            return newNode;
        }

        /// <summary>Inserts a node at the end of the list.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void AddLast(LockableLinkedListNode<T> newNode)
        {
            using (this.BeginWrite())
            {
                ArgumentNullException.ThrowIfNull(newNode);
                this.items.AddLast(newNode.Link);
            }
        }

        /// <summary>Inserts a node immediately before the specified node.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public LockableLinkedListNode<T> AddBefore(LockableLinkedListNode<T> node, T value)
        {
            var newNode = new LockableLinkedListNode<T>(value);
            this.AddBefore(node, newNode);
            return newNode;
        }

        /// <summary>Inserts a node immediately before the specified node.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void AddBefore(LockableLinkedListNode<T> node, LockableLinkedListNode<T> newNode)
        {
            using (this.BeginWrite())
            {
                ArgumentNullException.ThrowIfNull(node);
                ArgumentNullException.ThrowIfNull(newNode);
                this.items.AddBefore(node.Link, newNode.Link);
            }
        }

        /// <summary>Inserts a node immediately after the specified node.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public LockableLinkedListNode<T> AddAfter(LockableLinkedListNode<T> node, T value)
        {
            var newNode = new LockableLinkedListNode<T>(value);
            this.AddAfter(node, newNode);
            return newNode;
        }

        /// <summary>Inserts a node immediately after the specified node.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void AddAfter(LockableLinkedListNode<T> node, LockableLinkedListNode<T> newNode)
        {
            using (this.BeginWrite())
            {
                ArgumentNullException.ThrowIfNull(node);
                ArgumentNullException.ThrowIfNull(newNode);
                this.items.AddAfter(node.Link, newNode.Link);
            }
        }

        /// <summary>Removes the first matching element and returns whether a match was found.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public bool Remove(T value)
        {
            using (this.BeginWrite())
            {
                var node = this.Find(value);
                if (node == null) return false;

                this.items.Remove(node.Link);
                return true;
            }
        }

        /// <summary>Detaches the specified node from this list.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void Remove(LockableLinkedListNode<T> node)
        {
            using (this.BeginWrite())
            {
                ArgumentNullException.ThrowIfNull(node);
                this.items.Remove(node.Link);
            }
        }

        /// <summary>Removes the first node.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void RemoveFirst()
        {
            using (this.BeginWrite())
            {
                this.items.RemoveFirst();
            }
        }

        /// <summary>Removes the last node.</summary>
        /// <exception cref="InvalidOperationException">The collection is write-protected.</exception>
        public void RemoveLast()
        {
            using (this.BeginWrite())
            {
                this.items.RemoveLast();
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

        /// <summary>Returns whether the collection contains the specified element.</summary>
        public bool Contains(T item) => this.Find(item) != null;

        /// <summary>Returns the first matching node, or null.</summary>
        public LockableLinkedListNode<T> Find(T value)
        {
            for (var node = this.First; node != null; node = node.Next)
            {
                if (EqualityComparer<T>.Default.Equals(node.Value, value)) return node;
            }
            return null;
        }

        /// <summary>Returns the last matching node, or null.</summary>
        public LockableLinkedListNode<T> FindLast(T value)
        {
            for (var node = this.Last; node != null; node = node.Previous)
            {
                if (EqualityComparer<T>.Default.Equals(node.Value, value)) return node;
            }
            return null;
        }

        /// <summary>Copies elements to the destination array in enumeration order.</summary>
        public void CopyTo(T[] array, int arrayIndex)
        {
            ArgumentNullException.ThrowIfNull(array);
            ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length);
            if (array.Length - arrayIndex < this.Count) throw new ArgumentException("Insufficient destination space.", nameof(array));

            foreach (var node in this.items) array[arrayIndex++] = node.Value;
        }

        /// <summary>Returns an enumerator over the collection. Hold a protection scope to prevent concurrent changes.</summary>
        public Enumerator GetEnumerator() => new(this.items);

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => this.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();

        /// <summary>Enumerates values in node order without allocating an iterator for direct foreach loops.</summary>
        public struct Enumerator : IEnumerator<T>
        {
            private LinkedList<LockableLinkedListNode<T>>.Enumerator nodes;

            internal Enumerator(Storage items)
            {
                this.nodes = items.GetEnumerator();
            }

            /// <summary>Gets the value of the current node.</summary>
            public T Current
            {
                get
                {
                    return this.nodes.Current is { } node ? node.Value : default;
                }
            }

            object IEnumerator.Current
            {
                get
                {
                    if (this.nodes.Current == null) throw new InvalidOperationException();
                    return this.nodes.Current.Value;
                }
            }

            /// <summary>Advances to the next value. Structural changes invalidate the enumerator.</summary>
            public bool MoveNext() => this.nodes.MoveNext();

            /// <summary>Releases the enumerator.</summary>
            public void Dispose() => this.nodes.Dispose();

            void IEnumerator.Reset() => throw new NotSupportedException();
        }
    }
}
