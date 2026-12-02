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
            aderecos.Add(new Adereco { objeto = t, rotacao = t.localRotation, posicao = t.localPosition,
                tipo = tipo, fase = aderecos.Count * 1.27f });
        }

        internal void Atualizar(Vector3 jogador, Vector3 camera, float rajada)
        {
            float agora = Time.time;
            foreach (Adereco item in aderecos)
            {
                Vector3 ponto = item.objeto.position;
                if ((camera - ponto).sqrMagnitude > 56f * 56f)
                    continue;
                float perto = Mathf.Clamp01(1f - (jogador - ponto).magnitude / 2.6f);
                item.resposta = Mathf.MoveTowards(item.resposta, perto, Time.deltaTime * (perto > item.resposta ? 4f : 1.2f));
                float vento = Mathf.Sin(agora * 1.8f + item.fase) * (1f + 1.6f * rajada);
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
