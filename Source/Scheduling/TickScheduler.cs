#nullable enable

using System;
using System.Collections.Generic;
using SvarkaLib.Core;

namespace SvarkaLib.Scheduling;

/// <summary>
/// High-performance, allocation-free periodic task scheduler for RimWorld 1.7
/// (Waylith Engine). Tasks are distributed evenly across ticks using a
/// hash-derived per-task offset, so registrations with the same interval do
/// not fire on the same frame.
///
/// Threading model:
///   • <see cref="RegisterEveryNTicks"/> / <see cref="Unregister"/> /
///     <see cref="Clear"/> take a lock and rebuild an immutable snapshot.
///   • <see cref="OnGameTick"/> is lock-free and allocation-free; it reads a
///     volatile snapshot array and never blocks on registration.
///
/// Each callback is invoked through <see cref="SafeLogger.RunSafe"/>, so a
/// fault in one mod's task cannot break other tasks or stop the game loop.
/// </summary>
public static class TickScheduler
{
    /// <summary>
    /// Immutable task descriptor stored in the snapshot.
    /// Small readonly struct to keep iteration cache-friendly and copy-free.
    /// </summary>
    private readonly struct TaskEntry
    {
        public readonly string Id;
        public readonly Action Callback;
        public readonly int Interval;
        public readonly int Offset;

        public TaskEntry(string id, Action callback, int interval, int offset)
        {
            Id = id;
            Callback = callback;
            Interval = interval;
            Offset = offset;
        }
    }

    private static readonly object _lock = new();

    // Keyed by taskId for O(1) registration / unregistration.
    private static readonly Dictionary<string, TaskEntry> _map =
        new(StringComparer.Ordinal);

    // Volatile snapshot read by OnGameTick. Rebuilt on every mutation.
    // Writes are serialized by _lock, reads are lock-free.
    private static volatile TaskEntry[] _snapshot = Array.Empty<TaskEntry>();

    // ------------------------------------------------------------------
    // Public API
    // ------------------------------------------------------------------

    /// <summary>
    /// Registers (or replaces) a periodic task that runs every
    /// <paramref name="intervalTicks"/> game ticks.
    /// </summary>
    /// <param name="taskId">
    /// Unique identifier. Recommended format: <c>"ModName.TaskName"</c>.
    /// Registering with an existing id replaces the previous callback and
    /// interval.
    /// </param>
    /// <param name="intervalTicks">Must be &gt; 0.</param>
    /// <param name="callback">Invoked on the scheduled ticks.</param>
    public static void RegisterEveryNTicks(string taskId, int intervalTicks, Action callback)
    {
        if (string.IsNullOrEmpty(taskId)) return;
        if (intervalTicks <= 0) return;
        if (callback == null) return;

        int offset = ComputeOffset(taskId, intervalTicks);
        var entry = new TaskEntry(taskId, callback, intervalTicks, offset);

        lock (_lock)
        {
            _map[taskId] = entry;
            RebuildSnapshot();
        }
    }

    /// <summary>
    /// Removes a previously registered task.
    /// </summary>
    /// <returns><c>true</c> if the task existed and was removed.</returns>
    public static bool Unregister(string taskId)
    {
        if (string.IsNullOrEmpty(taskId)) return false;

        lock (_lock)
        {
            if (!_map.Remove(taskId)) return false;
            RebuildSnapshot();
            return true;
        }
    }

    /// <summary>
    /// Removes all registered tasks. Useful on save-game transitions.
    /// </summary>
    public static void Clear()
    {
        lock (_lock)
        {
            _map.Clear();
            _snapshot = Array.Empty<TaskEntry>();
        }
    }

    /// <summary>
    /// Advances the scheduler. Call once per game tick from a single
    /// dedicated <c>GameComponent</c> (or equivalent hook).
    /// Lock-free, allocation-free.
    /// </summary>
    /// <param name="currentTick">
    /// Monotonic game tick counter. Must be non-negative in normal use;
    /// negative values are handled defensively.
    /// </param>
    public static void OnGameTick(int currentTick)
    {
        var snapshot = _snapshot;
        for (int i = 0; i < snapshot.Length; i++)
        {
            ref readonly TaskEntry e = ref snapshot[i];

            int phase = currentTick % e.Interval;
            if (phase < 0) phase += e.Interval;

            if (phase == e.Offset)
            {
                SafeLogger.RunSafe(e.Id, e.Callback);
            }
        }
    }

    // ------------------------------------------------------------------
    // Internals
    // ------------------------------------------------------------------

    private static void RebuildSnapshot()
    {
        // Called only under _lock.
        var arr = new TaskEntry[_map.Count];
        int i = 0;
        foreach (var kv in _map)
            arr[i++] = kv.Value;

        _snapshot = arr;
    }

    /// <summary>
    /// FNV-1a hash of the task id, folded into [0, interval).
    /// Stable across processes and independent of <c>string.GetHashCode</c>
    /// (which is randomized per process on .NET).
    /// </summary>
    private static int ComputeOffset(string taskId, int interval)
    {
        unchecked
        {
            uint hash = 2166136261u;
            for (int i = 0; i < taskId.Length; i++)
            {
                hash ^= taskId[i];
                hash *= 16777619u;
            }
            return (int)(hash % (uint)interval);
        }
    }
}