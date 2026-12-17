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

        private void LimparSaquesExpirados(float agora)
        {
            if (saquesAutorizados.Count == 0) return;
            List<string> expirados = null;
            foreach (var entrada in saquesAutorizados)
                if (agora >= entrada.Value.expira) (expirados ??= new List<string>()).Add(entrada.Key);
            if (expirados == null) return;
            foreach (string token in expirados)
            {
                var saque = saquesAutorizados[token];
                saquesAutorizados.Remove(token);
                fontesDeSaque.Remove(saque.origem + ":" + saque.geracao);
            }
        }

        private void RemoverSaqueMaisAntigo()
        {
            string tokenMaisAntigo = null;
            float menorExpiracao = float.MaxValue;
            foreach (var entrada in saquesAutorizados)
                if (entrada.Value.expira < menorExpiracao) { menorExpiracao = entrada.Value.expira; tokenMaisAntigo = entrada.Key; }
            if (tokenMaisAntigo == null) { fontesDeSaque.Clear(); return; }
            var saque = saquesAutorizados[tokenMaisAntigo];
            saquesAutorizados.Remove(tokenMaisAntigo);
            fontesDeSaque.Remove(saque.origem + ":" + saque.geracao);
        }

        // Chamado somente pela ponte autoritativa da fonte, nunca por uma mensagem de cliente.
        internal bool RegistrarSaqueAutorizado(int origem, int geracao, string beneficiario, Vector3 ponto, int valor)
        {
            if (!Hosting || ledger == null || origem < 0 || geracao <= 0 || valor is < 1 or > 200 ||
                string.IsNullOrEmpty(beneficiario) || !ValidPoint(ponto) ||
                FonteDeSaqueNoHost?.Invoke(origem, geracao, ponto) != true || EncontrarMembroDoGolpe(beneficiario) == null) return false;
            LimparSaquesExpirados(Time.realtimeSinceStartup);
            while (fontesDeSaque.Count >= 4096) RemoverSaqueMaisAntigo();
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
            LimparSaquesExpirados(Time.realtimeSinceStartup);
            if (saquesAutorizados.Count == 0) return Array.Empty<SaqueAutorizado>();

            // Revalidar o dono e o prazo de cada entrada antes de reutilizar o
            // vetor privado. A quantidade pode ser igual e a fonte já ser outra.
            var anteriores = peer.Snapshot.cashTokens ?? Array.Empty<SaqueAutorizado>();
            int iguais = 0;
            List<SaqueAutorizado> alterados = null;
            foreach (var saque in saquesAutorizados.Values)
            {
                if (saque.dono == peer.ResumeKey && Time.realtimeSinceStartup < saque.expira)
                {
                    if (alterados == null && iguais < anteriores.Length && anteriores[iguais] == saque)
                    {
                        iguais++;
                        continue;
                    }
                    if (alterados == null)
                    {
                        alterados = new List<SaqueAutorizado>(Math.Max(4, iguais + 1));
                        for (int i = 0; i < iguais; i++) alterados.Add(anteriores[i]);
                    }
                    alterados.Add(saque);
                }
            }
            if (alterados != null) return alterados.ToArray();
            if (iguais == 0) return Array.Empty<SaqueAutorizado>();
            return iguais == anteriores.Length ? anteriores : anteriores.AsSpan(0, iguais).ToArray();
        }

        private void ReceberTokenDeDinheiro(Peer peer, Frame msg, float now)
        {
            LimparSaquesExpirados(now);
            if (msg.name == null || !saquesAutorizados.TryGetValue(msg.name, out var saque) ||
                saque.dono != peer.ResumeKey || saque.origem != msg.index || saque.geracao != msg.amount ||
                now >= saque.expira || !CanCarryCargo(peer, now) || peer.Pose.vehicle >= 0 ||
                !Near(peer.Pose.pos, saque.ponto, 2.2f) ||
                Physics.Linecast(peer.Pose.pos + Vector3.up, saque.ponto + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            if (!ledger.RegistrarRecebiveis(new[] { new CostaHeistReceipt { run = "saque-" + saque.token,
                beneficiario = peer.ResumeKey, valor = saque.valor } })) return;
            saquesAutorizados.Remove(msg.name);
            fontesDeSaque.Remove(saque.origem + ":" + saque.geracao);
            ledger.PagarRecebiveis();
        }

        private void LimparTokensDeDinheiro()
        {
            saquesAutorizados.Clear(); fontesDeSaque.Clear(); epocaDosSaques = null;
            SaquesRecebidos = Array.Empty<SaqueAutorizado>();
        }
    }
}
