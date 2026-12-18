using System;

namespace CostaLivre
{
    // Somente apresentação. Caminho, estrelas, colisões e progresso continuam
    // nas regras da missão (ou na autoridade do anfitrião).
    internal static class CostaPerseguicaoCinema
    {
        internal enum Tom { Nenhum, Travessia, Apagao, Comboio, EscoltaParada, Divisa, Provas, Saida, Patrulha, Contato, Busca, Refugio }

        internal static Tom DaEtapa(string no, int fase, bool portao, bool entrega,
            bool fuga, int estrelas, int calor, bool contato, bool busca, bool refugio, bool escoltaParada)
        {
            if (no == null || fase < 0) return Tom.Nenhum;
            if (fuga)
                return refugio && calor > 0 ? Tom.Refugio : busca && calor > 0 ? Tom.Busca :
                    calor > 0 && contato ? Tom.Contato : Tom.Patrulha;
            if (no == "cl2_10" && fase <= 1) return escoltaParada || fase == 1 ? Tom.EscoltaParada : Tom.Comboio;
            if (!portao && !entrega) return Tom.Nenhum;
            return no switch
            {
                "cl2_01" when portao => Tom.Saida,
                "cl2_04" when estrelas > 0 || fase is 2 or 3 => Tom.Travessia,
                "cl2_08" when estrelas > 0 || fase is 1 or 2 => Tom.Apagao,
                "cl2_13" when estrelas > 0 || fase >= 5 => Tom.Divisa,
                "cl2_15" when estrelas > 0 || fase >= 4 => Tom.Provas,
                _ => estrelas > 0 && portao ? Tom.Travessia : Tom.Nenhum
            };
        }

        internal static (string En, string Pt) Titulo(Tom tom) => tom switch
        {
            Tom.Saida => ("THE TAXI GETAWAY", "FUGA DE TÁXI"),
            Tom.Travessia => ("COASTAL CROSSING", "TRAVESSIA COSTEIRA"),
            Tom.Apagao => ("BLACKOUT RUN", "CORRIDA NO APAGÃO"),
            Tom.Comboio => ("GHOST CONVOY", "COMBOIO FANTASMA"),
            Tom.EscoltaParada => ("ESCORT INTERCEPTED", "ESCOLTA INTERCEPTADA"),
            Tom.Divisa => ("CROSS THE DISTRICT LINE", "TRAVESSIA DA DIVISA"),
            Tom.Provas => ("EVIDENCE IN TRANSIT", "PROVAS EM TRÂNSITO"),
            Tom.Patrulha => ("PATROL RESPONDING", "PATRULHA A CAMINHO"),
            Tom.Contato => ("PURSUIT", "PERSEGUIÇÃO"),
            Tom.Busca => ("OUT OF SIGHT", "FORA DE VISTA"),
            Tom.Refugio => ("STAY OUT OF SIGHT", "FIQUE FORA DE VISTA"),
            _ => default
        };

        internal static float PesoDaLente(Tom tom) => tom switch
        {
            Tom.Apagao => .24f, Tom.Comboio => .42f, Tom.Travessia or Tom.Divisa or Tom.Provas => .58f,
            Tom.Saida => .34f, Tom.Patrulha => .55f, Tom.Contato => .88f, Tom.Busca => .24f,
            _ => 0f
        };

        internal static float AlvoDaLente(float mps, float ajuste, bool perseguido, Tom tom)
        {
            if (!float.IsFinite(mps) || !float.IsFinite(ajuste) || mps <= 0f || ajuste <= 0f) return 0f;
            float nivel = perseguido ? 1f : .38f;
            float cinema = PesoDaLente(tom);
            // O perfil dramático reage mais cedo na cidade, nunca além do teto
            // escolhido pelo jogador. A busca afrouxa mesmo com estrelas acesas.
            if (tom is Tom.Busca or Tom.Refugio) nivel = .38f;
            float t = Math.Clamp((mps - (cinema > 0f ? 3.5f : 5f)) / (cinema > 0f ? 17.5f : 18f), 0f, 1f);
            return Math.Clamp(ajuste, 0f, 1f) * t * Math.Max(nivel, cinema);
        }

        internal struct Rota
        {
            private bool inicializada;
            private bool alternativa;

            // Troca só com uma vantagem visível. Sem isso o marcador alterna
            // duas vezes na mesma curva quando o carro oscila perto do centro.
            internal bool Escolher(float metros2Normal, float metros2Alternativa)
            {
                if (!float.IsFinite(metros2Normal) || !float.IsFinite(metros2Alternativa) ||
                    metros2Normal < 0f || metros2Alternativa < 0f)
                {
                    this = default;
                    return false;
                }
                if (!inicializada)
                {
                    inicializada = true;
                    return alternativa = metros2Alternativa < metros2Normal;
                }
                const float margem = 4f;
                if (alternativa && Math.Sqrt(metros2Normal) + margem < Math.Sqrt(metros2Alternativa)) alternativa = false;
                else if (!alternativa && Math.Sqrt(metros2Alternativa) + margem < Math.Sqrt(metros2Normal)) alternativa = true;
                return alternativa;
            }
        }

        internal struct Beat
        {
            private string run;
            private Tom anterior;
            private bool observado;
            private int tocados;
            internal Tom Visivel { get; private set; }
            private float ate;

            // Ao abrir save/reconectar, recuperar o título, mas não repetir
            // efeitos sonoros de um avanço que ocorreu antes de o jogador voltar.
            internal bool Observar(string execucao, Tom atual, float agora)
            {
                if (!float.IsFinite(agora) || string.IsNullOrEmpty(execucao))
                {
                    this = default;
                    return false;
                }
                bool mesma = observado && run == execucao;
                bool mudou = !mesma || anterior != atual;
                run = execucao;
                observado = true;
                anterior = atual;
                if (!mesma) tocados = 0;
                if (mudou)
                {
                    Visivel = atual;
                    ate = agora + 3.25f;
                    int marca = 1 << (int)atual;
                    bool primeira = (tocados & marca) == 0;
                    tocados |= marca;
                    return mesma && primeira && atual is not (Tom.Nenhum or Tom.Refugio);
                }
                if (agora >= ate) Visivel = Tom.Nenhum;
                return false;
            }
        }
    }
}
