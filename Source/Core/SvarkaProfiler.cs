using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;

namespace SvarkaLib.Core
{
    public static class SvarkaProfiler
    {
        private sealed class MetricData
        {
            public long CallCount;
            public long TotalTicks;
            public long MaxTicks;
        }

        private static readonly ConcurrentDictionary<string, MetricData> Metrics = new(StringComparer.Ordinal);

        public static void Measure(string tag, Action action)
        {
            long start = Stopwatch.GetTimestamp();
            try
            {
                action();
            }
            finally
            {
                long elapsed = Stopwatch.GetTimestamp() - start;
                var data = Metrics.GetOrAdd(tag, _ => new MetricData());
                Interlocked.Increment(ref data.CallCount);
                Interlocked.Add(ref data.TotalTicks, elapsed);

                long prevMax = Interlocked.Read(ref data.MaxTicks);
                while (elapsed > prevMax)
                {
                    long updated = Interlocked.CompareExchange(ref data.MaxTicks, elapsed, prevMax);
                    if (updated == prevMax) break;
                    prevMax = updated;
                }
            }
        }

        public static void DumpReportToLog()
        {
            SafeLogger.Info("=== Отчёт производительности ядра SvarkaProfiler ===");
            if (Metrics.IsEmpty)
            {
                SafeLogger.Info("Замеров пока нет (включите режим разработчика или запустите карту).");
                return;
            }

            double tickToMicro = 1_000_000.0 / Stopwatch.Frequency;
            foreach (var kv in Metrics)
            {
                long count = kv.Value.CallCount;
                double avgMicro = count > 0 ? (kv.Value.TotalTicks * tickToMicro) / count : 0;
                double maxMicro = Interlocked.Read(ref kv.Value.MaxTicks) * tickToMicro;
                SafeLogger.Info($"• {kv.Key}: вызовов={count}, среднее={avgMicro:F1} мкс, пик={maxMicro:F1} мкс");
            }
        }
    }
}
