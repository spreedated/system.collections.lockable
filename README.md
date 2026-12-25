# System.Collections.Lockable

---

Write-lockable collections for .NET 11. No additional dependencies.

Fill your collection and call `Lock()`. You can still read it, but adding, removing or replacing an entry throws an `InvalidOperationException`. Call `Unlock()` to edit the same collection again.

### Installation

```sh
dotnet add package LockableCollections --version 2.0.0
```

The NuGet package is called `LockableCollections`. Keep using `System.Collections.Lockable` in your C# code.

### Usage C#

```csharp
using System;
using System.Collections.Generic;
using System.Collections.Lockable;

LockableDictionary<int, string> dict = new();
dict.Add(1, "Hello");

IDictionary<int, string> entries = dict;
dict.Lock();

Console.WriteLine(entries[1]); // Hello
// entries[1] = "World";       // Throws InvalidOperationException

dict.Unlock("Changing the greeting");
entries[1] = "Hello World!";

Console.WriteLine(dict.UnlockReason); // Changing the greeting
```

You can leave out the reason and simply call `dict.Unlock()`. Calling `Lock()` twice still takes just one `Unlock()`.

### Wanna lock it for just one block?

Use a `using` block. The scope ends automatically, even if an exception occurs.

```csharp
using System;
using System.Collections.Lockable;

string[] names = ["John", "Jane"];
LockableList<string> list = names.ToLockableList();

using (list.AcquireWriteProtection())
{
    Console.WriteLine(list.IsLocked); // True

    foreach (string name in list)
    {
        Console.WriteLine(name);
    }
}

list.Add("Jack");
```

You can nest these blocks. Each one keeps the collection locked until you leave it, even if you call `Unlock()` inside. If you also called `Lock()`, you still need to release that lock separately.

### Wanna know when the lock changes?

```csharp
using System;
using System.Collections.Lockable;

LockableList<int> list = new() { 1, 2, 3 };
list.LockStateChanged += (_, e) => Console.WriteLine(e.IsLocked ? "Locked" : "Unlocked");

if (list.TryLock()) // Locked
{
    Console.WriteLine(list.Count);
    list.Unlock("Finished reading"); // Unlocked
}
```

`TryLock()` returns `false` if a write is in progress, the lock is busy or the collection is already protected. `TryUnlock(reason)` returns `true` if it released a manual lock. Both try the lock without waiting. A scope can still keep the collection protected.

`LockStateChanged` fires only when the collection switches between writable and protected. Nesting scopes won't fire extra events. Handlers run synchronously on the calling thread after the internal lock is released. Use `e.IsLocked` for the transition and `list.IsLocked` for the current state. Concurrent callers may deliver notifications out of order.

Exceptions from event handlers reach the caller. A manual lock change stays in effect. If a handler throws while you're acquiring a scope, the library releases that scope for you.

### Need a snapshot?

```csharp
using System;
using System.Collections.Immutable;
using System.Collections.Lockable;

LockableList<string> list = new() { "Hello" };
ImmutableArray<string> snapshot;

using (list.AcquireWriteProtection())
{
    snapshot = list.ToImmutableArray();
}

list[0] = "World";
Console.WriteLine(snapshot[0]); // Hello
```

---

### Which collections are available?

| Collection | Extension method |
| --- | --- |
| `LockableList<T>` | `ToLockableList()` |
| `LockableLinkedList<T>` | `ToLockableLinkedList()` |
| `LockableDictionary<TKey, TValue>` | `ToLockableDictionary()` |
| `LockableHashSet<T>` | `ToLockableHashSet()` |
| `LockableQueue<T>` | `ToLockableQueue()` |
| `LockableStack<T>` | `ToLockableStack()` |

All six implement `ILockable`. The extension methods create a new, unlocked collection.

### Already have a dictionary?

```csharp
using System;
using System.Collections.Generic;
using System.Collections.Lockable;

Dictionary<string, int> original = new(StringComparer.OrdinalIgnoreCase) { ["One"] = 1 };
LockableDictionary<string, int> copy = original.ToLockableDictionary();

Console.WriteLine(copy["ONE"]); // 1
```

Keys and values are copied. The constructor and extension method keep the equality comparer of `Dictionary`, `LockableDictionary`, `OrderedDictionary`, `ConcurrentDictionary`, `FrozenDictionary` and `ImmutableDictionary`. Pass your own comparer to override it or when copying a sequence that doesn't expose one.

### Or start with a list

```csharp
using System;
using System.Collections.Lockable;

var users = new[] { (Id: 1, Name: "John"), (Id: 2, Name: "Jane") };
var byId = users.ToLockableDictionary(user => user.Id);
var names = users.ToLockableDictionary(user => user.Id, user => user.Name);
var uniqueNames = names.Values.ToLockableHashSet(StringComparer.OrdinalIgnoreCase);

Console.WriteLine(byId[1].Name);                 // John
Console.WriteLine(uniqueNames.Contains("JANE")); // True
```

Duplicate keys throw an `ArgumentException`. Want the first index of each distinct value instead? Call `ToIndexedLockableDictionary()`. For example, `["A", "A", "B"]` gives you `0 → "A"` and `2 → "B"`. The original parameterless `ToLockableDictionary()` still works this way for plain values.

### Wanna create your own lockable object?

Inherit from `ObjectLockWritable` and wrap each change in `using (this.BeginWrite())`.

```csharp
using System.Collections.Lockable;

public sealed class Counter : ObjectLockWritable
{
    private int value;

    public int Value
    {
        get
        {
            return this.value;
        }
    }

    public void Increment()
    {
        using (this.BeginWrite())
        {
            this.value++;
        }
    }
}
```

Call `Lock()` on your counter and you can still read `Value`. Calling `Increment()` throws `InvalidOperationException` until you unlock it.

---

### Good to know

- While locked, even `TryPop()` and `TryDequeue()` throw `InvalidOperationException`. You can still call `TryPeek()` or `SetEquals()`.
- You can still change properties of the objects inside a locked collection.
- Anyone with access to the collection can call `Unlock()`. Use write protection to prevent accidental changes. Copies and deserialized collections need their own locks.
- A lock request waits for a write in progress. Reads and enumeration are unsynchronized. If multiple threads share the collection, hold a write-protection scope while reading or synchronize access yourself.
- During a write, a callback such as a sort comparison can't lock or modify the same collection.

### Coming from 1.x?

Update your package reference to `LockableCollections` and recompile. If you converted key/value pairs to integer indices, switch to `ToIndexedLockableDictionary()`. Custom `ILockable` implementations now need `TryLock()`, `TryUnlock(reason)` and `LockStateChanged`.

`SimpleLock()` and `SimpleUnlock(reason)` still work. For new code, use `Lock()` and `Unlock(reason)`. The key and salt overloads have been removed.

Use generic interfaces like `IList<T>` and `IDictionary<TKey, TValue>` wherever you previously passed a lockable collection as a `List<T>` or `Dictionary<TKey, TValue>`. For linked lists, use `LockableLinkedListNode<T>`. A node follows the lock of its current list. If you move nodes between lists on different threads, synchronize the transfer yourself.

See the [changelog](https://github.com/spreedated/system.collections.lockable/blob/master/System.Collections.Lockable/CHANGELOG.md) for all changes in 2.0.0.

---

### Building from source

Run `dotnet test System.Collections.Lockable.slnx -c Release` with the .NET 11 SDK. The Release build also creates the NuGet and symbols packages. The [benchmarks](https://github.com/spreedated/system.collections.lockable/tree/master/Benchmarks) run separately using BenchmarkDotNet.

**Signing keys** — Both tracked `.snk` files contain private key material. Anyone with a copy can sign assemblies with the same strong-name identity. Treat those keys as public and never reuse them as secrets. Verify package provenance separately. Switching to a new key changes the public key token for consumers.

[MIT license](https://github.com/spreedated/system.collections.lockable/blob/master/LICENSE)

### Enjoying this?

Just star the repo or make a donation.

[![Donate via PayPal](https://img.shields.io/badge/Donate-PayPal-green.svg)](https://www.paypal.com/cgi-bin/webscr?cmd=_s-xclick&hosted_button_id=35WE5NU48AUMA&source=url)

This is a hobby project we work on in our spare time. Your help is always appreciated!

### Contribution

Pull requests are very welcome.
