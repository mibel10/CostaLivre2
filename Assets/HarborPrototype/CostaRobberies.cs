using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaRobberies
    {
        internal const int LegacySites = 9;
        internal readonly struct Site
        {
            internal readonly Vector3 Point;
            internal readonly int[] Produtos;
            internal readonly int SegundosDeColeta, Reposicao, Abre, Fecha, Comercio;
            internal bool Casual => Produtos != null;
            internal bool Aberta(float hora) => !Casual ||
                hora >= 0f && hora < 24f && (hora >= Abre && hora < Fecha);
            internal bool DoJogador(CostaComercio.Conta conta) =>
                Casual && Comercio >= 0 && (conta.lojas & (1 << Comercio)) != 0;
            private readonly string english;
            private readonly string portuguese;

            internal string Name => L(english, portuguese);

            internal Site(Vector3 point, string en, string pt, int duracao = 8, int reposicao = 90,
                int abre = 0, int fecha = 24, int comercio = -1, int[] produtos = null)
            {
                Point = point;
                english = en;
                portuguese = pt;
                SegundosDeColeta = duracao;
                Reposicao = reposicao;
                Abre = abre;
                Fecha = fecha;
                Comercio = comercio;
                Produtos = produtos;
            }
        }

        internal static readonly Site[] Sites =
        {
            new(CostaCity.Hotel + new Vector3(-6, 0, 5), "Grand Hotel Atlântico", "Grand Hotel Atlântico"),
            new(CostaCity.Museum + new Vector3(2.1f, 0, 10), "Santa Luz Museum", "Museu de Santa Luz"),
            new(CostaCity.Jeweler + new Vector3(4, 0, 5), "Áurea Jeweler", "Joalheria Áurea"),
            new(CostaCity.Electronics + new Vector3(2, 0, 7), "Electronics store", "Loja de informática"),
            new(CostaInteriorPlan.Cafe + new Vector3(1.4f, 0, 1.8f), "Praça Café", "Café da Praça"),
            new(new Vector3(-13f, 0, 198f), "North Coast Gas Station", "Posto Costa Norte"),
            new(new Vector3(-69f, 0, 72f), "Central Pharmacy", "Farmácia Central"),
            new(new Vector3(-61f, 0, CostaCity.Districts[0].Center + 12f), "Calado Lottery", "Lotérica Calado"),
            new(new Vector3(-58f, 0, CostaCity.Districts[2].Center + 14f), "Costa Rosa Restaurant", "Restaurante Costa Rosa"),

            // Novos pontos usam balcões já jogáveis, não criam prédios em cima da cidade.
            new(CostaCity.GunCounter, "Santa Luz armory", "Armaria Santa Luz", 8, 105, 7, 23, produtos: new[] { 7, 8 }),
            new(CostaFashion.ShopPoint(0), "Santa Luz apparel", "Vestuário de Santa Luz", 5, 70, 7, 23, produtos: new[] { 9 }),
            new(CostaFashion.ShopPoint(1), "Calado apparel", "Vestuário de Calado", 5, 70, 7, 23, produtos: new[] { 9, 1 }),
            new(CostaFashion.ShopPoint(2), "Vértice apparel", "Vestuário de Vértice", 6, 70, 7, 23, produtos: new[] { 0 }),
            new(CostaFashion.ShopPoint(3), "Costa Rosa apparel", "Vestuário Costa Rosa", 6, 80, 7, 23, produtos: new[] { 9, 9, 10 }),

            new(CostaCity.Vendors[0], "Boardwalk vendor", "Vendedor do Calçadão", 5, 80, 0, 24, produtos: new[] { 1, 10 }),
            new(CostaCity.Vendors[1], "Market vendor", "Vendedor do Mercado", 5, 80, 0, 24, produtos: new[] { 1, 9 }),
            new(CostaDealership.SantaLuzShowroom, "Santa Luz dealership", "Concessionária Santa Luz", 8, 110, 7, 23, produtos: new[] { 8, 10 }),
            new(CostaDealership.VerticeShowroom, "Vértice dealership", "Concessionária Vértice", 9, 110, 7, 23, produtos: new[] { 6, 10 }),
            new(CostaBuildTuning.CityWorkshop + Vector3.back * 2.4f, "City workshop", "Oficina Santa Luz", 7, 95, 6, 23, produtos: new[] { 7, 7 }),
            new(CostaComercio.Pontos[0], "Waterfront snack bar", "Lanchonete da Orla", 5, 75, 6, 23, 0, new[] { 10 }),
            new(CostaComercio.Pontos[1], "Lookout market", "Mercado do Mirante", 5, 75, 6, 23, 1, new[] { 9, 10 }),
            new(CostaComercio.Pontos[2], "Heron Island stall", "Banca das Garças", 5, 75, 6, 23, 2, new[] { 1, 10 }),
            ComercioDeRua(CostaEnderecos.Emporio, "Santa Luz Market", "Empório Santa Luz", 5, 70, new[] { 10, 9 }),
            ComercioDeRua(CostaEnderecos.Restaurante, "Calado Diner", "Restaurante Calado", 6, 80, new[] { 1, 9 }),
            ComercioDeRua(CostaEnderecos.Fliperama, "Neon Arcade", "Arcade Neon", 7, 95, new[] { 7, 10 }),
            new(CostaEnderecos.Guiche(0), "Calado service counter", "Guichê automotivo de Calado", 7, 100, 6, 23, produtos: new[] { 7, 10 }),
            new(CostaEnderecos.Guiche(1), "Vértice service counter", "Guichê automotivo de Vértice", 7, 100, 6, 23, produtos: new[] { 7, 8 }),
            new(CostaEnderecos.Guiche(2), "Costa Rosa service counter", "Guichê automotivo de Costa Rosa", 7, 100, 6, 23, produtos: new[] { 0, 10 })
        };

        private const float LimiteDoIndice = 1048576f;
        private const float RaioDoBalcao = 2.05f, RaioDaSeguranca = 26f;
        private const float CelulaDoBalcao = 8f, CelulaDaSeguranca = 32f;
        private static readonly Dictionary<Vector2Int, List<int>> indiceBalcao =
            Indexar(RaioDoBalcao, CelulaDoBalcao, Sites.Length);
        private static readonly Dictionary<Vector2Int, List<int>> indiceSeguranca =
            Indexar(RaioDaSeguranca, CelulaDaSeguranca, LegacySites);
        private const float CelulaDosIcones = 32f;
        private static readonly Dictionary<Vector2Int, List<int>> indiceIcones =
            Indexar(20f, CelulaDosIcones, Sites.Length);

        private static int CelulaDeLoja(float n, float passo) => Mathf.FloorToInt(n / passo);

        private static Dictionary<Vector2Int, List<int>> Indexar(float raio, float passo, int total)
        {
            var indice = new Dictionary<Vector2Int, List<int>>();
            float margem = raio + 1f;
            for (int i = 0; i < total; i++)
            {
                Vector3 p = Sites[i].Point;
                if (!(Mathf.Abs(p.x) < LimiteDoIndice - margem && Mathf.Abs(p.z) < LimiteDoIndice - margem))
                    return null;
                int xmin = CelulaDeLoja(p.x - margem, passo), xmax = CelulaDeLoja(p.x + margem, passo);
                int zmin = CelulaDeLoja(p.z - margem, passo), zmax = CelulaDeLoja(p.z + margem, passo);
                for (int x = xmin; x <= xmax; x++)
                for (int z = zmin; z <= zmax; z++)
                {
                    var chave = new Vector2Int(x, z);
                    if (!indice.TryGetValue(chave, out var ids))
                        indice.Add(chave, ids = new List<int>(4));
                    // Ordem original: preserva a prioridade, inclusive empates.
                    ids.Add(i);
                }
            }
            return indice;
        }

        internal readonly struct Candidatos
        {
            private readonly List<int> ids;
            internal readonly int Total;
            internal Candidatos(List<int> ids, int total) { this.ids = ids; Total = total; }
            internal int this[int i] => ids == null ? i : ids[i];
        }

        internal static Candidatos IconesProximos(Vector3 olho)
        {
            if (indiceIcones == null || !float.IsFinite(olho.x) || !float.IsFinite(olho.y) || !float.IsFinite(olho.z))
                return new Candidatos(null, Sites.Length);
            if (!(Mathf.Abs(olho.x) < LimiteDoIndice && Mathf.Abs(olho.z) < LimiteDoIndice)) return default;
            return indiceIcones.TryGetValue(new Vector2Int(CelulaDeLoja(olho.x, CelulaDosIcones),
                CelulaDeLoja(olho.z, CelulaDosIcones)), out var ids) ? new Candidatos(ids, ids.Count) : default;
        }

        private static Candidatos Locais(Vector3 posicao, bool seguranca)
        {
            var indice = seguranca ? indiceSeguranca : indiceBalcao;
            if (indice == null) return new Candidatos(null, seguranca ? LegacySites : Sites.Length);
            if (!(Mathf.Abs(posicao.x) < LimiteDoIndice && Mathf.Abs(posicao.z) < LimiteDoIndice))
                return default;
            float passo = seguranca ? CelulaDaSeguranca : CelulaDoBalcao;
            return indice.TryGetValue(new Vector2Int(CelulaDeLoja(posicao.x, passo),
                CelulaDeLoja(posicao.z, passo)), out var ids) ? new Candidatos(ids, ids.Count) : default;
        }

        internal static int SegurancaMaisProxima(Vector3 posicao)
        {
            float menor = RaioDaSeguranca * RaioDaSeguranca;
            int local = -1;
            var candidatos = Locais(posicao, true);
            for (int n = 0; n < candidatos.Total; n++)
            {
                int i = candidatos[n];
                float distancia = (Sites[i].Point - posicao).sqrMagnitude;
                if (distancia < menor)
                {
                    menor = distancia;
                    local = i;
                }
            }
            return local;
        }

        private static Site ComercioDeRua(CostaLugares.Comercio c, string en, string pt,
            int coleta, int reposicao, int[] produtos) =>
            new(CostaEnderecos.Balcao(c), en, pt, coleta, reposicao, c.Abre, c.Fecha, produtos: produtos);

        internal static int PertoDoBalcao(Vector3 posicao, bool incluirLegados)
        {
            int local = -1;
            float menor = RaioDoBalcao * RaioDoBalcao;
            var candidatos = Locais(posicao, false);
            for (int n = 0; n < candidatos.Total; n++)
            {
                int i = candidatos[n];
                if (!incluirLegados && i < LegacySites) continue;
                float distancia = (posicao - Sites[i].Point).sqrMagnitude;
                if (distancia <= menor)
                {
                    menor = distancia;
                    local = i;
                }
            }
            return local;
        }

        internal static Vector3 PickupTarget(int site) => Sites[site].Point + Vector3.up * 0.81f;
        private readonly GameObject[] cases = new GameObject[Sites.Length];
        private readonly float[] available = new float[Sites.Length];
        private readonly long[] availableUtc = new long[Sites.Length];
        private CostaLedger.Account saqueAplicado;
        private float messageUntil;
        private string noticeEn = "";
        private string noticePt = "";

        internal string Notice => Time.time < messageUntil ? L(noticeEn, noticePt) : "";

        internal CostaRobberies(HarborBlockout art)
        {
            for (int i = 0; i < Sites.Length; i++)
            {
                Vector3 point = Sites[i].Point;
                if (Sites[i].Casual)
                {
                    // Visual leve, nenhum colisor e nenhum NPC extra no caminho da compra.
                    Transform caixa = art.Box("Caixa do comércio", point + new Vector3(.65f, .14f, .35f),
                        new(.46f, .28f, .34f), new(.26f, .32f, .36f), bake: false).transform;
                    caixa.localScale = Vector3.one;
                    caixa.GetComponent<Renderer>().enabled = false;
                    art.Part(caixa, PrimitiveType.Cube, "Caixa de estoque", Vector3.zero,
                        new(.46f,.28f,.34f), new(.28f,.37f,.40f));
                    art.Part(caixa, PrimitiveType.Cube, "Selo do comércio", new(0,.145f,.075f),
                        new(.23f,.019f,.12f), HarborBlockout.Amber);
                    cases[i] = caixa.gameObject;
                    caixa.gameObject.SetActive(false);
                    continue;
                }
                if (i >= 5)
                    BuildStorefront(art, point, i);
                art.Box("Display pedestal", point + Vector3.up * 0.38f, new Vector3(0.78f, 0.76f, 0.69f),
                    new Color(0.22f, 0.25f, 0.24f), true);
                Transform display = art.Box("Loot display tray", point + Vector3.up * 0.78f,
                    new Vector3(0.63f, 0.04f, 0.53f), new Color(0.12f, 0.14f, 0.15f)).transform;
                display.localScale = Vector3.one;
                cases[i] = display.gameObject;
                // Child sizes are in metres. The tray is a separate mesh.
                art.Part(display, PrimitiveType.Cube, "Tray", Vector3.zero, new(0.63f, 0.04f, 0.53f),
                    new Color(0.12f, 0.14f, 0.15f));
                display.GetComponent<Renderer>().enabled = false;
                DressDisplay(art, display, i);
            }
        }

        private static void DressDisplay(HarborBlockout art, Transform display, int site)
        {
            Color gold = HarborBlockout.Amber;
            Color dark = new(0.08f, 0.12f, 0.15f);
            switch (site)
            {
                case 0:
                    art.Part(display, PrimitiveType.Cube, "Gold watch strap", new(-0.14f, 0.05f, 0), new(0.08f, 0.05f, 0.32f), gold);
                    art.Part(display, PrimitiveType.Cylinder, "Watch dial", new(-0.14f, 0.07f, 0.02f), new(0.15f, 0.04f, 0.15f), dark);
                    art.Part(display, PrimitiveType.Capsule, "Silverware", new(0.15f, 0.05f, 0), new(0.07f, 0.05f, 0.27f), Color.gray);
                    break;
                case 1:
                    art.Part(display, PrimitiveType.Cube, "Painting frame", new(-0.14f, 0.19f, 0.08f), new(0.28f, 0.32f, 0.05f), gold);
                    art.Part(display, PrimitiveType.Cube, "Painted canvas", new(-0.14f, 0.19f, 0.048f), new(0.23f, 0.27f, 0.015f), new Color(0.20f, 0.44f, 0.42f));
                    art.Part(display, PrimitiveType.Sphere, "Historic vase", new(0.16f, 0.12f, 0), new(0.15f, 0.21f, 0.15f), new Color(0.65f, 0.36f, 0.18f));
                    art.Part(display, PrimitiveType.Cylinder, "Collectible coin", new(.18f,.04f,-.15f),
                        new(.11f,.018f,.11f), gold);
                    break;
                case 2:
                    for (int i = -1; i <= 1; i++)
                    {
                        var gem = art.Part(display, PrimitiveType.Cube, i == 0 ? "Diamond" : "Ruby",
                            new(i * 0.16f, 0.075f, 0), new(0.093f, 0.093f, 0.093f),
                            i == 0 ? new Color(0.76f, 0.95f, 1f) : new Color(0.76f, 0.09f, 0.23f));
                        gem.transform.localRotation = Quaternion.Euler(30, 45, 28);
                    }
                    break;
                case 4:
                    art.Part(display, PrimitiveType.Cube, "Cash register", new(0, 0.08f, 0), new(0.36f, 0.14f, 0.28f), dark);
                    art.Part(display, PrimitiveType.Capsule, "Silver tray", new(0.18f, 0.05f, 0.06f), new(0.08f, 0.04f, 0.22f), Color.gray);
                    break;
                case 5:
                    art.Part(display, PrimitiveType.Cube, "Station safe box", new(0, 0.10f, 0), new(0.38f, 0.18f, 0.32f), new Color(0.28f, 0.32f, 0.36f));
                    art.Part(display, PrimitiveType.Cylinder, "Safe dial", new(0, 0.10f, -0.17f), new(0.10f, 0.02f, 0.10f), gold);
                    break;
                case 6:
                    art.Part(display, PrimitiveType.Cube, "Pharmacy lockbox", new(-0.08f, 0.09f, 0), new(0.32f, 0.14f, 0.24f), new Color(0.92f, 0.94f, 0.96f));
                    art.Part(display, PrimitiveType.Cube, "Red cross", new(-0.08f, 0.17f, 0), new(0.10f, 0.015f, 0.03f), new Color(0.84f, 0.18f, 0.20f));
                    art.Part(display, PrimitiveType.Cube, "Red cross vertical", new(-0.08f, 0.17f, 0), new(0.03f, 0.015f, 0.10f), new Color(0.84f, 0.18f, 0.20f));
                    art.Part(display, PrimitiveType.Cube, "Perfume bottle", new(.19f,.09f,0),
                        new(.09f,.13f,.08f), new Color(.63f,.28f,.52f));
                    break;
                case 7:
                    art.Part(display, PrimitiveType.Cube, "Lottery cash case", new(0, 0.08f, 0), new(0.42f, 0.12f, 0.28f), new Color(0.14f, 0.42f, 0.26f));
                    art.Part(display, PrimitiveType.Cube, "Gold band", new(0, 0.145f, 0), new(0.43f, 0.02f, 0.06f), gold);
                    break;
                case 8:
                    art.Part(display, PrimitiveType.Cube, "VIP vault box", new(0, 0.10f, 0), new(0.38f, 0.16f, 0.28f), new Color(0.36f, 0.14f, 0.24f));
                    art.Part(display, PrimitiveType.Cylinder, "Gold watch", new(0.14f, 0.19f, 0), new(0.12f, 0.04f, 0.12f), gold);
                    break;
                default:
                    art.Part(display, PrimitiveType.Cube, "Laptop keyboard", new(0, 0.05f, -0.04f), new(0.39f, 0.04f, 0.26f), dark);
                    art.Part(display, PrimitiveType.Cube, "Laptop screen", new(0, 0.18f, 0.10f), new(0.39f, 0.24f, 0.035f), new Color(0.25f, 0.54f, 0.66f));
                    art.Part(display, PrimitiveType.Cube, "Graphics card", new(-.12f,.08f,-.18f), new(.21f,.035f,.085f), Color.gray);
                    art.Part(display, PrimitiveType.Cube, "Digital camera", new(.18f,.10f,-.17f), new(.16f,.11f,.08f), dark);
                    break;
            }
        }

        private static void BuildStorefront(HarborBlockout art, Vector3 point, int site)
        {
            Color wall = site switch
            {
                5 => new Color(0.90f, 0.86f, 0.78f),
                6 => new Color(0.88f, 0.94f, 0.92f),
                7 => new Color(0.86f, 0.82f, 0.68f),
                _ => new Color(0.92f, 0.64f, 0.72f)
            };
            Color awning = site switch
            {
                5 => new Color(0.86f, 0.28f, 0.20f),
                6 => new Color(0.14f, 0.62f, 0.44f),
                7 => new Color(0.16f, 0.44f, 0.72f),
                _ => new Color(0.88f, 0.30f, 0.56f)
            };
            string sign = site switch
            {
                5 => "POSTO COSTA NORTE",
                6 => "FARMACIA CENTRAL",
                7 => "LOTERICA CALADO",
                _ => "RESTAURANTE COSTA ROSA"
            };
            art.MarkFootFloor(art.Box("Robbery shop floor", point + new Vector3(0, 0.03f, 0.4f), new Vector3(7.6f, 0.06f, 6.2f),
                new Color(0.76f, 0.73f, 0.68f), true), CostaAcousticScene.Floor.Stone);
            art.Box("Robbery back wall", point + new Vector3(0, 1.85f, 3.2f), new Vector3(7.6f, 3.7f, 0.28f), wall, true);
            art.Box("Robbery left wall", point + new Vector3(-3.66f, 1.85f, 0.4f), new Vector3(0.28f, 3.7f, 5.8f), wall, true);
            art.Box("Robbery right wall", point + new Vector3(3.66f, 1.85f, 0.4f), new Vector3(0.28f, 3.7f, 5.8f), wall, true);
            art.Box("Robbery roof", point + new Vector3(0, 3.75f, 0.4f), new Vector3(8.0f, 0.26f, 6.6f), new Color(0.26f, 0.28f, 0.30f), true);
            art.Box("Robbery awning", point + new Vector3(0, 3.15f, -2.85f), new Vector3(7.8f, 0.34f, 1.1f), awning, true);
            art.Box("Robbery counter", point + new Vector3(-1.8f, 0.52f, 1.35f), new Vector3(2.8f, 1.04f, 0.72f), new Color(0.42f, 0.29f, 0.20f), true);
            art.Sign(sign, point + new Vector3(0, 3.55f, -2.65f), 0.16f, Color.white);
        }

        internal int Nearby(Vector3 position)
        {
            var candidatos = Locais(position, false);
            for (int n = 0; n < candidatos.Total; n++)
            {
                int i = candidatos[n];
                if (i >= LegacySites) break;
                if ((position - Sites[i].Point).sqrMagnitude <= RaioDoBalcao * RaioDoBalcao)
                    return i;
            }
            return -1;
        }

        internal bool Ready(int site, bool[] network = null)
        {
            if (site < 0 || site >= available.Length) return false;
            float? tempoDoQuadro = null;
            return Disponivel(site, network, ref tempoDoQuadro);
        }

        private bool Disponivel(int site, bool[] network, ref float? tempoDoQuadro)
        {
            if (network != null) return site < network.Length && network[site];
            if (EstaInterditada(site)) return false;
            if (availableUtc[site] > 0)
                return System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= availableUtc[site];
            return (tempoDoQuadro ??= Time.time) >= available[site];
        }

        // Restauração gravada (UTC) só é conhecida via CostaJobs: aplica na primeira coleta solo,
        // antes de conceder o saque; expirado/nunca saqueado mantém o comportamento anterior.
        internal void AplicarSaquePersistido(CostaJobs jobs)
        {
            if (jobs?.Account == null || saqueAplicado == jobs.Account)
                return;
            saqueAplicado = jobs.Account;
            System.Array.Clear(available, 0, available.Length);
            System.Array.Clear(availableUtc, 0, availableUtc.Length);
            var salvos = jobs.Account.assaltoRestauraEmUtc;
            if (salvos == null)
                return;
            long agora = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int total = System.Math.Min(salvos.Length, available.Length);
            for (int i = 0; i < total; i++)
            {
                if (salvos[i] <= agora)
                    continue;
                availableUtc[i] = salvos[i];
                available[i] = Time.time + (float)(salvos[i] - agora);
                if (cases[i] != null)
                    cases[i].SetActive(false);
            }
        }

        internal bool Take(int site, CostaJobs account)
        {
            AplicarSaquePersistido(account);
            if (EstaInterditada(site))
            {
                Message("Shop cordoned off by police.", "Loja interditada pela perícia.");
                return false;
            }
            if (!Ready(site))
                return false;
            long restauraEmUtc = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Sites[site].Reposicao;
            if (!account.AddLoot(site, site, restauraEmUtc))
            {
                Message("Not enough space in your backpack.", "Espaço insuficiente na mochila.");
                return false;
            }

            availableUtc[site] = restauraEmUtc;
            available[site] = Time.time + Sites[site].Reposicao;
            cases[site].SetActive(false);
            Message("Loot in your backpack. Find an exchange.", "Saque na mochila. Procure um posto de venda.");
            return true;
        }

        internal void Refresh(bool[] network = null, bool lojasCasual = false, float hora = 0f)
        {
            // Time.time é constante neste quadro. Só leia na primeira caixa
            // local sem prazo UTC; a réplica continua usando apenas o servidor.
            float? tempoDoQuadro = null;
            for (int i = 0; i < cases.Length; i++)
            {
                bool show = (!Sites[i].Casual || lojasCasual && Sites[i].Aberta(hora))
                    && Disponivel(i, network, ref tempoDoQuadro);
                if (cases[i].activeSelf != show)
                    cases[i].SetActive(show);
            }
        }

        private void Message(string en, string pt)
        {
            noticeEn = en;
            noticePt = pt;
            messageUntil = Time.time + 4.8f;
        }

        private readonly CostaMemoriaCidade memoriaCidade = new();
        internal CostaMemoriaCidade MemoriaCidade => memoriaCidade;

        internal void InterditarTemporariamente(int siteIndex, string bairro, string descricaoCarro)
        {
            if ((uint)siteIndex < (uint)Sites.Length)
                memoriaCidade.RegistrarCrime(siteIndex, bairro, descricaoCarro, Time.time, lojaAssaltada: true);
        }

        internal bool EstaInterditada(int siteIndex) =>
            (uint)siteIndex < (uint)Sites.Length && memoriaCidade.LojaEstaInterditada(siteIndex, Time.time);
    }
}
