using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private void AtualizarBairrosUltra()
        {
            if(city==null || followCamera==null)return;
            bool rede=session!=null && (session.Online || session.Hosting || session.Connecting || session.EmRetomada);
            Vector3? outro=secondCamera && secondCamera.isActiveAndEnabled ? secondCamera.transform.position : null;
            Vector3? pessoa=car!=null ? car.Root.position : player ? player.transform.position : null;
            Vector3? pessoa2=carroP2!=null ? carroP2.Root.position : secondPlayer ? secondPlayer.transform.position : null;
            city.AtualizarBairrosUltra(worldReady && !blockingWorldLoad && harbor.PacoteUltraAtivo,
                rede,followCamera.transform.position,outro,pessoa,pessoa2,cityNight,
                menu.PressaoGrafica>=2 || menu.MemoriaPressionada);
        }
    }
}
