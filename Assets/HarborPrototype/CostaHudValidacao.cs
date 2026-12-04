#if UNITY_EDITOR
using System;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaHudValidacao
    {
        internal static void Executar(Action<bool, string> verificar)
        {
            Font fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var linha = new GUIStyle
            {
                font = fonte, fontSize = 12, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip,
                padding = new RectOffset()
            };
            var multilinha = new GUIStyle(linha) { wordWrap = true };
            var resolucoes = new[] { (640, 360), (1024, 720), (1024, 768), (1280, 680), (1280, 720),
                (1440, 900), (1920, 1080), (2560, 1080) };
            var textos = new[]
            {
                "Chegue ao galpão do cais",
                "Chegue ao galpão do cais e procure o contêiner ao lado da oficina sem alertar os guardas.",
                "★★☆☆☆   PROCURADO", "BUSCA · sedã · 9s", CostaHudTexto.Distancia(118),
                "› " + CostaHudTexto.Distancia(123456)
            };
            foreach (CostaHudLayout.Plataforma perfil in Enum.GetValues(typeof(CostaHudLayout.Plataforma)))
                foreach (var (largura, altura) in resolucoes)
                    foreach (float escalaPreferida in new[] { .8f, 1f, 1.3f })
                    {
                        var layout = new CostaHudLayout(perfil, new Rect(0f, 0f, largura, altura),
                            largura, altura, escalaPreferida, perfil == CostaHudLayout.Plataforma.Xbox ? 4 : 0);
                        float escala = layout.Safe.Scale;
                        float w = layout.Safe.Width;
                        for (int i = 0; i < textos.Length; i++)
                        {
                            var conteudo = new GUIContent(textos[i]);
                            float limite = i < 2 ? layout.Android ? layout.LarguraCentral : Mathf.Min(w - 354f, 560f) :
                                i == 2 ? layout.Android ? CostaHudLayout.LarguraMedidor : Mathf.Min(290f, w * .34f) : w - 36f;
                            bool distancia = i >= 4;
                            var caixa = CostaHudTexto.Medir(linha, distancia ? null : multilinha, conteudo, limite, 24f, escala);
                            Rect interior = caixa.Interior(0, 0);
                            float textoMedido = caixa.Quebrar ? multilinha.CalcHeight(conteudo, interior.width) : linha.CalcSize(conteudo).y;
                            bool cabe = caixa.Largura <= limite && interior.height >= textoMedido &&
                                (caixa.Quebrar || interior.width >= linha.CalcSize(conteudo).x);
                            verificar(cabe && (!distancia || !caixa.Quebrar && conteudo.text.Contains("\u00a0")),
                                $"HUD {perfil} {largura}x{altura}, escala {escalaPreferida}: {i}");
                        }
                        float pixelsMapa = layout.MiniMapa(1f).width * escala;
                        float pixelsSeta = CostaMarcadorJogador.Tamanho(escala) * escala;
                        verificar(pixelsSeta >= 13.99f && pixelsSeta < pixelsMapa * .22f, "seta legível sem cobrir o minimapa");
                    }

            verificar(Mathf.Abs(CostaMarcadorJogador.Angulo(Vector3.forward)) < .01f &&
                Mathf.Abs(CostaMarcadorJogador.Angulo(Vector3.right) - 90f) < .01f &&
                Mathf.Abs(CostaMarcadorJogador.Angulo(Vector3.back) - 180f) < .01f &&
                Mathf.Abs(CostaMarcadorJogador.Angulo(Vector3.left) + 90f) < .01f, "seta para os pontos cardeais");
            int lado = CostaMarcadorJogador.Textura;
            verificar(CostaMarcadorJogador.Pixel(lado / 2, lado - 6).a > 0 &&
                CostaMarcadorJogador.Pixel(lado / 2, 5).a == 0 &&
                CostaMarcadorJogador.Pixel(lado / 2, lado / 2).r == CostaMarcadorJogador.Miolo.r,
                "seta aponta para cima, com entalhe e preenchimento");
        }
    }
}
#endif
