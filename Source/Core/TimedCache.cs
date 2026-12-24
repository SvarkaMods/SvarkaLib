using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Verse;

namespace SvarkaLib.Core
{
    public static class TimedCacheRegistry
    {
        private static readonly List<System.WeakReference<Action>> ClearCallbacks = new List<System.WeakReference<Action>>();
        private static readonly object Sync = new object();

        internal static void Register(Action clearAction)
        {
            if (clearAction == null) return;
            lock (Sync)
            {
                ClearCallbacks.Add(new System.WeakReference<Action>(clearAction));
            }
        }

        public static void ClearAll()
        {
            lock (Sync)
            {
                for (int i = ClearCallbacks.Count - 1; i >= 0; i--)
                {
                    if (ClearCallbacks[i].TryGetTarget(out Action callback))
                        callback?.Invoke();
                    else
                        ClearCallbacks.RemoveAt(i);
                }
            }
        }
    }

    public sealed class TimedCache<TKey, TValue>
    {
        private readonly struct Entry
        {
            public readonly TValue Value;
            public readonly int ExpireTick;

            public Entry(TValue value, int expireTick)
            {
                Value = value;
                ExpireTick = expireTick;
            }
        }

        private readonly ConcurrentDictionary<TKey, Entry> store;
        private readonly int defaultTtlTicks;
        private readonly Action clearDelegate;

        public TimedCache(int defaultTtlTicks = 60, IEqualityComparer<TKey> comparer = null)
        {
            this.defaultTtlTicks = Math.Max(1, defaultTtlTicks);
            store = comparer == null
                ? new ConcurrentDictionary<TKey, Entry>()
                : new ConcurrentDictionary<TKey, Entry>(comparer);

            clearDelegate = Clear;
            TimedCacheRegistry.Register(clearDelegate);
        }

        public TValue GetOrCompute(TKey key, Func<TKey, TValue> factory, int ttlTicks = -1)
        {
            int now = Find.TickManager?.TicksGame ?? 0;
            if (store.TryGetValue(key, out Entry entry) && now < entry.ExpireTick)
                return entry.Value;

            TValue computed = factory(key);
            int ttl = ttlTicks > 0 ? ttlTicks : defaultTtlTicks;
            store[key] = new Entry(computed, now + ttl);
            return computed;
        }

        public void Invalidate(TKey key) => store.TryRemove(key, out _);

        public void Clear() => store.Clear();
    }
}
