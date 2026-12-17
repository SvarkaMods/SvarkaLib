using System;
using System.Collections.Generic;
using Verse;

namespace SvarkaLib.Core
{
    public static class TimedCacheRegistry
    {
        private static readonly List<Action> ClearCallbacks = new List<Action>();
        private static readonly object Sync = new object();

        internal static void Register(Action clearAction)
        {
            if (clearAction == null) return;
            lock (Sync)
            {
                ClearCallbacks.Add(clearAction);
            }
        }

        public static void ClearAll()
        {
            lock (Sync)
            {
                for (int i = 0; i < ClearCallbacks.Count; i++)
                    ClearCallbacks[i]?.Invoke();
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

        private readonly Dictionary<TKey, Entry> store;
        private readonly int defaultTtlTicks;

        public TimedCache(int defaultTtlTicks = 60, IEqualityComparer<TKey> comparer = null)
        {
            this.defaultTtlTicks = Math.Max(1, defaultTtlTicks);
            store = comparer == null ? new Dictionary<TKey, Entry>() : new Dictionary<TKey, Entry>(comparer);
            TimedCacheRegistry.Register(Clear);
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

        public void Invalidate(TKey key) => store.Remove(key);

        public void Clear() => store.Clear();
    }
}
