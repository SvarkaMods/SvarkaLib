using System.Collections.Generic;
using SvarkaLib.Content;
using SvarkaLib.Core;
using SvarkaLib.Patching;
using Verse;

namespace SvarkaLib.Scheduling
{
    public class SvarkaGameComponent : GameComponent
    {
        private readonly HashSet<int> notifiedMaps = new HashSet<int>();

        public SvarkaGameComponent(Game game) : base()
        {
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            ReinitCoreSchedulers("StartedNewGame");
            SmartPatcher.Trigger("World.Loaded");
            SmartPatcher.Trigger("Game.Started");
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            ReinitCoreSchedulers("LoadedGame");
            SmartPatcher.Trigger("World.Loaded");
            SmartPatcher.Trigger("Game.Loaded");
        }

        private void ReinitCoreSchedulers(string reason)
        {
            SafeLogger.RunSafe($"GameComponent.{reason}", () =>
            {
                notifiedMaps.Clear();
                TimedCacheRegistry.ClearAll();
                TickScheduler.Clear();
                SmartArmorTracker.Init();
                SmartBuildingTracker.Init();
                SmartPawnTracker.Init();
                CoreOptimizer.TrimMemorySafe(reason, compactLoh: false);
            });
        }

        public override void GameComponentTick()
        {
            List<Map> maps = Find.Maps;
            if (maps != null && maps.Count != notifiedMaps.Count)
            {
                for (int i = 0; i < maps.Count; i++)
                {
                    Map map = maps[i];
                    if (map != null && notifiedMaps.Add(map.uniqueID))
                        SmartPatcher.Trigger("Map.Loaded", map);
                }
            }

            TickScheduler.OnGameTick(Find.TickManager.TicksGame);
        }
    }
}
