using SvarkaLib.Content;
using SvarkaLib.Core;
using Verse;

namespace SvarkaLib.Scheduling
{
    public class SvarkaGameComponent : GameComponent
    {
        public SvarkaGameComponent(Game game) : base()
        {
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            ReinitCoreSchedulers("StartedNewGame");
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            ReinitCoreSchedulers("LoadedGame");
        }

        private static void ReinitCoreSchedulers(string reason)
        {
            SafeLogger.RunSafe($"GameComponent.{reason}", () =>
            {
                SmartArmorTracker.Init();
                SmartBuildingTracker.Init();
                CoreOptimizer.TrimMemorySafe(reason, compactLoh: false);
            });
        }

        public override void GameComponentTick()
        {
            TickScheduler.OnGameTick(Find.TickManager.TicksGame);
        }
    }
}
