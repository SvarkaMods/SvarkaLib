#nullable enable

using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using SvarkaLib.Core;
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

    public override IEnumerable<string> ConfigErrors()
    {
        if (regenPerInterval < 0)
            yield return "[SmartArmorExtension] regenPerInterval не может быть отрицательным.";
        if (healWearerPerInterval < 0f)
            yield return "[SmartArmorExtension] healWearerPerInterval не может быть отрицательным.";
    }
}

public class SmartItemExtension : DefModExtension
{
    public HediffDef? passiveHediffWhenCarried;
    public float hediffSeverity = 0.5f;

    public override IEnumerable<string> ConfigErrors()
    {
        if (passiveHediffWhenCarried != null && hediffSeverity <= 0f)
            yield return "[SmartItemExtension] Указан passiveHediffWhenCarried, но hediffSeverity <= 0.";
    }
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
        if (pawns == null) return;

        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn? pawn;
            try
            {
                pawn = pawns[i];
            }
            catch (ArgumentOutOfRangeException)
            {
                break;
            }

            if (pawn == null || pawn.Dead || pawn.Destroyed || pawn.Map == null)
                continue;

            ProcessPawn(pawn);
        }
    }

    private static void ProcessPawn(Pawn pawn)
    {
        SafeLogger.RunSafe("SmartArmorTracker.Pawn", () =>
        {
            bool hasGasProtection = false;
            float totalHeal = 0f;
            float totalFood = 0f;
            float totalRest = 0f;

            List<Apparel>? worn = pawn.apparel?.WornApparel;
            if (worn != null)
            {
                for (int j = 0; j < worn.Count; j++)
                {
                    if (j >= worn.Count) break;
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
            if (inv != null && pawn.health != null)
            {
                for (int k = 0; k < inv.Count; k++)
                {
                    if (k >= inv.Count) break;
                    Thing thing = inv[k];
                    if (thing == null || thing.Destroyed) continue;

                    SmartItemExtension? itemExt = thing.def.GetModExtension<SmartItemExtension>();
                    if (itemExt?.passiveHediffWhenCarried != null)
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
                    if (h >= hediffs.Count) continue;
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

            if (hasGasProtection && pawn.health?.hediffSet != null)
            {
                if (pawn.health.hediffSet.HasHediff(HediffDefOf.ToxicBuildup))
                    HealthUtility.AdjustSeverity(pawn, HediffDefOf.ToxicBuildup, -0.12f);

                HediffDef? toxGasDef = DefDatabase<HediffDef>.GetNamedSilentFail("ToxGas");
                if (toxGasDef != null && pawn.health.hediffSet.HasHediff(toxGasDef))
                    HealthUtility.AdjustSeverity(pawn, toxGasDef, -1.0f);
            }
        });
    }
}
