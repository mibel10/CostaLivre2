using System.Collections;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static readonly ProfilerMarker CapturarPreviaMarker = new("Costa.Save.Preview.Capture");
        private static readonly ProfilerMarker LerPreviaSincronaMarker = new("Costa.Save.Preview.ReadPixels");
        private float proximaPreviaDoSlot;
        private bool leituraAssincronaIndisponivel;
        private CostaCheckpoint previaDoCheckpoint;
        private CostaCheckpoint previaEmGravacao;
        private CostaLedger.Account contaDaPreviaEmGravacao, contaDaPreviaDoCheckpoint;
        private int slotDaPreviaEmGravacao, slotDaPreviaDoCheckpoint;

        private bool ContextoDaPreviaValido(int slot, CostaLedger.Account conta, CostaCheckpoint ponto) =>
            CostaFotografia.MesmoContextoDeImagem(conta, slot, ponto, jobs?.Account, CostaSlots.Atual,
                CostaSlots.Continuacao(jobs?.Account).Ponto, trocandoSlot);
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

        private bool PodeTrocarSlot => !trocandoSlot && !worldLoadFailed && inMenu && !pauseMenu && !TitleContinuing &&
            (session == null || IsSinglePlayer) && football == null && !blockingWorldLoad;

        private bool TrocarSlot(int slot)
        {
            if (!PodeTrocarSlot)
                return false;
            int anterior = CostaSlots.Atual;
            bool relerSelecao = CostaSlots.SelecaoInsegura;
            bool recuperarSelecao = CostaSlots.SelecaoCorrompida;
            if (relerSelecao && !recuperarSelecao && slot != anterior)
            {
                // Se a recarga falhar, não restaure uma seleção provisória
                // sobre a escolha real. Primeiro confirme a leitura na nova cena.
                menu.AvisarNoInicio(L("Recheck the selection before switching saves.",
                    "Releia a seleção antes de trocar de partida."));
                return false;
            }
            if (slot == anterior && jobs.PodeAbrirSlot && !relerSelecao)
                return true;
            if (!PodeRecarregar(out _))
                return false;

            jobs.Ledger.FinishBank();
            bool gravacaoEmCurso = jobs.Ledger.BankWritePending;
            var recibo = jobs.Ledger.PagamentoServicoPendente(jobs.Account);
            if (gravacaoEmCurso || jobs.RegistroDePremioPendente || recibo != null)
            {
                menu.AvisarNoInicio(recibo != null
                    ? CostaSideJobs.AvisoPagamentoPendente(recibo, gravacaoEmCurso)
                    : gravacaoEmCurso ? L("Another save in progress.", "Aguardando outra gravação.")
                    : L("Save pending. Try changing slots again in a moment.",
                        "Gravação pendente. Tente trocar de slot novamente em instantes."));
                return false;
            }
            if (!jobs.Ledger.GravarCondicaoVeicular())
            {
                menu.AvisarNoInicio(L("Could not save vehicle condition. Try again.", "Não foi possível salvar os veículos. Tente de novo."));
                return false;
            }
            CostaPreferencias.Encerrar();
            CostaCicloDeCena.Troca resultado;
            if (recuperarSelecao)
            {
                if (!CostaSlots.RecuperarSelecao(slot))
                {
                    menu.AvisarNoInicio(L("Could not save the selection. Restart to recheck.",
                        "Não foi possível gravar a seleção. Reinicie para reler."));
                    return false;
                }
                // Não restaure o Espaço 01 provisório quando a cena não reiniciar:
                // somente a escolha explícita do jogador pode substituir o seletor inválido.
                resultado = cicloDaCena.Recarregar(IniciarRecarga)
                    ? CostaCicloDeCena.Troca.Aceita : CostaCicloDeCena.Troca.RestauracaoPendente;
            }
            else
                resultado = slot == anterior
                    ? (cicloDaCena.Recarregar(IniciarRecarga) ? CostaCicloDeCena.Troca.Aceita : CostaCicloDeCena.Troca.Recusada)
                    : cicloDaCena.TrocarSlot(anterior, slot, CostaSlots.Selecionar, IniciarRecarga);
            if (resultado != CostaCicloDeCena.Troca.Aceita)
            {
                // Não reler a seleção aqui: o livro aberto, as preferências e
                // as prévias devem continuar vinculados ao mesmo jogador.
                if (resultado == CostaCicloDeCena.Troca.RestauracaoPendente)
                    menu.AvisarNoInicio(L("Could not restore selection. The other save will open after restart.",
                        "Falha na seleção. O outro espaço abrirá ao reiniciar."));
                return false;
            }
            // Também na troca de slot, o Dev Mode não disputa uma
            // decodificação de foto com a recarga da cena.
            loadingScreen ??= new HarborLoadingScreen(comArte:!XboxDevMode);
            loadingScreen.Begin();
            loadingPhase = relerSelecao ? L("Checking selected save", "Relendo o save selecionado")
                : L("Opening save slot", "Abrindo o slot de save");
            return true;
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

        // Opt-in às atividades de rua continua disponível. Campanha principal
        // só volta pelo menu; replay iniciado no diário tem execução própria.
        private bool CampanhaPrincipalPausada =>
            modoLivreEscolhido && !session.Online && suspendedCampaign == null;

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
            // Se chegou pelo menu de pausa, não herde um contrato temporário.
            // Select preserva um pagamento já pendente.
            if (jobs.InProgress)
                jobs.Select(-1);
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
            cenaPendente = null;
            showcaseUntil = 0f;
            hackDaCampanha = null;
            campaignRunner?.RetomarOperacao(null);
            worldBeacon?.Set(null);
            cityMap?.LimparMarcadorDaEtapaSolo();
            enteredRun = true;
            skipCheckpointOnStart = false;
            ResumeRun(restaurado);
        }

        private bool PodeAbrirSlot()
        {
            if (!IsSinglePlayer || navigationBuild != null) return false;
            if (CostaSlots.SelecaoInsegura)
            {
                menu.AvisarNoInicio(L("Confirm a slot in Saved Games before playing.", "Confirme um espaço em Partidas salvas antes de jogar."));
                return false;
            }
            if (jobs.PodeAbrirSlot) return true;
            menu.AvisarNoInicio(L("Save kept. Reopen it in Saved Games or select another slot.",
                "Save preservado. Reabra em Partidas salvas ou escolha outro espaço."));
            return false;
        }

        private void AtualizarPreviaDoSlot()
        {
            if (gravacaoDaPrevia != null)
            {
                if (!gravacaoDaPrevia.IsCompleted)
                    return;
                if (gravacaoDaPrevia.Status == System.Threading.Tasks.TaskStatus.RanToCompletion && gravacaoDaPrevia.Result &&
                    ContextoDaPreviaValido(slotDaPreviaEmGravacao, contaDaPreviaEmGravacao, previaEmGravacao))
                {
                    previaDoCheckpoint = previaEmGravacao;
                    contaDaPreviaDoCheckpoint = contaDaPreviaEmGravacao;
                    slotDaPreviaDoCheckpoint = slotDaPreviaEmGravacao;
                    menu?.NotificarPreviaPublicada(slotDaPreviaEmGravacao, previaEmGravacao);
                    proximaPreviaDoSlot = Time.unscaledTime + 20f;
                }
                else
                {
                    _ = gravacaoDaPrevia.Exception;
                    proximaPreviaDoSlot = Time.unscaledTime + 8f;
                }
                gravacaoDaPrevia = null;
                previaEmGravacao = null;
                contaDaPreviaEmGravacao = null;
            }
            if (!IsSinglePlayer || photoActive || inMenu || !enteredRun || pausedForFocus || overlay != FieldOverlay.None ||
                Time.unscaledTime < proximaPreviaDoSlot || menu.AdiarPreviaDoSave || Application.isBatchMode ||
                cinematics?.Active == true || CampaignShowcaseActive || deathScreen.Active ||
                wantedLevel > 0 || !Application.isFocused || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            CostaLedger.Account conta = jobs?.Account;
            CostaCheckpoint checkpoint = CostaSlots.Continuacao(conta).Ponto;
            if (checkpoint == null || checkpoint.gravadoEmUtc <= 0 ||
                CostaFotografia.MesmoContextoDeImagem(contaDaPreviaDoCheckpoint, slotDaPreviaDoCheckpoint,
                    previaDoCheckpoint, conta, CostaSlots.Atual, checkpoint, trocandoSlot) ||
                (checkpoint.position - player.transform.position).sqrMagnitude > 100f)
                return;

            proximaPreviaDoSlot = Time.unscaledTime + 4f;
            StartCoroutine(CapturarPreviaDoSlot(CostaSlots.Atual, conta, checkpoint));
        }

        private IEnumerator CapturarPreviaDoSlot(int slot, CostaLedger.Account conta, CostaCheckpoint checkpoint)
        {
            yield return new WaitForEndOfFrame();
            if (!ContextoDaPreviaValido(slot, conta, checkpoint) || !IsSinglePlayer || photoActive ||
                inMenu || overlay != FieldOverlay.None || !Application.isFocused || player == null ||
                !CostaFotografia.AreaDeCapturaValida(Screen.width, Screen.height) ||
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
                using (CapturarPreviaMarker.Auto())
                {
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(tela);
                    Graphics.Blit(tela, pequena);
                }
                if (!leituraAssincronaIndisponivel && SystemInfo.supportsAsyncGPUReadback)
                {
                    try
                    {
                        var leitura = SolicitarLeituraRgba(pequena);
                        pequena = null; // The callback owns it, even if this scene is unloaded.
                        previaEmGravacao = checkpoint;
                        contaDaPreviaEmGravacao = conta;
                        slotDaPreviaEmGravacao = slot;
                        gravacaoDaPrevia = GravarPreviaQuandoPronta(slot, conta, checkpoint, leitura, (uint)largura, (uint)altura);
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
                    using (LerPreviaSincronaMarker.Auto())
                        imagem.ReadPixels(new Rect(0, 0, largura, altura), 0, 0, false);
                    // Copia só a prévia reduzida; o encoder de array é seguro fora da thread principal.
                    byte[] pixels = imagem.GetRawTextureData();
                    previaEmGravacao = checkpoint;
                    contaDaPreviaEmGravacao = conta;
                    slotDaPreviaEmGravacao = slot;
                    gravacaoDaPrevia = CodificarPreviaDoSlot(slot, conta, checkpoint, pixels, imagem.graphicsFormat,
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
            CostaLedger.Account conta, CostaCheckpoint checkpoint, System.Threading.Tasks.Task<byte[]> leitura, uint largura, uint altura)
        {
            byte[] pixels = await leitura;
            if (this == null) return false;
            if (pixels == null)
            {
                leituraAssincronaIndisponivel = true;
                return false;
            }
            if (!ContextoDaPreviaValido(slot, conta, checkpoint))
                return false;
            return await CodificarPreviaDoSlot(slot, conta, checkpoint, pixels,
                UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, largura, altura);
        }

        private async System.Threading.Tasks.Task<bool> CodificarPreviaDoSlot(int slot,
            CostaLedger.Account conta, CostaCheckpoint checkpoint, byte[] pixels, UnityEngine.Experimental.Rendering.GraphicsFormat formato,
            uint largura, uint altura)
        {
            byte[] jpeg = await System.Threading.Tasks.Task.Run(() =>
                ImageConversion.EncodeArrayToJPG(pixels, formato, largura, altura, quality:72));
            // O await retorna ao contexto Unity da chamada; checkpoint trocado não recebe prévia antiga.
            if (this == null || !ContextoDaPreviaValido(slot, conta, checkpoint) || jpeg == null)
                return false;
            return await CostaSlots.GravarPrevia(slot, checkpoint, jpeg);
        }
    }
}
