using BenchmarkDotNet.Attributes;
using System.Collections.Lockable;
using System.Linq;

namespace Benchmarks
{
    [MemoryDiagnoser]
    [MedianColumn]
    public class CollectionBenchmarks
    {
        private int[] source;
        private LockableList<int> destination;
        private LockableList<int> list;
        private LockableLinkedList<int> linkedList;

        [GlobalSetup]
        public void Setup()
        {
            this.source = Enumerable.Range(0, 1024).ToArray();
            this.destination = new(this.source.Length);
            this.list = this.source.ToLockableList();
            this.linkedList = this.source.ToLockableLinkedList();
        }

        [Benchmark]
        public int AddRange()
        {
            this.destination.Clear();
            this.destination.AddRange(this.source);
            return this.destination.Count;
        }

        [Benchmark]
        public int InsertRange()
        {
            this.destination.Clear();
            this.destination.InsertRange(0, this.source);
            return this.destination.Count;
        }

        [Benchmark]
        public int IterateList()
        {
            int sum = 0;
            foreach (int value in this.list) sum += value;
            return sum;
        }

        [Benchmark]
        public int IterateLinkedList()
        {
            int sum = 0;
            foreach (int value in this.linkedList) sum += value;
            return sum;
        }

        [Benchmark]
        public LockableList<int> ToLockableList() => this.source.ToLockableList();

        [Benchmark]
        public LockableLinkedList<int> ToLockableLinkedList() => this.source.ToLockableLinkedList();

        [Benchmark]
        public LockableDictionary<int, int> ToIndexedLockableDictionary() => this.source.ToIndexedLockableDictionary();

        [Benchmark]
        public int ProtectionScope()
        {
            using (this.list.AcquireWriteProtection())
            {
                return this.list.Count;
            }
        }
    }
}
