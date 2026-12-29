using System;

namespace CostaLivre
{
    // Resposta espacial: a cadência do toque não altera o curso do analógico.
    internal static class CostaControlesHud
    {
        // Margem externa inclui a legenda inteira e a animação de bob.
        internal static bool RotuloPodeTocarTela(float x,float y,float largura,float altura,float margemX,float margemY)=>
            float.IsFinite(x)&&float.IsFinite(y)&&x>=-margemX&&x<=largura+margemX&&
            y>=-margemY&&y<=altura+margemY;

        internal enum PreviaCamera { Oculta, Solo, Online }
        // Limite de passeio, não piloto automático. Só reduz o pedal
        // positivo; não toca no freio, ré, carga de nitro ou direção.
        internal static int LimiteDePasseioKmh(int indice)=>indice switch
        {1=>40,2=>60,3=>90,_=>0};
        internal static float PedalDePasseio(float pedal,float final,int indice,bool nitro)
        {
            int kmh=LimiteDePasseioKmh(indice);
            if(kmh==0||nitro||!(pedal>0f)||!float.IsFinite(pedal)||
                !float.IsFinite(final)||!(final>0f))return pedal;
            return Math.Min(pedal,(kmh/3.6f)/final);
        }

        internal static PreviaCamera ProximaPreviaCamera(PreviaCamera previa) => previa switch
        {
            PreviaCamera.Oculta => PreviaCamera.Solo,
            PreviaCamera.Solo => PreviaCamera.Online,
            _ => PreviaCamera.Oculta
        };

        // Só uma sala com chat/PTT precisa reservar a coluna auxiliar.
        // O modo livre local não sacrifica essa faixa de câmera.
        internal static bool BloqueioDaColunaSocial(float x, float y, bool canhoto, bool online)
            => online && float.IsFinite(x) && float.IsFinite(y) && y >= .60f && y <= .93f &&
                Math.Abs(x - (canhoto ? .714f : .286f)) <= .045f;

        internal struct EntradaDeDupla
        {
            internal const int Teclado = -1;
            private int um, dois;
            private bool armada;

            internal bool Ler(int primeiro, int segundo, bool pressionado, bool iniciou)
            {
                if (primeiro < Teclado || primeiro == 0 || segundo <= 0 || primeiro == segundo)
                {
                    this = default;
                    return false;
                }
                if (um != primeiro || dois != segundo)
                {
                    um = primeiro;
                    dois = segundo;
                    armada = false;
                }
                if (!pressionado && !iniciou)
                    armada = true;
                if (!armada || !iniciou)
                    return false;
                armada = false;
                return true;
            }
        }

        internal static (int P1, int P2) EscolherDupla(bool teclado, int preferido, int primeiro, int segundo)
        {
            if (teclado)
                return primeiro > 0 ? (EntradaDeDupla.Teclado, primeiro) : default;
            int dono = preferido > 0 ? preferido : primeiro;
            int outro = primeiro != dono ? primeiro : segundo;
            return dono > 0 && outro > 0 && dono != outro ? (dono, outro) : default;
        }

        internal static bool ControleNeutro(bool botoes, bool gatilhos, float caminhada2, float camera2) =>
            !botoes && !gatilhos && caminhada2 is >= 0f and <= .0001f && camera2 is >= 0f and <= .0001f;

        internal struct ControleLocal
        {
            private bool aguardaRepouso;
            private int quadroLiberadoMaisUm;

            internal bool Atualizar(bool conectado, bool neutro, bool comFoco, int quadro)
            {
                if (!conectado) aguardaRepouso = true;
                if (aguardaRepouso && conectado && neutro && comFoco)
                {
                    aguardaRepouso = false;
                    quadroLiberadoMaisUm = quadro + 1;
                }
                return aguardaRepouso || quadroLiberadoMaisUm == quadro + 1;
            }

            internal void AguardarRepouso() => aguardaRepouso = true;
        }

        [Flags]
        internal enum BotoesConvite { Nenhum = 0, Entrar = 1, Assumir = 2, Cancelar = 4 }
        internal enum EscolhaConvite { Nenhuma, EntrarComoP2, UsarNoP1, Cancelar }

        internal struct DecisaoDeControle
        {
            private EntradaDeDupla entrada;

            internal EscolhaConvite Ler(int primeiro, int candidato, BotoesConvite ativos, BotoesConvite novos)
            {
                bool escolherP1 = primeiro == EntradaDeDupla.Teclado;
                if (!escolherP1)
                {
                    ativos &= ~BotoesConvite.Assumir;
                    novos &= ~BotoesConvite.Assumir;
                }
                if (!entrada.Ler(primeiro, candidato, ativos != 0, novos != 0))
                    return EscolhaConvite.Nenhuma;

                // Se A e X vierem juntos, não adivinhar qual jogador o usuário quis.
                return novos switch
                {
                    BotoesConvite.Entrar => EscolhaConvite.EntrarComoP2,
                    BotoesConvite.Assumir => EscolhaConvite.UsarNoP1,
                    _ when (novos & BotoesConvite.Cancelar) != 0 => EscolhaConvite.Cancelar,
                    _ => EscolhaConvite.Nenhuma
                };
            }
        }

        // Dois toques breves na área livre centralizam apenas a câmera
        // do carro. Deslocamento e duração são medidos, sem gesto automático.
        internal struct DuploToqueCamera
        {
            private bool contato,primeiro,moveu;
            private int dedo;
            private double inicio,fimPrimeiro;
            private float x,y,primeiroX,primeiroY;
            internal void Cancelar()=>this=default;
            internal void Comecar(int id,double agora,float px,float py)
            {
                if(id<0||!double.IsFinite(agora)||agora<0d||!float.IsFinite(px)||!float.IsFinite(py))
                {Cancelar();return;}
                if(contato||primeiro&&(agora<fimPrimeiro||agora-fimPrimeiro>.34d))primeiro=false;
                contato=true;dedo=id;inicio=agora;x=px;y=py;moveu=false;
            }
            internal void Mover(int id,float px,float py)
            {
                if(!contato||id!=dedo)return;
                float dx=px-x,dy=py-y;
                if(!float.IsFinite(dx)||!float.IsFinite(dy)||dx*dx+dy*dy>.025f*.025f)
                {moveu=true;primeiro=false;}
            }
            internal bool Terminar(int id,double agora,float px,float py)
            {
                if(!contato||id!=dedo)return false;
                Mover(id,px,py);
                contato=false;
                if(moveu||!double.IsFinite(agora)||agora<inicio||agora-inicio>.20d)
                {primeiro=false;return false;}
                float dx=px-primeiroX,dy=py-primeiroY;
                if(primeiro&&agora>fimPrimeiro&&agora-fimPrimeiro<=.34d&&dx*dx+dy*dy<=.06f*.06f)
                {primeiro=false;return true;}
                primeiro=true;fimPrimeiro=agora;primeiroX=px;primeiroY=py;return false;
            }
        }

        // Só um novo pressionamento pode abrir a voz. Segurar um botão durante
        // uma pausa/troca de canal, ou arrastar outro dedo, não transfere o gesto.
        internal static bool DeveMutarMicrofone(bool canal,bool mudo,bool ptt,bool pressionado,bool suspenso)=>
            !canal||mudo||suspenso||ptt&&!pressionado;

        internal struct GestoPtt
        {
            internal bool Capturado { get; private set; }
            internal int Id { get; private set; }
            private double inicio;

            internal bool Ler(int id, bool iniciou, bool ativo, double agora, bool controle = false)
            {
                if (!ativo || id < 0 || !double.IsFinite(agora))
                {
                    this = default;
                    return false;
                }
                if (iniciou)
                {
                    Capturado = true;
                    Id = id;
                    inicio = agora;
                }
                if (!Capturado || id != Id || agora < inicio)
                {
                    this = default;
                    return false;
                }
                return !controle || agora >= inicio + .35;
            }
        }

        // Em 720p a antiga faixa horizontal passava pelo centro do analógico.
        // Esta coluna fica entre o manche de fábrica e o início do arrasto da câmera.
        internal static (float X, float Y, float Largura, float Altura) ColunaDeVoz(
            float largura, float altura, bool direita)
        {
            float w = Math.Min(102f, largura * .08f), h = Math.Min(44f, altura * .10f);
            return (largura * (direita ? .714f : .286f) - w * .5f, altura * .805f - h - 3f, w, h);
        }

        internal readonly struct CaixaGuia
        {
            internal readonly float X, Y, W, H;
            internal CaixaGuia(float x, float y, float w, float h) => (X, Y, W, H) = (x, y, w, h);
        }

        internal struct PausaDeAtividade
        {
            private float anterior;
            internal bool Ativa { get; private set; }
            internal bool Tomar(float escala)
            {
                if(Ativa || !float.IsFinite(escala) || escala<=0f) return false;
                anterior=escala;Ativa=true;return true;
            }
            internal float Soltar(float atual)
            {
                if(!Ativa) return atual;
                Ativa=false;return anterior;
            }
        }

        internal enum DicaDeGuia { Nenhuma, Usar, Agachar, Mirar, Atirar, Recarregar, Sair, Frear }

        // Máximo três linhas. A saída nunca desaparece no banco de passageiro;
        // recarga só aparece quando pode agir e agachar volta no contexto a pé.
        internal static (DicaDeGuia A,DicaDeGuia B,DicaDeGuia C) GuiaDeComandos(
            bool veiculo,bool piloto,bool arma,bool recarregando,bool vazio,bool recarga,bool p2)
        {
            if (veiculo)
            {
                if (piloto) return (DicaDeGuia.Frear,DicaDeGuia.Sair,DicaDeGuia.Nenhuma);
                if (!arma || recarregando) return (DicaDeGuia.Sair,DicaDeGuia.Nenhuma,DicaDeGuia.Nenhuma);
                return (DicaDeGuia.Sair,DicaDeGuia.Mirar,vazio ? DicaDeGuia.Recarregar : DicaDeGuia.Atirar);
            }
            var util=p2 ? DicaDeGuia.Usar : DicaDeGuia.Agachar;
            if (!arma || recarregando) return (DicaDeGuia.Usar,p2?DicaDeGuia.Nenhuma:util,DicaDeGuia.Nenhuma);
            if (vazio) return (DicaDeGuia.Recarregar,DicaDeGuia.Mirar,util);
            return (DicaDeGuia.Mirar,DicaDeGuia.Atirar,recarga?DicaDeGuia.Recarregar:util);
        }

        internal static CaixaGuia PainelDeMinijogo(CaixaGuia area,float escala,bool basquete,bool pesca)
        {
            float w=Math.Min(area.W*.96f,Math.Max(360f*escala,area.W*.50f));
            float h=basquete ? Math.Min(area.H*.52f,Math.Max(112f,176f*escala)):
                Math.Min(area.H*.90f,Math.Max(184f,(pesca?272f:230f)*escala));
            float y=basquete ? area.Y+area.H-h : area.Y+(area.H-h)*.5f;
            return new CaixaGuia(area.X+(area.W-w)*.5f,y,w,h);
        }

        internal static CaixaGuia FaixaDeMinijogo(CaixaGuia p,float x,float y,float w,float h) =>
            new(p.X+p.W*x,p.Y+p.H*y,p.W*w,p.H*h);

        // Procure junto à borda, avançando para dentro apenas se isso evitar
        // subir muito. Cada salto vertical vai direto à borda de um obstáculo.
        internal static bool PosicaoDaGuia(CaixaGuia area, float largura, float altura, float folga,
            ReadOnlySpan<CaixaGuia> obstaculos, out CaixaGuia resultado)
        {
            resultado = default;
            if (!(largura > 0f && altura > 0f && folga > 0f && area.W >= largura + 2f * folga))
                return false;
            float yMin = area.Y + area.H * .48f;
            float yMax = area.Y + area.H - altura - folga;
            float xMax = area.X + area.W - largura - folga;
            float passo = Math.Min(largura * .48f, area.W * .049f);
            float xMin = area.X + area.W * .56f;
            float menorCusto = float.PositiveInfinity;
            for (int coluna = 0; coluna < 8; coluna++)
            {
                float x = xMax - passo * coluna;
                if (coluna > 0 && x < xMin) break;
                // Candidatos que já perdem para a melhor posição não precisam ser lidos.
                float custoLateral = (xMax - x) * 1.10f;
                if (custoLateral >= menorCusto) break;
                for (float y = yMax; y >= yMin;)
                {
                    float subir = y;
                    foreach (CaixaGuia b in obstaculos)
                    {
                        if (x < b.X + b.W + folga && x + largura > b.X - folga &&
                            y < b.Y + b.H + folga && y > b.Y - folga - altura)
                            subir = Math.Min(subir, b.Y - folga - altura);
                    }
                    if (subir < y) { y = subir; continue; }
                    float custo = yMax - y + custoLateral;
                    if (custo < menorCusto)
                    {
                        menorCusto = custo;
                        resultado = new CaixaGuia(x, y, largura, altura);
                    }
                    break;
                }
            }
            return float.IsFinite(menorCusto);
        }

        internal static (float X, float Y) EntradaFinita(float x, float y) =>
            float.IsFinite(x) && float.IsFinite(y) ? (x,y) : default;

        // Uma amostra deslocada por troca de dispositivo/orientação pode
        // saltar para fora de toda a tela. Não converta isso em um giro.
        // Aceita o percurso legítimo inteiro do dedo, mesmo em um único quadro.
        internal static float GanhoDeCameraValido(float valor,float reserva=1f)=>
            Math.Clamp(float.IsFinite(valor)?valor:float.IsFinite(reserva)?reserva:1f,.35f,2.1f);

        internal static (float X,float Y) DeltaDeToque(float x,float y,float largura,float altura) =>
            largura>0f && altura>0f && float.IsFinite(largura) && float.IsFinite(altura) &&
            Math.Abs(x)<=2f*largura && Math.Abs(y)<=2f*altura ? EntradaFinita(x,y) : default;

        internal static (float X, float Y) CurvaAPe(float x, float y, float zona, float curva)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y)) return default;
            zona = float.IsFinite(zona) ? Math.Clamp(zona, .03f, .35f) : .125f;
            curva = float.IsFinite(curva) ? Math.Clamp(curva, 0f, 1f) : .22f;
            float distancia = (float)Math.Sqrt(x * x + y * y);
            if (!(distancia > zona) || !float.IsFinite(distancia)) return default;
            float t = (Math.Min(1f, distancia) - zona) / (1f - zona);
            float forca = t * (1f - curva + curva * t);
            return (x / distancia * forca, y / distancia * forca);
        }

        internal static float EspelharCentro(float x) => 1f - x;

        internal struct AmostraAnalogica
        {
            private bool valida, dirigia;
            private int xAnterior, yAnterior, raioAnterior, zonaAnterior;
            private (float X, float Y) eixo;

            internal (float X, float Y) Ler(float x, float y, float raio, bool dirigindo, float zona)
            {
                int bx = BitConverter.SingleToInt32Bits(x), by = BitConverter.SingleToInt32Bits(y);
                int br = BitConverter.SingleToInt32Bits(raio), bz = BitConverter.SingleToInt32Bits(zona);
                if (!valida || xAnterior != bx || yAnterior != by || raioAnterior != br ||
                    zonaAnterior != bz || dirigia != dirigindo)
                {
                    eixo = Analogo(x, y, raio, dirigindo, zona);
                    (xAnterior, yAnterior, raioAnterior, zonaAnterior, dirigia, valida) =
                        (bx, by, br, bz, dirigindo, true);
                }
                return eixo;
            }
        }

        internal static (float X, float Y) Analogo(float x, float y, float raio, bool dirigindo, float zona = .12f)
        {
            if (!(raio > .01f) || float.IsInfinity(raio))
                return default;
            if (!dirigindo) return CurvaAPe(x / raio, y / raio, zona, .22f);
            float distancia = (float)Math.Sqrt(x * x + y * y);
            if (!(distancia > raio * .12f) || float.IsInfinity(distancia))
                return default;

            float t = (Math.Min(1f, distancia / raio) - .12f) / .88f;
            // Um pequeno desvio do polegar não vira o carro ao acelerar/recuar.
            // A compensação é angular: permanece igual fora do círculo visível.
            float lateral = Math.Max(0f, Math.Abs(x) - .09f * Math.Abs(y)) / distancia;
            float longitudinal = Math.Max(0f, Math.Abs(y) - .06f * Math.Abs(x)) / distancia;
            float ganho = t / (float)Math.Sqrt(lateral * lateral + longitudinal * longitudinal);
            return (Math.Sign(x) * ganho * lateral, Math.Sign(y) * ganho * longitudinal);
        }

        // Antes, a 20 px do jogador o destino já virava um anel de chegada
        // e perdia a direção. A chegada é em metros, não em pixels da tela.
        internal static float SepararDestino(float px, float metrosXZ, float raioLivre)
        {
            if (!(px > 0f) || !(metrosXZ > 2.5f) || float.IsInfinity(px))
                return 0f;
            return Math.Max(px, raioLivre);
        }

        // O celular pode encerrar o dedo entre duas amostras. Contabilize o
        // trecho final antes de decidir se o gesto foi um toque ou um arrasto.
        internal struct ArrastoDoMapa
        {
            internal bool EmCurso { get; private set; }
            internal int Dedo { get; private set; }
            private bool arrastou;
            private float origemX, origemY, ultimaX, ultimaY;

            internal void Iniciar(int dedo, float x, float y)
            {
                EmCurso = true;
                Dedo = dedo;
                origemX = ultimaX = x;
                origemY = ultimaY = y;
                arrastou = false;
            }

            internal (float X, float Y, bool Marcar) Mover(float x, float y, bool ativo, bool soltou, bool dentro)
            {
                if (!EmCurso) return default;
                if (!float.IsFinite(x) || !float.IsFinite(y))
                {
                    this = default;
                    return default;
                }
                EmCurso = ativo;
                if (!ativo && !soltou) return default;
                float dx = x-origemX, dy = y-origemY;
                arrastou |= dx*dx + dy*dy > 49f;
                if (!arrastou) return (0, 0, !ativo && soltou && dentro);
                var delta = (x-ultimaX, y-ultimaY, false);
                ultimaX = x;
                ultimaY = y;
                return delta;
            }
        }

        // Centro do selo de outro andar. A indicação continua dentro da moldura,
        // sem cobrir o jogador, inclusive sob um destino na vertical exata.
        internal static (float X, float Y) SeloDeAndar(float x, float y, float largura, float altura,
            float diametroJogador, bool naVertical, float? jogadorX = null, float? jogadorY = null)
        {
            float cx = jogadorX ?? largura * .5f, cy = jogadorY ?? altura * .5f;
            float livre = diametroJogador * .5f + 9f;
            if (naVertical)
                return (Math.Clamp(cx >= largura * .5f ? cx - livre : cx + livre, 7f, largura - 7f), cy);
            float maior = float.NegativeInfinity, melhorX = x, melhorY = y;
            for (int i = 0; i < 8; ++i)
            {
                int lado = (i & 1) == 0 ? 1 : -1;
                int eixo = (i & 2) == 0 ? -1 : 1;
                float px = x + lado * (i < 4 ? 12f : 4f);
                float py = y + eixo * (i < 4 ? 4f : 12f);
                if (px < 7f || py < 7f || px > largura-7f || py > altura-7f) continue;
                float dx = cx-px, dy = cy-py;
                float valor = Math.Min(dx*dx+dy*dy, livre*livre);
                if (jogadorX == null && py > altura-21f && px > largura-51f) valor -= 120f;
                if (valor <= maior) continue;
                maior = valor;
                melhorX = px;
                melhorY = py;
            }
            return (melhorX, melhorY);
        }

        // Medidas em unidades da área segura (mínimo 650 x 482; Android 650 x 558).
        // A etiqueta de aviso e o rodapé continuam disponíveis até com cinco ações.
        internal static (float X, float Y, float Largura, float Passo) Capa(float largura, float altura,
            bool android, bool xbox, bool campanha, bool garagem, bool seletor, int linhas)
        {
            linhas = Math.Max(1, Math.Min(5, linhas));
            float w = Math.Min(android ? 356f : xbox ? 402f : 326f, largura - (seletor ? 278f : 56f));
            bool alcance = garagem || android && largura >= altura * 1.15f;
            float x = alcance ? 24f : (largura - w) * .5f;
            if (seletor) x = Math.Min(x, largura - 254f - w);
            float minimo = altura * (garagem ? .115f : .21f) + 65f;
            float fim = altura - 72f;
            float passo = Math.Min(android ? 62f : xbox ? 56f : 49f, (fim - minimo) / linhas);
            float inicio = altura * (campanha ? .36f : .445f);
            if (android && !campanha) inicio = fim - linhas * passo;
            return (x, Math.Max(minimo, Math.Min(inicio, fim - linhas * passo)), w, passo);
        }

        internal struct ConfirmacaoEncerrarLazer
        {
            private int alvo, slot;
            private double inicio;
            internal bool Pendente(int atual, int perfil, double agora) =>
                atual > 0 && alvo == atual && slot == perfil && double.IsFinite(agora) &&
                agora >= inicio && agora - inicio <= 4d;

            internal bool Pressionar(int atual, int perfil, double agora)
            {
                bool valido = atual > 0 && (atual & (atual - 1)) == 0 && perfil >= 0 && double.IsFinite(agora);
                if (!valido) { this = default; return false; }
                if (Pendente(atual, perfil, agora)) { this = default; return true; }
                alvo = atual; slot = perfil; inicio = agora;
                return false;
            }

            internal void Limpar() => this = default;
        }

        internal readonly struct FolhaDePausa
        {
            internal readonly float X, Y, Escala, Largura, Altura, Primario, Linha, Passo;

            internal FolhaDePausa(float largura, float altura, bool android, bool xbox, bool principal, bool dividido, bool profissoes = false)
            {
                // Conservar o espaço do rodapé em 4:3. O grupo inteiro, incluindo o
                // teclado da sala, recebe uma única transformação para pintura e toque.
                float livre = altura - (xbox ? 39f : 0f);
                Largura = !principal ? 624 : android ? 496 : xbox ? 516 : 440;
                Primario = android ? 104 : xbox ? 108 : 123;
                Linha = Primario + (android ? 68 : 65);
                Passo = android ? 60 : xbox ? 54 : 49;
                Altura = principal ? Linha + ((dividido ? 5 : 4) + (profissoes ? 1 : 0)) * Passo + 14 : 498;
                Escala = Math.Min(1f, Math.Min((largura - 20) / Largura, (livre - 18) / Altura));
                X = (largura - Largura * Escala) * .5f;
                Y = (livre - Altura * Escala) * .5f;
            }
        }

        // X é o centro do ícone; Y é o topo. O selo completo inclui a distância.
        // Preservar primeiro a faixa de legendas. Se faltar altura acima do
        // protagonista, contornar a silhueta pelo lado mais próximo.
        internal static (float X, float Y, int Seta) Farol(float x, float y, float largura, float altura,
            float margem, float topo, float atorX, float atorY, bool carro, bool atras, bool esquerda)
        {
            float centro = largura * .5f;
            float min = Math.Min(centro, margem + 44f), max = largura - min;
            float fim = Math.Max(0, altura * .66f - 34f);
            topo = Math.Min(fim, topo);
            int seta = atras ? (esquerda ? -1 : 1) : x < largura * .09f ? -1 : x > largura * .91f ? 1 :
                y < altura * .08f ? -2 : y > altura * .77f ? 2 : 0;
            float cx = seta == -1 ? min : seta == 1 ? max : Math.Clamp(x, min, max);
            float cy = Math.Clamp(atras ? altura * .45f : y - 36f, topo, fim);
            float reserva = carro ? Math.Min(largura * .17f, 143f) : 49f;
            float lado = reserva + 46f;
            if (cy + 34f > atorY && Math.Abs(cx-atorX) < lado)
            {
                if (atorY - 34f >= topo) cy = atorY - 34f;
                else
                {
                    float a = atorX - lado, b = atorX + lado;
                    if (a >= min && (b > max || cx < atorX)) cx = a;
                    else if (b <= max) cx = b;
                    else
                    {
                        // Tela estreita: a legenda continua abaixo do ícone;
                        // acima do minimapa há mais espaço vertical do que lateral.
                        cy = Math.Max(30f, Math.Min(fim, atorY - 34f));
                    }
                }
            }
            return (cx, cy, seta);
        }

        internal static int MudarGuia(int atual, int total, bool anterior, bool proxima)
        {
            if (total < 2 || atual < 0 || atual >= total || anterior == proxima)
                return atual;
            return (atual + (anterior ? total - 1 : 1)) % total;
        }

        // Só substitui um pulso por outro mais fraco se o primeiro já decaiu.
        internal static bool ManterPico(float anterior, float novo, float idade, float duracao) =>
            anterior > novo && idade >= 0f && idade < Math.Min(.07f, duracao * .3f);

        internal const float FovBasePadrao = 66f, FovBaseMinimo = 56f, FovBaseMaximo = 84f;

        internal static float FovBaseValido(float valor) =>
            float.IsFinite(valor) ? Math.Clamp(valor, FovBaseMinimo, FovBaseMaximo) : FovBasePadrao;

        internal static float MultiplicadorMiraValido(float valor) =>
            float.IsFinite(valor) ? Math.Clamp(valor, .35f, 1.50f) : .78f;

        internal static float AplicarInversaoY(float y, bool inverter) =>
            float.IsFinite(y) ? (inverter ? -y : y) : 0f;

        internal static int ModoTelaDesktopValido(int valor) =>
            valor is >= 0 and <= 2 ? valor : 1;

        internal static int ProximoIndiceResolucao(int atual, int total, int passo)
        {
            if (total <= 0) return -1;
            int baseIndice = atual >= 0 && atual < total ? atual : 0;
            int proximo = (baseIndice + passo) % total;
            return proximo < 0 ? proximo + total : proximo;
        }
    }
}
