using UnityEngine;

namespace CostaLivre
{
    internal static class CostaMarcadorJogador
    {
        internal const int Textura = 32;
        internal const int TexturaOlhar = 20;
        internal const int LadoAtlas = 8;
        internal const int Quadros = LadoAtlas * LadoAtlas;
        internal static readonly Color32 Contorno = new(15, 23, 28, 255);
        internal static readonly Color32 Miolo = new(245, 250, 226, 255);

        internal static float Tamanho(float escala) => Mathf.Max(19f, 16f / Mathf.Max(.01f, escala));

        internal static int Quadro(float angulo) => CostaRumo.Indice(angulo, Quadros);

        internal static Rect Recorte(float angulo, bool camera = false)
        {
            var r = CostaRumo.Recorte(Quadro(angulo), LadoAtlas, camera ? TexturaOlhar : Textura);
            return new Rect(r.U, r.V, r.Lado, r.Lado);
        }

        internal static float Angulo(Vector3 frente, float ultimo = 0f) =>
            CostaRumo.Angulo(frente.x, frente.z, ultimo);

        internal static (Vector2 Ponta, Vector2 Esquerda, Vector2 Direita, float Opacidade)
            DirecaoDaCamera(float camera, float jogador, float tamanhoSeta)
        {
            // Na projeção norte para cima, o eixo Z positivo sobe na GUI.
            float theta = camera * Mathf.Deg2Rad;
            var frente = new Vector2(Mathf.Sin(theta), -Mathf.Cos(theta));
            var lado = new Vector2(-frente.y, frente.x);
            float raio = Mathf.Clamp(tamanhoSeta * .78f, 13f, 18f);
            float opacidade = Mathf.SmoothStep(0f, .82f, Mathf.InverseLerp(8f, 27f,
                Mathf.Abs(Mathf.DeltaAngle(jogador, camera))));
            Vector2 baseDoSinal = frente * (raio - 4.5f);
            return (frente * raio, baseDoSinal - lado * 4.2f, baseDoSinal + lado * 4.2f, opacidade);
        }

        internal static Color32 Pixel(int x, int y, float seno = 0f, float cosseno = 1f, bool camera = false)
        {
            var amostra = CostaRumo.Amostra(x, y, camera ? TexturaOlhar : Textura, seno, cosseno, camera);
            Color32 cor = Color32.Lerp(Contorno, camera ? new Color32(110, 235, 255, 255) : Miolo, amostra.Interior);
            cor.a = (byte)Mathf.RoundToInt(amostra.Cobertura * 255f);
            return cor;
        }
    }
}
