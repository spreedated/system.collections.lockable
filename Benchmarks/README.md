# Collection benchmarks

Run all eight benchmarks from the repository root with the .NET 11 SDK.

```sh
dotnet run --project Benchmarks/Benchmarks.csproj -c Release
```

The benchmark project uses BenchmarkDotNet 0.16.0-preview.2 for .NET 11 support. The library has no BenchmarkDotNet dependency.

### Wanna run just one benchmark?

```sh
dotnet run --project Benchmarks/Benchmarks.csproj -c Release -- --filter "*AddRange" --job short
```

Use `-- --list flat` to see the available names. With no arguments the runner selects every benchmark. To check that all cases build and run, CI uses `-- --filter "*" --job dry`. Use the default job for performance comparisons.

### What gets measured?

Each case starts with 1,024 distinct integers. BenchmarkDotNet runs setup outside the measured operation.

| Benchmark | Measured operation |
| --- | --- |
| `AddRange`, `InsertRange` | Clear a preallocated list and copy the array to the empty list. |
| `IterateList`, `IterateLinkedList` | Sum all values in a populated collection with `foreach`. |
| `ToLockableList`, `ToLockableLinkedList`, `ToIndexedLockableDictionary` | Construct and return a new collection from the array. |
| `ProtectionScope` | Acquire write protection, read the count and dispose the scope. |

### Results

BenchmarkDotNet reports mean, median and allocated bytes per operation. Look in `BenchmarkDotNet.Artifacts/results/` under the directory you ran the command from for the Markdown, CSV and HTML reports.

Compare runs on the same machine and SDK outside the debugger. The benchmarks measure single-threaded operations. CI checks execution without imposing timing thresholds.

### Historical measurements

These results came from the previous manual timer. It reported the median of seven samples after warm-up. Compare the two columns within this table only. For new comparisons, run both revisions with the same BenchmarkDotNet job.

The following medians compare the 2.0.0 working tree immediately before and after the improvements on Windows x64, SDK 11.0.101 and runtime 11.0.1. Both runs used Release code with tiered compilation disabled.

| Operation | Before (ns) | After (ns) | Before (bytes) | After (bytes) |
| --- | ---: | ---: | ---: | ---: |
| Append array | 204.7 | 74.1 | 4,120 | 0 |
| Insert array | 214.1 | 74.1 | 4,120 | 0 |
| Iterate list | 446.5 | 446.4 | 0 | 0 |
| Iterate linked list | 5,998.0 | 3,892.5 | 64 | 0 |
| Create list | 12,100.3 | 1,234.2 | 8,544 | 4,248 |
| Create linked list | 23,924.8 | 14,711.6 | 82,088 | 82,096 |
| Create indexed dictionary | 28,118.2 | 17,282.4 | 132,064 | 40,296 |
| Acquire and dispose scope | 19.7 | 20.9 | 32 | 24 |

Scope handles now release their owner reference on disposal. They used eight fewer bytes each and took slightly longer in this run. The list iteration measurements were effectively unchanged.
