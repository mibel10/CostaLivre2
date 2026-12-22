using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaRampas
    {
        private const float Comprimento = 9f, Largura = 3.2f, Cota = 2.25f;
        private static readonly (Vector3 inicio, Vector3 rumo)[] locais =
        {
            (new(-22f, 0f, 184f), Vector3.forward),
            (new(42f, 0f, 37f), Vector3.right),
            (new(31f, 0f, -16f), Vector3.forward),
            (new(68f, 0f, 143f), Vector3.forward),
            (new(-88f, 0f, 73f), Vector3.right)
        };

        // O controlador pergunta pela mesma superfície analítica, mas só precisa
        // testar os locais na faixa Z que a rampa realmente pode ocupar.
        private const float CelulaRampa = 16f;
        private const int PrimeiraCelulaRampa = -2, TotalDeCelulasRampa = 16;
        private static readonly int[] rampasPorCelula = IndexarRampas();

        private static int[] IndexarRampas()
        {
            if (locais.Length > 31) return null;
            var indice = new int[TotalDeCelulasRampa];
            for (int i = 0; i < locais.Length; i++)
            {
                var (inicio, rumo) = locais[i];
                // Se o autor acrescentar uma rampa fora das orientações atuais,
                // mantenha a varredura analítica geral como caminho seguro.
                if (rumo.y != 0f || !(Mathf.Abs(rumo.x) == 1f && rumo.z == 0f ||
                    Mathf.Abs(rumo.z) == 1f && rumo.x == 0f) || !float.IsFinite(inicio.z))
                    return null;
                float fim = inicio.z + rumo.z * Comprimento;
                const float margem = Largura * .5f + .01f;
                int de = Mathf.FloorToInt((Mathf.Min(inicio.z, fim) - margem) / CelulaRampa) - PrimeiraCelulaRampa;
                int ate = Mathf.FloorToInt((Mathf.Max(inicio.z, fim) + margem) / CelulaRampa) - PrimeiraCelulaRampa;
                if ((uint)de >= (uint)indice.Length || (uint)ate >= (uint)indice.Length) return null;
                for (int z = de; z <= ate; z++) indice[z] |= 1 << i;
            }
            return indice;
        }

        internal static Vector3 PrimeiraRampa => locais[0].inicio;

        private readonly GameObject[] objetos;
        private bool visivel = true;
        private CostaRampas(GameObject[] objetos) => this.objetos = objetos;

        internal static CostaRampas Montar(HarborBlockout arte)
        {
            var objetos = new List<GameObject>(locais.Length);
            foreach (var (inicio, rumo) in locais)
            {
                Vector3 subida = rumo * Comprimento + Vector3.up * Cota;
                Quaternion rotacao = Quaternion.LookRotation(subida, Vector3.up);
                Vector3 centro = inicio + subida * .5f - rotacao * Vector3.up * .12f;
                var rampa = arte.Box("Rampa de salto", centro, new(Largura, .24f, subida.magnitude),
                    new Color(.72f, .48f, .22f), solid: true, bake: false);
                rampa.transform.rotation = rotacao;
                // O controlador usa a superfície analítica, e o colisor inclinado
                // continua disponível para personagens sem bloquear as varreduras dos carros.
                rampa.layer = 2;
                objetos.Add(rampa);
            }
            return new CostaRampas(objetos.ToArray());
        }

        internal void Mostrar(bool mostrar)
        {
            if (visivel == mostrar) return;
            visivel = mostrar;
            foreach (var objeto in objetos)
                objeto.SetActive(mostrar);
        }

        internal static bool EhRampa(Collider colisao) => colisao != null && colisao.name == "Rampa de salto";

        internal struct Voo
        {
            internal float Velocidade, AlturaAnterior;
            internal bool NaRampa;
            private float tempoSemAvanco;

            // Um piso elevado pode interromper a queda antes de chegar a Y=0.
            // Preserve o impacto uma única vez, sem acumular gravidade no apoio.
            internal void Colidir(float sinal, ref float impacto)
            {
                if (sinal < 0f) impacto = Mathf.Max(impacto, -Velocidade);
                this = default;
            }

            internal float Passo(Vector3 posicao, float dt, out float impacto)
            {
                impacto = 0f;
                if (dt <= 0f) return posicao.y;
                if (Altura(posicao, out float altura) && (NaRampa || posicao.y <= altura + .12f))
                {
                    // Medir a inclinação no intervalo entre posições distintas.
                    // Um tick do host sem pacote não equivale a frear na rampa.
                    tempoSemAvanco += dt;
                    if (!NaRampa || altura != AlturaAnterior)
                    {
                        Velocidade = NaRampa ? Mathf.Clamp((altura - AlturaAnterior) / tempoSemAvanco, -4f, 12f) : 0f;
                        tempoSemAvanco = 0f;
                    }
                    else if (tempoSemAvanco >= .20f)
                    {
                        Velocidade = 0f;
                        tempoSemAvanco = 0f;
                    }
                    AlturaAnterior = altura;
                    NaRampa = true;
                    return altura;
                }
                if (NaRampa || posicao.y > .001f || Velocidade > 0f)
                {
                    NaRampa = false;
                    tempoSemAvanco = 0f;
                    AlturaAnterior = 0f;
                    Velocidade -= 13.5f * dt;
                    float y = posicao.y + Velocidade * dt;
                    if (y > 0f) return y;
                    impacto = Mathf.Max(0f, -Velocidade);
                    Velocidade = 0f;
                }
                return 0f;
            }
        }

        internal static bool Altura(Vector3 posicao, out float altura)
        {
            int mascara = -1;
            if (rampasPorCelula != null && float.IsFinite(posicao.x) && float.IsFinite(posicao.y) &&
                float.IsFinite(posicao.z))
            {
                const float primeira = PrimeiraCelulaRampa * CelulaRampa;
                if (posicao.z < primeira || posicao.z >= primeira + TotalDeCelulasRampa * CelulaRampa)
                {
                    altura = 0f;
                    return false;
                }
                mascara = rampasPorCelula[Mathf.FloorToInt(posicao.z / CelulaRampa) - PrimeiraCelulaRampa];
                if (mascara == 0)
                {
                    altura = 0f;
                    return false;
                }
            }
            for (int i = 0; i < locais.Length; i++)
            {
                if (mascara != -1 && (mascara & (1 << i)) == 0) continue;
                var (inicio, rumo) = locais[i];
                Vector3 delta = posicao - inicio;
                float comprimento = Vector3.Dot(delta, rumo);
                if (comprimento < 0f || comprimento > Comprimento ||
                    Mathf.Abs(Vector3.Dot(delta, Vector3.Cross(Vector3.up, rumo))) > Largura * .5f)
                    continue;
                altura = comprimento / Comprimento * Cota;
                return true;
            }
            altura = 0f;
            return false;
        }
    }
}
