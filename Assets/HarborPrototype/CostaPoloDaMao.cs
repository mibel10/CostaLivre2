using System;
using UnityEngine;

namespace CostaLivre
{
    // Direção de dobra no referencial do ator. No cone em torno do alvo
    // singular, preservar o lado do cotovelo evita trocar de hemisfério.
    internal struct CostaPoloDaMao
    {
        private Vector3 polo;
        private double instante;
        private uint amostra;
        private bool temPolo;

        internal static bool Finito(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
            !float.IsNaN(v.y) && !float.IsInfinity(v.y) &&
            !float.IsNaN(v.z) && !float.IsInfinity(v.z);

        internal Vector3 Amostrar(Vector3 alvo, Vector3 preferido, Vector3 cotovelo, double agora, uint pose)
        {
            if (!Finito(alvo) || !Finito(preferido) || !Finito(cotovelo) ||
                double.IsNaN(agora) || double.IsInfinity(agora) ||
                !(alvo.sqrMagnitude > 1e-5f && alvo.sqrMagnitude < 1e8f)) return Vector3.zero;

            Vector3 eixo = alvo.normalized;
            double intervalo = agora - instante;
            bool continuo = temPolo && intervalo >= 0d && intervalo <= .2d;
            Vector3 anterior = continuo ? Plano(polo, eixo).normalized : Vector3.zero;
            if (anterior.sqrMagnitude < .5f)
            {
                anterior = Plano(cotovelo, eixo).normalized;
                if (anterior.sqrMagnitude < .5f)
                    anterior = Plano(Mathf.Abs(eixo.z) < .8f ? Vector3.forward : Vector3.right, eixo).normalized;
            }
            if (continuo && pose == amostra) return anterior;

            Vector3 desejado = Plano(preferido.normalized, eixo);
            if (desejado.sqrMagnitude < .012f) desejado = anterior;
            else desejado.Normalize();

            if (continuo)
            {
                float limite = (float)Math.Min(intervalo, .05d) * 9f;
                float cosseno = Mathf.Clamp(Vector3.Dot(anterior, desejado), -1f, 1f);
                float angulo = Mathf.Acos(cosseno);
                if (angulo > limite)
                {
                    Vector3 tangente = desejado - anterior * cosseno;
                    if (tangente.sqrMagnitude < 1e-6f) tangente = Vector3.Cross(eixo, anterior);
                    desejado = (anterior * Mathf.Cos(limite) + tangente.normalized * Mathf.Sin(limite)).normalized;
                }
            }
            polo = desejado;
            amostra = pose;
            instante = agora;
            temPolo = true;
            return desejado;
        }

        private static Vector3 Plano(Vector3 v, Vector3 eixo) => v - eixo * Vector3.Dot(v, eixo);
    }
}
