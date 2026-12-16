using System;
using System.Globalization;
using System.Xml;
using SvarkaLib.Core;

namespace SvarkaLib.XmlExtensions
{
    public static class QuickXmlParser
    {
        public static T GetValueOrDefault<T>(XmlNode parent, string tagName, T defaultValue)
        {
            if (parent == null || string.IsNullOrEmpty(tagName))
                return defaultValue;

            try
            {
                XmlNode node = parent.SelectSingleNode(tagName);
                if (node == null || string.IsNullOrWhiteSpace(node.InnerText))
                    return defaultValue;

                return (T)ConvertValue(node.InnerText, typeof(T), defaultValue);
            }
            catch (Exception ex)
            {
                SafeLogger.WarnOnce(
                    $"QuickXmlParser: не удалось прочитать <{tagName}> как {typeof(T).Name}: {ex.Message}");
                return defaultValue;
            }
        }

        public static void SetOrAddNode(XmlDocument doc, XmlNode parent, string tagName, string value)
        {
            if (doc == null || parent == null || string.IsNullOrEmpty(tagName))
            {
                SafeLogger.WarnOnce("QuickXmlParser.SetOrAddNode: doc, parent или tagName == null.");
                return;
            }

            try
            {
                XmlNode node = parent.SelectSingleNode(tagName);
                if (node != null)
                {
                    node.InnerText = value ?? string.Empty;
                    return;
                }

                XmlElement element = doc.CreateElement(tagName);
                element.InnerText = value ?? string.Empty;

                if (parent is XmlDocument ownerDoc && ownerDoc.DocumentElement != null)
                    ownerDoc.DocumentElement.AppendChild(element);
                else
                    parent.AppendChild(element);
            }
            catch (Exception ex)
            {
                SafeLogger.WarnOnce(
                    $"QuickXmlParser: не удалось задать <{tagName}> = \"{value}\": {ex.Message}");
            }
        }

        private static object ConvertValue(string text, Type targetType, object defaultValue)
        {
            if (targetType == typeof(string))
                return text;

            if (targetType == typeof(bool))
            {
                switch (text.Trim().ToLowerInvariant())
                {
                    case "true":
                    case "1":
                        return true;
                    case "false":
                    case "0":
                        return false;
                    default:
                        return defaultValue;
                }
            }

            if (targetType == typeof(int))
            {
                if (int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
                    return i;
                if (float.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
                    return (int)f;
                return defaultValue;
            }

            if (targetType == typeof(float))
            {
                if (float.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
                    return f;
                return defaultValue;
            }

            if (targetType == typeof(double))
            {
                if (double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                    return d;
                return defaultValue;
            }

            if (targetType.IsEnum)
            {
                try
                {
                    return Enum.Parse(targetType, text.Trim(), ignoreCase: true);
                }
                catch (ArgumentException)
                {
                    return defaultValue;
                }
            }

            try
            {
                return Convert.ChangeType(text.Trim(), targetType, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return defaultValue;
            }
        }
    }
}
