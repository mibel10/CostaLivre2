using System;

namespace CostaLivre
{
    // Modelo temporal sem objetos da cena: usa a trajetória medida, não a rotação visual
    // da suspensão nem o FPS. Distâncias em metros, velocidades em m/s, ângulos em graus.
    internal struct CostaCameraViaria
    {
        private static float Suave(float a, float b, float valor)
        {
            float t = Math.Clamp((valor - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }
        internal static float Travessia(bool entrando, float t)
        {
            float p = Suave(0f, 1f, t);
            return entrando ? p : 1f - p;
        }

        // O movimento da porta já tem um relógio. Usá-lo evita perder o último
        // quadro da transição a 30 Hz e também respeita entradas online em andamento.
        internal static float Cabine(bool entrando, float t) =>
            entrando ? Suave(.40f, .97f, t) : 1f - Suave(.02f, .94f, t);

        // As duas curvas se sobrepõem: a velocidade é contínua onde a lente
        // dobra para dentro da janela e as extremidades não dão trancos.
        internal static (float janela, float banco) Arco(float imersao)
        {
            // O relógio da porta já é suavizado. Suavizar de novo concentraria
            // quase todo o percurso do braço em poucos quadros a meio caminho.
            float t = Math.Clamp(imersao, 0f, 1f);
            return (t * (2f - t), Suave(.48f, 1f, t));
        }

        internal static float Adaptar(float anterior, float destino, float transicao, float dt)
        {
            if (!float.IsFinite(destino)) destino = 0f;
            if (!float.IsFinite(anterior) || !(transicao > .001f)) return destino;
            // Em vez de escurecer artificialmente a cena no meio da travessia,
            // desacelerar por instantes a troca de referência exterior/interior.
            if (!(dt > 0f)) return anterior;
            float taxa = 6f / Math.Clamp(transicao, .001f, 1f);
            float retencao = (float)Math.Exp(-taxa * Math.Min(dt, .1f));
            return destino + (anterior - destino) * retencao;
        }
    }
}
