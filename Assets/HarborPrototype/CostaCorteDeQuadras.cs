using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Apenas decoração residente. O AABB é a união das malhas REAIS, não os
    // limites nominais da célula: toldos, telhados altos e placas podem atravessá-la.
    internal sealed class CostaCorteDeQuadras<T> where T : class
    {
        internal const int Minimo = 48;
        private const float Borda = 3f, Retencao = 6f;

        internal sealed class Quadra
        {
            internal Setor Pai;
            internal Bounds Caixa;
            internal bool Oculta;
            internal readonly List<T> Itens = new();
        }

        internal sealed class Setor
        {
            internal Bounds Caixa;
            internal int Total;
            internal bool Rejeitado;
            internal readonly Dictionary<(int, int), Quadra> Quadras = new();
        }

        private readonly Dictionary<(int, int), Setor> setores = new();
        private readonly Action<T, bool> ocultar;
        internal int Total { get; private set; }
        internal int Ocultos { get; private set; }
        internal int TestesDeQuadra { get; private set; }

        internal CostaCorteDeQuadras(Action<T, bool> ocultar) => this.ocultar = ocultar;

        // Antes um adesivo de 20 cm desaparecia quase aos pés do jogador e
        // um lote fino de 24 m sobrevivia a centenas de metros. Limite a faixa
        // a FOV 60° / lodBias 1; o LODGroup ainda responde ao zoom e ao preset.
        internal static float Limiar(float original, float tamanho, bool leve)
        {
            if (!(original > 0f) || !float.IsFinite(original)) return 0f;
            if (!(tamanho > 0f) || !float.IsFinite(tamanho)) return original;
            float escala = tamanho * .8660254f;
            return Math.Min(.32f, Math.Clamp(original,
                escala / (leve ? 88f : 138f), escala / (leve ? 28f : 40f)));
        }

        internal Quadra Incluir(T item, Bounds volume)
        {
            if (!Finito(volume.min) || !Finito(volume.max) ||
                !(volume.extents.x >= 0f && volume.extents.y >= 0f && volume.extents.z >= 0f)) return null;
            int x = (int)MathF.Floor(volume.center.x / 24f);
            int z = (int)MathF.Floor(volume.center.z / 24f);
            var chave = (x >> 2, z >> 2);
            if (!setores.TryGetValue(chave, out var setor)) setores.Add(chave, setor = new Setor());
            if (!setor.Quadras.TryGetValue((x, z), out var quadra))
                setor.Quadras.Add((x, z), quadra = new Quadra { Pai = setor });
            if (setor.Total++ == 0) setor.Caixa = volume;
            else setor.Caixa.Encapsulate(volume);
            if (quadra.Itens.Count == 0) quadra.Caixa = volume;
            else quadra.Caixa.Encapsulate(volume);
            // Uma peça nova pode alargar as duas caixas. A próxima câmera
            // reavalia o ramo mesmo que ele já estivesse todo fora de vista.
            setor.Rejeitado = false;
            if (quadra.Oculta) Mudar(quadra, false);
            quadra.Itens.Add(item);
            Total++;
            return quadra;
        }

        internal void Retirar(T item, Quadra quadra)
        {
            if (quadra == null || !quadra.Itens.Remove(item)) return;
            if (quadra.Oculta)
            {
                ocultar(item, false);
                Ocultos--;
            }
            if (quadra.Itens.Count == 0) quadra.Oculta = false;
            // Manter caixa maior é conservador. Reinicie-a quando o último sair.
            quadra.Pai.Total--;
            Total--;
        }

        internal void Limpar()
        {
            Revelar();
            // Ao reconstruir o índice, um pai destruído ainda pode passar
            // por Retirar com a referência da quadra anterior.
            foreach (var setor in setores.Values)
                foreach (var quadra in setor.Quadras.Values) quadra.Itens.Clear();
            setores.Clear();
            Total = TestesDeQuadra = 0;
        }

        internal void Revelar()
        {
            if (Ocultos == 0) return;
            foreach (var setor in setores.Values)
            {
                setor.Rejeitado = false;
                foreach (var quadra in setor.Quadras.Values) Mudar(quadra, false);
            }
        }

        private void Mudar(Quadra quadra, bool estado)
        {
            if (estado == quadra.Oculta || quadra.Itens.Count == 0) return;
            quadra.Oculta = estado;
            Ocultos += (estado ? 1 : -1) * quadra.Itens.Count;
            foreach (var item in quadra.Itens) ocultar(item, estado);
        }

        private static bool Finito(Vector3 v) =>
            float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

        private static bool Validos(Plane[] planos)
        {
            if (planos == null || planos.Length != 6) return false;
            foreach (var p in planos)
                if (!Finito(p.normal) || !float.IsFinite(p.distance) ||
                    Math.Abs(p.normal.sqrMagnitude - 1f) > .01f) return false;
            return true;
        }

        private static bool Fora(in Bounds b, Plane[] planos, float margem)
        {
            var c = b.center;
            var e = b.extents;
            foreach (var plano in planos)
            {
                Vector3 n = plano.normal;
                float r = Math.Abs(n.x) * e.x + Math.Abs(n.y) * e.y + Math.Abs(n.z) * e.z;
                if (Vector3.Dot(n, c) + plano.distance + r < -margem) return true;
            }
            return false;
        }

        internal void Atualizar(Plane[] a, Plane[] b = null)
        {
            TestesDeQuadra = 0;
            if (Total < Minimo || !Validos(a) || b != null && !Validos(b))
            {
                Revelar();
                return;
            }
            foreach (var setor in setores.Values)
            {
                if (setor.Total == 0) continue;
                bool fora = Fora(setor.Caixa, a, Retencao) && (b == null || Fora(setor.Caixa, b, Retencao));
                if (fora && setor.Rejeitado) continue;
                setor.Rejeitado = fora;
                foreach (var quadra in setor.Quadras.Values)
                {
                    if (quadra.Itens.Count == 0) continue;
                    if (!fora) TestesDeQuadra++;
                    float margem = quadra.Oculta ? Borda : Retencao;
                    Mudar(quadra, fora || Fora(quadra.Caixa, a, margem) &&
                        (b == null || Fora(quadra.Caixa, b, margem)));
                }
            }
        }
    }
}
