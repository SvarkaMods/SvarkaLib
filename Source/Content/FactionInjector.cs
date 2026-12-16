using System.Collections.Generic;
using RimWorld;
using SvarkaLib.Core;
using SvarkaLib.Settings;
using Verse;

namespace SvarkaLib.Content
{
    /// <summary>
    /// XML-расширение для автоматической раздачи оружия/брони фракциям и торговцам.
    /// Пример в ThingDef:
    /// <modExtensions>
    ///   <li Class="SvarkaLib.Content.FactionInjectExtension">
    ///     <weaponTags><li>IndustrialGunAdvanced</li></weaponTags>
    ///     <tradeTags><li>WeaponRanged</li></tradeTags>
    ///   </li>
    /// </modExtensions>
    /// </summary>
    public class FactionInjectExtension : DefModExtension
    {
        public List<string> weaponTags;
        public List<string> tradeTags;
        public List<string> apparelTags;
    }

    public static class FactionInjector
    {
        public static void ApplyAll()
        {
            if (SvarkaLibMod.Settings != null && !SvarkaLibMod.Settings.enableFactionInjector)
                return;

            SafeLogger.RunSafe("FactionInjector", () =>
            {
                int injectedCount = 0;
                var allThings = DefDatabase<ThingDef>.AllDefsListForReading;

                for (int i = 0; i < allThings.Count; i++)
                {
                    ThingDef def = allThings[i];
                    var ext = def.GetModExtension<FactionInjectExtension>();
                    if (ext == null) continue;

                    if (ext.weaponTags != null)
                    {
                        def.weaponTags ??= new List<string>();
                        foreach (string tag in ext.weaponTags)
                        {
                            if (!def.weaponTags.Contains(tag)) def.weaponTags.Add(tag);
                        }
                    }

                    if (ext.tradeTags != null)
                    {
                        def.tradeTags ??= new List<string>();
                        foreach (string tag in ext.tradeTags)
                        {
                            if (!def.tradeTags.Contains(tag)) def.tradeTags.Add(tag);
                        }
                    }

                    if (ext.apparelTags != null && def.apparel != null)
                    {
                        def.apparel.tags ??= new List<string>();
                        foreach (string tag in ext.apparelTags)
                        {
                            if (!def.apparel.tags.Contains(tag)) def.apparel.tags.Add(tag);
                        }
                    }

                    injectedCount++;
                }

                if (injectedCount > 0)
                    SafeLogger.Info($"FactionInjector: успешно интегрировано предметов в экономику и фракции: {injectedCount}.");
            });
        }
    }
}
