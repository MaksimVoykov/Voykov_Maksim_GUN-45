using Zenject;

namespace Netologia.Necro.Installers
{
    public class SceneInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.Bind<Controls>().AsSingle();

        }
    }
}