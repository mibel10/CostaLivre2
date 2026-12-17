using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;
using Modo = CostaLivre.CostaProvas.Modo;
using Percurso = CostaLivre.CostaProvas.Percurso;

namespace CostaLivre
{
    internal sealed class CostaTemporada
    {
        internal const int Final = 3;
        internal const int Minimo = 45;
        private static readonly float[] Metas = { 22f, 22f, 23f, 25f };
        private static readonly Percurso[] etapas =
        {
            new() { modo = Modo.Carro, portoes = new Vector3[] { new(-34,0,188), new(-34,0,252), new(-34,0,326), new(-34,0,411) } },
            new() { modo = Modo.Lancha, portoes = new Vector3[] { new(94,-.25f,58), new(105,-.25f,53), new(120,-.25f,62), new(130,-.25f,64) } },
            new() { modo = Modo.Parkour, portoes = PortoesDoParque() },
            new() { modo = Modo.Carro, portoes = new Vector3[] { new(-26,0,480), new(-26,0,551), new(-33,0,625), new(-34,0,698), new(-34,0,768) } }
        };

        [Serializable]
        internal sealed class Vista
        {
            public int numero, etapa, proximo, pontos, pontosDoLider;
            public float tempo, ultimoTempo;
            public bool ativo, terminou, eliminado, podeReiniciar;
            public string lider;
            public Vector3 alvo;
        }

        private sealed class Registro
        {
            internal int Etapa, Pontos;
            internal string Nome;
            internal CostaProvas.Volta Volta;
            internal float UltimoTempo;
            internal bool Finalizou => Etapa > Final;
            internal bool Eliminado => Etapa == Final && Pontos < Minimo;
        }

        private readonly Dictionary<string, Registro> inscricoes = new();
        private Registro lider;
        internal int Numero { get; private set; } = 1;

        private static Vector3[] PortoesDoParque()
        {
            var rota = CostaParkourCourses.All[0];
            var portoes = new Vector3[rota.Count + 1];
            portoes[0] = rota.Start;
            for (int i = 0; i < rota.Count; i++)
                portoes[i + 1] = rota.Checkpoint(i);
            return portoes;
        }

        internal static string Nome(int etapa) => etapa switch
        {
            0 => L("Coastal Highway", "Rodovia Costeira"),
            1 => L("Heron Channel", "Canal das Garças"),
            2 => L("Port Terraces", "Terraços do Porto"),
            _ => L("Coastal Final", "Final da Orla")
        };

        internal static Modo ModoDaEtapa(int etapa) => etapas[Mathf.Clamp(etapa, 0, Final)].modo;
        internal RegraDeEntrada Estado(string chave) => inscricoes.TryGetValue(chave, out Registro r)
            ? new RegraDeEntrada(r.Etapa, r.Volta != null) : default;

        internal readonly struct RegraDeEntrada
        {
            internal readonly int etapa;
            internal readonly bool ativo;
            internal RegraDeEntrada(int etapa, bool ativo) => (this.etapa, this.ativo) = (etapa, ativo);
        }

        internal void Inscrever(string chave, string nome, int etapaEsperada)
        {
            if (string.IsNullOrEmpty(chave) || etapaEsperada is < 0 or > Final)
                return;
            if (!inscricoes.TryGetValue(chave, out Registro r))
            {
                if (etapaEsperada != 0 || inscricoes.Count >= 32)
                    return;
                inscricoes.Add(chave, r = new Registro { Nome = nome });
            }
            if (r.Etapa == etapaEsperada && r.Volta == null && !r.Finalizou && !r.Eliminado)
                r.Volta = new CostaProvas.Volta();
        }

        internal void Cancelar(string chave)
        {
            if (inscricoes.TryGetValue(chave, out Registro r))
                r.Volta = null;
        }

        internal bool Avancar(string chave, Vector3 ponto, float agora)
        {
            if (!inscricoes.TryGetValue(chave, out Registro r) || r.Volta == null)
                return false;
            if (!r.Volta.Avancar(etapas[r.Etapa], ponto, agora))
            {
                if (r.Volta.Expirou)
                    r.Volta = null;
                return false;
            }
            r.UltimoTempo = r.Volta.Tempo;
            r.Pontos += 10 + Mathf.RoundToInt(20 * Mathf.Clamp01(1f - r.UltimoTempo / (2f * Metas[r.Etapa])));
            r.Volta = null;
            r.Etapa++;
            if (r.Finalizou && (lider == null || r.Pontos > lider.Pontos ||
                r.Pontos == lider.Pontos && r.UltimoTempo < lider.UltimoTempo))
                lider = r;
            return true;
        }

        private bool PodeReiniciar()
        {
            bool resultados = false;
            foreach (Registro registro in inscricoes.Values)
            {
                // Tentativa que nunca passou pelo portão 0 não bloqueia a nova temporada.
                if (registro.Volta?.Largada >= 0f)
                    return false;
                resultados |= registro.Finalizou || registro.Eliminado;
            }
            return resultados;
        }

        internal bool Reiniciar()
        {
            if (!PodeReiniciar())
                return false;
            inscricoes.Clear();
            lider = null;
            Numero++;
            return true;
        }

        internal Vista Para(string chave, float agora)
        {
            var vista = new Vista();
            PreencherVista(vista, chave, agora);
            return vista;
        }

        internal void PreencherVista(Vista vista, string chave, float agora)
        {
            inscricoes.TryGetValue(chave ?? "", out Registro r);
            int etapa = r?.Etapa ?? 0, proximo = r?.Volta?.Proximo ?? 0;
            float inicio = r?.Volta?.Largada ?? -1f;
            vista.numero = Numero;
            vista.etapa = etapa;
            vista.proximo = proximo;
            vista.pontos = r?.Pontos ?? 0;
            vista.ativo = r?.Volta != null;
            vista.terminou = r?.Finalizou == true;
            vista.eliminado = r?.Eliminado == true;
            vista.tempo = inicio < 0f ? 0f : Mathf.Max(0f, agora - inicio);
            vista.ultimoTempo = r?.UltimoTempo ?? 0;
            vista.alvo = etapa <= Final ? etapas[etapa].portoes[proximo] : Vector3.zero;
            vista.podeReiniciar = PodeReiniciar();
            vista.lider = lider?.Nome ?? "";
            vista.pontosDoLider = lider?.Pontos ?? 0;
        }
    }
}
