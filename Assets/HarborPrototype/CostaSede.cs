using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaSede
    {
        internal static readonly Vector3 Clube = new(38, 0, 40);
        internal static readonly Vector3 Boteco = new(49, 0, 39);
        internal static readonly Vector3 Casa = CostaCity.Estate[0] + new Vector3(0, 0, -3.1f);
        internal static readonly Vector3 Garagem = Casa + new Vector3(7.5f, 0, 0);
        private static readonly Color[] Cores = { new(.28f,.73f,.65f), new(.81f,.42f,.26f), new(.38f,.58f,.82f), new(.80f,.71f,.41f) };
        private readonly Renderer[] destaques;
        private readonly MaterialPropertyBlock tinta = new();
        private readonly TextMesh letreiro;
        private int estado = -1;

        [Serializable]
        internal sealed class Configuracao
        {
            public int nome, cor, agenda;
        }

        internal static string Nome(int n) => n switch
        {
            1 => "Clube Maré Alta",
            2 => "Clube das Garças",
            3 => "Clube Santa Luz",
            _ => "Clube da Orla"
        };

        internal static string Agenda(int n) => n switch
        {
            1 => L("Beach football", "Futebol de areia"),
            2 => L("Neighborhood games", "Jogos de bairro"),
            _ => L("Meet at the clubhouse", "Encontro na sede")
        };

        internal static bool Perto(Vector3 pe, Vector3 marco) => (pe - marco).sqrMagnitude <= 3f * 3f;

        internal static Vector3 EntradaDoImovel(int indice) => CostaCity.Estate[indice] + Vector3.back * 3.1f;

        internal static bool PertoDoImovel(Vector3 posicao, int indice) =>
            (uint)indice < (uint)CostaCity.Estate.Length &&
            (posicao - EntradaDoImovel(indice)).sqrMagnitude <= 2.45f * 2.45f;

        private readonly AudioSource vizinhanca, conversaDoBar, ventoDaVila;
        private const float NivelDoVento = .20f;
        private float proximaVizinhanca, proximaDoBar, ganhoDoVento;
        private bool ventoEmReproducao;

        internal void AtualizarAmbiente(Vector3 ouvinte, bool ativo, bool manterVento)
        {
            AtualizarVentoDaVila(manterVento);
            Conversa(vizinhanca, 2, ref proximaVizinhanca, 10f);
            Conversa(conversaDoBar, 3, ref proximaDoBar, 13f);

            void Conversa(AudioSource fonte, int numero, ref float proxima, float intervalo)
            {
                if (fonte == null) return;
                float agora = Time.unscaledTime;
                if (!ativo)
                {
                    if (fonte.isPlaying)
                    {
                        fonte.volume = Mathf.MoveTowards(fonte.volume, 0, Time.unscaledDeltaTime);
                        if (fonte.volume == 0) fonte.Stop();
                    }
                    return;
                }
                if (agora < proxima) return;
                proxima = agora + 1f;
                if (fonte.isPlaying || (ouvinte - fonte.transform.position).sqrMagnitude >= fonte.maxDistance * fonte.maxDistance ||
                    !CostaAudioMix.TentarConversa(numero, fonte.clip)) return;
                fonte.volume = (numero == 2 ? .14f : .16f) * CostaAudioMix.GanhoLocalDoAmbiente;
                fonte.Play();
                proxima = agora + intervalo + fonte.clip.length;
            }
        }

        private void AtualizarVentoDaVila(bool ativo)
        {
            if (ventoDaVila == null) return;
            float alvo = ativo ? NivelDoVento : 0f;
            if (ganhoDoVento == alvo) return;
            // O vento independe das conversas, mas não da presença no mapa.
            float ganho = Mathf.MoveTowards(ganhoDoVento, alvo, Mathf.Min(.1f, Time.unscaledDeltaTime));
            if (ganho == ganhoDoVento) return;
            if (ativo && !ventoEmReproducao)
            {
                ventoEmReproducao = true;
                ventoDaVila.Play();
            }
            if (!ativo && ganho == 0f) PararVentoDaVila();
            else ventoDaVila.volume = ganhoDoVento = ganho;
        }

        internal void PararVentoDaVila()
        {
            if (!ventoEmReproducao) return;
            ventoEmReproducao = false;
            ganhoDoVento = 0f;
            if (ventoDaVila == null) return;
            ventoDaVila.Stop();
            ventoDaVila.volume = 0f;
        }

        internal CostaSede(HarborBlockout arte, Transform pai)
        {
            // A sala aberta já está na geometria da cidade; a faixa continua personalizável.
            arte.Box("Terraço do clube", Clube + new Vector3(0, .018f, .35f), new Vector3(8.8f, .036f, 4.14f), new Color(.52f,.44f,.34f));
            var faixa = arte.Box("Faixa do clube", Clube + new Vector3(0, 2.46f, 2.40f), new Vector3(7.8f, .55f, .11f),
                Color.white, finish: HarborBlockout.Finish.Paint).GetComponent<Renderer>();
            letreiro = arte.Sign(Nome(0), Clube + new Vector3(0, 2.46f, 2.31f), .19f, new Color(.07f,.09f,.10f));
            var tapete = arte.Box("Tapete personalizável", Casa + Vector3.up * .023f, new Vector3(2.2f,.032f,1.1f),
                Color.white, finish: HarborBlockout.Finish.Tecido).GetComponent<Renderer>();
            var bancada = arte.Box("Bancada personalizável da garagem", Garagem + new Vector3(0,.47f,1.35f),
                new Vector3(2.05f,.94f,.47f), Color.white, finish: HarborBlockout.Finish.Paint).GetComponent<Renderer>();
            destaques = new[] { faixa, tapete, bancada };
            vizinhanca = Som(pai, "Sede · vizinhança", Clube + new Vector3(0, 1.2f, 2.4f), "Conversation2", .14f, 16f);
            ventoDaVila = Som(pai, "Vila · vento no cais", CostaArquipelago.Vila, "Wind", NivelDoVento, 25f, continuo:true);
            conversaDoBar = Som(pai, "Bar · conversa", Boteco, "Conversation3", .16f, 13f);
        }

        private static AudioSource Som(Transform pai, string nome, Vector3 ponto, string recurso, float volume, float raio, bool continuo = false)
        {
            AudioClip clip = Resources.Load<AudioClip>("Harbor/CityAudio/" + recurso);
            if (clip == null)
                return null;
            var fonte = new GameObject(nome).AddComponent<AudioSource>();
            fonte.transform.SetParent(pai, false);
            fonte.transform.position = ponto;
            CostaAudioMix.Roteiar(fonte, CostaAudioMix.Canal.Ambiente);
            fonte.playOnAwake = false;
            fonte.priority = 165;
            fonte.dopplerLevel = 0f;
            fonte.clip = clip;
            fonte.loop = continuo;
            fonte.spatialBlend = 1f;
            fonte.rolloffMode = AudioRolloffMode.Linear;
            fonte.minDistance = 1.5f;
            fonte.maxDistance = raio;
            // O leito contínuo começa só depois do primeiro quadro no mundo.
            fonte.volume = continuo ? 0f : volume;
            return fonte;
        }

        internal void Apresentar(Configuracao clube, int casa, int garagem)
        {
            int cor = Mathf.Clamp(clube.cor, 0, 3), nome = Mathf.Clamp(clube.nome, 0, 3);
            casa = Mathf.Clamp(casa, 0, 3);
            garagem = Mathf.Clamp(garagem, 0, 3);
            int chave = nome | cor << 2 | casa << 4 | garagem << 6;
            if (chave == estado)
                return;
            estado = chave;
            if (letreiro != null)
            {
                string legenda = Nome(nome);
                letreiro.font.RequestCharactersInTexture(legenda, letreiro.fontSize, letreiro.fontStyle);
                letreiro.text = legenda;
            }
            Pintar(0, cor);
            Pintar(1, casa);
            Pintar(2, garagem);
        }

        private void Pintar(int lugar, int cor)
        {
            tinta.SetColor("_Color", Cores[cor]);
            tinta.SetColor("_BaseColor", Cores[cor]);
            destaques[lugar].SetPropertyBlock(tinta);
        }
    }
}
