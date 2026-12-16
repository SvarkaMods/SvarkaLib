using SvarkaLib.Content;
using SvarkaLib.Core;
using SvarkaLib.DevStudio;
using SvarkaLib.UI;
using UnityEngine;
using Verse;

namespace SvarkaLib.Settings
{
    public class SvarkaLibSettings : ModSettings
    {
        [SvarkaSetting("Dev Debug Mode")]
        public bool devDebugMode = false;

        [SvarkaSetting("Mod Creator Mode (Show Terminal Button)")]
        public bool enableModCreatorMode = false;

        [SvarkaSetting("Auto-Inject Weapons and Armor to Factions")]
        public bool enableFactionInjector = true;

        [SvarkaSetting("Enable Combat Extensions (Ignite, EMP, Armor Regen)")]
        public bool enableCombatExtensions = true;

        [SvarkaSetting("Enable Smart Buildings (Regen and Fire Extinguish)")]
        public bool enableSmartBuildings = true;

        [SvarkaSetting("Smart Armor Regen Interval (Ticks)", 60f, 1200f)]
        public int armorRegenIntervalTicks = 250;

        public void ResetToDefaults()
        {
            devDebugMode = false;
            enableModCreatorMode = false;
            enableFactionInjector = true;
            enableCombatExtensions = true;
            enableSmartBuildings = true;
            armorRegenIntervalTicks = 250;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref devDebugMode, "devDebugMode", false);
            Scribe_Values.Look(ref enableModCreatorMode, "enableModCreatorMode", false);
            Scribe_Values.Look(ref enableFactionInjector, "enableFactionInjector", true);
            Scribe_Values.Look(ref enableCombatExtensions, "enableCombatExtensions", true);
            Scribe_Values.Look(ref enableSmartBuildings, "enableSmartBuildings", true);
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

        public override void WriteSettings()
        {
            base.WriteSettings();
            SmartArmorTracker.Init();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            int oldInterval = Settings.armorRegenIntervalTicks;

            Rect topRect = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - 95f);
            AutoSettings.DrawSettingsAuto(Settings, topRect);

            if (Settings.enableModCreatorMode)
            {
                TerminalOverlayPatch.EnsureOverlayOpen();
            }

            if (Settings.armorRegenIntervalTicks != oldInterval)
            {
                SmartArmorTracker.Init();
            }

            float btnY = inRect.yMax - 80f;
            float quarterW = (inRect.width - 36f) / 4f;

            if (Widgets.ButtonText(new Rect(inRect.x, btnY, quarterW, 32f), "Trim RAM"))
            {
                CoreOptimizer.TrimMemorySafe("ManualButton", compactLoh: true);
            }

            if (Widgets.ButtonText(new Rect(inRect.x + quarterW + 12f, btnY, quarterW, 32f), "Profiler Log"))
            {
                SvarkaProfiler.DumpReportToLog();
            }

            if (Widgets.ButtonText(new Rect(inRect.x + (quarterW + 12f) * 2f, btnY, quarterW, 32f), "Reset"))
            {
                Settings.ResetToDefaults();
                SmartArmorTracker.Init();
                SafeLogger.Info("SvarkaLib settings reset to defaults.");
            }

            if (Widgets.ButtonText(new Rect(inRect.x + (quarterW + 12f) * 3f, btnY, quarterW, 32f), "Open Terminal"))
            {
                Find.WindowStack.Add(new SvarkaTerminalWindow());
            }
        }
    }
}
