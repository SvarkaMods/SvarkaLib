using System;
using System.Collections.Generic;
using Verse;

namespace SvarkaLib.Core
{
    public static class SafeLogger
    {
        private const int MaxCachedHashes = 4096;
        private static readonly HashSet<int> LoggedHashes = new HashSet<int>();
        private static readonly object SyncLock = new object();

        public static void Info(string message)
        {
            Log.Message($"<color=#F97316>[SvarkaLib]</color> {message}");
        }

        public static void WarnOnce(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            int hash = message.GetHashCode();
            lock (SyncLock)
            {
                if (LoggedHashes.Count >= MaxCachedHashes) LoggedHashes.Clear();
                if (!LoggedHashes.Add(hash)) return;
            }
            Log.Warning($"<color=#F97316>[SvarkaLib]</color> {message}");
        }

        public static void ErrorOnce(string message, Exception ex = null)
        {
            string full = ex != null ? $"{message} | {ex.GetType().Name}: {ex.Message}" : message;
            int hash = full.GetHashCode();
            lock (SyncLock)
            {
                if (LoggedHashes.Count >= MaxCachedHashes) LoggedHashes.Clear();
                if (!LoggedHashes.Add(hash)) return;
            }
            Log.Error($"<color=#F97316>[SvarkaLib]</color> {full}");
        }

        public static bool RunSafe(string moduleName, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                ErrorOnce($"Сбой в модуле '{moduleName}'", ex);
                return false;
            }
        }
    }
}
