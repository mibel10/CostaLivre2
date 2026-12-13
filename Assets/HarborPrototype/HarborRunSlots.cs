using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool trocandoSlot;
        private float proximaPreviaDoSlot;
        private bool leituraAssincronaIndisponivel;
        private CostaCheckpoint previaDoCheckpoint;
        private CostaCheckpoint previaEmGravacao;
        private System.Threading.Tasks.Task<bool> gravacaoDaPrevia;
        private int revisaoDoAvisoDeGravacao;
        private float mostrarGravacaoAte;

        private void DesenharEstadoDaGravacao()
        {
            if (Event.current.type != EventType.Repaint || jobs == null || session?.Online == true || trocandoSlot)
                return;
            CostaLedger ledger = jobs.Ledger;
            if (ledger.RevisaoDoAviso != revisaoDoAvisoDeGravacao)
            {
                revisaoDoAvisoDeGravacao = ledger.RevisaoDoAviso;
                mostrarGravacaoAte = Time.unscaledTime + (ledger.UltimoProgressoGravado ? 2.4f : 6f);
            }
            float restante = mostrarGravacaoAte - Time.unscaledTime;
            if (!ledger.GravandoProgresso && restante <= 0f)
                return;
            string aviso = ledger.GravandoProgresso ? L("Saving progress…", "Salvando progresso…")
                : ledger.UltimoProgressoGravado ? L("Progress saved", "Progresso salvo")
                : L("Not saved. Previous progress kept. Free some storage and try again in a safe spot.",
                    "Não salvou. O progresso anterior foi mantido. Libere espaço e tente em um local seguro.");
            float opacidade = ledger.GravandoProgresso ? 1f : Mathf.Clamp01(restante / .25f);
            DesenharCartaoDeEstado(aviso, opacidade, rodape: true);
        }
        private bool PodeVerPreviaDeCarregamento => menu.DeployPage && (session == null || IsSinglePlayer);

        private bool PodeTrocarSlot => !trocandoSlot && inMenu && !pauseMenu && !TitleContinuing &&
            (session == null || IsSinglePlayer) && football == null && !blockingWorldLoad;

        private bool TrocarSlot(int slot)
        {
            int cena = gameObject.scene.buildIndex;
            if (!PodeTrocarSlot || cena < 0 || !Application.CanStreamedLevelBeLoaded(cena))
                return false;
            int anterior = CostaSlots.Atual;
            if (slot == anterior)
                return true;

            jobs.Ledger.FinishBank();
            if (jobs.Ledger.BankWritePending || jobs.RegistroDePremioPendente || jobs.Ledger.TemPagamentoServico(jobs.Account))
            {
                menu.AvisarNoInicio(L("Save pending. Try changing slots again in a moment.",
                    "Gravação pendente. Tente trocar de slot novamente em instantes."));
                return false;
            }
            CostaPreferencias.Encerrar();
            if (!CostaSlots.Selecionar(slot))
                return false;
            try
            {
                trocandoSlot = SceneManager.LoadSceneAsync(cena) != null;
            }
            catch (System.ArgumentException)
            {
                trocandoSlot = false;
            }
            if (!trocandoSlot)
            {
                // Se a volta falhar, o arquivo pode apontar para o novo slot:
                // reler o disco mantém arquivo e cache de acordo e avisa o jogador.
                if (!CostaSlots.Selecionar(anterior) && !CostaSlots.Selecionar(anterior))
                {
                    CostaSlots.AtivarSelecionado();
                    menu.AvisarNoInicio(L("The previous slot could not be restored. The selected slot will be adopted on reload.",
                        "Não foi possível restaurar o slot anterior. O slot selecionado será adotado ao recarregar."));
                }
            }
            else
            {
                loadingScreen ??= new HarborLoadingScreen();
                loadingScreen.Begin();
                loadingPhase = L("Opening save slot", "Abrindo o slot de save");
            }
            return trocandoSlot;
        }

        private void AbrirCampanhaDoMenu() => WithWorld(EntrarNaCampanha);
        private void AbrirModoLivreDoMenu() => WithWorld(EntrarNoModoLivre);

        private void EntrarNaCampanha()
        {
            if (!PodeAbrirSlot())
                return;
            FinishCampaignReplay();
            modoLivreEscolhido = false;
            bool restaurado = RestaurarUltimoFrete(retomarSalvo: true) || RestoreCheckpoint(notify: false);
            if (!restaurado)
            {
                if (segundaFrentePorto)
                    AplicarAtorPorto(false, null);
                ResetRun();
            }
            enteredRun = true;
            skipCheckpointOnStart = false;
            ResumeRun(restaurado, apresentarCampanha: !restaurado && !CostaSlots.TemCampanha(jobs.Account));
        }

        private void EntrarNoModoLivre()
        {
            if (!PodeAbrirSlot())
                return;
            FinishCampaignReplay();
            if (segundaFrentePorto)
                AplicarAtorPorto(false, null);
            if (FreteAtivo)
            {
                etapaFrete = FreteEtapa.Disponivel;
                animacaoFrete = 0;
                AtualizarCenarioFrete();
            }
            int bairro = menu.BairroInicial;
            bool restaurado = bairro < 0 && RestoreCheckpoint(notify: false, livre: true);
            if (!restaurado)
            {
                harborJob = false;
                ResetRun();
                if (bairro >= 0)
                {
                    Vector3 destino = CostaMap.PontoInicial(bairro);
                    bool chegou = false;
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 ponto = destino + Vector3.left * i + Vector3.up * .25f;
                        if (!TemPisoDeRetomada(ponto, out RaycastHit piso) || !TemEspacoDeRetomada(piso.point))
                            continue;
                        player.enabled = false;
                        player.transform.position = piso.point;
                        airbornePeak = piso.point.y;
                        player.enabled = true;
                        Physics.SyncTransforms();
                        chegou = true;
                        break;
                    }
                    transitions.Begin(chegou ? CostaCity.RegionName(player.transform.position) :
                        L("Start occupied · Santa Luz", "Ponto ocupado · Santa Luz"), 1.5f, .98f);
                    restaurado = true;
                }
            }
            modoLivreEscolhido = true;
            enteredRun = true;
            skipCheckpointOnStart = false;
            ResumeRun(restaurado);
        }

        private bool PodeAbrirSlot()
        {
            if (!IsSinglePlayer || navigationBuild != null) return false;
            if (jobs.Ledger.Disponivel) return true;
            menu.AvisarNoInicio(L("This save could not be read. Its files were kept. Select another slot.",
                "Não foi possível ler este save. Os arquivos foram preservados. Selecione outro slot."));
            return false;
        }

        private void AtualizarPreviaDoSlot()
        {
            if (gravacaoDaPrevia != null)
            {
                if (!gravacaoDaPrevia.IsCompleted)
                    return;
                if (gravacaoDaPrevia.Status == System.Threading.Tasks.TaskStatus.RanToCompletion && gravacaoDaPrevia.Result)
                {
                    previaDoCheckpoint = previaEmGravacao;
                    menu?.NotificarPreviaPublicada(CostaSlots.Atual, previaEmGravacao);
                    proximaPreviaDoSlot = Time.unscaledTime + 20f;
                }
                else
                {
                    _ = gravacaoDaPrevia.Exception;
                    proximaPreviaDoSlot = Time.unscaledTime + 8f;
                }
                gravacaoDaPrevia = null;
                previaEmGravacao = null;
            }
            if (!IsSinglePlayer || inMenu || !enteredRun || pausedForFocus || overlay != FieldOverlay.None ||
                Time.unscaledTime < proximaPreviaDoSlot || menu.AdiarPreviaDoSave || Application.isBatchMode ||
                cinematics?.Active == true || CampaignShowcaseActive || deathScreen.Active ||
                wantedLevel > 0 || !Application.isFocused || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            CostaCheckpoint checkpoint = CostaSlots.Continuacao(jobs.Account).Ponto;
            if (checkpoint == null || checkpoint.gravadoEmUtc <= 0 || checkpoint == previaDoCheckpoint ||
                (checkpoint.position - player.transform.position).sqrMagnitude > 100f)
                return;

            proximaPreviaDoSlot = Time.unscaledTime + 4f;
            StartCoroutine(CapturarPreviaDoSlot(CostaSlots.Atual, checkpoint));
        }

        private IEnumerator CapturarPreviaDoSlot(int slot, CostaCheckpoint checkpoint)
        {
            yield return new WaitForEndOfFrame();
            // A interação pode iniciar a cena do desafio depois de agendar a captura neste quadro.
            if (desafioDeRitmo.Ativo || quadroDeSaidaDoDesafio == Time.frameCount)
            {
                proximaPreviaDoSlot = Time.unscaledTime + 2f;
                yield break;
            }
            if (trocandoSlot || slot != CostaSlots.Atual || !IsSinglePlayer ||
                inMenu || overlay != FieldOverlay.None || !Application.isFocused ||
                Screen.width < 1 || Screen.height < 1 || CostaSlots.Continuacao(jobs.Account).Ponto != checkpoint ||
                (checkpoint.position - player.transform.position).sqrMagnitude > 100f)
                yield break;

            // A miniatura é opcional. Não bloqueia a GPU por leitura síncrona em aparelhos sem readback.
            bool perfilRestrito = CostaHudLayout.Atual != CostaHudLayout.Plataforma.Padrao;
            if (menu.AdiarPreviaDoSave || perfilRestrito &&
                (leituraAssincronaIndisponivel || !SystemInfo.supportsAsyncGPUReadback))
            {
                proximaPreviaDoSlot = Time.unscaledTime + 20f;
                yield break;
            }

            RenderTexture anterior = RenderTexture.active;
            RenderTexture tela = null, pequena = null;
            Texture2D imagem = null;
            try
            {
                float escala = Mathf.Min(1f, 320f / Screen.width, 180f / Screen.height);
                int largura = Mathf.Max(1, Mathf.RoundToInt(Screen.width * escala));
                int altura = Mathf.Max(1, Mathf.RoundToInt(Screen.height * escala));
                tela = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                pequena = RenderTexture.GetTemporary(largura, altura, 0, RenderTextureFormat.ARGB32);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(tela);
                Graphics.Blit(tela, pequena);
                if (!leituraAssincronaIndisponivel && SystemInfo.supportsAsyncGPUReadback)
                {
                    try
                    {
                        var leitura = SolicitarLeituraRgba(pequena);
                        pequena = null; // The callback owns it, even if this scene is unloaded.
                        previaEmGravacao = checkpoint;
                        gravacaoDaPrevia = GravarPreviaQuandoPronta(slot, checkpoint, leitura, (uint)largura, (uint)altura);
                    }
                    catch (System.Exception erro) when (erro is UnityException or System.ArgumentException or System.InvalidOperationException)
                    {
                        leituraAssincronaIndisponivel = true;
                    }
                }
                if (pequena != null && !perfilRestrito)
                {
                    RenderTexture.active = pequena;
                    imagem = new Texture2D(largura, altura, TextureFormat.RGB24, false);
                    imagem.ReadPixels(new Rect(0, 0, largura, altura), 0, 0, false);
                    // Copia só a prévia reduzida; o encoder de array é seguro fora da thread principal.
                    byte[] pixels = imagem.GetRawTextureData();
                    previaEmGravacao = checkpoint;
                    gravacaoDaPrevia = CodificarPreviaDoSlot(slot, checkpoint, pixels, imagem.graphicsFormat,
                        (uint)largura, (uint)altura);
                }
            }
            catch (System.Exception erro) when (erro is UnityException or System.ArgumentException)
            {
                Debug.LogWarning(L("Could not capture a save preview.", "Não foi possível capturar a prévia do save."));
            }
            finally
            {
                RenderTexture.active = anterior;
                if (imagem != null)
                    Destroy(imagem);
                if (pequena != null)
                    RenderTexture.ReleaseTemporary(pequena);
                if (tela != null)
                    RenderTexture.ReleaseTemporary(tela);
            }
        }

        // Ownership of the temporary RT moves to the callback only if Request returns.
        private static System.Threading.Tasks.Task<byte[]> SolicitarLeituraRgba(RenderTexture transfer)
        {
            var completion = new System.Threading.Tasks.TaskCompletionSource<byte[]>(
                System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
            AsyncGPUReadback.Request(transfer, 0, TextureFormat.RGBA32, request =>
            {
                try
                {
                    completion.TrySetResult(request.hasError ? null : request.GetData<byte>().ToArray());
                }
                catch (System.Exception erro) when (erro is UnityException or System.ArgumentException or System.InvalidOperationException)
                {
                    completion.TrySetResult(null);
                }
                finally
                {
                    RenderTexture.ReleaseTemporary(transfer);
                }
            });
            return completion.Task;
        }

        private async System.Threading.Tasks.Task<bool> GravarPreviaQuandoPronta(int slot,
            CostaCheckpoint checkpoint, System.Threading.Tasks.Task<byte[]> leitura, uint largura, uint altura)
        {
            byte[] pixels = await leitura;
            if (this == null) return false;
            if (pixels == null)
            {
                leituraAssincronaIndisponivel = true;
                return false;
            }
            if (trocandoSlot || slot != CostaSlots.Atual || jobs == null ||
                CostaSlots.Continuacao(jobs.Account).Ponto != checkpoint)
                return false;
            return await CodificarPreviaDoSlot(slot, checkpoint, pixels,
                UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, largura, altura);
        }

        private async System.Threading.Tasks.Task<bool> CodificarPreviaDoSlot(int slot,
            CostaCheckpoint checkpoint, byte[] pixels, UnityEngine.Experimental.Rendering.GraphicsFormat formato,
            uint largura, uint altura)
        {
            byte[] jpeg = await System.Threading.Tasks.Task.Run(() =>
                ImageConversion.EncodeArrayToJPG(pixels, formato, largura, altura, quality:72));
            // O await retorna ao contexto Unity da chamada; checkpoint trocado não recebe prévia antiga.
            if (this == null || trocandoSlot || slot != CostaSlots.Atual ||
                jobs == null || CostaSlots.Continuacao(jobs.Account).Ponto != checkpoint || jpeg == null)
                return false;
            return await CostaSlots.GravarPrevia(slot, checkpoint, jpeg);
        }
    }
}
