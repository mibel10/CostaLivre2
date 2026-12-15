using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaCicloDeCena cicloDaCena = new();
        private HarborLoadingScreen loadingScreen;
        private string loadingPhase;
        private bool worldReady => cicloDaCena.Pronta;
        private bool worldLoading => cicloDaCena.Carregando;
        private bool worldLoadFailed => cicloDaCena.Falhou;
        private bool blockingWorldLoad => cicloDaCena.Bloqueando;

        private CostaPreparacaoDaCidade PrepararCidade() =>
            new(harbor.PreloadWorldTextures(), BuildWorld().GetEnumerator());

        private void WithWorld(System.Action play)
        {
            if (cicloDaCena.Saindo || worldLoadFailed || blockingWorldLoad) return;
            bool iniciando = !worldReady && !worldLoading;
            if (iniciando)
                loadingPhase = L("Loading city textures", "Carregando as texturas da cidade");
            cicloDaCena.Solicitar(play, PrepararCidade);
            if (worldLoadFailed)
                MostrarFalhaDaCidade(false);
            else if (blockingWorldLoad)
            {
                IniciarTelaDeCarga();
                SetCursor(false);
            }
        }

        private void IniciarTelaDeCarga()
        {
            loadingScreen ??= new HarborLoadingScreen();
            loadingScreen.Begin(PodeVerPreviaDeCarregamento ? CostaSlots.Atual : -1,
                CostaSlots.Continuacao(jobs.Account).Ponto);
        }

        private void MostrarFalhaDaCidade(bool jaExibiaCarga)
        {
            Debug.LogException(cicloDaCena.Erro);
            SetCursor(false);
            touch?.ResetInput();
            if (!jaExibiaCarga)
                IniciarTelaDeCarga();
        }

        private bool AvancarCidade()
        {
            // PreloadWorldTextures produz ResourceRequest ou null; o restante da
            // montagem produz frações de progresso e cede um quadro por fatia.
            if (!worldLoading || cicloDaCena.Espera is AsyncOperation { isDone: false })
                return false;
            bool exibiaCarga = blockingWorldLoad;
            if (!cicloDaCena.Avancar(out var destino))
                return false;
            if (worldLoadFailed)
                MostrarFalhaDaCidade(exibiaCarga);
            else
            {
                loadingScreen?.Release();
                loadingScreen = null;
                try
                {
                    ShowMenu();
                    destino?.Invoke();
                }
                catch (System.Exception erro)
                {
                    cicloDaCena.Falhar(erro);
                    MostrarFalhaDaCidade(false);
                }
            }
            return true;
        }
    }
}
