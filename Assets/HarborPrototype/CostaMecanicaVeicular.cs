using System;

namespace CostaLivre
{
    // Modelos puros (sem UnityEngine) para detalhes mecânicos/físicos AAA do Lote 2.
    // Todos os avanços usam forma fechada independente da taxa de quadros e
    // ignoram valores não finitos.

    // Ideia 3: aquecimento e brilho térmico dos discos de freio em alta velocidade.
    internal struct CostaTermicaFreio
    {
        internal float Calor { get; private set; }
        internal float Brilho { get; private set; }

        internal void Resetar() => this = default;

        internal void Avancar(float dt, float velocidade, float freio, bool esportivo)
        {
            if (!float.IsFinite(dt + velocidade + freio))
            {
                this = default;
                return;
            }
            if (!(dt > 0f)) return;
            dt = Math.Min(dt, .10f);
            float vel = Math.Abs(velocidade);
            float f = Math.Clamp(freio, 0f, 1f);

            if (vel > 8f && f > .05f)
            {
                float ganho = (vel - 8f) / 30f * f * (esportivo ? 1.15f : .72f);
                Calor = Math.Clamp(Calor + ganho * dt, 0f, 1f);
            }
            else
            {
                float resfriamento = esportivo ? .48f : .62f;
                Calor *= (float)Math.Exp(-resfriamento * dt);
                if (Calor < .002f) Calor = 0f;
            }

            Brilho = Math.Clamp((Calor - .35f) / .65f, 0f, 1f);
            Brilho = Brilho * Brilho * (3f - 2f * Brilho);
        }
    }

    // Ideia 3: rajada de estalos (pops & bangs) e clarão no escapamento em desaceleração esportiva ou corte de nitro.
    internal struct CostaBackfireEscapamento
    {
        internal const float CooldownMinimo = .85f;
        internal const float DuracaoPulso = .14f;
        internal const float IntervaloEntrePops = .105f;

        internal float Pulso { get; private set; }
        private float cooldown;
        private float aceleradorAnterior;
        private float proximoPop;
        private int popsRestantes;
        private bool nitroAnterior;
        private bool temAmostra;

        internal void Resetar() => this = default;

        internal bool Avancar(float dt, float velocidade, float acelerador, bool esportivo, bool nitro = false)
        {
            if (!float.IsFinite(dt + velocidade + acelerador))
            {
                this = default;
                return false;
            }
            if (!(dt > 0f)) return false;
            dt = Math.Min(dt, .10f);

            if (cooldown > 0f) cooldown = Math.Max(0f, cooldown - dt);
            if (Pulso > 0f)
                Pulso = Math.Max(0f, Pulso - dt / DuracaoPulso);

            float accel = Math.Clamp(acelerador, 0f, 1f);
            bool disparou = false;
            if (popsRestantes > 0)
            {
                proximoPop -= dt;
                if (proximoPop <= 0f)
                {
                    Pulso = 1f;
                    popsRestantes--;
                    proximoPop = IntervaloEntrePops;
                    disparou = true;
                }
            }
            else if (temAmostra && esportivo && cooldown <= 0f)
            {
                float vel = Math.Abs(velocidade);
                bool desacelerando = vel >= 16f && aceleradorAnterior >= .55f && accel <= .18f;
                bool corteNitro = nitroAnterior && !nitro && vel >= 14f;
                if (desacelerando || corteNitro)
                {
                    Pulso = 1f;
                    popsRestantes = vel >= 28f || corteNitro ? 2 : 1;
                    proximoPop = IntervaloEntrePops;
                    cooldown = CooldownMinimo;
                    disparou = true;
                }
            }

            aceleradorAnterior = accel;
            nitroAnterior = nitro;
            temAmostra = true;
            return disparou;
        }
    }

    // Ideia 4: sequência rápida de ignição e queda de tensão dos faróis na partida.
    internal struct CostaIgnicaoVeicular
    {
        internal const float Duracao = .42f;

        internal bool Ligando { get; private set; }
        internal float Progresso { get; private set; }
        internal float IntensidadeFarois { get; private set; }

        internal void Iniciar()
        {
            Ligando = true;
            Progresso = 0f;
            IntensidadeFarois = .28f;
        }

        internal void Resetar()
        {
            Ligando = false;
            Progresso = 1f;
            IntensidadeFarois = 1f;
        }

        internal bool Avancar(float dt)
        {
            if (!Ligando)
            {
                if (IntensidadeFarois <= 0f) IntensidadeFarois = 1f;
                return false;
            }
            if (!float.IsFinite(dt))
            {
                Resetar();
                return true;
            }
            if (!(dt > 0f)) return false;
            dt = Math.Min(dt, .10f);

            Progresso = Math.Min(1f, Progresso + dt / Duracao);
            if (Progresso < .40f)
            {
                float oscilacao = (float)Math.Sin(Progresso * Math.PI * 5f);
                IntensidadeFarois = .28f + .16f * Math.Abs(oscilacao);
            }
            else
            {
                float u = Math.Clamp((Progresso - .40f) / .60f, 0f, 1f);
                IntensidadeFarois = .36f + .64f * (u * u * (3f - 2f * u));
            }

            if (Progresso >= 1f)
            {
                Ligando = false;
                IntensidadeFarois = 1f;
                return true;
            }
            return false;
        }
    }

    // Ideia 5: máquina de estados pura para ragdoll leve com recuperação e
    // rolamento automático de queda média (2.2m .. 6.5m).
    internal struct CostaRecuperacaoFisica
    {
        internal const float TempoNoChao = .55f;
        internal const float TempoLevantando = .65f;
        internal const float AlturaRolamentoMin = 2.2f;
        internal const float AlturaRolamentoMax = 6.5f;
        internal const float DuracaoRolamento = .45f;
        internal const float AmortecimentoRolamento = .55f;

        internal bool Ativo => NoChao || Levantando || RolamentoAtivo;
        internal bool NoChao { get; private set; }
        internal bool Levantando { get; private set; }
        internal float ProgressoLevantamento { get; private set; }
        internal bool RolamentoAtivo { get; private set; }
        internal float FatorAmortecimentoQueda { get; private set; }
        private float cronometro;

        internal void Resetar()
        {
            this = default;
            FatorAmortecimentoQueda = 1f;
        }

        internal void IniciarImpacto(float intensidade)
        {
            if (!float.IsFinite(intensidade) || intensidade <= 0f) return;
            NoChao = true;
            Levantando = false;
            RolamentoAtivo = false;
            ProgressoLevantamento = 0f;
            FatorAmortecimentoQueda = 1f;
            cronometro = TempoNoChao * Math.Clamp(intensidade, .6f, 1.4f);
        }

        internal bool AvaliarQueda(float alturaQueda)
        {
            if (!float.IsFinite(alturaQueda) || alturaQueda < AlturaRolamentoMin || alturaQueda >= AlturaRolamentoMax)
            {
                FatorAmortecimentoQueda = 1f;
                return false;
            }
            NoChao = false;
            Levantando = false;
            RolamentoAtivo = true;
            ProgressoLevantamento = 0f;
            FatorAmortecimentoQueda = AmortecimentoRolamento;
            cronometro = DuracaoRolamento;
            return true;
        }

        internal void Avancar(float dt)
        {
            if (!Ativo)
            {
                if (FatorAmortecimentoQueda <= 0f) FatorAmortecimentoQueda = 1f;
                return;
            }
            if (!float.IsFinite(dt))
            {
                Resetar();
                return;
            }
            if (!(dt > 0f)) return;
            dt = Math.Min(dt, .10f);

            if (RolamentoAtivo)
            {
                cronometro -= dt;
                if (cronometro <= 0f)
                {
                    RolamentoAtivo = false;
                    cronometro = 0f;
                    FatorAmortecimentoQueda = 1f;
                }
                return;
            }

            if (NoChao)
            {
                cronometro -= dt;
                if (cronometro <= 0f)
                {
                    NoChao = false;
                    Levantando = true;
                    cronometro = 0f;
                    ProgressoLevantamento = 0f;
                }
                return;
            }

            if (Levantando)
            {
                cronometro += dt;
                float u = Math.Clamp(cronometro / TempoLevantando, 0f, 1f);
                ProgressoLevantamento = u * u * (3f - 2f * u);
                if (u >= 1f)
                    Resetar();
            }
        }
    }
}
