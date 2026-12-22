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
        private const int TodosOsPlanos = (1 << 6) - 1;

        internal sealed class Quadra
        {
            internal Setor Pai;
            internal (int X, int Z) Chave;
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
        // Só o catálogo residente participa do corte. Reutilize alguns recipientes
        // vazios nas bordas do streaming sem reter uma lista por rua já visitada.
        private const int MaxSetoresLivres = 8, MaxQuadrasLivres = 32;
        private readonly Stack<Setor> setoresLivres = new(MaxSetoresLivres);
        private readonly Stack<Quadra> quadrasLivres = new(MaxQuadrasLivres);

        // Mantenha a equação e os módulos juntos. A normal muda com a
        // câmera, não com cada caixa sobre a qual se projeta o teste.
        private struct PlanoDeCorte
        {
            internal Vector3 Normal, Absoluta;
            internal float Distancia;
        }
        private readonly PlanoDeCorte[] ultimaA = new PlanoDeCorte[6], ultimaB = new PlanoDeCorte[6];
        private bool corteValido, ultimaDupla;
        private readonly Action<T, bool> ocultar;
        internal int Total { get; private set; }
        internal int Ocultos { get; private set; }
        internal int TestesDeQuadra { get; private set; }

#if COSTA_BANCO_FRUSTUM
        internal int TestesDePlano { get; private set; }
        internal bool SemMascaraParaBanco { get; set; }
#endif

        [System.Diagnostics.Conditional("COSTA_BANCO_FRUSTUM")]
        private void ContarPlano()
        {
#if COSTA_BANCO_FRUSTUM
            TestesDePlano++;
#endif
        }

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

        // Uma única face de um sólido opaco precisa cobrir a caixa inteira.
        // Se os oito raios dos cantos atravessam a mesma face, o volume
        // convexo entre eles também fica escondido. Nunca somar paredes.
        internal readonly struct Oclusor
        {
            internal readonly Vector3 Olho;
            internal readonly Bounds Interior;
            private readonly Vector3 min, max;
            internal Oclusor(Vector3 olho, Bounds interior)
            {
                Olho = olho;
                Interior = interior;
                min = interior.min;
                max = interior.max;
            }

            internal bool Igual(in Oclusor outro) => Olho.Equals(outro.Olho) && Interior.Equals(outro.Interior);

            internal bool Cobre(in Vector3 a, in Vector3 b)
            {
                if (!(Math.Abs(a.x - Olho.x) <= 310 && Math.Abs(a.y - Olho.y) <= 310 &&
                    Math.Abs(a.z - Olho.z) <= 310)) return false;
                if (Olho.z < min.z && a.z > max.z || Olho.z > max.z && b.z < min.z)
                    return Projeta(Olho.z, Olho.x, Olho.y, min.z, max.z, a.z, b.z,
                        a.x, b.x, a.y, b.y, min.x, max.x, min.y, max.y);
                if (Olho.x < min.x && a.x > max.x || Olho.x > max.x && b.x < min.x)
                    return Projeta(Olho.x, Olho.y, Olho.z, min.x, max.x, a.x, b.x,
                        a.y, b.y, a.z, b.z, min.y, max.y, min.z, max.z);
                if (Olho.y < min.y && a.y > max.y || Olho.y > max.y && b.y < min.y)
                    return Projeta(Olho.y, Olho.x, Olho.z, min.y, max.y, a.y, b.y,
                        a.x, b.x, a.z, b.z, min.x, max.x, min.z, max.z);
                return false;
            }

            private static bool Projeta(double olho, double u, double v, double paredeMin, double paredeMax,
                double perto, double longe, double u0, double u1, double v0, double v1,
                double minU, double maxU, double minV, double maxV)
            {
                double face = (olho < paredeMin ? paredeMin : paredeMax) - olho;
                double t0 = face / (perto - olho), t1 = face / (longe - olho);
                return Confere(t0) && Confere(t1);

                bool Confere(double t) => t > 0 && t < 1 &&
                    u + (u0 - u) * t > minU && u + (u1 - u) * t < maxU &&
                    v + (v0 - v) * t > minV && v + (v1 - v) * t < maxV;
            }
        }

        internal const int MaxOclusoresPorVista = 4;
        private readonly Oclusor[] oclusoresA = new Oclusor[MaxOclusoresPorVista], oclusoresB = new Oclusor[MaxOclusoresPorVista];
        private int totalA, totalB;

        private static bool MesmosOclusores(ReadOnlySpan<Oclusor> atual, Oclusor[] anterior, int total)
        {
            if (atual.Length != total) return false;
            for (int i = 0; i < total; i++)
                if (!atual[i].Igual(anterior[i])) return false;
            return true;
        }

        private static bool Escondido(in Bounds caixa, ReadOnlySpan<Oclusor> por)
        {
            if (por.IsEmpty) return false;
            // Todas as superfícies certificam contra os mesmos extremos da caixa.
            Vector3 a = caixa.min, b = caixa.max;
            foreach (ref readonly var oclusor in por)
                if (oclusor.Cobre(a, b)) return true;
            return false;
        }

        internal Quadra Incluir(T item, Bounds volume)
        {
            if (!Finito(volume.min) || !Finito(volume.max) ||
                !(volume.extents.x >= 0f && volume.extents.y >= 0f && volume.extents.z >= 0f)) return null;
            int x = (int)MathF.Floor(volume.center.x / 24f);
            int z = (int)MathF.Floor(volume.center.z / 24f);
            var chave = (x >> 2, z >> 2);
            corteValido = false;
            if (!setores.TryGetValue(chave, out var setor))
                setores.Add(chave, setor = setoresLivres.Count > 0 ? setoresLivres.Pop() : new Setor());
            if (!setor.Quadras.TryGetValue((x, z), out var quadra))
            {
                quadra = quadrasLivres.Count > 0 ? quadrasLivres.Pop() : new Quadra();
                quadra.Pai = setor;
                quadra.Chave = (x, z);
                setor.Quadras.Add(quadra.Chave, quadra);
            }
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
            corteValido = false;
            if (quadra.Oculta)
            {
                ocultar(item, false);
                Ocultos--;
            }
            Setor setor = quadra.Pai;
            setor.Total--;
            Total--;
            // Uma caixa maior continua conservadora até o último lote sair.
            if (quadra.Itens.Count != 0) return;
            var chave = quadra.Chave;
            setor.Quadras.Remove(chave);
            quadra.Oculta = false;
            quadra.Pai = null;
            if (quadrasLivres.Count < MaxQuadrasLivres && quadra.Itens.Capacity <= 64)
                quadrasLivres.Push(quadra);
            if (setor.Total != 0) return;
            setores.Remove((chave.X >> 2, chave.Z >> 2));
            if (setoresLivres.Count < MaxSetoresLivres) setoresLivres.Push(setor);
        }

        internal void Limpar()
        {
            Revelar();
            // Ao reconstruir o índice, um pai destruído ainda pode passar
            // por Retirar com a referência da quadra anterior.
            foreach (var setor in setores.Values)
                foreach (var quadra in setor.Quadras.Values) quadra.Itens.Clear();
            setores.Clear();
            setoresLivres.Clear();
            quadrasLivres.Clear();
            Total = TestesDeQuadra = 0;
        }

        internal void Revelar()
        {
            corteValido = false;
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

        private static bool Preparar(Plane[] planos, PlanoDeCorte[] destino)
        {
            if (planos == null || planos.Length != 6) return false;
            for (int i = 0; i < planos.Length; i++)
            {
                Plane plano = planos[i];
                var n = plano.normal;
                float d = plano.distance;
                // A soma dos quadrados também é não finita quando qualquer
                // componente da normal é NaN ou infinita.
                float modulo2 = n.sqrMagnitude;
                if (!float.IsFinite(d) || !float.IsFinite(modulo2) || Math.Abs(modulo2 - 1f) > .01f)
                    return false;
                ref PlanoDeCorte copia = ref destino[i];
                copia.Normal = n;
                copia.Distancia = d;
                copia.Absoluta = new Vector3(Math.Abs(n.x), Math.Abs(n.y), Math.Abs(n.z));
            }
            return true;
        }

        // As duas câmeras reutilizam os mesmos arrays. Não compare as referências
        // nem use a igualdade aproximada de Vector3 nas bordas do campo de visão.
        private static bool MesmaVista(Plane[] atual, PlanoDeCorte[] anterior)
        {
            if (atual == null || atual.Length != 6) return false;
            for (int i = 0; i < 6; i++)
            {
                var a = atual[i].normal;
                var b = anterior[i].Normal;
                if (a.x != b.x || a.y != b.y || a.z != b.z || atual[i].distance != anterior[i].Distancia)
                    return false;
            }
            return true;
        }

        private bool Fora(in Bounds b, PlanoDeCorte[] planos, float margem, int mascara)
        {
            if (mascara == 0) return false;
            var c = b.center;
            var e = b.extents;
            for (int i = 0; mascara != 0; ++i, mascara >>= 1)
            {
                if ((mascara & 1) == 0) continue;
                ref readonly PlanoDeCorte plano = ref planos[i];
                Vector3 n = plano.Absoluta;
                float r = n.x * e.x + n.y * e.y + n.z * e.z;
                ContarPlano();
                if (Vector3.Dot(plano.Normal, c) + plano.Distancia + r < -margem) return true;
            }
            return false;
        }

        private bool ExaminarSetor(in Bounds b, PlanoDeCorte[] planos, out int mascara)
        {
            mascara = TodosOsPlanos;
#if COSTA_BANCO_FRUSTUM
            if (SemMascaraParaBanco) return Fora(b, planos, Retencao, mascara);
#endif
            var c = b.center;
            var e = b.extents;
            // Em caixas fora da escala das cidades, use a prova original de
            // cada quadra: não supor precisão dos float em coordenadas gigantes.
            if (Math.Abs(c.x) + e.x >= 16384f || Math.Abs(c.y) + e.y >= 16384f ||
                Math.Abs(c.z) + e.z >= 16384f)
                return Fora(b, planos, Retencao, mascara);
            for (int i = 0; i < planos.Length; ++i)
            {
                ref readonly PlanoDeCorte plano = ref planos[i];
                Vector3 n = plano.Absoluta;
                float r = n.x * e.x + n.y * e.y + n.z * e.z;
                float d = Vector3.Dot(plano.Normal, c) + plano.Distancia;
                ContarPlano();
                if (d + r < -Retencao)
                {
                    // Sem usado para a prova dos irmãos na outra vista;
                    // preserve a prova por quadra, sem novos atalhos nessas bordas.
                    mascara = TodosOsPlanos;
                    return true;
                }
                // O canto mais próximo do exterior da faixa já está dentro
                // até com a margem MENOR da histerese. 5 cm de segurança
                // para os arredondamentos da união AABB (mapa < 16 km).
                if (d - r > -Borda + .05f) mascara &= ~(1 << i);
            }
            return false;
        }

        private bool Rejeitar(in Bounds caixa, float margem, bool dupla, int planosA, int planosB,
            ReadOnlySpan<Oclusor> a, ReadOnlySpan<Oclusor> b) =>
            (Fora(caixa, ultimaA, margem, planosA) || Escondido(caixa, a)) &&
            (!dupla || Fora(caixa, ultimaB, margem, planosB) || Escondido(caixa, b));

        internal void Atualizar(Plane[] a, Plane[] b = null,
            ReadOnlySpan<Oclusor> barreirasA = default, ReadOnlySpan<Oclusor> barreirasB = default)
        {
            TestesDeQuadra = 0;
#if COSTA_BANCO_FRUSTUM
            TestesDePlano = 0;
#endif
            if (barreirasA.Length > MaxOclusoresPorVista) barreirasA = default;
            if (b == null || barreirasB.Length > MaxOclusoresPorVista) barreirasB = default;
            if (corteValido && ultimaDupla == (b != null) && MesmaVista(a, ultimaA) &&
                (b == null || MesmaVista(b, ultimaB)) &&
                MesmosOclusores(barreirasA, oclusoresA, totalA) &&
                MesmosOclusores(barreirasB, oclusoresB, totalB)) return;
            // Preparar escreve na própria cópia. Só a publique quando o corte
            // inteiro terminar, inclusive se a segunda câmera for inválida.
            corteValido = false;
            if (Total < Minimo || !Preparar(a, ultimaA) || b != null && !Preparar(b, ultimaB))
            {
                Revelar();
                return;
            }
            foreach (var setor in setores.Values)
            {
                if (setor.Total == 0) continue;
                int planosB = TodosOsPlanos;
                bool foraA = ExaminarSetor(setor.Caixa, ultimaA, out int planosA) ||
                    Escondido(setor.Caixa, barreirasA);
                bool foraB = false;
                if (b != null
#if COSTA_BANCO_FRUSTUM
                    && (!SemMascaraParaBanco || foraA)
#endif
                    )
                {
                    bool frustumB = ExaminarSetor(setor.Caixa, ultimaB, out planosB);
                    foraB = foraA && (frustumB || Escondido(setor.Caixa, barreirasB));
                }
                bool fora = foraA && (b == null || foraB);
                if (fora && setor.Rejeitado) continue;
                setor.Rejeitado = fora;
                foreach (var quadra in setor.Quadras.Values)
                {
                    if (quadra.Itens.Count == 0) continue;
                    if (!fora)
                    {
                        TestesDeQuadra++;
                        // Uma quadra visível usa a mesma margem do setor.
                        // Uma remoção pode ter deixado a caixa do pai maior:
                        // exija igualdade exata, não a aproximação de ==.
                        if (!quadra.Oculta && quadra.Itens.Count == setor.Total &&
                            quadra.Caixa.Equals(setor.Caixa)) continue;
                    }
                    float margem = quadra.Oculta ? Borda : Retencao;
                    Mudar(quadra, fora || Rejeitar(quadra.Caixa, margem, b != null, planosA, planosB, barreirasA, barreirasB));
                }
            }
            barreirasA.CopyTo(oclusoresA);
            barreirasB.CopyTo(oclusoresB);
            totalA = barreirasA.Length;
            totalB = barreirasB.Length;
            ultimaDupla = b != null;
            corteValido = true;
        }
    }
}
