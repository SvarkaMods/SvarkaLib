using System.Collections.Generic;
using RimWorld;
using SvarkaLib.Core;
using SvarkaLib.Settings;
using Verse;

namespace SvarkaLib.Content
{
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
                    if (def == null) continue;

                    var ext = def.GetModExtension<FactionInjectExtension>();
                    if (ext == null) continue;

                    bool modified = false;

                    if (ext.weaponTags != null)
                    {
                        def.weaponTags ??= new List<string>();
                        modified |= AddUniqueTags(def.weaponTags, ext.weaponTags);
                    }

                    if (ext.tradeTags != null)
                    {
                        def.tradeTags ??= new List<string>();
                        modified |= AddUniqueTags(def.tradeTags, ext.tradeTags);
                    }

                    if (ext.apparelTags != null && def.apparel != null)
                    {
                        def.apparel.tags ??= new List<string>();
                        modified |= AddUniqueTags(def.apparel.tags, ext.apparelTags);
                    }

                    if (modified) injectedCount++;
                }

                if (injectedCount > 0 && (SvarkaLibMod.Settings?.devDebugMode ?? false))
                    SafeLogger.Info($"FactionInjector: integrated {injectedCount} item(s).");
            });
        }

        private static bool AddUniqueTags(List<string> target, List<string> source)
        {
            bool added = false;
            for (int i = 0; i < source.Count; i++)
            {
                string raw = source[i];
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string tag = raw.Trim();
                if (!target.Contains(tag))
                {
                    target.Add(tag);
                    added = true;
                }
            }
            return added;
        }
    }
}
