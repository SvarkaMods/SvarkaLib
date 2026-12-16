using System.Xml;

using Verse;

using SvarkaLib.Core;

namespace SvarkaLib.XmlExtensions
{
    /// <summary>
    /// Мягкий XML-патч: задаёт или обновляет значение дочернего тега
    /// у узлов, найденных по xpath.
    ///
    /// Отличие от стандартного PatchOperationReplace/Add:
    /// если по xpath ничего не найдено (например, у игрока не стоит
    /// опциональный мод), операция НЕ считается провалом — ошибок в логе
    /// не будет, только одно тихое предупреждение.
    ///
    /// Пример использования в Patches/*.xml:
    /// <code>
    /// <Operation Class="SvarkaLib.XmlExtensions.SvarkaPatchSet">
    ///   <xpath>Defs/ThingDef[defName="MyGun"]/statBases</xpath>
    ///   <tag>MarketValue</tag>
    ///   <value>250</value>
    /// </Operation>
    /// </code>
    /// </summary>
    public class SvarkaPatchSet : PatchOperationPathed
    {
        /// <summary>Имя дочернего тега, который нужно задать или обновить.</summary>
        public string tag;

        /// <summary>Новое строковое значение тега.</summary>
        public string value;

        /// <summary>
        /// Описание операции для лога (опционально).
        /// Если не задано — генерируется из tag и xpath.
        /// </summary>
        public string label;

        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (string.IsNullOrEmpty(tag))
            {
                SafeLogger.WarnOnce(
                    "SvarkaPatchSet: не задан <tag> — патч пропущен (xpath: " +
                    (xpath ?? "null") + ").");
                return true;
            }

            // Если value не задан — считаем его пустой строкой (очистка тега).
            string newValue = value ?? string.Empty;

            XmlNodeList nodes = null;
            try
            {
                nodes = xml.SelectNodes(xpath);
            }
            catch (System.Exception ex)
            {
                // Битый xpath — это проблема самого патча, но крашить загрузку не стоит.
                SafeLogger.WarnOnce(
                    $"SvarkaPatchSet: некорректный xpath \"{xpath}\" ({ex.Message}). Патч пропущен.");
                return true;
            }

            if (nodes == null || nodes.Count == 0)
            {
                // Целевой мод не установлен / узла нет — это НЕ ошибка.
                SafeLogger.WarnOnce(
                    $"SvarkaPatchSet: по xpath \"{xpath}\" ничего не найдено — " +
                    $"тег <{tag}> не применён (вероятно, отсутствует опциональный мод).");
                return true;
            }

            foreach (XmlNode node in nodes)
            {
                QuickXmlParser.SetOrAddNode(xml, node, tag, newValue);
            }

            return true;
        }

        /// <summary>
        /// Человекочитаемое описание в логе патчей (Debug action "Print patch list").
        /// </summary>
        public override string ToString()
        {
            return string.IsNullOrEmpty(label)
                ? $"SvarkaPatchSet: xpath=\"{xpath}\", tag=<{tag}>, value=\"{value}\""
                : $"SvarkaPatchSet ({label}): xpath=\"{xpath}\", tag=<{tag}>, value=\"{value}\"";
        }
    }
}
