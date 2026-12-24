using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    /// <summary>
    /// Universal urban interaction, establishments, collectibles, and per-city reputation/progression.
    /// </summary>
    internal sealed class CostaWorldInteractive
    {
        internal enum NodeKind
        {
            Shop, Food, Gym, Arcade, Bar, Dealer, Bench, Secret, Minigame
        }

        internal sealed class Node
        {
            internal string Id;
            internal NodeKind Kind;
            internal Vector3 Position;
            internal float Radius;
            internal int OpenHour;
            internal int CloseHour;
            internal string TitleEn;
            internal string TitlePt;
            internal string ActionEn;
            internal string ActionPt;
            internal Action OnInteract;
            internal GameObject Visual;
            internal bool Collected;
            internal bool RequiresVehicle;
            internal int PrecoBase, CategoriaPreco;
        }

        private static readonly string[] CityNames = { "Santa Luz", "Calado City", "Vértice City", "Costa Rosa" };
        private readonly List<Node> nodes = new();
        private readonly HarborBlockout art;
        private readonly Transform root;
        private readonly int[] cityRep = new int[4];
        private int collectiblesFound,versaoDosNos;
        private CacheDaBusca cacheDaBusca;
        private const int TotalCollectibles = 12;
        private ((string Rotulo, string Tecla, int Hora, int PrecoBase, int Preco,
            bool Fechado, bool Pt, CultureInfo Cultura) Chave, string Texto) avisoAtual, avisoAnterior;

        internal int CollectiblesFound => collectiblesFound;
        internal int CollectiblesTotal => TotalCollectibles;
        internal IReadOnlyList<Node> Nodes => nodes;

        internal CostaWorldInteractive(HarborBlockout art, Transform parent)
        {
            this.art = art;
            root = new GameObject("Urban interactive establishments").transform;
            root.SetParent(parent, false);
            LoadProgress();
        }

        internal int CityIndex(Vector3 pos)
        {
            if (pos.z < CostaCity.HighwayStart)
                return 0;
            for (int i = 0; i < CostaCity.Districts.Length; i++)
                if (Mathf.Abs(pos.z - CostaCity.Districts[i].Center) < 95f)
                    return i + 1;
            return 0;
        }

        internal int ApoioDeBairro(Vector3 position) => Reputation(CityIndex(position));
        internal int Reputation(int cityIndex) => cityRep[Mathf.Clamp(cityIndex, 0, cityRep.Length - 1)];

        internal string CityTitle(int cityIndex) => CityNames[Mathf.Clamp(cityIndex, 0, CityNames.Length - 1)];

        internal void AddReputation(Vector3 pos, int amount)
        {
            int idx = CityIndex(pos);
            cityRep[idx] = Mathf.Clamp(cityRep[idx] + amount, 0, 1000);
            PlayerPrefs.SetInt(CostaSlots.ChaveProgresso($"CostaCityRep_{idx}"), cityRep[idx]);
            PlayerPrefs.Save();
        }

        internal float PriceMultiplier(Vector3 pos)
        {
            int rep = Reputation(CityIndex(pos));
            return Mathf.Lerp(1f, 0.75f, Mathf.Clamp01(rep / 500f));
        }

        private void LoadProgress()
        {
            for (int i = 0; i < cityRep.Length; i++)
                cityRep[i] = PlayerPrefs.GetInt(CostaSlots.ChaveProgresso($"CostaCityRep_{i}"), 0);
            collectiblesFound = 0;
        }

        internal void BuildEstablishments(
            Action<string, int, int, float> onBuyFood,
            Action onStartGym,
            Action onStartArcade,
            Action onStartBasketball,
            Action onStartFishing,
            Action<int> onStartRacha,
            int savedRelics,
            Func<int, bool> onSecretFound,
            Action<Vector3> onSitBench,
            Action onNightclubDrink,
            Action onDealerUpgrade)
        {
            // 1. Supermercado / Lanchonete "Empório do Cais" (Santa Luz)
            var emporio = CostaEnderecos.Emporio;
            nodes.Add(new Node
            {
                Id = "food_santaluz", Kind = NodeKind.Food, Position = CostaEnderecos.Balcao(emporio),
                Radius = 2.4f, OpenHour = emporio.Abre, CloseHour = emporio.Fecha, PrecoBase = 35,
                TitleEn = "Santa Luz Market", TitlePt = "Empório Santa Luz",
                ActionEn = "Buy snack ($35 · +35 HP)", ActionPt = "Comprar lanche ($35 · +35 Vida)",
                OnInteract = () => onBuyFood("Lanche & Café", 35, 35, 0.45f)
            });

            // 2. Restaurante "Sabores de Calado" (Calado City)
            var restaurante = CostaEnderecos.Restaurante;
            nodes.Add(new Node
            {
                Id = "food_calado", Kind = NodeKind.Food, Position = CostaEnderecos.Balcao(restaurante),
                Radius = 2.4f, OpenHour = restaurante.Abre, CloseHour = restaurante.Fecha, PrecoBase = 65,
                TitleEn = "Calado Diner", TitlePt = "Restaurante Calado",
                ActionEn = "Order full meal ($65 · +70 HP)", ActionPt = "Pedir prato feito ($65 · +70 Vida)",
                OnInteract = () => onBuyFood("Prato Costeiro", 65, 70, 0.85f)
            });

            // 3. Academia "Ferro & Mar" (perto do Parque Mirante, Santa Luz)
            BuildGym(new Vector3(31f, 0f, 102f), onStartGym);

            // 4. Fliperama "Arcade Neon" (Costa Rosa)
            BuildArcade(onStartArcade);

            // 5. Boate / Bar "Clube Noturno Costa Rosa" (Costa Rosa - aberta principalmente à noite)
            BuildNightclub(new Vector3(-72f, 0f, CostaCity.Districts[2].Center - 14f), onNightclubDrink);

            // 6. Concessionária / Oficina Clandestina (Vértice City)
            BuildDealer(new Vector3(18f, 0f, CostaCity.Districts[1].Center + 13f), onDealerUpgrade);

            // 7. Quadra de Basquete Pública (Parque Mirante)
            BuildBasketballCourt(new Vector3(60f, 0f, 108f), onStartBasketball);

            // O Morro usa o mesmo desafio de lances livres e a mesma carteira,
            // sem reconstruir a quadra nem criar outro pagamento.
            nodes.Add(new Node
            {
                Id = "minigame_basket_mare", Kind = NodeKind.Minigame,
                Position = CostaCity.QuadraDoMorroDaMare, Radius = 3f,
                OpenHour = 0, CloseHour = 24,
                TitleEn = "Maré Court", TitlePt = "Quadra da Maré",
                ActionEn = "Play Free Throw Challenge", ActionPt = "Jogar Desafio de Basquete",
                OnInteract = onStartBasketball
            });

            // 8. Píer de Pesca (Cais de Santa Luz)
            BuildFishingSpot(new Vector3(24.2f, 0f, 16f), onStartFishing);

            for (int i = 0; i < CostaRacha.Pistas.Length; ++i)
            {
                int id = i;
                var pista = CostaRacha.Pistas[id];
                BuildRaceKiosk(pista.Quiosque + new Vector3(0f, 0f, 2.2f),
                    id switch { 0 => "CORRIDA NOTURNA", 1 => "DESAFIO DE DRIFT", 2 => "ARRANCADA 120 M", _ => "SPRINT NEON" },
                    pista.Modo switch
                    {
                        CostaRacha.Modalidade.Drift => new Color(.86f, .48f, .22f),
                        CostaRacha.Modalidade.Arrancada => new Color(.86f, .72f, .36f),
                        _ => new Color(.28f, .62f, .88f)
                    },
                    new Node
                    {
                        Id = $"minigame_racha_{id}", Kind = NodeKind.Minigame, Position = pista.Quiosque,
                        Radius = 3.2f, OpenHour = pista.Noturna ? 20 : 0, CloseHour = pista.Noturna ? 5 : 24,
                        RequiresVehicle = true, TitleEn = pista.En, TitlePt = pista.Pt,
                        ActionEn = "Enter race (as driver)", ActionPt = "Inscrever na prova (motorista)",
                        OnInteract = () => onStartRacha(id)
                    }, placaDeVertice: id == 0);
                MarcarGridDaProva(pista);
            }

            // 11. Bancos de praça interativos (para sentar e recuperar fôlego/vida devagar)
            Vector3 BancoRegional(int regiao, int lado) =>
                CostaCity.BancoDaPracaRegional(CostaCity.CentroDaPracaRegional(regiao), lado);
            Vector3[] benches =
            {
                new(-56f, 0f, 34f), new(-25f, 0f, 52.5f), new(42f, 0f, 96f),
                BancoRegional(1, -1), BancoRegional(2, -1),
                CostaCity.Largos[0].Banco, CostaCity.Largos[1].Banco, CostaCity.Largos[2].Banco,
                BancoRegional(1, 1), BancoRegional(2, 1)
            };
            for (int i = 0; i < benches.Length; i++)
            {
                Vector3 b = benches[i];
                nodes.Add(new Node
                {
                    Id = $"bench_{i}", Kind = NodeKind.Bench, Position = b, Radius = 1.9f,
                    OpenHour = 0, CloseHour = 24,
                    TitleEn = "Park Bench", TitlePt = "Banco da Praça",
                    ActionEn = "Rest (+stamina & calm)", ActionPt = "Descansar (recupera fôlego)",
                    OnInteract = () => onSitBench(b)
                });
            }

            for (int i = 0; i < CostaEnderecos.Postos.Length; i++)
            {
                var banco = CostaEnderecos.Postos[i].Descanso;
                Vector3 p = new(banco.X, 0, banco.Z);
                nodes.Add(new Node
                {
                    Id = $"descanso_regional_{i}", Kind = NodeKind.Bench, Position = p,
                    Radius = 1.30f, OpenHour = 0, CloseHour = 24,
                    TitleEn = "Travel lounge", TitlePt = "Sala de descanso",
                    ActionEn = "Rest (+stamina & health)", ActionPt = "Descansar (+fôlego e vida)",
                    OnInteract = () => onSitBench(p)
                });
            }

            // 12. Colecionáveis secretos espalhados por telhados, becos e terraços
            Vector3 Abrigo(int regiao)
            {
                var sala = CostaEnderecos.Recantos[regiao].Sala;
                return new Vector3(sala.X,.50f,sala.Z);
            }
            Vector3[] secrets =
            {
                new(22.8f, 0.15f, 12f), // Parapeito em frente ao guindaste
                new(-130.5f, 0.5f, 65f), // Beco oeste de Santa Luz
                new(-55f, 23.2f, 64f),   // Terraço do Grand Hotel Atlântico
                new(48f, 0.5f, 136f),    // Atrás da roda-gigante
                new(-102f, 0.5f, 150f),  // Fundo da Vila 02
                new(31f, 9.9f, 60f),     // Terraço do Hospital Costeiro
                Abrigo(0), // Farol Cego
                new(28f, 6.6f, CostaCity.Districts[0].Center - 36f),  // Telhado Garagem do Cais
                new(-73f, 16.6f, CostaCity.Districts[1].Center + 16f), // Terraço Centro Tecnológico
                Abrigo(1), // Frequência Zero
                new(12f, 9.9f, CostaCity.Districts[2].Center - 36f),  // Terraço Apartamentos Mirante
                Abrigo(2)  // Última Sessão
            };

            for (int i = 0; i < secrets.Length; i++)
            {
                string id = $"CostaSecret_{i}";
                bool found = (savedRelics & (1 << i)) != 0 || PlayerPrefs.GetInt(CostaSlots.ChaveProgresso(id), 0) != 0;
                if (found)
                    collectiblesFound++;

                GameObject orb = art.Part(root, PrimitiveType.Sphere, $"Relic {i + 1}",
                    secrets[i] + Vector3.up * 0.65f, new Vector3(0.42f, 0.42f, 0.42f),
                    new Color(0.98f, 0.78f, 0.24f), finish: HarborBlockout.Finish.Metal);
                orb.SetActive(!found);

                CostaLugares.Recanto sala = null;
                foreach (var local in CostaEnderecos.Recantos)
                    if (local.Relicario == i) { sala = local; break; }
                int idx = i;
                nodes.Add(new Node
                {
                    Id = id, Kind = NodeKind.Secret, Position = secrets[i], Radius = sala == null ? 2.0f : 1.7f,
                    OpenHour = 0, CloseHour = 24,
                    TitleEn = "Hidden Coastal Relic", TitlePt = "Relíquia Costeira Secreta",
                    ActionEn = sala == null ? "Collect relic (+$500)" : $"Collect · {sala.NomeEn} (+$500)",
                    ActionPt = sala == null ? "Coletar relíquia (+$500)" : $"Coletar · {sala.NomePt} (+$500)",
                    Visual = orb, Collected = found,
                    OnInteract = () =>
                    {
                        Node n = nodes.Find(x => x.Id == id);
                        if (n == null || n.Collected || !onSecretFound(idx))
                            return;
                        n.Collected = true;
                        versaoDosNos++;
                        if (n.Visual != null)
                            n.Visual.SetActive(false);
                        collectiblesFound++;
                    }
                });
            }
        }

        private void BuildGym(Vector3 pos, Action onStartGym)
        {
            art.Box("Gym floor", pos + new Vector3(0f, 0.04f, 0f), new Vector3(9.5f, 0.08f, 7.5f),
                new Color(0.22f, 0.25f, 0.28f), true);
            art.Box("Gym canopy", pos + new Vector3(0f, 3.1f, 0f), new Vector3(9.6f, 0.22f, 7.6f),
                new Color(0.18f, 0.22f, 0.25f));
            for (int side = -1; side <= 1; side += 2)
                art.Box("Gym post", pos + new Vector3(side * 4.4f, 1.55f, -3.4f), new Vector3(0.3f, 3.1f, 0.3f),
                    HarborBlockout.Amber, true);
            art.Box("Bench press", pos + new Vector3(-1.8f, 0.45f, 0f), new Vector3(0.8f, 0.5f, 1.8f),
                new Color(.22f,.43f,.40f), true);
            art.Box("Barbell", pos + new Vector3(-1.8f, 1.05f, -0.5f), new Vector3(2.1f, 0.08f, 0.08f),
                new Color(0.75f, 0.77f, 0.79f), finish: HarborBlockout.Finish.Metal);
            if(!art.MontarNaRua("CidadePassarela","CavaletesDeSupino",pos+new Vector3(-1.8f,0f,0f),
                new Color(.26f,.32f,.38f)))
            {
                // As anilhas pertencem ao fallback do aparelho, sem duplicar
                // o conjunto da autoria nem adicionar massa/colisão.
                for(int lado=-1;lado<=1;lado+=2)
                {
                    var eixo=pos+new Vector3(-1.8f+lado*.83f,1.05f,-.5f);
                    art.DiscoDoSupino(eixo,.21f,.085f,new Color(.16f,.19f,.20f));
                    art.DiscoDoSupino(eixo+Vector3.right*lado*.065f,.072f,.038f,new Color(.65f,.69f,.70f));
                }
            }
            art.Sign("ACADEMIA FERRO & MAR", pos + new Vector3(0f, 3.1f, -3.85f), 0.15f, HarborBlockout.Amber);
            nodes.Add(new Node
            {
                Id = "gym_mirante", Kind = NodeKind.Gym, Position = pos + new Vector3(-1.8f, 0f, -1.6f),
                Radius = 2.6f, OpenHour = 6, CloseHour = 23,
                TitleEn = "Iron & Sea Gym", TitlePt = "Academia Ferro & Mar",
                ActionEn = "Train strength · Crouch to practice", ActionPt = "Treinar força · Agache para praticar",
                OnInteract = onStartGym
            });
        }

        private void BuildArcade(Action onStartArcade)
        {
            var loja = CostaEnderecos.Fliperama;
            nodes.Add(new Node
            {
                Id = "arcade_vice", Kind = NodeKind.Arcade, Position = CostaEnderecos.Balcao(loja),
                Radius = 2.4f, OpenHour = loja.Abre, CloseHour = loja.Fecha,
                TitleEn = "Neon Arcade", TitlePt = "Arcade Neon",
                ActionEn = "Play Retro Shooter ($20)", ActionPt = "Jogar Fliperama ($20)",
                OnInteract = onStartArcade
            });
        }

        private void BuildNightclub(Vector3 pos, Action onNightclubDrink)
        {
            Color club = new(0.68f, 0.22f, 0.56f);
            art.Box("Club stage", pos + new Vector3(0f, 0.12f, 0f), new Vector3(8.2f, 0.24f, 6.2f),
                new Color(0.16f, 0.14f, 0.20f), true);
            art.Box("Club bar", pos + new Vector3(0f, 0.62f, -2.2f), new Vector3(4.2f, 1.0f, 0.7f), club, true);
            art.MontarNaRua("CidadeBar", "BalcaoDaOrla", pos + new Vector3(0f, 1.12f, -2.2f), club);
            art.Sign("BOATE ROSA NIGHTS", pos + new Vector3(0f, 2.4f, -3.1f), 0.16f, club);
            nodes.Add(new Node
            {
                Id = "club_vice", Kind = NodeKind.Bar, Position = pos + new Vector3(0f, 0f, -3.2f),
                Radius = 2.7f, OpenHour = 19, CloseHour = 6,
                TitleEn = "Rosa Nights Club", TitlePt = "Boate Rosa Nights",
                PrecoBase = 45,
                ActionEn = "Order club drink ($45 · +40 HP & Rep)", ActionPt = "Pedir drink ($45 · +40 Vida & Rep)",
                OnInteract = onNightclubDrink
            });
        }

        private void BuildDealer(Vector3 pos, Action onDealerUpgrade)
        {
            var cabine = art.Box("Dealer booth", pos + new Vector3(0f, 1.4f, 0f), new Vector3(4.6f, 2.8f, 3.2f),
                new Color(0.24f, 0.27f, 0.30f), true);
            bool revestida = art.RevestirCabineDaTunagem(cabine);
            art.Sign("TUNAGEM VÉRTICE", pos + new Vector3(0f, 2.45f, revestida ? -1.584f : -1.64f),
                revestida ? .20f : .14f, revestida ? new(.91f,.94f,.87f) : new(.22f,.68f,.62f));
            nodes.Add(new Node
            {
                Id = "dealer_vertice", Kind = NodeKind.Dealer, Position = pos + new Vector3(0f, 0f, -2.5f),
                Radius = 3.0f, OpenHour = 0, CloseHour = 24,
                TitleEn = "Vértice Tuners", TitlePt = "Tunagem Vértice",
                PrecoBase = 120, CategoriaPreco = 1,
                ActionEn = "Repair and tune vehicle ($120)", ActionPt = "Reparar e ajustar veículo ($120)",
                RequiresVehicle = true,
                OnInteract = onDealerUpgrade
            });
        }

        private void BuildBasketballCourt(Vector3 pos, Action onStartBasketball)
        {
            art.Box("Court surface", pos + new Vector3(0f, 0.035f, 0f), new Vector3(11f, 0.07f, 15f),
                new Color(0.26f, 0.38f, 0.44f), true);
            art.Box("Hoop post", pos + new Vector3(0f, 1.65f, 6.8f), new Vector3(0.22f, 3.3f, 0.22f),
                new Color(0.20f, 0.22f, 0.24f), true);
            art.Box("Backboard", pos + new Vector3(0f, 3.15f, 6.35f), new Vector3(1.65f, 1.05f, 0.08f), Color.white);
            art.MontarNaRua("CidadeQuadra", "MeiaQuadra", pos, Color.white);
            if (!art.MontarNaRua("CidadeQuadra", "CestaDaPraca", pos, Color.white))
                art.Box("Rim", pos + new Vector3(0f, 2.85f, 5.95f), new Vector3(0.55f, 0.06f, 0.55f),
                    new Color(0.92f, 0.38f, 0.18f));
            nodes.Add(new Node
            {
                Id = "minigame_basket", Kind = NodeKind.Minigame, Position = pos + new Vector3(0f, 0f, 1.2f),
                Radius = 3.0f, OpenHour = 6, CloseHour = 23,
                TitleEn = "Street Basketball", TitlePt = "Basquete de Rua",
                ActionEn = "Play Free Throw Challenge", ActionPt = "Jogar Desafio de Basquete",
                OnInteract = onStartBasketball
            });
        }

        private void BuildFishingSpot(Vector3 pos, Action onStartFishing)
        {
            art.Box("Fishing crate", pos + new Vector3(-0.9f, 0.3f, 0f), new Vector3(0.7f, 0.6f, 0.7f),
                new Color(0.45f, 0.32f, 0.20f), true);
            art.Sign("PESCA NO CAIS", pos + new Vector3(-0.9f, 1.3f, 0f), 0.11f, HarborBlockout.Mint, 90f);
            nodes.Add(new Node
            {
                Id = "minigame_fish", Kind = NodeKind.Minigame, Position = pos + new Vector3(-1.3f, 0f, 0f),
                Radius = 2.4f, OpenHour = 0, CloseHour = 24,
                TitleEn = "Quay Fishing", TitlePt = "Pesca no Cais",
                ActionEn = "Cast fishing line", ActionPt = "Pescar no cais",
                OnInteract = onStartFishing
            });
        }

        private void MarcarGridDaProva(CostaRacha.Pista pista)
        {
            var tinta = new Color(.91f, .71f, .25f);
            Vector3 frente = Quaternion.Euler(0f, pista.Rumo, 0f) * Vector3.forward;
            Vector3 lado = Quaternion.Euler(0f, pista.Rumo, 0f) * Vector3.right;
            // Só pintura: a largada e a chegada não adicionam colisores na pista.
            for (int i = 0; i < 6; i++)
            {
                float deslocamento = (i - 2.5f) * .55f;
                Vector3 p = pista.Largada + lado * deslocamento + frente * .86f;
                art.PinturaDoPorto(p.x, p.z, .43f, .25f, tinta, pista.Rumo);
                if (pista.Modo != CostaRacha.Modalidade.Arrancada) continue;
                Vector3 fim = pista.Portoes[0] + lado * deslocamento;
                art.PinturaDoPorto(fim.x, fim.z, .46f, .29f, Color.white, pista.Rumo);
                art.PinturaDoPorto(fim.x, fim.z + (i % 2 == 0 ? -.28f : .28f), .46f, .24f, tinta, pista.Rumo);
            }
        }

        private void BuildRaceKiosk(Vector3 pos, string title, Color accent, Node node, bool placaDeVertice = false)
        {
            art.Box(title + " arch", pos + new Vector3(0f, 1.8f, 0f), new Vector3(0.4f, 3.6f, 0.4f), accent, true);
            if (placaDeVertice)
            {
                // A chapa abraça o poste existente, atrás do plano das letras.
                // Faz parte do lote visual, sem colisor ou zona de interação nova.
                Vector3 chapa = pos + new Vector3(0f, 3.1f, -.212f);
                Vector3 medida = new(3.45f, .59f, .22f);
                Color marinho = new(.088f, .19f, .212f);
                if (!art.MontarNaRua("CidadeSaloes", "PlacaCorridaNoturna", chapa, marinho, escala: medida))
                    art.BatchDecoration(chapa, medida, marinho);
            }
            art.Sign(title, pos + new Vector3(0f, 3.1f, -0.35f), 0.14f, accent);
            nodes.Add(node);
        }

        internal static bool IsOpen(Node node, float hour)
        {
            if (node.OpenHour == 0 && node.CloseHour == 24)
                return true;
            if (node.OpenHour < node.CloseHour)
                return hour >= node.OpenHour && hour < node.CloseHour;
            return hour >= node.OpenHour || hour < node.CloseHour;
        }

        internal Node FindNearby(Vector3 playerPos,bool driving)=>
            cacheDaBusca.Buscar(nodes,versaoDosNos,playerPos,driving);

        // Dois observadores podem alternar pedidos no mesmo quadro. A posição
        // é a chave exata e toda coleta/inclusão invalida o resultado anterior.
        internal struct CacheDaBusca
        {
            private struct Entrada
            {
                internal bool Valida,Dirigindo;
                internal int Quantidade,Versao;
                internal Vector3 Posicao;
                internal Node Resultado;
                internal bool Corresponde(int quantidade,int versao,Vector3 pos,bool dirigindo)=>
                    Valida&&Quantidade==quantidade&&Versao==versao&&Dirigindo==dirigindo&&Posicao.Equals(pos);
            }
            private Entrada recente,anterior;
            internal Node Buscar(List<Node> nos,int versao,Vector3 pos,bool dirigindo)
            {
                if(recente.Corresponde(nos.Count,versao,pos,dirigindo))return recente.Resultado;
                if(anterior.Corresponde(nos.Count,versao,pos,dirigindo))
                {
                    (recente,anterior)=(anterior,recente);
                    return recente.Resultado;
                }
                Node best=null;
                float bestDist=float.PositiveInfinity;
                for(int i=0;i<nos.Count;i++)
                {
                    Node no=nos[i];
                    if(no.Collected||no.RequiresVehicle!=dirigindo)continue;
                    float d=(pos-no.Position).sqrMagnitude;
                    if(d<=no.Radius*no.Radius&&d<bestDist){bestDist=d;best=no;}
                }
                anterior=recente;
                recente=new Entrada{Valida=true,Quantidade=nos.Count,Versao=versao,Dirigindo=dirigindo,Posicao=pos,Resultado=best};
                return best;
            }
        }

        internal string Prompt(Node node, string useKey, float hour, int preco = 0)
        {
            if (node == null)
                return "";
            // Hora e preço são consultados sempre. Só a formatação do aviso é
            // reaproveitada: IMGUI pode pedir o mesmo texto várias vezes por quadro.
            bool fechado = !IsOpen(node, hour);
            bool pt = Portuguese;
            string rotulo = fechado ? (pt ? node.TitlePt : node.TitleEn) : (pt ? node.ActionPt : node.ActionEn);
            int precoBase = !fechado && node.PrecoBase > 0 && preco > 0 && preco != node.PrecoBase ? node.PrecoBase : 0;
            var chave = (rotulo, fechado ? null : useKey, fechado ? node.OpenHour : 0, precoBase,
                precoBase != 0 ? preco : 0, fechado, pt, fechado || precoBase != 0 ? CultureInfo.CurrentCulture : null);
            if (avisoAtual.Texto != null && avisoAtual.Chave == chave) return avisoAtual.Texto;
            if (avisoAnterior.Texto != null && avisoAnterior.Chave == chave)
            {
                (avisoAtual, avisoAnterior) = (avisoAnterior, avisoAtual);
                return avisoAtual.Texto;
            }

            string texto;
            if (fechado)
                texto = pt ? $"{rotulo} (Abre às {node.OpenHour:00}:00)" : $"{rotulo} (Opens {node.OpenHour:00}:00)";
            else
            {
                if (precoBase != 0)
                    rotulo = rotulo.Replace($"${precoBase}", $"${preco}");
                texto = $"{useKey} {rotulo}";
            }
            avisoAnterior = avisoAtual;
            avisoAtual = (chave, texto);
            return texto;
        }
    }
}
