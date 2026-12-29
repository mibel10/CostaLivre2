using System;
using Estilo = CostaLivre.CostaVehicle.Style;

namespace CostaLivre
{
    // Apresentação local: só lê o chassi e o clima. Não toca no relógio do
    // anfitrião, nos comandos, no estado compartilhado nem na física das rodas.
    internal struct CostaSomDeConducao
    {
        internal struct Leitura
        {
            internal Estilo Estilo;
            internal float Velocidade, Limite, Pedal, DanosNaFrente, DanosAtras, PressaoDoTurbo;
            internal int NivelDeEscape;
            internal bool VidroQuebrado, EmChamas, Nitro, Derrapando, Freando, Cabine;
        }

        internal readonly struct Timbre
        {
            internal readonly float Base, Faixa, Ganho, Queda, Posicao;
            internal Timbre(float tom, float faixa, float ganho, float queda, float posicao)
            {
                Base = tom; Faixa = faixa; Ganho = ganho; Queda = queda; Posicao = posicao;
            }
        }

        // Posição longitudinal também identifica de qual painel vem a avaria.
        internal static Timbre Perfil(Estilo categoria) => categoria switch
        {
            Estilo.Compact => new(.90f, .44f, .92f, .105f, .72f),
            Estilo.Executive => new(.67f, .31f, .84f, .080f, .82f),
            Estilo.Kombi => new(.65f, .32f, 1.08f, .14f, -.94f),
            Estilo.Caminhao => new(.54f, .33f, 1.17f, .12f, 2.45f),
            Estilo.Guincho => new(.58f, .43f, 1.13f, .13f, 2.05f),
            Estilo.Ambulancia => new(.63f, .48f, 1.03f, .10f, 1.91f),
            Estilo.Voluta => new(.84f, .63f, 1.04f, .14f, -.85f),
            Estilo.Arraia => new(.72f, .76f, 1.14f, .17f, -1.23f),
            Estilo.Vertice => new(.66f, .65f, 1.12f, .13f, -.86f),
            Estilo.Super => new(.75f, .56f, 1.07f, .13f, -.70f),
            Estilo.Track => new(.81f, .61f, 1.08f, .15f, -.82f),
            Estilo.Vento => new(.79f, .77f, 1.10f, .17f, -1.12f),
            Estilo.Duna => new(.62f, .52f, 1.06f, .12f, .97f),
            Estilo.Samba => new(.86f, .46f, .95f, .11f, .68f),
            Estilo.Brasa => new(.92f, .42f, .90f, .10f, .74f),
            Estilo.Vila => new(.71f, .40f, .96f, .115f, .78f),
            Estilo.Serra => new(.64f, .49f, 1.10f, .125f, .95f),
            Estilo.Falcao => new(.78f, .59f, 1.06f, .135f, -.74f),
            Estilo.Lince => new(.87f, .54f, 1.02f, .12f, .70f),
            Estilo.Furia => new(.70f, .72f, 1.16f, .16f, -1.05f),
            Estilo.Corvo => new(.68f, .79f, 1.18f, .18f, -1.18f),
            Estilo.StreetBike => new(.93f, .63f, 1f, .105f, .02f),
            Estilo.Cruiser => new(.61f, .41f, 1.11f, .095f, .03f),
            Estilo.Flecha => new(.98f, .69f, 1.05f, .11f, .01f),
            Estilo.Scooter => new(1.06f, .48f, .84f, .09f, .01f),
            Estilo.Cross => new(.88f, .58f, 1.04f, .11f, .02f),
            Estilo.Superbike => new(1.04f, .76f, 1.12f, .14f, .01f),
            Estilo.Picape => new(.63f, .48f, 1.09f, .12f, .92f),
            Estilo.Conversivel => new(.82f, .62f, 1.05f, .135f, -.76f),
            Estilo.Muscle => new(.62f, .64f, 1.20f, .165f, .88f),
            _ => new(.74f, .45f, 1f, .12f, .72f)
        };

        internal enum Gravacao { Rua, Esportivo, Moto, Pesado }

        internal static Gravacao FamiliaSonora(Estilo estilo) => estilo switch
        {
            Estilo.Cruiser or Estilo.StreetBike or Estilo.Flecha or
                Estilo.Scooter or Estilo.Cross or Estilo.Superbike => Gravacao.Moto,
            Estilo.Caminhao or Estilo.Guincho or Estilo.Ambulancia or Estilo.Kombi => Gravacao.Pesado,
            Estilo.Super or Estilo.Track or Estilo.Vento or Estilo.Voluta or Estilo.Vertice or
                Estilo.Arraia or Estilo.Furia or Estilo.Corvo or Estilo.Falcao or
                Estilo.Conversivel or Estilo.Muscle => Gravacao.Esportivo,
            _ => Gravacao.Rua
        };

        // A rua e o carro do jogador compartilham a identidade, não o
        // estado do motor. Tráfego usa só a rotação aparente e um loop.
        internal static (float Tom, float Ganho, float Posicao) Passagem(Estilo estilo, float velocidade)
        {
            var perfil = Perfil(estilo);
            float v = Normal(velocidade);
            return (perfil.Base + v * (.39f + .72f * perfil.Faixa),
                perfil.Ganho * (.68f + .44f * v), perfil.Posicao);
        }

        // Ganhos nas gravações já carregadas de vento e trânsito. Pontos
        // entre bairros voltam suavemente ao leito da orla.
        internal static (float Vento, float Rua) Bairro(float z, float calado, float vertice, float costaRosa)
        {
            static float Peso(float distancia)
            {
                float t = Normal(1f - (Math.Abs(distancia) - 22f) / 62f);
                return t * t * (3f - 2f * t);
            }
            float c = Peso(z - calado), a = Peso(z - vertice), v = Peso(z - costaRosa);
            return (1f - .10f * c - .22f * a + .21f * v, 1f + .15f * c + .22f * a - .20f * v);
        }

        internal readonly struct AfinacaoDeEscape
        {
            internal readonly float Tom, Presenca, Filtro, Lado;
            internal AfinacaoDeEscape(float tom, float presenca, float filtro, float lado)
            { Tom = tom; Presenca = presenca; Filtro = filtro; Lado = lado; }
        }

        // Cada escapamento muda o timbre e a abertura, não o volume
        // global. O original continua idêntico, inclusive nas motos.
        internal static AfinacaoDeEscape PerfilDoEscape(int nivel) => nivel switch
        {
            1 => new(.86f, 1.22f, .45f, .61f),
            2 => new(.80f, 1.47f, .37f, .495f),
            3 => new(.76f, 1.68f, .30f, .38f),
            _ => new(.92f, 1f, .52f, 0f)
        };

        private static readonly float[] Faixas = { 0f, .17f, .33f, .52f, .73f, .90f, 1.15f };
        private bool iniciou, estavaEmRe;
        private float pulso, fase, engateEm, pedalAnterior, pressaoAnterior, valvulaEm;
        internal int Marcha { get; private set; }
        internal float Carga { get; private set; }
        internal float Cabine { get; private set; }
        internal float Tom { get; private set; }
        internal float Volume { get; private set; }
        internal float Escape { get; private set; }
        internal float Valvula { get; private set; }
        internal float Posicao { get; private set; }

        private static float Normal(float valor) => float.IsFinite(valor) ? Math.Clamp(valor, 0f, 1f) : 0f;

        // Use a envoltória já suavizada pela sala física (p.ex. garagem do
        // Café do Cais). A lataria segura o retorno da sala; acelerar debaixo
        // do teto realça mais a reflexão do escape do que a do bloco.
        internal static float RetornoDaSala(float sala, float cabine, float carga, bool escape)
        {
            float dentro = Normal(sala);
            if (dentro <= .02f) return .18f;
            float reflexao = dentro * dentro * (3f - 2f * dentro);
            float envio = (escape ? .52f : .39f) + .21f * Normal(carga);
            return .18f + envio * reflexao * (1f - .58f * Normal(cabine));
        }

        internal static int SelecionarMarcha(float velocidade, int anterior)
        {
            int marcha = Math.Clamp(anterior, 0, Faixas.Length - 2);
            while (marcha < Faixas.Length - 2 && velocidade > Faixas[marcha + 1] + .019f) marcha++;
            while (marcha > 0 && velocidade < Faixas[marcha] - .025f) marcha--;
            return marcha;
        }

        // A ré é uma relação única e o pedal contrário primeiro freia.
        // Só soa o engate isolado: entrada no carro, salto da pose de rede
        // e teleportes através de várias relações nunca geram uma rajada.
        internal bool Atualizar(in Leitura l, float dt)
        {
            dt = float.IsFinite(dt) ? Math.Clamp(dt, 0f, .10f) : 0f;
            var perfil = Perfil(l.Estilo);
            bool moto = l.Estilo is Estilo.StreetBike or Estilo.Cruiser or Estilo.Flecha;
            bool re = l.Velocidade < -.05f;
            float rapidez = float.IsFinite(l.Velocidade) ? Math.Abs(l.Velocidade) : 0f;
            float v = l.Limite > 0f ? Normal(rapidez / l.Limite) : 0f;
            Carga = l.Pedal * l.Velocidade < 0f || (l.Freando && !l.Derrapando) ? 0f : Normal(Math.Abs(l.Pedal));
            float pedal = Normal(l.Pedal);
            float pressao = Normal(l.PressaoDoTurbo);
            // Somente a transição de soltar o acelerador com a turbina cheia.
            // Sem rajada na entrada, parada, marcha a ré ou troca do ouvinte.
            valvulaEm = Math.Max(0f, valvulaEm - dt);
            Valvula = iniciou && !l.EmChamas && !re && rapidez > 3f && pedal < .14f &&
                pedalAnterior > .45f && pressaoAnterior > .50f && valvulaEm == 0f ? pressaoAnterior : 0f;
            if (Valvula > 0f) valvulaEm = .38f;
            pedalAnterior = pedal;
            pressaoAnterior = pressao;
            Posicao = perfil.Posicao;
            int antes = Marcha;
            Marcha = re ? 0 : SelecionarMarcha(v, antes);
            engateEm = Math.Max(0f, engateEm - dt);
            bool engate = iniciou && !re && !estavaEmRe && Marcha == antes + 1 &&
                Carga > .2f && !l.Derrapando && engateEm <= 0f;
            if (engate) engateEm = .23f;
            pulso = re ? 0f : engate ? 1f : Math.Max(0f, pulso - dt * 6.2f);
            estavaEmRe = re;
            float giro = re ? Normal(rapidez / (moto ? 3f : 7f)) * .74f :
                Normal((v - Faixas[Marcha]) / (Faixas[Marcha + 1] - Faixas[Marcha])) * .76f + v * .21f;
            giro = Math.Max(giro, Carga * (l.Derrapando ? .76f : .39f));
            float vedacao = !l.Cabine || moto ? 0f : l.VidroQuebrado ? .31f : 1f;
            Cabine = iniciou ? Cabine + (vedacao - Cabine) * (1f - MathF.Exp(-11f * dt)) : vedacao;
            iniciou = true;

            float dano = l.EmChamas ? 1f : Normal(Posicao < 0f ? l.DanosAtras : l.DanosNaFrente);
            fase = (fase + dt * (2.4f + giro * 3.2f)) % 1f;
            float falha = dano > .02f ? dano * (.5f + .5f * MathF.Sin(6.2831853f * fase)) : 0f;
            Tom = Math.Clamp(perfil.Base + giro * perfil.Faixa + (l.Nitro ? .09f : 0f)
                - perfil.Queda * pulso - .065f * falha, .55f, 1.58f);
            Volume = (.085f + v * .095f + Carga * .125f + (l.Nitro ? .028f : 0f))
                * perfil.Ganho * (moto ? .86f : 1f) * (1f - .27f * pulso)
                * (1f - .29f * falha) * (1f - .24f * Cabine);
            Escape = moto && l.NivelDeEscape == 0 ? 0f : (.10f + Carga * .22f) * (.48f + v * .52f) * (1f - pulso * .71f)
                * (1f - Cabine * .68f) * (1f + Normal(l.DanosAtras) * .23f);
            if (l.NivelDeEscape > 0)
            {
                var afinacao = PerfilDoEscape(l.NivelDeEscape);
                // O celular também ouve a diferença sem uma segunda voz em loop.
                Tom = Math.Max(.55f, Tom + (afinacao.Tom - .92f) * (.32f + .62f * Carga));
                Volume = Math.Min(.46f, Volume * (1f + (afinacao.Presenca - 1f) * .33f * Carga));
                Escape = Math.Min(.63f, Escape * afinacao.Presenca * (moto ? .72f : 1f));
            }
            if (pressao > 0f && !l.EmChamas)
                Tom = Math.Min(1.58f, Tom + .065f * pressao * pedal * (1f - .55f * Cabine));
            return engate;
        }

        // Inversa da aderência climática (antes do tuning e da avaria).
        private static readonly float PerdaNaChuva = 1f - CostaClimaVisual.Aderencia(1f, 0f, 0f, 0f);
        internal static float Umidade(float aderencia) => Normal((1f - aderencia) / PerdaNaChuva);

        internal enum Textura { Pavimento, Solta, Metal, Madeira, Agua, Aro, Silencio }

        // Mesma lógica tanto para a frenagem como para o rolamento. Em
        // asfalto seco, não simule atrito de frenagem durante um passeio.
        internal static (Textura Som, float Ganho, float Tom) Pneu(Textura piso, float aderencia,
            bool rodando, bool furado, bool moto, float cabine)
        {
            float agua = Umidade(aderencia);
            float ganho = (1f - .40f * Normal(cabine)) * (moto ? .75f : 1f);
            switch (piso)
            {
                case Textura.Solta:
                    return (piso, ganho, .79f);
                case Textura.Madeira: case Textura.Metal:
                    return (piso, ganho * .76f, .72f);
                case Textura.Agua:
                    return (piso, ganho * 1.65f, .90f);
                case Textura.Pavimento when agua > (rodando ? .24f : .52f):
                    return (Textura.Agua, ganho * (.70f + .95f * agua), .90f);
                case Textura.Pavimento when !rodando:
                    return (piso, ganho * (1f - .44f * agua), moto ? 1.12f : 1f);
                case Textura.Pavimento when furado:
                    return (Textura.Aro, ganho, .69f);
                default:
                    return (Textura.Silencio, 0f, 1f);
            }
        }

        internal static (float Ganho, float Tom) Batida(float perda, float incidencia, float cabine)
        {
            float forca = Normal((perda - 2.5f) / 14f);
            float normal = Normal(incidencia);
            return ((.15f + .44f * forca) * (.68f + .32f * normal) * (1f - .28f * Normal(cabine)),
                1.11f - .28f * forca - .10f * normal);
        }

        private float metros, intervalo;
        internal bool Rolar(float velocidade, float dt, bool movel, bool irregular)
        {
            if (!(velocidade > 3f) || !float.IsFinite(velocidade) || !(dt > 0f) ||
                !float.IsFinite(dt) || !irregular)
            {
                metros = 0f;
                return false;
            }
            dt = Math.Min(dt, .10f);
            intervalo = Math.Max(0f, intervalo - dt);
            metros += Math.Min(velocidade, 100f) * dt;
            if (intervalo > 0f || metros < 3.7f) return false;
            intervalo = movel ? .44f : .29f;
            metros = 0f;
            return true;
        }
    }

    // Ping sonoro em sequência sem sobrepor uma fila de confirmações idênticas.
    // Não filtra notificações, transações ou progresso, só a reprodução local.
    internal struct CostaSomInteracao
    {
        internal enum Resposta { Nenhuma, Negada, Terminal, Atendimento, Transacao, Pagamento }

        // Avisos de CostaInteriors.Notice e CostaSession.FormatNotice.
        // Outros eventos têm canais próprios (por exemplo, prêmio de corrida).
        internal static Resposta Interpretar(int aviso) => aviso switch
        {
            23 or 24 or 35 or 37 or 41 => Resposta.Negada,
            >= 25 and <= 33 => Resposta.Terminal,
            34 => Resposta.Atendimento,
            36 => Resposta.Transacao,
            // Ocorrências, venda do grupo, banco, salário, carga e Orla.
            // Não tocar por simples crédito em fila (49) ou pendência (55).
            15 or 16 or 17 or 21 or 38 or 40 or 45 or 54 => Resposta.Pagamento,
            _ => Resposta.Nenhuma
        };

        private float anterior;
        private int sequencia;
        internal bool Tentar(float agora, out float tom)
        {
            float intervalo = agora - anterior;
            tom = 1f;
            if (sequencia > 0 && intervalo >= 0f && intervalo < .085f) return false;
            sequencia = sequencia > 0 && intervalo >= 0f && intervalo < .85f ? Math.Min(6, sequencia + 1) : 1;
            anterior = agora;
            tom = CostaFeelConfig.PitchCombo(sequencia);
            return true;
        }
    }
}
