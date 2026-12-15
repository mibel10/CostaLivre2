using System;
using UnityEngine;

namespace CostaLivre
{
    // Só afeta a pose. A altura do controlador, o solo de gameplay e a fase
    // do passo continuam sendo definidos por movimento/animação.
    internal struct CostaContatoDoPe
    {
        internal bool Ancorado { get; private set; }
        internal float Pressao { get; private set; }
        internal float Peso { get; private set; }
        internal Vector3 Normal { get; private set; }
        private float altura;

        internal static bool PisoValido(Vector3 normal) =>
            normal.y >= .67f && normal.sqrMagnitude is >= .99f and <= 1.01f;

        // O raio passa no XZ do tornozelo. Para manter 77 mm de distância
        // perpendicular do plano, subir 77/ny mm, não 77*ny mm.
        internal static float Folga(float alturaSobrePiso, float ny) => alturaSobrePiso - .077f / ny;

        private static float Suave(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }

        // O ponto anterior já foi transformado pelo piso móvel. Conferir a
        // distância ao plano também rejeita degraus dentro do MESMO collider.
        private static bool Projetar(ref Vector3 delta, Vector3 normal)
        {
            float raio2 = delta.x * delta.x + delta.z * delta.z;
            float y = -(delta.x * normal.x + delta.z * normal.z) / normal.y;
            if (!(raio2 < .27f * .27f && Math.Abs(delta.y - y) < .045f && Math.Abs(y) < .17f))
                return false;
            delta.y = y;
            // Antes de descartar a âncora, devolver o pé à curva. Não mover
            // a própria âncora a cada quadro: isso acumulava deriva em rampas.
            delta *= 1f - Suave((delta.sqrMagnitude - .135f * .135f) / (.27f * .27f - .135f * .135f));
            return true;
        }

        // apoio = janela da passada; fixar = permissão para prender XZ.
        // Durante o voo só a penetração vertical recebe correção.
        internal Vector3 Resolver(float folga, Vector3 normal, float apoio, bool corrida,
            bool fixar, bool pouso, float resposta, bool mesmoPiso, Vector3 delta, out bool capturar)
        {
            capturar = false;
            if (!PisoValido(normal) || !(folga is >= -.5f and <= .5f && apoio is >= 0f and <= 1f &&
                resposta is >= 0f and <= 1f))
            {
                this = default;
                return default;
            }
            float inicio = corrida ? .126f : .055f;
            float fim = corrida ? .204f : .14f;
            bool manter = Ancorado && mesmoPiso && fixar && apoio > 0f && folga < fim &&
                Vector3.Dot(normal, Normal) >= .86f && Projetar(ref delta, normal);
            if (!manter)
            {
                delta = default;
                capturar = fixar && apoio > 0f && folga <= inicio;
            }
            Ancorado = manter || capturar;
            Pressao = pouso ? 1f : Ancorado ? apoio * (1f - Suave((folga - inicio) / (fim - inicio))) : 0f;
            float influencia = apoio * (1f - Suave((folga - .025f) / .145f));
            float anterior = Peso;
            Peso = Math.Max(Pressao, Math.Min(apoio, Peso + (influencia - Peso) * resposta));
            Normal = anterior < .025f ? normal : Vector3.Lerp(Normal, normal, resposta).normalized;
            float alvo = Math.Min(.27f, Math.Max(-.18f, -folga));
            float t = Math.Max(resposta, Pressao);
            altura = anterior < .025f || t >= 1f ? alvo : altura + (alvo - altura) * t;
            Vector3 ajuste = delta * Pressao;
            // Se a correção vertical não alcança o plano, também limitar o
            // trecho horizontal. Não arrastar a sola para dentro da rampa.
            float y = Math.Min(.27f, Math.Max(alvo, altura * Peso));
            if (alvo <= 0f) y = Math.Min(0f, y);
            if (ajuste.y > .27f - y) ajuste *= (.27f - y) / ajuste.y;
            else if (ajuste.y < -.18f - y) ajuste *= (-.18f - y) / ajuste.y;
            ajuste.y += y;
            return ajuste;
        }
    }
}
