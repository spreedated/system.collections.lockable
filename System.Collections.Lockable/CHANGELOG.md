# CHANGELOG

## [2.0.0] - 25.12.2026

### Breaking changes

- Update your NuGet package reference to `LockableCollections`. The assembly and C# namespace remain `System.Collections.Lockable`.
- Target .NET 11. Removed the .NET 6 and .NET Framework 4.6.1, 4.7.2 and 4.8 targets.
- Replaced inheritance from mutable framework collections with sealed wrappers around private storage. Recompile consumers and use the supported generic collection interfaces instead of concrete base types or non-generic collection casts.
- Removed the HMAC-based `Lock` and `Unlock` overloads, including key, salt and padding arguments. Use application-level authorization for privileged changes.
- Replaced `LinkedListNode<T>` with `LockableLinkedListNode<T>` so saved nodes respect the current list's write protection.
- Updated `IObjectLockWritable` to extend `ILockable`. Custom implementers must support manual and scoped protection. `ObjectLockWritable` provides the shared implementation and a protected `BeginWrite()` method.
- Restored the framework return values for `Remove`, `RemoveAll`, `TryDequeue`, `TryPop` and linked-list insertion methods that accept values.
- Parameterless `ToLockableDictionary()` on key/value pairs now preserves the keys. Use `ToIndexedLockableDictionary()` for the previous indexed conversion.
- Added `TryLock()`, `TryUnlock(reason)` and `LockStateChanged` to `ILockable`. Update custom implementations or inherit from `ObjectLockWritable`.
- Direct enumeration returns value-type enumerators. Generic and non-generic enumeration interfaces remain available.

### Added

- Added `ILockable` with `Lock()`, `Unlock(reason)`, `IsLocked`, `UnlockReason` and `AcquireWriteProtection()` across all six collections.
- Added disposable write-protection scopes that can overlap and be released in any order. A collection becomes writable when all scopes and the manual lock have been released.
- Added enumerable constructors, capacity constructors where supported, and custom equality comparers for dictionaries and sets.
- Added NUnit regression tests for interface writes, retained nodes, scope disposal, reentrancy, overlapping writes and lock requests, conversions and serialization.
- Added dictionary key and value selectors, equality comparer overloads for dictionaries and sets, and explicit first-index conversion.
- Added debugger displays for all collections, XML documentation for IntelliSense, an MIT license file and snapshot examples.
- Added a GitHub Actions build and NUnit workflow, repository C# style settings and eight BenchmarkDotNet benchmarks with allocation measurements. Only the benchmark project references BenchmarkDotNet.

### Changed

- Made manual locking idempotent. Only releasing an active manual lock updates `UnlockReason`. Retained `SimpleLock()` and `SimpleUnlock(reason)` for migration.
- Serialized writes and protection transitions per instance. Reentrant writes, `Lock()` and `AcquireWriteProtection()` during a mutation throw `InvalidOperationException`. The try methods return false when busy. Reads and enumeration remain unsynchronized.
- Explicitly disabled nullable reference types and implicit usings in both projects.
- Updated the test toolchain to NUnit 5.
- Removed the unused Newtonsoft.Json reference. The library has no runtime package dependencies.
- Included the README and changelog in the NuGet package.
- Aligned assembly, file and NuGet versions at 2.0.0.
- Avoided temporary arrays for direct range copies, per-item lock acquisition during construction and iterator allocations in direct collection enumeration. Disposed protection handles release their owner reference.

### Fixed

- Closed unguarded write paths through generic interfaces, indexers, sorting, ranges, set operations and linked-list nodes.
- Kept read operations such as `SetEquals` available during protection. `ICollection<T>.IsReadOnly` now reflects the current protection state.
- Fixed `ToLockableLinkedList()` for empty and single-pass sequences while preserving input order.
- Updated `ToLockableDictionary()` to handle null values and track distinct values in a hash set while preserving the original first-occurrence indices.
- Fixed `SimpleUnlock()` to report writability at the instant of release, even if a subscriber immediately locks again.
- Preserved equality comparers when copying supported dictionary and set types.
- Rejected null list sources with `ArgumentNullException` and checked insertion indices before consuming an input sequence.
