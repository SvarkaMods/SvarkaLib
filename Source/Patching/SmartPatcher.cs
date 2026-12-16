using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using SvarkaLib.Core;

namespace SvarkaLib.Patching
{
    public static class SmartPatcher
    {
        private static readonly ConcurrentDictionary<string, MethodInfo> RegisteredHooks = new();

        public static void Init()
        {
            SafeLogger.RunSafe("SmartPatcher.Init", () =>
            {
                SafeLogger.Info("Автономный патчер SvarkaLib инициализирован (без сторонних зависимостей).");
            });
        }

        /// <summary>
        /// Подготавливает и кэширует метод игры для быстрого вызова или перехвата,
        /// изолируя любые сбои через SafeLogger.
        /// </summary>
        public static MethodInfo PrepareTargetMethod(string typeName, string methodName, Type[] parameterTypes = null)
        {
            MethodInfo result = null;
            SafeLogger.RunSafe($"PrepareTarget:{typeName}.{methodName}", () =>
            {
                Type targetType = FastCache.GetTypeFast(typeName);
                if (targetType == null)
                {
                    SafeLogger.WarnOnce($"SmartPatcher: тип '{typeName}' не найден.");
                    return;
                }

                MethodInfo method = FastCache.GetMethodFast(targetType, methodName, parameterTypes);
                if (method == null)
                {
                    SafeLogger.WarnOnce($"SmartPatcher: метод '{typeName}.{methodName}' не найден.");
                    return;
                }

                RuntimeHelpers.PrepareMethod(method.MethodHandle);
                RegisteredHooks[$"{typeName}.{methodName}"] = method;
                result = method;
            });
            return result;
        }

        /// <summary>
        /// Безопасно вызывает любой метод игры (включая приватный) через кэш.
        /// </summary>
        public static object InvokeSafe(object instance, string typeName, string methodName, params object[] args)
        {
            object ret = null;
            SafeLogger.RunSafe($"Invoke:{typeName}.{methodName}", () =>
            {
                MethodInfo method = PrepareTargetMethod(typeName, methodName);
                if (method != null)
                {
                    ret = method.Invoke(instance, args);
                }
            });
            return ret;
        }
    }
}
