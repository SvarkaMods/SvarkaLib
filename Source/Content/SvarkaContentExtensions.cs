using System;
using System.Collections.Generic;
using RimWorld;
using SvarkaLib.Core;
using SvarkaLib.Scheduling;
using Verse;

namespace SvarkaLib.Content
{
    public class SvarkaLayoutExtension : DefModExtension
    {
        public ThingDef wallDef;
        public ThingDef stuffDef;
        public ThingDef lootDef;
        public int lootCount = 1;
        public PawnKindDef guardKind;
        public FactionDef guardFactionDef;
        public List<string> layout;

        public override IEnumerable<string> ConfigErrors()
        {
            if (layout == null || layout.Count == 0)
                yield return "[SvarkaLayoutExtension] Список строк <layout> пуст.";
            if (wallDef == null)
                yield return "[SvarkaLayoutExtension] Не указан <wallDef> для стен комплекса.";
        }
    }

    public class SvarkaIncidentExtension : DefModExtension
    {
        public FactionDef spawnFactionDef;
        public PawnKindDef spawnPawnKind;
        public int squadCount = 0;
        public NpcSquadRole squadRole = NpcSquadRole.AssaultColony;
        public ThingDef dropPodItemDef;
        public int dropPodCount = 0;
        public WeatherDef triggerWeather;

        public override IEnumerable<string> ConfigErrors()
        {
            if (squadCount > 0 && spawnPawnKind == null)
                yield return "[SvarkaIncidentExtension] Указан squadCount > 0, но не задан <spawnPawnKind>.";
            if (dropPodCount > 0 && dropPodItemDef == null)
                yield return "[SvarkaIncidentExtension] Указан dropPodCount > 0, но не задан <dropPodItemDef>.";
        }
    }

    public class SvarkaIncidentWorker : IncidentWorker
    {
        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = parms.target as Map;
            if (map == null) return false;

            var ext = def?.GetModExtension<SvarkaIncidentExtension>();
            var layoutExt = def?.GetModExtension<SvarkaLayoutExtension>();
            if (ext == null && layoutExt == null) return false;

            bool executed = false;

            SafeLogger.RunSafe("SvarkaIncidentWorker", () =>
            {
                if (layoutExt != null && layoutExt.layout is { Count: > 0 } && DropCellFinder.TryFindDropSpotNear(map.Center, map, out IntVec3 siteSpot, false, false))
                {
                    SvarkaSiteGenerator.GenerateFromLayout(map, siteSpot, layoutExt);
                    executed = true;
                }

                if (ext != null)
                {
                    if (ext.spawnPawnKind != null && ext.squadCount > 0)
                    {
                        Faction faction = ext.spawnFactionDef != null
                            ? Find.FactionManager.FirstFactionOfDef(ext.spawnFactionDef)
                            : Find.FactionManager.RandomEnemyFaction();

                        if (faction != null && RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 entry, map, CellFinder.EdgeRoadChance_Hostile))
                        {
                            var squad = NpcSquadHelper.SpawnConfiguredSquad(map, faction, ext.spawnPawnKind, ext.squadCount, entry, ext.squadRole, map.Center);
                            if (squad.Count > 0) executed = true;
                        }
                    }

                    if (ext.dropPodItemDef != null && ext.dropPodCount > 0)
                    {
                        IntVec3 dropSpot = DropCellFinder.RandomDropSpot(map);
                        var stacks = SvarkaSiteGenerator.CreateStacks(ext.dropPodItemDef, ext.dropPodCount);
                        DropPodUtility.DropThingsNear(dropSpot, map, stacks, 110, canInstaDropDuringInit: false, leaveSlag: true);
                        executed = true;
                    }

                    if (ext.triggerWeather != null && map.weatherManager != null)
                    {
                        map.weatherManager.TransitionTo(ext.triggerWeather);
                        executed = true;
                    }
                }

                if (executed)
                    SendStandardLetter(parms, null);
            });

            return executed;
        }
    }

    public static class SvarkaSiteGenerator
    {
        public static List<Thing> CreateStacks(ThingDef def, int totalCount, ThingDef stuff = null)
        {
            var result = new List<Thing>();
            if (def == null || totalCount <= 0) return result;
            int limit = Math.Max(1, def.stackLimit);
            int rem = totalCount;

            while (rem > 0)
            {
                int batch = Math.Min(rem, limit);
                Thing item = ThingMaker.MakeThing(def, stuff);
                item.stackCount = batch;
                result.Add(item);
                rem -= batch;
            }
            return result;
        }

        public static void SpawnStacks(ThingDef def, int totalCount, IntVec3 pos, Map map)
        {
            foreach (Thing item in CreateStacks(def, totalCount))
                GenPlace.TryPlaceThing(item, pos, map, ThingPlaceMode.Near);
        }

        public static void GenerateFromLayout(Map map, IntVec3 center, SvarkaLayoutExtension ext)
        {
            if (map == null || ext?.layout == null || ext.layout.Count == 0) return;

            SafeLogger.RunSafe("SvarkaSiteGenerator.Layout", () =>
            {
                ThingDef wall = ext.wallDef ?? ThingDefOf.Wall;
                ThingDef stuff = ext.stuffDef ?? GenStuff.DefaultStuffFor(wall);
                ThingDef door = DefDatabase<ThingDef>.GetNamedSilentFail("Door");

                Faction hostile = ext.guardFactionDef != null
                    ? Find.FactionManager.FirstFactionOfDef(ext.guardFactionDef)
                    : Find.FactionManager.RandomEnemyFaction();

                int height = ext.layout.Count;
                int startZ = center.z + height / 2;

                for (int row = 0; row < height; row++)
                {
                    string line = ext.layout[row];
                    if (string.IsNullOrEmpty(line)) continue;
                    int startX = center.x - line.Length / 2;

                    for (int col = 0; col < line.Length; col++)
                    {
                        char ch = line[col];
                        if (ch == ' ') continue;

                        IntVec3 cell = new IntVec3(startX + col, 0, startZ - row);
                        if (!cell.InBounds(map)) continue;

                        cell.GetFirstBuilding(map)?.Destroy();

                        switch (ch)
                        {
                            case '#':
                                GenSpawn.Spawn(ThingMaker.MakeThing(wall, stuff), cell, map);
                                break;
                            case 'D':
                                if (door != null)
                                    GenSpawn.Spawn(ThingMaker.MakeThing(door, stuff), cell, map);
                                break;
                            case 'L':
                                if (ext.lootDef != null && ext.lootCount > 0)
                                    SpawnStacks(ext.lootDef, ext.lootCount, cell, map);
                                break;
                            case 'G':
                                if (ext.guardKind != null && hostile != null)
                                    NpcSquadHelper.SpawnConfiguredSquad(map, hostile, ext.guardKind, 1, cell, NpcSquadRole.DefendPoint, center);
                                break;
                        }
                    }
                }
            });
        }
    }

    public class SmartPawnExtension : DefModExtension
    {
        public float regenHpPerInterval = 0f;
        public ThingDef spawnItemDef;
        public int spawnItemCount = 1;
        public int spawnEveryTicks = 6000;
    }

    public static class SmartPawnTracker
    {
        private const string TaskId = "SvarkaLib.SmartPawns";
        private const int IntervalTicks = 400;

        public static void Init()
        {
            TickScheduler.RegisterEveryNTicks(TaskId, IntervalTicks, OnPawnTick);
        }

        private static void OnPawnTick()
        {
            IReadOnlyList<Pawn> pawns = PawnsFinder.AllMaps_Spawned;
            int tick = Find.TickManager?.TicksGame ?? 0;

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn == null || pawn.Dead || pawn.Destroyed || pawn.Map == null) continue;

                SmartPawnExtension ext = pawn.def.GetModExtension<SmartPawnExtension>();
                if (ext == null) continue;

                if (ext.regenHpPerInterval > 0f && pawn.health?.hediffSet != null)
                {
                    float rem = ext.regenHpPerInterval;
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

                if (ext.spawnItemDef != null && ext.spawnItemCount > 0 && ext.spawnEveryTicks > 0)
                {
                    int phase = (tick + pawn.thingIDNumber) % ext.spawnEveryTicks;
                    if (phase < IntervalTicks)
                        SvarkaSiteGenerator.SpawnStacks(ext.spawnItemDef, ext.spawnItemCount, pawn.Position, pawn.Map);
                }
            }
        }
    }

        public class IngestionOutcomeDoer_Svarka : IngestionOutcomeDoer
    {
        public float healAllInjuriesAmount = 0f;
        public HediffDef removeHediffDef;
        public SkillDef gainSkillDef;
        public float gainSkillXp = 0f;

        protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
        {
            if (pawn == null || pawn.Dead) return;

            SafeLogger.RunSafe("IngestionOutcome_Svarka", () =>
            {
                if (healAllInjuriesAmount > 0f && pawn.health?.hediffSet != null)
                {
                    List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
                    for (int i = hediffs.Count - 1; i >= 0; i--)
                    {
                        if (hediffs[i] is Hediff_Injury injury)
                            injury.Heal(healAllInjuriesAmount * ingestedCount);
                    }
                }

                if (removeHediffDef != null && pawn.health?.hediffSet != null)
                {
                    Hediff target = pawn.health.hediffSet.GetFirstHediffOfDef(removeHediffDef);
                    if (target != null)
                        pawn.health.RemoveHediff(target);
                }

                if (gainSkillDef != null && gainSkillXp > 0f && pawn.skills != null)
                    pawn.skills.Learn(gainSkillDef, gainSkillXp * ingestedCount, direct: true);
            });
        }
    }
}
