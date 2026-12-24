using System;

namespace CostaLivre
{
    // Modelos puros do Lote 2 (GTA VI): bolsa tática estética, interação social
    // com qualquer NPC, ação veicular extrema, vida noturna/eventos virais e cultura de rua.
    // Zero-GC, NaN-safe e sem dependência de UnityEngine.

    internal enum PortadorBolsa { Jogador = 0, PortaMalas = 1, Parceiro = 2 }

    internal struct CostaBolsaTatica
    {
        // Decisão do usuário: bolsa 100% estética + interação de guardar/passar,
        // sem penalidade na velocidade de corrida nem perda do saque ao cair.
        internal const float MultiplicadorVelocidade = 1f;
        internal const bool PerdeSaqueAoCair = false;

        internal bool Visivel { get; private set; }
        internal float Preenchimento { get; private set; } // 0..1
        internal PortadorBolsa Portador { get; private set; }

        internal void RegistrarSaque(float fracao)
        {
            if (!float.IsFinite(fracao) || fracao <= 0f) return;
            Preenchimento = Math.Clamp(Preenchimento + fracao, 0f, 1f);
            Visivel = Preenchimento > 0.01f;
        }

        internal bool GuardarNoPortaMalas()
        {
            if (!Visivel) return false;
            Portador = PortadorBolsa.PortaMalas;
            return true;
        }

        internal bool RetirarDoPortaMalas()
        {
            if (!Visivel || Portador != PortadorBolsa.PortaMalas) return false;
            Portador = PortadorBolsa.Jogador;
            return true;
        }

        internal bool PassarAoParceiro()
        {
            if (!Visivel || Portador != PortadorBolsa.Jogador) return false;
            Portador = PortadorBolsa.Parceiro;
            return true;
        }

        internal bool RecuperarDoParceiro()
        {
            if (!Visivel || Portador != PortadorBolsa.Parceiro) return false;
            Portador = PortadorBolsa.Jogador;
            return true;
        }

        internal void Esvaziar()
        {
            Visivel = false;
            Preenchimento = 0f;
            Portador = PortadorBolsa.Jogador;
        }
    }

    internal enum IntencaoSocialNpc { Cumprimentar = 0, Provocar = 1, Acalmar = 2, Intimidar = 3 }
    internal enum ReacaoSocialNpc { ConversaAmigavel = 0, DicaCidade = 1, Briga = 2, Fuga = 3, TestemunhaAcalmada = 4 }

    internal static class CostaInteracaoSocialNpc
    {
        internal static ReacaoSocialNpc Resolver(IntencaoSocialNpc intencao, int perfilSeed,
            bool eraTestemunha, int famaOrlaGram)
        {
            int seed = Math.Abs(perfilSeed);
            if (eraTestemunha)
            {
                if (intencao is IntencaoSocialNpc.Acalmar or IntencaoSocialNpc.Intimidar)
                    return ReacaoSocialNpc.TestemunhaAcalmada;
                if (intencao == IntencaoSocialNpc.Provocar)
                    return ReacaoSocialNpc.Fuga;
            }
            return intencao switch
            {
                IntencaoSocialNpc.Cumprimentar => (seed % 4 == 0 || famaOrlaGram >= 40 && seed % 2 == 0)
                    ? ReacaoSocialNpc.DicaCidade
                    : ReacaoSocialNpc.ConversaAmigavel,
                IntencaoSocialNpc.Acalmar => ReacaoSocialNpc.ConversaAmigavel,
                IntencaoSocialNpc.Provocar => seed % 2 == 0 ? ReacaoSocialNpc.Briga : ReacaoSocialNpc.Fuga,
                _ => seed % 3 == 0 ? ReacaoSocialNpc.Briga : ReacaoSocialNpc.Fuga
            };
        }

        internal static string Rotulo(IntencaoSocialNpc intencao, bool portugues) => intencao switch
        {
            IntencaoSocialNpc.Cumprimentar => portugues ? "Cumprimentar" : "Greet",
            IntencaoSocialNpc.Provocar => portugues ? "Provocar" : "Antagonize",
            IntencaoSocialNpc.Acalmar => portugues ? "Acalmar" : "Defuse",
            _ => portugues ? "Intimidar" : "Intimidate"
        };
    }

    internal struct CostaAcaoVeicularExtrema
    {
        internal const float DistanciaMaxSalto = 4.6f;
        internal const float VelRelativaMaxSalto = 9.5f;

        internal bool InclinadoJanela { get; private set; }
        internal float AnguloTiro360 { get; private set; }
        internal float ProgressoAssaltoComboio { get; private set; }

        internal void AtualizarInclinacao(bool ativo, float anguloGraus)
        {
            InclinadoJanela = ativo;
            if (!float.IsFinite(anguloGraus)) anguloGraus = 0f;
            float norm = anguloGraus % 360f;
            if (norm < 0f) norm += 360f;
            AnguloTiro360 = ativo ? norm : 0f;
        }

        internal static bool PodeSaltarEntreVeiculos(float distancia, float velRelativa,
            bool ambosEmMovimento, bool anfitriaoAprovou = true)
        {
            if (!anfitriaoAprovou || !ambosEmMovimento) return false;
            if (!float.IsFinite(distancia) || !float.IsFinite(velRelativa)) return false;
            return distancia >= 0.4f && distancia <= DistanciaMaxSalto &&
                   MathF.Abs(velRelativa) <= VelRelativaMaxSalto;
        }

        internal bool AvancarAssaltoComboio(float dt, bool acopladoNoComboio, out bool concluido)
        {
            concluido = false;
            if (!acopladoNoComboio)
            {
                ProgressoAssaltoComboio = Math.Max(0f, ProgressoAssaltoComboio - 0.15f * (float.IsFinite(dt) && dt > 0f ? Math.Min(dt, 0.25f) : 0f));
                return false;
            }
            if (!float.IsFinite(dt) || dt <= 0f) return false;
            ProgressoAssaltoComboio = Math.Min(1f, ProgressoAssaltoComboio + Math.Min(dt, 0.25f) / 4.0f);
            if (ProgressoAssaltoComboio >= 1f)
            {
                concluido = true;
                ProgressoAssaltoComboio = 0f;
            }
            return true;
        }
    }

    internal enum EventoNoiteViral { Nenhum = 0, ParedaoPraia = 1, BrigaFilmada = 2, FloridaMan = 3, RachaEspontaneo = 4 }

    internal struct CostaNoiteViral
    {
        internal EventoNoiteViral EventoAtivo { get; private set; }
        internal float IntensidadePista { get; private set; }
        internal bool VipAtivo { get; private set; }
        internal float GraveExternoAbafado { get; private set; }

        internal void AtualizarBoate(float hora, bool jogadorDentro, float distanciaPorta)
        {
            bool horarioPico = float.IsFinite(hora) && (hora >= 20f || hora < 5f);
            IntensidadePista = horarioPico ? 1f : 0.28f;
            VipAtivo = horarioPico;
            if (jogadorDentro)
            {
                GraveExternoAbafado = 0f;
                return;
            }
            float d = float.IsFinite(distanciaPorta) ? Math.Max(0f, distanciaPorta) : 99f;
            GraveExternoAbafado = horarioPico ? Math.Clamp(1f - d / 26f, 0f, 0.72f) : 0f;
        }

        internal EventoNoiteViral SortearEvento(float hora, int seed, out string hashtag)
        {
            bool noite = float.IsFinite(hora) && (hora >= 19f || hora < 6f);
            int idx = Math.Abs(seed) % 4;
            EventoAtivo = idx switch
            {
                0 => noite ? EventoNoiteViral.ParedaoPraia : EventoNoiteViral.FloridaMan,
                1 => EventoNoiteViral.BrigaFilmada,
                2 => EventoNoiteViral.FloridaMan,
                _ => noite ? EventoNoiteViral.RachaEspontaneo : EventoNoiteViral.BrigaFilmada
            };
            hashtag = EventoAtivo switch
            {
                EventoNoiteViral.ParedaoPraia => "#ParedaoSantaLuz",
                EventoNoiteViral.BrigaFilmada => "#TretaNaOrla",
                EventoNoiteViral.FloridaMan => "#CaosCosteiro",
                EventoNoiteViral.RachaEspontaneo => "#RachaDaNoite",
                _ => "#CostaLivre"
            };
            return EventoAtivo;
        }

        internal void EncerrarEvento() => EventoAtivo = EventoNoiteViral.Nenhum;
    }

    internal struct CostaCulturaDeRua
    {
        internal int UltimaPontuacaoTuning { get; private set; }
        internal int MelhorDrift { get; private set; }
        internal bool ComboioMotosAtivo { get; private set; }

        internal int AvaliarTuning(int pintura, int rodas, int suspensao, int neon, int vinil)
        {
            int pts = Math.Clamp(pintura, 0, 5) * 14 +
                      Math.Clamp(rodas, 0, 5) * 18 +
                      Math.Clamp(suspensao, 0, 5) * 20 +
                      Math.Clamp(neon, 0, 5) * 22 +
                      Math.Clamp(vinil, 0, 5) * 26;
            UltimaPontuacaoTuning = Math.Clamp(pts, 0, 500);
            return UltimaPontuacaoTuning;
        }

        internal void AtualizarOrla(float hora, bool emAvenidaPraia)
        {
            bool noite = float.IsFinite(hora) && (hora >= 18.5f || hora < 4.5f);
            ComboioMotosAtivo = noite && emAvenidaPraia;
        }

        internal bool RegistrarDriftEspontaneo(int pontos)
        {
            if (pontos <= MelhorDrift) return false;
            MelhorDrift = pontos;
            return true;
        }
    }
}
