using System;
using RimWorld;
using SvarkaLib.Content;
using SvarkaLib.DevStudio;
using SvarkaLib.Patching;
using SvarkaLib.Scheduling;
using SvarkaLib.UI;
using Verse;

namespace SvarkaLib.Core
{
    [StaticConstructorOnStartup]
    public static class Bootstrapper
    {
        public static bool IsInitialized { get; private set; }
        public static SvarkaConfigDef ActiveConfig { get; private set; }

        static Bootstrapper()
        {
            SafeLogger.RunSafe("Bootstrapper", () =>
            {
                SvarkaProfiler.Measure("Bootstrapper.Startup", () =>
                {
                    SafeLogger.Info($"Инициализация ядра SvarkaLib v3.4.1 на .NET 10 (RimWorld {VersionControl.CurrentVersionString})...");

                    ActiveConfig = DefDatabase<SvarkaConfigDef>.GetNamedSilentFail("SvarkaLib_DefaultConfig")
                                   ?? new SvarkaConfigDef();

                    CoreOptimizer.PrewarmCriticalMethods(new Type[]
                    {
                        typeof(FastCache),
                        typeof(TickScheduler),
                        typeof(CombatEffectsHelper)
                    });

                    SmartPatcher.Init();
                    FactionInjector.ApplyAll();
                    SmartArmorTracker.Init();
                    SmartBuildingTracker.Init();
                    SmartPawnTracker.Init();
                    TerminalOverlayPatch.Apply();
                    SvarkaChangelogManager.CheckAllMods();

                    IsInitialized = true;
                    SafeLogger.Info("Ядро SvarkaLib v3.4 успешно загружено и готово к работе.");
                });
            });
        }
    }
}
