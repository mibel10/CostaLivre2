using System;
using CostaLivre;

int falhas = CostaSession.RodarCenarios(args);
return falhas == 0 ? 0 : 1;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal static int RodarCenarios(string[] filtro)
        {
            int erros = 0, executados = 0;
            void Rodar(string nome, Action teste)
            {
                if (filtro.Length > 0 && Array.IndexOf(filtro, nome) == -1) return;
                executados++;
                try { teste(); Console.WriteLine("OK " + nome); }
                catch (Exception e) { Console.Error.WriteLine("FALHOU " + nome + ": " + e); erros++; }
            }

            Console.WriteLine("Integração .NET/CostaSession, protocolo " + Protocol +
                ", processo único; TCP privado e KCP em memória. Sem Player, cena, física ou JsonUtility da Unity.");
            Rodar("migracao", TestarMigracaoDaHistoria);
            Rodar("postaisPersistentes", TestarPostaisPersistentes);
            Rodar("mesaSoloVista", TestarVistaSoloDoBoteco);
            Rodar("visuaisRemotos", TestarGuardasDosVisuaisRemotos);
            Rodar("audioEstacionamento", TestarFolhaDoSomEstacionamento);
            Rodar("pisoRodaCache", TestarCacheDoPisoDaRoda);
            Rodar("nosDaRuaCache", TestarCacheDosNosDaRua);
            Rodar("consenso", TestarVotacaoDeCena);
            Rodar("busca", TestarBuscaDeSala);
            Rodar("encerramentoLanLocal",TestarEncerramentoLanLocal);
            Rodar("disposeLan",TestarDisposeLan);
            Rodar("linklauncher", CostaOnlinePanel.TestarLinksDoLauncher);
            Rodar("centralOnline", CostaOnlinePanel.TestarCentralOnline);
            Rodar("argslauncher", CostaOnlinePanel.TestarArgumentosDoLauncher);
            Rodar("retomada", TestarRetomadaDaSala);
            Rodar("ultimaBalsa", TestarBalsaDaSala);
#if MARE_ALTA_GEOMETRIA_GERENCIADA
            Rodar("mareAlta", () => TestarMareAltaDaSala());
            Rodar("mareAltaKcp", () => TestarRede(80, 2, 1220, TestarMareAltaDaSala));
#endif
            Rodar("encerramentoMps", TestarEncerramentoMpsOrdenado);
            Rodar("vagasvisuais", TestarVagasVisuais);
            if (Array.IndexOf(filtro, "vagasvisuaisLotes") >= 0)
                Rodar("vagasvisuaisLotes", () => TestarVagasVisuais(true));
            Rodar("entradaTcpAguarda", () => TestarEntradaTcpEmEspera(ChegadaTcp.Normal));
            Rodar("entradaTcpSenha", () => TestarEntradaTcpEmEspera(ChegadaTcp.Senha));
            Rodar("entradaTcpCancela", () => TestarEntradaTcpEmEspera(ChegadaTcp.Cancela));
            Rodar("entradaTcpExpira", () => TestarEntradaTcpEmEspera(ChegadaTcp.ExpiraCliente));
            Rodar("entradaTcpRetoma", () => TestarEntradaTcpEmEspera(ChegadaTcp.Retoma));
            Rodar("entradaTcpExpiramDesafios", () => TestarEntradaTcpEmEspera(ChegadaTcp.ExpiramDesafios));
            Rodar("entradaTcpCheia", TestarSalaTcpRealmenteCheia);
            Rodar("hostPacotePendente", TestarHostComPacotePendente);
            Rodar("leiturainsegura", TestarLeituraInseguraDaSala);
            Rodar("retomadaKcp", () => TestarRede(100, 0, 719, TestarPrimeiroEstadoAtrasado));
            Rodar("historia", TestarHistoriaColetiva);
            Rodar("retratoHistoria", () => TestarRetratoDaHistoria());
            Rodar("retratoHistoriaKcp", () => TestarRede(100, 5, 719, TestarRetratoDaHistoria));
            Rodar("projecaoHistoria", () => TestarProjecaoDaHistoria(false));
            if (Array.IndexOf(filtro, "custoRetrato") >= 0) Rodar("custoRetrato", () => TestarProjecaoDaHistoria(true));
            if (Array.IndexOf(filtro, "custoHistoria") >= 0) Rodar("custoHistoria", MedirCustoDaHistoria);
            Rodar("protegidos", TestarProtegidos);
            Rodar("tinta", TestarMareDeTinta);
            Rodar("historia4", TestarInterrupcoesDaHistoria);
            Rodar("aberturas", TestarCenasDaHistoria);
            Rodar("liberdade", () => TestarTodaHistoriaEmEquipe(0));
            Rodar("imperio", () => TestarTodaHistoriaEmEquipe(1));
            Rodar("queda", () => TestarTodaHistoriaEmEquipe(2));
            Rodar("garagens", TestarGaragensRegionais);
            Rodar("retiradaSegura",()=>TestarRetiradaSegura());
            Rodar("retiradaSeguraKcp",()=>TestarRede(60,2,5933,TestarRetiradaSegura));
            Rodar("imoveis30", () => TestarImoveisDaSala30());
            Rodar("imoveis30kcp", () => TestarRede(60, 2, 3030, TestarImoveisDaSala30));
            Rodar("servicos21", TestarServicos21);
            Rodar("profissoesExclusivas21", TestarExclusividadeProfissoes21);
            Rodar("profissoesDupla21", TestarProfissoesDaDupla21);
            Rodar("servicos21tcp", () => TestarServico21NaSala(null));
            Rodar("servicos21kcp", () => TestarRede(60, 2, 2181, TestarServico21NaSala));
            Rodar("emprestimoAmbulancia21", () => TestarRede(60, 2, 2184, TestarEmprestimoAmbulancia21));
            Rodar("autoridadeape", TestarAutoridadeAPe);
            Rodar("ordemhost08", TestarOrdemHost08);
            Rodar("impulsos", TestarImpulsosDaSala);
            Rodar("curvas", TestarCurvasDasReplicas);
            Rodar("replicas", () => TestarReplicaNaSala(null));
            Rodar("replicasKcp", () => TestarRede(100, 5, 719, TestarReplicaNaSala));
            Rodar("guardaroupa30", TestarGuardaRoupa30);
            Rodar("combate28", () => TestarDisparoERecarga28());
            Rodar("combate28kcp", () => TestarRede(60, 2, 2819, TestarDisparoERecarga28));
            Rodar("marcadorBaixa",()=>TestarMarcadorDaBaixa());
            Rodar("marcadorBaixaKcp",()=>TestarRede(80,2,5997,TestarMarcadorDaBaixa));
            Rodar("locomocao", () => TestarDeslocamentoAPe(null));
            Rodar("locomocaokcp", () => TestarRede(30, 1, 719, TestarDeslocamentoAPe));
            Rodar("recantos", TestarRelicarios);
            Rodar("segredos24", TestarSegredosDia24);
            Rodar("acrobacias", TestarAcrobaciasNaSala);
            Rodar("ejecao", TestarEjecaoEmCorredor);
            Rodar("avaria26", () => TestarAvariaVeicular26());
            Rodar("avaria26kcp", () => TestarRede(60, 2, 2617, TestarAvariaVeicular26));
            Rodar("avariaImpacto", TestarAvariaAposImpacto);
            Rodar("incendioHost", () => TestarIncendioNoHost());
            Rodar("incendioKcp", () => TestarRede(100, 5, 719, TestarIncendioNoHost));
            Rodar("incendioRetorno", TestarRetornoNoIncendio);
            Rodar("incendioVidaBaixa",()=>TestarIncendioVidaBaixa());
            Rodar("incendioVidaBaixaKcp",()=>TestarRede(80,2,5960,TestarIncendioVidaBaixa));
            Rodar("raspadasEVirado",()=>TestarRaspadasECarroVirado());
            Rodar("raspadasEViradoKcp",()=>TestarRede(80,2,5996,TestarRaspadasECarroVirado));
            Rodar("motivoDanoOnline",()=>TestarMotivoDeDanoOnline());
            Rodar("motivoDanoOnlineKcp",()=>TestarRede(80,2,6000,TestarMotivoDeDanoOnline));
            Rodar("alturaonline", TestarQuedaEmPisoElevado);
            Rodar("rampas", TestarRampaPorAmostras);
            Rodar("entradaTrafegoFrio",()=>TestarEntradaComTransitoFrio());
            Rodar("entradaTrafegoFrioKcp",()=>TestarRede(60,2,5922,TestarEntradaComTransitoFrio));
            Rodar("salaCheiaTrafegoFrio",()=>TestarSalaCheiaComTransitoFrio());
            Rodar("salaCheiaTrafegoFrioKcp",()=>TestarRede(80,2,5935,TestarSalaCheiaComTransitoFrio));
            Rodar("salaCheiaSenhaKcp",()=>TestarRede(160,5,5976,r=>TestarSalaCheiaComTransitoFrio(r,"Feira-da-Mare-ensaio")));
            // Caracterização de convergência extrema: a versão anterior não atingiu o alvo de 9s por lote.
            // 15s é o limite apenas deste ensaio de recuperação; não afirmar ganho de latência.
            Rodar("salaCheiaRedeAdversaKcp",()=>TestarRede(250,7,5977,r=>TestarSalaCheiaComTransitoFrio(r,"Feira-da-Mare-ensaio",300)));
            Rodar("retomadasRepetidasSenha",()=>TestarRetomadasRepetidasComSenha());
            Rodar("retomadasRepetidasSenhaKcp",()=>TestarRede(100,5,5978,TestarRetomadasRepetidasComSenha));
            Rodar("recusaExplicitaKcp",()=>TestarRede(100,5,5979,TestarRecusaExplicitaKcp));
            Rodar("estadoCompactoKcp",TestarEstadoCompactoKcp);
            Rodar("estadoCompactoLimites",TestarEstadoCompactoLimites);
            Rodar("salaCheiaRedeAdversaKcp9s",()=>TestarRede(250,7,5977,r=>
                TestarSalaCheiaComTransitoFrio(r,"Feira-da-Mare-ensaio",180)));
            if(Array.IndexOf(filtro,"stressCompactoA")>=0)
                Rodar("stressCompactoA",()=>TestarRede(160,5,6020,r=>TestarSalaCheiaComTransitoFrio(r,"Litoral-ensaio",180)));
            if(Array.IndexOf(filtro,"stressCompactoB")>=0)
                Rodar("stressCompactoB",()=>TestarRede(250,7,6021,r=>TestarSalaCheiaComTransitoFrio(r,"Litoral-ensaio",180)));
            if(Array.IndexOf(filtro,"stressCompactoC")>=0)
                Rodar("stressCompactoC",()=>TestarRede(250,7,6022,r=>TestarSalaCheiaComTransitoFrio(r,"Litoral-ensaio",180)));
            Rodar("recusaExplicitaKcpAdversa",()=>TestarRede(250,10,6009,TestarRecusaExplicitaKcp));
            Rodar("transito", TestarDisputaDeCarro);
            Rodar("comandoscurtos", TestarComandosCurtos);
            Rodar("relevancia", () => TestarRelevancia());
            Rodar("relevanciaKcp", () => TestarRede(100, 5, 719, TestarRelevancia));
            Rodar("fatias", () => TestarVaivemDaFatia(false));
            Rodar("fatiasProfissoes", () => TestarVaivemDaFatia(false, profissoes: true));
            Rodar("frotaServico21", TestarFrotaServico21);
            if (Array.IndexOf(filtro, "custoFatias") >= 0) Rodar("custoFatias", () => TestarVaivemDaFatia(true));
            Rodar("detencao", TestarDetencaoNaSala);
            Rodar("niveisProcura29", () => TestarNiveisDeProcura29());
            Rodar("niveisProcura29kcp", () => TestarRede(60, 2, 2929, TestarNiveisDeProcura29));
            Rodar("registroDetencao29", () => TestarRegistroDaDetencao29());
            Rodar("registroDetencao29kcp", () => TestarRede(60, 2, 2919, TestarRegistroDaDetencao29));
            Rodar("fugaprisao", () => TestarFugaDaPrisaoCoop());
            Rodar("fugaprisaoKcp", () => TestarRede(30, 0, 719, TestarFugaDaPrisaoCoop));
            Rodar("cancelafugaprisao", TestarCancelamentoFugaPrisao);
            Rodar("cancelafugaimediata", () => TestarFugaSemAceite(FimDoConvite.Imediato));
            Rodar("cancelafugatardia", () => TestarFugaSemAceite(FimDoConvite.Tardio));
            Rodar("expirafugaprisao", () => TestarFugaSemAceite(FimDoConvite.Expirado));
            Rodar("quedafugatardia", () => TestarFugaSemAceite(FimDoConvite.Queda));
            Rodar("expirafugaprisaoKcp", () => TestarRede(100, 5, 719, r => TestarFugaSemAceite(FimDoConvite.Expirado, r)));
            Rodar("quedafugatardiaKcp", () => TestarRede(100, 5, 719, r => TestarFugaSemAceite(FimDoConvite.Queda, r)));
            Rodar("fugasolo", () => TestarFugaSolo());
            Rodar("fugasoloKcp", () => TestarRede(100, 5, 520, TestarFugaSolo));
            Rodar("cancelaFugaSolo", () => TestarSaidaFugaSolo(0));
            Rodar("expiraFugaSolo", () => TestarSaidaFugaSolo(1));
            Rodar("retomaFugaSolo", () => TestarSaidaFugaSolo(2));
            Rodar("abandonaPatioSolo", () => TestarSaidaFugaSolo(3));
            Rodar("viaturas", TestarViaturasDaSala);
            Rodar("temporalporto", TestarTemporalDoPorto);
            Rodar("passageiro", TestarEmbarqueDaEscolta);
            Rodar("taxi", TestarPrazoDoTaxi);
            Rodar("encomenda", TestarEntregaRapida);
            Rodar("passageirosDia21", TestarProfissoesPassageiros21);
            Rodar("particularDia21Tcp", () => TestarMotoristaParticularNaSala21());
            Rodar("particularDia21Kcp", () => TestarRede(60, 2, 2121, rede => TestarMotoristaParticularNaSala21(rede)));
            Rodar("servicoSala", TestarServicoNaSala);
            Rodar("interrupcao", TestarInterrupcaoNoFluxo);
            Rodar("reparo", TestarReparoNoFluxo);
            Rodar("abandono", TestarAbandonoNoFluxo);
            Rodar("protocolo", TestarProtocolo);
            Rodar("saques", () => TestarSaquesNaSala());
            Rodar("saquesKcp", () => TestarRede(100, 5, 719, TestarSaquesNaSala));
            Rodar("vistas", () => TestarVistasDaSala(false));
            Rodar("provaSala", () => TestarProvaNaSala());
            Rodar("provaSalaKcp", () => TestarRede(100, 5, 719, TestarProvaNaSala));
            if (Array.IndexOf(filtro, "custoProvas") >= 0) Rodar("custoProvas", MedirVistasDeProva);
            if (Array.IndexOf(filtro, "custoVistas") >= 0) Rodar("custoVistas", () => TestarVistasDaSala(true));
            Rodar("udpNoray", CostaLivre.CostaNorayRoom.TestarRecepcao);
            if (Array.IndexOf(filtro, "custoNoray") >= 0) Rodar("custoNoray", CostaLivre.CostaNorayRoom.MedirRecepcao);
            Rodar("carona", () => TestarCarona());
            Rodar("caronaDisponibilidade",()=>TestarCaronaDisponibilidade());
            Rodar("caronaDisponibilidadeKcp",()=>TestarRede(60,2,5953,TestarCaronaDisponibilidade));
            Rodar("retomadaporta", () => TestarRetomadaComPortaOcupada());
            Rodar("retomadaportaKcp", () => TestarRede(100, 5, 719, TestarRetomadaComPortaOcupada));
            Rodar("concorrenciaporta", TestarConcorrenciaNaPorta);
            Rodar("limitesretomadabanco", () => TestarLimitesDaRetomadaVeicular());
            Rodar("limitesretomadabancoKcp", () => TestarRede(100, 5, 719, TestarLimitesDaRetomadaVeicular));
            Rodar("entrega", () => TestarEntrega());
            Rodar("entregalan", () => TestarEntregaComDuplaAusente());
            Rodar("entregakcp", () => TestarRede(100, 0, 719, TestarEntregaComDuplaAusente));
            Rodar("equipe", () => TestarEquipe());
            Rodar("equipeKcp", () => TestarRede(100, 5, 719, TestarEquipe));
            Rodar("vistasPlano", () => TestarVistasDoPlano(false));
            if (Array.IndexOf(filtro, "custoPlano") >= 0) Rodar("custoPlano", () => TestarVistasDoPlano(true));
            Rodar("equipeprivada", TestarRecriacaoDeEquipe);
            Rodar("liderpublico", () => TestarLiderPublicoNaRetomada());
            Rodar("liderpublicoKcp", () => TestarRede(100, 5, 719, TestarLiderPublicoNaRetomada));
            Rodar("limitesliderpublico", TestarLimitesDoLiderPublico);
            Rodar("retomadasocial", TestarRetomadaSocial);
            Rodar("retomadaconvite", () => TestarRetomadaDeConvite());
            Rodar("retomadaconviteKcp", () => TestarRede(100, 5, 719, TestarRetomadaDeConvite));
            Rodar("retomadadupla", () => TestarRetomadaConjunta());
            Rodar("retomadaduplaKcp", () => TestarRede(100, 5, 719, TestarRetomadaConjunta));
            Rodar("encontroprivado", () => TestarEncontroDeEquipe());
            Rodar("encontroprivadoKcp", () => TestarRede(100, 5, 719, TestarEncontroDeEquipe));
            Rodar("sinaldeequipe", () => TestarTrocaDeSinal());
            Rodar("sinaldeequipeKcp", () => TestarRede(100, 5, 719, TestarTrocaDeSinal));
            Rodar("recibos", TestarRecibos);
            Rodar("venda", TestarVendaPersistente);
            Rodar("vendaSoloDia30", TestarVendaSoloDia30);
            Rodar("lojascasual", TestarLojasCasual);
            Rodar("catalogolojas", TestarCatalogoLojas);
            Rodar("transferencias", TestarTransferenciasPersistentes);
            Rodar("inventario", TestarInventarioLegado);
            Rodar("garagemlegada", TestarGaragemLegada);
            Rodar("catalogogaragem", TestarCatalogoDeGaragem);
            Rodar("oficinadetuning", TestarOficinaDeTuning);
            Rodar("encontros-dia20", TestarEncontrosDia20);
            Rodar("condicaoVeicular20", TestarCondicaoVeicular20);
            Rodar("racha20", TestarRachas20);
            Rodar("carga21", TestarCarga21Solo);
            Rodar("guinchoReal21", TestarGuinchoReal21);
            Rodar("guinchoReal21Tcp", () => TestarGuinchoRealNaSala(null));
            Rodar("guinchoReal21Kcp", () => TestarRede(60, 2, 7234, TestarGuinchoRealNaSala));
            Rodar("carga21Tcp", () => TestarCarga21NaSala(CostaCargas21.Frete));
            Rodar("guincho21Kcp", () => TestarRede(60, 2, 2021, rede => TestarCarga21NaSala(CostaCargas21.Guincho, rede)));
            Rodar("racha20Tcp", () => TestarRacha20NaSala());
            Rodar("racha20Kcp", () => TestarRede(60, 2, 2020, TestarRacha20NaSala));
            Rodar("catálogo-online-tcp", () => TestarCatalogoOnline(null));
            Rodar("catálogo-online-kcp", TestarCatalogoOnlineKcp);
            Rodar("identidadeLocal", TestarIdentidadeLocalInvalida);
            Rodar("catálogo-online-versões", TestarFrotaIncompativel);
            Rodar("vicesystems", TestarSistemasViceNaSala);
            Rodar("leonida", TestarSistemasLeonidaNaSala);
            Rodar("apresentacao", TestarApresentacao);
            Rodar("visitablitz31", () => TestarVisitaBlitz31());
            Rodar("visitablitz31kcp", () => TestarRede(60, 2, 3107, TestarVisitaBlitz31));
            Rodar("rondas", () => TestarRondas());
            Rodar("rondasKcp", () => TestarRede(100, 5, 719, TestarRondas));
            Rodar("sprint", () => TestarChegada(CostaModosDeCorrida.Sprint));
            Rodar("resultadoorla", () => TestarRetomadaDoResultadoDaOrla());
            Rodar("resultadoorlaKcp", () => TestarRede(100, 5, 719, TestarRetomadaDoResultadoDaOrla));
            Rodar("limitesresultadoorla", () => TestarLimitesDoResultadoDaOrla());
            Rodar("limitesresultadoorlaKcp", () => TestarRede(100, 5, 719, TestarLimitesDoResultadoDaOrla));
            Rodar("revanchependente", () => TestarRevancheComReconexao());
            Rodar("revanchependenteKcp", () => TestarRede(100, 5, 719, rede => TestarRevancheComReconexao(rede)));
            Rodar("revancheexpirada", () => TestarRevancheComReconexao(expirar: true));
            Rodar("revancheexpiradaKcp", () => TestarRede(100, 5, 719, rede => TestarRevancheComReconexao(rede, expirar: true)));
            Rodar("circuito", () => TestarChegada(CostaModosDeCorrida.Circuito));
            Rodar("tempo", () => TestarChegada(CostaModosDeCorrida.Tempo));
            Rodar("kcp30", () => TestarRede(30, 1, 719, TestarCarona));
            Rodar("kcp100", () => TestarRede(100, 5, 719, TestarEntrega));
            Rodar("kcp250", () => TestarRede(250, 10, 719, TestarEntrega));
            Rodar("grupo", () => TestarRede(100, 0, 719, TestarGrupo));
            Rodar("grupo250", () => TestarRede(250, 10, 719, TestarGrupo));
            if (Array.IndexOf(filtro, "matriz") >= 0)
            {
                foreach (var (rtt, perda) in new[] { (30, 0), (100, 0), (250, 0), (30, 1), (100, 5), (250, 10) })
                foreach (int semente in perda == 0 ? new[] { 719 } : new[] { 719, 214, 372 })
                {
                    Rodar("matriz", () => TestarRede(rtt, perda, semente, TestarGrupo));
                    if (rtt == 250 && perda == 10)
                        Rodar("matriz", () => TestarRede(rtt, perda, semente, TestarEntrega));
                }
            }
            if (executados == 0) throw new ArgumentException("Nenhum cenário selecionado.");
            Console.WriteLine($"{executados-erros}/{executados} cenários; {Laboratorio.conexoes} conexões iniciais, " +
                $"{Laboratorio.retomadas} retomadas confirmadas, {Laboratorio.quadros} passos de rede.");
            return erros;
        }
    }
}
