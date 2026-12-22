using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaAderecosVivos
    {
        internal enum Tipo { Folha, Tecido, Boia, Placa }

        private sealed class Adereco
        {
            internal Transform objeto;
            internal Quaternion rotacao;
            internal Vector3 posicao;
            internal Tipo tipo;
            internal float fase, resposta;
        }

        private readonly List<Adereco> aderecos = new(24);

        internal void Adicionar(GameObject objeto, Tipo tipo)
        {
            Transform t = objeto.transform;
            Vector3 ponto = t.position;
            aderecos.Add(new Adereco { objeto = t, rotacao = t.localRotation, posicao = t.localPosition,
                tipo = tipo, fase = Mathf.Repeat(ponto.x * 1.43f + ponto.z * 1.87f, 6.283185f) });
        }

        // Três pares fixos de tinta como antes: verde, ipê amarelo e ipê rosa.
        // O ramo conserva a própria família de cor, em vez de lavar todo ipê
        // com o mesmo bege. A rotação varia só no eixo vertical do ramo.
        internal static (Color Copa, Color Ramo, float Giro) CopaTropical(int hash)
        {
            float giro = 45f * ((hash >> 7) & 7);
            if (hash % 6 != 0)
                return (new Color(.17f, .43f, .25f), new Color(.30f, .55f, .28f), giro);
            return ((hash >> 14) & 1) == 0
                ? (new Color(.82f, .58f, .12f), new Color(.97f, .77f, .24f), giro)
                : (new Color(.73f, .29f, .48f), new Color(.91f, .49f, .66f), giro);
        }

        internal static float DerivaDoVento(Vector3 pos) => pos.x * .078f + pos.z * .092f;

        internal static float CampoDeVento(Vector3 pos, float tempo) =>
            CampoDeVento(DerivaDoVento(pos), tempo);

        internal static float CampoDeVento(float deriva, float tempo) =>
            CampoDeVento(deriva, tempo * .53f, tempo * 1.34f);

        internal static float CampoDeVento(float deriva, float faseLenta, float faseRapida)
        {
            // Uma frente lenta cruza vegetação e tecido, com um balanço rápido de menor amplitude.
            float frente = Mathf.Sin(faseLenta - deriva * .32f);
            float rajada = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.55f, .85f, frente));
            return (.35f + .65f * rajada) * (.61f * frente + .39f * Mathf.Sin(faseRapida - deriva));
        }

        internal void Atualizar(Vector3 jogador, Vector3 camera, float rajada,
            Vector3? jogador2 = null, Vector3? camera2 = null)
        {
            float agora = Time.time;
            float faseLenta = agora * .53f, faseRapida = agora * 1.34f, faseVibracao = agora * 3.23f;
            float forca = 1f + 1.6f * Mathf.Clamp01(rajada);
            float dt = Time.deltaTime;
            foreach (Adereco item in aderecos)
            {
                if (item.objeto == null)
                    continue;
                Vector3 ponto = item.objeto.position;
                float distancia2 = (camera - ponto).sqrMagnitude;
                if (camera2 is Vector3 segundaVista)
                    distancia2 = Mathf.Min(distancia2, (segundaVista - ponto).sqrMagnitude);
                if (distancia2 >= 58f * 58f)
                    continue;
                // Fora do alcance só resta dissipar a resposta anterior. O vento continua em movimento.
                float distanciaJogador2 = (jogador - ponto).sqrMagnitude;
                if (jogador2 is Vector3 segundaPessoa)
                    distanciaJogador2 = Mathf.Min(distanciaJogador2, (segundaPessoa - ponto).sqrMagnitude);
                float perto = distanciaJogador2 >= 2.6f * 2.6f ? 0f :
                    Mathf.Clamp01(1f - Mathf.Sqrt(distanciaJogador2) / 2.6f);
                if (perto != 0f || item.resposta != 0f)
                    item.resposta = Mathf.MoveTowards(item.resposta, perto, dt * (perto > item.resposta ? 4f : 1.2f));
                float envelope = distancia2 <= 42f * 42f ? 1f :
                    1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(42f * 42f, 58f * 58f, distancia2));
                float campo = CampoDeVento(DerivaDoVento(ponto), faseLenta, faseRapida);
                float vibracao = Mathf.Sin(faseVibracao + item.fase);
                float vento = envelope * forca * (.76f * campo + .24f * vibracao);
                float giro = item.tipo switch
                {
                    Tipo.Folha => vento * 6f + item.resposta * 13f,
                    Tipo.Tecido => vento * 3.5f + item.resposta * 8f,
                    Tipo.Boia => vento * 5f + item.resposta * 13f,
                    _ => vento * 2.5f + item.resposta * 6f
                };
                item.objeto.localRotation = item.rotacao * Quaternion.Euler(giro * .30f, giro * .23f, giro);
                if (item.tipo == Tipo.Boia)
                    item.objeto.localPosition = item.posicao + Vector3.up * (.07f * vento + .05f * item.resposta);
            }
        }
    }
}
