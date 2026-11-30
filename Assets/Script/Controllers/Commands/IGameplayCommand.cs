using Netologia.Necro;

namespace Netologia.Necro.Controllers.Commands
{
    public interface IGameplayCommand
    {
        void Interact(Cell cell);
    }
}
