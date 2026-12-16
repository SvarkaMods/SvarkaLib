using System;
using System.Reflection;
using SvarkaLib.Core;
using UnityEngine;
using Verse;

namespace SvarkaLib.UI
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SvarkaSettingAttribute : Attribute
    {
        public string Label { get; }
        public float Min { get; }
        public float Max { get; }

        public SvarkaSettingAttribute(string label, float min = 0f, float max = 100f)
        {
            Label = label;
            Min = min;
            Max = max > min ? max : min + 1f;
        }
    }

    public static class AutoSettings
    {
        public static void DrawSettingsAuto(ModSettings settings, Rect inRect)
        {
            if (settings == null) return;

            SafeLogger.RunSafe("AutoSettings.Draw", () =>
            {
                Listing_Standard listing = new Listing_Standard();
                listing.Begin(inRect);

                FieldInfo[] fields = settings.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
                for (int i = 0; i < fields.Length; i++)
                {
                    FieldInfo f = fields[i];
                    var attr = f.GetCustomAttribute<SvarkaSettingAttribute>();
                    if (attr == null) continue;

                    if (f.FieldType == typeof(bool))
                    {
                        bool val = (bool)f.GetValue(settings);
                        listing.CheckboxLabeled(attr.Label, ref val);
                        f.SetValue(settings, val);
                    }
                    else if (f.FieldType == typeof(int))
                    {
                        int val = (int)f.GetValue(settings);
                        val = (int)Math.Round(listing.SliderLabeled($"{attr.Label}: {val}", val, attr.Min, attr.Max));
                        f.SetValue(settings, val);
                    }
                    else if (f.FieldType == typeof(float))
                    {
                        float val = (float)f.GetValue(settings);
                        val = listing.SliderLabeled($"{attr.Label}: {val:F2}", val, attr.Min, attr.Max);
                        f.SetValue(settings, val);
                    }
                    else if (f.FieldType == typeof(string))
                    {
                        string val = (string)f.GetValue(settings) ?? string.Empty;
                        val = listing.TextEntryLabeled(attr.Label + ": ", val);
                        f.SetValue(settings, val);
                    }
                }

                listing.End();
            });
        }
    }
}
