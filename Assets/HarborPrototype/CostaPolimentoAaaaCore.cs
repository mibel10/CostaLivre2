using System;

namespace CostaLivre
{
    // Modelos puros do Lote 3 (Polimento AAAA): IK procedural, desgaste e sujeira
    // progressiva de veículos, micro-física/detritos em pool zero-GC, áudio espacial
    // procedural e transições zero-corte / câmera cinematográfica sob demanda.
    // Sem dependência de UnityEngine; NaN-safe e zero-GC.

    internal struct CostaIkProcedural
    {
        internal float DeslocamentoPeEsq { get; private set; }
        internal float DeslocamentoPeDir { get; private set; }
        internal float InclinacaoTroncoGraus { get; private set; }
        internal float AnguloMaosVolante { get; private set; }
        internal float OlharYawGraus { get; private set; }
        internal float OlharPitchGraus { get; private set; }

        internal void Atualizar(bool protagonista, float pisoEsqY, float pisoDirY,
            float curvaturaCorrida, float volanteGraus, float alvoYaw, float alvoPitch, float dt)
        {
            float passo = float.IsFinite(dt) && dt > 0f ? 1f - MathF.Exp(-14f * Math.Min(dt, 0.2f)) : 1f;
            float yawAlvo = float.IsFinite(alvoYaw) ? Math.Clamp(alvoYaw, -65f, 65f) : 0f;
            float pitchAlvo = float.IsFinite(alvoPitch) ? Math.Clamp(alvoPitch, -38f, 38f) : 0f;
            OlharYawGraus += (yawAlvo - OlharYawGraus) * passo;
            OlharPitchGraus += (pitchAlvo - OlharPitchGraus) * passo;

            if (!protagonista)
            {
                // NPCs próximos recebem apenas olhar automático da cabeça (zero custo de IK de pé no Android).
                DeslocamentoPeEsq = DeslocamentoPeDir = InclinacaoTroncoGraus = AnguloMaosVolante = 0f;
                return;
            }
            float peEsq = float.IsFinite(pisoEsqY) ? Math.Clamp(pisoEsqY, -0.35f, 0.35f) : 0f;
            float peDir = float.IsFinite(pisoDirY) ? Math.Clamp(pisoDirY, -0.35f, 0.35f) : 0f;
            float inc = float.IsFinite(curvaturaCorrida) ? Math.Clamp(curvaturaCorrida * 11f, -12f, 12f) : 0f;
            float vol = float.IsFinite(volanteGraus) ? Math.Clamp(volanteGraus, -135f, 135f) : 0f;

            DeslocamentoPeEsq += (peEsq - DeslocamentoPeEsq) * passo;
            DeslocamentoPeDir += (peDir - DeslocamentoPeDir) * passo;
            InclinacaoTroncoGraus += (inc - InclinacaoTroncoGraus) * passo;
            AnguloMaosVolante += (vol - AnguloMaosVolante) * passo;
        }
    }

    internal enum TipoSujeiraPiso { Limpo = 0, Areia = 1, Lama = 2, Respingo = 3 }
    internal enum EstagioFumaca { Nenhum = 0, Branca = 1, Cinza = 2, Preta = 3, Fogo = 4 }

    internal struct CostaDesgasteVeicular
    {
        internal float Sujeira { get; private set; } // 0..1
        internal TipoSujeiraPiso TipoSujeira { get; private set; }
        internal float BalancoPecaSolta { get; private set; }
        internal bool PecaDesprendida { get; private set; }
        internal EstagioFumaca Fumaca { get; private set; }
        internal float TaxaFaiscaAro { get; private set; }
        private float faseBalanco;

        internal void AcumularPiso(TipoSujeiraPiso tipo, float velocidadeMs, float dt)
        {
            if (tipo == TipoSujeiraPiso.Limpo || !float.IsFinite(dt) || dt <= 0f || !float.IsFinite(velocidadeMs)) return;
            float v = Math.Max(0f, Math.Abs(velocidadeMs));
            if (v < 0.5f) return;
            float ganho = (tipo == TipoSujeiraPiso.Lama ? 0.045f : tipo == TipoSujeiraPiso.Areia ? 0.032f : 0.025f)
                          * Math.Min(v / 12f, 2f) * Math.Min(dt, 0.25f);
            Sujeira = Math.Clamp(Sujeira + ganho, 0f, 1f);
            TipoSujeira = tipo;
        }

        internal void Lavar(float intensidade, float dt, bool imediato = false)
        {
            if (imediato)
            {
                Sujeira = 0f;
                TipoSujeira = TipoSujeiraPiso.Limpo;
                return;
            }
            if (!float.IsFinite(intensidade) || !float.IsFinite(dt) || intensidade <= 0f || dt <= 0f) return;
            Sujeira = Math.Max(0f, Sujeira - Math.Clamp(intensidade, 0f, 2f) * 0.12f * Math.Min(dt, 0.25f));
            if (Sujeira <= 0.01f)
            {
                Sujeira = 0f;
                TipoSujeira = TipoSujeiraPiso.Limpo;
            }
        }

        internal void AtualizarEstrutura(float saude01, float velocidadeMs, bool pneuEstourado, float dt)
        {
            float s = float.IsFinite(saude01) ? Math.Clamp(saude01, 0f, 1f) : 1f;
            float v = float.IsFinite(velocidadeMs) ? Math.Abs(velocidadeMs) : 0f;
            Fumaca = s <= 0.12f ? EstagioFumaca.Fogo
                : s <= 0.28f ? EstagioFumaca.Preta
                : s <= 0.50f ? EstagioFumaca.Cinza
                : s <= 0.72f ? EstagioFumaca.Branca
                : EstagioFumaca.Nenhum;

            if (s <= 0.35f && !PecaDesprendida && float.IsFinite(dt) && dt > 0f)
            {
                faseBalanco += Math.Min(dt, 0.2f) * (5f + v * 0.6f);
                BalancoPecaSolta = MathF.Sin(faseBalanco) * (0.4f + (0.35f - s) * 1.4f);
                if (s <= 0.16f && v > 14f)
                    PecaDesprendida = true;
            }
            else if (s > 0.35f)
            {
                BalancoPecaSolta = 0f;
                PecaDesprendida = false;
            }

            TaxaFaiscaAro = pneuEstourado && v > 2f ? Math.Clamp(v / 22f, 0.1f, 1f) : 0f;
        }
    }

    internal sealed class CostaMicroFisicaMundo
    {
        internal const int CapacidadeDesktop = 64;
        internal const int CapacidadeAndroid = 16;

        internal struct CacoVidro
        {
            internal float X, Z;
            internal bool Ativo;
        }

        private readonly CacoVidro[] cacos;
        private int cursor;
        internal int Ativos { get; private set; }
        internal int Capacidade => cacos.Length;
        internal float TempoGotejamento { get; private set; }
        internal bool FolhasNoVacuoAtivas { get; }

        internal CostaMicroFisicaMundo(bool android)
        {
            cacos = new CacoVidro[android ? CapacidadeAndroid : CapacidadeDesktop];
            FolhasNoVacuoAtivas = !android;
        }

        internal void RegistrarCaco(float x, float z)
        {
            if (!float.IsFinite(x) || !float.IsFinite(z)) return;
            if (!cacos[cursor].Ativo) Ativos++;
            cacos[cursor] = new CacoVidro { X = x, Z = z, Ativo = true };
            cursor = (cursor + 1) % cacos.Length;
        }

        internal bool RangidoAoPassar(float x, float z, float raio = 1.1f)
        {
            if (!float.IsFinite(x) || !float.IsFinite(z)) return false;
            float r2 = raio * raio;
            for (int i = 0; i < cacos.Length; i++)
            {
                if (!cacos[i].Ativo) continue;
                float dx = x - cacos[i].X;
                float dz = z - cacos[i].Z;
                if (dx * dx + dz * dz <= r2) return true;
            }
            return false;
        }

        internal static float EspirroPoca(float velocidadeMs, float profundidade01)
        {
            if (!float.IsFinite(velocidadeMs) || !float.IsFinite(profundidade01)) return 0f;
            float v = Math.Clamp(Math.Abs(velocidadeMs) / 22f, 0f, 1f);
            return v * Math.Clamp(profundidade01, 0f, 1f);
        }

        internal float ImpulsoVacuo(float velocidadeMs) =>
            !FolhasNoVacuoAtivas || !float.IsFinite(velocidadeMs) ? 0f : Math.Clamp(Math.Abs(velocidadeMs) / 28f, 0f, 1f);

        internal void MolharCorpo(float segundos = 8f) =>
            TempoGotejamento = Math.Clamp(float.IsFinite(segundos) ? segundos : 0f, 0f, 15f);

        internal bool AvancarGotejamento(float dt)
        {
            if (TempoGotejamento <= 0f) return false;
            if (float.IsFinite(dt) && dt > 0f)
                TempoGotejamento = Math.Max(0f, TempoGotejamento - Math.Min(dt, 0.25f));
            return TempoGotejamento > 0f;
        }
    }

    internal enum PerfilReverbUrbano { SantaLuzPraia = 0, VerticeCorredor = 1, Tunel = 2, Interior = 3 }

    internal static class CostaAudioEspacialAaaa
    {
        internal static (float MisturaReverb, float CaudaSegundos, float CorteHz) PerfilReverb(PerfilReverbUrbano perfil) => perfil switch
        {
            PerfilReverbUrbano.VerticeCorredor => (0.42f, 1.35f, 11500f),
            PerfilReverbUrbano.Tunel => (0.78f, 2.40f, 4800f),
            PerfilReverbUrbano.Interior => (0.36f, 0.85f, 9200f),
            _ => (0.14f, 0.55f, 18500f)
        };

        internal static float Doppler(float velocidadeAproximacaoMs)
        {
            if (!float.IsFinite(velocidadeAproximacaoMs)) return 1f;
            float v = Math.Clamp(velocidadeAproximacaoMs, -65f, 65f);
            return Math.Clamp(343f / (343f - v), 0.82f, 1.24f);
        }

        internal static float VazamentoRadioExterno(bool dentroDoCarro, bool portaAberta, float distancia)
        {
            if (dentroDoCarro) return 1f;
            float d = float.IsFinite(distancia) ? Math.Max(0f, distancia) : 99f;
            float baseGanho = portaAberta ? 0.62f : 0.24f;
            return baseGanho * Math.Clamp(1f - d / 18f, 0f, 1f);
        }

        internal static bool EstaloTermicoMotor(float temperatura01, ref float proximoEstalo, float agora)
        {
            if (!float.IsFinite(temperatura01) || temperatura01 < 0.25f || agora < proximoEstalo) return false;
            proximoEstalo = agora + 1.4f + (1f - Math.Clamp(temperatura01, 0f, 1f)) * 2.2f;
            return true;
        }
    }

    internal struct CostaCameraCinematicaAaaa
    {
        internal bool ModoCinemaAtivo { get; private set; }
        internal float PesoTransicaoSuave { get; private set; }
        internal float PesoOverShoulder { get; private set; }

        internal void AlternarModoCinema(bool reduzirMovimento)
        {
            if (reduzirMovimento)
            {
                ModoCinemaAtivo = false;
                return;
            }
            ModoCinemaAtivo = !ModoCinemaAtivo;
        }

        internal bool ProcessarInputCamera(bool jogadorMoveuCamera)
        {
            if (jogadorMoveuCamera && ModoCinemaAtivo)
            {
                ModoCinemaAtivo = false;
                return true; // cede controle imediatamente
            }
            return false;
        }

        internal void Atualizar(bool emTransicaoPorta, bool emDialogo, bool reduzirMovimento, float dt)
        {
            if (reduzirMovimento)
            {
                ModoCinemaAtivo = false;
                PesoOverShoulder = emDialogo ? 1f : 0f;
                PesoTransicaoSuave = 0f;
                return;
            }
            float passo = float.IsFinite(dt) && dt > 0f ? 1f - MathF.Exp(-8f * Math.Min(dt, 0.2f)) : 1f;
            PesoTransicaoSuave += ((emTransicaoPorta ? 1f : 0f) - PesoTransicaoSuave) * passo;
            PesoOverShoulder += ((emDialogo ? 1f : 0f) - PesoOverShoulder) * passo;
        }
    }
}
