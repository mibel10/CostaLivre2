using UnityEngine;
using UnityEngine.Audio;

namespace CostaLivre
{
    internal static class CostaAudioMix
    {
        internal enum Canal { Geral, Musica, Veiculos, Personagem, Efeitos, Ambiente, Interface, Dialogo, Radio }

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar()
        {
            carregado = false;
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
                Niveis[i] = Mathf.Clamp01(CostaPreferencias.GetFloat(Preferencias[i], Padroes[i]));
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
            nivel = Mathf.Clamp01(nivel);
            if (Mathf.Approximately(Niveis[i], nivel))
                return;
            Niveis[i] = nivel;
            CostaPreferencias.SetFloat(Preferencias[i], nivel);
            sujo = true;
        }

        internal static float GanhoLocalDaMusica => Grupos[(int)Canal.Musica] != null ? 1f : Nivel(Canal.Musica);

        internal static float Decibeis(float nivel, float margem)
            => nivel <= .0001f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(nivel) + margem);

        internal static void Aplicar()
        {
            Carregar();
            if (!sujo)
                return;
            sujo = false;
            // O volume geral também cobre saídas que não passam pelo mixer, como o chat.
            AudioListener.volume = Niveis[(int)Canal.Geral];
            if (mixer == null)
                return;
            // Rádio tem ganho local e segue diretamente para o volume geral.
            for (int i = 1; i < MargemDb.Length; i++)
                if (!mixer.SetFloat(Nomes[i] + "Volume", Decibeis(Niveis[i], MargemDb[i])))
                    Debug.LogWarning("Parâmetro de áudio ausente: " + Nomes[i] + "Volume");
        }
    }
}
