using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // Marquises combinadas no batching não têm collider individual.
        private readonly List<Bounds> tetosDeChuva = new(96);

        internal void MarcarAbrigo(Vector3 centro, float largura, float fundo)
        {
            tetosDeChuva.Add(new Bounds(centro, new Vector3(largura, 0, fundo)));
        }

        internal static Vector4 Planta(Bounds teto) =>
            new(teto.min.x, teto.min.z, teto.max.x, teto.max.z);

        private struct ConsultaDeAbrigo
        {
            internal bool Valida, Coberto;
            internal int Quantidade;
            internal Vector3 Jogador;
            internal Vector2 OlhoXZ;
            internal Bounds Primeiro, Segundo;

            internal bool Confere(int quantidade, Vector3 jogador, Vector2 olho) =>
                Valida && Quantidade == quantidade && Jogador.Equals(jogador) && OlhoXZ.Equals(olho);
        }

        private ConsultaDeAbrigo abrigoRecente, abrigoAnterior;

        internal bool AbrigosDaRua(Vector3 jogador, Vector3 olho, out Bounds primeiro, out Bounds segundo)
        {
            // Só a seleção geométrica dos tetos estáticos é estável. O raycast
            // de objetos móveis que o clima faz depois continua independente.
            var plano = new Vector2(olho.x, olho.z);
            int quantidade = tetosDeChuva.Count;
            if (!abrigoRecente.Confere(quantidade, jogador, plano))
            {
                if (abrigoAnterior.Confere(quantidade, jogador, plano))
                    (abrigoRecente, abrigoAnterior) = (abrigoAnterior, abrigoRecente);
                else
                {
                    bool coberto = AbrigosProximos(tetosDeChuva, jogador, olho, out Bounds a, out Bounds b);
                    abrigoAnterior = abrigoRecente;
                    abrigoRecente = new ConsultaDeAbrigo
                    {
                        Valida = true, Quantidade = quantidade, Jogador = jogador, OlhoXZ = plano,
                        Coberto = coberto, Primeiro = a, Segundo = b
                    };
                }
            }
            primeiro = abrigoRecente.Primeiro;
            segundo = abrigoRecente.Segundo;
            return abrigoRecente.Coberto;
        }

        private static bool AbrigosProximos(List<Bounds> tetosDeChuva, Vector3 jogador, Vector3 olho,
            out Bounds primeiro, out Bounds segundo)
        {
            primeiro = segundo = default;
            bool coberto = false;
            float melhor = 21f*21f, seguinte = melhor;
            for (int i = 0; i < tetosDeChuva.Count; i++)
            {
                var teto = tetosDeChuva[i];
                Vector3 p = teto.center;
                Vector3 meio = teto.extents;
                bool abriga = jogador.y < p.y && Mathf.Abs(jogador.x - p.x) <= meio.x &&
                    Mathf.Abs(jogador.z - p.z) <= meio.z;
                coberto |= abriga;
                float dx = Mathf.Max(0f, Mathf.Abs(olho.x - p.x) - meio.x);
                float dz = Mathf.Max(0f, Mathf.Abs(olho.z - p.z) - meio.z);
                float d = abriga ? -1f : dx * dx + dz * dz;
                if (d >= seguinte) continue;
                if (d < melhor)
                {
                    seguinte = melhor;
                    segundo = primeiro;
                    melhor = d;
                    primeiro = teto;
                }
                else { seguinte = d; segundo = teto; }
            }
            return coberto;
        }
    }

    internal sealed partial class CostaVehicle
    {
        private static readonly int CabineDaChuva = Shader.PropertyToID("_CostaCabine");
        private static readonly int TetoDaChuva = Shader.PropertyToID("_CostaTetoCabine");
        private static readonly int ChuvaLocal = Shader.PropertyToID("_CostaChuvaLocal");

        // Cintura e teto dos perfis CLV1 (meia largura, altura, coluna de trás e da frente).
        internal static void AbrigarCabine(Material material, CostaVehicle carro,
            ref CostaClimaVisual.ValorVisual<Vector4> baseMemo, ref CostaClimaVisual.ValorVisual<Vector4> tetoMemo,
            ref CostaClimaVisual.ValorVisual<Matrix4x4> matrizMemo)
        {
            if (carro == null || carro.IsBike)
            {
                if (baseMemo.Mudou(Vector4.zero)) material.SetVector(CabineDaChuva, Vector4.zero);
                return;
            }
            (Vector4 baseDoVidro, Vector4 teto) = carro.style switch
            {
                Style.Kombi => (new Vector4(.96f,1.22f,-2.075f,1.986f), new Vector4(.83f,1.971f,-1.945f,1.64f)),
                Style.Duna => (new Vector4(.96f,1.10f,-.695f,1.068f), new Vector4(.80f,1.73f,-.548f,.453f)),
                Style.Serra => (new Vector4(.98f,1.14f,-1.98f,1.28f), new Vector4(.82f,1.73f,-1.62f,.50f)),
                Style.Compact => (new Vector4(.94f,.92f,-1.979f,1.14f), new Vector4(.72f,1.48f,-1.63f,.198f)),
                Style.Brasa => (new Vector4(.94f,.92f,-1.99f,1.16f), new Vector4(.72f,1.49f,-1.62f,.22f)),
                Style.Executive => (new Vector4(.95f,.94f,-1.73f,.985f), new Vector4(.684f,1.45f,-1.015f,.205f)),
                Style.Vila => (new Vector4(.94f,.93f,-1.66f,1.08f), new Vector4(.69f,1.45f,-1.06f,.20f)),
                Style.Vento => (new Vector4(.94f,.80f,-1.745f,1.349f), new Vector4(.597f,1.158f,-.745f,.147f)),
                Style.Samba => (new Vector4(.94f,.90f,-1.853f,.904f), new Vector4(.64f,1.385f,-.94f,.091f)),
                Style.Arraia => (new Vector4(.94f,.76f,-1.34f,1.125f), new Vector4(.59f,1.185f,-.63f,.11f)),
                Style.Lince => (new Vector4(.93f,.88f,-1.88f,1.18f), new Vector4(.66f,1.36f,-1.45f,.22f)),
                _ when carro.IsSportsBody => (new Vector4(.95f,.80f,-1.64f,1.11f), new Vector4(.61f,1.25f,-.78f,.16f)),
                _ => (new Vector4(.94f,.94f,-1.54f,1.105f), new Vector4(.70f,1.458f,-.91f,.255f))
            };
            Matrix4x4 matriz = carro.shell.worldToLocalMatrix;
            if (matrizMemo.Mudou(matriz)) material.SetMatrix(ChuvaLocal, matriz);
            if (baseMemo.Mudou(baseDoVidro)) material.SetVector(CabineDaChuva, baseDoVidro);
            if (tetoMemo.Mudou(teto)) material.SetVector(TetoDaChuva, teto);
        }
    }
}
