using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using RimWorld;
using Verse;
using SvarkaLib.Core;
using SvarkaLib.Scheduling;
using SvarkaLib.Settings;

namespace SvarkaLib.Content
{
    public class SmartBuildingExtension : DefModExtension
    {
        public int regenPerInterval = 2;
        public bool autoExtinguishFire = false;
        public bool autoRefuel = false;
        public ThingDef produceThingDef;
        public int produceCount = 1;
        public int produceEveryTicks = 3000;
        public HediffDef auraHediffDef;
        public float auraRadius = 0f;
        public float auraSeverity = 0.25f;
        public bool auraOnlyColonists = true;

        public override IEnumerable<string> ConfigErrors()
        {
            if (produceThingDef != null && (produceCount <= 0 || produceEveryTicks <= 0))
                yield return "[SmartBuildingExtension] Указан produceThingDef, но produceCount или produceEveryTicks <= 0.";
            if (auraHediffDef != null && (auraRadius <= 0f || auraSeverity <= 0f))
                yield return "[SmartBuildingExtension] Указан auraHediffDef, но auraRadius или auraSeverity <= 0.";
        }
    }

    public static class SmartBuildingTracker
    {
        private const string TaskId = "SvarkaLib.BuildingMaintenance";
        private const int IntervalTicks = 300;
        private static readonly ConcurrentDictionary<int, int> LastProduceTicks = new ConcurrentDictionary<int, int>();

        public static void Init()
        {
            LastProduceTicks.Clear();
            TickScheduler.RegisterEveryNTicks(TaskId, IntervalTicks, OnBuildingTick);
        }

        private static void OnBuildingTick()
        {
            var settings = SvarkaLibMod.Settings;
            if (settings != null && !settings.enableSmartBuildings)
                return;

            List<Map> maps = Find.Maps;
            if (maps == null) return;

            int currentTick = Find.TickManager?.TicksGame ?? 0;

            for (int m = 0; m < maps.Count; m++)
            {
                if (m >= maps.Count) break;
                Map map = maps[m];
                if (map == null || map.listerBuildings == null)
                    continue;

                List<Building> buildings = map.listerBuildings.allBuildingsColonist;
                if (buildings == null || buildings.Count == 0)
                    continue;

                for (int i = 0; i < buildings.Count; i++)
                {
                    Building building;
                    try
                    {
                        building = buildings[i];
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        break;
                    }

                    if (building == null || building.Destroyed || !building.Spawned)
                        continue;

                    ProcessBuilding(building, map, currentTick);
                }
            }
        }

        private static void ProcessBuilding(Building building, Map map, int currentTick)
        {
            SmartBuildingExtension ext = building.def.GetModExtension<SmartBuildingExtension>();
            if (ext == null)
                return;

            SafeLogger.RunSafe("SmartBuildingTracker.Building", () =>
            {
                if (ext.regenPerInterval > 0 && building.HitPoints < building.MaxHitPoints)
                {
                    int newHp = building.HitPoints + ext.regenPerInterval;
                    building.HitPoints = newHp > building.MaxHitPoints ? building.MaxHitPoints : newHp;
                }

                if (ext.autoExtinguishFire)
                {
                    foreach (IntVec3 cell in building.OccupiedRect())
                    {
                        if (!cell.InBounds(map)) continue;
                        Fire fire = cell.GetFirstThing<Fire>(map);
                        if (fire != null && !fire.Destroyed)
                            fire.Destroy();
                    }
                }

                if (ext.autoRefuel)
                {
                    CompRefuelable refuelable = building.TryGetComp<CompRefuelable>();
                    if (refuelable != null && refuelable.FuelPercentOfMax < 0.95f)
                        refuelable.Refuel(refuelable.Props.fuelCapacity);
                }

                if (ext.produceThingDef != null && ext.produceCount > 0 && ext.produceEveryTicks > 0)
                {
                    int lastTick = LastProduceTicks.GetOrAdd(building.thingIDNumber, currentTick);
                    if (currentTick - lastTick >= ext.produceEveryTicks)
                    {
                        LastProduceTicks[building.thingIDNumber] = currentTick;
                        IntVec3 spawnPos = building.InteractionCell.InBounds(map) ? building.InteractionCell : building.Position;
                        SvarkaSiteGenerator.SpawnStacks(ext.produceThingDef, ext.produceCount, spawnPos, map);
                    }
                }

                if (ext.auraHediffDef != null && ext.auraRadius > 0f && ext.auraSeverity > 0f)
                {
                    IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
                    float rSq = ext.auraRadius * ext.auraRadius;
                    for (int p = 0; p < pawns.Count; p++)
                    {
                        if (p >= pawns.Count) break;
                        Pawn pawn = pawns[p];
                        if (pawn == null || pawn.Dead || pawn.health == null) continue;
                        if (ext.auraOnlyColonists && !pawn.IsColonist) continue;
                        if (pawn.Position.DistanceToSquared(building.Position) <= rSq)
                            HealthUtility.AdjustSeverity(pawn, ext.auraHediffDef, ext.auraSeverity);
                    }
                }
            });
        }
    }
}
