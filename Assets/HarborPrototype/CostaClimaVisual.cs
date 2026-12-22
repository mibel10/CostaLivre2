using System;

namespace CostaLivre
{
    // Valores compartilhados pela cúpula, névoa e sondas de reflexão.
    // Mantém a iluminação indireta barata, sem novas luzes no celular.
    internal static class CostaClimaVisual
    {
        // Causticas suaves e periódicas para o espelho ornamental. Só na
        // pequena textura gerada ao montar o resort, nunca em Update.
        internal struct EnvelopeDoVento
        {
            private ulong geracao;
            private bool pronto,fora;
            private float fade;
            internal bool Ler(ulong revisao,out bool distante,out float peso)
            {
                distante=fora;peso=fade;
                return pronto&&geracao==revisao;
            }
            internal void Gravar(ulong revisao,bool distante,float peso)
            {
                geracao=revisao;fora=distante;fade=peso;pronto=true;
            }
        }

        internal static bool BancoPodeAparecer(float corpo,float limite,float detalhe,bool desktop)
        {
            float camada=Math.Min(1f,detalhe);
            float maximo=corpo+.0805f*Math.Max(0f,camada);
            if(desktop)maximo+=.0455f*Math.Max(0f,detalhe-1f);
            return maximo+.0002f>limite-.052f;
        }

        internal static float BordaPrateada(float densidade,float a8,float chuva,float ocaso,float luar)
        {
            float d=Unidade(densidade);
            return Unidade(4f*d*(1f-d))*Unidade(a8)*(1f-Unidade(chuva))*
                (1f-.65f*Unidade(ocaso))*(1f-Unidade(luar));
        }

        internal static float TramaDaBandeirola(float u,float v)
        {
            if(!float.IsFinite(u)||!float.IsFinite(v))return .93f;
            u-=MathF.Floor(u);v-=MathF.Floor(v);
            float t=2f*MathF.PI;
            float urdidura=.5f+.5f*MathF.Cos(t*u*4f);
            float costura=.5f+.5f*MathF.Cos(t*(v*3f+u));
            return Math.Clamp(.84f+.11f*urdidura+.05f*costura,.84f,1f);
        }

        internal static float CausticaDaPiscina(float u,float v)
        {
            if(!float.IsFinite(u)||!float.IsFinite(v))return .78f;
            u-=MathF.Floor(u);v-=MathF.Floor(v);
            float t=2f*MathF.PI;
            float a=MathF.Sin(t*(3f*u+.24f*MathF.Sin(t*2f*v)));
            float b=MathF.Sin(t*(4f*v+.19f*MathF.Sin(t*(u+v))));
            float aresta=Math.Max(1f-Math.Min(1f,Math.Abs(a)*5.5f),1f-Math.Min(1f,Math.Abs(b)*5.5f));
            float baseDaAgua=.76f+.10f*MathF.Sin(t*(u-v));
            return Math.Clamp(baseDaAgua+.22f*aresta*aresta,.62f,1f);
        }

        internal static float Unidade(float valor) =>
            float.IsFinite(valor) ? Math.Min(1f, Math.Max(0f, valor)) : 0f;

        // A cabine não prova que o espaço acima está descoberto. A consulta
        // de reserva só aceita contatos externos, no mesmo alcance da sonda.
        internal static bool TetoMaisProximo(float distancia, float melhor, bool proprio, bool valido) =>
            valido && !proprio && float.IsFinite(distancia) && distancia >= 0f &&
            distancia <= 7f && distancia < melhor;

        // Valores exclusivos da cortina: sem aproximação, sem perder
        // transições. Em recriação o primeiro envio é sempre obrigatório.
        internal struct ValorVisual<T> where T : struct, IEquatable<T>
        {
            private T anterior;
            private bool valido;
            internal bool Mudou(T valor)
            {
                if (valido && anterior.Equals(valor)) return false;
                anterior = valor;
                valido = true;
                return true;
            }
            internal void Invalidar() => valido = false;
        }

        // O mesmo veículo pode estar na frota da sessão e na de tráfego.
        // Uma leitura de contato por quadro conserva a trilha entre amostras.
        internal struct QuadroDeSpray
        {
            private int quadro;
            private bool amostrou;
            internal bool Iniciar(int atual)
            {
                if (amostrou && quadro == atual) return false;
                quadro = atual;
                amostrou = true;
                return true;
            }
        }

        // Partículas de spray e areia usam shader sem iluminação. Escurecer
        // pelo mesmo ciclo da cidade; a cor diurna e a cobertura alfa não mudam.
        internal static (float R,float G,float B) TomDoSpray(float noite, bool areia)
        {
            float n = Unidade(noite);
            return areia ? (1f - .40f*n, 1f - .49f*n, 1f - .54f*n)
                : (1f - .48f*n, 1f - .42f*n, 1f - .30f*n);
        }

        internal static float Hora(float valor, float anterior)
        {
            if (!float.IsFinite(valor))
                return float.IsFinite(anterior) ? anterior : 12f;
            float hora = valor % 24f;
            return hora < 0f ? hora + 24f : hora;
        }

        // Duas marés de 12,4 h não cabem no relógio de 24 h. Distribuir os
        // 48 min restantes pela noite mantém a altura e a velocidade contínuas
        // às 0 h sem mover a maré diurna (6–18) nem depender do tempo de sessão.
        internal static float MareDaOrla(float hora, float chuva)
        {
            float h = hora >= 0f && hora < 24f ? hora : Hora(hora, 0f);
            if (h < 6f)
                h -= .8f * Suave((6f - h) / 12f);
            else if (h > 18f)
                h += .8f * Suave((h - 18f) / 12f);
            return MathF.Sin(h * (MathF.PI / 6.2f)) * .19f + Unidade(chuva) * .08f;
        }

        internal enum CenaDaAgua : byte { Capa, Solo, Rede, Replay }

        // O tempo da simulação chega ao shader separadamente. Entradas
        // idênticas não exigem recalcular altura, luz ou hora azul.
        internal struct EntradaDoMar
        {
            private float hora, chuva;
            private CenaDaAgua cena;
            private bool detalhe, valida;

            internal bool Mudou(float novaHora, float novaChuva, bool novoDetalhe, CenaDaAgua novaCena)
            {
                if (valida && hora == novaHora && chuva == novaChuva && detalhe == novoDetalhe && cena == novaCena)
                    return false;
                hora = novaHora;
                chuva = novaChuva;
                detalhe = novoDetalhe;
                cena = novaCena;
                valida = float.IsFinite(novaHora) && float.IsFinite(novaChuva);
                return true;
            }
        }

        internal static CenaDaAgua CenaDoMar(bool menu, bool pausa, bool rede, bool replay) =>
            menu && !pausa ? CenaDaAgua.Capa : rede ? CenaDaAgua.Rede :
            replay ? CenaDaAgua.Replay : CenaDaAgua.Solo;

        // A chuva controla ciclos por segundo, não a distância percorrida
        // desde o início do jogo. Trocar a velocidade no instante da onda
        // preserva a posição da crista, inclusive nas sessões longas.
        internal readonly struct RelogioDaEspuma
        {
            internal readonly CenaDaAgua Cena;
            internal readonly float Inicio, Fase, Ritmo;

            internal RelogioDaEspuma(RelogioDaEspuma anterior, CenaDaAgua cena, float tempo, float chuva)
            {
                Cena = cena;
                Ritmo = .25f + Unidade(chuva) * .17f;
                if (anterior.Ritmo > 0f && cena == anterior.Cena &&
                    float.IsFinite(tempo) && tempo >= anterior.Inicio)
                {
                    Inicio = tempo;
                    Fase = anterior.FaseEm(tempo);
                }
                else
                {
                    // Na capa, partida ou replay novo, não herdar a chuva da cena anterior.
                    Inicio = Fase = 0f;
                }
            }

            internal float FaseEm(float tempo)
            {
                float acumulada = (tempo - Inicio) * Ritmo + Fase;
                return acumulada - MathF.Floor(acumulada);
            }
        }

        // Chuva do porto: mesmo centro e mesma faixa para o asfalto e os
        // pneus. O segundo jogador local pode estar do outro lado da cidade.
        internal static float TemporalNaOrla(float intensidade, float x, float z)
        {
            float dx = x - 58f, dz = z - 56f;
            float d2 = dx*dx + dz*dz;
            if (!(d2 < 130f*130f)) return 0f;
            float chuva = Unidade(intensidade);
            if (d2 <= 38f*38f) return chuva;
            float t = (MathF.Sqrt(d2) - 38f) / 92f;
            return chuva * (1f - t*t*(3f-2f*t));
        }

        // Reservas só da apresentação. Molhar é mais rápido que drenar;
        // pular frames ou voltar de suspensão não avança um longo intervalo.
        // Duas trajetórias fechadas ligadas à hora do mundo. Nada de
        // Time.time: fotos, clientes e a virada de meia-noite usam a mesma fase.
        internal static (float BaixaX, float BaixaZ, float AltaX, float AltaZ) DerivaDoCeu(float seno, float cosseno) =>
            (1.82f * cosseno + .42f * seno * cosseno, .93f * seno + .32f * cosseno,
                .34f * cosseno - .73f * seno, .65f * cosseno + .36f * seno * cosseno);

        internal static (float Aurora, float Poente) HorasDouradas(float altura, float direcaoX, float nuvens)
        {
            if (!float.IsFinite(altura) || !float.IsFinite(direcaoX)) return default;
            float energia = Suave((altura + .23f) / .27f) * (1f - Suave((altura - .045f) / .57f));
            energia *= 1f - .77f * Unidade(nuvens);
            float oeste = Suave((direcaoX + .19f) / .38f);
            return (energia * (1f - oeste), energia * oeste);
        }

        // A hora azul da manhã antecede a aurora dourada. Use o relógio
        // da partida (inclusive em replay e foto), não a duração da sessão.
        internal static float HoraAzulDaOrla(float hora, float nuvens, float chuva, float raio)
        {
            float h = Hora(hora, 12f);
            if (h <= 4.32f || h >= 6.28f) return 0f;
            float cresce = Suave((h - 4.32f) / .95f);
            float dissolve = 1f - Suave((h - 5.52f) / .76f);
            float fresta = 1f - Suave((Unidade(nuvens) - .28f) / .66f);
            return cresce * dissolve * fresta * (1f - Unidade(chuva)) * (1f - Unidade(raio));
        }

        internal static float AguaNaSuperficie(float reserva, float alvo, float delta, bool repor) =>
            AmortecerAgua(reserva, alvo, delta, repor, 1.85f, .25f);

        internal static float ChuvaNaCortina(float anterior, float alvo, float delta, bool repor) =>
            AmortecerAgua(anterior, alvo, delta, repor, 2.9f, 1.9f);

        private static float AmortecerAgua(float reserva, float alvo, float delta, bool repor,
            float entrada, float saida)
        {
            alvo = Unidade(alvo);
            if (repor) return alvo;
            reserva = Unidade(reserva);
            float dt = float.IsFinite(delta) ? Math.Clamp(delta, 0f, .2f) : 0f;
            if (dt <= 0f || alvo == reserva) return reserva;
            float peso = 1f - MathF.Exp(-(alvo > reserva ? entrada : saida) * dt);
            float atual = reserva + (alvo - reserva) * peso;
            return MathF.Abs(atual - alvo) <= .0025f ? alvo : atual;
        }

        // Centro do evento ≠ câmera do jogador. A chuva do roteiro já compõe
        // o piso da cidade inteira; a pancada da orla só o trecho atingido.
        internal static bool FrentePerto(float x, float z, float margem)
        {
            float dx = x - 58f, dz = z - 56f, raio = 130f + margem;
            return dx * dx + dz * dz < raio * raio;
        }

        internal static float ChuvaNaRua(float geral, float temporal, float x, float z) =>
            Math.Max(Unidade(geral), temporal > 0f ? TemporalNaOrla(temporal, x, z) : 0f);

        internal static float AlagamentoCosteiro(float chuva, float x, float z)
        {
            if (chuva < 0.55f || x < 22f || z < -25f || z > 150f) return 0f;
            float t = Math.Min(1f, (chuva - 0.55f) / 0.45f);
            float faixa = Math.Min(1f, (x - 22f) / 18f);
            return t * faixa;
        }

        internal static float Aderencia(float umidade, float temporal, float x, float z)
        {
            // Use a água que chega neste ponto, não a intensidade no centro da frente.
            float localWet = ChuvaNaRua(umidade, temporal, x, z);
            float baseGrip = 1f - .36f * localWet;
            float flood = AlagamentoCosteiro(localWet, x, z);
            return Math.Max(0.45f, baseGrip - flood * 0.14f);
        }

        // O corredor de vento que dobra roupa e palmeira também carrega
        // a chuva. Estes valores só servem à apresentação, nunca à aderência.
        internal static (float X, float Z, float Rajada, int Nivel, int Maximo, int PorSegundo, bool Colisao)
            Cortina(float chuva, float campo, bool movel, int perfil, int pressao)
        {
            chuva = Unidade(chuva);
            float frente = Unidade((campo + .35f) / 1.35f);
            float rajada = chuva * frente * frente * (3f - 2f * frente);
            int custo = Math.Max(0, Math.Min(4, pressao));
            float fator = (movel ? .72f : 1f) - .10f * custo;
            int nivel = chuva <= .015f ? 0 : Math.Max(1,
                (int)MathF.Round(chuva * 48f * fator * (.86f + .14f * rajada)));
            int teto = perfil >= 3 ? 520 : perfil == 2 ? 300 : 160;
            int maximo = Math.Min(teto, movel ? 320 - 50 * custo : 640 - 80 * custo);
            return (2.4f + rajada * 5f, .54f + rajada * 1.63f + frente * .44f, rajada, nivel,
                maximo, teto, perfil >= (movel ? 4 : 3) && custo == 0);
        }

        // A evaporação apaga a miragem antes de surgir um filme de água.
        internal static float Miragem(float alturaSolar, float chuva, float nuvens, float umidade)
        {
            float sol = Suave((Unidade(alturaSolar) - .51f) / .28f);
            float seco = 1f - Suave(Math.Max(Unidade(chuva) * 2.4f, Unidade(umidade)) / .28f);
            // HarborRun desativa a miragem a 58% de cobertura.
            // Preserve o calor comum, mas termine a curva antes desse corte.
            float teto = Unidade(nuvens);
            float claro = (1f - Suave(teto / .85f)) * Suave((.58f - teto) / .12f);
            return sol * seco * claro;
        }

        // Deixe o volume desaparecer antes de desligar o passe, sem aumentar
        // o alcance nem custo de amostragem. A distância já vem ao quadrado.
        internal static float PesoDaBruma(float distancia2, bool marina)
        {
            const float faixaMarina = 115f * 115f - 83f * 83f;
            const float faixaTunel = 95f * 95f - 63f * 63f;
            return marina ? Suave((115f * 115f - distancia2) / faixaMarina)
                          : Suave((95f * 95f - distancia2) / faixaTunel);
        }

        // A fita fica a 22 m da câmera. Uma guinada lateral cruza a laje
        // depressa: dissolver a distorção nos 5 m finais de cada borda.
        internal static float PesoDoAsfalto(float x, float z, float altura)
        {
            float margem = Math.Min(19f - Math.Abs(x), 18f - Math.Abs(z));
            return Suave(margem / 5f) * Unidade((5f - altura) / 2.4f);
        }

        // Lente na cabine ou na lateral não deve ver calor à frente do escapamento.
        // Mantém a zona de segurança original e dissolve antes de sair dela.
        internal static float PesoDoEscape(float distancia2, float frente, float altura) =>
            Suave((distancia2 - 2.25f) / (6.25f - 2.25f)) *
            Suave((16f * 16f - distancia2) / (16f * 16f - 12f * 12f)) *
            Suave((-frente - .30f) / 1.2f) * Suave((6f - altura) / 1.5f);

        private static float Suave(float x)
        {
            x = Unidade(x);
            return x * x * (3f - 2f * x);
        }

        // Depois da pancada, a abertura entre nuvens médias ilumina o
        // vapor perto do mar. Chuva forte, noite e piso seco continuam
        // com a paleta original. Coeficiente apenas visual, sem mover o sol.
        internal static float LuzAposChuva(float alturaSolar, float nuvens, float chuva, float pisoMolhado)
        {
            if (!float.IsFinite(alturaSolar) || !float.IsFinite(nuvens) ||
                !float.IsFinite(chuva) || !float.IsFinite(pisoMolhado)) return 0f;
            float dia = Suave((alturaSolar - .015f) / .26f);
            float abertura = Suave((nuvens - .12f) / .26f) * (1f - Suave((nuvens - .68f) / .26f));
            float trégua = 1f - Suave((chuva - .025f) / .31f);
            float película = Suave((pisoMolhado - .16f) / .58f);
            return dia * abertura * trégua * película;
        }

        // A trilha especular da lua continua legível com nuvens esparsas,
        // mas desaparece sob o teto fechado. A luz difusa do céu não muda.
        internal static float TrilhaDoLuar(float lua, float nuvens, float chuva, float relampago)
        {
            float abertura = 1f - Suave((Unidade(nuvens) - .15f) / .72f);
            float cortina = 1f - .84f * Unidade(chuva);
            return Unidade(lua) * abertura * cortina * (1f - Unidade(relampago));
        }

        internal static float HaloUrbano(float noite, float nuvens, float pisoMolhado, float relampago) =>
            Unidade(noite) * (.08f + .26f * Unidade(nuvens) + .18f * Unidade(pisoMolhado)) *
                (1f - Unidade(relampago));

        // A faixa diurna troca de matiz e de exposição nos temporais.
        // Aproximar só a névoa noturna: depois da hora azul, antes da aurora.
        // Mesma força em ambos os alcances para não piscar ao trocar de preset.
        internal static float AjusteDaNevoa(float alturaSolar, float alcance) =>
            float.IsFinite(alcance) && alcance > 0f
                ? .125f * Suave((-alturaSolar - .46f) / .32f)
                : 0f;

        // A cor linear é única para todas as câmeras. A meia-altura do
        // casario (~16 m) ocupa mais céu no corte curto de 320 m do que a
        // 900 m. Aproxima 1 - exp2(-6,35 * 16 / alcance) de CoastalSky,
        // com uma divisão a cada mudança da paleta e sem ler a câmera.
        internal static float PesoDoZeniteNaNevoa(float alcance) =>
            float.IsFinite(alcance) && alcance > 0f ? 70.42f / (Math.Max(320f, alcance) + 35.21f) : 0f;

        internal static (float Inicio, float Fim) FaixaDaNevoa(float distancia, float umidade, bool volumetrica)
        {
            umidade = Unidade(umidade);
            const float fimNaBrumaDensa = .98f;
            float inicio = .68f + (.42f - .68f) * umidade;
            float fim = 1.12f + (fimNaBrumaDensa - 1.12f) * umidade;
            if (!volumetrica && fim > fimNaBrumaDensa)
            {
                // A névoa linear cobre toda a cor do objeto antes do recorte.
                // A curva perde inclinação até 99,5%, com margem para o near clip
                // da variante por fragmento. A faixa da bruma máxima não muda.
                const float transicao = .03f;
                float excesso = Math.Min(fim - fimNaBrumaDensa, transicao);
                fim = fimNaBrumaDensa + excesso * (1f - .5f * excesso / transicao);
            }
            return (distancia * inicio, distancia * fim);
        }

        // Nuvens finas causam pouca perda; bordas de frentes espessas
        // chegam à atenuação máxima sem quina nem mudança no relâmpago.
        internal static float TransmissaoSolarDasNuvens(float nuvens)
        {
            float t = Unidade(nuvens);
            return 1f - .42f * t * t * (3f - 2f * t);
        }

        // Um mesmo plano de volume com diferentes alturas de dissipação:
        // 1/e da densidade a ~25 m na orla e ~34 m na rodovia.
        internal static float QuedaVerticalDaNevoa(float perfil) =>
            .028f + .012f * Unidade((perfil - .85f) / .33f);

        internal static float Reflexo(float luzDoDia, float molhado, float nuvens)
        {
            float dia = Unidade(luzDoDia);
            return .75f + .30f * dia + (1f - dia) * Unidade(molhado) * (.15f - .06f * Unidade(nuvens));
        }

        // Meter saneia e limita o EV na primeira cópia congelada. As próximas
        // só repetiriam a mesma conversão FP16. Manter a textura já gravada.
        internal struct HistoricoDoFotometro
        {
            private int escrita;
            private bool copiaCongelada;
            internal int Leitura => 1 - escrita;

            internal bool Gravar(bool continuo, bool pausado, bool texturaCriada, out bool lerAnterior)
            {
                // A superfície pode se perder mesmo sem pular um quadro ao
                // retomar. Histórico ausente exige medir, em movimento ou pausa.
                lerAnterior = continuo && texturaCriada;
                bool congelar = lerAnterior && pausado;
                bool manter = congelar && copiaCongelada;
                copiaCongelada = congelar;
                if (manter) return false;
                escrita = 1 - escrita;
                return true;
            }
        }

        // Não reusar história de luminância depois de uma troca de câmera,
        // perda de quadro de render, suspensão ou transição menu ↔ mundo.
        // No mesmo mundo, reenquadrar uma foto ou abrir a pausa corta o
        // histórico de movimento, mas conserva a referência de exposição.
        internal static bool PodeAdaptar(int camera, int anterior, bool mundo, bool mundoAnterior,
            int quadro, int ultimo, float dt, bool corte = false, bool congelado = false) =>
            camera == anterior && mundo == mundoAnterior && ultimo == quadro - 1 &&
            dt >= 0f && dt <= .25f && (!corte || congelado);
    }
}
