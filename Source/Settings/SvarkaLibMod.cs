using SvarkaLib.Content;
using SvarkaLib.Core;
using SvarkaLib.UI;
using UnityEngine;
using Verse;

namespace SvarkaLib.Settings
{
    public class SvarkaLibSettings : ModSettings
    {
        [SvarkaSetting("Режим разработчика (подробные логи для мододелов)")]
        public bool devDebugMode = false;

        [SvarkaSetting("Авто-инъекция оружия и брони во фракции и караваны")]
        public bool enableFactionInjector = true;

        [SvarkaSetting("Включить боевые спецэффекты SvarkaLib (поджог, ЭМИ, реген брони)")]
        public bool enableCombatExtensions = true;

        [SvarkaSetting("Интервал регенерации умной брони (в тиках)", 60f, 1200f)]
        public int armorRegenIntervalTicks = 250;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref devDebugMode, "devDebugMode", false);
            Scribe_Values.Look(ref enableFactionInjector, "enableFactionInjector", true);
            Scribe_Values.Look(ref enableCombatExtensions, "enableCombatExtensions", true);
            Scribe_Values.Look(ref armorRegenIntervalTicks, "armorRegenIntervalTicks", 250);
        }
    }

    public class SvarkaLibMod : Mod
    {
        public static SvarkaLibSettings Settings { get; private set; }

        public SvarkaLibMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<SvarkaLibSettings>();
        }

        public override string SettingsCategory() => "SvarkaLib (Core Framework)";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            int oldInterval = Settings.armorRegenIntervalTicks;

            // Верхняя часть — авто-генератор галочек и ползунков
            Rect topRect = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - 90f);
            AutoSettings.DrawSettingsAuto(Settings, topRect);

            if (Settings.armorRegenIntervalTicks != oldInterval)
            {
                SmartArmorTracker.Init();
            }

            // Нижняя панель инструментов разработчика и оптимизации
            float btnY = inRect.yMax - 75f;
            float halfW = (inRect.width - 12f) / 2f;

            if (Widgets.ButtonText(new Rect(inRect.x, btnY, halfW, 32f), "Очистить память (Trim RAM)"))
            {
                CoreOptimizer.TrimMemorySafe("ManualButton", compactLoh: true);
            }

            if (Widgets.ButtonText(new Rect(inRect.x + halfW + 12f, btnY, halfW, 32f), "Отчёт производительности в лог"))
            {
                SvarkaProfiler.DumpReportToLog();
            }
        }
    }
}
