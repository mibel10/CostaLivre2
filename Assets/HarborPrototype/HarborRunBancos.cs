using UnityEngine;
using static CostaLivre.CostaText;
using AcaoBanco = CostaLivre.CostaBancoCampanha.Acao;
using EstadoDoBanco = CostaLivre.CostaBancoCampanha.Estado;
using FaseBanco = CostaLivre.CostaBancoCampanha.Fase;
using ModoBanco = CostaLivre.CostaBancoCampanha.Modo;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int agenciaAberta, dificuldadeBanco;
        private bool verPartitura;
        private string mensagemBanco;
        private CostaCinematic cenaDoBanco;
        private int ocorrenciaBanco = -1;
        private CostaLedger.Account contaDaOcorrenciaBanco;
        private float tentarSalvarAlertaBanco;
        private bool falhaBancoPendente;
        private float proximaTentativaFalhaBanco;

        private EstadoDoBanco EstadoBanco => jobs?.Account.bancoDasMares ?? default;
        private bool PodeUsarBanco => IsSinglePlayer && secondPlayer == null && !harborJob &&
            !jobs.InProgress && !FreteAtivo && sideJobs?.Active != true;

        private Vector3? DestinoBanco
        {
            get
            {
                var estado = EstadoBanco;
                if (!PodeUsarBanco || !estado.Ativo)
                    return null;
                var agencia = CostaInteriorPlan.Bancos[estado.capitulo];
                return estado.fase switch
                {
                    FaseBanco.Escolha => agencia.GuiaBanco,
                    FaseBanco.Desafio => agencia.MesaBanco,
                    FaseBanco.Coleta => agencia.NucleoBanco,
                    FaseBanco.Entrega => agencia.EntregaBanco,
                    _ => null
                };
            }
        }

        private static string NomeBanco(int capitulo) => capitulo == 0
            ? L("Tide Bank · Calado", "Banco das Marés · Calado")
            : L("Tide Bank · Mirante", "Banco das Marés · Mirante");

        private static bool PertoDoBanco(Vector3 posicao, Vector3 ponto) =>
            Mathf.Abs(posicao.y - ponto.y) < .85f && (posicao - ponto).sqrMagnitude < 2.72f;

        private int AgenciaAoAlcance()
        {
            if (!PodeUsarBanco || car != null || CurrentLift >= 0 || CurrentSeat >= 0)
                return -1;
            Vector3 posicao = player.transform.position;
            var estado = EstadoBanco;
            if (DestinoBanco is Vector3 destino && PertoDoBanco(posicao, destino))
                return estado.capitulo;
            for (int i = 0; i < CostaInteriorPlan.Bancos.Length; i++)
                if (PertoDoBanco(posicao, CostaInteriorPlan.Bancos[i].GuiaBanco))
                    return i;
            return -1;
        }

        private string AvisoBanco(string usar)
        {
            int agencia = AgenciaAoAlcance();
            return agencia < 0 ? "" : L($"{usar} {NomeBanco(agencia)}", $"{usar} {NomeBanco(agencia)}");
        }

        private string StatusBanco(EstadoDoBanco estado) => estado.fase switch
        {
            FaseBanco.Escolha => L("Speak to the gallery guide", "Converse com a guia da galeria"),
            FaseBanco.Desafio => estado.modo == ModoBanco.Ressonancia
                ? L("Play the tide score at the prism table", "Toque a partitura das marés na mesa de prismas")
                : L("Arrange the pieces at the prism table", "Monte o mosaico na mesa de prismas"),
            FaseBanco.Coleta => L("Collect the glowing core", "Recolha o núcleo cintilante"),
            FaseBanco.Entrega when !estado.alertaEncerrado || wantedLevel > 0 =>
                L("Wait for the alert to clear before delivering the core", "Espere o alerta baixar antes de entregar o núcleo"),
            FaseBanco.Entrega => L("Take the core to the outdoor exhibit", "Leve o núcleo à exposição externa"),
            _ => ""
        };

        private bool UsarBancoDasMares()
        {
            int agencia = AgenciaAoAlcance();
            if (agencia < 0)
                return false;
            agenciaAberta = agencia;
            dificuldadeBanco = EstadoBanco.dificuldade;
            mensagemBanco = "";
            OpenOverlay(FieldOverlay.BancoDasMares);
            return true;
        }

        private void DesenharBancoDasMares()
        {
            DrawServiceFrame(NomeBanco(agenciaAberta), 370);
            if (overlay != FieldOverlay.BancoDasMares)
            {
                EndServiceFrame();
                return;
            }

            var estado = EstadoBanco;
            var agencia = CostaInteriorPlan.Bancos[agenciaAberta];
            Vector3 posicao = player.transform.position;
            bool naGuia = PertoDoBanco(posicao, agencia.GuiaBanco);
            bool aqui = estado.capitulo == agenciaAberta;
            AcaoBanco? acao = null;
            int valor = 0;
            if (estado.Ativo)
            {
                GUI.Label(new Rect(20, 48, 575, 26), StatusBanco(estado));
                if (aqui && estado.fase == FaseBanco.Escolha && naGuia)
                    acao = DesenharEscolhaBanco(out valor);
                else if (aqui && estado.fase == FaseBanco.Desafio && PertoDoBanco(posicao, agencia.MesaBanco))
                    acao = DesenharDesafioBanco(estado, out valor);
                else if (aqui && estado.fase == FaseBanco.Coleta && PertoDoBanco(posicao, agencia.NucleoBanco) &&
                    CostaUi.Button(new Rect(20, 105, 290, 48), L("Collect the core", "Recolher o núcleo"), serviceButton))
                    acao = AcaoBanco.Recolher;
                else if (aqui && estado.fase == FaseBanco.Entrega && estado.alertaEncerrado && wantedLevel == 0 &&
                    PertoDoBanco(posicao, agencia.EntregaBanco) &&
                    CostaUi.Button(new Rect(20, 105, 290, 48), L("Deliver to the exhibition", "Entregar à exposição"), serviceButton))
                    acao = AcaoBanco.Entregar;

                if (naGuia && CostaUi.Button(new Rect(20, 309, 210, 34), L("End attempt", "Encerrar tentativa"), serviceButton))
                    acao = AcaoBanco.Cancelar;
            }
            else
            {
                bool pago = (estado.pagos & (1 << agenciaAberta)) != 0;
                string relato = aqui && estado.fase == FaseBanco.Falha
                    ? L("The core went dark. Speak to the guide for another attempt.", "O núcleo se apagou. Procure a guia para tentar novamente.")
                    : pago ? L($"Best score: {estado.Melhor(agenciaAberta)} pts. Replay for a new record.",
                        $"Recorde de {estado.Melhor(agenciaAberta)} pts. Repita para melhorar a marca.")
                    : L("Help the gallery return the luminous core to its exhibition.",
                        "Ajude a galeria a levar o núcleo cintilante até a exposição.");
                GUI.Label(new Rect(20, 54, 575, 32), relato);
                if (!CostaBancoCampanha.Disponivel(estado, agenciaAberta))
                    GUI.Label(new Rect(20, 105, 575, 30),
                        L("Finish the Calado chapter to unlock this exhibition.", "Conclua o capítulo de Calado para liberar esta exposição."));
                else if (wantedLevel > 0)
                    GUI.Label(new Rect(20, 105, 575, 30),
                        L("Come back after the alert clears.", "Volte quando o alerta baixar."));
                else if (naGuia && CostaUi.Button(new Rect(20, 105, 290, 44), pago
                    ? L("Try for a record", "Disputar recorde") : L("Begin chapter", "Começar capítulo"), serviceButton))
                {
                    acao = AcaoBanco.Iniciar;
                    valor = agenciaAberta;
                }
            }
            if (!string.IsNullOrEmpty(mensagemBanco))
                GUI.Label(new Rect(20, 270, 575, 28), mensagemBanco);
            EndServiceFrame();

            if (acao.HasValue && PodeUsarBanco)
                AplicarAcaoBanco(estado, acao.Value, valor);
        }

        private AcaoBanco? DesenharEscolhaBanco(out int valor)
        {
            valor = 0;
            string dificuldade = dificuldadeBanco switch
            {
                1 => L("Challenge", "Desafio"),
                2 => L("Virtuoso", "Virtuose"),
                _ => L("Easygoing", "Tranquilo")
            };
            GUI.Label(new Rect(20, 80, 575, 27),
                L("Choose how to awaken the core. Both routes unlock the exhibition.",
                    "Escolha como despertar o núcleo. Os dois caminhos liberam a exposição."));
            if (CostaUi.Button(new Rect(20, 113, 275, 35), L($"Difficulty · {dificuldade}", $"Dificuldade · {dificuldade}"), serviceButton))
                dificuldadeBanco = (dificuldadeBanco + 1) % 3;
            if (CostaUi.Button(new Rect(20, 168, 275, 44), L("Resonance", "Ressonância"), serviceButton))
            {
                valor = dificuldadeBanco;
                return AcaoBanco.Escolher;
            }
            if (CostaUi.Button(new Rect(318, 168, 275, 44), L("Mosaic", "Mosaico"), serviceButton))
            {
                valor = 3 + dificuldadeBanco;
                return AcaoBanco.Escolher;
            }
            GUI.Label(new Rect(20, 215, 290, 25), L("Repeat the score in order", "Repita a partitura na ordem"));
            GUI.Label(new Rect(318, 215, 275, 25), L("Rotate tiles to match the design", "Gire as peças até formar o desenho"));
            return null;
        }

        private static string SimboloBanco(int simbolo) => simbolo switch
        {
            1 => L("Moon", "Lua"),
            2 => L("Sun", "Sol"),
            3 => L("Star", "Estrela"),
            _ => L("Wave", "Onda")
        };

        private AcaoBanco? DesenharDesafioBanco(EstadoDoBanco estado, out int valor)
        {
            valor = 0;
            int passos = CostaBancoCampanha.Passos(estado);
            int limite = CostaBancoCampanha.LimiteErros(estado);
            GUI.Label(new Rect(20, 79, 575, 28), L($"Alert {estado.erros}/{limite}", $"Alerta {estado.erros}/{limite}"));
            if (estado.modo == ModoBanco.Ressonancia && CostaUi.Button(new Rect(334, 78, 259, 31),
                verPartitura ? L("Hide score", "Ocultar partitura") : L("Read score", "Ler partitura"), serviceButton))
                verPartitura = !verPartitura;
            if (estado.modo == ModoBanco.Mosaico || verPartitura)
                for (int i = 0; i < passos; i++)
                    GUI.Label(new Rect(25 + 112 * i, 123, 105, 25), $"{i + 1}. {SimboloBanco(CostaBancoCampanha.Alvo(estado, i))}");

            if (estado.modo == ModoBanco.Ressonancia)
            {
                for (int i = 0; i < 4; i++)
                    if (CostaUi.Button(new Rect(20 + 144 * i, 159, 136, 47), SimboloBanco(i), serviceButton))
                    {
                        valor = i;
                        verPartitura = false;
                        return AcaoBanco.Simbolo;
                    }
                GUI.Label(new Rect(20, 217, 575, 25), L($"Notes played {estado.progresso}/{passos}", $"Notas tocadas {estado.progresso}/{passos}"));
                return null;
            }

            for (int i = 0; i < passos; i++)
                if (CostaUi.Button(new Rect(20 + 112 * i, 159, 105, 47),
                    $"{i + 1} · {SimboloBanco(CostaBancoCampanha.Peca(estado, i))}", serviceButton))
                {
                    valor = i;
                    return AcaoBanco.Girar;
                }
            return CostaUi.Button(new Rect(20, 215, 225, 35), L("Check mosaic", "Conferir mosaico"), serviceButton)
                ? AcaoBanco.Conferir : null;
        }

        private bool acaoBancoPendente;

        private System.Collections.IEnumerator AguardarAcaoBanco(EstadoDoBanco antes,
            AcaoBanco acao, int valor, int slot, int agencia)
        {
            float prazo = Time.unscaledTime + 6f;
            try
            {
                while (jobs.Ledger.GravacaoOcupada && Time.unscaledTime < prazo)
                {
                    if (CostaSlots.Atual != slot || overlay != FieldOverlay.BancoDasMares || agenciaAberta != agencia)
                        yield break;
                    yield return null;
                }
                if (CostaSlots.Atual != slot || overlay != FieldOverlay.BancoDasMares ||
                    agenciaAberta != agencia || !PodeUsarBanco || EstadoBanco.revisao != antes.revisao)
                    yield break;
                if (jobs.Ledger.GravacaoOcupada)
                {
                    mensagemBanco = L("The previous save has not finished. Try again later.",
                        "A gravação anterior ainda não terminou. Tente de novo daqui a pouco.");
                    yield break;
                }
                acaoBancoPendente = false;
                AplicarAcaoBanco(antes, acao, valor);
            }
            finally { acaoBancoPendente = false; }
        }

        private void AplicarAcaoBanco(EstadoDoBanco antes, AcaoBanco acao, int valor)
        {
            if (acaoBancoPendente) return;
            if (jobs.Ledger.GravacaoOcupada)
            {
                acaoBancoPendente = true;
                mensagemBanco = L("Finishing the current save…", "Terminando o salvamento atual…");
                StartCoroutine(AguardarAcaoBanco(antes, acao, valor, CostaSlots.Atual, agenciaAberta));
                return;
            }
            if (!jobs.Ledger.AgirNoBanco(jobs.Account, antes.revisao, acao, valor, out int recebido))
            {
                mensagemBanco = jobs.Ledger.GravacaoOcupada
                    ? L("A save is in progress. Try again in a moment.", "Ainda estou salvando. Tente daqui a pouco.")
                    : L("Changes could not be saved. Try again.", "Não foi possível salvar. Tente novamente.");
                return;
            }
            mensagemBanco = "";
            var estado = EstadoBanco;
            if (acao == AcaoBanco.Iniciar)
            {
                FecharComCenaDoBanco(estado.capitulo, introducao: true);
                return;
            }
            if (acao is AcaoBanco.Escolher or AcaoBanco.Cancelar)
            {
                verPartitura = true;
                CloseOverlay();
                if (acao == AcaoBanco.Escolher)
                    ShowWorldNotice(StatusBanco(estado));
                return;
            }
            if (estado.fase == FaseBanco.Falha || acao == AcaoBanco.Recolher)
            {
                CloseOverlay();
                if (acao == AcaoBanco.Recolher)
                    AcionarAlertaBanco(estado);
                else
                    StartPursuit(1.2f, nivelDaMissao: 1);
                ShowWorldNotice(estado.fase == FaseBanco.Falha
                    ? L("The prism went dark. The guide can reset it.", "O prisma apagou. A guia pode reiniciar o desafio.")
                    : StatusBanco(estado));
                return;
            }
            if (acao == AcaoBanco.Entregar)
            {
                effects.Play(Cue.Reward, .56f);
                city.AtualizarExposicoesDoBanco(estado.pagos);
                string resultado = recebido > 0
                    ? L($"Exhibition opened · {estado.pontuacao} pts · +${recebido:N0}", $"Exposição aberta · {estado.pontuacao} pts · +${recebido:N0}")
                    : L($"Attempt complete · {estado.pontuacao} pts", $"Tentativa concluída · {estado.pontuacao} pts");
                FecharComCenaDoBanco(estado.capitulo, introducao: false, resultado: resultado);
                return;
            }
            if (estado.fase == FaseBanco.Coleta)
            {
                effects.Play(Cue.Discovery, .45f);
                CloseOverlay();
                ShowWorldNotice(StatusBanco(estado));
            }
            else if (estado.erros > antes.erros)
            {
                effects.Play(Cue.Lock, .35f);
                mensagemBanco = L("The prism faded. Check the pattern and try again.", "O prisma perdeu o brilho. Confira o padrão e tente de novo.");
            }
        }

        private void AcionarAlertaBanco(EstadoDoBanco estado)
        {
            StartPursuit(1.2f, nivelDaMissao: 1 + estado.dificuldade);
            ocorrenciaBanco = estado.revisao;
            contaDaOcorrenciaBanco = jobs?.Account;
            tentarSalvarAlertaBanco = 0f;
        }

        private void AtualizarAlertaBanco()
        {
            if (falhaBancoPendente)
                TentarRegistrarFalhaBanco();
            var estado = EstadoBanco;
            if (!PodeUsarBanco)
                return;
            if (estado.fase != FaseBanco.Entrega || estado.alertaEncerrado)
            {
                ocorrenciaBanco = -1;
                contaDaOcorrenciaBanco = null;
                tentarSalvarAlertaBanco = 0f;
                return;
            }
            if (contaDaOcorrenciaBanco != jobs.Account || ocorrenciaBanco != estado.revisao)
            {
                AcionarAlertaBanco(estado);
                return;
            }
            if (wantedLevel > 0 || pursuit || Time.unscaledTime < tentarSalvarAlertaBanco)
                return;
            tentarSalvarAlertaBanco = Time.unscaledTime + 2f;
            if (jobs.Ledger.AgirNoBanco(jobs.Account, estado.revisao, AcaoBanco.BaixarAlerta, 0, out _))
                ShowWorldNotice(StatusBanco(EstadoBanco));
        }

        private void RegistrarFalhaBanco()
        {
            if (!IsSinglePlayer || !EstadoBanco.Ativo)
                return;
            falhaBancoPendente = true;
            proximaTentativaFalhaBanco = 0f;
            TentarRegistrarFalhaBanco();
        }

        private void TentarRegistrarFalhaBanco()
        {
            if (!IsSinglePlayer || Time.unscaledTime < proximaTentativaFalhaBanco)
                return;
            proximaTentativaFalhaBanco = Time.unscaledTime + 2f;
            var estado = EstadoBanco;
            if (!estado.Ativo)
            {
                falhaBancoPendente = false;
                return;
            }
            jobs.Ledger.FinishBank();
            if (jobs.Ledger.BankWritePending)
                return;
            // FinishBank pode publicar uma gravação anterior e mudar a revisão; reler antes do CAS.
            estado = EstadoBanco;
            if (!estado.Ativo)
            {
                falhaBancoPendente = false;
                return;
            }
            if (jobs.Ledger.AgirNoBanco(jobs.Account, estado.revisao, AcaoBanco.Perder, 0, out _))
                falhaBancoPendente = false;
            else
                Debug.LogWarning("Não foi possível salvar a falha do Banco das Marés; tentando novamente.");
        }

        private void FecharComCenaDoBanco(int capitulo, bool introducao, string resultado = null)
        {
            CloseOverlay();
            if (cinematics == null || cinematics.Active)
            {
                if (resultado != null)
                    ShowWorldNotice(resultado);
                return;
            }

            var local = CostaInteriorPlan.Bancos[capitulo];
            Transform raiz = playerBody.Root;
            Quaternion inverso = Quaternion.Inverse(raiz.rotation);
            Vector3 origem = raiz.position;
            Vector3 Enquadrar(Vector3 ponto) => inverso * (ponto - origem);
            CostaCinematic.Shot Plano(Vector3 alvo, Vector3 inicio, Vector3 fim) => new()
            {
                seconds = 3.8f, dissolve = .55f, fieldOfView = 53,
                lookAt = Enquadrar(alvo), start = Enquadrar(alvo + inicio), finish = Enquadrar(alvo + fim)
            };
            Vector3 guia = local.GuiaBanco + new Vector3(.35f, 1.35f, .72f);
            Vector3 mesa = local.MesaBanco + Vector3.up * 1.1f;
            Vector3 exposicao = local.EntregaBanco + Vector3.up * 1.05f;
            cenaDoBanco = ScriptableObject.CreateInstance<CostaCinematic>();
            cenaDoBanco.name = "Banco das Marés";
            cenaDoBanco.shots = introducao ? new[]
            {
                Plano(guia, new(-1.7f, .38f, -2.3f), new(-1.1f, .24f, -1.8f)),
                Plano(mesa, new(-2.2f, .82f, -2.1f), new(-1.6f, .7f, -1.9f))
            } : new[]
            {
                Plano(exposicao, new(-2.3f, .67f, -3.3f), new(-1.8f, .59f, -2.6f)),
                Plano(exposicao, new(1.9f, .95f, -3.4f), new(1.5f, .69f, -2.7f))
            };
            cenaDoBanco.lines = new[]
            {
                introducao
                    ? capitulo == 0
                        ? CostaCinematic.FalaLocal("galeria_calado_inicio", "Guia", .8f, 3.5f,
                            "The tide left a sleeping core in our gallery.", "A maré deixou um núcleo adormecido na nossa galeria.")
                        : CostaCinematic.FalaLocal("galeria_mirante_inicio", "Guia", .8f, 3.5f,
                            "The Lookout core holds the last colors of dusk.", "O núcleo do Mirante guarda as últimas cores do crepúsculo.")
                    : capitulo == 0
                        ? CostaCinematic.FalaLocal("galeria_calado_retorno", "Guia", .8f, 3.5f,
                            "The first tide brought Calado its light again.", "A primeira maré voltou a iluminar Calado.")
                        : CostaCinematic.FalaLocal("galeria_mirante_retorno", "Guia", .8f, 3.5f,
                            "Both coastal exhibitions are shining again.", "As duas exposições da costa voltaram a brilhar."),
                introducao
                    ? CostaCinematic.FalaLocal("galeria_instrucoes", "Guia", 4.3f, 3.4f,
                        "Wake it with the score or the mosaic.", "Desperte-o com a partitura ou com o mosaico.")
                    : capitulo == 0
                        ? CostaCinematic.FalaLocal("galeria_calado_fim", "Guia", 4.3f, 3.4f,
                            "The Lookout guide can now welcome you.", "A guia do Mirante agora pode receber você.")
                        : CostaCinematic.FalaLocal("galeria_mirante_fim", "Guia", 4.3f, 3.4f,
                            "The galleries remain open for new records.", "As galerias continuam abertas para novos recordes.")
            };
            if (cinematics.Play(cenaDoBanco, playerBody, player, () =>
            {
                Destroy(cenaDoBanco);
                cenaDoBanco = null;
                if (!introducao || !UsarBancoDasMares())
                    SetCursor(true);
                if (resultado != null)
                    ShowWorldNotice(resultado);
            }, resposta: city?.Interiors?.GuiaDaExposicao(capitulo), narracaoLocal: true))
                SetCursor(false);
            else
            {
                Destroy(cenaDoBanco);
                cenaDoBanco = null;
                if (resultado != null)
                    ShowWorldNotice(resultado);
            }
        }
    }
}
