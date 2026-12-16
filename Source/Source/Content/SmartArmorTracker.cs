#nullable enable

using System.Collections.Generic;
using RimWorld;
using Verse;
using SvarkaLib.Scheduling;
using SvarkaLib.Settings;

namespace SvarkaLib.Content;

public class SmartArmorExtension : DefModExtension
{
    public int regenPerInterval = 1;
    public bool blockToxicGas = false;
}

public static class SmartArmorTracker
{
    private const string TaskId = "SvarkaLib.ArmorRegen";
    private const int DefaultIntervalTicks = 250;

    public static void Init()
    {
        int interval = SvarkaLibMod.Settings?.armorRegenIntervalTicks ?? DefaultIntervalTicks;
        if (interval <= 0) interval = DefaultIntervalTicks;
        TickScheduler.RegisterEveryNTicks(TaskId, interval, OnArmorRegenTick);
    }

    public static void Shutdown()
    {
        TickScheduler.Unregister(TaskId);
    }

    private static void OnArmorRegenTick()
    {
        if (SvarkaLibMod.Settings != null && !SvarkaLibMod.Settings.enableCombatExtensions)
            return;

        IReadOnlyList<Pawn> pawns = PawnsFinder.AllMaps_Spawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (pawn == null || pawn.Dead || pawn.Destroyed || pawn.Map == null)
                continue;

            List<Apparel>? worn = pawn.apparel?.WornApparel;
            if (worn == null || worn.Count == 0)
                continue;

            for (int j = 0; j < worn.Count; j++)
            {
                Apparel item = worn[j];
                if (item == null || item.Destroyed)
                    continue;

                SmartArmorExtension? ext = item.def.GetModExtension<SmartArmorExtension>();
                if (ext == null || ext.regenPerInterval <= 0)
                    continue;

                int max = item.MaxHitPoints;
                int current = item.HitPoints;
                if (current >= max)
                    continue;

                int newHp = current + ext.regenPerInterval;
                item.HitPoints = newHp > max ? max : newHp;
            }
        }
    }
}
