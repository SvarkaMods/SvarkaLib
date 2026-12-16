using System.Collections.Generic;
using RimWorld;
using Verse;
using SvarkaLib.Scheduling;
using SvarkaLib.Settings;

namespace SvarkaLib.Content
{
    public class SmartBuildingExtension : DefModExtension
    {
        public int regenPerInterval = 2;
        public bool autoExtinguishFire = false;
    }

    public static class SmartBuildingTracker
    {
        private const string TaskId = "SvarkaLib.BuildingMaintenance";
        private const int IntervalTicks = 300;

        public static void Init()
        {
            TickScheduler.RegisterEveryNTicks(TaskId, IntervalTicks, OnBuildingTick);
        }

        private static void OnBuildingTick()
        {
            var settings = SvarkaLibMod.Settings;
            if (settings != null && !settings.enableSmartBuildings)
                return;

            List<Map> maps = Find.Maps;
            if (maps == null) return;

            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                if (map == null || map.listerBuildings == null)
                    continue;

                List<Building> buildings = map.listerBuildings.allBuildingsColonist;
                if (buildings == null || buildings.Count == 0)
                    continue;

                for (int i = 0; i < buildings.Count; i++)
                {
                    Building building = buildings[i];
                    if (building == null || building.Destroyed || !building.Spawned)
                        continue;

                    ProcessBuilding(building, map);
                }
            }
        }

        private static void ProcessBuilding(Building building, Map map)
        {
            SmartBuildingExtension ext = building.def.GetModExtension<SmartBuildingExtension>();
            if (ext == null)
                return;

            if (ext.regenPerInterval > 0 && building.HitPoints < building.MaxHitPoints)
            {
                int newHp = building.HitPoints + ext.regenPerInterval;
                building.HitPoints = newHp > building.MaxHitPoints ? building.MaxHitPoints : newHp;
            }

            if (ext.autoExtinguishFire && building.Position.InBounds(map))
            {
                Fire fire = building.Position.GetFirstThing<Fire>(map);
                if (fire != null && !fire.Destroyed)
                    fire.Destroy();
            }
        }
    }
}
