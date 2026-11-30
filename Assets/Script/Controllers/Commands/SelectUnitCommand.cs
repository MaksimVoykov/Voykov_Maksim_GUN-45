using Netologia.Necro;

namespace Netologia.Necro.Controllers.Commands
{
    public class SelectUnitCommand : IGameplayCommand
    {
        public Cell SelectedCell { get; private set; }

        public void Interact(Cell cell)
        {
            if (cell == null || cell.Unit == null)
                return;

            SelectedCell = cell;

            UnityEngine.Debug.Log(
                "Команда выбора шашки: " + cell.Unit.name
            );
        }

        public void Reset()
        {
            SelectedCell = null;
        }
    }
}