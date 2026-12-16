using System.Collections.Generic;
using RimWorld;
using SvarkaLib.Core;
using Verse;
using Verse.AI.Group;

namespace SvarkaLib.Content
{
    public enum NpcSquadRole
    {
        AssaultColony,
        DefendPoint,
        TravelAndExit
    }

    public static class NpcSquadHelper
    {
        public static List<Pawn> SpawnConfiguredSquad(
            Map map,
            Faction faction,
            PawnKindDef kindDef,
            int count,
            IntVec3 spawnSpot,
            NpcSquadRole role = NpcSquadRole.AssaultColony,
            IntVec3? targetSpot = null)
        {
            var spawned = new List<Pawn>();
            if (map == null || faction == null || kindDef == null || count <= 0 || !spawnSpot.InBounds(map))
            {
                SafeLogger.WarnOnce("NpcSquadHelper: некорректные параметры или точка вне карты для спавна отряда.");
                return spawned;
            }

            SafeLogger.RunSafe("NpcSquadHelper.Spawn", () =>
            {
                for (int i = 0; i < count; i++)
                {
                    PawnGenerationRequest req = new PawnGenerationRequest(
                        kindDef,
                        faction,
                        PawnGenerationContext.NonPlayer,
                        map.Tile,
                        forceGenerateNewPawn: true);

                    Pawn pawn = PawnGenerator.GeneratePawn(req);
                    if (pawn == null) continue;

                    IntVec3 loc = CellFinder.RandomClosewalkCellNear(spawnSpot, map, 5);
                    if (!loc.InBounds(map) || !loc.Walkable(map))
                    {
                        loc = spawnSpot;
                    }

                    GenSpawn.Spawn(pawn, loc, map, WipeMode.Vanish);
                    spawned.Add(pawn);
                }

                if (spawned.Count == 0) return;

                IntVec3 focus = (targetSpot.HasValue && targetSpot.Value.InBounds(map)) ? targetSpot.Value : spawnSpot;
                LordJob lordJob = role switch
                {
                    NpcSquadRole.DefendPoint => new LordJob_DefendPoint(focus),
                    NpcSquadRole.TravelAndExit => new LordJob_TravelAndExit(focus),
                    _ => new LordJob_AssaultColony(faction, canKidnap: false, canTimeoutOrFlee: true)
                };

                LordMaker.MakeNewLord(faction, lordJob, map, spawned);
            });

            return spawned;
        }
    }
}
