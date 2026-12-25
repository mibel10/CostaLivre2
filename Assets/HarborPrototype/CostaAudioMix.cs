using UnityEngine;
using UnityEngine.Audio;

namespace CostaLivre
{
    // Os três diálogos de fundo são compartilhados pela rua, sede, boteco,
    // mirante e interiores. Nunca iniciar simultaneamente a mesma gravação.
    internal sealed class CostaConversasAmbientes
    {
        private readonly float[] liberada = new float[3];
        private float outraEm;

        internal bool Reservar(int numero, float agora, float segundos, float tom)
        {
            if (numero < 1 || numero > liberada.Length || !(segundos > 0f) || !(tom > 0f) ||
                agora < outraEm || agora < liberada[numero-1]) return false;
            liberada[numero-1] = agora + segundos/tom + 2.5f;
            outraEm = agora + 1.4f;
            return true;
        }
    }

    internal static class CostaAudioMix
    {
        internal enum Canal { Geral, Musica, Veiculos, Personagem, Efeitos, Ambiente, Interface, Dialogo, Radio }

        internal struct FiltroLocal
        {
            internal bool Valido { get; private set; }
            internal float Corte { get; private set; }
            internal bool Ligado { get; private set; }
            internal void Ler(float corte, bool ligado) => (Corte, Ligado, Valido) = (corte, ligado, true);
            internal void Invalidar() => Valido = false;

            internal int Rua(float alvo, float abafamento, float blend)
            {
                float novo = Mathf.Lerp(Corte, alvo, blend);
                int mudancas = 0;
                if (Mathf.Abs(Corte - novo) > 1f) { Corte = novo; mudancas |= 1; }
                bool ligar = abafamento > .025f || novo < 19400f;
                if (Ligado != ligar) { Ligado = ligar; mudancas |= 2; }
                return mudancas;
            }

            internal int Chuva(bool ativo, float alvo, float blend)
            {
                int mudancas = 0;
                if (ativo)
                {
                    float novo = Ligado ? Mathf.Lerp(Corte, alvo, blend) : alvo;
                    if (!Ligado || novo != Corte) { Corte = novo; mudancas |= 1; }
                }
                if (Ligado != ativo) { Ligado = ativo; mudancas |= 2; }
                return mudancas;
            }
        }

        private static readonly string[] Nomes =
            { "Master", "Music", "Vehicles", "Character", "Effects", "Ambience", "Interface", "Dialogue", "Radio" };
        private static readonly string[] Preferencias =
            { "HarborVolume", "CostaMusicVolume", "CostaVolumeVeiculos", "CostaVolumePersonagem",
              "CostaVolumeEfeitos", "CostaVolumeAmbiente", "CostaVolumeInterface", "CostaVolumeDialogo", "CostaVolumeRadio" };
        private static readonly float[] Padroes = { .85f, .58f, 1f, 1f, 1f, 1f, 1f, 1f, .7f };
        private static readonly float[] MargemDb = { 0f, -3f, -4f, -3f, -5f, -4f, -2f, -2f };
        private static readonly float[] Niveis = new float[Nomes.Length];
        private static readonly AudioMixerGroup[] Grupos = new AudioMixerGroup[Nomes.Length];
        private static AudioMixer mixer;
        private static bool carregado, sujo;
        private static float foco = 1f, focoDeFala = 1f;
        private static int avisados;
        private static CostaConversasAmbientes conversas = new();

        // Ideia 9: oclusão passa-baixa da cabine do veículo e eco de túnel/interior.
        internal static (float CorteHz, float Eco) AtualizarOclusaoCabine(ref CostaOclusaoCabine estado,
            float dt, bool dentroDoCarro, bool portaAberta, bool vidroQuebrado, float enclausuramentoSala)
        {
            estado.Avancar(dt, dentroDoCarro, portaAberta, vidroQuebrado, enclausuramentoSala);
            return (estado.CorteHz, estado.EcoAmbiente);
        }

        internal static bool TentarConversa(int numero, AudioClip clip, float tom = 1f) =>
            clip != null && clip.loadState == AudioDataLoadState.Loaded &&
            conversas.Reservar(numero, Time.unscaledTime, clip.length, tom);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar()
        {
            carregado = false;
            foco = focoDeFala = 1f;
            avisados = 0;
            conversas = new();
            mixer = null;
            System.Array.Clear(Grupos, 0, Grupos.Length);
        }

        private static void Carregar()
        {
            if (carregado)
                return;
            carregado = sujo = true;
            mixer = Resources.Load<AudioMixer>("Harbor/CostaAudio");
            for (int i = 0; i < Nomes.Length; i++)
            {
                float salvo = CostaPreferencias.GetFloat(Preferencias[i], Padroes[i]);
                Niveis[i] = float.IsNaN(salvo) ? Padroes[i] : Mathf.Clamp01(salvo);
                if (mixer == null || i == (int)Canal.Radio)
                    continue;
                foreach (AudioMixerGroup grupo in mixer.FindMatchingGroups(Nomes[i]))
                    if (grupo.name == Nomes[i])
                    {
                        Grupos[i] = grupo;
                        break;
                    }
            }
            if (mixer == null)
                Debug.LogWarning("CostaAudio indisponível. Mantendo o volume geral e o ganho local da música.");
        }

        internal static void Roteiar(AudioSource fonte, Canal canal)
        {
            Carregar();
            AudioMixerGroup grupo = Grupos[(int)canal];
            if (fonte.outputAudioMixerGroup != grupo)
                fonte.outputAudioMixerGroup = grupo;
        }

        internal static float Nivel(Canal canal)
        {
            Carregar();
            return Niveis[(int)canal];
        }

        internal static void Ajustar(Canal canal, float nivel)
        {
            Carregar();
            int i = (int)canal;
            if (float.IsNaN(nivel)) return;
            nivel = Mathf.Clamp01(nivel);
            if (Mathf.Approximately(Niveis[i], nivel))
                return;
            Niveis[i] = nivel;
            CostaPreferencias.SetFloat(Preferencias[i], nivel);
            sujo = true;
        }

        // A compensação é transitória; nunca substituir o nível salvo pelo
        // ganho de uma fala. O rádio, fora do mixer, usa este mesmo envelope.
        internal static float Transicao(float atual, bool fala, float dt)
        {
            float alvo = fala ? .28f : 1f;
            float novo = Mathf.Lerp(atual, alvo, 1f - Mathf.Exp(-(fala ? 12f : 3f) * Mathf.Clamp(dt,0f,.1f)));
            return Mathf.Abs(novo - alvo) < .0005f ? alvo : novo;
        }

        internal static float ComFoco(Canal canal, float valor, float ganho) => canal switch
        {
            Canal.Musica or Canal.Radio => valor * ganho,
            Canal.Ambiente => valor * (.2f + .8f * ganho),
            Canal.Veiculos => valor * (.53f + .47f * ganho),
            Canal.Efeitos => valor * (.77f + .23f * ganho),
            _ => valor
        };

        internal static float PriorizarFala(bool prioridadeDeFundo, float dt, bool vozEmDestaque)
        {
            float novo = Transicao(foco, prioridadeDeFundo, dt);
            float novaFala = Transicao(focoDeFala, vozEmDestaque, dt);
            bool mudouFundo = novo != foco, mudouFala = novaFala != focoDeFala;
            foco = novo;
            focoDeFala = novaFala;
            // Um alerta pode baixar a música/rua, mas não reduz o seu
            // próprio canal de efeitos. Só fala/cena reduz motores e efeitos.
            if (mixer != null && !sujo)
            {
                if (mudouFundo)
                {
                    AplicarCanal((int)Canal.Musica, "MusicVolume");
                    AplicarCanal((int)Canal.Ambiente, "AmbienceVolume");
                }
                if (mudouFala)
                {
                    AplicarCanal((int)Canal.Veiculos, "VehiclesVolume");
                    AplicarCanal((int)Canal.Efeitos, "EffectsVolume");
                }
            }
            return foco;
        }

        private static void AplicarCanal(int i, string parametro)
        {
            Canal canal = (Canal)i;
            float nivel = ComFoco(canal, Niveis[i], canal is Canal.Veiculos or Canal.Efeitos ? focoDeFala : foco);
            if (!mixer.SetFloat(parametro, Decibeis(nivel, MargemDb[i])) && (avisados & (1 << i)) == 0)
            {
                avisados |= 1 << i;
                Debug.LogWarning("Parâmetro de áudio ausente: " + parametro);
            }
        }

        internal static float GanhoLocalDaMusica => Grupos[(int)Canal.Musica] != null ? 1f : Nivel(Canal.Musica)*foco;
        internal static bool AmbienteAudivel => Nivel(Canal.Geral) > .0001f && Nivel(Canal.Ambiente) > .0001f;
        internal static float GanhoLocalDoAmbiente => Grupos[(int)Canal.Ambiente] != null
            ? 1f : ComFoco(Canal.Ambiente, Nivel(Canal.Ambiente), foco);

        internal static float Decibeis(float nivel, float margem)
            => nivel <= .0001f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(nivel) + margem);

        internal static float GanhoRadioExterno(bool dentroDoCarro, bool portaAberta, float distancia)
        {
            if (dentroDoCarro) return 1f;
            float d = float.IsFinite(distancia) ? Mathf.Max(0f, distancia) : 99f;
            float baseGanho = portaAberta ? .62f : .24f;
            return baseGanho * Mathf.Clamp01(1f - d / 18f);
        }

        private static bool silenciadoSegundoPlano;

        internal static void DefinirSilencioSegundoPlano(bool ativo)
        {
            Carregar();
            silenciadoSegundoPlano = ativo;
            AudioListener.volume = silenciadoSegundoPlano ? 0f : Niveis[(int)Canal.Geral];
        }

        internal static void Aplicar()
        {
            Carregar();
            if (!sujo)
                return;
            sujo = false;
            // O volume geral também cobre saídas que não passam pelo mixer, como o chat.
            AudioListener.volume = silenciadoSegundoPlano ? 0f : Niveis[(int)Canal.Geral];
            if (mixer == null)
                return;
            // Rádio tem ganho local e segue diretamente para o volume geral.
            for (int i = 1; i < MargemDb.Length; i++)
                AplicarCanal(i, Nomes[i] + "Volume");
        }
    }
}
