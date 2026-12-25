using System;

namespace CostaLivre
{
    // Modelos puros do Lote 4 (Polimento AAAA): direção de arte URP tropical,
    // balística tátil autoritativa, HUD dinâmico + minimapa 3D (zero smartphone),
    // memória da cidade (1 ciclo in-game), haptics ricos, warmup zero-stutter e benchmark visual.
    // Sem dependência de UnityEngine; zero-GC e NaN-safe.

    internal readonly struct PaletaTropicalUrp
    {
        internal readonly float Temperatura, Saturacao, Contraste, Bloom, ReflexoMolhado;
        internal PaletaTropicalUrp(float temperatura, float saturacao, float contraste, float bloom, float reflexoMolhado)
        {
            Temperatura = temperatura;
            Saturacao = saturacao;
            Contraste = contraste;
            Bloom = bloom;
            ReflexoMolhado = reflexoMolhado;
        }
    }

    internal static class CostaArteUrpTropical
    {
        internal static PaletaTropicalUrp Para(float hora, float chuva, int regiao)
        {
            float h = float.IsFinite(hora) ? ((hora % 24f) + 24f) % 24f : 12f;
            float c = float.IsFinite(chuva) ? Math.Clamp(chuva, 0f, 1f) : 0f;
            bool dourada = (h >= 5.5f && h < 7.8f) || (h >= 16.5f && h < 19.2f);
            bool noite = h < 5.5f || h >= 19.2f;

            float temp = dourada ? 22f : noite ? -10f : 10f;
            float sat = Math.Max(8f, (dourada ? 26f : noite ? 22f : 24f) - c * 6f);
            float cont = noite ? 18f : dourada ? 16f : 13f;
            float bloom = noite ? 0.44f : dourada ? 0.34f : 0.22f;
            float reflexo = Math.Clamp(0.32f + c * 0.58f + (noite ? 0.10f : 0f), 0f, 1f);

            // Assinatura regional solar vibrante (0 Calado, 1 Vértice, 2 Costa Rosa, 4 Santa Luz)
            if (regiao == 1) temp -= 4f;      // vidro marinho
            else if (regiao == 2) sat += 6f;  // néon Costa Rosa
            else if (regiao == 4) temp += 4f; // areia e sol Santa Luz

            return new PaletaTropicalUrp(temp, sat, cont, bloom, reflexo);
        }

        internal static float AdaptacaoOcular(float atualEv, bool interiorOuTunel, float dt)
        {
            float atual = float.IsFinite(atualEv) ? Math.Clamp(atualEv, -0.6f, 0.8f) : 0f;
            float alvo = interiorOuTunel ? 0.32f : 0f;
            if (!float.IsFinite(dt) || dt <= 0f) return atual;
            float taxa = interiorOuTunel ? 2.2f : 5.5f; // olho adapta mais rápido saindo para o sol
            return atual + (alvo - atual) * (1f - MathF.Exp(-taxa * Math.Min(dt, 0.2f)));
        }
    }

    internal enum ZonaAcerto { Tronco = 0, Cabeca = 1, TroncoColete = 2, Braco = 3, Perna = 4 }
    internal enum ReacaoAcerto { Recuo = 0, Fatal = 1, RecuoColete = 2, Desestabilizar = 3, Mancar = 4 }
    internal enum MaterialImpacto { Concreto = 0, Madeira = 1, MetalRicochete = 2, Vidro = 3, Agua = 4 }

    internal static class CostaBalisticaTatil
    {
        internal static (float MultiplicadorDano, ReacaoAcerto Reacao) AvaliarAcerto(ZonaAcerto zona, bool comColete)
        {
            if (zona == ZonaAcerto.Cabeca) return (2.35f, ReacaoAcerto.Fatal);
            if (zona == ZonaAcerto.TroncoColete || (zona == ZonaAcerto.Tronco && comColete))
                return (0.55f, ReacaoAcerto.RecuoColete);
            if (zona == ZonaAcerto.Braco) return (0.72f, ReacaoAcerto.Desestabilizar);
            if (zona == ZonaAcerto.Perna) return (0.68f, ReacaoAcerto.Mancar);
            return (1.0f, ReacaoAcerto.Recuo);
        }

        internal static (bool Ricochete, float DanoExtraFaisca, string Som) RespostaMaterial(MaterialImpacto material) => material switch
        {
            MaterialImpacto.MetalRicochete => (true, 0.35f, "metal_ricochet"),
            MaterialImpacto.Madeira => (false, 0f, "wood_splinter"),
            MaterialImpacto.Vidro => (false, 0f, "glass_shatter"),
            MaterialImpacto.Agua => (false, 0f, "water_splash"),
            _ => (false, 0f, "concrete_chip")
        };

        internal static float MultiplicadorRecarga(int balasNoCarregador) =>
            balasNoCarregador > 0 ? 0.78f : 1.0f; // recarga tática (bala na câmara) 22% mais rápida
    }

    internal struct CostaHudDinamico
    {
        // Decisão do usuário: smartphone totalmente removido da interface do jogador.
        internal const bool SmartphoneAtivo = false;
        internal const float AtrasoRecolherSegundos = 5.0f;

        internal bool SempreVisivel { get; set; }
        internal float OpacidadeBarras { get; private set; }
        internal bool MinimapaVisivel => true; // minimapa sempre visível
        private float ociosoPor;

        internal void Atualizar(bool emCombateOuCompra, float dt)
        {
            if (SempreVisivel || emCombateOuCompra)
            {
                ociosoPor = 0f;
                OpacidadeBarras = 1f;
                return;
            }
            if (!float.IsFinite(dt) || dt < 0f) dt = 0f;
            ociosoPor += Math.Min(dt, 0.25f);
            float t = Math.Clamp((ociosoPor - AtrasoRecolherSegundos) / 0.8f, 0f, 1f);
            OpacidadeBarras = 1f - t * (3f - 2f * t) * t;
        }

        internal static float InclinacaoMinimapa3D(float velocidadeMs)
        {
            if (!float.IsFinite(velocidadeMs)) return 0f;
            return Math.Clamp(Math.Abs(velocidadeMs) / 30f, 0f, 1f) * 32f;
        }

        internal static int IndicadorAltura(float deltaY)
        {
            if (!float.IsFinite(deltaY) || MathF.Abs(deltaY) < 2.2f) return 0;
            return deltaY > 0f ? 1 : -1; // 1 = ↑, -1 = ↓
        }
    }

    internal struct CostaOcorrenciaCidade
    {
        internal int LocalId;
        internal string Bairro;
        internal string DescricaoCarro;
        internal float ExpiraEm;
        internal bool FitaZebradaAtiva;
        internal bool LojaInterditada;
        internal bool SegurancaReforcada;
    }

    internal sealed class CostaMemoriaCidade
    {
        // 1 ciclo in-game ≈ 15–20 min reais (padrão 18 min = 1080 s).
        internal const float DuracaoCicloSegundos = 1080f;
        internal const int MaxOcorrencias = 6;

        private readonly CostaOcorrenciaCidade[] ocorrencias = new CostaOcorrenciaCidade[MaxOcorrencias];
        private int cursor;

        internal void RegistrarCrime(int localId, string bairro, string descricaoCarro, float agora, bool lojaAssaltada)
        {
            if (!float.IsFinite(agora)) agora = 0f;
            ocorrencias[cursor] = new CostaOcorrenciaCidade
            {
                LocalId = localId,
                Bairro = string.IsNullOrWhiteSpace(bairro) ? "Santa Luz" : bairro,
                DescricaoCarro = string.IsNullOrWhiteSpace(descricaoCarro) ? "veículo não identificado" : descricaoCarro,
                ExpiraEm = agora + DuracaoCicloSegundos,
                FitaZebradaAtiva = true,
                LojaInterditada = lojaAssaltada,
                SegurancaReforcada = lojaAssaltada
            };
            cursor = (cursor + 1) % MaxOcorrencias;
        }

        internal bool LojaEstaInterditada(int localId, float agora)
        {
            for (int i = 0; i < ocorrencias.Length; i++)
            {
                if (ocorrencias[i].LocalId == localId && ocorrencias[i].LojaInterditada && agora < ocorrencias[i].ExpiraEm)
                    return true;
            }
            return false;
        }

        internal bool ReabertaComSegurancaExtra(int localId, float agora)
        {
            for (int i = 0; i < ocorrencias.Length; i++)
            {
                if (ocorrencias[i].LocalId == localId && ocorrencias[i].SegurancaReforcada && agora >= ocorrencias[i].ExpiraEm)
                    return true;
            }
            return false;
        }

        internal string UltimaManchete(float agora, bool portugues)
        {
            for (int step = 1; step <= ocorrencias.Length; step++)
            {
                int i = (cursor - step + ocorrencias.Length) % ocorrencias.Length;
                var o = ocorrencias[i];
                if (o.FitaZebradaAtiva && agora < o.ExpiraEm)
                {
                    return portugues
                        ? $"PLANTÃO: Área isolada em {o.Bairro}. Suspeito visto em {o.DescricaoCarro}."
                        : $"NEWS: Crime scene cordoned in {o.Bairro}. Suspect seen in {o.DescricaoCarro}.";
                }
            }
            return "";
        }
    }

    internal enum PerfilHapticoAaaa { PisoParalelepipedo = 0, TrocaMarcha = 1, CalibrePesado = 2, CacoVidro = 3 }

    internal static class CostaHapticsRicos
    {
        internal static (float BaixaFreq, float AltaFreq, float Duracao) Perfil(PerfilHapticoAaaa p, bool vibracaoLigada)
        {
            if (!vibracaoLigada) return (0f, 0f, 0f);
            return p switch
            {
                PerfilHapticoAaaa.TrocaMarcha => (0.28f, 0.45f, 0.07f),
                PerfilHapticoAaaa.CalibrePesado => (0.85f, 0.65f, 0.14f),
                PerfilHapticoAaaa.CacoVidro => (0.12f, 0.55f, 0.08f),
                _ => (0.24f, 0.18f, 0.06f)
            };
        }
    }

    internal struct CostaBenchmarkVisual
    {
        internal const int TotalEtapas = 4;
        internal bool Ativo { get; private set; }
        internal int EtapaAtual { get; private set; }
        internal float Progresso => Ativo ? Math.Clamp(EtapaAtual / (float)TotalEtapas, 0f, 1f) : 0f;

        internal void Iniciar()
        {
            Ativo = true;
            EtapaAtual = 0;
        }

        internal bool AvancarEtapa(out string rotulo)
        {
            rotulo = "";
            if (!Ativo) return false;
            rotulo = EtapaAtual switch
            {
                0 => "Orla_Dia",
                1 => "Vertice_Crepusculo",
                2 => "CostaRosa_ChuvaNoite",
                _ => "Tunel_AdaptacaoOcular"
            };
            EtapaAtual++;
            if (EtapaAtual >= TotalEtapas)
            {
                Ativo = false;
                return false;
            }
            return true;
        }

        internal void Cancelar()
        {
            Ativo = false;
            EtapaAtual = 0;
        }
    }
}
