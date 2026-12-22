using System;
using UnityEngine;
using static CostaLivre.CostaText;
using Regras = CostaLivre.CostaSantaLuzEventoRegras;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaSantaLuzEventos cenografiaSantaLuz;
        private readonly Regras.Prova[] provasSantaLuz = { new(), new(), new() };
        private Regras.Prova provaSantaLuz => provasSantaLuz[Mathf.Clamp(slotSantaLuz, 0, provasSantaLuz.Length - 1)];
        private TipoSantaLuzEvento agendaSantaLuz;
        private CostaVehicle carroDaVoltaSantaLuz;
        private Func<int, bool> pagarSantaLuz;
        private float relerAgendaSantaLuz;
        private int slotSantaLuz = -1, ultimaEtapaSantaLuz = -1;
        private TipoSantaLuzEvento ultimoTipoSantaLuz;
        private bool ultimoIdiomaSantaLuz;
        private string textoSantaLuz = "";

        private bool EventoSantaLuzAtivo => provaSantaLuz.Ativa;
        private Vector3? PontoEventoSantaLuz => EventoSantaLuzAtivo && !provaSantaLuz.Pagamento
            ? CostaSantaLuzEventos.Posicao(provaSantaLuz.Tipo, provaSantaLuz.Etapa) : null;

        private static Regras.Ponto LocalSantaLuz(Vector3 p) => new(p.x, p.y, p.z);
        private Vector3 LocalDaProvaSantaLuz => car != null ? car.Root.position : player.transform.position;

        private bool MundoDosEventosSantaLuz => worldReady && enteredRun && IsSinglePlayer &&
            CampanhaPrincipalPausada && !CenaLocalIsolada && !blockingWorldLoad && !worldLoading &&
            !trocandoSlot && !worldLoadFailed && !deathScreen.BlocksGameplay && secondPlayer == null;

        private bool OutroTrabalhoSantaLuzAtivo => TemProfissaoAtiva || RachaEmCurso || FreteAtivo ||
            MareAltaLocalEmAndamento ||
            AberturaAtiva || harborJob || jobs.InProgress || encounter.Active || chamado.Ativo ||
            circuitoDoMorro31.Ativo || bandejaDoMorro.Ativa || MissaoCriada23Ativa || CorridaCriada23Ativa || ceu22.Ativo || boliche22.Ativo ||
            football != null || minigames?.BlocksWorld == true || CheckpointDaTemporada.HasValue ||
            CheckpointDaProva.HasValue || ParkourActive;

        private bool PodeEventoSantaLuz => MundoDosEventosSantaLuz && !inMenu && overlay == FieldOverlay.None &&
            !pausedForFocus && !aplicativoSuspenso && !photoActive && !pursuit && wantedLevel == 0 &&
            !OutroTrabalhoSantaLuzAtivo && !vehicleMotion.Active && !EstouNaLancha && !Mergulhando &&
            CurrentSeat < 0 && CurrentLift < 0 && Time.timeScale > 0f;

        private bool APeSantaLuz => car == null && grounded && rollClock <= 0f && !Sliding;
        private bool DirigeSantaLuz => CanUseDrivingControls && !car.Wrecked && !car.FuelBurning;

        private static string NomeEventoSantaLuz(TipoSantaLuzEvento tipo) => tipo switch
        {
            TipoSantaLuzEvento.Feira => L("Waterfront Market", "Feira da Orla"),
            TipoSantaLuzEvento.Volta => L("Santa Luz Time Trial", "Volta de Santa Luz"),
            _ => L("Waterfront Lanterns", "Vigília da Orla")
        };

        private void AtualizarEventosSantaLuz()
        {
            if (cenografiaSantaLuz == null) return;
            if (!MundoDosEventosSantaLuz || slotSantaLuz != CostaSlots.Atual)
            {
                ResetarEventosSantaLuz();
                slotSantaLuz = CostaSlots.Atual;
                return;
            }
            if (inMenu || overlay != FieldOverlay.None || pausedForFocus || aplicativoSuspenso || photoActive || Time.timeScale <= 0f)
            {
                provaSantaLuz.Pausar();
                cenografiaSantaLuz.AtualizarFarol(TipoSantaLuzEvento.Nenhum, 0, false);
                cenografiaSantaLuz.PublicarDesvio(TipoSantaLuzEvento.Nenhum);
                if (livingWorld != null) livingWorld.FeiraDaOrlaAtiva = null;
                return;
            }

            Vector3 p = LocalDaProvaSantaLuz;
            float agora = Time.unscaledTime;
            if (agora >= relerAgendaSantaLuz)
            {
                relerAgendaSantaLuz = agora + Regras.LeituraDoClimaEm;
                agendaSantaLuz = Regras.Agenda(InteriorHour, worldWeather.Rain, agendaSantaLuz);
                provaSantaLuz.NovoDia(Regras.Dia(soloDaySeconds, HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour),
                    HarborDaylight.CycleSeconds));
            }
            if (EventoSantaLuzAtivo)
            {
                bool corrida = provaSantaLuz.Tipo == TipoSantaLuzEvento.Volta;
                bool fechouPelaChuva = Regras.TemporalPara(provaSantaLuz.Tipo, worldWeather.Rain);
                if ((!PodeEventoSantaLuz || corrida && (car != carroDaVoltaSantaLuz || !DirigeSantaLuz) ||
                    !corrida && car != null || fechouPelaChuva) && !provaSantaLuz.Pagamento)
                {
                    AvisarResultadoSantaLuz(provaSantaLuz.Cancelar());
                    if (fechouPelaChuva)
                        ShowWorldNotice(L("Rain closed the activity for now.", "A atividade fechou por causa da chuva."));
                }
                else if (!provaSantaLuz.Pagamento && PodeEventoSantaLuz && (!corrida || DirigeSantaLuz && car == carroDaVoltaSantaLuz))
                {
                    var result = provaSantaLuz.Passo(LocalSantaLuz(p), Time.deltaTime, true, corrida || APeSantaLuz);
                    AvisarResultadoSantaLuz(result);
                }
                // Uma prova concluída não volta a exigir o carro para receber o prêmio.
                if (provaSantaLuz.Pagamento)
                    AvisarResultadoSantaLuz(provaSantaLuz.Pagar(agora, pagarSantaLuz ??= GuardarProvaSantaLuz));
            }

            TipoSantaLuzEvento tipo = EventoSantaLuzAtivo ? provaSantaLuz.Tipo : agendaSantaLuz;
            int sinais = provaSantaLuz.Tipo == TipoSantaLuzEvento.Vigilia ? provaSantaLuz.Etapa - 1 :
                tipo == TipoSantaLuzEvento.Vigilia && provaSantaLuz.JaPago(tipo) ? Regras.Total(tipo) : 0;
            cenografiaSantaLuz.AtualizarCenario(tipo, p, sinais);
            // A Volta só pede desvio durante a prova; passar perto da placa
            // de largada não desloca a frota. A Feira abre com o relógio.
            cenografiaSantaLuz.PublicarDesvio(tipo == TipoSantaLuzEvento.Volta && (!EventoSantaLuzAtivo || provaSantaLuz.Pagamento)
                ? TipoSantaLuzEvento.Nenhum : tipo);
            if (livingWorld != null)
                livingWorld.FeiraDaOrlaAtiva = CostaSantaLuzEventos.TentarObterPontoDaFeira(out Vector3 feira)
                    ? feira : (Vector3?)null;
            if (EventoSantaLuzAtivo)
            {
                cenografiaSantaLuz.AtualizarFarol(tipo, provaSantaLuz.Etapa, !provaSantaLuz.Pagamento);
                return;
            }
            bool mostrarConvite = tipo != TipoSantaLuzEvento.Nenhum && !provaSantaLuz.JaPago(tipo) &&
                PodeEventoSantaLuz && Regras.Em(tipo, 0).Perto(LocalSantaLuz(p), 18f, 1.7f);
            cenografiaSantaLuz.AtualizarFarol(tipo, 0, mostrarConvite);
        }

        private bool UsarEventoSantaLuz()
        {
            if (cenografiaSantaLuz == null || !PodeEventoSantaLuz) return false;
            Regras.Ponto p = LocalSantaLuz(LocalDaProvaSantaLuz);
            bool aPe = APeSantaLuz, dirige = DirigeSantaLuz;
            float velocidade = car?.SignedSpeed ?? 0f;
            if (EventoSantaLuzAtivo)
            {
                if (provaSantaLuz.Pagamento) return false;
                var result = provaSantaLuz.UsarFeira(p, aPe);
                if (result != Regras.Resultado.Nada)
                {
                    AvisarResultadoSantaLuz(result);
                    return true;
                }
                if (!Regras.AptoParaIniciar(provaSantaLuz.Tipo, p, aPe, dirige, velocidade)) return false;
                AvisarResultadoSantaLuz(provaSantaLuz.Cancelar());
                return true;
            }
            TipoSantaLuzEvento qual = Regras.Agenda(InteriorHour, worldWeather.Rain, agendaSantaLuz);
            if (provaSantaLuz.Iniciar(qual, p, aPe, dirige, velocidade) != Regras.Resultado.Iniciou)
                return false;
            carroDaVoltaSantaLuz = qual == TipoSantaLuzEvento.Volta ? car : null;
            effects?.Play(Cue.Lock, .36f);
            ShowWorldNotice(qual switch
            {
                TipoSantaLuzEvento.Feira => L("Collect the orders from three stalls and bring them back.", "Recolha as encomendas em três bancas e traga de volta."),
                TipoSantaLuzEvento.Volta => L("Go! Drive through the gates in order.", "Valendo! Atravesse os portões na ordem."),
                _ => L("Stop in each circle to light its lantern.", "Pare em cada círculo para acender a lanterna.")
            });
            return true;
        }

        private void AvisarResultadoSantaLuz(Regras.Resultado resultado)
        {
            switch (resultado)
            {
                case Regras.Resultado.Marco:
                    effects?.Play(Cue.Lock, .38f);
                    if (provaSantaLuz.Tipo == TipoSantaLuzEvento.Vigilia)
                        ShowWorldNotice(L("Lantern lit", "Lanterna acesa"));
                    break;
                case Regras.Resultado.Terminou:
                    carroDaVoltaSantaLuz = null;
                    effects?.Play(Cue.Reward, .52f);
                    break;
                case Regras.Resultado.Perdeu:
                    carroDaVoltaSantaLuz = null;
                    ShowWorldNotice(L("Time's up. You can try again at the start.", "Tempo esgotado. Você pode tentar de novo na largada."));
                    break;
                case Regras.Resultado.Resetou:
                    carroDaVoltaSantaLuz = null;
                    ShowWorldNotice(L("Street activity ended.", "Atividade de rua encerrada."));
                    break;
            }
        }

        private bool GuardarProvaSantaLuz(int valor)
        {
            string nome = NomeEventoSantaLuz(provaSantaLuz.Tipo);
            return TryRewardWorldActivity(valor, L($"{nome} complete · +{Money(valor)}", $"{nome} concluída · +{Money(valor)}"));
        }

        private string DicaEventoSantaLuz(string usar)
        {
            if (cenografiaSantaLuz == null || !PodeEventoSantaLuz) return "";
            var p = LocalSantaLuz(LocalDaProvaSantaLuz);
            if (EventoSantaLuzAtivo && provaSantaLuz.Pagamento) return "";
            TipoSantaLuzEvento tipo = EventoSantaLuzAtivo ? provaSantaLuz.Tipo : agendaSantaLuz;
            if (tipo == TipoSantaLuzEvento.Nenhum) return "";
            if (EventoSantaLuzAtivo && tipo == TipoSantaLuzEvento.Feira && APeSantaLuz &&
                Regras.Em(tipo, provaSantaLuz.Etapa).Perto(p, Regras.RaioDoAlvo(tipo), .65f))
                return textoConducao.Acao(usar, provaSantaLuz.Etapa == Regras.Total(tipo)
                    ? L("Deliver the orders", "Entregar encomendas") : L("Collect stall order", "Recolher encomenda"));
            if (!Regras.Em(tipo, 0).Perto(p, Regras.RaioDeUso(tipo), .8f)) return "";
            if (!EventoSantaLuzAtivo && provaSantaLuz.JaPago(tipo))
                return L("Done for today", "Já concluído hoje");
            if (!Regras.AptoParaIniciar(tipo, p, APeSantaLuz, DirigeSantaLuz, car?.SignedSpeed ?? 0f))
                return !EventoSantaLuzAtivo && tipo == TipoSantaLuzEvento.Volta
                    ? L("Stop in the start box in a car", "Pare um carro na caixa de largada") : "";
            return textoConducao.Acao(usar, EventoSantaLuzAtivo ? L("End the activity", "Encerrar atividade")
                : NomeEventoSantaLuz(tipo));
        }

        private string StatusEventoSantaLuz()
        {
            if (!EventoSantaLuzAtivo) return "";
            var tipo = provaSantaLuz.Tipo;
            int etapa = provaSantaLuz.Etapa;
            if (ultimoTipoSantaLuz == tipo && ultimaEtapaSantaLuz == etapa &&
                ultimoIdiomaSantaLuz == Portuguese)
                return textoSantaLuz;
            ultimoTipoSantaLuz = tipo;
            ultimaEtapaSantaLuz = etapa;
            ultimoIdiomaSantaLuz = Portuguese;
            int total = Regras.Total(tipo);
            textoSantaLuz = provaSantaLuz.Pagamento ? L("Saving the reward…", "Gravando a recompensa…") : tipo switch
            {
                TipoSantaLuzEvento.Feira => etapa == total
                    ? L("Market · Bring the orders back", "Feira · Leve as encomendas de volta")
                    : L($"Market · Stall {etapa}/{total - 1}", $"Feira · Banca {etapa}/{total - 1}"),
                TipoSantaLuzEvento.Volta => L($"Time trial · Gate {etapa}/{total}", $"Volta · Portão {etapa}/{total}"),
                _ => L($"Lanterns · Hold position at {etapa}/{total}", $"Vigília · Pare na lanterna {etapa}/{total}")
            };
            return textoSantaLuz;
        }

        private void ResetarEventosSantaLuz()
        {
            provaSantaLuz.Cancelar();
            agendaSantaLuz = TipoSantaLuzEvento.Nenhum;
            carroDaVoltaSantaLuz = null;
            relerAgendaSantaLuz = 0f;
            cenografiaSantaLuz?.PublicarDesvio(TipoSantaLuzEvento.Nenhum);
            if (livingWorld != null) livingWorld.FeiraDaOrlaAtiva = null;
            cenografiaSantaLuz?.AtualizarCenario(TipoSantaLuzEvento.Nenhum, default, 0);
            cenografiaSantaLuz?.AtualizarFarol(TipoSantaLuzEvento.Nenhum, 0, false);
        }
    }
}
