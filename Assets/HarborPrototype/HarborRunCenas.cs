using UnityEngine;
using UnityEngine.SceneManagement;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaCicloDeCena cicloDaCena = new();
        private HarborLoadingScreen loadingScreen;
        private CostaPrazoDaCidade prazoDaTextura, prazoDaNavegacao;

        private CostaRastroDeCarga rastroDeCargaXbox;
        private void MarcaCargaXbox(string etapa)
        {
            if(!XboxDevMode)return;
            Debug.Log("[Costa Xbox] "+etapa);
            rastroDeCargaXbox??=new CostaRastroDeCarga(Application.persistentDataPath);
            rastroDeCargaXbox.Registrar(etapa,Time.realtimeSinceStartupAsDouble);
        }
        private System.Action recarregarCena;
        private string loadingPhase, avisoDaRecarga;
        private bool trocandoSlot => cicloDaCena.Saindo;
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
            {
                loadingPhase = L("Loading city textures", "Carregando as texturas da cidade");
                MarcaCargaXbox("Início: texturas da cidade");
            }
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
            loadingScreen ??= new HarborLoadingScreen(comArte: !XboxDevMode);
            loadingScreen.Begin(!XboxDevMode && PodeVerPreviaDeCarregamento ? CostaSlots.Atual : -1,
                CostaSlots.Continuacao(jobs.Account).Ponto);
        }

        private void MostrarFalhaDaCidade(bool jaExibiaCarga)
        {
            if(XboxDevMode)MarcaCargaXbox("Falha na montagem · "+(cicloDaCena.Erro?.GetType().Name??"sem detalhe"));
            Debug.LogException(cicloDaCena.Erro);
            SetCursor(false);
            touch?.ResetInput();
            if (!jaExibiaCarga)
                IniciarTelaDeCarga();
        }

        // Único caminho de recarga: usa a cena de origem, não a cena ativa,
        // que pode ser uma arena temporária ou outra cena aditiva.
        private bool PodeRecarregar(out int indice)
        {
            Scene origem = gameObject.scene;
            indice = origem.IsValid() && origem.isLoaded ? origem.buildIndex : -1;
            return indice >= 0 && Application.CanStreamedLevelBeLoaded(indice);
        }

        private bool IniciarRecarga()
        {
            try
            {
                return PodeRecarregar(out int indice) &&
                    SceneManager.LoadSceneAsync(indice, LoadSceneMode.Single) != null;
            }
            catch (System.Exception erro) when (erro is UnityException or System.ArgumentException or System.InvalidOperationException)
            {
                Debug.LogException(erro);
                return false;
            }
        }

        private void ReloadScene()
        {
            if (!worldLoadFailed) return;
            if (cicloDaCena.Recarregar(IniciarRecarga))
            {
                loadingScreen.Begin();
                loadingPhase = L("Returning to menu", "Voltando ao menu");
                avisoDaRecarga = null;
            }
            else
                avisoDaRecarga = L("Menu unavailable. Try again or restart the game.",
                    "Menu indisponível. Tente novamente ou reinicie o jogo.");
        }

        private bool DesenharTransicaoDaCena()
        {
            if (!trocandoSlot && !blockingWorldLoad && !worldLoadFailed)
                return false;
            loadingScreen.Draw(loadingPhase, worldLoadFailed, recarregarCena ??= ReloadScene, cicloDaCena.Progresso,
                menu.ReduzirMovimento || CostaTvSettings.ReduzirClaroes || HarborGraphics.PerfilLeveDoLauncher,
                avisoDaRecarga);
            if (worldLoadFailed)
                CostaUi.DrawPointer();
            return true;
        }

        private bool AvancarCidade()
        {
            // PreloadWorldTextures produz ResourceRequest ou null; o restante da
            // montagem produz frações de progresso e cede um quadro por fatia.
            if (!worldLoading) return false;
            bool exibiaCarga = blockingWorldLoad;
            if (cicloDaCena.Espera is AsyncOperation { isDone: false } pedido)
            {
                if (!XboxDevMode || !Application.isFocused || !prazoDaTextura.Excedeu(pedido, pedido.progress,
                    Time.realtimeSinceStartupAsDouble, 45d))
                    return false;

                cicloDaCena.Falhar(new System.TimeoutException("Xbox: 45 s sem avanço na leitura das texturas."));
                MostrarFalhaDaCidade(exibiaCarga);
                avisoDaRecarga = L("Reading city textures stalled. Try loading again.",
                    "A leitura das texturas da cidade parou. Tente carregar de novo.");
                return true;
            }
            prazoDaTextura.Reiniciar();
            if (!cicloDaCena.Avancar(out var destino))
                return false;
            if (worldLoadFailed)
            {
                MostrarFalhaDaCidade(exibiaCarga);
                if (XboxDevMode && cicloDaCena.Erro is System.TimeoutException)
                    avisoDaRecarga = L("City loading stalled. Try loading again.",
                        "O carregamento da cidade parou. Tente carregar de novo.");
            }
            else
            {
                loadingScreen?.Release();
                loadingScreen = null;
                try
                {
                    MarcaCargaXbox("Cidade pronta; aplicando modo escolhido");
                    ShowMenu();
                    destino?.Invoke();
                    MarcaCargaXbox("Modo escolhido inicializado");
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
