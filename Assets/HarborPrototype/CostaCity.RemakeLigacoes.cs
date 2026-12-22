using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // Aproveita o tabuleiro contínuo existente. A trilha tem duas margens
        // independentes e encontra a faixa de pedestres existente em cada cruzamento.
        // Nada é aplicado à pista, ao eixo do trânsito ou ao acostamento de contratos.
        internal const float InicioPasseioRemake = 164f;
        internal const float MeiaLarguraPasseioRemake = 1.02f;
        internal static float FimPasseioRemake => Districts[Districts.Length - 1].Area.yMax - 13f;
        internal static float EixoPasseioRemake(int lado) => HighwayX + lado * 8.34f;

        internal readonly struct MarcoRemakeLigacao
        {
            internal readonly string Nome, Ingles;
            internal readonly int Lado, Trecho;
            internal readonly float Z;
            internal Vector3 Ponto => new(EixoPasseioRemake(Lado), 0f, Z);
            internal Vector3 Abrigo => new(HighwayX + Lado * 11.16f, 0f, Z);
            internal Vector3 Banco => Abrigo + new Vector3(Lado * .70f, 0f, 0f);

            internal MarcoRemakeLigacao(string nome, string ingles, int lado, int trecho, float z)
            {
                Nome = nome; Ingles = ingles;
                Lado = lado; Trecho = trecho; Z = z;
            }
        }

        private const float ParadaDosTrilhosZ = 365f;

        internal static readonly MarcoRemakeLigacao[] MarcosRemakeLigacoes =
        {
            new("Portal das Marés", "Tides Gateway", 1, 0, 183f),
            new("Varanda do Cais", "Quay Shelter", -1, 1, 337f),
            new("Parada dos Trilhos", "Rail Stop", 1, 1, ParadaDosTrilhosZ),
            new("Janela do Sal", "Salt Window", -1, 1, 393f),
            new("Portal de Vidro", "Glass Gateway", 1, 2, 421f),
            new("Parada do Ipê", "Ipê Stop", -1, 2, 575f),
            new("Pórtico do Sol", "Sun Shelter", 1, 3, 603f),
            new("Varanda Rosa", "Rosa Shelter", -1, 3, 631f),
            new("Terraço das Palmas", "Palm Terrace", 1, 3, 645f)
        };

        // cidade = 0 para Santa Luz e 1..3 na ordem Districts.
        // Os ramais passam depois dos pórticos e passam antes das fileiras de
        // edifícios. Somente pintura: a circulação acontece no chão do jogo.
        internal static Vector3 AcessoPasseioRemake(int cidade, int lado, bool norte = false)
        {
            float z = cidade == 0 ? InicioPasseioRemake :
                norte ? Districts[cidade - 1].Area.yMax - 13f : Districts[cidade - 1].Area.yMin + 12f;
            return new(HighwayX + lado * 18f, 0f, z);
        }

        private static Color TintaDaLigacao(int trecho) => trecho == 0 ? Brass : Districts[trecho - 1].Accent;

        private IEnumerable<float> MontarRemakeLigacoes(CostaWorldBuildSlice fatia)
        {
            var tinta = new Color(.52f, .61f, .58f);
            var piso = new Color(.41f, .46f, .44f);
            int total = 0;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = EixoPasseioRemake(lado);
                // Parte em que o passeio antigo termina antes da avenida.
                // Preenchemos os dois lados da faixa, não a travessia propriamente dita.
                art.PisoLiso(x, (InicioPasseioRemake + HighwayStart) * .5f,
                    2f * MeiaLarguraPasseioRemake, HighwayStart - InicioPasseioRemake, piso);
                foreach (var distrito in Districts)
                {
                    const float bordeDaTravessia = 5.1f;
                    float comprimento = RecuoCruzamento - bordeDaTravessia;
                    for (int sentido = -1; sentido <= 1; sentido += 2)
                        art.PisoLiso(x, distrito.Center + sentido * (RecuoCruzamento + bordeDaTravessia) * .5f,
                            2f * MeiaLarguraPasseioRemake, comprimento, piso);
                }
                // Use pintura aérea plana. As barreiras laterais e as guias
                // permanecem; nada muda o contato do pneu ou a altura de spawn.
                for (float z = InicioPasseioRemake + 1.4f; z < FimPasseioRemake - 1f; z += 7f)
                {
                    bool naTravessia = false;
                    foreach (var distrito in Districts)
                        if (Mathf.Abs(z - distrito.Center) < 8f)
                        {
                            naTravessia = true;
                            break;
                        }
                    if (naTravessia) continue;
                    // A faixa segue a borda que dá acesso aos abrigos, longe da pista.
                    art.BatchDecoration(new(x + lado * .72f, .029f, z), new(.22f, .007f, 2.1f), tinta);
                    if ((++total & 7) == 0 && fatia.Exhausted)
                    {
                        yield return lado < 0 ? .20f * (z - InicioPasseioRemake) / (FimPasseioRemake - InicioPasseioRemake) :
                            .20f + .20f * (z - InicioPasseioRemake) / (FimPasseioRemake - InicioPasseioRemake);
                        fatia.BeginFrame();
                    }
                }
                // Ramos opcionais para entrar/sair da calçada pelo terreno do
                // bairro sem andar até o cruzamento de veículos no centro.
                for (int cidade = 0; cidade <= Districts.Length; cidade++)
                {
                    Ramal(cidade, lado, false);
                    if (cidade > 0 && cidade < Districts.Length) Ramal(cidade, lado, true);
                }
                if (fatia.Exhausted)
                {
                    yield return lado < 0 ? .20f : .40f;
                    fatia.BeginFrame();
                }
            }

            for (int i = 0; i < MarcosRemakeLigacoes.Length; i++)
            {
                MontarAbrigoDaLigacao(MarcosRemakeLigacoes[i]);
                if (fatia.Exhausted)
                {
                    yield return .40f + .60f * (i + 1) / MarcosRemakeLigacoes.Length;
                    fatia.BeginFrame();
                }
            }

            void Ramal(int cidade, int lado, bool norte)
            {
                var acesso = AcessoPasseioRemake(cidade, lado, norte);
                float xDaTrilha = EixoPasseioRemake(lado);
                float extensao = Mathf.Abs(acesso.x - xDaTrilha);
                var accent = TintaDaLigacao(cidade);
                // Pequenos traços, não outro asfalto coplanar com o passeio.
                art.BatchDecoration(new((acesso.x + xDaTrilha) * .5f, .029f, acesso.z),
                    new(extensao, .006f, .12f), accent);
                art.BatchDecoration(new(acesso.x, .029f, acesso.z),
                    new(.44f, .006f, .82f), accent);
            }
        }

        private void MarcarEntradaDoAbrigo(int lado, float frente, float z, float comprimento, Color tinta)
        {
            // O traço sai da borda externa da calçada e aponta para a abertura
            // do friso. A cor é a mesma do bairro e nenhum traço chega à pista.
            const float vao = .44f;
            float borda = EixoPasseioRemake(lado) + lado * MeiaLarguraPasseioRemake;
            float profundidade = Mathf.Abs(frente - borda);
            art.BatchDecoration(new((borda + frente) * .5f, .029f, z),
                new(profundidade, .006f, .30f), tinta);
            float barra = (comprimento - vao) * .5f;
            for (int ponta = -1; ponta <= 1; ponta += 2)
                art.BatchDecoration(new(frente, .029f, z + ponta * (vao + barra) * .5f),
                    new(.16f, .006f, barra), tinta);
        }

        private void MontarAbrigoDaLigacao(MarcoRemakeLigacao marco)
        {
            var tinta = TintaDaLigacao(marco.Trecho);
            var centro = marco.Abrigo;
            int lado = marco.Lado;
            bool leve = RuaLeve;
            var areia = new Color(.55f, .50f, .42f);
            var estrutura = new Color(.18f, .23f, .25f);
            var madeira = new Color(.41f, .29f, .20f);
            float largura = marco.Trecho == 1 ? 2.44f : 2.2f;
            float comprimento = marco.Trecho == 2 ? 5.6f : 5.25f;
            float altura = marco.Trecho == 3 ? 2.77f : 2.56f;
            float traseira = marco.Banco.x;
            float frente = centro.x - lado * largura * .5f;

            // Acessos livres pela face inteira do passeio. Deck visual para
            // diferenciar refúgio de acostamento; não cria degrau sob o jogador.
            art.PisoLiso(centro.x - lado * .22f, centro.z, largura + .25f, comprimento + .45f, areia);
            if (marco.Z == ParadaDosTrilhosZ)
            {
                // Trilhos desenhados no deck, entre o acesso e o banco.
                for (int dormente = -2; dormente <= 2; dormente++)
                    art.MosaicoUrbano(new(centro.x - lado * .59f, .023f, centro.z + dormente * .56f),
                        .74f, .135f, estrutura);
                for (int trilho = -1; trilho <= 1; trilho += 2)
                    art.MosaicoUrbano(new(centro.x + lado * (-.59f + trilho * .24f), .025f, centro.z),
                        .07f, 3.04f, Zinco);
            }
            MarcarEntradaDoAbrigo(lado, frente, centro.z, comprimento, tinta);
            art.Box("Cobertura do passeio costeiro", new(centro.x, altura, centro.z),
                new(largura, .16f, comprimento), tinta, solid: true);
            art.Box("Banco do passeio costeiro", new(traseira, .34f, centro.z),
                new(.59f, .52f, 2.05f), madeira, solid: true);
            art.BatchDecoration(new(traseira, .63f, centro.z), new(.65f, .09f, 2.12f), madeira);
            for (int ponta = -1; ponta <= 1; ponta += 2)
            {
                float z = centro.z + ponta * (comprimento * .5f - .36f);
                art.Box("Pilar do passeio costeiro", new(traseira, (altura - .08f) * .5f, z),
                    new(.16f, altura - .08f, .19f), estrutura, solid: true);
            }

            var placa = new Vector3(frente + lado * .04f, altura - .24f, centro.z);
            art.BatchDecoration(placa, new(.105f, .34f, 3.44f), estrutura);
            art.Sign(marco.Nome.ToUpperInvariant(), new(frente - lado * .022f, placa.y, placa.z),
                .137f, new Color(.92f, .91f, .83f), lado * 90f);

            // Quatro perfis com a mesma modulação, sem luz dinâmica, fonte
            // exclusiva, atualização contínua ou sombras de peças finas.
            switch (marco.Trecho)
            {
                case 0: // Litoral popular: fileira terracota e reboco claro.
                    art.BatchDecoration(new(centro.x, altura + .12f, centro.z),
                        new(largura - .1f, .11f, comprimento - .12f), Terracotta);
                    if (!leve)
                        for (int ripas = -2; ripas <= 2; ripas++)
                            art.BatchDecoration(new(centro.x + ripas * .34f, altura + .19f, centro.z),
                                new(.08f, .05f, comprimento - .2f), areia, fine: true);
                    break;
                case 1: // Calado: costelas industriais aparentes.
                    for (int r = -2; r <= 2; r += leve ? 2 : 1)
                        art.BatchDecoration(new(centro.x, altura + .14f, centro.z + r * .92f),
                            new(largura, .13f, .089f), estrutura, fine: true);
                    break;
                case 2: // Vértice: segundo plano elevado azul sobre montagem metálica.
                    art.BatchDecoration(new(centro.x + lado * .24f, altura + .20f, centro.z + .34f),
                        new(largura - .56f, .24f, comprimento - 1.16f), Glass);
                    art.BatchDecoration(new(traseira, altura - .23f, centro.z),
                        new(.10f, .13f, comprimento - .86f), tinta);
                    break;
                default: // Costa Rosa: beiral duplo e friso noturno emissivo.
                    art.BatchDecoration(new(centro.x + lado * .20f, altura + .115f, centro.z),
                        new(largura - .45f, .085f, comprimento + .10f), LinenSign);
                    art.NeonTrim(new(frente + lado * .05f, altura - .075f, centro.z),
                        new(.075f, .06f, comprimento - .48f), tinta);
                    break;
            }
        }
    }
}
