using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Sincronização autoritativa (Protocolo 63) dos Contratos Emergentes:
    // - Caça a Recompensas / Fugitivos
    // - Exportação Portuária de Carros Raros
    // - Encontros de Rua 2.0
    // O anfitrião valida posição, estado, integridade, cooldown e paga de forma idempotente.
    internal sealed partial class CostaSession
    {
        private CostaCacaRecompensasCore cacaHost;
        private CostaExportacaoPortuariaCore exportacaoHost;
        private CostaEncontrosRua2Core encontros2Host;
        private CostaMundoVivoNet quadroMundoVivoHost;
        private CostaMundoVivoNet mundoVivoRecebido;

        private readonly HashSet<string> recibosDoContrato = new();
        private readonly HashSet<string> recibosDoEncontro = new();
        private int sequenciaContratoRecibos;
        private int sequenciaEncontroRecibos;
        private int sementeContratosHost = 1;
        private float proximoPedidoContratoLocal;
        private float proximoPedidoEncontroLocal;

        internal CostaMundoVivoNet MundoVivoAtual => Hosting ? quadroMundoVivoHost : mundoVivoRecebido;

        private void ResetContratosBridge()
        {
            cacaHost.Reset();
            exportacaoHost.Reset();
            encontros2Host.Reset();
            recibosDoContrato.Clear();
            recibosDoEncontro.Clear();
            sequenciaContratoRecibos = 0;
            sequenciaEncontroRecibos = 0;
            quadroMundoVivoHost = null;
            mundoVivoRecebido = null;
            proximoPedidoContratoLocal = 0f;
            proximoPedidoEncontroLocal = 0f;
        }

        private void SincronizarRecibosDeContrato()
        {
            int seqContrato = cacaHost.Ativo ? cacaHost.Sequencia
                : exportacaoHost.Ativo ? exportacaoHost.Sequencia : 0;
            if (seqContrato != sequenciaContratoRecibos)
            {
                sequenciaContratoRecibos = seqContrato;
                recibosDoContrato.Clear();
            }
            int seqEncontro = encontros2Host.Ativo ? encontros2Host.Sequencia : 0;
            if (seqEncontro != sequenciaEncontroRecibos)
            {
                sequenciaEncontroRecibos = seqEncontro;
                recibosDoEncontro.Clear();
            }
        }

        private void TickContratosHost(float now, float delta)
        {
            if (HostUsesChaosRounds)
            {
                if (cacaHost.Ativo) cacaHost.Cancelar(now);
                if (exportacaoHost.Ativo) exportacaoHost.Falhar(now);
                if (encontros2Host.Ativo) encontros2Host.EncerrarSemPremio(now);
                quadroMundoVivoHost = null;
                return;
            }

            if (cacaHost.Ativo)
            {
                cacaHost.Atualizar(delta, now, out _);
                // Movimento leve determinístico do fugitivo caso ainda não esteja rendido.
                if (cacaHost.Ativo && cacaHost.Estado != EstadoFugitivo.Rendido)
                {
                    float ang = now * 0.35f + cacaHost.AlvoId;
                    cacaHost.AtualizarPosicao(
                        cacaHost.X + Mathf.Cos(ang) * (2.6f * delta),
                        0f,
                        cacaHost.Z + Mathf.Sin(ang) * (2.6f * delta));
                }
            }
            if (exportacaoHost.Ativo)
            {
                exportacaoHost.Atualizar(delta, now, out bool expirou);
                if (expirou)
                {
                    foreach (Peer p in peers)
                    {
                        if (p.Ready && p.Account != null)
                            CostaContratosSave.ZerarSequenciaExportacao(ref p.Account.contratosEmergentes);
                    }
                }
            }

            Peer referencia = null;
            foreach (Peer p in peers)
            {
                if (p.Ready && p.Pose != null && p.Pose.playing && p.Pose.health > 0)
                {
                    referencia = p;
                    break;
                }
            }
            bool permitidoEncontro = referencia != null && !HostUsesChaosRounds;
            Vector3 refPos = referencia != null ? referencia.Pose.pos : Vector3.zero;
            encontros2Host.Tick(now, delta, refPos.x, refPos.z, permitidoEncontro, out _);
            SincronizarRecibosDeContrato();
        }

        private CostaMundoVivoNet CaptureMundoVivo()
        {
            if (HostUsesChaosRounds || (!cacaHost.Ativo && !exportacaoHost.Ativo && !encontros2Host.Ativo))
            {
                quadroMundoVivoHost = null;
                return null;
            }

            quadroMundoVivoHost ??= new CostaMundoVivoNet();
            var q = quadroMundoVivoHost;
            if (cacaHost.Ativo)
            {
                var f = cacaHost.Ficha;
                q.sequenciaContrato = cacaHost.Sequencia;
                q.tipoContrato = (int)TipoContratoEmergente.CacaRecompensas;
                q.alvoId = cacaHost.AlvoId;
                q.regiao = f.Regiao;
                q.estadoFugitivo = (int)cacaHost.Estado;
                q.x = cacaHost.X;
                q.y = cacaHost.Y;
                q.z = cacaHost.Z;
                q.destinoX = f.SpawnX;
                q.destinoZ = f.SpawnZ;
                q.integridade = 1f;
                q.restante = Mathf.Max(0f, cacaHost.Restante);
                q.recompensaBase = f.RecompensaBase;
                q.comboExportacao = 0;
            }
            else if (exportacaoHost.Ativo)
            {
                var f = exportacaoHost.Ficha;
                q.sequenciaContrato = exportacaoHost.Sequencia;
                q.tipoContrato = (int)TipoContratoEmergente.ExportacaoPortuaria;
                q.alvoId = exportacaoHost.AlvoId;
                q.regiao = f.Regiao;
                q.estadoFugitivo = (int)EstadoFugitivo.Inativo;
                q.x = exportacaoHost.X;
                q.y = exportacaoHost.Y;
                q.z = exportacaoHost.Z;
                q.destinoX = CostaContratosEmergentesRegras.CaisEntregaX;
                q.destinoZ = CostaContratosEmergentesRegras.CaisEntregaZ;
                q.integridade = Mathf.Clamp01(exportacaoHost.Integridade);
                q.restante = Mathf.Max(0f, exportacaoHost.Restante);
                q.recompensaBase = f.RecompensaBase;
                q.comboExportacao = Math.Max(0, exportacaoHost.ComboAtual);
            }
            else
            {
                q.sequenciaContrato = 0;
                q.tipoContrato = (int)TipoContratoEmergente.Nenhum;
                q.alvoId = 0;
                q.regiao = 0;
                q.estadoFugitivo = 0;
                q.x = q.y = q.z = 0f;
                q.destinoX = q.destinoZ = 0f;
                q.integridade = 0f;
                q.restante = 0f;
                q.recompensaBase = 0;
                q.comboExportacao = 0;
            }

            if (encontros2Host.Ativo)
            {
                q.sequenciaEncontro = encontros2Host.Sequencia;
                q.tipoEncontro = (int)encontros2Host.Tipo;
                q.encontroX = encontros2Host.X;
                q.encontroZ = encontros2Host.Z;
                q.encontroRestante = Mathf.Max(0f, encontros2Host.Restante);
            }
            else
            {
                q.sequenciaEncontro = 0;
                q.tipoEncontro = (int)TipoEncontroRua2.Nenhum;
                q.encontroX = q.encontroZ = 0f;
                q.encontroRestante = 0f;
            }
            return q;
        }

        private void ApplyMundoVivo(CostaMundoVivoNet frame)
        {
            if (Hosting) return;
            if (frame == null)
            {
                mundoVivoRecebido = null;
                return;
            }
            if (!CostaContratosEmergentesRegras.ValidarQuadro(frame))
                return;
            mundoVivoRecebido = frame;
        }

        internal void PedirIniciarContrato(TipoContratoEmergente tipo)
        {
            if (!Online || tipo == TipoContratoEmergente.Nenhum || Time.realtimeSinceStartup < proximoPedidoContratoLocal)
                return;
            proximoPedidoContratoLocal = Time.realtimeSinceStartup + 0.5f;
            Send(new Frame { type = "contrato_iniciar", index = (int)tipo });
        }

        // modoAcao: 1 = capturar vivo, 2 = neutralizar, 3 = concluir entrega de exportação
        internal void PedirAcaoContrato(int sequencia, int modoAcao, float integridadeReportada)
        {
            if (!Online || sequencia <= 0 || Time.realtimeSinceStartup < proximoPedidoContratoLocal)
                return;
            proximoPedidoContratoLocal = Time.realtimeSinceStartup + 0.5f;
            int intCent = Mathf.RoundToInt(Mathf.Clamp01(CostaContratosEmergentesRegras.Sanitizar(integridadeReportada, 1f)) * 100f);
            Send(new Frame { type = "contrato_acao", index = sequencia, amount = modoAcao, option = intCent });
        }

        internal void PedirEscolhaEncontro(int sequencia, EscolhaEncontroRua2 escolha)
        {
            if (!Online || sequencia <= 0 || escolha == EscolhaEncontroRua2.Nenhuma ||
                Time.realtimeSinceStartup < proximoPedidoEncontroLocal)
                return;
            proximoPedidoEncontroLocal = Time.realtimeSinceStartup + 0.5f;
            Send(new Frame { type = "encontro_escolha", index = sequencia, amount = (int)escolha });
        }

        private bool ComandoDeContrato(Peer peer, Frame msg, float agora)
        {
            if (msg.type is not ("contrato_iniciar" or "contrato_acao" or "encontro_escolha"))
                return false;

            SincronizarRecibosDeContrato();
            if (HostUsesChaosRounds || !peer.Ready || peer.Pose == null || !peer.Pose.playing ||
                peer.Pose.health <= 0 || string.IsNullOrEmpty(peer.ResumeKey))
                return true;

            if (msg.type == "contrato_iniciar")
            {
                if (cacaHost.Ativo || exportacaoHost.Ativo) return true;
                var tipo = (TipoContratoEmergente)msg.index;
                sementeContratosHost = unchecked(sementeContratosHost * 1664525 + 1013904223);
                if (tipo == TipoContratoEmergente.CacaRecompensas)
                {
                    cacaHost.Iniciar(sementeContratosHost, agora);
                }
                else if (tipo == TipoContratoEmergente.ExportacaoPortuaria)
                {
                    var save = CostaContratosSave.Normalizar(peer.Account?.contratosEmergentes);
                    if (exportacaoHost.Iniciar(sementeContratosHost, save.listaExportacaoMascara, save.sequenciaExportacao, agora))
                        RaiseHeat(peer, agora, false);
                }
                SincronizarRecibosDeContrato();
                return true;
            }

            if (msg.type == "contrato_acao")
            {
                if (recibosDoContrato.Contains(peer.ResumeKey)) return true;
                if (msg.amount is 1 or 2 && cacaHost.Ativo && msg.index == cacaHost.Sequencia)
                {
                    float dist = CostaContratosEmergentesRegras.Distancia2D(
                        peer.Pose.pos.x, peer.Pose.pos.z, cacaHost.X, cacaHost.Z);
                    float maxDist = msg.amount == 1
                        ? CostaContratosEmergentesRegras.RaioCapturaFugitivo + 2.5f
                        : 48f;
                    if (dist > maxDist) return true;
                    bool vivo = msg.amount == 1;
                    if (cacaHost.Concluir(vivo, agora, out int premio, out _))
                    {
                        if (ledger?.RegistrarServico(peer.Account, premio, Time.unscaledTime, evento: true) != null)
                        {
                            recibosDoContrato.Add(peer.ResumeKey);
                            CostaContratosSave.RegistrarFugitivo(ref peer.Account.contratosEmergentes, vivo);
                        }
                    }
                    return true;
                }
                if (msg.amount == 3 && exportacaoHost.Ativo && msg.index == exportacaoHost.Sequencia)
                {
                    Vector3 refPos = peer.Pose.pos;
                    if (peer.Pose.vehicle >= 0 && peer.Pose.vehicle < hostCars.Length && hostCars[peer.Pose.vehicle] != null)
                        refPos = hostCars[peer.Pose.vehicle].pos;
                    float distCais = CostaContratosEmergentesRegras.Distancia2D(
                        refPos.x, refPos.z,
                        CostaContratosEmergentesRegras.CaisEntregaX,
                        CostaContratosEmergentesRegras.CaisEntregaZ);
                    if (distCais > CostaContratosEmergentesRegras.RaioCaisEntrega + 2.5f) return true;

                    float integridade = Mathf.Clamp01(msg.option / 100f);
                    int alvoId = exportacaoHost.AlvoId;
                    if (exportacaoHost.ConcluirEntrega(integridade, agora, out int premio, out bool impecavel, out _, out _))
                    {
                        if (ledger?.RegistrarServico(peer.Account, premio, Time.unscaledTime, evento: true) != null)
                        {
                            recibosDoContrato.Add(peer.ResumeKey);
                            CostaContratosSave.RegistrarExportacao(ref peer.Account.contratosEmergentes, alvoId, impecavel);
                        }
                    }
                    return true;
                }
                return true;
            }

            // encontro_escolha
            if (!encontros2Host.Ativo || msg.index != encontros2Host.Sequencia ||
                recibosDoEncontro.Contains(peer.ResumeKey))
                return true;

            float distEnc = CostaContratosEmergentesRegras.Distancia2D(
                peer.Pose.pos.x, peer.Pose.pos.z, encontros2Host.X, encontros2Host.Z);
            if (distEnc > CostaContratosEmergentesRegras.RaioInteracaoEncontro + 2.5f) return true;

            var escolha = (EscolhaEncontroRua2)msg.amount;
            if (escolha is EscolhaEncontroRua2.Ajudar or EscolhaEncontroRua2.SaqueOuConfronto &&
                encontros2Host.Resolver(escolha, agora, out int premioEnc, out _, out _, out int estrelas))
            {
                if (ledger?.RegistrarServico(peer.Account, premioEnc, Time.unscaledTime, evento: true) != null)
                {
                    recibosDoEncontro.Add(peer.ResumeKey);
                    CostaContratosSave.RegistrarEncontro(ref peer.Account.contratosEmergentes);
                    if (estrelas > 0) RaiseHeat(peer, agora, false);
                }
            }
            return true;
        }
    }
}
