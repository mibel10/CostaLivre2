#if UNITY_EDITOR
using System;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaHudValidacao
    {
        internal static void Executar(Action<bool, string> verificar)
        {
            foreach (float area in new[] { 650f, 744f, 810f, 833f, 834f, 1010f, 1400f })
            {
                float inicio = CostaControlesHud.Capa(area, 482, false, false, false, false, true, 5).X;
                verificar(inicio >= 24f && inicio + 326f + 12f <= area - 242f,
                    "Opções não intercepta o seletor de garagem, mesmo em 4:3");
                verificar(CostaControlesHud.Capa(area, 482, false, false, false, false, false, 5).X == (area - 326f) / 2f,
                    "a lista sem seletor permanece centralizada");
            }
            verificar(CostaUi.ProximoTab(-1, 0, 1, true) == -1 &&
                CostaUi.ProximoTab(1, 4, -1, true) == 3 && CostaUi.ProximoTab(3, 4, 1, false) == 0 &&
                CostaUi.ProximoTab(0, 4, -1, false) == 3, "Tab e Shift+Tab percorrem todos os alvos");
            verificar(CostaHudTexto.ClassificarAviso("Couldn't save payment. Retrying…") == CostaHudTexto.TipoAviso.Erro &&
                CostaHudTexto.ClassificarAviso("Não foi possível salvar o pagamento. Tentando de novo…") == CostaHudTexto.TipoAviso.Erro,
                "falha de pagamento tem a mesma prioridade em inglês e português");
            Font fonte = CostaFonteDaInterface.Fonte();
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
            verificar(CostaMarcadorJogador.Angulo(new Vector3(.002f, 1f, .002f), 73f) == 73f &&
                CostaMarcadorJogador.Angulo(new Vector3(float.NaN, 0f, 1f), 73f) == 73f,
                "rumo permanece durante um impacto vertical ou na ausência de direção válida");

            var olharDireita = CostaMarcadorJogador.DirecaoDaCamera(90f, 0f, 19f);
            var olharEsquerda = CostaMarcadorJogador.DirecaoDaCamera(-90f, 0f, 19f);
            var olharNorte = CostaMarcadorJogador.DirecaoDaCamera(0f, 90f, 19f);
            verificar(olharDireita.Ponta.x > 13f && Mathf.Abs(olharDireita.Ponta.y) < .001f &&
                olharEsquerda.Ponta.x < -13f && olharNorte.Ponta.y < -13f && olharNorte.Opacidade > .8f &&
                CostaMarcadorJogador.DirecaoDaCamera(359f, 1f, 19f).Opacidade == 0f &&
                CostaMarcadorJogador.Quadro(0f) != CostaMarcadorJogador.Quadro(90f),
                "olhar independente da seta de rumo, com norte fixo e passagem contínua por 360 graus");

            int lado = CostaMarcadorJogador.Textura;
            verificar(CostaMarcadorJogador.Pixel(lado / 2, lado - 6).a > 0 &&
                CostaMarcadorJogador.Pixel(lado / 2, 5).a == 0 &&
                CostaMarcadorJogador.Pixel(lado / 2, lado / 2).r == CostaMarcadorJogador.Miolo.r,
                "seta aponta para cima, com entalhe e preenchimento");

            verificar(CostaMarcadorJogador.Quadro(0) == 0 &&
                CostaMarcadorJogador.Quadro(90) == 16 &&
                CostaMarcadorJogador.Quadro(180) == 32 &&
                CostaMarcadorJogador.Quadro(-90) == 48 &&
                CostaMarcadorJogador.Quadro(359f) == 0 &&
                CostaMarcadorJogador.Quadro(float.NaN) == 0,
                "atlas preserva os pontos cardeais e a volta de 360 graus");

            System.Span<Vector2> slots = stackalloc Vector2[2];
            int occupied = 0;
            verificar(CostaMap.ReserveMiniIcon(new Vector2(16f, 50f), 13f, slots, ref occupied) &&
                !CostaMap.ReserveMiniIcon(new Vector2(21f, 52f), 13f, slots, ref occupied) &&
                CostaMap.ReserveMiniIcon(new Vector2(40f, 50f), 13f, slots, ref occupied) &&
                !CostaMap.ReserveMiniIcon(new Vector2(90f, 50f), 13f, slots, ref occupied),
                "mapa reserva espaço para alvos prioritários sem sobrepor ícones");
            verificar(CostaHudTexto.NivelRelativo(.8f) == 0 && CostaHudTexto.NivelRelativo(4f) == 1 &&
                CostaHudTexto.NivelRelativo(-4f) == -1, "marcador distingue objetivo acima e abaixo");
            float step = CostaHudMeters.FiltrarVelocidade(10f, 20f, 1f / 60f, false);
            float steady = 10f;
            for (int i = 0; i < 20; i++)
                steady = CostaHudMeters.FiltrarVelocidade(steady, 20f, 1f / 60f, false);
            verificar(step > 10f && step < 13f && steady > 19f &&
                CostaHudMeters.FiltrarVelocidade(.5f, .02f, 1f / 60f, false) == 0f &&
                CostaHudMeters.FiltrarVelocidade(29f, 0f, 0f, true) == 0f,
                "velocímetro responde, converge, zera parado e não herda a marcha de outro carro");
            verificar(CostaHudTexto.ClassificarAviso("Não foi possível salvar") == CostaHudTexto.TipoAviso.Erro &&
                CostaHudTexto.ClassificarAviso("Polícia despistada!") == CostaHudTexto.TipoAviso.Sucesso &&
                CostaHudTexto.ClassificarAviso("Obras temporárias na via") == CostaHudTexto.TipoAviso.Info,
                "avisos de erro, sucesso e informação têm símbolos distintos");

            var celular = new CostaHudLayout(CostaHudLayout.Plataforma.Android,
                new Rect(64, 32, 1152, 608), 1280, 720, 1.3f, 0);
            Rect toque = CostaHudLayout.BotaoDeToque(celular.Safe.Area, celular.AreaDosControles, new Vector2(.99f, .01f), .34f, 720);
            verificar(toque.xMax <= celular.Safe.Area.xMax + .01f && toque.yMin >= 720 - celular.AreaDosControles.yMax &&
                toque.yMax <= 720 - celular.Safe.Area.yMin, "área de toque respeita o recorte e a faixa do HUD");
            verificar(CostaTouch.Visible((int)CostaTouch.Control.Crouch, false, false) &&
                !CostaTouch.Visible((int)CostaTouch.Control.Crouch, true, false) &&
                CostaTouch.Visible((int)CostaTouch.Control.Jump, true, false) &&
                !CostaTouch.Visible((int)CostaTouch.Control.Jump, true, false, passageiro: true) &&
                !CostaTouch.Visible((int)CostaTouch.Control.Fire, true, false, disparoNoVeiculo: false) &&
                CostaTouch.Visible((int)CostaTouch.Control.Use, true, false, passageiro: true),
                "HUD troca controles a pé, no banco do motorista e no banco do passageiro");
            int recarregar = (int)CostaTouch.Control.Reload;
            verificar(CostaTouch.Visible(recarregar, true, false) &&
                CostaTouch.Visible(recarregar, true, false, passageiro: true) &&
                !CostaTouch.Visible(recarregar, true, false, disparoNoVeiculo: false) &&
                !CostaTouch.Visible(recarregar, true, false, navegando: true) &&
                !CostaTouch.Visible(recarregar, true, true),
                "recarga touch disponível no carro, inclusive de carona, mas não no barco ou na tela de resultado");

            verificar(!CostaHudContexto.DeveMostrar(true, true, false, false) &&
                CostaHudContexto.DeveMostrar(true, false, true, false) &&
                CostaHudContexto.DeveMostrar(true, false, false, true) &&
                !CostaHudContexto.DeveMostrar(false, false, true, true),
                "elementos contextuais podem ser fixados sem mudar o HUD de PC");
            verificar(!CostaTouch.VisivelComArmaGuardada(CostaTouch.Control.Fire, true) &&
                !CostaTouch.VisivelComArmaGuardada(CostaTouch.Control.Aim, true) &&
                CostaTouch.VisivelComArmaGuardada(CostaTouch.Control.Fire, false) &&
                CostaTouch.VisivelComArmaGuardada(CostaTouch.Control.Swap, true) &&
                CostaTouch.VisivelComArmaGuardada(CostaTouch.Control.Reload, true) &&
                CostaTouch.VisivelComArmaGuardada(CostaTouch.Control.Use, true),
                "toque mantém acesso à troca de equipamento, ação e comandos de missão");
        }
    }
}
#endif
