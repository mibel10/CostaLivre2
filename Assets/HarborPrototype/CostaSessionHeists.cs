using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaHeistPlan;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private string autoridadeDosGolpes;
        private bool assaltosRecuperados;
        private float proximoCreditoDoGolpe;
        private readonly List<KeyValuePair<int, CostaHeistRun>> golpesParaObservar = new();
        private readonly Dictionary<string, CostaHeistRun> ultimoGolpePorMembro = new();
        private readonly Dictionary<string, string> falhasDeGolpe = new();
        internal bool MigracaoDeGolpeInterrompida { get; private set; }

        internal void ComandarGolpe(Acao acao, int valor = 0)
        {
            var run = GolpeAtual?.plano;
            if (run == null || !Online) return;
            if (acao == Acao.Objetivo && run.fase == Fase.Fuga && !run.TrechoDeFuga) acao = Acao.Extrair;
            Send(new Frame { type = "golpe_acao", name = run.id, heistAuthority = run.autoridade,
                transaction = run.revisao, index = (int)acao, amount = valor });
        }

        private Peer EncontrarMembroDoGolpe(string chave)
        {
            foreach (var p in peers)
                if (p.Ready && p.ResumeKey == chave && p.Wire != null && !p.Wire.Closed)
                    return p;
            return null;
        }

        private bool EhMotoristaEmFuga(Peer peer)
        {
            if (peer == null || string.IsNullOrEmpty(peer.ResumeKey))
                return false;

            foreach (var run in golpes.Values)
            {
                if (run.fase != Fase.Fuga)
                    continue;

                int idx = run.Indice(peer.ResumeKey);
                if (idx >= 0 && run.membros[idx].papel == Papel.Motorista)
                    return true;
            }

            return false;
        }

        private bool EquipeIntactaNaExtracao(CostaHeistRun run)
        {
            if (run.fase != Fase.PagamentoPendente)
                return false;
            foreach (var membro in run.membros)
                if (EncontrarMembroDoGolpe(membro.chave)?.Pose is not { health: > 0 })
                    return false;
            return true;
        }

        private bool TemGolpeAtivo(string chave, bool emCampo = false)
        {
            foreach (var run in golpes.Values)
                if ((!emCampo || run.EmJogo) && run.Indice(chave) >= 0) return true;
            return false;
        }

        // Pode ser chamado pela autoridade de campanha/colisão antes de restaurar HP/pose.
        private void FalharGolpesDoMembro(Peer peer, string motivo)
        {
            if (peer?.ResumeKey == null) return;
            foreach (var run in golpes.Values)
                if (run.Indice(peer.ResumeKey) >= 0 && run.EmJogo) falhasDeGolpe[run.id] = motivo;
        }

        // Integrações externas usam identidade estável, nunca a classe Peer privada.
        internal void NotificarFalhaDeAssalto(string chave, string motivo)
        {
            if (!Hosting || string.IsNullOrEmpty(chave)) return;
            foreach (var run in golpes.Values)
                if (run.Indice(chave) >= 0 && run.EmJogo) falhasDeGolpe[run.id] = motivo;
        }

        private void CriarPlanoDeGolpe(Peer lider, int id, float now)
        {
            RecuperarAssaltosDaAutoridade();
            if (!assaltosRecuperados || lider?.Pose == null || !lider.Ready || !lider.AtividadesDaSala || lider.Pose.police || lider.Pose.squad <= 0 ||
                !AlvoValido(id) || golpes.ContainsKey(lider.Pose.squad) || TemGolpeAtivo(lider.ResumeKey) ||
                lider.Account == null || now < lider.HeldUntil || lider.Pose.health <= 0 || lider.Football != null || CrewIndex(lider) >= 0) return;
            var membros = new List<Peer>(4) { lider };
            foreach (var peer in peers)
                if (peer != lider && peer.Ready && peer.AtividadesDaSala && peer.Pose.squad == lider.Pose.squad &&
                    !peer.Pose.police && peer.Account != null && !string.IsNullOrEmpty(peer.ResumeKey) &&
                    peer.Football == null && peer.Pose.health > 0 && now >= peer.HeldUntil && !TemGolpeAtivo(peer.ResumeKey) && CrewIndex(peer) < 0)
                    membros.Add(peer);
            if (membros.Count is < 2 or > 4) { SetNotice(lider, GolpeEquipeInsuficiente); return; }
            var chaves = membros.ConvertAll(p => p.ResumeKey).ToArray();
            var nomes = membros.ConvertAll(p => p.Pose.name).ToArray();
            var plano = CostaHeistRun.Criar(autoridadeDosGolpes, false, id, chaves, nomes);
            if (plano == null || !ledger.SalvarAssalto(plano)) { SetNotice(lider, 41); return; }
            golpes.Add(lider.Pose.squad, plano);
            foreach (var chave in chaves) ultimoGolpePorMembro.Remove(chave);
        }

        private void RecuperarAssaltosDaAutoridade()
        {
            if (assaltosRecuperados || ledger == null) return;
            autoridadeDosGolpes ??= Guid.NewGuid().ToString("N");
            // Não reconstituir uma execução a partir do GolpeVista recebido por um cliente.
            // O livro do host antigo é a única origem durável. Nova época encerra os ativos antigos.
            bool pendente = false;
            foreach (var antigo in ledger.Assaltos())
            {
                if (antigo.solo) continue;
                if (antigo.autoridade == autoridadeDosGolpes) continue;
                if (antigo.fase == Fase.Concluido)
                {
                    foreach (var membro in antigo.membros) ultimoGolpePorMembro[membro.chave] = antigo;
                    continue;
                }
                var run = antigo;
                if (!run.Encerrado && run.fase != Fase.PagamentoPendente)
                {
                    run = run.Copiar();
                    run.Encerrar(Fase.Interrompido, "Anfitrião reiniciado sem handoff confirmado; operação interrompida");
                    if (!ledger.SalvarAssalto(run, antigo.revisao)) { pendente = true; continue; }
                }
                if (!ledger.ResolverAssalto(run.id)) { pendente = true; continue; }
                falhasDeGolpe.Remove(run.id);
                foreach (var membro in run.membros) ultimoGolpePorMembro[membro.chave] = ledger.Assalto(run.id);
            }
            assaltosRecuperados = !pendente;
        }

        // Usa exatamente os alvos do RoomWork; abordagem e fuga mudam objetivos reais.
        internal static Vector3 PontoDoPlano(CostaHeistRun run, int objetivo)
        {
            var rota = RotasDeGolpe[run.alvo];
            if (run.TrechoDeFuga)
                return run.alvo == 2 ? new Vector3(-48f, 0f, 721f) : new Vector3(34f, 0f, 265f);
            if (run.fase == Fase.Fuga)
                return run.rota == 0 ? rota.Ponto(2, 0) : run.alvo switch
                {
                    0 => CostaCity.Vendors[0], 1 => CostaCity.Vendors[1],
                    2 => new Vector3(-30, 0, 495), _ => new Vector3(-30, 0, 322)
                };
            if (run.fase == Fase.Preparacao)
                return objetivo == 0 ? rota.Ponto(0, 0) : rota.Ponto(0, 1);
            if (objetivo == 2) return rota.Ponto(0, 1);
            // A rota furtiva usa controle lateral; a forçada exige entrada principal + carga.
            return run.abordagem == Abordagem.Furtiva
                ? rota.Ponto(1, objetivo) : objetivo == 0 ? rota.Ponto(0, 0) : rota.Ponto(1, 0);
        }

        internal static int ProximoObjetivo(CostaHeistRun run, int membro)
        {
            if (run == null || membro < 0 || membro >= run.membros.Length) return -1;
            if (run.TrechoDeFuga) return run.ConduzTrecho(membro) ? 0 : -1;
            if (run.fase == Fase.Fuga) return run.membros[membro].extraido ? -1 : 0;
            if (run.fase is not (Fase.Preparacao or Fase.Execucao)) return -1;
            for (int i = 0; i < Objetivos(run); i++)
                if ((run.objetivos & (1 << i)) == 0 && (run.solo || run.membros[membro].papel == PapelDoObjetivo(run, i))) return i;
            return -1;
        }

        internal static bool ValidarAcaoNoMundo(CostaHeistRun run, int membro, Acao acao, int objetivo,
            Vector3 pos, bool apto, bool dirigindo, int veiculo, float velocidade, int procurado, bool agachado)
        {
            if (!apto || run == null || membro < 0 || membro >= run.membros.Length) return false;
            if (acao is not (Acao.Objetivo or Acao.Extrair)) return true;
            if (run.TrechoDeFuga)
                return acao == Acao.Objetivo && objetivo == 0 && run.ConduzTrecho(membro) &&
                    NaMarca(pos, PontoDoPlano(run, 0), 5f) && (run.transporte == 0 ? veiculo < 0 : dirigindo && veiculo == run.veiculo);
            if (acao == Acao.Extrair)
                return run.fase == Fase.Fuga && NaMarca(pos, PontoDoPlano(run, 0), 4.5f) && procurado == 0 &&
                    (run.transporte == 0 ? veiculo < 0 : veiculo == run.veiculo && Mathf.Abs(velocidade) < .8f);
            if (run.fase is not (Fase.Preparacao or Fase.Execucao) || objetivo != ProximoObjetivo(run, membro) ||
                !NaMarca(pos, PontoDoPlano(run, objetivo), 3.6f)) return false;
            if (run.fase == Fase.Preparacao && objetivo == 1 && run.transporte == 1)
                return dirigindo && veiculo >= 0 && Mathf.Abs(velocidade) < .8f;
            return veiculo < 0 && (run.fase != Fase.Execucao || run.abordagem != Abordagem.Furtiva || agachado && procurado == 0);
        }

        private static bool AptoAoGolpe(Peer peer, float now) =>
            peer != null && CanCarryCargo(peer, now) && peer.Football == null &&
            peer.Pose.seat < 0 && peer.Pose.lift < 0 && now >= peer.DoorUntil &&
            !peer.Pose.sliding && peer.Pose.rollPose < 0 && !peer.Pose.ejetado;

        private bool PodePermanecerNaExtracao(CostaHeistRun run, int indice, Peer peer, float now)
        {
            if (!AptoAoGolpe(peer, now)) return false;
            var pose = peer.Pose;
            Vehicle carro = pose.vehicle >= 0 && hostCars != null && pose.vehicle < hostCars.Length
                ? hostCars[pose.vehicle] : null;
            if (pose.vehicle >= 0 && (carro == null || carro.wrecked)) return false;
            return ValidarAcaoNoMundo(run, indice, Acao.Extrair, 0, pose.pos, true, false,
                pose.vehicle, carro?.speed ?? 0f, pose.wantedLevel, pose.crouched);
        }

        private int MarcasForaDaExtracao(CostaHeistRun run, float now)
        {
            if (run.pausa || run.fase != Fase.Fuga || run.TrechoDeFuga) return 0;
            int mascara = 0;
            for (int i = 0; i < run.membros.Length; i++)
                if (run.membros[i].extraido && !PodePermanecerNaExtracao(run, i,
                    EncontrarMembroDoGolpe(run.membros[i].chave), now))
                    mascara |= 1 << i;
            return mascara;
        }

        private void ReceberAcaoDeGolpe(Peer peer, Frame msg, float now)
        {
            if (peer?.Pose == null || msg.index < 0 || msg.index > (int)Acao.PularCena ||
                !golpes.TryGetValue(peer.Pose.squad, out var atual) || atual.id != msg.name ||
                atual.autoridade != msg.heistAuthority || atual.revisao != msg.transaction) return;
            int membro = atual.Indice(peer.ResumeKey);
            var acao = (Acao)msg.index;
            if (acao == Acao.PularCena)
            {
                // Um voto por identidade do grupo original. Não altera a revisão do pagamento.
                if (membro >= 0 && peer.Pose.playing && peer.Ready && peer.Pose.health > 0 && !peer.Pose.police)
                    atual.VotarCena(peer.ResumeKey, AgoraDoGolpe);
                return;
            }
            int objetivo = ProximoObjetivo(atual, membro);
            int veiculo = peer.Pose.vehicle;
            bool valido = veiculo >= 0 && hostCars != null && sceneVehicles != null &&
                veiculo < hostCars.Length && veiculo < sceneVehicles.Length && hostCars[veiculo] != null && sceneVehicles[veiculo] != null;
            float velocidade = valido ? hostCars[veiculo].speed : 0;
            bool dirigindo = valido && hostCars[veiculo].driver == peer.Pose.id && !hostCars[veiculo].wrecked;
            if (acao == Acao.Objetivo && atual.fase == Fase.Preparacao && objetivo == 1 && atual.transporte == 1 &&
                (!valido || sceneVehicles[veiculo].SeatCount < atual.membros.Length)) return;
            bool apto = AptoAoGolpe(peer, now);
            if (!ValidarAcaoNoMundo(atual, membro, acao, objetivo, peer.Pose.pos, apto, dirigindo, veiculo,
                velocidade, peer.Pose.wantedLevel, peer.Pose.crouched)) return;
            if (acao == Acao.Extrair && (!PodePermanecerNaExtracao(atual, membro, peer, now) ||
                MarcasForaDaExtracao(atual, now) != 0)) return;
            var proximo = atual.Copiar();
            int valor = acao == Acao.Objetivo ? objetivo : msg.amount;
            if (!proximo.Agir(peer.ResumeKey, msg.transaction, acao, valor, AgoraDoGolpe, dirigindo ? veiculo : -1) ||
                !ledger.SalvarAssalto(proximo, atual.revisao, EquipeIntactaNaExtracao(proximo))) { SetNotice(peer, 37); return; }
            golpes[peer.Pose.squad] = proximo;
            if (atual.fase != proximo.fase && proximo.fase == Fase.Execucao && proximo.abordagem == Abordagem.Forcada)
                foreach (var participante in proximo.membros)
                {
                    var presente = EncontrarMembroDoGolpe(participante.chave);
                    if (presente != null) RaiseHeat(presente, now, false);
                }
            if (proximo.fase == Fase.Fuga && !proximo.PodeDesviar &&
                (atual.fase != proximo.fase || acao == Acao.Rota && atual.PodeDesviar))
            {
                int nivelFuga = CostaHeistCoopRegras.NivelDeFuga(proximo.membros.Length, proximo.abordagem == Abordagem.Forcada);
                if (proximo.alvo == 3 && proximo.rota == 1) nivelFuga = Mathf.Min(5, nivelFuga + 1);
                foreach (var membroFuga in proximo.membros)
                {
                    Peer membroPeer = EncontrarMembroDoGolpe(membroFuga.chave);
                    if (membroPeer?.Pose != null && membroPeer.Pose.playing && !membroPeer.Pose.police)
                    {
                        membroPeer.Pose.wantedLevel = Mathf.Max(membroPeer.Pose.wantedLevel, nivelFuga);
                        membroPeer.Rastro.Registrar(
                            membroPeer.Pose.pos,
                            membroPeer.Pose.wantedLevel,
                            now,
                            PerfilProcurado.Para(membroPeer.Pose.wantedLevel).Resposta);
                    }
                }
            }
        }

        internal static long AgoraDoGolpe => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private void AtualizarPlanosDeGolpe(float now)
        {
            RecuperarAssaltosDaAutoridade();
            golpesEncerrados.Clear();
            // Snapshot da coleção: SalvarAssalto só publica depois de gravar.
            golpesParaObservar.Clear();
            golpesParaObservar.AddRange(golpes);
            long agora = AgoraDoGolpe;
            foreach (var entrada in golpesParaObservar)
            {
                var atual = entrada.Value;
                bool presentes = true, falha = falhasDeGolpe.ContainsKey(atual.id);
                foreach (var membro in atual.membros)
                {
                    var peer = EncontrarMembroDoGolpe(membro.chave);
                    if (peer == null) { presentes = false; continue; }
                    if (peer.Pose.squad != entrada.Key || peer.Pose.police) falha = true;
                    if (!peer.Pose.playing || peer.Football != null) presentes = false;
                    if (peer.Pose.health <= 0 || now < peer.HeldUntil) falha = true;
                    if (atual.fase == Fase.Execucao && atual.abordagem == Abordagem.Furtiva && peer.Pose.wantedLevel > 0) falha = true;
                }
                if (atual.veiculo >= 0 && atual.transporte == 1 &&
                    (hostCars == null || atual.veiculo >= hostCars.Length || hostCars[atual.veiculo] == null || hostCars[atual.veiculo].wrecked)) falha = true;
                var proximo = atual.PrepararObservacao(agora, presentes, falha);
                if (proximo == null && presentes && !falha)
                {
                    int vencidas = MarcasForaDaExtracao(atual, now);
                    if (vencidas != 0)
                    {
                        var revisado = atual.Copiar();
                        if (revisado.RemoverMarcasDeExtracao(vencidas)) proximo = revisado;
                    }
                }
                if (proximo != null)
                {
                    if (!ledger.SalvarAssalto(proximo, atual.revisao)) continue;
                    golpes[entrada.Key] = atual = proximo;
                }
                if (atual.fase != Fase.PagamentoPendente && !atual.Encerrado) continue;
                if (!ledger.ResolverAssalto(atual.id)) continue;
                var final = ledger.Assalto(atual.id);
                foreach (var membro in final.membros) ultimoGolpePorMembro[membro.chave] = final;
                falhasDeGolpe.Remove(atual.id);
                NotificarGolpe(final, final.fase == Fase.Concluido ? GolpePago : GolpeEncerrado);
                golpesEncerrados.Add(entrada.Key);
            }
            golpesParaObservar.Clear();
            foreach (int squad in golpesEncerrados) golpes.Remove(squad);
            if (now >= proximoCreditoDoGolpe)
            {
                proximoCreditoDoGolpe = now + 2f;
                ledger.PagarRecebiveis();
            }
        }

        private GolpeVista CriarVistaDoPlano(Peer peer, float now)
        {
            CostaHeistRun run = null;
            foreach (var candidato in golpes.Values) if (candidato.Indice(peer.ResumeKey) >= 0) { run = candidato; break; }
            if (run == null) ultimoGolpePorMembro.TryGetValue(peer.ResumeKey, out run);
            if (run == null || peer.Account == null) return null;
            // O retrato pertence apenas a esta conexão. O plano com as
            // chaves do livro nunca é atribuído a um campo do envelope.
            var vista = peer.Snapshot.golpe ?? new GolpeVista();
            PreencherVistaDoPlano(vista, run, peer.ResumeKey, ledger?.Recebivel(peer.ResumeKey) ?? 0, peer.Account.heists);
            if (vista.membro < 0) return null;
            vista.plano = run.ParaParticipantes();
            return vista;
        }

        internal static GolpeVista VistaDoPlano(CostaHeistRun run, string chave, int recebivel, CostaHeistConsequences.Estado estado)
        {
            if (run == null) return null;
            var vista = new GolpeVista();
            PreencherVistaDoPlano(vista, run, chave, recebivel, estado);
            vista.plano = run;
            return vista;
        }

        private static void PreencherVistaDoPlano(GolpeVista vista, CostaHeistRun run, string chave,
            int recebivel, CostaHeistConsequences.Estado estado)
        {
            int membro = run.Indice(chave), objetivo = ProximoObjetivo(run, membro), feitos = 0;
            if (run.fase == Fase.Fuga) { foreach (var m in run.membros) if (m.extraido) feitos++; }
            else for (int i = 0; i < 3; i++) if ((run.objetivos & (1 << i)) != 0) feitos++;
            int votos = 0;
            for (int i = 0; i < run.membros.Length; i++)
                if (run.membros[i].pularCena) votos |= 1 << i;
            vista.tempoCena = run.TempoDaCena(AgoraDoGolpe);
            vista.votosCena = votos;
            vista.id = run.alvo;
            vista.fase = run.fase is Fase.Planejamento or Fase.Preparacao ? 0 : run.fase == Fase.Execucao ? 1 : 2;
            vista.plano = null;
            vista.membro = membro;
            vista.recebivel = recebivel;
            vista.consequencias = estado;
            vista.feitos = feitos;
            vista.total = run.fase == Fase.Fuga ? run.membros.Length : Objetivos(run);
            vista.equipe = run.membros.Length;
            vista.participante = membro >= 0;
            vista.concluido = objetivo < 0;
            vista.pausa = run.pausa;
            vista.segundos = (int)Math.Max(0, Math.Min(360, ((run.pausa ? run.pausaAte : run.prazo) - AgoraDoGolpe) / 1000));
            vista.ponto = PontoDoPlano(run, Math.Max(0, objetivo));
            vista.alternativa = default;
            vista.temAlternativa = false;
        }

        private void LimparPlanosDeGolpe()
        {
            autoridadeDosGolpes = null; assaltosRecuperados = false; ultimoGolpePorMembro.Clear(); proximoCreditoDoGolpe = 0;
            falhasDeGolpe.Clear();
        }
    }
}
