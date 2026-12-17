using System;
using System.Collections.Generic;
using System.Reflection;
using SvarkaLib.Core;
using Verse;

namespace SvarkaLib.Patching
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
    public sealed class SvarkaHookAttribute : Attribute
    {
        public string EventName { get; }
        public int Priority { get; set; } = 0;

        public SvarkaHookAttribute(string eventName)
        {
            EventName = eventName ?? string.Empty;
        }
    }

    public static class SmartPatcher
    {
        private readonly struct HookEntry
        {
            public readonly MethodInfo Method;
            public readonly int Priority;

            public HookEntry(MethodInfo method, int priority)
            {
                Method = method;
                Priority = priority;
            }
        }

        private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Dictionary<string, MethodInfo> RegisteredHooks = new Dictionary<string, MethodInfo>();
        private static readonly Dictionary<string, List<HookEntry>> EventHooks = new Dictionary<string, List<HookEntry>>(StringComparer.OrdinalIgnoreCase);
        private static readonly object SyncLock = new object();
        private static bool isInitialized;

        public static void Init()
        {
            lock (SyncLock)
            {
                if (isInitialized) return;

                ScanAttributeHooks();
                isInitialized = true;

                SafeLogger.Info($"SmartPatcher: инициализировано (хуков по атрибутам: {CountTotalHooks()}).");
            }
        }

        private static void ScanAttributeHooks()
        {
            EventHooks.Clear();
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm == null || asm.IsDynamic) continue;
                string name = asm.GetName().Name ?? string.Empty;
                if (name.StartsWith("System") || name.StartsWith("UnityEngine") || name.StartsWith("mscorlib") || name == "Assembly-CSharp" || name == "0Harmony")
                    continue;

                Type[] types;
                try { types = asm.GetTypes(); }
                catch { continue; }

                for (int i = 0; i < types.Length; i++)
                {
                    MethodInfo[] methods;
                    try { methods = types[i].GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); }
                    catch { continue; }

                    for (int m = 0; m < methods.Length; m++)
                    {
                        var attrs = methods[m].GetCustomAttributes<SvarkaHookAttribute>();
                        foreach (var attr in attrs)
                        {
                            if (string.IsNullOrWhiteSpace(attr.EventName)) continue;
                            string key = attr.EventName.Trim();
                            if (!EventHooks.TryGetValue(key, out var list))
                                EventHooks[key] = list = new List<HookEntry>();

                            list.Add(new HookEntry(methods[m], attr.Priority));
                        }
                    }
                }
            }

            foreach (var pair in EventHooks)
                pair.Value.Sort((a, b) => b.Priority.CompareTo(a.Priority));
        }

        private static int CountTotalHooks()
        {
            int count = 0;
            foreach (var list in EventHooks.Values) count += list.Count;
            return count;
        }

        public static void Trigger(string eventName, params object[] args)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            List<HookEntry> list;
            lock (SyncLock)
            {
                if (!EventHooks.TryGetValue(eventName, out list) || list.Count == 0)
                    return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                MethodInfo method = list[i].Method;
                SafeLogger.RunSafe($"SvarkaHook.{eventName}.{method.Name}", () =>
                {
                    ParameterInfo[] pars = method.GetParameters();
                    if (pars.Length == 0)
                        method.Invoke(null, null);
                    else if (args != null && args.Length >= pars.Length)
                    {
                        object[] callArgs = args.Length == pars.Length ? args : new object[pars.Length];
                        if (callArgs != args) Array.Copy(args, callArgs, pars.Length);
                        method.Invoke(null, callArgs);
                    }
                });
            }
        }

        public static MethodInfo PrepareTargetMethod(string typeName, string methodName, Type[] parameterTypes = null)
        {
            string sig = parameterTypes == null ? string.Empty : string.Join(",", Array.ConvertAll(parameterTypes, t => t?.Name ?? "null"));
            string hookKey = $"{typeName}.{methodName}({sig})";

            lock (SyncLock)
            {
                if (RegisteredHooks.TryGetValue(hookKey, out MethodInfo cachedHook))
                    return cachedHook;

                Type targetType = GenTypes.GetTypeInAnyAssembly(typeName);
                if (targetType == null)
                {
                    SafeLogger.WarnOnce($"SmartPatcher: целевой тип '{typeName}' не найден.");
                    return null;
                }

                MethodInfo method = parameterTypes == null
                    ? targetType.GetMethod(methodName, AnyMember)
                    : targetType.GetMethod(methodName, AnyMember, null, parameterTypes, null);

                if (method == null)
                {
                    SafeLogger.WarnOnce($"SmartPatcher: метод '{methodName}' в типе '{typeName}' не найден.");
                    return null;
                }

                RegisteredHooks[hookKey] = method;
                return method;
            }
        }

        public static object InvokeSafe(MethodInfo method, object instance, params object[] args)
        {
            if (method == null) return null;

            object result = null;
            SafeLogger.RunSafe($"SmartPatcher.{method.Name}", () =>
            {
                result = method.Invoke(instance, args);
            });
            return result;
        }
    }
}
