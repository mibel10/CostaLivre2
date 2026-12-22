using UnityEngine;
using static CostaLivre.CostaText;
using static CostaLivre.CostaLinha02;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaLinha02 linha02 = new();
        private readonly float[] melhoresDaLinha = new float[CostaSlots.Quantidade * 4];
        private CostaMarcaLinha02 marcaLinha02;
        private int chaveObjetivo02 = -1;
        private string textoObjetivo02;

        private Contexto ContextoLinha02()
        {
            if (!worldReady || !enteredRun || !IsSinglePlayer || secondPlayer != null || trocandoSlot ||
                inMenu && !pauseMenu || player == null || cityMap == null)
                return default;
            bool ocupado = deathScreen.BlocksGameplay || car?.Wrecked == true || pursuit || wantedLevel > 0 || encounter.Active ||
                state is RunState.Caught or RunState.Delivered || harborJob || jobs.InProgress || CurrentBag.Count != 0 ||
                FreteAtivo || chamado.Ativo || sideJobs?.Active == true || UsandoPlanoSolo || EstouNaLancha || Mergulhando ||
                AlvoInvestigacao.HasValue || DestinoBanco.HasValue || ObjetivoDoNaufragio.HasValue ||
                CheckpointDaProva.HasValue || CheckpointDaTemporada.HasValue || soloParkourCity >= 0 ||
                football != null || minigames.Active != CostaMinigames.Mode.None;
            bool campanha = AberturaAtiva || FalhaDaCampanhaAtiva || suspendedCampaign != null ||
                CampaignShowcaseActive || cinematics?.Active == true || PrioridadeDaCampanha02();
            bool pausa = inMenu || pausedForFocus || aplicativoSuspenso || !Application.isFocused ||
                photoActive || overlay != FieldOverlay.None || Time.timeScale <= 0f;
            return new Contexto(true, ocupado, campanha, cityMap.Waypoint.HasValue, pausa, CostaSlots.Atual,
                campaignRunner?.NoEmExecucao, campaignRunner?.ExecucaoSolo, campaignRunner?.EtapaEmExecucao ?? -1);
        }

        private bool PrioridadeDaCampanha02()
        {
            if (campaignRunner == null) return false;
            Vector3 pe = player.transform.position;
            bool perto = campaignRunner.ContatoAtivoPerto(pe);
            bool bloqueio = campaignRunner.BloqueiaAtividadeLocal(pe);
            CostaCampaign.Stage inicio = null;
            if (bloqueio && campaignRunner.NoEmExecucao == CostaMareDeVirada.Primeiro &&
                campaignRunner.EtapaEmExecucao == 0 && CampanhaAtual?.Current(CampaignProgress) is { } no &&
                no.id == campaignRunner.NoEmExecucao && no.stages?.Length > 0)
                inicio = no.stages[0];
            bool primeiroFrete = inicio?.type == CostaCampaign.StageType.CampaignActivity &&
                inicio.transfer == CostaMareDeVirada.Frete;
            return Contexto.PriorizarCampanha(perto,bloqueio,OferecerFrete,primeiroFrete,inicio?.timeLimit ?? 0f);
        }

        private bool ProcurarCarro02 => linha02.Assinado && linha02.Atual == Turno.Giro &&
            linha02.Etapa == 0 && (car == null || car.IsBike);

        private Vector3? DestinoLinha02
        {
            get
            {
                // Revalidar inclusive no OnGUI: o jogador pode ter trocado de etapa ou
                // marcado outro destino depois do tick da sede no mesmo quadro.
                if (!linha02.Ativa || !linha02.Compativel(ContextoLinha02())) return null;
                if (ProcurarCarro02)
                {
                    Vector3? perto = null;
                    float melhor = float.PositiveInfinity;
                    Vector3 pe = player.transform.position;
                    foreach (var v in cars)
                    {
                        if (v == null || v.Wrecked || v.IsBike || !v.Root.gameObject.activeInHierarchy || v.Speed >= 3f) continue;
                        Vector3 pos = v.Root.position;
                        float d = (pe - pos).sqrMagnitude;
                        if (d >= melhor) continue;
                        melhor = d;
                        perto = pos;
                    }
                    if (perto.HasValue) return perto;
                }
                var p = linha02.Destino;
                return new Vector3(p.X,.04f,p.Z);
            }
        }

        private bool EnquadrandoLinha02(Vector3 pe)
        {
            if (!linha02.Assinado || linha02.Atual != Turno.Postais || car != null ||
                linha02.Destino.Distancia2(pe.x,pe.z) > 1.65f * 1.65f) return false;
            var postal = Album[linha02.Etapa];
            Vector3 centro = new(postal.Assunto.X,postal.Altura,postal.Assunto.Z);
            Vector3 tela = followCamera.WorldToViewportPoint(centro);
            if (!Postal.EmQuadro(tela.x,tela.y,tela.z,true)) return false;
            Vector3 origem = followCamera.transform.position;
            Vector3 raio = centro - origem;
            float alcance = raio.magnitude;
            if (alcance < .20f) return false;
            int n = Physics.RaycastNonAlloc(origem, raio / alcance, cameraHits, alcance - .12f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (n == cameraHits.Length) return false;
            for (int i = 0; i < n; i++)
                if (cameraHits[i].collider != player && !cameraHits[i].transform.IsChildOf(player.transform))
                    return false;
            return true;
        }

        private void AtualizarLinha02()
        {
            var c = ContextoLinha02();
            Turno turno = linha02.Atual;
            Amostra a = default;
            if (c.Livre && !c.Pausa)
            {
                Vector3 p = car != null ? car.Root.position : player.transform.position;
                Meio meio = car != null ? car.IsBike ? Meio.Moto : Meio.Carro :
                    !grounded || ParkourActive || Sliding || rollClock > 0f || vehicleMotion.Active ||
                    CurrentSeat >= 0 || CurrentLift >= 0 ? Meio.Manobra : Meio.APe;
                a = new Amostra(new(p.x,p.z), p.y, Time.deltaTime, meio, car == null ? -1 : System.Array.IndexOf(cars, car),
                    car?.SignedSpeed ?? 0f, Mathf.Clamp01(cityNight), worldWeather.Rain, EnquadrandoLinha02(p));
            }
            var resultado = linha02.Avancar(c,a);
            if (linha02.Ativa && !c.Pausa)
            {
                marcaLinha02.Mostrar(linha02, ProcurarCarro02, playerModel, a.Transporte == Meio.APe);
            }
            else marcaLinha02?.Ocultar();

            if (resultado == Resultado.Nada) return;
            chaveObjetivo02 = -1;
            if (resultado == Resultado.Interrompido)
            {
                // Nada de avisos antigos sobre uma cutscene, nova missão ou partida em rede.
                if (c.Solo && c.Gps && !c.Ocupado && !c.Campanha)
                    ShowWorldNotice(L("Route 02 ended · custom GPS", "Linha 02 encerrada · GPS manual"));
                return;
            }
            if (resultado == Resultado.Fim)
            {
                int i = CostaSlots.Atual * 4 + (int)turno;
                bool recorde = melhoresDaLinha[i] <= 0 || linha02.Duracao < melhoresDaLinha[i];
                if (recorde) melhoresDaLinha[i] = linha02.Duracao;
                stamina = MaxStamina;
                effects.Play(Cue.Reward,.50f);
                ShowWorldNotice(NomeTurno02(turno) + $" · {linha02.Duracao:0.0}s" +
                    (recorde ? L(" · Best!", " · Recorde!") : "") + L(" · Stamina restored", " · Fôlego cheio"));
                return;
            }
            if (resultado is Resultado.Assinou or Resultado.Etapa)
            {
                effects.Play(Cue.Discovery,.32f);
                if (resultado == Resultado.Assinou)
                    ShowWorldNotice(turno switch
                    {
                        Turno.Gelo => L("Stand by the cold store counter. Walk only once loaded.",
                            "Pare no balcão da câmara fria. Com gelo, só a pé."),
                        Turno.Postais => L("On the mark, frame the sign for 1.2 s.", "Na marca, enquadre a placa por 1,2 s."),
                        _ => L("Drive through five arrows in order. Slow down in rain.",
                            "Passe pelas cinco setas em ordem. Reduza na chuva.")
                    });
                else if (turno == Turno.Gelo)
                    ShowWorldNotice(linha02.Etapa == 1 ? L("Ice collected · Find shade", "Gelo retirado · Procure sombra") :
                        L("Cooler topped up · To the stalls!", "Gelo reposto · Siga aos quiosques!"));
                else if (turno == Turno.Postais)
                    ShowWorldNotice(L("View framed", "Enquadramento certo") + $" · {linha02.Etapa}/3");
                return;
            }
            ShowWorldNotice(resultado switch
            {
                Resultado.Derreteu => L("Ice lost · Return on foot for another batch", "Gelo perdido · Volte a pé ao balcão"),
                Resultado.Repetir => L("Restart at the first arrow · Stay in one car", "Volte à largada · Use o mesmo carro"),
                Resultado.Contramao => L("Wrong way · Follow the arrow", "Sentido contrário · Siga a seta"),
                _ => L("Too fast · Cross the arrow more slowly", "Muito rápido · Cruze a seta mais devagar")
            });
        }

        private static string NomeTurno02(Turno turno) => turno switch
        {
            Turno.Gelo => L("Ice run", "Gelo na feira"),
            Turno.Postais => L("Postcards", "Postais"),
            _ => L("Coastal loop", "Volta da 02")
        };

        private string ObjetivoLinha02()
        {
            int restante = linha02.ComGelo ? linha02.Gelo : linha02.Atual == Turno.Giro ? linha02.Segundos : 0;
            int limite = Limite(worldWeather.Rain);
            int chave = (int)linha02.Atual | linha02.Etapa << 2 | restante << 5 |
                (linha02.Assinado ? 1 << 14 : 0) | (ProcurarCarro02 ? 1 << 15 : 0) |
                (Portuguese ? 1 << 16 : 0) | (limite << 17) | ((int)(linha02.Espera * 5f) << 23);
            if (chave == chaveObjetivo02) return textoObjetivo02;
            chaveObjetivo02 = chave;
            string texto;
            if (!linha02.Assinado)
                texto = L("Stand at the clubhouse board", "Pare no mural dentro da sede");
            else if (linha02.Atual == Turno.Gelo)
                texto = linha02.Etapa switch
                {
                    0 => L("Stop at the cold store counter", "Pare no balcão da câmara fria"),
                    1 => L($"Ice {restante}% · Stop under shelter 02", $"Gelo {restante}% · Pare no abrigo 02"),
                    _ => L($"Ice {restante}% · Stop by the stalls", $"Gelo {restante}% · Pare nos quiosques")
                };
            else if (linha02.Atual == Turno.Postais)
            {
                string alvo = linha02.Etapa switch
                {
                    0 => L("club sign", "placa da sede"),
                    1 => L("cold store sign", "placa da câmara"),
                    _ => L("port arch", "pórtico do porto")
                };
                texto = $"{linha02.Etapa + 1}/3 · " + L("Frame ", "Enquadre: ") + alvo;
            }
            else if (ProcurarCarro02) texto = L("Route 02 · Get in a car", "Linha 02 · Entre num carro");
            else texto = $"{linha02.Etapa + 1}/5 · {limite} km/h · " +
                    (linha02.Etapa == 0 ? L("Start →", "Largada →") : $"{restante}s");
            return textoObjetivo02 = linha02.Espera > 0 ? texto + $" · {(int)(linha02.Espera*5f)*20}%" : texto;
        }

        private void DesenharLinha02()
        {
            var c = ContextoLinha02();
            if (linha02.Ativa)
            {
                GUI.Label(new Rect(22,157,566,24), L("Route 02 · ", "Linha 02 · ") + NomeTurno02(linha02.Atual));
                GUI.Label(new Rect(22,186,566,24), ObjetivoLinha02());
                if (CostaUi.Button(new Rect(22,222,272,42), L("Continue", "Continuar"), serviceButton))
                    CloseOverlay();
                else if (CostaUi.Button(new Rect(310,222,276,42), L("End route", "Encerrar percurso"), serviceButton))
                {
                    linha02.Cancelar();
                    marcaLinha02?.Ocultar();
                    CloseOverlay();
                }
                return;
            }

            string detalhe = !c.Solo ? L("Unavailable right now", "Indisponível agora") :
                c.Gps ? L("Clear your GPS to start", "Limpe o GPS para começar") :
                c.Ocupado ? L("Finish the current activity", "Termine a atividade atual") :
                c.Campanha ? L("Finish the current campaign step", "Conclua a etapa atual da campanha") :
                L("Choose a shift, then go to the board", "Escolha um turno e vá ao mural");
            GUI.Label(new Rect(22,157,570,24), L("Route 02 · ", "Linha 02 · ") + detalhe);
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && c.Livre;
            for (int i = 0; i < 3; i++)
            {
                var turno = (Turno)(i+1);
                float x = 22 + 190*i;
                float melhor = melhoresDaLinha[CostaSlots.Atual*4 + i + 1];
                if (CostaUi.Button(new Rect(x,187,184,43), NomeTurno02(turno), serviceButton) && linha02.Iniciar(turno,c))
                {
                    marcaLinha02 ??= new CostaMarcaLinha02(harbor,transform);
                    chaveObjetivo02 = -1;
                    CloseOverlay();
                    break;
                }
                string como = turno == Turno.Gelo ? L("On foot · ice melts", "A pé · gelo derrete") :
                    turno == Turno.Postais ? L("Frame the signs", "Enquadre as placas") :
                    L("Drive · 5 arrows", "Carro · 5 setas");
                GUI.Label(new Rect(x,233,185,23),como);
                if (melhor > 0)
                    GUI.Label(new Rect(x,256,185,22), L("Best: ", "Recorde: ") + $"{melhor:0.0}s");
            }
            GUI.enabled = habilitado;
        }
    }
}
