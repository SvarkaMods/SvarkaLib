using System;
using System.Globalization;
using System.Xml;
using Verse;
using SvarkaLib.Core;

namespace SvarkaLib.XmlExtensions
{
    public class SvarkaPatchMath : PatchOperationPathed
    {
        public string operation;
        public float operand;

        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrWhiteSpace(xpath))
            {
                SafeLogger.WarnOnce("[SvarkaPatchMath] xpath is empty; patch skipped.");
                return true;
            }

            XmlNodeList nodes;
            try
            {
                nodes = xml.SelectNodes(xpath);
            }
            catch (Exception ex)
            {
                SafeLogger.WarnOnce(
                    $"[SvarkaPatchMath] invalid xpath '{xpath}': " +
                    $"{ex.GetType().Name}: {ex.Message}");
                return true;
            }

            if (nodes == null || nodes.Count == 0)
            {
                SafeLogger.WarnOnce(
                    $"[SvarkaPatchMath] no node found for xpath '{xpath}'.");
                return true;
            }

            string op = (operation ?? string.Empty).Trim().ToLowerInvariant();
            if (op != "add" && op != "multiply" && op != "set")
            {
                SafeLogger.WarnOnce(
                    $"[SvarkaPatchMath] unknown operation '{operation}' " +
                    $"for xpath '{xpath}'.");
                return true;
            }

            foreach (XmlNode node in nodes)
            {
                if (node == null)
                    continue;

                string raw = ReadNodeValue(node);
                if (!float.TryParse(
                        raw,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out float current))
                {
                    SafeLogger.WarnOnce(
                        $"[SvarkaPatchMath] non-numeric value '{raw}' " +
                        $"at '{xpath}' (node '{node.Name}').");
                    continue;
                }

                float result;
                switch (op)
                {
                    case "add":
                        result = current + operand;
                        break;
                    case "multiply":
                        result = current * operand;
                        break;
                    default:
                        result = operand;
                        break;
                }

                if (float.IsNaN(result) || float.IsInfinity(result))
                {
                    SafeLogger.WarnOnce(
                        $"[SvarkaPatchMath] non-finite result for " +
                        $"xpath '{xpath}' (node '{node.Name}').");
                    continue;
                }

                WriteNodeValue(
                    node,
                    result.ToString("R", CultureInfo.InvariantCulture));
            }

            return true;
        }

        private static string ReadNodeValue(XmlNode node)
        {
            if (node is XmlAttribute attribute)
                return attribute.Value;

            return node.InnerText;
        }

        private static void WriteNodeValue(XmlNode node, string value)
        {
            if (node is XmlAttribute attribute)
            {
                attribute.Value = value;
                return;
            }

            node.InnerText = value;
        }
    }

    public class SvarkaPatchAddList : PatchOperationPathed
    {
        public string itemValue;

        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrWhiteSpace(xpath))
            {
                SafeLogger.WarnOnce("[SvarkaPatchAddList] xpath is empty; patch skipped.");
                return true;
            }

            if (string.IsNullOrWhiteSpace(itemValue))
            {
                SafeLogger.WarnOnce(
                    $"[SvarkaPatchAddList] itemValue is empty " +
                    $"for xpath '{xpath}'; patch skipped.");
                return true;
            }

            XmlNode parent;
            try
            {
                parent = xml.SelectSingleNode(xpath);
            }
            catch (Exception ex)
            {
                SafeLogger.WarnOnce(
                    $"[SvarkaPatchAddList] invalid xpath '{xpath}': " +
                    $"{ex.GetType().Name}: {ex.Message}");
                return true;
            }

            if (parent == null)
            {
                SafeLogger.WarnOnce(
                    $"[SvarkaPatchAddList] no parent node found " +
                    $"for xpath '{xpath}'.");
                return true;
            }

            if (parent is not XmlElement)
            {
                SafeLogger.WarnOnce(
                    $"[SvarkaPatchAddList] xpath '{xpath}' does not " +
                    $"point to an XML element.");
                return true;
            }

            string value = itemValue.Trim();

            foreach (XmlNode child in parent.ChildNodes)
            {
                if (child is XmlElement element &&
                    string.Equals(element.Name, "li", StringComparison.Ordinal))
                {
                    string existing = element.InnerText;
                    if (string.Equals(
                            existing.Trim(),
                            value,
                            StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            XmlDocument owner = parent.OwnerDocument ?? xml;
            XmlElement newLi = owner.CreateElement("li");
            newLi.InnerText = value;
            parent.AppendChild(newLi);

            return true;
        }
    }
}