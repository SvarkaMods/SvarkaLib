using Verse;

namespace SvarkaLib.Scheduling
{
    /// <summary>
    /// Автоматически подключается игрой при старте или загрузке карты
    /// и передаёт каждый игровой тик в TickScheduler.
    /// </summary>
    public class SvarkaGameComponent : GameComponent
    {
        public SvarkaGameComponent(Game game) : base()
        {
        }

        public override void GameComponentTick()
        {
            TickScheduler.OnGameTick(Find.TickManager.TicksGame);
        }
    }
}
