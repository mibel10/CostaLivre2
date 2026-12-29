using System;

namespace CostaLivre
{
    internal enum FaseProcura { Nenhuma, Aviso, Contato, Busca, Refugio }

    internal struct CostaHudProcura
    {
        private int nivelAnterior;
        private FaseProcura faseAnterior;
        private bool ptAnterior;
        private string texto;

        internal string Rotulo(int nivel, int teto, FaseProcura fase, bool pt)
        {
            nivel = Math.Clamp(nivel, 0, Math.Max(0, teto));
            if (nivel == 0) return string.Empty;
            if (nivel == nivelAnterior && fase == faseAnterior && pt == ptAnterior)
                return texto;
            (nivelAnterior, faseAnterior, ptAnterior) = (nivel, fase, pt);
            string estado = fase switch
            {
                FaseProcura.Aviso => pt ? "A CAMINHO" : "RESPONDING",
                FaseProcura.Contato => pt ? "EM CONTATO" : "IN CONTACT",
                FaseProcura.Busca => pt ? "EM BUSCA" : "SEARCHING",
                FaseProcura.Refugio => pt ? "REFÚGIO" : "REFUGE",
                _ => null
            };
            texto = estado == null ? (pt ? "PROCURADO " : "WANTED ") + nivel :
                $"{nivel} · {estado}";
            return texto;
        }

        internal static string BuscaSemPrazo(bool comSaque, bool pt) => comSaque
            ? (pt ? "BUSCA · Saque na mochila" : "SEARCH · Loot in your bag")
            : (pt ? "BUSCA EM ANDAMENTO" : "SEARCH IN PROGRESS");
    }

    internal readonly struct PitImpulso
    {
        internal readonly float Lateral, Giro, Duracao, Dano;

        internal PitImpulso(float lateral, float giro, float duracao, float dano)
        {
            Lateral = lateral;
            Giro = giro;
            Duracao = duracao;
            Dano = dano;
        }
    }

    // A vistoria é um acontecimento do bairro, sem criar nível de procura.
    // Cada destino exige chegada e uma pausa contínua, além de prazo global.
    internal struct CostaRondaDeBairro
    {
        private float fim, observarAte;
        private int etapa, inicio;
        internal bool Ativa => fim > 0f;
        internal bool Observando => observarAte > 0f;
        internal int Ponto => etapa == 0 ? -1 : (inicio + (etapa - 1) * 2) & 3;

        internal void Iniciar(float agora, int variante)
        {
            this = default;
            if (!float.IsFinite(agora)) return;
            inicio = variante & 3;
            fim = agora + 22f;
        }

        internal bool Atualizar(float agora, bool chegou, bool interrompida)
        {
            if (!Ativa || interrompida || !float.IsFinite(agora) || agora >= fim)
            {
                this = default;
                return false;
            }
            if (!chegou) observarAte = 0f;
            else if (!Observando) observarAte = agora + (etapa == 0 ? 1.4f : .86f);
            else if (agora >= observarAte)
            {
                observarAte = 0f;
                if (++etapa >= 3)
                {
                    this = default;
                    return false;
                }
            }
            return true;
        }
    }

    // O início é rotativo mesmo quando todas as rotas caem juntas. A fila
    // prioritária atende a ocorrência antes do passeio, sem adiar o relógio
    // dos agentes que ainda não receberam uma tentativa de navegação.
    internal struct CostaTurnoDaPatrulha
    {
        private int cursor, saldo;
        internal int Iniciar(int total, bool leve)
        {
            if (total <= 0) { this = default; return 0; }
            int inicio = cursor % total;
            saldo = Math.Min(total, leve ? 3 : 5);
            cursor = (inicio + saldo) % total;
            return inicio;
        }

        internal bool Reservar()
        {
            if (saldo == 0) return false;
            saldo--;
            return true;
        }
    }

    internal enum AcaoDeManobra { Livre, Recuar, Desviar, Esperar }

    // Movimento de carrinhos NPC. A rota dá uma direção desejada; o integrador
    // fornece somente o deslocamento solicitado. A cena sempre decide se é livre.
    internal struct CostaManobraViatura
    {
        internal AcaoDeManobra Acao { get; private set; }
        private float tempo, semAvanco, lento, fluindo, distanciaDeDesvio;
        private int tentativas;
        internal int Lado { get; private set; }
        internal bool Presa => tentativas >= 3 && Acao == AcaoDeManobra.Esperar;

        internal void Confirmar(float dt, float avancou, bool bateu, bool longe, int indice)
        {
            if (!(dt > 0f) || !float.IsFinite(dt) || !float.IsFinite(avancou)) return;
            if (!longe)
            {
                this = default;
                return;
            }

            tempo += dt;
            switch (Acao)
            {
                case AcaoDeManobra.Recuar:
                    if (bateu || tempo >= .63f) Trocar(AcaoDeManobra.Desviar);
                    return;
                case AcaoDeManobra.Desviar:
                    distanciaDeDesvio += Math.Max(0f, avancou);
                    if (bateu) Trocar(AcaoDeManobra.Esperar);
                    else if (tempo >= .85f)
                        Trocar(distanciaDeDesvio < .25f ? AcaoDeManobra.Esperar : AcaoDeManobra.Livre);
                    return;
                case AcaoDeManobra.Esperar:
                    if (tempo >= .44f + .21f * tentativas) Trocar(AcaoDeManobra.Livre);
                    return;
            }

            // Distingue o trânsito momentaneamente parado de uma curva sem
            // saída; o carro que voltou a andar cancela o histórico do nó.
            lento = avancou < dt * .38f ? lento + dt : 0f;
            semAvanco = bateu && avancou < dt * .16f ? semAvanco + dt : 0f;
            fluindo = !bateu && avancou > dt ? fluindo + dt : 0f;
            if (fluindo > 1.8f) tentativas = 0;
            if (semAvanco < .50f && lento < 1.9f) return;

            Lado = Lado != 0 ? -Lado : (indice & 1) == 0 ? 1 : -1;
            tentativas = Math.Min(tentativas + 1, 3);
            Trocar(AcaoDeManobra.Recuar);
        }

        private void Trocar(AcaoDeManobra proxima)
        {
            tempo = semAvanco = lento = fluindo = distanciaDeDesvio = 0f;
            Acao = proxima;
        }

        internal readonly float Passo(ref float velocidade, float dt, float distancia, float limite,
            float alinhamento, float folga)
        {
            if (!(dt > 0f) || !float.IsFinite(dt) || !float.IsFinite(velocidade) ||
                !float.IsFinite(distancia) || !float.IsFinite(limite) || !float.IsFinite(alinhamento) ||
                !float.IsFinite(folga) || folga < 0f || limite < 0f)
            {
                if (!float.IsFinite(velocidade)) velocidade = 0f;
                return 0f;
            }
            float livre = Math.Max(0f, distancia - folga);
            bool re = Acao == AcaoDeManobra.Recuar;
            if (Acao == AcaoDeManobra.Esperar || livre <= 0f)
            {
                velocidade = 0f;
                return 0f;
            }

            const float aceleracao = 14f, freio = 19f;
            float desejada;
            if (re) desejada = -3.5f;
            else
            {
                float curva = Math.Clamp((alinhamento + .08f) * .93f, 0f, 1f);
                float teto = Acao == AcaoDeManobra.Desviar ? 5f : limite;
                desejada = Math.Min(teto * curva, MathF.Sqrt(2f * freio * livre));
            }

            // Uma inversão nunca percorre dois sentidos com a mesma varredura.
            if (re ? velocidade > 0f : velocidade < 0f) velocidade = 0f;
            float diferenca = desejada - velocidade;
            float taxa = Math.Abs(desejada) < Math.Abs(velocidade) ? freio : aceleracao;
            float rampa = Math.Min(dt, Math.Abs(diferenca) / taxa);
            float fim = rampa < dt ? desejada : velocidade + Math.Sign(diferenca) * taxa * rampa;
            float percurso = (velocidade + fim) * .5f * rampa + fim * (dt - rampa);
            velocidade = fim;
            if (percurso <= livre) return percurso;
            velocidade = 0f;
            return livre;
        }
    }

    internal static class CostaPerseguicaoRegras
    {
        internal const float PitDuracaoMax = .8f;
        internal const float CooldownViatura = 6f;
        internal const float ImunidadeAlvo = 4f;
        internal const float MultiplicadorBlindado = 1.6f;
        internal const float SwatSegundos = 20f;
        internal const float CamaraLentaEscala = .35f;
        internal const float CamaraLentaDuracao = .2f;

        internal const int MaxViaturas = 6;
        internal const int ViaturasMobileMax = 4;

        private static readonly int[] ViaturasPorNivel = { 0, 1, 2, 4, 5, 6 };
        private static readonly float[] TetoVelocidade = { 10.5f, 14f, 20f, 26f, 32f, 36f };

        internal static int Viaturas(int nivel, bool mobile)
        {
            if (nivel <= 0)
                return 0;

            int idx = ClampInt(nivel, 1, 6) - 1;
            int total = ViaturasPorNivel[idx];
            return mobile ? Math.Min(total, ViaturasMobileMax) : total;
        }

        internal static float VelocidadePerseguicao(int nivel, float velocidadeAlvo)
        {
            if (nivel <= 0)
                return 0f;

            int idx = ClampInt(nivel, 1, 6) - 1;
            return Math.Min(Math.Max(10.5f, velocidadeAlvo * 1.05f), TetoVelocidade[idx]);
        }

        internal static bool JanelaDePit(float lateral, float avanco, float anguloGraus, float velocidadeAlvo)
        {
            return Math.Abs(lateral) <= 2.6f
                && avanco >= -2.2f
                && avanco <= 0.6f
                && Math.Abs(anguloGraus) <= 35f
                && velocidadeAlvo >= 8f;
        }

        internal static PitImpulso CalcularPit(float velocidadeAlvo, float velocidadeAgressor, int lado, bool blindado)
        {
            int l = lado < 0 ? -1 : 1;
            float mult = blindado ? MultiplicadorBlindado : 1f;
            float lateral = l * Clamp(3f + .25f * Math.Abs(velocidadeAgressor - velocidadeAlvo) + .12f * velocidadeAlvo, 3f, 9f) * mult;
            float giro = l * Clamp(140f + 6f * velocidadeAlvo, 140f, 320f) * (blindado ? 1.25f : 1f);
            float duracao = Clamp(.45f + .012f * velocidadeAlvo, .45f, PitDuracaoMax);
            float dano = Clamp(.6f * velocidadeAlvo, 4f, 22f) * mult;
            return new PitImpulso(lateral, giro, duracao, dano);
        }

        internal static float IntensidadePit(float restante, float duracao)
        {
            if (duracao <= 0f)
                return 0f;

            float k = Clamp(restante / duracao, 0f, 1f);
            return k * k;
        }

        internal static bool CamaraLentaPermitida(bool online, bool reduzirMovimento, bool primeiroPit, bool pausado)
        {
            return !online && !reduzirMovimento && primeiroPit && !pausado;
        }

        internal static bool PitDeJogadorValido(
            float distancia,
            float anguloGraus,
            float velocidadeAgressor,
            float velocidadeAlvo,
            bool agressorPolicial,
            int nivelAlvo)
        {
            return agressorPolicial
                && nivelAlvo >= 1
                && distancia <= 4f
                && Math.Abs(anguloGraus) <= 50f
                && velocidadeAgressor >= 6f
                && velocidadeAlvo >= 6f;
        }

        internal static float FolgaDeGiroRede(float restantePit, float giroGrausPorSegundo, float elapsed)
        {
            return restantePit > 0f ? Math.Abs(giroGrausPorSegundo) * elapsed + 8f : 0f;
        }

        internal static bool ValidarQuadroPolicial(CostaPoliceFrame frame)
        {
            if (frame == null || frame.cars == null || frame.cars.Length > MaxViaturas + 1)
                return false;

            for (int i = 0; i < frame.cars.Length; i++)
            {
                CostaPoliceCarNet car = frame.cars[i];
                if (!IsFinite(car.x) || !IsFinite(car.y) || !IsFinite(car.z) || !IsFinite(car.yaw) || !IsFinite(car.speed))
                    return false;
            }

            if (!CostaDespachoPolicial.ValidarDespachoNet(in frame.despacho))
                return false;

            return true;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static int ClampInt(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }

    [Serializable]
    internal struct CostaPoliceCarNet
    {
        public bool active, blindado, siren;
        public float x, y, z, yaw, speed;
    }

    [Serializable]
    internal sealed class CostaPoliceFrame
    {
        public int sequence;
        public bool swatActive;
        public CostaPoliceCarNet[] cars;
        public CostaDespachoNet despacho;
    }

    internal sealed class CostaCooldownPit
    {
        private readonly System.Collections.Generic.Dictionary<int, float> _agressores =
            new System.Collections.Generic.Dictionary<int, float>();
        private readonly System.Collections.Generic.Dictionary<int, float> _alvos =
            new System.Collections.Generic.Dictionary<int, float>();

        internal bool Pode(int agressor, int alvo, float agora)
        {
            if (_agressores.TryGetValue(agressor, out float ultimoAgressor)
                && agora - ultimoAgressor < CostaPerseguicaoRegras.CooldownViatura)
            {
                return false;
            }

            if (_alvos.TryGetValue(alvo, out float ultimoAlvo)
                && agora - ultimoAlvo < CostaPerseguicaoRegras.ImunidadeAlvo)
            {
                return false;
            }

            return true;
        }

        internal void Registrar(int agressor, int alvo, float agora)
        {
            _agressores[agressor] = agora;
            _alvos[alvo] = agora;
        }

        internal void Limpar()
        {
            _agressores.Clear();
            _alvos.Clear();
        }
    }

    internal sealed class CostaSwatRelogio
    {
        private float _acumulado;

        internal bool Chegou { get; private set; }

        internal bool Atualizar(int nivel, bool perseguicaoAtiva, float dt)
        {
            if (nivel < 5)
            {
                Reset();
                return false;
            }

            if (!perseguicaoAtiva || Chegou || dt <= 0f)
                return false;

            _acumulado += dt;
            if (_acumulado >= CostaPerseguicaoRegras.SwatSegundos)
            {
                Chegou = true;
                return true;
            }

            return false;
        }

        internal void Reset()
        {
            _acumulado = 0f;
            Chegou = false;
        }
    }
}
