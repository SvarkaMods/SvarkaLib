using System;
using System.Collections.Generic;
using System.Xml;
using Verse;
using SvarkaLib.Core;

namespace SvarkaLib.XmlExtensions
{
    public class SvarkaPatchIfModLoaded : PatchOperation
    {
        public string packageId;
        public PatchOperation match;

        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrWhiteSpace(packageId))
                return true;

            string normalizedId = packageId.Trim().ToLowerInvariant();
            if (!ModsConfig.IsActive(normalizedId))
                return true;

            if (match == null)
                return true;

            return match.Apply(xml);
        }
    }

    public class SvarkaPatchRemove : PatchOperationPathed
    {
        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrWhiteSpace(xpath))
            {
                SafeLogger.WarnOnce("SvarkaPatchRemove: xpath не задан — операция пропущена.");
                return true;
            }

            XmlNodeList nodes = null;
            try
            {
                nodes = xml.SelectNodes(xpath);
            }
            catch (Exception ex)
            {
                SafeLogger.WarnOnce($"SvarkaPatchRemove: некорректный xpath '{xpath}' ({ex.Message}) — операция пропущена.");
                return true;
            }

            if (nodes == null || nodes.Count == 0)
            {
                SafeLogger.WarnOnce($"SvarkaPatchRemove: по xpath '{xpath}' не найдено ни одного узла — операция пропущена.");
                return true;
            }

            List<XmlNode> toRemove = new List<XmlNode>(nodes.Count);
            foreach (XmlNode node in nodes)
            {
                if (node != null)
                    toRemove.Add(node);
            }

            foreach (XmlNode node in toRemove)
            {
                node.ParentNode?.RemoveChild(node);
            }

            return true;
        }
    }
}
