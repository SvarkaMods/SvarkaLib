using System;
using System.Reflection;
using System.Xml;
using SvarkaLib.Core;
using Verse;

namespace SvarkaLib.XmlExtensions
{
    public class SvarkaPatchCopy : PatchOperationPathed
    {
        public string sourceXpath;

        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrWhiteSpace(xpath) || string.IsNullOrWhiteSpace(sourceXpath))
            {
                SafeLogger.WarnOnce("[SvarkaPatchCopy] xpath или sourceXpath не задан — патч пропущен.");
                return true;
            }

            XmlNode sourceNode;
            XmlNodeList targets;
            try
            {
                sourceNode = xml.SelectSingleNode(sourceXpath);
                targets = xml.SelectNodes(xpath);
            }
            catch (Exception ex)
            {
                SafeLogger.WarnOnce($"[SvarkaPatchCopy] Ошибка XPath: {ex.Message}");
                return true;
            }

            if (sourceNode == null || targets == null || targets.Count == 0)
            {
                SafeLogger.WarnOnce($"[SvarkaPatchCopy] Не найден источник '{sourceXpath}' или цель '{xpath}'.");
                return true;
            }

            foreach (XmlNode target in targets)
            {
                if (target == null) continue;
                XmlNode existing = target.SelectSingleNode(sourceNode.Name);
                XmlNode imported = xml.ImportNode(sourceNode, deep: true);

                if (existing != null)
                    target.ReplaceChild(imported, existing);
                else
                    target.AppendChild(imported);
            }

            return true;
        }
    }

    public class SvarkaPatchReplaceText : PatchOperationPathed
    {
        public string find;
        public string replace;

                protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrWhiteSpace(xpath) || string.IsNullOrEmpty(find))
            {
                SafeLogger.WarnOnce("[SvarkaPatchReplaceText] xpath или find не задан — патч пропущен.");
                return true;
            }

            XmlNodeList nodes;
            try
            {
                nodes = xml.SelectNodes(xpath);
            }
            catch (Exception ex)
            {
                SafeLogger.WarnOnce($"[SvarkaPatchReplaceText] Некорректный XPath '{xpath}': {ex.Message}");
                return true;
            }

            if (nodes == null || nodes.Count == 0)
                return true;

            string replacement = replace ?? string.Empty;
            foreach (XmlNode node in nodes)
            {
                if (node == null) continue;

                if (node is XmlAttribute attr && attr.Value != null)
                {
                    attr.Value = attr.Value.Replace(find, replacement);
                }
                else if (node is XmlText textNode && textNode.Value != null)
                {
                    textNode.Value = textNode.Value.Replace(find, replacement);
                }
                else if (node is XmlElement elem)
                {
                    bool isLeaf = !elem.HasChildNodes || (elem.ChildNodes.Count == 1 && elem.FirstChild is XmlText);
                    if (!isLeaf)
                    {
                        SafeLogger.WarnOnce($"[SvarkaPatchReplaceText] Узел '{elem.Name}' по xpath '{xpath}' содержит дочерние теги и пропущен во избежание их затирания.");
                        continue;
                    }

                                        if (!string.IsNullOrEmpty(elem.InnerText))
                        elem.InnerText = elem.InnerText.Replace(find, replacement);
                }
            }

            return true;
        }
    }

    public class SvarkaPatchTexture : PatchOperationPathed
    {
        public string texPath;
        public string shaderType;

        public string drawSize;

        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrWhiteSpace(xpath))
            {
                SafeLogger.WarnOnce("[SvarkaPatchTexture] xpath не задан — патч пропущен.");
                return true;
            }

            XmlNodeList targets;
            try
            {
                targets = xml.SelectNodes(xpath);
            }
            catch (Exception ex)
            {
                SafeLogger.WarnOnce($"[SvarkaPatchTexture] Некорректный XPath '{xpath}': {ex.Message}");
                return true;
            }

            if (targets == null || targets.Count == 0)
                return true;

            foreach (XmlNode target in targets)
            {
                if (target is not XmlElement) continue;

                XmlNode graphicNode = target.SelectSingleNode("graphicData");
                if (graphicNode == null)
                {
                    graphicNode = xml.CreateElement("graphicData");
                    target.AppendChild(graphicNode);
                }

                if (!string.IsNullOrWhiteSpace(texPath))
                    QuickXmlParser.SetOrAddNode(xml, graphicNode, "texPath", texPath.Trim());

                if (!string.IsNullOrWhiteSpace(shaderType))
                    QuickXmlParser.SetOrAddNode(xml, graphicNode, "shaderType", shaderType.Trim());

                if (!string.IsNullOrWhiteSpace(drawSize))
                    QuickXmlParser.SetOrAddNode(xml, graphicNode, "drawSize", drawSize.Trim());
            }

            return true;
        }
    }

    public class SvarkaPatchIfSetting : PatchOperation
    {
        public string modClass;
        public string settingField;
        public PatchOperation match;
        public PatchOperation nomatch;

        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrWhiteSpace(modClass) || string.IsNullOrWhiteSpace(settingField))
            {
                SafeLogger.WarnOnce("[SvarkaPatchIfSetting] Не указан modClass или settingField.");
                return true;
            }

            bool isEnabled = ReadBoolSetting(modClass.Trim(), settingField.Trim());
            PatchOperation branch = isEnabled ? match : nomatch;
            return branch == null || branch.Apply(xml);
        }

        private static bool ReadBoolSetting(string typeName, string fieldName)
        {
            Type modType = GenTypes.GetTypeInAnyAssembly(typeName);
            if (modType == null) return false;

            Mod modInstance = LoadedModManager.GetMod(modType);
            if (modInstance == null) return false;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            FieldInfo directField = modType.GetField(fieldName, flags);
            if (directField?.FieldType == typeof(bool))
                return (bool)directField.GetValue(modInstance);

            object settingsObj = modType.GetField("Settings", flags)?.GetValue(modInstance)
                              ?? modType.GetField("settings", flags)?.GetValue(modInstance)
                              ?? modType.GetProperty("Settings", flags)?.GetValue(modInstance)
                              ?? modType.GetProperty("settings", flags)?.GetValue(modInstance);

            if (settingsObj == null) return false;

            FieldInfo settingProp = settingsObj.GetType().GetField(fieldName, flags);
            return settingProp?.FieldType == typeof(bool) && (bool)settingProp.GetValue(settingsObj);
        }
    }
}
