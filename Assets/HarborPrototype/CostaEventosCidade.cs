using System;

namespace CostaLivre
{
    internal enum TipoEventoCidade
    {
        Nenhum = 0,
        BlitzPolicial = 1,
        TemporalOrla = 2,
        CarnavalOrla = 3,
        CorreioDoClube = 4,
        RitmoDaLinha = 5
    }

    [Serializable]
    internal sealed class CostaEventoCidadeFrame
    {
        public int sequence;
        public int tipo;
        public float restante;
        public float x;
        public float y;
        public float z;
        public int recompensa;
    }

    // O disparo local ocorre antes da confirmação do nível de procura. A
    // primeira amostra ainda pode chegar zerada, principalmente pela rede.
    internal struct CostaPassagemBlitz
    {
        private int visita, abordagem, perseguicao;

        internal bool Atualizar(int sequencia, float distancia, int nivel, float velocidade,
            float restante, out bool disparou)
        {
            if (sequencia > 0 && distancia <= CostaEventosCidadeRegras.RaioBlitz) visita = sequencia;
            disparou = sequencia > 0 && abordagem != sequencia &&
                CostaEventosCidadeRegras.BlitzDisparaPerseguicao(distancia, nivel, velocidade);
            if (disparou) abordagem = sequencia;
            if (sequencia <= 0) return false;
            if (abordagem == sequencia && nivel > 0) perseguicao = sequencia;
            return CostaEventosCidadeRegras.BlitzConcluida(distancia, restante, nivel, visita == sequencia, perseguicao == sequencia);
        }
    }

    // A conclusão é local; a recompensa só aparece após confirmação do
    // livro. Falha transitória não consome a ocorrência nem tenta a cada quadro.
    internal struct CostaPremioEventoSolo
    {
        private int sequencia;
        private bool concluiu, pago;
        private float retentarEm;
        internal bool Pago => pago;

        internal bool Atualizar(int atual, bool concluiuAgora, float agora)
        {
            if (sequencia != atual)
            {
                this = default;
                sequencia = atual;
            }
            if (atual <= 0 || pago || !float.IsFinite(agora)) return false;
            concluiu |= concluiuAgora;
            return concluiu && agora >= retentarEm;
        }

        internal void Confirmar(bool gravou, float agora)
        {
            if (!concluiu || pago) return;
            if (gravou) pago = true;
            else retentarEm = agora + 2f;
        }
    }

    // Carimbo de um percurso local ou de UMA conta na sala. A pontuação não
    // vem do cliente: a sala só consome poses já aceitas, na ordem das paradas.
    internal struct CostaRondaUrbana
    {
        internal const int Etapas = 3, Entregue = 300, Recebido = 400;
        internal const float VelocidadeMinima = 3f, VelocidadeMaxima = 12f, VelocidadeParada = .65f;
        private float presenca, desdeCarimbo, origemX, origemZ;
        internal int Etapa { get; private set; }
        internal bool Completa => Etapa == Etapas;
        internal bool Iniciada => Etapa != 0 || presenca > 0f;
        internal static bool Suporta(TipoEventoCidade tipo) =>
            tipo is TipoEventoCidade.CorreioDoClube or TipoEventoCidade.RitmoDaLinha;

        internal static CostaOrlaPorto.Ponto Alvo(TipoEventoCidade tipo, int etapa)
        {
            if (tipo == TipoEventoCidade.CorreioDoClube)
                return etapa switch { 0 => CostaOrlaPorto.Abrigo, 1 => CostaOrlaPorto.Mural, _ => CostaOrlaPorto.Feira };
            // Eixos da Linha 02, fora dos quatro cruzamentos e das faixas.
            return etapa switch { 0 => new(39f, 26.75f), 1 => new(69.25f, 55f), _ => new(39f, 78.25f) };
        }

        // A indicação conduz até o vão, não à parede do clube. Um ponto
        // intermediário é visual e nunca substitui a validação do carimbo.
        internal enum Guia { Objetivo, EntradaSul, EntradaNorte, SaidaNorte }
        internal static Guia Orientar(TipoEventoCidade tipo, int etapa, float x, float z, out CostaOrlaPorto.Ponto ponto)
        {
            ponto = Alvo(tipo, etapa);
            if (tipo != TipoEventoCidade.CorreioDoClube || etapa == 0) return Guia.Objetivo;
            var clube = CostaOrlaPorto.Clube;
            bool dentro = clube.Dentro(x, 0f, z, 0f);
            if (etapa == 1 && !dentro)
            {
                bool sul = z < clube.Z;
                ponto = sul ? clube.Sul : clube.Norte;
                return sul ? Guia.EntradaSul : Guia.EntradaNorte;
            }
            if (etapa == 2 && dentro)
            {
                ponto = clube.Norte;
                return Guia.SaidaNorte;
            }
            return Guia.Objetivo;
        }

        internal static float Raio(TipoEventoCidade tipo, int etapa) =>
            tipo == TipoEventoCidade.CorreioDoClube ? 1.35f : etapa == 2 ? 3.2f : 4.25f;
        private static float Permanencia(TipoEventoCidade tipo, int etapa) =>
            tipo == TipoEventoCidade.CorreioDoClube ? .45f : etapa == 2 ? 1.5f : .18f;

        // Um inteiro opcional por jogador no snapshot habitual, sem dados da conta.
        internal int Sinal(TipoEventoCidade tipo) => Completa ? Entregue :
            Etapa * 100 + Math.Min(99, (int)(100f * presenca / Permanencia(tipo, Etapa)));

        internal void Interromper() => presenca = 0f;

        internal void Avancar(TipoEventoCidade tipo, float dt, float x, float y, float z, bool aPe, bool dirige, float velocidade)
        {
            if (Completa || !Suporta(tipo) || !(dt > 0f)) return;
            bool correio = tipo == TipoEventoCidade.CorreioDoClube;
            bool ultima = Etapa == Etapas - 1;
            // Um congelamento ou pacote atrasado não carimba um ponto sozinho.
            if (!float.IsFinite(dt) || dt > .25f || !float.IsFinite(x) || !float.IsFinite(z)
                || !float.IsFinite(y) || Math.Abs(y) > .8f || !float.IsFinite(velocidade))
            {
                Interromper();
                return;
            }
            if (Etapa > 0)
            {
                float raioAnterior = Raio(tipo, Etapa - 1);
                if (Alvo(tipo, Etapa - 1).Distancia2(x, z) <= raioAnterior * raioAnterior) desdeCarimbo = 0f;
                else desdeCarimbo += dt;
            }
            bool modo = correio ? aPe && !dirige : dirige && !aPe &&
                (ultima ? Math.Abs(velocidade) <= VelocidadeParada :
                    velocidade >= VelocidadeMinima && velocidade <= VelocidadeMaxima);
            var alvo = Alvo(tipo, Etapa);
            float raio = Raio(tipo, Etapa);
            if (!modo || alvo.Distancia2(x, z) > raio * raio ||
                (correio && Etapa == 1 && !CostaOrlaPorto.Clube.Dentro(x, y, z, .2f)))
            {
                Interromper();
                return;
            }
            // Mesmo que o mundo recoloque o avatar, não salte uma perna em um tick.
            if (Etapa > 0)
            {
                var inicio = Alvo(tipo, Etapa - 1);
                float alcance = desdeCarimbo * (correio ? 12f : 50f) + raio + Raio(tipo, Etapa - 1);
                if (alcance * alcance < inicio.Distancia2(alvo.X, alvo.Z)) return;
            }
            if (presenca == 0f) { origemX = x; origemZ = z; }
            float dx = x - origemX, dz = z - origemZ;
            float deslocamento2 = dx * dx + dz * dz;
            // Um velocímetro sozinho não comprova a travessia. Também não
            // conte como parada um carro que ainda está deslizando.
            if (!correio && ultima && deslocamento2 > 1f)
            {
                Interromper();
                return;
            }
            presenca += dt;
            if (presenca + .00001f < Permanencia(tipo, Etapa) ||
                (!correio && !ultima && deslocamento2 < .35f * .35f)) return;
            Etapa++;
            presenca = desdeCarimbo = 0f;
        }
    }

    internal static class CostaEventosCidadeRegras
    {
        internal const int Tipos = (int)TipoEventoCidade.RitmoDaLinha;
        internal const int Todos = (1 << Tipos) - 1;
        internal const int BonusCorreio = 340, BonusDaLinha = 420;
        internal const float PrimeiroMin = 75f, PrimeiroMax = 105f;
        internal const float IntervaloMin = 135f, IntervaloMax = 225f;
        internal const float DuracaoEvento = 90f;
        internal const float RaioBlitz = 26f;
        internal const float RaioCarnaval = 42f;
        internal const float VelocidadeFurarBlitz = 11f;
        internal const int BonusBlitz = 250;
        internal const int BonusTemporal = 300;
        internal const int BonusCarnaval = 220;
        internal const float MultiplicadorAtritoTemporal = 0.72f;

        private static bool Finito(float valor)
        {
            return !float.IsNaN(valor) && !float.IsInfinity(valor);
        }

        internal static bool ValidarQuadro(CostaEventoCidadeFrame quadro)
        {
            if (quadro == null) return false;
            if (quadro.tipo < 0 || quadro.tipo > Tipos) return false;
            if (quadro.sequence < 0 || quadro.tipo > 0 && quadro.sequence == 0) return false;
            if (CostaRondaUrbana.Suporta((TipoEventoCidade)quadro.tipo))
            {
                var inicio = CostaRondaUrbana.Alvo((TipoEventoCidade)quadro.tipo, 0);
                if (inicio.Distancia2(quadro.x, quadro.z) > .0001f || quadro.y != 0f ||
                    quadro.recompensa != BonusPorEvento((TipoEventoCidade)quadro.tipo)) return false;
            }
            if (quadro.recompensa < 0 || quadro.recompensa > 1000) return false;
            if (!Finito(quadro.x) || !Finito(quadro.y) || !Finito(quadro.z) || !Finito(quadro.restante))
            {
                return false;
            }
            return quadro.restante >= 0f && quadro.restante <= DuracaoEvento + 1f;
        }

        // Embaralhar sem reposição. Também na virada de ciclo, a primeira
        // atividade não pode ser a que acabou de expirar.
        internal static TipoEventoCidade ProximoTipo(TipoEventoCidade anterior, int seed, int disponiveis = Todos)
        {
            int proibido = (int)anterior is > 0 and <= Tipos ? 1 << ((int)anterior - 1) : 0;
            int candidatos = disponiveis & Todos & ~proibido;
            if (candidatos == 0) candidatos = Todos & ~proibido;
            uint hash = unchecked((uint)seed * 2654435761u) ^ 0x9E3779B9u;
            hash ^= hash >> 16;
            hash = unchecked(hash * 0x85ebca6bu);
            hash ^= hash >> 13;
            int quantidade = 0;
            for (int b = candidatos; b != 0; b &= b - 1) quantidade++;
            int salto = (int)(hash % (uint)quantidade);
            for (int i = 0; i < Tipos; i++)
                if ((candidatos & (1 << i)) != 0 && salto-- == 0)
                    return (TipoEventoCidade)(i + 1);
            throw new InvalidOperationException("Ciclo de eventos vazio");
        }

        internal static bool BlitzDisparaPerseguicao(float dist, int nivel, float vel)
        {
            return dist <= RaioBlitz && (nivel >= 1 || vel >= VelocidadeFurarBlitz);
        }

        internal static bool BlitzConcluida(float distancia, float restante, int nivel, bool visitou, bool houvePerseguicao) =>
            visitou && nivel == 0 && ((restante <= 5f && distancia > RaioBlitz) || houvePerseguicao);

        internal static int BonusPorEvento(TipoEventoCidade tipo)
        {
            switch (tipo)
            {
                case TipoEventoCidade.BlitzPolicial: return BonusBlitz;
                case TipoEventoCidade.TemporalOrla: return BonusTemporal;
                case TipoEventoCidade.CarnavalOrla: return BonusCarnaval;
                case TipoEventoCidade.CorreioDoClube: return BonusCorreio;
                case TipoEventoCidade.RitmoDaLinha: return BonusDaLinha;
                default: return 0;
            }
        }

        internal static float MultiplicadorAtrito(TipoEventoCidade tipo, float intensidade)
        {
            if (tipo != TipoEventoCidade.TemporalOrla || intensidade <= 0f)
            {
                return 1f;
            }
            float t = intensidade > 1f ? 1f : intensidade;
            return 1f - (1f - MultiplicadorAtritoTemporal) * t;
        }
    }

    internal sealed class CostaDiretorEventos
    {
        private TipoEventoCidade _ultimoTipo;
        private int _seedInicial, disponiveis;

        internal TipoEventoCidade Tipo { get; private set; }
        internal float ProximoEm { get; private set; }
        internal float Restante { get; private set; }
        internal int Sequencia { get; private set; }
        internal bool IniciouAgora { get; private set; }
        internal bool TerminouAgora { get; private set; }
        internal float X { get; private set; }
        internal float Y { get; private set; }
        internal float Z { get; private set; }

        internal CostaDiretorEventos(int seed = 0)
        {
            _seedInicial = seed;
            Reset(seed);
        }

        private readonly CostaEventoCidadeFrame quadroCache = new CostaEventoCidadeFrame();

        internal void Atualizar(float dt, bool pausado, int seed)
        {
            IniciouAgora = false;
            TerminouAgora = false;

            if (pausado || !float.IsFinite(dt) || dt <= 0f)
            {
                return;
            }

            if (Tipo == TipoEventoCidade.Nenhum)
            {
                ProximoEm -= dt;
                if (ProximoEm <= 0f)
                {
                    ProximoEm = 0f;
                    if (disponiveis == 0) disponiveis = CostaEventosCidadeRegras.Todos;
                    var proximo = CostaEventosCidadeRegras.ProximoTipo(_ultimoTipo, unchecked(seed + Sequencia), disponiveis);
                    AtivarEvento(proximo, CostaEventosCidadeRegras.DuracaoEvento);
                }
            }
            else
            {
                Restante -= dt;
                if (Restante <= 0f)
                {
                    Restante = 0f;
                    _ultimoTipo = Tipo;
                    Tipo = TipoEventoCidade.Nenhum;
                    X = 0f;
                    Y = 0f;
                    Z = 0f;
                    TerminouAgora = true;
                    ProximoEm = CalcularIntervalo(seed + Sequencia);
                }
            }
        }

        internal void Forcar(TipoEventoCidade tipo, float duracao = CostaEventosCidadeRegras.DuracaoEvento)
        {
            IniciouAgora = false;
            TerminouAgora = false;

            if (tipo == TipoEventoCidade.Nenhum)
            {
                _ultimoTipo = Tipo != TipoEventoCidade.Nenhum ? Tipo : _ultimoTipo;
                Tipo = TipoEventoCidade.Nenhum;
                Restante = 0f;
                X = 0f;
                Y = 0f;
                Z = 0f;
                TerminouAgora = true;
                ProximoEm = CalcularIntervalo(_seedInicial + Sequencia);
                return;
            }

            if ((int)tipo < 1 || (int)tipo > CostaEventosCidadeRegras.Tipos) return;
            float d = duracao > 0f && float.IsFinite(duracao)
                ? Math.Min(duracao, CostaEventosCidadeRegras.DuracaoEvento) : CostaEventosCidadeRegras.DuracaoEvento;
            AtivarEvento(tipo, d);
        }

        internal void Reset()
        {
            Reset(_seedInicial);
        }

        internal void Reset(int seed)
        {
            _seedInicial = seed;
            _ultimoTipo = TipoEventoCidade.Nenhum;
            disponiveis = CostaEventosCidadeRegras.Todos;
            Tipo = TipoEventoCidade.Nenhum;
            Sequencia = 0;
            Restante = 0f;
            X = 0f;
            Y = 0f;
            Z = 0f;
            IniciouAgora = false;
            TerminouAgora = false;
            ProximoEm = CalcularIntervalo(seed, primeiro: true);
        }

        internal CostaEventoCidadeFrame CapturarQuadro()
        {
            if (Tipo == TipoEventoCidade.Nenhum)
            {
                return null;
            }

            quadroCache.sequence = Sequencia;
            quadroCache.tipo = (int)Tipo;
            quadroCache.restante = Restante;
            quadroCache.x = X;
            quadroCache.y = Y;
            quadroCache.z = Z;
            quadroCache.recompensa = CostaEventosCidadeRegras.BonusPorEvento(Tipo);
            return quadroCache;
        }

        private void AtivarEvento(TipoEventoCidade tipo, float duracao)
        {
            Tipo = tipo;
            Restante = duracao;
            ProximoEm = 0f;
            disponiveis &= ~(1 << ((int)tipo - 1));
            Sequencia = Sequencia == int.MaxValue ? 1 : Sequencia + 1;
            IniciouAgora = true;
            AplicarAncora(tipo);
        }

        private void AplicarAncora(TipoEventoCidade tipo)
        {
            switch (tipo)
            {
                case TipoEventoCidade.BlitzPolicial:
                    X = 0f;
                    Y = 0f;
                    Z = 180f;
                    break;
                case TipoEventoCidade.TemporalOrla:
                    X = 35f;
                    Y = 0f;
                    Z = 220f;
                    break;
                case TipoEventoCidade.CarnavalOrla:
                    X = 52f;
                    Y = 0f;
                    Z = 260f;
                    break;
                case TipoEventoCidade.CorreioDoClube:
                case TipoEventoCidade.RitmoDaLinha:
                    var alvo = CostaRondaUrbana.Alvo(tipo, 0);
                    X = alvo.X;
                    Y = 0f;
                    Z = alvo.Z;
                    break;
                default:
                    X = 0f;
                    Y = 0f;
                    Z = 0f;
                    break;
            }
        }

        private static float CalcularIntervalo(int seed, bool primeiro = false)
        {
            uint hash = unchecked((uint)seed * 1664525u + 1013904223u);
            float frac = (hash & 0xFFFFu) / 65535f;
            float min = primeiro ? CostaEventosCidadeRegras.PrimeiroMin : CostaEventosCidadeRegras.IntervaloMin;
            float max = primeiro ? CostaEventosCidadeRegras.PrimeiroMax : CostaEventosCidadeRegras.IntervaloMax;
            return min + (max - min) * frac;
        }
    }
}
