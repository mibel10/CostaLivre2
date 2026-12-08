using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        [Serializable] internal sealed class SaqueAutorizado
        {
            public int origem, geracao;
            public string token;
            public Vector3 ponto;
            [NonSerialized] internal string dono;
            [NonSerialized] internal int valor;
            [NonSerialized] internal float expira;
        }

        private readonly Dictionary<string, SaqueAutorizado> saquesAutorizados = new();
        private readonly HashSet<string> fontesDeSaque = new();
        private string epocaDosSaques;
        internal Func<int, int, Vector3, bool> FonteDeSaqueNoHost { private get; set; }
        internal SaqueAutorizado[] SaquesRecebidos { get; private set; } = Array.Empty<SaqueAutorizado>();

        // Chamado somente pela ponte autoritativa da fonte, nunca por uma mensagem de cliente.
        internal bool RegistrarSaqueAutorizado(int origem, int geracao, string beneficiario, Vector3 ponto, int valor)
        {
            if (!Hosting || ledger == null || origem < 0 || geracao <= 0 || valor is < 1 or > 200 ||
                string.IsNullOrEmpty(beneficiario) || !ValidPoint(ponto) || fontesDeSaque.Count >= 4096 ||
                FonteDeSaqueNoHost?.Invoke(origem, geracao, ponto) != true || EncontrarMembroDoGolpe(beneficiario) == null) return false;
            string fonte = origem + ":" + geracao;
            if (!fontesDeSaque.Add(fonte)) return false;
            epocaDosSaques ??= Guid.NewGuid().ToString("N");
            string id = epocaDosSaques + "-" + fonte;
            saquesAutorizados.Add(id, new SaqueAutorizado { origem = origem, geracao = geracao, token = id,
                ponto = ponto, dono = beneficiario, valor = valor, expira = Time.realtimeSinceStartup + 45f });
            return true;
        }

        internal void PedirSaqueAutorizado(SaqueAutorizado saque)
        {
            if (saque != null) Send(new Frame { type = "cash_token", name = saque.token, index = saque.origem, amount = saque.geracao });
        }

        internal bool TentarColetarSaqueAutorizado(Vector3 ponto)
        {
            if (!Online) return false;
            foreach (var saque in SaquesRecebidos)
                if (saque != null && Near(ponto, saque.ponto, 2.2f)) { PedirSaqueAutorizado(saque); return true; }
            return false;
        }

        private SaqueAutorizado[] SaquesPara(Peer peer)
        {
            var ativos = new List<SaqueAutorizado>(4);
            foreach (var saque in saquesAutorizados.Values)
                if (saque.dono == peer.ResumeKey && Time.realtimeSinceStartup < saque.expira) ativos.Add(saque);
            return ativos.ToArray();
        }

        private void ReceberTokenDeDinheiro(Peer peer, Frame msg, float now)
        {
            if (msg.name == null || !saquesAutorizados.TryGetValue(msg.name, out var saque) ||
                saque.dono != peer.ResumeKey || saque.origem != msg.index || saque.geracao != msg.amount ||
                now >= saque.expira || !CanCarryCargo(peer, now) || peer.Pose.vehicle >= 0 ||
                !Near(peer.Pose.pos, saque.ponto, 2.2f) ||
                Physics.Linecast(peer.Pose.pos + Vector3.up, saque.ponto + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            if (!ledger.RegistrarRecebiveis(new[] { new CostaHeistReceipt { run = "saque-" + saque.token,
                beneficiario = peer.ResumeKey, valor = saque.valor } })) return;
            saquesAutorizados.Remove(msg.name);
            ledger.PagarRecebiveis();
        }

        private void LimparTokensDeDinheiro()
        {
            saquesAutorizados.Clear(); fontesDeSaque.Clear(); epocaDosSaques = null;
            SaquesRecebidos = Array.Empty<SaqueAutorizado>();
        }
    }
}
