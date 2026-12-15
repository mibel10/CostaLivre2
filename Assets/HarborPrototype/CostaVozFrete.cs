using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // A legenda e o caminho Resources vêm da mesma entrada. Não sintetizar
    // voz, transmitir texto ou abrir uma segunda câmera durante a direção.
    internal sealed class CostaVozFrete
    {
        internal sealed class Recado
        {
            internal readonly string Caminho, Ingles, Portugues;
            internal readonly float Janela;
            internal string Texto => CostaText.L(Ingles, Portugues);

            internal Recado(string id, float janela, string en, string pt)
            {
                Caminho = "Harbor/Falas/" + id;
                Janela = janela;
                Ingles = en;
                Portugues = pt;
            }
        }

        internal static readonly Recado Convite = new("frete_convite", 5f,
            "Rui: The show is in ten. Don't ask why that ferry is lit.",
            "Rui: O show começa em dez. Não pergunta por que a barca tá acesa.");
        internal static readonly Recado Avenida = new("frete_avenida", 4.2f,
            "Rui: Up the avenue, then right by the market.", "Rui: Sobe a avenida e vira à direita no mercado.");
        internal static readonly Recado Mercado = new("frete_mercado", 4.2f,
            "Rui: Cut across the market. Easy on those corners.", "Rui: Corta pelo mercado. Maneira nas curvas.");
        internal static readonly Recado Barca = new("frete_barca", 4.2f,
            "Rui: That ferry… wasn't it out of service?", "Rui: Ué, essa barca não tava parada?");
        internal static readonly Recado Portao = new("frete_portao", 4.2f,
            "Lia: The gate is open. Park on the stripes.", "Lia: Portão aberto. Estaciona na faixa.");
        private static readonly Recado Som = new("frete_som", 2.9f,
            "Rui: One, two. Can you hear me on the pier?", "Rui: Um, dois. Tá me ouvindo aí no píer?");
        private static readonly Recado Palco = new("frete_palco", 2.7f,
            "Lia: Forget the sound. Look behind the stage.", "Lia: Esquece o som. Olha atrás do palco.");
        private static readonly Recado Enchente = new("frete_enchente", 2.8f,
            "Lia: That ferry hasn't run since the flood.", "Lia: Essa barca parou de rodar na enchente.");

        internal static Recado NoCais(float tempo) => CostaPlanoDoCais.Fala(tempo) switch
        {
            0 => Som, 1 => Palco, _ => Enchente
        };

        private readonly AudioSource voz;
        private readonly CostaDialogueLevel ganho = new();
        private readonly Dictionary<Recado, ResourceRequest> arquivos = new(8);
        private Recado atual;
        private bool pausada, resolvida;
        private float relogio;
        internal bool Falando => resolvida && !pausada && voz != null && voz.isPlaying;
        internal bool Ativa => atual != null;
        internal bool RecadoVisivel(string texto) => atual != null && atual.Texto == texto;

        internal CostaVozFrete(GameObject dono)
        {
            voz = dono.AddComponent<AudioSource>();
            voz.playOnAwake = false;
            voz.loop = false;
            voz.spatialBlend = 0f;
            voz.priority = 0;
            CostaAudioMix.Roteiar(voz, CostaAudioMix.Canal.Dialogo);
        }

        private void Preparar(Recado fala)
        {
            if (!arquivos.ContainsKey(fala))
                arquivos.Add(fala, Resources.LoadAsync<AudioClip>(fala.Caminho));
        }

        internal void PrepararCais()
        {
            Preparar(Som);
            Preparar(Palco);
            Preparar(Enchente);
        }

        internal void Tocar(Recado fala)
        {
            Parar();
            atual = fala;
            Preparar(fala);
            if (fala == Convite)
            {
                Preparar(Avenida);
                Preparar(Mercado);
            }
            if (fala == Avenida || fala == Mercado)
            {
                Preparar(Barca);
                Preparar(Portao);
            }
            if (fala == Portao) PrepararCais();
        }

        internal void Pausar(bool pausa)
        {
            if (atual == null || pausa == pausada) return;
            pausada = pausa;
            if (!resolvida || voz == null || voz.clip == null) return;
            if (pausa) voz.Pause();
            else voz.UnPause();
        }

        // Só a revelação do cais usa o relógio da câmera. A oferta avança
        // com tempo não escalado (timeScale=0). Nunca iniciar áudio no OnGUI.
        internal void Atualizar(float dt, float? cais)
        {
            if (pausada || voz == null) return;
            if (cais.HasValue)
            {
                float t = cais.Value;
                if (CostaPlanoDoCais.Encerrar(t, false)) { Parar(); return; }
                Recado fala = NoCais(t);
                if (atual != fala) Tocar(fala);
                relogio = t - CostaPlanoDoCais.InicioFala(CostaPlanoDoCais.Fala(t));
            }
            if (atual == null) return;
            if (relogio >= atual.Janela)
            {
                Parar();
                return;
            }
            if (!resolvida)
            {
                ResourceRequest pedido = arquivos[atual];
                if (pedido.isDone)
                {
                    var clip = pedido.asset as AudioClip;
                    if (clip == null || clip.loadState == AudioDataLoadState.Failed ||
                        clip.length > atual.Janela + .001f || relogio >= clip.length)
                    {
                        // Sem arquivo utilizável, preservar a legenda sem tentar a cada frame.
                        resolvida = true;
                    }
                    else if (clip.loadState == AudioDataLoadState.Unloaded)
                        ganho.Prepare(clip);
                    else if (ganho.Measure(clip))
                    {
                        voz.clip = clip;
                        voz.volume = .61f * ganho.For(clip);
                        // Uma leitura atrasada não pode avançar sobre a próxima fala.
                        voz.time = cais.HasValue ? relogio : Mathf.Max(0, relogio + clip.length - atual.Janela);
                        voz.Play();
                        resolvida = true;
                    }
                }
            }
            if (!cais.HasValue) relogio += dt;
        }

        internal void Parar()
        {
            if (voz != null && voz.clip != null)
            {
                voz.Stop();
                voz.clip = null;
            }
            atual = null;
            resolvida = pausada = false;
            relogio = 0f;
        }
    }
}
