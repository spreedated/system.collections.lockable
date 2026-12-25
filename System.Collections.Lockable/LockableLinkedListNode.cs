using System.Collections.Generic;

namespace System.Collections.Lockable
{
    /// <summary>A node whose value follows the write protection of its current list.</summary>
    public sealed class LockableLinkedListNode<T>
    {
        internal readonly LinkedListNode<LockableLinkedListNode<T>> Link;
        internal T Item;

        /// <summary>Creates a detached node with the specified value.</summary>
        public LockableLinkedListNode(T value)
        {
            this.Link = new(this);
            this.Item = value;
        }

        /// <summary>Gets the current owner, or null for a detached node.</summary>
        public LockableLinkedList<T> List
        {
            get
            {
                return (this.Link.List as LockableLinkedList<T>.Storage)?.Owner;
            }
        }

        /// <summary>Gets the next node, or null at the end of the list.</summary>
        public LockableLinkedListNode<T> Next
        {
            get
            {
                return this.Link.Next?.Value;
            }
        }

        /// <summary>Gets the previous node, or null at the start of the list.</summary>
        public LockableLinkedListNode<T> Previous
        {
            get
            {
                return this.Link.Previous?.Value;
            }
        }

        /// <summary>Gets or replaces the value. Attached nodes respect the protection of their current list.</summary>
        /// <exception cref="InvalidOperationException">A write was attempted while protected.</exception>
        public T Value
        {
            get
            {
                return this.Item;
            }
            set
            {
                if (this.List is { } owner) owner.SetValue(this, value);
                else this.Item = value;
            }
        }
    }
}
