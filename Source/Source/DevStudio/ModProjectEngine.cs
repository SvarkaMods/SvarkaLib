using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SvarkaLib.DevStudio
{
    public static class ModProjectEngine
    {
        public static string CurrentProjectPath = string.Empty;

        public static string OpenProject(string folderName)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string path = Path.Combine(desktop, folderName.Trim());
            if (!Directory.Exists(path)) return $"[ERROR] Папка не найдена: {path}";
            CurrentProjectPath = path;
            return $"[OK] Открыт проект: {path}";
        }

        public static string CreateModStructure(string modName, string author = "SvarkaMods")
        {
            try
            {
                if (string.IsNullOrWhiteSpace(modName)) return "[ERROR] Укажите имя мода.";
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string root = Path.Combine(desktop, modName.Trim());
                Directory.CreateDirectory(Path.Combine(root, "About"));
                Directory.CreateDirectory(Path.Combine(root, "1.7", "Defs"));
                Directory.CreateDirectory(Path.Combine(root, "1.7", "Patches"));
                Directory.CreateDirectory(Path.Combine(root, "1.7", "Assemblies"));
                Directory.CreateDirectory(Path.Combine(root, "Source"));

                var utf8 = new UTF8Encoding(false);
                File.WriteAllText(Path.Combine(root, "About", "About.xml"),
                    $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<ModMetaData>\n  <name>{modName}</name>\n  <author>{author}</author>\n  <packageId>{author}.{modName}</packageId>\n  <supportedVersions><li>1.7</li></supportedVersions>\n  <description>Создано в SvarkaLib DevStudio.</description>\n</ModMetaData>", utf8);

                File.WriteAllText(Path.Combine(root, "1.7", "Defs", "Items.xml"), "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Defs>\n</Defs>", utf8);
                File.WriteAllText(Path.Combine(root, "1.7", "Patches", "Patches.xml"), "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Patch>\n</Patch>", utf8);
                File.WriteAllText(Path.Combine(root, "Source", "Main.cs"), $"using Verse;\nnamespace {modName}\n{{\n    [StaticConstructorOnStartup]\n    public static class Main {{ static Main() {{ Log.Message(\"[{modName}] Loaded\"); }} }}\n}}", utf8);
                File.WriteAllText(Path.Combine(root, "Source", $"{modName}.csproj"), BuildCsproj(modName), utf8);

                CurrentProjectPath = root;
                return $"[OK] Мод создан на Рабочем столе: {root}";
            }
            catch (Exception ex) { return $"[ERROR] {ex.Message}"; }
        }

        public static string AddTemplateFile(string relPath, string type)
        {
            if (string.IsNullOrEmpty(CurrentProjectPath)) return "[ERROR] Сначала создайте или откройте мод.";
            string xml = type.ToLowerInvariant() switch
            {
                "gun" => "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Defs>\n  <ThingDef ParentName=\"BaseHumanMakeableGun\">\n    <defName>Svarka_CustomGun</defName>\n    <label>Автомат Сварка</label>\n    <graphicData><texPath>Things/Item/Equipment/WeaponRanged/AssaultRifle</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>\n    <statBases><WorkToMake>25000</WorkToMake><Mass>3.5</Mass><AccuracyMedium>0.75</AccuracyMedium><RangedWeapon_Cooldown>1.5</RangedWeapon_Cooldown></statBases>\n    <verbs><li><verbClass>Verb_Shoot</verbClass><hasStandardCommand>true</hasStandardCommand><defaultProjectile>Bullet_AssaultRifle</defaultProjectile><warmupTime>1.0</warmupTime><range>30</range><burstShotCount>3</burstShotCount><ticksBetweenBurstShots>8</ticksBetweenBurstShots></li></verbs>\n  </ThingDef>\n</Defs>",
                "armor" => "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Defs>\n  <ThingDef ParentName=\"ArmorMachineableBase\">\n    <defName>Svarka_SmartArmor</defName>\n    <label>Броня Сварка</label>\n    <graphicData><texPath>Things/Pawn/Humanlike/Apparel/FlakJacket/FlakJacket</texPath><graphicClass>Graphic_Single</graphicClass></graphicData>\n    <statBases><WorkToMake>20000</WorkToMake><MaxHitPoints>250</MaxHitPoints><Mass>4.0</Mass><ArmorRating_Sharp>0.75</ArmorRating_Sharp><ArmorRating_Blunt>0.35</ArmorRating_Blunt></statBases>\n    <apparel><bodyPartGroups><li>Torso</li><li>Shoulders</li></bodyPartGroups><layers><li>Middle</li></layers><tags><li>IndustrialMilitaryAdvanced</li></tags></apparel>\n    <modExtensions><li Class=\"SvarkaLib.Content.SmartArmorExtension\"><regenPerInterval>2</regenPerInterval></li></modExtensions>\n  </ThingDef>\n</Defs>",
                "patch" => "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Patch>\n  <Operation Class=\"SvarkaLib.XmlExtensions.SvarkaPatchSet\">\n    <xpath>Defs/ThingDef[defName=\"Gun_Autopistol\"]/statBases</xpath>\n    <tag>MarketValue</tag>\n    <value>350</value>\n  </Operation>\n</Patch>",
                _ => null
            };
            if (xml == null) return "[ERROR] Доступные шаблоны: gun, armor, patch";
            string full = Path.Combine(CurrentProjectPath, relPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, xml, new UTF8Encoding(false));
            return $"[OK] Шаблон {type} записан в {relPath}";
        }

        public static void CompileCurrentProject(Action<string> onOutput)
        {
            Task.Run(() =>
            {
                try
                {
                    if (string.IsNullOrEmpty(CurrentProjectPath)) { onOutput("[ERROR] Проект не выбран."); return; }
                    string csproj = Directory.GetFiles(Path.Combine(CurrentProjectPath, "Source"), "*.csproj").FirstOrDefault();
                    if (csproj == null) { onOutput("[ERROR] Не найден .csproj"); return; }

                    var psi = new ProcessStartInfo("dotnet", $"build \"{csproj}\" -c Release --nologo -v minimal")
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    using var p = Process.Start(psi);
                    string outText = p.StandardOutput.ReadToEnd();
                    string errText = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    if (!string.IsNullOrWhiteSpace(outText)) onOutput(outText.Trim());
                    if (!string.IsNullOrWhiteSpace(errText)) onOutput(errText.Trim());
                    onOutput(p.ExitCode == 0 ? "[OK] Сборка DLL завершена!" : $"[ERROR] Код ошибки: {p.ExitCode}");
                }
                catch (Exception ex) { onOutput($"[ERROR] {ex.Message}"); }
            });
        }

        private static string BuildCsproj(string modName)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string modsDir = Path.Combine(baseDir, "Mods");
            string sb = "";
            foreach (string dll in new[] { "Assembly-CSharp.dll", "Waylith.dll", "UnityStubs.dll", "SvarkaLib.dll" })
            {
                string found = Directory.Exists(modsDir) ? Directory.GetFiles(modsDir, dll, SearchOption.AllDirectories).FirstOrDefault() : null;
                if (found == null) found = Directory.GetFiles(baseDir, dll, SearchOption.AllDirectories).FirstOrDefault();
                if (found != null)
                    sb += $"    <Reference Include=\"{Path.GetFileNameWithoutExtension(dll)}\"><HintPath>{found}</HintPath><Private>False</Private></Reference>\n";
            }
            return $"<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n    <Nullable>disable</Nullable>\n    <OutputPath>..\\1.7\\Assemblies\\</OutputPath>\n    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>\n  </PropertyGroup>\n  <ItemGroup>\n{sb}  </ItemGroup>\n</Project>";
        }
    }
}
