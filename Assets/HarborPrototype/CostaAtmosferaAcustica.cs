using System;

namespace CostaLivre
{
    // Modelos puros (sem UnityEngine) do Lote 3 AAA:
    // destruição urbana reativa, volumetria atmosférica PC/Xbox e oclusão/eco de cabine.

    // Ideia 7: curva de pressão do jato vertical de um hidrante derrubado.
    internal struct CostaJatoHidrante
    {
        internal const float Duracao = 8f;
        internal const float AlturaMaxima = 5.2f;
        internal const float RaioMolhado = 4.5f;

        internal bool Ativo { get; private set; }
        internal float Pressao { get; private set; }
        internal float AlturaMetros { get; private set; }
        private float idade;

        internal void Romper()
        {
            Ativo = true;
            idade = 0f;
            Pressao = .2f;
            AlturaMetros = AlturaMaxima * Pressao;
        }

        internal void Resetar() => this = default;

        internal void Avancar(float dt)
        {
            if (!Ativo) return;
            if (!float.IsFinite(dt))
            {
                Resetar();
                return;
            }
            if (!(dt > 0f)) return;
            idade += Math.Min(dt, .10f);
            if (idade >= Duracao)
            {
                Resetar();
                return;
            }

            if (idade < .25f)
            {
                float u = idade / .25f;
                Pressao = .2f + .8f * (u * u * (3f - 2f * u));
            }
            else if (idade < 4.5f)
            {
                Pressao = 1f;
            }
            else
            {
                float u = (idade - 4.5f) / (Duracao - 4.5f);
                Pressao = Math.Clamp(1f - u * u, 0f, 1f);
            }
            AlturaMetros = AlturaMaxima * Pressao;
        }

        internal static bool MolhaVeiculo(float distanciaPlana, float pressao) =>
            float.IsFinite(distanciaPlana + pressao) && pressao > .15f &&
            distanciaPlana >= 0f && distanciaPlana <= RaioMolhado;
    }

    // Ideia 8: pesos volumétricos de raios solares rasantes e cones noturnos (PC/Xbox).
    internal struct CostaVolumetriaAtmosferica
    {
        internal float IntensidadeRaiosSol { get; private set; }
        internal float DensidadeConesNoturnos { get; private set; }

        private static float Janela(float valor, float inicio, float pico, float fim)
        {
            if (valor <= inicio || valor >= fim) return 0f;
            if (valor <= pico)
            {
                float u = (valor - inicio) / Math.Max(.001f, pico - inicio);
                return u * u * (3f - 2f * u);
            }
            else
            {
                float u = (fim - valor) / Math.Max(.001f, fim - pico);
                return u * u * (3f - 2f * u);
            }
        }

        internal void Atualizar(float horaDoDia, float chuva, float neblina, bool altaQualidade)
        {
            if (!altaQualidade || !float.IsFinite(horaDoDia + chuva + neblina))
            {
                IntensidadeRaiosSol = 0f;
                DensidadeConesNoturnos = 0f;
                return;
            }

            float hora = horaDoDia % 24f;
            if (hora < 0f) hora += 24f;
            float c = Math.Clamp(chuva, 0f, 1f);
            float n = Math.Clamp(neblina, 0f, 1f);

            float amanhecer = Janela(hora, 5.5f, 7f, 8.5f);
            float entardecer = Janela(hora, 16.5f, 18f, 19.5f);
            IntensidadeRaiosSol = Math.Clamp(Math.Max(amanhecer, entardecer) * (1f - .65f * c), 0f, 1f);

            float noite = hora >= 18.5f
                ? Math.Clamp((hora - 18.5f) / 1.5f, 0f, 1f)
                : hora <= 6f
                    ? Math.Clamp((6f - hora) / 1.5f, 0f, 1f)
                    : 0f;
            DensidadeConesNoturnos = Math.Clamp(noite * (.28f + .44f * c + .48f * n), 0f, 1f);
        }
    }

    // Ideia 9: oclusão passa-baixa da cabine do veículo e eco de túnel/interior.
    internal struct CostaOclusaoCabine
    {
        internal const float CorteAbertoHz = 22000f;
        internal const float CorteVidroQuebradoHz = 7800f;
        internal const float CorteFechadoHz = 1450f;

        internal float CorteHz { get; private set; }
        internal float EcoAmbiente { get; private set; }
        private bool inicializado;

        internal void Resetar()
        {
            CorteHz = CorteAbertoHz;
            EcoAmbiente = 0f;
            inicializado = true;
        }

        internal void Avancar(float dt, bool dentroDoCarro, bool portaAberta, bool vidroQuebrado, float enclausuramentoSala)
        {
            if (!float.IsFinite(dt + enclausuramentoSala))
            {
                Resetar();
                return;
            }
            if (!inicializado)
            {
                CorteHz = CorteAbertoHz;
                EcoAmbiente = 0f;
                inicializado = true;
            }
            if (!(dt > 0f)) return;
            dt = Math.Min(dt, .10f);

            float sala = Math.Clamp(enclausuramentoSala, 0f, 1f);
            float alvoCorte = !dentroDoCarro || portaAberta
                ? CorteAbertoHz
                : vidroQuebrado ? CorteVidroQuebradoHz : CorteFechadoHz;

            if (!dentroDoCarro && sala > .1f)
                alvoCorte = Math.Min(alvoCorte, CorteAbertoHz - sala * 6200f);

            float retencao = 1f - (float)Math.Exp(-dt * 9.5f);
            CorteHz += (alvoCorte - CorteHz) * retencao;
            EcoAmbiente += (sala - EcoAmbiente) * (1f - (float)Math.Exp(-dt * 5.2f));
        }
    }
}
