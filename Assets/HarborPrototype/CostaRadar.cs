using System;

namespace CostaLivre
{
    // Projeção sem dependências de câmera/render scale. A malha, a seta, o
    // cursor de toque e a rota usam exatamente os mesmos eixos e a mesma escala.
    internal static class CostaRadar
    {
        internal readonly struct Planta
        {
            internal readonly float X, Z, Largura, Altura, Escala;

            internal Planta(float x, float z, float largura, float altura, float escala)
            {
                X = x;
                Z = z;
                Largura = largura;
                Altura = altura;
                Escala = escala;
            }

            internal (float X, float Y) Tela(float x, float z) =>
                (Largura * .5f + (x - X) * Escala, Altura * .5f - (z - Z) * Escala);

            internal (float X, float Z) Mundo(float x, float y) =>
                (X + (x - Largura * .5f) / Escala, Z - (y - Altura * .5f) / Escala);
        }

        // Uma lente por jogador. Filtro exponencial no deslocamento medido,
        // não na velocidade teórica: respeita ré, derrapagens e colisões.
        // O marcador é sempre a posição atual projetada, nunca a previsão.
        internal struct Lente
        {
            private bool iniciou;
            private float ultimoX, ultimoZ, vx, vz, abertura;
            private double ultimaHora;

            internal Planta Amostrar(float x, float z, double agora, bool veiculo, bool reduzirMovimento,
                float largura, float altura,int modo=0)
            {
                // Uma leitura transitória inválida (transição de cena ou
                // dimensão indisponível) não pode contaminar os filtros
                // das próximas leituras, nem gerar projeção infinita.
                if(!float.IsFinite(largura)||largura<=0f)largura=1f;
                if(!float.IsFinite(altura)||altura<=0f)altura=1f;
                if(!float.IsFinite(x)||!float.IsFinite(z)||!double.IsFinite(agora))
                {
                    float anteriorX=iniciou?ultimoX:0f,anteriorZ=iniciou?ultimoZ:0f;
                    iniciou=false;vx=vz=0f;
                    return new Planta(anteriorX,anteriorZ,largura,altura,
                        Math.Min(largura,altura)/((veiculo?108f:72f)*FatorDeAbertura(modo)));
                }
                double dt = agora - ultimaHora;
                float dx = x - ultimoX, dz = z - ultimoZ;
                bool corte = !iniciou || dt < 0 || dt > .35 || dx * dx + dz * dz > (2 + 100 * dt) * (2 + 100 * dt);
                // Abertura e antecipação usam a mesma velocidade filtrada desta amostra.
                float velocidade;
                if (corte || reduzirMovimento)
                {
                    vx = vz = velocidade = 0;
                    abertura = veiculo ? 108f : 72f;
                }
                else if (dt > .00001)
                {
                    float erroX = dx / (float)dt - vx, erroZ = dz / (float)dt - vz;
                    if (erroX == 0f && erroZ == 0f)
                    {
                        vx += erroX;
                        vz += erroZ;
                    }
                    else
                    {
                        float mistura = 1f - (float)Math.Exp(-dt * 5.5);
                        vx += erroX * mistura;
                        vz += erroZ * mistura;
                    }
                    velocidade = vx == 0f && vz == 0f ? 0f : (float)Math.Sqrt(vx * vx + vz * vz);
                    float desejado = veiculo ? 108f + Math.Min(108f, velocidade * 2.6f)
                        : 72f + Math.Min(20f, Math.Max(0f, velocidade - 4f) * 3f);
                    float erroDeAbertura = desejado - abertura;
                    abertura += erroDeAbertura == 0f ? erroDeAbertura
                        : erroDeAbertura * (1f - (float)Math.Exp(-dt * 2.8));
                }
                else
                    velocidade = vx == 0f && vz == 0f ? 0f : (float)Math.Sqrt(vx * vx + vz * vz);
                iniciou = true;
                ultimoX = x;
                ultimoZ = z;
                ultimaHora = agora;
                float lado = Math.Min(largura, altura);
                // A preferência só modifica o campo visível, não o filtro,
                // o marcador, a posição real nem o percurso calculado.
                float escala = lado / (abertura*FatorDeAbertura(modo));
                // Limite lateral e vertical garante espaço para a seta e os sinais de borda.
                float antecipar = velocidade > .15f ? Math.Min(.95f, Math.Max(0f, Math.Min(lado * .145f, lado * .5f - 33f)) / (escala * velocidade)) : 0;
                return new Planta(x + antecipar * vx, z + antecipar * vz, largura, altura, escala);
            }
        }

        internal static float FatorDeAbertura(int modo)=>modo==1?.76f:modo==2?1.35f:1f;

        // Interseção do raio que sai DO JOGADOR com o quadro útil. Um clamp
        // por eixo distorceria a direção diagonal de objetivos além do mapa.
        internal static (float X, float Y) Borda(float x, float y, float origemX, float origemY,
            float largura, float altura, float margem)
        {
            float dx = x - origemX, dy = y - origemY;
            float livreX = dx < 0 ? origemX - margem : largura - margem - origemX;
            float livreY = dy < 0 ? origemY - margem : altura - margem - origemY;
            float fator = Math.Max(1f, Math.Max(Math.Abs(dx) / Math.Max(.001f, livreX),
                Math.Abs(dy) / Math.Max(.001f, livreY)));
            return (origemX + dx / fator, origemY + dy / fator);
        }

        // O modo contextual também deve orientar quem explora a pé sem GPS.
        // Acumule deslocamento real, sem sustentar o mapa por trepidação mínima.
        internal struct Exploracao
        {
            private bool iniciou;
            private float x, z;
            private double ate;

            internal bool EmCurso(float atualX, float atualZ, double agora)
            {
                float dx = atualX - x, dz = atualZ - z;
                if (!iniciou || dx * dx + dz * dz > .16f)
                {
                    x = atualX;
                    z = atualZ;
                    iniciou = true;
                    ate = agora + 2.5;
                }
                return agora < ate;
            }
        }

        internal static (int Metros, float Pixels) Regua(float escala, float largura)
        {
            float maximo = largura / escala;
            int metros = maximo >= 100f ? 100 : maximo >= 50f ? 50 : maximo >= 20f ? 20 : maximo >= 10f ? 10 :
                maximo >= 5f ? 5 : maximo >= 2f ? 2 : 1;
            return (metros, metros * escala);
        }

        // Um único botão alterna a vista entre jogador e destino. Só
        // oferece destino quando o mapa já está centrado no jogador.
        internal static bool FocarDestino(float centroX, float centroZ, float jogadorX, float jogadorZ,
            float? destinoX, float? destinoZ, float minX, float maxX, float minZ, float maxZ)
        {
            if (!destinoX.HasValue || !destinoZ.HasValue || !float.IsFinite(destinoX.Value) ||
                !float.IsFinite(destinoZ.Value) || !float.IsFinite(jogadorX) || !float.IsFinite(jogadorZ))
                return false;
            float px = Math.Clamp(jogadorX, minX, maxX), pz = Math.Clamp(jogadorZ, minZ, maxZ);
            float dx = Math.Clamp(destinoX.Value, minX, maxX) - px, dz = Math.Clamp(destinoZ.Value, minZ, maxZ) - pz;
            float cx = centroX - px, cz = centroZ - pz;
            return cx * cx + cz * cz <= .25f && dx * dx + dz * dz > 4f;
        }

        // A esfera de visita só pode alcançar outro marco depois de cobrir
        // a folga mínima. Margem conservadora para aritmética de posição,
        // inclusive em teletransportes (não é intervalo de tempo nem LOD).
        internal static float RaioSeguroDeVisita2(float menorDistancia2)
        {
            if (float.IsPositiveInfinity(menorDistancia2)) return float.PositiveInfinity;
            if (!float.IsFinite(menorDistancia2) || menorDistancia2 <= 196f) return 0f;
            float menor = MathF.Sqrt(menorDistancia2);
            float folga = Math.Max(0, menor - 14f - .05f - menor*.00001f);
            return folga*folga;
        }

        internal enum FimDaExploracao { Completa, OutraMargem, Perto }
        internal static FimDaExploracao StatusSemNovoMarco(int vistos,int total,int faltamNaMargem) =>
            vistos >= total ? FimDaExploracao.Completa :
            faltamNaMargem == 0 ? FimDaExploracao.OutraMargem : FimDaExploracao.Perto;

        internal static bool DestinoRepresentavel(float x,float y,float z) =>
            float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z) &&
            Math.Abs(x) <= 1_000_000f && Math.Abs(y) <= 1_000_000f && Math.Abs(z) <= 1_000_000f;

        internal static float DistanciaNovoMarco(float dx,float dy,float dz,bool visitado,bool mesmaMargem)
        {
            if (visitado || !mesmaMargem || !float.IsFinite(dx) || !float.IsFinite(dy) || !float.IsFinite(dz))
                return float.PositiveInfinity;
            float d = dx*dx+dy*dy+dz*dz;
            return d > 14f*14f && float.IsFinite(d) ? d : float.PositiveInfinity;
        }

        // O objetivo de uma etapa obrigatória tem precedência sobre o GPS.
        // Em exploração livre, mantenha a missão no radar sem trocar a rota.
        internal static (T? Principal, T? Secundario, bool Gps) Destinos<T>(
            T? obrigatorio, T? marcador, T? missao) where T : struct
        {
            if (obrigatorio.HasValue) return (obrigatorio, marcador, false);
            return marcador.HasValue ? (marcador, missao, true) : (missao, null, false);
        }

        // Durante a espera pela NavMesh, não mostrar a curva/linha da rota
        // anterior quando o destino já mudou ou a origem ficou muito distante.
        internal static bool RotaUtilizavel(int pontos, float origemAoQuadrado, float destinoAoQuadrado) =>
            pontos >= 2 && origemAoQuadrado is >= 0f and <= 625f && destinoAoQuadrado is >= 0f and <= 4f;

        // Saltos verticais de alguns metros numa área pequena não são curvas.
        // Subidas suaves em rua continuam válidas.
        internal static bool MudancaVertical(float subida, float planoAoQuadrado) =>
            Math.Abs(subida) >= 2.25f && planoAoQuadrado < 64f;

        // O GPS de um participante não deve invalidar a rota do outro. Limite
        // inclusive para alvos móveis; recupere se a NavMesh só ficou pronta depois.
        internal static bool Recalcular(double agora, double ultimaBusca, float origemAoQuadrado,
            float destinoAoQuadrado, bool rotaValida)
        {
            double idade = agora - ultimaBusca;
            return ultimaBusca < 0 || idade < 0 || idade >= .55 && (origemAoQuadrado > 25f ||
                destinoAoQuadrado > 4f || !rotaValida && idade >= 2);
        }

        internal static float Inclinacao3D(float velocidadeMs) =>
            !float.IsFinite(velocidadeMs) ? 0f : Math.Clamp(Math.Abs(velocidadeMs) / 30f, 0f, 1f) * 32f;

        internal static int IndicadorDeAltura(float deltaY) =>
            !float.IsFinite(deltaY) || MathF.Abs(deltaY) < 2.2f ? 0 : (deltaY > 0f ? 1 : -1);
    }
    // Confirmação de transporte local entre pontos reais do passeio.
    // Estado só de uma escolha em curso, sem moeda, save ou rede.
    internal static class CostaLinhaDosAbrigos
    {
        internal static bool Perto(float x,float y,float z,float raio)=>
            float.IsFinite(x)&&float.IsFinite(y)&&float.IsFinite(z)&&float.IsFinite(raio)&&raio>0f&&Math.Abs(y)<=.75f&&
            x*x+z*z<=raio*raio;
        // Apenas os cinco abrigos já etiquetados no atlas.
        internal static bool TerminalValido(int i)=>(uint)i<9u&&(i&1)==0;
        internal static bool PodeOferecer(bool livre,int origem,int destino,bool visitado,bool objetivo)=>
            livre&&!objetivo&&visitado&&TerminalValido(origem)&&TerminalValido(destino)&&origem!=destino;

        internal struct Pedido
        {
            private bool armado;
            private int origem,destino,slot,quadro;
            private double ate;
            internal bool Armado=>armado;
            internal bool Confirmando(int a,int b,int s,double agora)=>
                armado&&a==origem&&b==destino&&s==slot&&double.IsFinite(agora)&&agora>=ate-5d&&agora<ate;
            internal void Limpar()=>this=default;
            internal bool Pressionar(int a,int b,int s,double agora,int frame)
            {
                if(!PodeOferecer(true,a,b,true,false)||!double.IsFinite(agora)||agora<0d)
                {Limpar();return false;}
                if(Confirmando(a,b,s,agora))
                {
                    if(frame==quadro)return false;
                    Limpar();return true;
                }
                armado=true;origem=a;destino=b;slot=s;quadro=frame;ate=agora+5d;
                return false;
            }
        }
    }
}
