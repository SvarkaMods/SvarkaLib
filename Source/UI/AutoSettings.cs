using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace SvarkaLib.Settings
{
    public enum SvarkaSettingMode
    {
        Default,
        Percentage,
        TimeTicks
    }

    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class SvarkaSettingAttribute : Attribute
    {
        public string Label { get; }
        public float Min { get; }
        public float Max { get; }
        public string Tooltip { get; set; }
        public SvarkaSettingMode Mode { get; set; } = SvarkaSettingMode.Default;

        public SvarkaSettingAttribute(string label, float min = 0f, float max = 100f)
        {
            Label = label ?? string.Empty;
            Min = min;
            Max = max;
        }
    }

    public static class AutoSettings
    {
        private readonly struct CachedSetting
        {
            public readonly FieldInfo Field;
            public readonly SvarkaSettingAttribute Attr;

            public CachedSetting(FieldInfo field, SvarkaSettingAttribute attr)
            {
                Field = field;
                Attr = attr;
            }
        }

        private static readonly Dictionary<Type, List<CachedSetting>> Cache = new Dictionary<Type, List<CachedSetting>>();
        private static readonly Dictionary<Type, Vector2> ScrollPositions = new Dictionary<Type, Vector2>();
        private static readonly Dictionary<Type, float> ContentHeights = new Dictionary<Type, float>();

        public static void DrawSettingsAuto(object target, Rect rect)
        {
            if (target == null) return;

            Type type = target.GetType();
            List<CachedSetting> entries = GetCachedFields(type);
            if (entries.Count == 0) return;

            ScrollPositions.TryGetValue(type, out Vector2 scrollPos);
            float viewHeight = ContentHeights.TryGetValue(type, out float h) ? h : rect.height;

            Rect viewRect = new Rect(0f, 0f, rect.width - 20f, Mathf.Max(rect.height, viewHeight));
            Widgets.BeginScrollView(rect, ref scrollPos, viewRect);

            Listing_Standard listing = new Listing_Standard();
            listing.Begin(viewRect);

            for (int i = 0; i < entries.Count; i++)
            {
                FieldInfo field = entries[i].Field;
                SvarkaSettingAttribute attr = entries[i].Attr;
                Type ft = field.FieldType;
                TipSignal? tip = string.IsNullOrEmpty(attr.Tooltip) ? null : new TipSignal(attr.Tooltip);

                if (ft == typeof(bool))
                {
                    bool val = (bool)field.GetValue(target);
                    listing.CheckboxLabeled(attr.Label, ref val, attr.Tooltip);
                    field.SetValue(target, val);
                }
                else if (ft == typeof(int))
                {
                    int val = (int)field.GetValue(target);
                    string text = attr.Mode == SvarkaSettingMode.TimeTicks
                        ? $"{attr.Label}: {val.ToStringTicksToPeriodVerbose()}"
                        : $"{attr.Label}: {val}";

                    listing.Label(text, -1f, tip);
                    int next = Mathf.RoundToInt(listing.Slider(val, attr.Min, attr.Max));
                    if (next != val) field.SetValue(target, next);
                }
                else if (ft == typeof(float))
                {
                    float val = (float)field.GetValue(target);
                    string text = attr.Mode == SvarkaSettingMode.Percentage
                        ? $"{attr.Label}: {val.ToStringPercent()}"
                        : $"{attr.Label}: {val:F2}";

                    listing.Label(text, -1f, tip);
                    float next = listing.Slider(val, attr.Min, attr.Max);
                    if (Math.Abs(next - val) > 0.0001f) field.SetValue(target, next);
                }
                else if (ft == typeof(string))
                {
                    string val = (string)field.GetValue(target) ?? string.Empty;
                    listing.Label(attr.Label, -1f, tip);
                    string next = listing.TextEntry(val);
                    if (next != val) field.SetValue(target, next);
                }
            }

            ContentHeights[type] = listing.CurHeight + 20f;
            listing.End();
            Widgets.EndScrollView();
            ScrollPositions[type] = scrollPos;
        }

        private static List<CachedSetting> GetCachedFields(Type type)
        {
            if (Cache.TryGetValue(type, out List<CachedSetting> list))
                return list;

            list = new List<CachedSetting>();
            FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < fields.Length; i++)
            {
                var attr = fields[i].GetCustomAttribute<SvarkaSettingAttribute>();
                if (attr != null)
                    list.Add(new CachedSetting(fields[i], attr));
            }

            Cache[type] = list;
            return list;
        }
    }
}
