# AutoSortedList<TValue>

[![.NET 8.0 & 9.0](https://img.shields.io/badge/.NET-8.0_%7C_9.0-512BD4?style=flat-square&logo=.net)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=flat-square)](LICENSE)
[![Architecture: Clean Split](https://img.shields.io/badge/Architecture-Abstraction_%2F_Engine-blueviolet?style=flat-square)]()
[![Thread-Safe: ReaderWriterLockSlim](https://img.shields.io/badge/Concurrency-Thread--Safe-success?style=flat-square)]()

A high-performance, enterprise-grade, thread-safe collection framework for C# that combines the deterministic ordering and $O(\log n)$ lookup efficiency of sorted dictionaries with database-like automatic sequential numeric key generation ($1, 2, 3, \dots$). Engineered for high-throughput concurrent environments using fine-grained reader-writer synchronization.

---

## 🏗️ Architectural Overview

The solution enforces a strict two-tier architectural separation to completely decouple behavioral contracts from runtime execution engines:

```text
AutoSortedList/
├── src/
│   ├── Abstraction/         # Pure contracts & interfaces (IAutoSortedList<TValue>)
│   └── Engine/              # High-performance thread-safe implementations (AutoSortedList<TValue>)
├── LICENSE                  # MIT License
├── README.md                # Architectural documentation
└── AutoSortedList.sln       # Visual Studio Solution
```

* **`Abstraction`**: Defines the core architectural contract (`IAutoSortedList<TValue>`), enforcing Dependency Inversion and enabling zero-coupling consumption across modular applications.
* **`Engine`**: Houses the production-ready, thread-safe implementation (`AutoSortedList<TValue>`), multi-targeted for modern .NET runtimes (`net8.0` and `net9.0`).

---

## ⚡ Core Technical Capabilities

* **Atomic Auto-Incrementing Keys**: Eliminates manual key management by sequentially assigning unique `int` identifiers upon insertion under exclusive write barriers.
* **Fine-Grained Concurrency (`ReaderWriterLockSlim`)**:
  * Configured with `LockRecursionPolicy.NoRecursion` to eliminate recursive lock exceptions and potential deadlock vectors.
  * Enables high-throughput parallel read operations (`Find`, `Contains`, `Count`, `Keys`, `Values`, `GetEnumerator`) while strictly isolating mutating operations (`Add`, `Remove`, `Clear`, indexer setters).
* **Snapshot-Isolated Enumeration**: `GetEnumerator()` materializes a point-in-time snapshot under a read lock, completely preventing `InvalidOperationException: Collection was modified` errors during multi-threaded iterations.
* **Deterministic Resource Cleanup**: Implements the `IDisposable` pattern to safely release underlying OS synchronization primitives (`ReaderWriterLockSlim`) and prevent unmanaged handle leaks.
* **Strict Boundary Guards**: Evaluates key bounds internally (`_isIndexOutOfRange`) within active lock contexts to ensure immediate fail-fast exception guarantees.

---

## 📦 Target Frameworks & Compatibility

Built with multi-targeting out of the box to support both Long-Term Support (LTS) and Standard-Term Support (STS) modern .NET ecosystems:

```xml
<TargetFrameworks>net8.0;net9.0</TargetFrameworks>
```

---

## 🚀 Usage & Quick Start

```csharp
using Abstraction;
using Engine;

// Initialize the thread-safe auto-sorted collection within a deterministic using scope
using IAutoSortedList<string> eventStore = new AutoSortedList<string>();

// 1. Atomic insertion with automatic sequential key generation (1, 2, 3...)
int firstKey = eventStore.Add("System Boot Sequence Initiated");
int secondKey = eventStore.Add("Worker Pool Synchronized");

// 2. Concurrent, thread-safe O(log n) retrieval
string status = eventStore[firstKey];
string exactMatch = eventStore.Find(secondKey);

// 3. Thread-safe value mutation
eventStore[firstKey] = "System Boot Sequence Completed";

// 4. Snapshot-isolated iteration (safe even if other threads are writing concurrently)
foreach (string logEntry in eventStore)
{
    Console.WriteLine(logEntry);
}

// 5. Key-based or value-based removal
bool removedByKey = eventStore.Remove(firstKey);
bool removedByValue = eventStore.Remove("Worker Pool Synchronized");
```

---

## 🛡️ Concurrency & Complexity Matrix

| Operation | Synchronization Mode | Time Complexity | Concurrency & Exception Guarantee |
| :--- | :--- | :--- | :--- |
| `Add(TValue)` | **Write Lock** | $O(n)$ worst / $O(1)$ amortized | Exclusive lock; atomically increments internal sequence counter. |
| `Find(int)` / `this[key]` (Get) | **Read Lock** | $O(\log n)$ | Concurrent multi-reader access; throws `IndexOutOfRangeException` on invalid bounds. |
| `this[key]` (Set) | **Write Lock** | $O(\log n)$ | Exclusive lock; throws `IndexOutOfRangeException` or `KeyNotFoundException`. |
| `Remove(int)` | **Write Lock** | $O(n)$ | Exclusive lock; validates bounds before shifting internal sorted arrays. |
| `Remove(TValue)` | **Write Lock** | $O(n)$ | Exclusive lock; uses `EqualityComparer<TValue>.Default` for safe matching. |
| `Contains(TValue)` | **Read Lock** | $O(n)$ | Concurrent multi-reader linear scan across values. |
| `GetEnumerator()` | **Read Lock** | $O(n)$ | Allocates a thread-safe snapshot; immune to concurrent mutation exceptions. |
| `Clear()` | **Write Lock** | $O(n)$ | Exclusive lock; clears internal storage and resets key sequence to `1`. |
| `Dispose()` | **Idempotent** | $O(1)$ | Safely disposes `ReaderWriterLockSlim` and suppresses finalization. |

---

## 📄 License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for full details.

---

**Engineered by Salem Habtoor.**