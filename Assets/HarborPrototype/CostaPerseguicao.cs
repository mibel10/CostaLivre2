using System;

namespace CostaLivre
{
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
