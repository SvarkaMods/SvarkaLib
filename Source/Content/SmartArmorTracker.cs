#nullable enable

using System;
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
    public float healWearerPerInterval = 0f;
    public float restoreFoodPerInterval = 0f;
    public float restoreRestPerInterval = 0f;
}

public class SmartItemExtension : DefModExtension
{
    public HediffDef? passiveHediffWhenCarried;
    public float hediffSeverity = 0.5f;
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

            bool hasGasProtection = false;
            float totalHeal = 0f;
            float totalFood = 0f;
            float totalRest = 0f;

            List<Apparel>? worn = pawn.apparel?.WornApparel;
            if (worn != null)
            {
                for (int j = 0; j < worn.Count; j++)
                {
                    Apparel item = worn[j];
                    if (item == null || item.Destroyed)
                        continue;

                    SmartArmorExtension? ext = item.def.GetModExtension<SmartArmorExtension>();
                    if (ext == null)
                        continue;

                    if (ext.blockToxicGas) hasGasProtection = true;
                    if (ext.healWearerPerInterval > 0f) totalHeal += ext.healWearerPerInterval;
                    if (ext.restoreFoodPerInterval > 0f) totalFood += ext.restoreFoodPerInterval;
                    if (ext.restoreRestPerInterval > 0f) totalRest += ext.restoreRestPerInterval;

                    if (ext.regenPerInterval > 0 && item.HitPoints < item.MaxHitPoints)
                    {
                        int max = item.MaxHitPoints;
                        int newHp = item.HitPoints + ext.regenPerInterval;
                        item.HitPoints = newHp > max ? max : newHp;
                    }
                }
            }

            ThingOwner<Thing>? inv = pawn.inventory?.innerContainer;
            if (inv != null)
            {
                for (int k = 0; k < inv.Count; k++)
                {
                    Thing thing = inv[k];
                    if (thing == null || thing.Destroyed) continue;
                    SmartItemExtension? itemExt = thing.def.GetModExtension<SmartItemExtension>();
                    if (itemExt?.passiveHediffWhenCarried != null && pawn.health != null)
                    {
                        Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(itemExt.passiveHediffWhenCarried);
                        if (existing == null)
                            HealthUtility.AdjustSeverity(pawn, itemExt.passiveHediffWhenCarried, itemExt.hediffSeverity);
                        else if (existing.Severity < itemExt.hediffSeverity)
                            existing.Severity = itemExt.hediffSeverity;
                    }
                }
            }

            if (totalHeal > 0f && pawn.health?.hediffSet != null)
            {
                float rem = totalHeal;
                List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
                for (int h = hediffs.Count - 1; h >= 0 && rem > 0f; h--)
                {
                    if (hediffs[h] is Hediff_Injury injury && injury.CanHealNaturally())
                    {
                        float step = Math.Min(injury.Severity, rem);
                        injury.Heal(step);
                        rem -= step;
                    }
                }
            }

            if (totalFood > 0f && pawn.needs?.food != null)
                pawn.needs.food.CurLevelPercentage = Math.Min(1f, pawn.needs.food.CurLevelPercentage + totalFood);

            if (totalRest > 0f && pawn.needs?.rest != null)
                pawn.needs.rest.CurLevelPercentage = Math.Min(1f, pawn.needs.rest.CurLevelPercentage + totalRest);

            if (hasGasProtection && pawn.Position.InBounds(pawn.Map) && pawn.Position.AnyGas(pawn.Map, GasType.ToxGas))
            {
                Hediff? tox = pawn.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOf.ToxicBuildup);
                if (tox != null)
                {
                    tox.Severity -= 0.015f;
                    if (tox.Severity <= 0f)
                        pawn.health?.RemoveHediff(tox);
                }
            }
        }
    }
}
