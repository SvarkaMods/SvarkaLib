using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml;

namespace SvarkaLib.DevStudio
{
    public static class ModProjectEngine
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        public static string CurrentProjectPath = string.Empty;

        public static string OpenProject(string folderName)
        {
            if (string.IsNullOrWhiteSpace(folderName))
                return "[ERROR] Укажите имя папки проекта.";

            string path = GetDesktopPath(folderName.Trim());
            if (!Directory.Exists(path))
                return $"[ERROR] Папка не найдена: {path}";

            CurrentProjectPath = path;
            return $"[OK] Открыт проект: {path}";
        }

        public static string CreateModStructure(string modName, string author = "SvarkaMods")
        {
            try
            {
                if (string.IsNullOrWhiteSpace(modName))
                    return "[ERROR] Укажите имя мода.";

                string display = modName.Trim();
                string safeName = Sanitize(display);
                string root = GetDesktopPath(safeName);

                WriteUtf8(Path.Combine(root, "About", "About.xml"),
                    "\u003C?xml version=\"1.0\" encoding=\"utf-8\"?\u003E\n\u003CModMetaData\u003E\n" +
                    $"  \u003Cname\u003E{EscapeXml(display)}\u003C/name\u003E\n" +
                    $"  \u003Cauthor\u003E{EscapeXml(author)}\u003C/author\u003E\n" +
                    $"  \u003CpackageId\u003E{Sanitize(author)}.{safeName}\u003C/packageId\u003E\n" +
                    "  \u003CsupportedVersions\u003E\u003Cli\u003E1.7\u003C/li\u003E\u003C/supportedVersions\u003E\n" +
                    "  \u003Cdescription\u003EСоздано в SvarkaLib DevStudio.\u003C/description\u003E\n\u003C/ModMetaData\u003E");

                WriteUtf8(Path.Combine(root, "1.7", "Defs", "Items.xml"), "\u003C?xml version=\"1.0\" encoding=\"utf-8\"?\u003E\n\u003CDefs\u003E\n\u003C/Defs\u003E");
                WriteUtf8(Path.Combine(root, "1.7", "Patches", "Patches.xml"), "\u003C?xml version=\"1.0\" encoding=\"utf-8\"?\u003E\n\u003CPatch\u003E\n\u003C/Patch\u003E");
                Directory.CreateDirectory(Path.Combine(root, "1.7", "Assemblies"));
                Directory.CreateDirectory(Path.Combine(root, "1.7", "Textures"));

                WriteUtf8(Path.Combine(root, "Source", "Main.cs"),
                    $"using Verse;\n\nnamespace {safeName}\n{{\n    [StaticConstructorOnStartup]\n    public static class Main\n    {{\n        static Main() => Log.Message(\"[{display.Replace("\\", "\\\\").Replace("\"", "\\\"")}] Loaded\");\n    }}\n}}");

                WriteUtf8(Path.Combine(root, "Source", $"{safeName}.csproj"), BuildCsproj());

                CurrentProjectPath = root;
                return $"[OK] Мод создан на Рабочем столе: {root}";
            }
            catch (Exception ex) { return $"[ERROR] {ex.Message}"; }
        }

        public static string AddTemplateFile(string relPath, string type)
        {
            if (string.IsNullOrEmpty(CurrentProjectPath))
                return "[ERROR] Сначала создайте или откройте мод.";

            string key = (type ?? string.Empty).Trim().ToLowerInvariant();
            string modNs = Sanitize(Path.GetFileName(CurrentProjectPath));

            if (key == "hook")
            {
                string cs = $"using SvarkaLib.Patching;\nusing UnityEngine;\nusing Verse;\n\nnamespace {modNs}\n{{\n    public static class CustomHooks\n    {{\n        [SvarkaHook(\"Combat.Impact\")]\n        public static void OnBulletImpact(Thing shooter, Thing hitThing, IntVec3 pos, Map map)\n        {{\n            if (hitThing is Pawn pawn)\n                Log.Message($\"[{modNs}] Попадание в {{pawn.LabelShort}}\");\n        }}\n\n        [SvarkaHook(\"Game.Loaded\")]\n        public static void OnGameLoaded() => Log.Message(\"[{modNs}] Сейв загружен!\");\n    }}\n}}";
                WriteUtf8(Path.Combine(CurrentProjectPath, "Source", "CustomHooks.cs"), cs);
                return "[OK] C#-шаблон хуков записан в Source/CustomHooks.cs";
            }

            if (key == "comp")
            {
                string cs = $"using RimWorld;\nusing Verse;\n\nnamespace {modNs}\n{{\n    public class CompProperties_Custom : CompProperties\n    {{\n        public int powerValue = 10;\n        public CompProperties_Custom() => compClass = typeof(ThingComp_Custom);\n    }}\n\n    public class ThingComp_Custom : ThingComp\n    {{\n        public CompProperties_Custom Props => (CompProperties_Custom)props;\n        public override void CompTick()\n        {{\n            if (parent.IsHashIntervalTick(250)) {{ /* Ваша логика */ }}\n        }}\n    }}\n}}";
                WriteUtf8(Path.Combine(CurrentProjectPath, "Source", "ThingComp_Custom.cs"), cs);
                return "[OK] C#-шаблон компонента записан в Source/ThingComp_Custom.cs";
            }

            if (key == "hediff")
            {
                string cs = $"using Verse;\n\nnamespace {modNs}\n{{\n    public class HediffCompProperties_Custom : HediffCompProperties\n    {{\n        public float healPerTick = 0.01f;\n        public HediffCompProperties_Custom() => compClass = typeof(HediffComp_Custom);\n    }}\n\n    public class HediffComp_Custom : HediffComp\n    {{\n        public override void CompPostTick(ref float severityAdjustment)\n        {{\n            if (Pawn.IsHashIntervalTick(250)) {{ /* Эффект статуса */ }}\n        }}\n    }}\n}}";
                WriteUtf8(Path.Combine(CurrentProjectPath, "Source", "HediffComp_Custom.cs"), cs);
                return "[OK] C#-шаблон статуса записан в Source/HediffComp_Custom.cs";
            }

            if (key == "incident")
            {
                string xmlInc = "\u003C?xml version=\"1.0\" encoding=\"utf-8\"?\u003E\n\u003CDefs\u003E\n  \u003CIncidentDef\u003E\n    \u003CdefName\u003ESvarka_CustomEvent\u003C/defName\u003E\n    \u003Clabel\u003EОсобый десант\u003C/label\u003E\n    \u003Ccategory\u003EMisc\u003C/category\u003E\n    \u003CtargetTags\u003E\u003Cli\u003EMap_PlayerHome\u003C/li\u003E\u003C/targetTags\u003E\n    \u003CworkerClass\u003ESvarkaLib.Content.SvarkaIncidentWorker\u003C/workerClass\u003E\n    \u003CbaseChance\u003E1.5\u003C/baseChance\u003E\n    \u003CletterLabel\u003EГрузовые капсулы\u003C/letterLabel\u003E\n    \u003CletterText\u003EРядом с поселением упали капсулы с припасами!\u003C/letterText\u003E\n    \u003CletterDef\u003EPositiveEvent\u003C/letterDef\u003E\n    \u003CmodExtensions\u003E\n      \u003Cli Class=\"SvarkaLib.Content.SvarkaIncidentExtension\"\u003E\n        \u003CdropPodItemDef\u003ESteel\u003C/dropPodItemDef\u003E\n        \u003CdropPodCount\u003E150\u003C/dropPodCount\u003E\n      \u003C/li\u003E\n    \u003C/modExtensions\u003E\n  \u003C/IncidentDef\u003E\n\u003C/Defs\u003E";
                WriteUtf8(Path.Combine(CurrentProjectPath, "1.7", "Defs", "Svarka_Incident.xml"), xmlInc);
                return "[OK] XML-шаблон события записан в 1.7/Defs/Svarka_Incident.xml";
            }

                     string xml = key switch
            {
                "gun" => "\u003C?xml version=\"1.0\" encoding=\"utf-8\"?\u003E\n\u003CDefs\u003E\n  \u003CThingDef ParentName=\"BaseHumanMakeableGun\"\u003E\n    \u003CdefName\u003ESvarka_CustomGun\u003C/defName\u003E\n    \u003Clabel\u003EАвтомат Сварка\u003C/label\u003E\n    \u003CgraphicData\u003E\u003CtexPath\u003EThings/Item/Equipment/WeaponRanged/AssaultRifle\u003C/texPath\u003E\u003CgraphicClass\u003EGraphic_Single\u003C/graphicClass\u003E\u003C/graphicData\u003E\n    \u003CstatBases\u003E\u003CWorkToMake\u003E25000\u003C/WorkToMake\u003E\u003CMass\u003E3.5\u003C/Mass\u003E\u003CAccuracyMedium\u003E0.75\u003C/AccuracyMedium\u003E\u003CRangedWeapon_Cooldown\u003E1.5\u003C/RangedWeapon_Cooldown\u003E\u003C/statBases\u003E\n    \u003Cverbs\u003E\u003Cli\u003E\u003CverbClass\u003EVerb_Shoot\u003C/verbClass\u003E\u003ChasStandardCommand\u003Etrue\u003C/hasStandardCommand\u003E\u003CdefaultProjectile\u003EBullet_AssaultRifle\u003C/defaultProjectile\u003E\u003CwarmupTime\u003E1.0\u003C/warmupTime\u003E\u003Crange\u003E30\u003C/range\u003E\u003CburstShotCount\u003E3\u003C/burstShotCount\u003E\u003CticksBetweenBurstShots\u003E8\u003C/ticksBetweenBurstShots\u003E\u003C/li\u003E\u003C/verbs\u003E\n  \u003C/ThingDef\u003E\n\u003C/Defs\u003E",
                "armor" => "\u003C?xml version=\"1.0\" encoding=\"utf-8\"?\u003E\n\u003CDefs\u003E\n  \u003CThingDef ParentName=\"ArmorMachineableBase\"\u003E\n    \u003CdefName\u003ESvarka_SmartArmor\u003C/defName\u003E\n    \u003Clabel\u003EБроня Сварка\u003C/label\u003E\n    \u003CgraphicData\u003E\u003CtexPath\u003EThings/Pawn/Humanlike/Apparel/FlakJacket/FlakJacket\u003C/texPath\u003E\u003CgraphicClass\u003EGraphic_Single\u003C/graphicClass\u003E\u003C/graphicData\u003E\n    \u003CstatBases\u003E\u003CWorkToMake\u003E20000\u003C/WorkToMake\u003E\u003CMaxHitPoints\u003E250\u003C/MaxHitPoints\u003E\u003CMass\u003E4.0\u003C/Mass\u003E\u003CArmorRating_Sharp\u003E0.75\u003C/ArmorRating_Sharp\u003E\u003CArmorRating_Blunt\u003E0.35\u003C/ArmorRating_Blunt\u003E\u003C/statBases\u003E\n    \u003Capparel\u003E\u003CbodyPartGroups\u003E\u003Cli\u003ETorso\u003C/li\u003E\u003Cli\u003EShoulders\u003C/li\u003E\u003C/bodyPartGroups\u003E\u003Clayers\u003E\u003Cli\u003EMiddle\u003C/li\u003E\u003C/layers\u003E\u003Ctags\u003E\u003Cli\u003EIndustrialMilitaryAdvanced\u003C/li\u003E\u003C/tags\u003E\u003C/apparel\u003E\n    \u003CmodExtensions\u003E\u003Cli Class=\"SvarkaLib.Content.SmartArmorExtension\"\u003E\u003CregenPerInterval\u003E2\u003C/regenPerInterval\u003E\u003C/li\u003E\u003C/modExtensions\u003E\n  \u003C/ThingDef\u003E\n\u003C/Defs\u003E",
                "patch" => "\u003C?xml version=\"1.0\" encoding=\"utf-8\"?\u003E\n\u003CPatch\u003E\n  \u003COperation Class=\"SvarkaLib.XmlExtensions.SvarkaPatchSet\"\u003E\n    \u003Cxpath\u003EDefs/ThingDef[defName=\"Gun_Autopistol\"]/statBases\u003C/xpath\u003E\n    \u003Ctag\u003EMarketValue\u003C/tag\u003E\n    \u003Cvalue\u003E350\u003C/value\u003E\n  \u003C/Operation\u003E\n\u003C/Patch\u003E",
                _ => null
            };

            if (xml == null) return "[ERROR] Шаблоны: gun | armor | patch | incident | hook | comp | hediff";
            WriteUtf8(Path.Combine(CurrentProjectPath, relPath), xml);
            return $"[OK] Шаблон {type} записан в {relPath}";
        }

        public static string CheckTextures()
        {
            if (string.IsNullOrEmpty(CurrentProjectPath))
                return "[ERROR] Проект не выбран.";

            string texRoot = Path.Combine(CurrentProjectPath, "1.7", "Textures");
            string[] xmlFiles = Directory.GetFiles(CurrentProjectPath, "*.xml", SearchOption.AllDirectories);
            int checkedCount = 0;
            var missing = new List<string>();
            string[] suffixes = { ".png", "_south.png", "_north.png", "_east.png" };

            foreach (string file in xmlFiles)
            {
                try
                {
                    var doc = new XmlDocument();
                    doc.Load(file);
                    XmlNodeList nodes = doc.SelectNodes("//texPath");
                    if (nodes == null) continue;

                    foreach (XmlNode n in nodes)
                    {
                        string raw = n.InnerText?.Trim();
                        if (string.IsNullOrEmpty(raw) || raw.StartsWith("Things/Item/Equipment/") || raw.StartsWith("Things/Pawn/Humanlike/Apparel/FlakJacket"))
                            continue;

                        checkedCount++;
                        string baseTex = Path.Combine(texRoot, raw.Replace('/', Path.DirectorySeparatorChar));
                        if (!suffixes.Any(suf => File.Exists(baseTex + suf)))
                            missing.Add($"{raw} ({Path.GetFileName(file)})");
                    }
                }
                catch { }
            }

            if (checkedCount == 0) return "[OK] Кастомных путей текстур в XML не найдено.";
            if (missing.Count == 0) return $"[OK] Все текстуры ({checkedCount}) найдены в 1.7/Textures!";
            return $"[WARN] Не найдены текстуры ({missing.Count}):\n - " + string.Join("\n - ", missing);
        }

        public static void CompileCurrentProject(Action<string> onOutput)
        {
            Task.Run(() =>
            {
                try
                {
                    if (string.IsNullOrEmpty(CurrentProjectPath)) { onOutput("[ERROR] Проект не выбран."); return; }
                    string src = Path.Combine(CurrentProjectPath, "Source");
                    string csproj = Directory.Exists(src) ? Directory.GetFiles(src, "*.csproj").FirstOrDefault() : null;
                    if (csproj == null) { onOutput("[ERROR] Не найден .csproj"); return; }

                    var psi = new ProcessStartInfo("dotnet", $"build \"{csproj}\" -c Release --nologo -v minimal")
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    using var p = Process.Start(psi);
                    string outTxt = p.StandardOutput.ReadToEnd().Trim();
                    string errTxt = p.StandardError.ReadToEnd().Trim();
                    p.WaitForExit();

                    if (outTxt.Length > 0) onOutput(outTxt);
                    if (errTxt.Length > 0) onOutput(errTxt);
                    onOutput(p.ExitCode == 0 ? "[OK] Сборка DLL завершена!" : $"[ERROR] Код ошибки: {p.ExitCode}");
                }
                catch (Exception ex) { onOutput($"[ERROR] {ex.Message}"); }
            });
        }

        private static string BuildCsproj()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sb = new StringBuilder();

            void AddRef(string path)
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path) && seen.Add(Path.GetFileName(path)))
                    sb.AppendLine($"    \u003CReference Include=\"{Path.GetFileNameWithoutExtension(path)}\"\u003E\u003CHintPath\u003E{path}\u003C/HintPath\u003E\u003CPrivate\u003EFalse\u003C/Private\u003E\u003C/Reference\u003E");
            }

            AddRef(typeof(ModProjectEngine).Assembly.Location);

            string managed = new[] { "RimWorldWin64_Data\\Managed", "RimWorldLinux_Data\\Managed", "Contents\\Resources\\Data\\Managed", "Managed" }
                .Select(p => Path.Combine(baseDir, p))
                .FirstOrDefault(Directory.Exists);

            if (managed != null)
            {
                foreach (string name in new[] { "Assembly-CSharp.dll", "Waylith.dll", "UnityStubs.dll" })
                    AddRef(Path.Combine(managed, name));

                if (!seen.Contains("UnityStubs.dll"))
                    foreach (string u in Directory.GetFiles(managed, "UnityEngine*.dll"))
                        AddRef(u);
            }

            return "\u003CProject Sdk=\"Microsoft.NET.Sdk\"\u003E\n  \u003CPropertyGroup\u003E\n" +
                   "    \u003CTargetFramework\u003Enet10.0\u003C/TargetFramework\u003E\n    \u003CNullable\u003Edisable\u003C/Nullable\u003E\n" +
                   "    \u003COutputPath\u003E..\\1.7\\Assemblies\\\u003C/OutputPath\u003E\n    \u003CAppendTargetFrameworkToOutputPath\u003Efalse\u003C/AppendTargetFrameworkToOutputPath\u003E\n" +
                   "  \u003C/PropertyGroup\u003E\n  \u003CItemGroup\u003E\n" + sb + "  \u003C/ItemGroup\u003E\n\u003C/Project\u003E";
        }

        private static string GetDesktopPath(string child) =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), child);

        private static void WriteUtf8(string path, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, content, Utf8NoBom);
        }

        private static string Sanitize(string raw)
        {
            string s = Regex.Replace(raw ?? string.Empty, @"[^a-zA-Z0-9_]", "");
            if (s.Length == 0) return "SvarkaCustomMod";
            return char.IsDigit(s[0]) ? "Mod_" + s : s;
        }

        private static string EscapeXml(string s) =>
            (s ?? string.Empty).Replace("&", "&amp;").Replace("\u003C", "&lt;").Replace("\u003E", "&gt;");
    }
}
   