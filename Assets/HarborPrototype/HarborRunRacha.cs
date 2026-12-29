using UnityEngine;
using static CostaLivre.CostaText;
using Fase = CostaLivre.CostaRacha.Fase;
using Motivo = CostaLivre.CostaRacha.Motivo;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaRacha.Tentativa rachaSolo = new();
        private readonly CostaRacha.Vista vistaRachaSolo = new() { id = -1 };
        private readonly System.Collections.Generic.Dictionary<(int Pista,int Carro), int[]> parciaisDaSessao = new();
        private CostaLedger.Account contaDasParciais;
        private int slotDasParciais = -1, carroDasParciais = -1;
        private bool parciaisRegistradas;

        private void PrepararParciaisRacha(int carro)
        {
            if (!ReferenceEquals(contaDasParciais, jobs.Account) || slotDasParciais != CostaSlots.Atual)
            {
                parciaisDaSessao.Clear();
                contaDasParciais = jobs.Account;
                slotDasParciais = CostaSlots.Atual;
            }
            carroDasParciais = carro;
            parciaisRegistradas = false;
        }

        private void RegistrarParciaisConcluidas()
        {
            if (parciaisRegistradas || carroDasParciais < 0 || rachaSolo.Estado != Fase.Concluida ||
                !ReferenceEquals(contaDasParciais, jobs?.Account) || slotDasParciais != CostaSlots.Atual) return;
            parciaisRegistradas = true;
            var parciais = rachaSolo.CopiarParciaisCompletas();
            if (parciais == null) return;
            var chave = (rachaSolo.Id, carroDasParciais);
            if (!parciaisDaSessao.TryGetValue(chave, out var anterior) || parciais[^1] < anterior[^1])
                parciaisDaSessao[chave] = parciais;
        }

        private CostaVehicle veiculoDoRacha;
        private CostaLedger livroDoRacha;
        private CostaLedger.Account contaDoRacha;
        private float tentarPagarRachaEm;
        private int rachaNoQuadro = -1;
        private int ultimoRacha = -1, ultimaFaseRacha, ultimoResultadoRacha, ultimoPagamentoRacha;
        private int legendaRacha = int.MinValue, legendaPista, legendaFase, legendaPonto, legendaCombo;
        private bool legendaRachaPt;
        private string textoRacha = "", textoRachaCompacto = "";

        private CostaRacha.Vista VistaRacha
        {
            get
            {
                if (session.Online)
                    return session.RachaRecebido;
                if (rachaSolo.Id < 0 || contaDoRacha != jobs?.Account)
                    return null;
                if (rachaNoQuadro != Time.frameCount)
                {
                    rachaNoQuadro = Time.frameCount;
                    rachaSolo.Preencher(vistaRachaSolo, Time.time, contaDoRacha.recordesRacha?.Ler(rachaSolo.Id) ?? 0);
                }
                return vistaRachaSolo;
            }
        }

        private Vector3? PontoDoRacha => CostaRacha.Destino(VistaRacha);
        private bool RachaEmCurso => VistaRacha?.Ativa == true;

        private bool ProntoParaRacha(int id) => CostaRacha.Valida(id) && CanUseDrivingControls && !IsPolice &&
            !car.Wrecked && !car.FuelBurning && !vehicleMotion.Active && Mathf.Abs(car.SignedSpeed) <= 2.8f &&
            !deathScreen.BlocksGameplay && !temporadaSolo.Estado(PilotoSolo).ativo &&
            CheckpointDaTemporada == null && CheckpointDaProva == null && !TemProfissaoAtiva &&
            !chamado.Ativo && !tutorialDaBalsaAtivo && !harborJob && !UsingContractObjective() &&
            (CostaRacha.Pistas[id].Modo != CostaRacha.Modalidade.Drift || !car.IsBike);

        private bool UsarRacha()
        {
            if (!CanUseDrivingControls || session.Online && !session.RachaDisponivel)
                return false;
            int id = CostaRacha.QuiosqueProximo(car.Root.position);
            if (id < 0) return false;
            if (RachaEmCurso)
            {
                if (session.Online) session.Request("racha_cancelar");
                else rachaSolo.Cancelar();
                rachaNoQuadro = -1;
                return true;
            }
            IniciarRacha(id);
            return true;
        }

        private void IniciarRacha(int id)
        {
            if (!ProntoParaRacha(id))
            {
                ShowWorldNotice(L("Stop as the driver in an available vehicle to start.", "Pare como motorista num veículo disponível para começar."));
                return;
            }
            if (!CostaRacha.Aberta(CostaRacha.Pistas[id], InteriorHour))
            {
                ShowWorldNotice(L("Night race · opens 20:00–05:00.", "Corrida clandestina · das 20h às 5h."));
                return;
            }
            if (session.Online)
                session.Request("racha_entrar", id);
            else
            {
                int modelo = System.Array.IndexOf(cars, car);
                bool medirParciais = IsSinglePlayer && CampanhaPrincipalPausada && secondPlayer == null &&
                    modelo >= 0 && modelo < CostaVehicle.GarageSize && PossuiNaColecao(jobs.Account.OwnedVehiclesMask, modelo) &&
                    CostaRacha.Pistas[id].Modo == CostaRacha.Modalidade.Rua;
                if (!rachaSolo.Iniciar(id, 0, car.Root.position, Time.time, InteriorHour, medirParciais))
                {
                    // Não apagar o GPS para uma prova que não começou.
                    ShowWorldNotice(rachaSolo.PagamentoPendente
                        ? L("Previous prize still saving. Try again in a moment.", "O prêmio anterior ainda está sendo salvo. Tente de novo em instantes.")
                        : rachaSolo.Ativa ? L("A race is already in progress.", "Já tem uma prova em andamento.")
                        : L("Return to this race kiosk to start.", "Volte ao quiosque da prova para começar."));
                    return;
                }
                PrepararParciaisRacha(medirParciais ? modelo : -1);
                veiculoDoRacha = car;
                contaDoRacha = jobs.Account;
                livroDoRacha = jobs.Ledger;
                rachaNoQuadro = -1;
            }
            cityMap.ClearWaypoint();
        }

        private void AtualizarRachaLocal()
        {
            if (session.Online)
            {
                rachaSolo.Cancelar();
            }
            else if (rachaSolo.Ativa)
            {
                bool valida = contaDoRacha == jobs.Account && car == veiculoDoRacha && car != null &&
                    !car.Wrecked && !car.FuelBurning && !deathScreen.BlocksGameplay && CanUseDrivingControls;
                var dano = valida ? car.Damage : default;
                rachaSolo.Avancar(0, valida, valida ? car.Root.position : default,
                    valida ? car.Root.eulerAngles.y : 0f, valida ? car.SignedSpeed : 0f, dano.x + dano.y, Time.time, vehicleBraking);
            }
            if (!session.Online) RegistrarParciaisConcluidas();
            if (!session.Online && rachaSolo.PagamentoPendente && Time.unscaledTime >= tentarPagarRachaEm)
            {
                tentarPagarRachaEm = Time.unscaledTime + 2.5f;
                if (livroDoRacha.GravarRacha(contaDoRacha, rachaSolo.Id, rachaSolo.Resultado))
                {
                    rachaSolo.ConfirmarPagamento();
                    if (contaDoRacha == jobs.Account)
                        worldInteractive?.AddReputation(player.transform.position, 20);
                }
            }
            rachaNoQuadro = -1;
            var vista = VistaRacha;
            if (vista == null)
            {
                ultimoRacha = -1;
                return;
            }
            int fase = vista.f;
            int resultado = fase == (int)Fase.Concluida ? vista.ms : 0;
            if (fase == ultimaFaseRacha && vista.id == ultimoRacha && resultado == ultimoResultadoRacha &&
                vista.pay == ultimoPagamentoRacha) return;
            ultimoRacha = vista.id;
            ultimaFaseRacha = fase;
            ultimoResultadoRacha = resultado;
            ultimoPagamentoRacha = vista.pay;
            if (fase == (int)Fase.Falhou)
                ShowWorldNotice(vista.m switch
                {
                    (int)Motivo.Queimada => L("False start. Return to the kiosk and wait for green.", "Queimou a largada. Volte ao quiosque e espere o verde."),
                    (int)Motivo.Fora => L("Outside the course.", "Saiu da área da prova."),
                    (int)Motivo.Carro => L("Race abandoned: driver or vehicle lost.", "Prova abandonada: perdeu o motorista ou o veículo."),
                    (int)Motivo.Cancelada => L("Race cancelled.", "Prova cancelada."),
                    (int)Motivo.SemPontos => L("Not enough drift points.", "Pontuação de drift insuficiente."),
                    _ => L("Race time expired.", "O tempo da prova acabou.")
                });
            else if (fase == (int)Fase.Concluida && CostaRacha.Valida(vista.id))
            {
                string marca = CostaRacha.Marca(CostaRacha.Pistas[vista.id], vista.ms);
                string recorde = CostaRacha.Marca(CostaRacha.Pistas[vista.id], vista.best);
                ShowWorldNotice(vista.pendente != 0
                    ? L($"Finished · {marca} · saving prize…", $"Concluiu · {marca} · gravando prêmio…")
                    : L($"Finished · {marca} · +${vista.pay} · Best {recorde}", $"Concluiu · {marca} · +${vista.pay} · Recorde {recorde}"));
                if (vista.pay > 0) effects.Play(Cue.Reward);
            }
            else if (fase == (int)Fase.Correndo)
                effects.Play(Cue.PanelOpen, .5f);
        }

        private string PromptDeRacha(string use)
        {
            if (!CanUseDrivingControls || session.Online && !session.RachaDisponivel) return "";
            int id = CostaRacha.QuiosqueProximo(car.Root.position);
            if (id < 0) return "";
            if (RachaEmCurso) return textoConducao.Acao(use, L("Cancel race", "Cancelar prova"));
            var pista = CostaRacha.Pistas[id];
            return CostaRacha.Aberta(pista, InteriorHour)
                ? textoConducao.Acao(use, L("Enter · ", "Inscrever · ") + pista.Nome)
                : pista.Nome + L(" · opens 20:00", " · abre às 20h");
        }

        private string StatusDoRacha(bool compacto = false)
        {
            var vista = VistaRacha;
            if (vista?.Ativa != true || !CostaRacha.Valida(vista.id)) return "";
            var pista = CostaRacha.Pistas[vista.id];
            var fase = (Fase)vista.f;
            int unidade = fase != Fase.Correndo || pista.Modo == CostaRacha.Modalidade.Drift
                ? (vista.ms + 999) / 1000 : vista.ms / 100;
            int pontos = vista.pts / 10 * 10;
            if (legendaRacha == unidade && legendaPista == vista.id && legendaFase == vista.f &&
                legendaPonto == vista.g && legendaCombo == (pontos * 8 + vista.cb) && legendaRachaPt == Portuguese)
                return compacto ? textoRachaCompacto : textoRacha;
            legendaRacha = unidade;
            legendaPista = vista.id;
            legendaFase = vista.f;
            legendaPonto = vista.g;
            legendaCombo = pontos * 8 + vista.cb;
            legendaRachaPt = Portuguese;
            string objetivo = fase switch
            {
                Fase.Alinhar => L($"Stop facing the course · {unidade}s · Best {CostaRacha.Marca(pista, vista.best)}",
                    $"Pare olhando para o percurso · {unidade}s · Recorde {CostaRacha.Marca(pista, vista.best)}"),
                Fase.Largada => L($"HOLD · {unidade}", $"SEGURE · {unidade}"),
                _ when pista.Modo == CostaRacha.Modalidade.Drift =>
                    L($"{pontos} pts · x{Mathf.Max(1, vista.cb)} · {unidade}s", $"{pontos} pts · x{Mathf.Max(1, vista.cb)} · {unidade}s"),
                _ when pista.Modo == CostaRacha.Modalidade.Arrancada =>
                    L($"GO · hold your lane · {unidade / 10f:F1}s", $"VAI · fique na faixa · {unidade / 10f:F1}s"),
                _ => L($"Checkpoint {vista.g + 1}/{pista.Portoes.Length} · {unidade / 10f:F1}s",
                    $"Portão {vista.g + 1}/{pista.Portoes.Length} · {unidade / 10f:F1}s")
            };
            string parcial = "";
            if (!session.Online && fase == Fase.Correndo && carroDasParciais >= 0 && vista.g > 0 &&
                ReferenceEquals(contaDasParciais, jobs?.Account) && slotDasParciais == CostaSlots.Atual &&
                parciaisDaSessao.TryGetValue((vista.id, carroDasParciais), out var best) && vista.g <= best.Length)
            {
                int? dif = CostaRacha.DiferencaParcial(rachaSolo.Parcial(vista.g - 1), best[vista.g - 1]);
                if (dif.HasValue)
                {
                    // Empate na precisão exibida não vira falso +0,0/−0,0.
                    float segundos = CostaRacha.DecimosDaParcial(dif.Value) / 10f;
                    parcial = segundos.ToString("+0.0;-0.0;=0.0") + "s";
                }
            }
            textoRacha = pista.Nome + " · " + objetivo +
                (parcial.Length > 0 ? " · " + L("Split ", "Parcial ") + parcial : "");
            // No HUD estreito não tomar uma segunda linha para o mesmo dado.
            textoRachaCompacto = objetivo + (parcial.Length > 0 ? " · " + parcial : "");
            return compacto ? textoRachaCompacto : textoRacha;
        }
    }
}
