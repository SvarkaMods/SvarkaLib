using System;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Threading;

namespace SvarkaLib.Core
{
    public static class CoreOptimizer
    {
        private const long CooldownMs = 30_000L;
        private const double BytesPerMb = 1024.0 * 1024.0;

        private static long _lastTrimTick = long.MinValue;

        public static void TrimMemorySafe(string reason, bool compactLoh = false)
        {
            long now = Environment.TickCount64;
            long prev = Interlocked.Read(ref _lastTrimTick);

            if (prev != long.MinValue && now - prev < CooldownMs)
            {
                SafeLogger.Info(
                    $"[CoreOptimizer] TrimMemorySafe skipped (cooldown) reason='{reason}', " +
                    $"remaining={CooldownMs - (now - prev)}ms");
                return;
            }

            if (Interlocked.CompareExchange(ref _lastTrimTick, now, prev) != prev)
            {
                SafeLogger.Info($"[CoreOptimizer] TrimMemorySafe skipped (race) reason='{reason}'");
                return;
            }

            long before = GC.GetTotalMemory(false);
            try
            {
                if (compactLoh)
                {
                    GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
                }

                GC.Collect(2, GCCollectionMode.Optimized, blocking: false);
            }
            catch (Exception ex)
            {
                SafeLogger.Info(
                    $"[CoreOptimizer] TrimMemorySafe failed reason='{reason}': " +
                    $"{ex.GetType().Name}: {ex.Message}");
                return;
            }

            long after = GC.GetTotalMemory(false);

            double beforeMb = before / BytesPerMb;
            double afterMb = after / BytesPerMb;
            double freedMb = beforeMb - afterMb;

            SafeLogger.Info(
                $"[CoreOptimizer] TrimMemorySafe reason='{reason}' compactLoh={compactLoh}: " +
                $"before={beforeMb:F2} MB, after={afterMb:F2} MB, freed={freedMb:F2} MB");
        }

        public static int PrewarmCriticalMethods(Type[] targetTypes)
        {
            if (targetTypes == null || targetTypes.Length == 0)
                return 0;

            const BindingFlags Flags =
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.Static;

            int prepared = 0;

            for (int i = 0; i < targetTypes.Length; i++)
            {
                Type type = targetTypes[i];
                if (type == null || type.ContainsGenericParameters)
                    continue;

                MethodInfo[] methods;
                try
                {
                    methods = type.GetMethods(Flags);
                }
                catch (Exception ex)
                {
                    SafeLogger.Info(
                        $"[CoreOptimizer] PrewarmCriticalMethods: failed to enumerate " +
                        $"'{type.FullName}': {ex.GetType().Name}: {ex.Message}");
                    continue;
                }

                for (int j = 0; j < methods.Length; j++)
                {
                    MethodInfo m = methods[j];
                    if (m == null || m.IsAbstract || (m.Attributes & MethodAttributes.PinvokeImpl) != 0 || m.ContainsGenericParameters)
                        continue;

                    if (m.DeclaringType != null && m.DeclaringType.ContainsGenericParameters)
                        continue;

                    try
                    {
                        RuntimeHelpers.PrepareMethod(m.MethodHandle);
                        prepared++;
                    }
                    catch (Exception ex)
                    {
                        SafeLogger.Info(
                            $"[CoreOptimizer] PrepareMethod failed for " +
                            $"'{type.FullName}.{m.Name}': {ex.GetType().Name}: {ex.Message}");
                    }
                }
            }

            SafeLogger.Info(
                $"[CoreOptimizer] PrewarmCriticalMethods: prepared={prepared} method(s) " +
                $"across {targetTypes.Length} type(s).");

            return prepared;
        }
    }
}
