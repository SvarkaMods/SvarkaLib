using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using SvarkaLib.Core;
using UnityEngine;
using Verse;

namespace SvarkaLib.UI
{
    public class ChangelogEntry
    {
        public string ModName;
        public string PackageId;
        public string Version;
        public string Text;
    }

    public static class SvarkaChangelogManager
    {
        private static readonly string CachePath = Path.Combine(GenFilePaths.ConfigFolderPath, "SvarkaLib_SeenChangelogs.txt");

        public static void CheckAllMods()
        {
            SafeLogger.RunSafe("SvarkaChangelogManager", () =>
            {
                var seen = LoadSeen();
                var entries = new List<ChangelogEntry>();
                bool updated = false;

                foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading)
                {
                    if (mod == null || string.IsNullOrEmpty(mod.RootDir)) continue;
                    string xmlPath = Path.Combine(mod.RootDir, "SvarkaChangelog.xml");
                    if (!File.Exists(xmlPath)) continue;

                    try
                    {
                        var doc = new XmlDocument();
                        doc.Load(xmlPath);
                        string ver = doc.SelectSingleNode("//version")?.InnerText?.Trim() ?? "1.0";
                        string text = doc.SelectSingleNode("//text")?.InnerText?.Trim() ?? string.Empty;
                        if (string.IsNullOrEmpty(text)) continue;

                        string key = $"{mod.PackageIdPlayerFacing}:{ver}";
                        if (seen.Add(key))
                        {
                            entries.Add(new ChangelogEntry
                            {
                                ModName = mod.Name,
                                PackageId = mod.PackageIdPlayerFacing,
                                Version = ver,
                                Text = text
                            });
                            updated = true;
                        }
                    }
                    catch { }
                }

                if (updated) SaveSeen(seen);
                if (entries.Count > 0)
                    LongEventHandler.ExecuteWhenFinished(() => Find.WindowStack.Add(new SvarkaChangelogWindow(entries)));
            });
        }

        private static HashSet<string> LoadSeen()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(CachePath))
            {
                foreach (string line in File.ReadAllLines(CachePath))
                    if (!string.IsNullOrWhiteSpace(line)) set.Add(line.Trim());
            }
            return set;
        }

        private static void SaveSeen(HashSet<string> seen)
        {
            try { File.WriteAllLines(CachePath, seen); }
            catch { }
        }
    }

    public class SvarkaChangelogWindow : Window
    {
        private readonly List<ChangelogEntry> entries;
        private Vector2 scrollPos;

        public override Vector2 InitialSize => new Vector2(640f, 500f);

        public SvarkaChangelogWindow(List<ChangelogEntry> entries)
        {
            this.entries = entries;
            doCloseX = true;
            doCloseButton = true;
            forcePause = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            GUI.color = new Color(0.98f, 0.45f, 0.09f);
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f), "Обновления модов (SvarkaLib)");
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            Rect outRect = new Rect(inRect.x, inRect.y + 38f, inRect.width, inRect.height - 84f);
            float totalH = 20f;
            foreach (var e in entries)
                totalH += Text.CalcHeight(e.Text, outRect.width - 24f) + 46f;

            Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, Mathf.Max(outRect.height, totalH));
            Widgets.BeginScrollView(outRect, ref scrollPos, viewRect);

            float y = 0f;
            foreach (var e in entries)
            {
                GUI.color = new Color(0.98f, 0.75f, 0.14f);
                Widgets.Label(new Rect(4f, y, viewRect.width, 24f), $"{e.ModName} — v{e.Version}");
                GUI.color = Color.white;
                y += 26f;

                float h = Text.CalcHeight(e.Text, viewRect.width - 8f);
                Widgets.Label(new Rect(4f, y, viewRect.width - 8f, h), e.Text);
                y += h + 12f;

                Widgets.DrawLineHorizontal(0f, y, viewRect.width);
                y += 8f;
            }

            Widgets.EndScrollView();
        }
    }
}
