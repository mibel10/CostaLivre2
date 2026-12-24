using System.Collections.Generic;
using UnityEngine;
using Floor = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        internal static readonly Vector3 Hotel = new(-55, 0, 56);
        internal static readonly Vector3 Jeweler = new(-8, 0, 56);
        internal static readonly Vector3 Museum = new(-99, 0, 98);
        internal static readonly Vector3 Station = new(-54, 0, 99);
        // x=7: leste em 13, antes da pista da Av. 18 (borda interna 13.4); oeste encosta na Joalheria (x=1).
        internal static readonly Vector3 GunShop = new(7, 0, 57);
        internal static readonly Vector3 Electronics = new(-10, 0, 98);
        internal static readonly Vector3[] Vendors = { new(-23, 0, 45), new(-83, 0, 132) };
        internal static readonly Vector3 GunCounter = GunShop + new Vector3(0, 0, 2.4f);
        internal static readonly float[] Avenues = { -123, -79, -30, 18, 67 };
        internal static readonly float[] CrossStreets = { 29, 76, 123 };
        internal static readonly Vector3 ParkGate = new(42, 0, 90);
        internal static readonly Vector3 ParkWheel = new(48, 0, 120);
        internal static readonly Vector3 Gallery = new(-105, 0, 104);
        internal static readonly Vector3 HotelDrop = new(-51, 0, 57);
        internal static readonly Vector3[] Estate = { new(-102, 0, 53), new(-102, 0, 141), new(-54, 0, 141) };
        internal static readonly Vector3 CitySpawn = new(-29, 0, 28);

        internal const float HighwayX = -30;
        internal const float HighwayStart = 168;
        internal const float HighwayEnd = 786;
        internal const float HighwayWidth = 26;
        internal static readonly Rect HighwayArea = new(HighwayX - HighwayWidth / 2, HighwayStart,
            HighwayWidth, HighwayEnd - HighwayStart);

        internal sealed class District
        {
            internal readonly string Name;
            internal readonly float Center;
            internal readonly Rect Area;
            internal readonly Color Accent;

            internal District(string name, float center, Color accent)
            {
                Name = name;
                Center = center;
                Area = new Rect(-104, center - 65, 154, 130);
                Accent = accent;
            }
        }

        internal static readonly District[] Districts =
        {
            new("Calado City", 265, new Color(0.20f, 0.62f, 0.64f)),
            new("Vértice City", 495, new Color(0.26f, 0.58f, 0.78f)),
            new("Costa Rosa", 721, new Color(0.92f, 0.40f, 0.60f))
        };
        private BoxCollider limiteMaritimoDeCalado;
        internal const int RegiaoCalado = 0;
        internal static readonly Vector3 LetreiroDeCalado = new(47.3f, 2.83f, 282.5f);

        internal static bool OnRegionalLand(Vector3 position)
        {
            Vector2 point = new(position.x, position.z);
            if (HighwayArea.Contains(point))
                return true;
            foreach (District district in Districts)
                if (district.Area.Contains(point))
                    return true;
            return false;
        }

        internal static int RegionAt(Vector3 position)
        {
            Vector2 point = new(position.x, position.z);
            for (int i = 0; i < Districts.Length; i++)
                if (Districts[i].Area.Contains(point))
                    return i;
            return position.z >= HighwayStart ? Districts.Length : Districts.Length + 1;
        }

        internal static string RegionName(Vector3 position)
        {
            Vector2 plano = new(position.x, position.z);
            return CostaArquipelago.Ilha.Contains(plano) || CostaArquipelago.Passarela.Contains(plano)
                ? CostaText.L("HERON ISLAND", "ILHA DAS GARÇAS") : RegionName(RegionAt(position));
        }

        internal static string RegionName(int region) => region < Districts.Length ? Districts[region].Name :
            region == Districts.Length ? CostaText.L("COASTAL HIGHWAY", "RODOVIA COSTEIRA") : "SANTA LUZ";

        private static readonly Color Pavement = new(0.84f, 0.79f, 0.70f);
        private static readonly Color Stone = new(0.91f, 0.86f, 0.76f);
        private static readonly Color Glass = new(0.14f, 0.36f, 0.44f);
        private static readonly Color LinenSign = new(0.95f, 0.93f, 0.86f);
        private static readonly Color Brass = new(0.82f, 0.60f, 0.28f);
        private static readonly Color Turquoise = new(0.10f, 0.66f, 0.70f);
        private static readonly Color Terracotta = new(0.82f, 0.44f, 0.33f);
        private static readonly Color NeonPink = new(0.96f, 0.36f, 0.62f);
        private static readonly Color NeonCyan = new(0.18f, 0.84f, 0.86f);
        internal static readonly Color NeonGold = new(0.98f, 0.74f, 0.28f);

        private static readonly Color[] SantaLuzPalette =
        {
            new(0.88f, 0.60f, 0.48f), // Coral colonial
            new(0.91f, 0.79f, 0.49f), // Amarelo sol
            new(0.58f, 0.80f, 0.74f), // Verde-água tropical
            new(0.58f, 0.75f, 0.86f), // Azul Bahia
            new(0.92f, 0.87f, 0.77f), // Creme areia
            new(0.90f, 0.68f, 0.58f)  // Pêssego praiano
        };

        private static readonly Color[] CaladoPalette =
        {
            new(0.86f, 0.56f, 0.38f), // Terracota portuária
            new(0.88f, 0.74f, 0.40f), // Ocre quente
            new(0.42f, 0.68f, 0.66f), // Turquesa cais
            new(0.46f, 0.62f, 0.78f), // Azul marítimo
            new(0.88f, 0.81f, 0.68f)  // Reboco solar
        };

        private static readonly Color[] VerticePalette =
        {
            new(0.89f, 0.91f, 0.90f), // Branco costeiro moderno
            new(0.66f, 0.78f, 0.84f), // Vidro-azul claro
            new(0.85f, 0.80f, 0.71f), // Arenito sofisticado
            new(0.58f, 0.76f, 0.76f)  // Verde-mar executivo
        };

        private static readonly Color[] VicePalette =
        {
            new(0.92f, 0.60f, 0.70f), // Rosa flamingo Art Déco
            new(0.52f, 0.83f, 0.79f), // Menta Costa Rosa
            new(0.94f, 0.71f, 0.54f), // Pêssego pôr-do-sol
            new(0.94f, 0.90f, 0.82f), // Creme Art Déco
            new(0.76f, 0.66f, 0.84f)  // Lavanda tropical
        };

        private static readonly Color[] AwningPalette =
        {
            new(0.84f, 0.34f, 0.28f),
            new(0.14f, 0.58f, 0.62f),
            new(0.88f, 0.64f, 0.22f),
            new(0.20f, 0.56f, 0.38f),
            new(0.84f, 0.34f, 0.54f)
        };

        private static readonly string[] StoreSigns =
        {
            "AÇAÍ & SUCOS", "PADARIA SOL", "BAR DO PORTO", "SURF & MAR",
            "CAFÉ BAHIA", "SORVETERIA", "MODA PRAIA", "MERCADINHO",
            "BRISA LOUNGE", "TROPICAL CLUB", "GALERIA LUZ", "CHURRASCARIA"
        };
        internal readonly CostaVenueLighting VenueLighting = new();
        private readonly HarborBlockout art;
        private readonly Transform root;
        private Transform wheel;
        internal CostaInteriors Interiors { get; }
        private float wheelAngle;
        private float wheelAngleApplied = float.NaN;
        private readonly Transform[] gondolas = new Transform[8];

        internal readonly List<Rect> Footprints = new();
        internal readonly GameObject[] HouseDoors = new GameObject[Estate.Length];
        private readonly Transform[] houseHinges = new Transform[Estate.Length];
        private readonly Collider[] houseDoorColliders = new Collider[Estate.Length];
        private readonly UnityEngine.AI.NavMeshObstacle[] houseDoorObstacles =
            new UnityEngine.AI.NavMeshObstacle[Estate.Length];
        private readonly bool[] houseDoorPassable = new bool[Estate.Length];
        private readonly float[] houseDoorOpening = new float[Estate.Length];
        private static readonly bool[] houseIntrusionAccess = new bool[Estate.Length];

        // Acesso temporário solo é diferente de propriedade. Só a cidade anima a porta real.
        internal static void SetHouseIntrusionAccess(int estate, bool unlocked)
        {
            if (estate >= 0 && estate < houseIntrusionAccess.Length) houseIntrusionAccess[estate] = unlocked;
        }

        internal CostaCity(HarborBlockout art, Transform root)
        {
            this.art = art;
            this.root = root;
            Interiors = new CostaInteriors(art, root);
        }

        internal IEnumerable<float> Build()
        {
            var fatia = new CostaWorldBuildSlice(Application.isMobilePlatform ||
                CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox);

            Ground(-88.5f, -25, 127, 94);
            Ground(0, -43, 50, 42);
            Ground(-37, 95, 230, 146);
            Barrier(new(-152, 1.15f, 52), new(0.5f, 2.3f, 232));
            Edge(-152, HighwayX - HighwayWidth / 2, HighwayStart);
            Edge(HighwayX + HighwayWidth / 2, 78, HighwayStart);
            BordaDaMarina(22f, CostaArquipelago.SulDaMarina);
            BordaDaMarina(CostaArquipelago.NorteDaMarina, 168f);
            // Une o tabuleiro de entrada aos aventais dos dois lados sem fechar a pista.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float borda = HighwayX + lado * HighwayWidth * .5f;
                art.Box("Contenção da cabeceira da rodovia", new(borda + lado * 8f, -1.3f, HighwayStart),
                    new(16.4f, 2.45f, 12f), Musgo, bake: false);
                art.Box("Guia da cabeceira da rodovia", new(borda - lado * .55f, .025f, HighwayStart),
                    new(.9f, .10f, 10f), Pavement, bake: false);
            }
            Barrier(new(-63.5f, 1.15f, -64), new(177, 2.3f, 0.5f));
            Barrier(new(25, 1.15f, -43), new(0.5f, 2.3f, 42));
            foreach (float etapa in MontarPraias(fatia))
                yield return .06f * etapa;

            foreach (float parte in SistemaViario(fatia))
                yield return parte;

            BuildWorkshop();
            SinalizarSantaLuz();

            yield return 0.15f;
            fatia.BeginFrame();

            Venue("GRAND HOTEL ATLÂNTICO", Hotel, 25, 16, 23, new Color(0.94f, 0.89f, 0.79f), new Color(0.86f, 0.44f, 0.38f));
            art.NeonTrim(Hotel + new Vector3(0, 22.7f, -2.05f), new Vector3(24.4f, 0.26f, 0.16f), NeonCyan);
            art.NeonTrim(Hotel + new Vector3(0, 3.98f, -2.28f), new Vector3(11.0f, 0.10f, 0.10f), NeonPink);
            if (fatia.Exhausted) { yield return .18f; fatia.BeginFrame(); }
            Venue("JOALHERIA ÁUREA", Jeweler, 18, 14, 6, new Color(0.91f, 0.81f, 0.62f), new Color(0.18f, 0.56f, 0.54f));
            Venue("MUSEU DE SANTA LUZ", Museum, 27, 17, 7, new Color(0.92f, 0.86f, 0.76f), new Color(0.24f, 0.50f, 0.68f));
            if (fatia.Exhausted) { yield return .23f; fatia.BeginFrame(); }
            Venue("POLÍCIA • SANTA LUZ", Station, 23, 16, 8, new Color(0.86f, 0.90f, 0.92f),
                new Color(0.18f, 0.38f, 0.60f));

            if (fatia.Exhausted) { yield return .28f; fatia.BeginFrame(); }
            Venue("ARMARIA SANTA LUZ", GunShop, 12, 11, 6.8f, new Color(0.88f, 0.72f, 0.48f), new Color(0.74f, 0.34f, 0.28f));
            Venue("SANTA LUZ INFORMÁTICA", Electronics, 19, 16, 10.5f, new Color(0.76f, 0.86f, 0.88f),
                new Color(0.14f, 0.58f, 0.64f));
            art.NeonTrim(Electronics + new Vector3(0, 10.2f, -2.05f), new Vector3(18.2f, 0.20f, 0.14f), NeonCyan);
            Desk(GunShop + new Vector3(0, 0, 4.2f), Glass);
            Desk(Electronics + new Vector3(4.6f, 0, 2.3f), Glass);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 display = Electronics + new Vector3(-5.4f, 0, 5 + i * 2.1f);
                art.Box("Computer display table", display + Vector3.up * 0.48f, new Vector3(1.5f, 0.96f, 0.8f), Stone, true);
                art.BatchDecoration(display + Vector3.up * .992f, new(.108f,.083f,.104f),Marinho);
                art.Box("Monitor", display + Vector3.up * 1.19f, new Vector3(0.53f, 0.36f, 0.07f), Glass);
            }
            Desk(Hotel + new Vector3(4, 0, 2), Brass);
            Desk(Jeweler + new Vector3(-4, 0, 1), Glass);
            Desk(Station + new Vector3(4, 0, 2), Glass);
            for (int i = 0; i < 3; i++)
            {
                Vector3 spot = Museum + new Vector3(-7 + i * 6.6f, 0, 6);
                art.Box("Museum plinth", spot + Vector3.up * 0.50f, new Vector3(1.25f, 1, 1.25f), Stone, true);
                // Três estudos de forma sobre o mesmo pedestal de pedra.
                var (volume, altura, inclinacao, cor) = i switch
                {
                    0 => (new Vector3(.52f, .98f, .54f), 1.475f, 0f, Brass),
                    1 => (new Vector3(.61f, .90f, .52f), 1.406f, 29f, Brisa),
                    _ => (new Vector3(.94f, .62f, .69f), 1.295f, 0f, Stone)
                };
                var escultura = art.Part(root, PrimitiveType.Sphere, "Sculpture",
                    spot + Vector3.up * altura, volume, cor);
                if (inclinacao != 0f) escultura.transform.localRotation = Quaternion.Euler(0f, 0f, inclinacao);
            }

            for (int i = 0; i < 3; i++)
            {
                Vector3 point = Electronics + new Vector3(-6.2f + i * .72f, .25f, 2.95f);
                GameObject crate = art.Box("Loose delivery crate", point, new Vector3(.45f, .50f, .42f),
                    new Color(.34f, .24f, .16f), true, bake: false);
                art.Damage.Mark(crate, CostaWorldDamage.Surface.Wood, 30);
            }

            yield return 0.35f;
            fatia.BeginFrame();

            for (int i = 0; i < Estate.Length; i++)
            {
                if (fatia.Exhausted) { yield return .39f; fatia.BeginFrame(); }
                string address = $"VILA {i + 1:00}";
                Color villaColor = i == 0 ? new Color(0.90f, 0.66f, 0.55f) : i == 1 ? new Color(0.92f, 0.83f, 0.56f) : new Color(0.64f, 0.83f, 0.78f);
                Venue(address, Estate[i], 16, 11, 4.3f, villaColor, Terracotta, Floor.Wood);
                HouseDoors[i] = art.Box("Property entrance", Estate[i] + new Vector3(0, 1.27f, -2.03f),
                    new Vector3(2.65f, 2.54f, 0.22f), Glass, true, bake: false);
                Transform hinge = new GameObject("Property door hinge").transform;
                hinge.SetParent(root, false);
                hinge.position = HouseDoors[i].transform.position + Vector3.left * 1.325f;
                HouseDoors[i].transform.SetParent(hinge, true);
                houseHinges[i] = hinge;
                var obstacle = HouseDoors[i].AddComponent<UnityEngine.AI.NavMeshObstacle>();
                obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
                obstacle.size = Vector3.one;
                obstacle.carving = true;
                houseDoorColliders[i] = HouseDoors[i].GetComponent<Collider>();
                houseDoorObstacles[i] = obstacle;
                Desk(Estate[i] + new Vector3(3.4f, 0, 2.3f), Brass);
                Tree(Estate[i] + new Vector3(-9, 0, 2));
                Tree(Estate[i] + new Vector3(9, 0, 4));
            }

            for (int i = 0; i < Vendors.Length; i++)
            {
                if (fatia.Exhausted) { yield return .43f; fatia.BeginFrame(); }
                Vector3 point = Vendors[i];
                art.Box("Loot exchange counter", point + new Vector3(0, 0.48f, 0.9f),
                    new Vector3(2.12f, 0.96f, 0.75f), Glass, true);
                for(int lado=-1;lado<=1;lado+=2)
                    art.BatchDecoration(point+new Vector3(lado*.978f,1.611f,.936f),new(.11f,1.33f,.11f),Marinho);
                art.Box("Loot exchange awning", point + new Vector3(0, 2.35f, 0.53f),
                    new Vector3(2.75f, 0.22f, 1.48f), Brass);
                art.Sign($"POSTO DE VENDA {i + 1}", point + new Vector3(0, 2.28f, -0.27f), 0.12f, Stone);
            }

            yield return 0.46f;
            fatia.BeginFrame();

            foreach (float etapa in BuildPark(fatia))
                yield return .46f + etapa * .025f;
            foreach (float etapa in DressBoulevard(fatia))
                yield return .485f + etapa * .015f;
            // Parceiro em x=-125 cairia sobre a pista da Av. -123: fica só o bloco de -140.
            Block(new Vector3(-140, 0, 158), 9, 9, PerfilDaAvenida(0));
            for (int i = 2; i < 11; i++)
            {
                float x = -140 + i * 15;
                float height = PerfilDaAvenida(i);
                // i=7 (x=-35) cairia sobre o boulevard (x=-30); i=4/6 já pulavam avenidas.
                if (i == 4 || i == 6 || i == 7)
                    continue;
                if (fatia.Exhausted) { yield return .52f; fatia.BeginFrame(); }
                Block(new Vector3(x, 0, 158), 9, 9, height);
            }
            Venue("HOSPITAL COSTEIRO", CostaInteriorPlan.Hospital.Entry, 23, 17, 10, Stone,
                CostaInteriorPlan.Hospital.Accent);
            Block(new Vector3(32, 0, 151), 21, 12, 24);
            Block(new Vector3(-137, 0, 121), 13, 16, 13);
            Block(new Vector3(-55, 0, 118), 17, 7, 10);
            Venue("CAFÉ DA PRAÇA", CostaInteriorPlan.Cafe, 12, 7, 5.3f, new Color(0.91f, 0.74f, 0.56f), Terracotta);
            CeramicaDoComercio(CostaInteriorPlan.Cafe + Vector3.back*2f, true);
            for (int i = 0; i < 4; i++)
                Tree(new Vector3(-18 + i * 8, 0, 41.8f));
            Block(new Vector3(-140, 0, 65), 14, 19, 12);
            // A casa Coral começa em x=-1,33 e o passeio do boulevard
            // acaba em -22,7. Reservar um beco de cada lado da padaria.
            Block(new Vector3(-12, 0, 139), 18, 18, 17);
            Block(new Vector3(5, 0, -43), 16, 14, 8);
            PlantarJuntoAoMercado();
            var fonteDasMares = new Vector3(CostaJatosDaPraca.FonteX, 0f, CostaJatosDaPraca.FonteZ);
            Fountain(fonteDasMares, Brass);
            var acionadorDaFonte = fonteDasMares + new Vector3(0f, .588f, 3.24f);
            art.Box("Fountain push button casing", acionadorDaFonte, new(.32f, .10f, .16f), Turquoise);
            art.Box("Fountain push button", acionadorDaFonte + Vector3.up * .069f, new(.13f, .044f, .09f), Brass);
            foreach (float etapa in RenovarSantaLuz())
                yield return .53f + .045f * etapa;
            yield return 0.58f;
            fatia.BeginFrame();

            rampasDeSalto = CostaRampas.Montar(art);
            foreach (float etapa in BuildHighway(fatia))
                yield return .58f + etapa * .025f;
            for (int i = 0; i < Districts.Length; i++)
            {
                float districtStart = .61f + .075f * i;
                foreach (float etapa in BuildDistrict(Districts[i], i))
                    yield return districtStart + etapa * .073f;
                yield return districtStart + .074f;
            }

            MontarLoja(CostaEnderecos.Emporio,Musgo);
            if (fatia.Exhausted) { yield return .834f; fatia.BeginFrame(); }
            MontarLoja(CostaEnderecos.Restaurante,Terracotta);
            if (fatia.Exhausted) { yield return .8345f; fatia.BeginFrame(); }
            MontarLoja(CostaEnderecos.Fliperama,NeonPink);
            MontarEncostaDeCalado();
            // Novas áreas são construídas antes do atlas, da combinação de
            // detalhes e do NavMesh. As âncoras legadas permanecem intactas.
            fatia.BeginFrame();
            foreach (float parte in MontarRemakeSantaLuz(fatia))
                yield return Mathf.Lerp(.8345f, .8350f, parte);
            foreach (float parte in MontarRemakeCalado(fatia))
                yield return Mathf.Lerp(.8350f, .8355f, parte);
            foreach (float parte in MontarRemakeVertice(fatia))
                yield return Mathf.Lerp(.8355f, .8360f, parte);
            foreach (float parte in MontarRemakeVice(fatia))
                yield return Mathf.Lerp(.8360f, .8365f, parte);
            foreach (float parte in MontarRemakeLigacoes(fatia))
                yield return Mathf.Lerp(.8365f, .8370f, parte);
            MontarBoliche22();
            IdentidadeDaCalcada();
            foreach (float detalhe in CenografiaDaOrla())
                yield return Mathf.Lerp(.837f,.845f,detalhe);
            foreach (float detalhe in DecorarSantaLuz())
                yield return Mathf.Lerp(.845f,.859f,detalhe);
            foreach (float part in Interiors.BuildStructure())
                yield return Mathf.Lerp(.86f,.93f,part);
            foreach (float part in art.FinishDecoration())
                yield return Mathf.Lerp(.93f, .99f, part);
            yield return 1f;
        }

        private void MontarEncostaDeCalado()
        {
            // Faixa de praça ao sul dos prédios de Calado, fora das rotas
            // de veículos e dos endereços de missões. Duas entradas ao nível do chão.
            const float z = 212f;
            Color pedra = new(.53f, .49f, .41f);
            Trecho(-98f, -87f, -.02f, 1.20f);
            Trecho(-87f, -73f, 1.20f, 1.20f);
            Trecho(-73f, -62f, 1.20f, -.02f);

            for (int i = 0; i < 7; i++)
            {
                float x = -86.5f + 2f * i;
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    var pos = new Vector3(x, 1.37f, z + lado * 2.65f);
                    art.BatchDecoration(pos, new(.24f,.32f,.26f), pedra, fine: true);
                    art.BatchDecoration(pos + Vector3.up * .22f, new(1.98f,.11f,.13f), CaladoPalette[2]);
                }
            }
            art.BatchDecoration(new(-80f, 2.15f, z + 2.65f),new(4.04f,.48f,.107f),Marinho);
            for(int lado=-1; lado<=1; lado+=2)
                art.BatchDecoration(new(-80f+lado*1.54f,1.76f,z+2.65f),new(.089f,1.14f,.102f),Marinho);
            art.Sign("MIRANTE DO CAIS", new(-80f, 2.15f, z + 2.57f), .19f, LinenSign);

            void Trecho(float inicio, float fim, float alturaInicio, float alturaFim)
            {
                float dx = fim - inicio, dy = alturaFim - alturaInicio;
                float angulo = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                Quaternion giro = Quaternion.Euler(0, 0, angulo);
                var topo = new Vector3((inicio + fim) * .5f, (alturaInicio + alturaFim) * .5f, z);
                var tamanho = new Vector3(Mathf.Sqrt(dx * dx + dy * dy) + .045f, .30f, 5.6f);
                Vector3 centro = topo - giro * Vector3.up * (tamanho.y * .5f);
                var piso = art.Box("Caminho em declive do mirante", centro, tamanho, pedra, true,
                    "ExposedPaving", new(dx * .50f, 3f), bake: false);
                piso.transform.rotation = giro;
                art.AddNavigationBox(centro, giro, tamanho);
                art.MarkFootFloor(piso, Floor.Stone);
                if (Mathf.Abs(dy) < .01f)
                    art.Box("Base de contenção do mirante", topo - Vector3.up * .73f,
                        new(dx - .12f, .88f, 5.54f), pedra, true, bake: false);
            }
        }

        private static Color PavimentoLocal(float x, float z)
        {
            if (x >= 18f && z >= 27f) return new(.904f, .799f, .532f); // Orla: areia dourada
            if (z < 34f) return new(.446f, .580f, .700f); // Acesso sul: concreto azul frio
            return x < -52f ? new(.795f, .565f, .441f) : new(.686f, .777f, .690f); // Terracota oeste / pedra verde centro
        }

        private void IdentidadeDaCalcada()
        {
            Travessias();

            // Accents use the existing fine-detail batch/streaming budget:
            // no colliders, extra textures or per-frame updates.
            Color ondulacao = new(.22f,.29f,.31f), junta = new(.39f,.36f,.31f);
            for (int i = 0; i < 18; i++)
            {
                int quadra = i / 6, trecho = i % 6;
                float z = 52.5f + quadra * 47f + (trecho - 2.5f) * 5.1f;
                for (int placa = 0; placa < 5; placa++)
                {
                    float dz = (placa - 2) * .30f;
                    float onda = Mathf.Sin((i % 2) * Mathf.PI + placa * .88f) * .34f;
                    art.BatchDecoration(new(23.8f + onda, .102f, z + dz), new(.32f,.006f,.29f), ondulacao, fine: true);
                }
                float x = -106f + (i % 6) * 3.5f + (i / 6) * .22f;
                art.BatchDecoration(new(x, .1015f, 70.4f + .18f * (i / 6)),
                    new(.31f,.004f,.12f), junta, fine: true);
            }
            for (int i = 0; i < 5; i++)
                art.BatchDecoration(new(-58f - i * 1.34f, .029f, 71.16f), new(.63f,.010f,.12f),
                    new(.79f,.63f,.28f));
        }

        private void Edge(float xMin, float xMax, float z)
        {
            Barrier(new Vector3((xMin + xMax) / 2, 1.15f, z), new Vector3(xMax - xMin, 2.3f, 0.5f));
        }

        private CostaRampas rampasDeSalto;
        internal void MostrarRampasDeSalto(bool mostrar) => rampasDeSalto?.Mostrar(mostrar);

        private IEnumerable<float> BuildHighway(CostaWorldBuildSlice fatia)
        {
            // District ground spans the full width where the highway crosses town.
            float start = HighwayStart;
            foreach (District district in Districts)
            {
                float end = district.Area.yMin;
                float middle = (start + end) / 2;
                Ground(HighwayX, middle, HighwayWidth, end - start);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = HighwayX + side * (HighwayWidth / 2 - 0.17f);
                    Barrier(new Vector3(x, 1.10f, middle), new Vector3(0.35f, 2.2f, end - start));
                    art.Box("Base contínua da rodovia", new Vector3(x + side * 8f, -1.37f, middle),
                        new Vector3(16.5f, 2.6f, end - start), Musgo, bake: false);
                    art.Box("Guia da rodovia", new Vector3(x - side * .58f, .015f, middle),
                        new Vector3(.8f, .11f, end - start), Pavement, bake: false);
                }
                start = district.Area.yMax;
            }

            foreach (float etapa in MontarPistas(fatia))
                yield return etapa * .4f;
            foreach (int side in new[] { -1, 1 })
                for (float z = HighwayStart + 8; z < HighwayEnd; z += 28)
                {
                    if (fatia.Exhausted)
                    {
                        yield return .4f + (side + 1) * .15f
                            + (z - HighwayStart) / (HighwayEnd - HighwayStart) * .3f;
                        fatia.BeginFrame();
                    }
                    if (PasseioLivre(z) && !CruzaAvenida(z, 8f))
                        Lamp(new Vector3(HighwayX + side * 12f, 0, z), Vector3.left * side);
                    if (z < HighwayEnd - 14f && PasseioLivre(z+14f) && !CruzaAvenida(z + 14f, 9f))
                        Palm(new Vector3(HighwayX + side * 12f, 0, z + 14f));
                }
            PortalDaRodovia("RODOVIA COSTEIRA", HighwayStart + 5, Brass);

            static bool CruzaAvenida(float z, float margem)
            {
                foreach (District distrito in Districts)
                    if (Mathf.Abs(z - distrito.Center) < margem)
                        return true;
                return false;
            }
        }

        private IEnumerable<float> BuildDistrict(District district, int index)
        {
            Rect area = district.Area;
            float z = district.Center;
            Ground(area.center.x, z, area.width, area.height);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side < 0 ? area.xMin : area.xMax;
                var limite = Barrier(new Vector3(x, 1.15f, z), new Vector3(0.45f, 2.3f, area.height));
                if (index == RegiaoCalado && side > 0)
                    limiteMaritimoDeCalado = limite;
            }
            Edge(area.xMin, HighwayArea.xMin, area.yMin);
            Edge(HighwayArea.xMax, area.xMax, area.yMin);
            if (index == Districts.Length - 1)
                Edge(area.xMin, area.xMax, area.yMax);
            else
            {
                Edge(area.xMin, HighwayArea.xMin, area.yMax);
                Edge(HighwayArea.xMax, area.xMax, area.yMax);
            }
            PortalDaRodovia(district.Name.ToUpperInvariant(),area.yMin + 6,district.Accent);
            PortalDaRodovia(district.Name.ToUpperInvariant(),area.yMax - 6,district.Accent,volta:true);

            // Local principal de cada distrito (mesmos retângulos do case abaixo): árvore/poste não entram nele.
            Rect localPrincipal = index switch
            {
                0 => new Rect(-69f - 23f * .5f, z + 7f, 23f, 16f),
                1 => new Rect(CostaInteriorPlan.Office.Left, CostaInteriorPlan.Office.Front,
                    CostaInteriorPlan.Office.Width, CostaInteriorPlan.Office.Depth),
                _ => new Rect(-72f - 24f * .5f, z + 7f, 24f, 17f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                float curbZ = z + side * 7.4f;
                Sidewalk(area.xMin + 2f, HighwayArea.xMin - 0.65f, curbZ, district.Accent);
                Sidewalk(HighwayArea.xMax + 0.65f, area.xMax - 2f, curbZ, district.Accent);
                for (float x = area.xMin + 12f; x < area.xMax - 8f; x += 27f)
                    if (Mathf.Abs(x - HighwayX) > 16f && !PontoNoRetangulo(x, curbZ, localPrincipal))
                        Lamp(new Vector3(x, 0, curbZ), Vector3.back * side);
            }

            for (float x = area.xMin + 4; x < area.xMax - 3; x += 7)
            {
                if (Mathf.Abs(x - HighwayX) < 10)
                    continue;
                Mark(new Vector3(x, 0.02f, z), new Vector3(3.5f, 0.03f, 0.13f));
            }

            yield return .20f;
            for (int row = -1; row <= 1; row += 2)
                for (int block = 0; block < 6; block++)
                {
                    float x = block < 3 ? -91 + block * 16 : -4 + (block - 3) * 16;
                    float depth = 15 + (block % 3) * 2;
                    float height = index == 1 ? 11 + (block % 4) * 6 : 6 + (block % 3) * 3 + index;
                    if (row == -1 && block == 0)
                        MontarPosto(index,height);
                    else if (row == -1 && index == 2 && block == 4)
                        Venue("APARTAMENTOS MIRANTE", CostaInteriorPlan.Apartment.Entry, 11, 17, 10,
                            Stone, CostaInteriorPlan.Apartment.Accent);
                    else if (row == -1 && index == 0 && block == 5)
                        Venue("GARAGEM DO CAIS", CostaInteriorPlan.Garage.Entry, 11, 19, 7,
                            Stone, CostaInteriorPlan.Garage.Accent);
                    else if (row == 1 && ((index == 0 && block == 3) || (index == 2 && block == 4)))
                        MontarAgencia(index == 0 ? 0 : 1);
                    else if ((row < 0 || block >= 2) && !(index == 1 && row < 0 && block >= 3))
                        // As três fachadas genéricas do sul de Vértice dão lugar às
                        // torres do novo eixo, dentro das pegadas originais.
                        Block(new Vector3(x, 0, z + row * 37), 11, depth, height, index);
                    Vector3 arvore = new(x + 5, 0, z + row * 13);
                    // Raízes não atravessam restaurante, oficina, boate ou máquinas.
                    if (row < 0 && block == 1 && index != 1)
                        arvore.x = -78f;
                    if (row > 0 && block == 4 && index != 0)
                        arvore.x = 22.5f;
                    bool naBanca = false;
                    if (index == 0)
                        for (int banca = 0; banca < 3 && !naBanca; banca++)
                            naBanca = PontoNoRetangulo(arvore.x, arvore.z,
                                new Rect(9 + banca * 9 - 1.9f, z - 14f, 3.8f, 2f));
                    if (!naBanca && !PontoNoRetangulo(arvore.x, arvore.z, localPrincipal))
                        Tree(arvore);
                    if ((block & 1) == 1)
                        yield return .26f + ((row < 0 ? 0 : 6) + block) * .053f;
                }
            BuildLinkedBlocks(new Vector3(-91, 0, z + 37), 16, 11, 15, 17,
                index == 1 ? 11 : 6 + index, index == 1 ? 17 : 9 + index, index, 1);

            yield return .88f;
            MontarRecanto(index);
            yield return .92f;
            switch (index)
            {
                case 0:
                    MontarOrlaDeCalado();
                    PlacaDeCalado("PRAÇA DO CAIS", new Vector3(-50f, 2.37f, z + 11.5f), 2.3f, 0f);
                    art.BatchDecoration(new Vector3(-50f, 1.02f, z + 11.56f), new(.12f, 2.05f, .12f), AzulCalado);
                    Venue("MERCADO DO CAIS", new Vector3(-69, 0, z + 9), 23, 16, 8,
                        new Color(0.90f, 0.77f, 0.50f), district.Accent, luzDoLobby: false);
                    var mercado = new Bounds(new Vector3(-69f, 1.65f, z + 15f), new Vector3(22f, 3.3f, 15.4f));
                    VenueLighting.Add(root, mercado, new Color(1f, .79f, .54f), new Color(.48f, .77f, 1f), 4.2f, 6, 22);
                    for (int fixture = -1; fixture <= 1; fixture++)
                    {
                        Vector3 pos = mercado.center + new Vector3(fixture * 5f, 1.54f, 0f);
                        art.NeonTrim(pos, new Vector3(3.2f, .05f, .19f), new Color(1f, .84f, .62f));
                        art.Wear(0, new Vector3(pos.x, .045f, pos.z), new Vector2(4.3f, 2.2f), Quaternion.Euler(90f, 0f, 0f));
                    }
                    art.Mural(1, new Vector3(-69f, 2.3f, z + 16.95f), new Vector2(5.4f, 2.5f), 180f);
                    MontarMercadoAutoral(new Vector3(-69f, 0f, z + 15f));
                    CeramicaDoComercio(new Vector3(-69f,0f,z+7f), false);
                    for (int i = 0; i < 3; i++)
                    {
                        Color stallTint = AwningPalette[i % AwningPalette.Length];
                        art.Box("Market stall", new Vector3(9 + i * 9, 0.55f, z - 13), new Vector3(3.8f, 1.1f, 2),
                            stallTint, true);
                        art.MarcarAbrigo(new Vector3(9 + i * 9, 2.35f, z - 13), 4.1f, 2.3f);
                        if (!art.MontarNaRua("CidadeFeira", "ToldoFeira", new Vector3(9 + i * 9, 0, z - 13), stallTint))
                        {
                            art.BatchDecoration(new Vector3(9 + i * 9, 2.35f, z - 13), new Vector3(4.1f, 0.14f, 2.3f),
                                i % 2 == 0 ? LinenSign : stallTint);
                        }
                    }
                    break;
                case 1:
                    Venue("CENTRO TECNOLÓGICO", CostaInteriorPlan.Office.Entry, 28, 17, 17, new Color(0.84f, 0.90f, 0.92f), district.Accent);
                    art.NeonTrim(CostaInteriorPlan.Office.Entry + new Vector3(0, 16.6f, -2.06f), new Vector3(27.2f, 0.24f, 0.14f), NeonCyan);
                    Plaza(CentroDaPracaRegional(index), district.Accent);
                    break;
                default:
                    Venue("CASSINO DO MIRANTE", new Vector3(-72, 0, z + 9), 24, 17, 10,
                        new Color(0.93f, 0.67f, 0.74f), NeonPink, luzDoLobby: false);
                    var clube = new Bounds(new Vector3(-72f, 1.65f, z + 15.5f), new Vector3(23.5f, 3.3f, 16.5f));
                    VenueLighting.Add(root, clube, new Color(.92f, .53f, .82f), new Color(.40f, .67f, 1f), 3.55f, 17, 2);
                    art.NeonTrim(new Vector3(-72f, 9.75f, z + 6.94f), new Vector3(23.4f, 0.24f, 0.14f), NeonPink);
                    art.NeonTrim(new Vector3(-72f, 4.18f, z + 6.72f), new Vector3(10.6f, 0.12f, 0.10f), NeonCyan);
                    art.Mural(2, new Vector3(-72f, 2.5f, z + 24.06f), new Vector2(5.8f, 2.6f), 180f);
                    Plaza(CentroDaPracaRegional(index), NeonCyan);
                    break;
            }
            if (index == 1 || index == 2)
                foreach (float parte in MontarParqueRegional(index))
                    yield return .85f + .14f * parte;
        }

        private void MontarOrlaDeCalado()
        {
            Color madeira = new(.42f, .29f, .20f);
            const float deckX = CostaLugares.MiranteDaMare.DeckX, deckZ = CostaLugares.MiranteDaMare.DeckZ;
            const float caisX = CostaLugares.MiranteDaMare.CaisX, caisZ = CostaLugares.MiranteDaMare.CaisZ;
            art.MarkFootFloor(art.Box("Passeio da Orla de Calado",
                new(CostaLugares.MiranteDaMare.PasseioX, CostaLugares.MiranteDaMare.PasseioY*.5f, CostaLugares.MiranteDaMare.PasseioZ),
                new(CostaLugares.MiranteDaMare.PasseioL, CostaLugares.MiranteDaMare.PasseioY, CostaLugares.MiranteDaMare.PasseioP),
                LinenSign, true, "ExposedPaving", new Vector2(2f, 10f)), Floor.Stone);
            art.Box("Moldura do letreiro de Calado", LetreiroDeCalado + Vector3.right * .14f,
                new(.22f, 1.24f, 7.6f), Districts[RegiaoCalado].Accent, solid: true);
            for (int lado = -1; lado <= 1; lado += 2)
                art.Box("Suporte do letreiro de Calado", new(47.44f, 1.15f, 282.5f + lado * 3.4f),
                    new(.24f, 2.3f, .24f), madeira, solid: true);
            PlacaDaOrlaDeCalado();
            // Plantações baixas no lado de terra, fora do passeio e do acesso ao cais.
            for (int i = 0; i < 13; i++)
                art.Restinga(new Vector3(42.3f - (i % 3) * .24f, .02f, 271.5f + 1.67f * i), i);
            Palm(new Vector3(41.3f, 0f, 272.6f), litoral: true);
            Palm(new Vector3(41.1f, 0f, 291.6f), litoral: true);

            // Silhuetas do mirante ficam do lado do mar, longe da rota de pedestres.
            Color verde = new(.18f,.44f,.43f);
            art.Box("Mirante da Orla · deck", new(deckX,.105f,deckZ),
                new(CostaLugares.MiranteDaMare.DeckL,CostaLugares.MiranteDaMare.DeckY,CostaLugares.MiranteDaMare.DeckP), LinenSign, true);
            for (int k = 0; k < 4; k++)
            {
                float z = 275.75f + k * 1.63f;
                art.Box("Poste do guarda-corpo do mirante",new Vector3(59.37f,.69f,z),
                    new(.107f,1.13f,.109f), verde, solid: true);
            }
            art.Box("Corrimão do mirante",new Vector3(59.37f,1.19f,278.2f),
                new(.14f,.085f,5.12f), madeira, solid: true);
            ApoiosDoDeck(madeira);
            var placa = CostaLugares.MiranteDaMare.Letreiro;
            PlacaDeCalado("MIRANTE DA MARÉ", new Vector3(placa.X, placa.Y, placa.Z), 3.4f, 0f);

            art.MarkFootFloor(art.Box("Tablado do antigo cais de Calado", new(caisX, .13f, caisZ),
                new(CostaLugares.MiranteDaMare.CaisL, .35f, CostaLugares.MiranteDaMare.CaisP),
                Color.Lerp(Color.white, madeira, .36f), true, surface: "CaisMadeira", tiling: new(8f,2f)), Floor.Wood);
            for (int i = 0; i < 3; i++)
            {
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    var estaca = CostaLugares.MiranteDaMare.Estaca(i, lado);
                    art.Box("Estaca do antigo cais de Calado", new(estaca.X, estaca.Y, estaca.Z),
                        new(.25f, 1.85f, .25f), madeira, solid: true);
                    // Tampa e abraçadeiras ficam fora da altura lida pela atividade do mirante.
                    art.BatchDecoration(new(estaca.X,1.20f,estaca.Z),new(.306f,.08f,.306f),Marinho);
                    art.BatchDecoration(new(estaca.X,.53f,estaca.Z),new(.29f,.095f,.29f),Brass);
                    art.BatchDecoration(new(estaca.X,.68f,estaca.Z),new(.28f,.067f,.28f),Marinho);
                }
            }
        }

        private readonly GameObject[] nucleosEntregues = new GameObject[CostaBancoCampanha.Capitulos];
        private int exposicoesAbertas;

        internal void AtualizarExposicoesDoBanco(int recibos)
        {
            if (recibos == exposicoesAbertas)
                return;
            exposicoesAbertas = recibos;
            for (int i = 0; i < nucleosEntregues.Length; i++)
                if (nucleosEntregues[i] != null)
                    nucleosEntregues[i].SetActive((recibos & (1 << i)) != 0);
        }

        private void MontarAgencia(int capitulo)
        {
            var plano = CostaInteriorPlan.Bancos[capitulo];
            string nome = capitulo == 0 ? "BANCO DAS MARÉS" : "BANCO DO MIRANTE";
            Venue(nome, plano.Entry, plano.Width, plano.Depth, plano.Height, Stone, plano.Accent);
            Vector3 recepcao = plano.EntregaBanco;
            art.Box("Base da exposição das marés", recepcao + Vector3.up * .35f + Vector3.forward * .66f,
                new(1.33f, .7f, .62f), plano.Accent, true);
            art.Sign("EXPOSIÇÃO DAS MARÉS", recepcao + new Vector3(0, .59f, .33f), .068f, LinenSign);
            nucleosEntregues[capitulo] = art.Part(root, PrimitiveType.Sphere, "Núcleo entregue",
                recepcao + new Vector3(0, 1.04f, .66f), new(.61f, .66f, .61f), Color.Lerp(plano.Accent, LinenSign, .38f));
            nucleosEntregues[capitulo].SetActive((exposicoesAbertas & (1 << capitulo)) != 0);
        }

        private void Sidewalk(float left, float right, float z, Color accent)
        {
            float x = (left + right) * 0.5f;
            float width = right - left;
            Vector3 center = new(x, .04f, z), size = new(width, .08f, 2.6f);
            GameObject walk = art.Box("District sidewalk", center, size, new Color(0.76f, 0.74f, 0.69f), false, "ExposedPaving",
                new Vector2(width / 2.4f, 1.4f));
            art.MarkFootFloor(walk, Floor.Stone);
            for (int side = -1; side <= 1; side += 2)
                art.BatchDecoration(new Vector3(x, 0.084f, z + side * 1.12f),
                    new Vector3(width, 0.02f, 0.09f), accent);
        }

        internal static Vector3 CentroDaPracaRegional(int regiao) => new(12f, 0f, Districts[regiao].Center - 15f);

        internal static Vector3 BancoDaPracaRegional(Vector3 centro, int lado) =>
            centro + new Vector3(lado * 7f, 0f, 0f);

        private void Plaza(Vector3 point, Color accent)
        {
            art.MarkFootFloor(art.Box("Plaza paving", point + Vector3.up * .04f, new(26, .08f, 15),
                new Color(0.78f, 0.76f, 0.71f), false, "ExposedPaving", new Vector2(10f, 6f)), Floor.Stone);
            Fountain(point, accent);
            for (int side = -1; side <= 1; side += 2)
            {
                art.BancoDaPraca(BancoDaPracaRegional(point, side), accent);
                // Embute a base e deixa o topo do friso visível sobre a paginação da praça.
                art.BatchDecoration(point + new Vector3(0, .079f, side * 5.8f),
                    new Vector3(22f, .014f, .36f), accent);
            }
        }

        internal void UpdateHouseDoors(CostaJobs jobs, bool online, bool snap = false)
        {
            if (online || snap) System.Array.Clear(houseIntrusionAccess, 0, houseIntrusionAccess.Length);
            for (int i = 0; i < houseHinges.Length; i++)
            {
                bool open = !online && (jobs.Owned(i) || houseIntrusionAccess[i]);
                float target = open ? 1 : 0;
                float current = houseDoorOpening[i];
                float next = snap ? target : Mathf.MoveTowards(current, target, Time.deltaTime * 1.85f);
                if (!snap && next == current)
                    continue;

                houseDoorOpening[i] = next;
                houseHinges[i].localRotation = Quaternion.Euler(0, -98f * Mathf.SmoothStep(0, 1, next), 0);
                // Colisor/obstáculo seguem o avanço da folha (libera >0,7; bloqueia <0,3), não o alvo:
                // abrir não deixa passar com a folha ainda fechada, fechar não bloqueia com ela aberta.
                bool passable = next > .7f ? true : next < .3f ? false : houseDoorPassable[i];
                if (passable == houseDoorPassable[i])
                    continue;
                houseDoorPassable[i] = passable;
                if (houseDoorColliders[i] != null) houseDoorColliders[i].enabled = !passable;
                if (houseDoorObstacles[i] != null) houseDoorObstacles[i].enabled = !passable;
            }
        }

        internal void Animate(Vector3 observer, float drawDistance, bool title = false, Vector3? segundo = null)
        {
            art.AtualizarVentoDaCidade(observer, title, segundo);
            if (wheel == null)
                return;
            float delta = title ? Time.unscaledDeltaTime : Time.deltaTime;
            wheelAngle = Mathf.Repeat(wheelAngle + delta * CostaVoltaNaRoda.GrausPorSegundo, 360f);
            // Reflections can still see the wheel from a nearby capture outside the camera frustum.
            float visibleRange = Mathf.Max(200f, drawDistance + 16f);
            Vector3 centro = wheel.position;
            if ((observer - centro).sqrMagnitude > visibleRange * visibleRange &&
                (!segundo.HasValue || (segundo.Value - centro).sqrMagnitude > visibleRange * visibleRange))
                return;
            AplicarAnguloDaRoda();
        }

        private void AplicarAnguloDaRoda()
        {
            if (wheelAngle == wheelAngleApplied) return;
            wheelAngleApplied = wheelAngle;
            wheel.localRotation = Quaternion.AngleAxis(wheelAngle, Vector3.forward);
            foreach (Transform gondola in gondolas)
                if (gondola != null) gondola.rotation = Quaternion.identity;
        }

        internal bool AcharCabineParaPasseio(out int indice)
        {
            indice = -1;
            if (wheel == null) return false;
            AplicarAnguloDaRoda();
            float altura = float.PositiveInfinity;
            for (int i = 0; i < gondolas.Length; i++)
            {
                var g = gondolas[i];
                if (g == null || g.position.y >= altura) continue;
                altura = g.position.y;
                indice = i;
            }
            return indice >= 0;
        }

        internal bool AvancarGondolaDoPasseio(int indice, float delta, out Vector3 pos)
        {
            pos = default;
            if (wheel == null || (uint)indice >= (uint)gondolas.Length || gondolas[indice] == null)
                return false;
            if (delta > 0f)
            {
                wheelAngle = Mathf.Repeat(wheelAngle + delta * CostaVoltaNaRoda.GrausPorSegundo, 360f);
                AplicarAnguloDaRoda();
            }
            pos = gondolas[indice].position;
            return true;
        }

        private void SinalizarSantaLuz()
        {
            for (int i = 0; i < CrossStreets.Length; i++)
            {
                string name = i == 0 ? "RUA DO MERCADO" : i == 1 ? "AV. ATLÂNTICO" : "RUA DO MIRANTE";
                var point = new Vector3(-35.5f, 2.18f, CrossStreets[i] - 5.6f);
                Color enamel = new(.09f, .26f, .32f);
                art.BatchDecoration(point + Vector3.down * 1.09f, new(.09f, 2.18f, .09f), Glass);
                art.BatchDecoration(point, new(2.28f, .34f, .076f), enamel);
                art.Sign(name, point + Vector3.back * .046f, .092f, LinenSign);
                art.Sign(name, point + Vector3.forward * .046f, .092f, LinenSign, 180);
            }
            MontarPlacaDeServico(CostaSideJobs.TaxiStand + new Vector3(1.4f, 0f, 2.3f),
                "TÁXI", new Color(.50f,.32f,.11f));
            MontarPlacaDeServico(CostaSideJobs.DeliveryHub + new Vector3(.8f,0f,-2.1f),
                "ENTREGAS", new Color(.09f,.33f,.26f));
            MontarPlacaDeServico(CostaSideJobs.PrivateStand + new Vector3(1.4f,0f,0f),
                "MOTORISTA PARTICULAR", new Color(.15f,.25f,.42f));
        }

        private void MontarPlacaDeServico(Vector3 posicao, string nome, Color esmalte)
        {
            var placa = posicao + Vector3.up * 2.13f;
            art.BatchDecoration(placa + Vector3.down * 1.06f, new(.07f,2.12f,.07f), Marinho);
            art.BatchDecoration(placa, new(2.65f,.35f,.084f), esmalte);
            float tamanho = nome.Length > 11 ? .077f : .108f;
            art.Sign(nome, placa + Vector3.back * .046f, tamanho, LinenSign);
            art.Sign(nome, placa + Vector3.forward * .046f, tamanho, LinenSign, 180);
        }

        private IEnumerable<float> DressBoulevard(CostaWorldBuildSlice fatia)
        {
            foreach (float cross in CrossStreets)
            {
                art.Wear(2, new Vector3(-31.9f, .006f, cross - 2.5f),
                    new Vector2(.94f, 3.7f), Quaternion.Euler(90f, 0f, 12f));
                art.Wear(2, new Vector3(-28.3f, .006f, cross + 1.5f),
                    new Vector2(.85f, 3.4f), Quaternion.Euler(90f, 0f, 194f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int block = 0; block < 3; block++)
                {
                    if (fatia.Exhausted)
                    {
                        yield return (side < 0 ? block : 3 + block) / 6f;
                        fatia.BeginFrame();
                    }
                    float z = 52.5f + block * 47;
                    float x = -30 + side * 6;
                    for (int planter = -1; planter <= 1; planter += 2)
                    {
                        // O antigo canteiro nordeste (-23.69,156.5) nascia
                        // dentro da fileira residencial de z=158.
                        float recuo = side>0 && block==2 && planter>0 ? 5.1f : 0f;
                        Vector3 location = new(x + side * 0.31f, 0, z + planter*10 - recuo);
                        art.Box("Boulevard planter", location + Vector3.up * 0.17f, new Vector3(1.2f, 0.34f, 1.2f), Pavement);
                        GameObject soil = art.Box("Planter soil", location + Vector3.up * 0.345f,
                            new Vector3(1.03f, 0.025f, 1.03f), new Color(.20f, .19f, .15f), true, bake: false);
                        art.Damage.Mark(soil, CostaWorldDamage.Surface.Earth, 0);
                        Tree(location + Vector3.up * 0.345f);
                    }
                }
            }
        }

        private void Ground(float x, float z, float width, float depth)
        {
            art.Box("City ground", new Vector3(x, -0.25f, z), new Vector3(width, 0.50f, depth),
                new Color(0.24f, 0.25f, 0.27f), true, "Asphalt", new Vector2(width / 2.3f, depth / 2.3f));
        }

        private void BordaDaMarina(float inicio, float fim) =>
            Barrier(new Vector3(78f, 1.15f, (inicio + fim) * .5f), new Vector3(.5f, 2.3f, fim - inicio));

        private void BuildWorkshop()
        {
            Vector3 c = CostaBuildTuning.CityWorkshop;
            Color wall = new(0.76f, 0.74f, 0.69f);
            Color trim = new(0.18f, 0.44f, 0.36f);
            Color darkMetal = new(0.20f, 0.22f, 0.25f);
            // Concrete workshop pad & yellow bay stripes
            // O Grand Hotel ocupa x<=-42.5 a partir de z=54: o trecho norte da oficina (z>=54)
            // só vai até essa face, sem entrar no saguão/fachada do hotel.
            Color concretoPatio = new(0.62f, 0.61f, 0.58f);
            art.MarkFootFloor(art.Box("Workshop pad", c + new Vector3(-2.5f, 0.03f, -0.8f), new Vector3(11.5f, 0.06f, 7.6f),
                concretoPatio, false, "Concrete", new Vector2(5f, 4f)), Floor.Stone);
            art.MarkFootFloor(art.Box("Workshop pad", c + new Vector3(0.375f, 0.03f, 3.8f), new Vector3(5.75f, 0.06f, 1.6f),
                concretoPatio, false, "Concrete", new Vector2(5f, 4f)), Floor.Stone);
            for (int s = -1; s <= 1; s += 2)
                art.BatchDecoration(c + new Vector3(-2.5f, 0.065f, s * 2.4f), new Vector3(8.5f, 0.012f, 0.18f), NeonGold);
            // Back & side walls (open East entrance towards boulevard)
            art.Box("Workshop back wall", c + new Vector3(-8.0f, 2.3f, -0.8f), new Vector3(0.45f, 4.6f, 7.6f), wall, true, "Concrete");
            for (int s = -1; s <= 1; s += 2)
                if (s < 0)
                    ParedeComJanelaAutoral(c + new Vector3(-2.5f, 0f, s * 4.4f), 11.2f, 4.6f, .42f, 4.10f, 1.16f, 2.92f, wall, trim);
                else
                    art.Box("Workshop side wall", c + new Vector3(0.3f, 2.3f, s * 4.4f), new Vector3(5.6f, 4.6f, 0.42f), wall, true, "Concrete");
            // Roof & front header fascia
            art.Box("Workshop roof", c + new Vector3(-2.5f, 4.75f, -0.9f), new Vector3(11.6f, 0.34f, 7.8f), darkMetal, true, "Steel");
            art.Box("Workshop roof", c + new Vector3(0.4f, 4.75f, 3.9f), new Vector3(5.8f, 0.34f, 1.8f), darkMetal, true, "Steel");
            art.Box("Workshop fascia", c + new Vector3(3.1f, 4.25f, 0f), new Vector3(0.45f, 1.15f, 9.4f), trim, true);
            art.NeonTrim(c + new Vector3(3.38f, 4.80f, 0f), new Vector3(0.12f, 0.14f, 9.2f), new Color(0.32f, 0.92f, 0.56f));
            art.Sign("OFICINA COSTEIRA", c + new Vector3(3.45f, 4.25f, 0f), 0.24f, new Color(0.92f, 0.98f, 0.90f), -90f);
            // Chevron de latão embutido dos dois lados da entrada da oficina.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 ponta = c + new Vector3(3.34f, 4.25f, lado * 3.22f);
                for (int altura = -1; altura <= 1; altura += 2)
                    art.TravessaLitoral(c + new Vector3(3.34f, 4.25f + altura * .23f, lado * 3.81f),
                        ponta, .144f, .036f, Brass);
            }
            // 2-post hydraulic lift pillars
            for (int s = -1; s <= 1; s += 2)
                art.Box("Lift post", c + new Vector3(-2.8f, 1.55f, s * 1.9f), new Vector3(0.32f, 3.1f, 0.32f),
                    new Color(0.86f, 0.52f, 0.14f), true, "Steel");
            // Tool workbench & tire stack against back wall
            art.Box("Workshop bench", c + new Vector3(-7.1f, 0.52f, -1.8f), new Vector3(1.1f, 1.04f, 3.2f),
                new Color(0.68f, 0.20f, 0.18f), true, "Steel");
            for (int t = 0; t < 3; t++)
                art.Box("Tire stack", c + new Vector3(-7.0f, 0.25f + t * 0.38f, 2.4f), new Vector3(0.85f, 0.36f, 0.85f),
                    new Color(0.14f, 0.15f, 0.17f), true);
            MontarOficinaAutoral(c, trim);
            var oficina = new Bounds(c + new Vector3(-2.5f, 2.2f, -0.625f), new Vector3(11.3f, 4.4f, 7.25f));
            art.Acoustics.AddRoom(oficina, Floor.Stone, c + Vector3.right * 3.15f, 8.5f, Vector3.right);
            VenueLighting.Add(root, oficina, new Color(.69f, .86f, 1f), new Color(1f, .71f, .45f), 5.2f, 7, 23);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                art.NeonTrim(c + new Vector3(-2.5f, 4.4f, lado * 2.7f), new Vector3(6f, .08f, .15f),
                    new Color(.66f, .86f, 1f));
                art.Wear(0, c + new Vector3(-2.8f, .067f, lado * 1.9f), new Vector2(2f, 1.65f),
                    Quaternion.Euler(90f, 0f, 0f));
            }
        }

        private BoxCollider Barrier(Vector3 position, Vector3 size)
        {
            // A física e a navegação mantêm exatamente o limite anterior.
            var limite = new GameObject("Perimeter seawall");
            limite.transform.SetParent(root, false);
            limite.transform.localPosition = position;
            var colisor = limite.AddComponent<BoxCollider>();
            colisor.size = size;
            art.AddNavigationBox(limite.transform.position, Quaternion.identity, size);
            GuardaCorpo(position, size);
            return colisor;
        }

        // Exclusivo da observação. O limite, a navegação e a câmera de jogo
        // continuam usando o colisor inteiro, inclusive no multiplayer.
        internal bool SobrouApenasAParteInvisivel(Collider colisor, Vector3 olho, Vector3 assunto)
        {
            if (!CostaLugares.MiranteDaMare.MesmoLimite(limiteMaritimoDeCalado, colisor)) return false;
            Bounds volume = limiteMaritimoDeCalado.bounds;
            return CostaLugares.MiranteDaMare.AcimaDoGuarda(new(olho.x, olho.y, olho.z),
                new(assunto.x, assunto.y, assunto.z), volume.min.x, volume.max.x);
        }

        private static bool PontoNoRetangulo(float x, float z, Rect rect) =>
            x >= rect.xMin && x <= rect.xMax && z >= rect.yMin && z <= rect.yMax;

        private void Mark(Vector3 position, Vector3 size)
        {
            art.BatchDecoration(position, size, new Color(0.90f, 0.85f, 0.72f));
        }

        private void Venue(string name, Vector3 entry, float width, float depth, float height, Color color, Color trim,
            Floor floor = Floor.Stone, bool luzDoLobby = true)
        {
            CostaInteriorPlan plan = CostaInteriorPlan.Find(entry);
            if (plan != null)
                height = Mathf.Max(4.3f, plan.Height);
            float front = entry.z - 2f;
            Footprints.Add(new Rect(entry.x - width * 0.5f, front, width, depth));
            Vector3 center = new(entry.x, 0, front + depth / 2);
            float opening = plan?.DoorSpan ?? 2.8f;
            if (plan == null)
                art.Acoustics.AddRoom(new Bounds(center + Vector3.up * 1.65f, new Vector3(width - .42f, 3.3f, depth)),
                    floor, new Vector3(entry.x, 0f, front), opening);
            float wing = (width - opening) / 2;
            art.Wear(1, new Vector3(entry.x + width * 0.32f, 0.073f, front - 1.15f),
                new Vector2(2.8f, 1.7f), Quaternion.Euler(90, 0, 0));
            art.MarkFootFloor(art.Box("Entrance paving", new(entry.x, .040f, front - 1.4f),
                new(width + 2.5f, .07f, 3.2f), Pavement, false, "Concrete", new Vector2(width / 2, 2)), Floor.Stone);
            art.Wear(1, new Vector3(entry.x, .078f, front - .13f),
                new Vector2(Mathf.Min(3.3f, opening + .18f), .89f), Quaternion.Euler(90, 0, 0));
            Color floorColor = floor == Floor.Wood ? new(.88f,.82f,.72f) : new(.70f,.67f,.59f);
            art.MarkFootFloor(art.Box("Lobby floor", center + Vector3.up * .024f, new(width - .6f,.03f,depth - .6f),
                floorColor, false, floor == Floor.Wood ? "CaisMadeira" : "Concrete", new Vector2(width / 3, depth / 3)), floor);

            for (int side = -1; side <= 1; side += 2)
            {
                art.Box("Lobby side", center + new Vector3(side * (width / 2 - 0.21f), 1.65f, 0),
                    new Vector3(0.42f, 3.30f, depth), color, true, "Concrete", new Vector2(depth / 2.4f, 2));
                float wallX = entry.x + side * (opening / 2 + wing / 2);
                art.Box("Stone window base", new Vector3(wallX, .47f, front),
                    new Vector3(wing, .94f, .44f), color, true, "BordaDeConcreto", new Vector2(wing / 1.48f, 1.08f));
                float fissuraX = wallX - side * wing * .39f;
                Color reboco = Color.Lerp(color, new Color(.50f, .48f, .43f), .28f);
                // Textura pintada abaixo do peitoril, rente à face e só nas fachadas acessíveis.
                art.BatchDecoration(new Vector3(fissuraX, .22f, front - .224f),
                    new Vector3(Mathf.Min(.21f, wing * .066f), .055f, .009f), reboco, fine: true);
                if (CostaCity.RegionAt(entry) == RegiaoCalado)
                {
                    Color salitre = Color.Lerp(color, new Color(.61f, .63f, .56f), .27f);
                    art.BatchDecoration(new Vector3(wallX, .14f, front - .231f),
                        new Vector3(wing * .96f, .22f, .014f), salitre);
                }
                art.Box("Stone window lintel", new Vector3(wallX, 2.85f, front),
                    new Vector3(wing, .90f, .44f), color, true, "BordaDeConcreto", new Vector2(wing / 1.75f, 1));
                for (int jamb = -1; jamb <= 1; jamb += 2)
                    art.Box("Stone window jamb", new Vector3(wallX + jamb * wing * .44f, 1.67f, front),
                        new Vector3(wing * .12f, 1.46f, .44f), color, true, "Concrete", Vector2.one);
                GameObject pane = art.Box("Lobby glazing",
                    new Vector3(wallX, 1.67f, front - 0.12f),
                    new Vector3(wing * 0.76f + .03f, 1.47f, 0.055f), Glass, true, bake: false, finish: HarborBlockout.Finish.VidroPredio);
                art.Damage.Mark(pane, CostaWorldDamage.Surface.Glass, 10);
                MontarVitrine(plan, wallX, wing, side);
                art.Box("Metal entry column", new Vector3(entry.x + side * (opening*.5f+.13f), 1.58f, front - 0.22f),
                    new Vector3(0.18f, 3.16f, 0.18f), trim, solid: true, finish: HarborBlockout.Finish.Metal);
                float bay = wallX;
                Color frame = Color.Lerp(Glass, trim, 0.33f);
                if (entry == Jeweler)
                    MoldurarVitrineDaAurea(new(bay,1.67f,front-.273f),wing,frame);
                else
                    for (int mullion = -1; mullion <= 1; mullion++)
                        art.BatchDecoration(new Vector3(bay + mullion * wing * 0.23f, 1.67f, front - 0.273f),
                            new Vector3(0.065f, 1.45f, 0.048f), frame);
                art.BatchDecoration(new Vector3(bay, 0.91f, front - 0.29f),
                    new Vector3(wing * 0.78f, 0.08f, 0.16f), trim);

            }

            if (plan?.Purpose == CostaInteriorPlan.Use.Hotel)
            {
                // A saída de serviço no térreo é atravessável em ambos os sentidos.
                // Duas paredes sólidas e verga, não um teleporte ou um gatilho atrás do muro.
                const float vao = 2.6f;
                float ala = (width - .84f - vao) / 2;
                Vector3 fundos = center + Vector3.forward * (depth / 2 - .21f);
                for (int lado = -1; lado <= 1; lado += 2)
                    art.Box("Hotel · parede de serviço", fundos + new Vector3(lado * (ala + vao) / 2, 1.65f, 0),
                        new Vector3(ala, 3.3f, .42f), color, true, "Concrete", new Vector2(ala / 2.4f, 2));
                art.Box("Hotel · saída de serviço", fundos + Vector3.up * 2.9f,
                    new Vector3(vao, .8f, .42f), trim, true);
                art.NeonTrim(fundos + new Vector3(0, 2.7f, -.24f), new Vector3(vao, .08f, .07f), NeonCyan);
            }
            else
                art.Box("Lobby back", center + new Vector3(0, 1.65f, depth / 2 - 0.21f),
                    new Vector3(width - 0.84f, 3.3f, 0.42f), color, true, "Concrete", new Vector2(width / 2.4f, 2));
            if (plan == null || !plan.Vertical)
                art.Box(name, center + new Vector3(0, (3.306f + height) / 2, 0),
                    new Vector3(width, height - 3.306f, depth), color, true, "Concrete", new Vector2(width / 2.4f, height / 2));
            else
            {
                float facadeHeight = height - 3.3f;
                float middle = 3.3f + facadeHeight / 2;
                for (int side = -1; side <= 1; side += 2)
                {
                    art.Box("Upper side wall", new Vector3(entry.x + side * (width/2 - .21f), middle, center.z),
                        new(.42f, facadeHeight, depth), color, true, "Concrete");
                }
                art.Box("Upper rear facade", new Vector3(entry.x,middle,center.z+depth/2-.21f),
                    new(width-.84f,facadeHeight,.42f),color,true,"Concrete");
                bool briseLeve = RuaLeve;
                int bays = Mathf.Max(2,Mathf.FloorToInt((width-.84f)/3.4f));
                float bayWidth = (width-.84f)/bays;
                for (int floorIndex=1; floorIndex<plan.Levels; floorIndex++)
                {
                    float y = plan.Y(floorIndex);
                    art.Box("Facade sill wall",new(entry.x,y+.42f,front+.21f),new(width-.84f,.88f,.42f),color,true,"Concrete");
                    art.Box("Facade lintel",new(entry.x,y+2.79f,front+.21f),new(width-.84f,1.02f,.42f),color,true,"Concrete");
                    for (int bayIndex=0; bayIndex<bays; bayIndex++)
                    {
                        float x = entry.x-width/2+.42f + (bayIndex+.5f)*bayWidth;
                        art.Box("Upper facade mullion",new(x-bayWidth/2+.19f,y+1.57f,front+.21f),
                            new(.38f,1.48f,.42f),color,true,"Concrete");
                        GameObject janela = art.Box("Upper window glazing",new(x+.19f,y+1.57f,front+.14f),
                            new(bayWidth-.38f,1.48f,.08f),Glass,true,finish:HarborBlockout.Finish.VidroPredio);
                        art.Acoustics.MarcarMaterialSonoro(janela, CostaWorldDamage.Surface.Glass);
                        // A pala assenta na verga de concreto, acima do vidro e pelo lado da rua.
                        art.MontarNaRua("CidadeCalado", briseLeve ? "BriseDeSalLeve" : "BriseDeSal",
                            new(x + .19f, y + 2.31f, front), Stone, escala: new(bayWidth - .38f, 1, 1));
                    }
                }
            }
            // Galerias contínuas substituem os pequenos toldos nessas fachadas.
            if (entry != Museum && entry != Jeweler && entry != Electronics && entry != Hotel)
            {
                var toldo = new Vector3(entry.x, 3.08f, front - .21f);
                float l = Mathf.Min(5.2f, width - 1f);
                if (name == "MERCADO DO CAIS" || entry == CostaInteriorPlan.Cafe)
                    art.ToldoDaFachada(toldo, l, trim, listras: RuaLeve ? 5 : 9);
                else
                    art.ToldoDaFachada(toldo, l, trim);
            }
            float letreiro = Mathf.Min(width - 1, 10);
            art.Box("Facade sign panel", new Vector3(entry.x, 3.68f, front - 0.252f),
                new Vector3(letreiro, 0.70f, 0.12f), trim);
            if (width >= 12f)
            {
                // Afastar o cobogó tanto da faixa central quanto dos cantos. Nos
                // lotes estreitos, conservar a leitura do letreiro sem esticá-lo.
                float espaco = (width - letreiro) * .5f;
                if (espaco >= 2.25f)
                {
                    bool leve = RuaLeve;
                    for (int lado = -1; lado <= 1; lado += 2)
                        art.MontarNaRua("CidadeCalado", leve ? "CobogoDaMareLeve" : "CobogoDaMare",
                            new(entry.x + lado * (letreiro + espaco) * .5f, 3.68f, front),
                            Stone, escala: new(Mathf.Min(4.2f, espaco - .48f), 1, 1));
                }
                var moldura = Color.Lerp(trim, new Color(.13f, .15f, .15f), .45f);
                for (int signEdge = -1; signEdge <= 1; signEdge += 2)
                    art.BatchDecoration(new Vector3(entry.x, 3.68f + .31f * signEdge, front - .324f),
                        new Vector3(letreiro, .038f, .042f), moldura, HarborBlockout.Finish.Metal);
            }
            art.Sign(name, new Vector3(entry.x, 3.68f, front - 0.339f), 0.16f, Stone, raised: true);
            if (width >= 16f)
                art.FaixaDeTecido(new Vector3(entry.x - width * .43f, 2.16f, front - .43f), trim);
            int number = 10 + Mathf.Abs(Mathf.RoundToInt(entry.x + 152)) * 2;
            Vector3 address = new(entry.x - opening * .5f - .35f, 1.52f, front - .263f);
            art.BatchDecoration(address, new(.35f, .22f, .052f), Color.Lerp(Glass, trim, .25f));
            art.Sign(number.ToString("000", System.Globalization.CultureInfo.InvariantCulture),
                address + Vector3.back * .037f, .061f, LinenSign);

            if (plan != null && plan.Opens != plan.Closes)
            {
                Vector3 horario = new(entry.x+opening*.5f+.846f,1.57f,front-.291f);
                art.BatchDecoration(horario, new(1.25f,.262f,.154f),Marinho);
                art.Sign($"{plan.Opens:00}:00 – {plan.Closes:00}:00",
                    horario + Vector3.back*.093f,.085f,LinenSign);
            }

            if (plan == null && luzDoLobby)
            {
                var lobby = new Bounds(center + Vector3.up * 1.65f, new Vector3(width - .42f, 3.3f, depth));
                // A identidade do estabelecimento permanece legível mesmo do lado de fora do vidro.
                Color quente = new(1f, .77f, .52f);
                Color fria = new(.76f, .88f, 1f);
                bool servico = name == "SANTA LUZ INFORMÁTICA" || name == "POLÍCIA • SANTA LUZ";
                Color corDaCasa = servico ? fria : quente;
                VenueLighting.Add(root, lobby, Color.Lerp(corDaCasa, color, .18f),
                    Color.Lerp(corDaCasa, trim, .46f), 3f);
            }

            if (height > 8f && (plan == null || !plan.Vertical))
                Windows(center, width, depth, height);
            if (plan?.Purpose == CostaInteriorPlan.Use.Hotel)
                MontarHotelAutoral(plan);
            else if (plan == CostaInteriorPlan.Garage)
                MontarGaragemAutoral(plan);
        }

        private static int BlockHash(Vector3 center)
        {
            // Avoid Abs(Int32.MinValue). Multiplication intentionally wraps for a stable coordinate hash.
            return unchecked(Mathf.RoundToInt(center.x) * 73856093 ^
                Mathf.RoundToInt(center.z) * 19349663) & int.MaxValue;
        }

        private void BuildLinkedBlocks(Vector3 first, float spacing, float width, float firstDepth, float secondDepth,
            float lower, float upper, int district, int accessSide)
        {
            Vector3 second = first + Vector3.right * spacing;
            Block(first, width, firstDepth, lower, district, walkableRoof: true);
            Block(second, width, secondDepth, upper, district, walkableRoof: true);
            BuildRoofAccess(first, width, firstDepth, lower, accessSide);
            BuildRoofAccess(second, width, secondDepth, upper, accessSide);

            float gap = spacing - width - .32f;
            float edge = first.x + width * .5f + .16f;
            int treads = Mathf.Max(1, Mathf.CeilToInt((upper - lower) / 1.75f));
            float run = gap / Mathf.Max(1, treads);
            float climb = (upper - lower) / treads;
            for (int i = 0; i < treads; i++)
            {
                float top = lower + .28f + (i + 1) * climb;
                float thickness = climb + .24f;
                art.Box("Rooftop crossing", new Vector3(edge + (i + .5f) * run, top - thickness * .5f, first.z),
                    new Vector3(run + .01f, thickness, 2.8f), Pavement, solid: true, bake: false);
            }
        }

        private void BuildRoofAccess(Vector3 center, float width, float depth, float roof, int side)
        {
            const float firstRise = .76f, lastRun = 1.65f, depthOfTread = 1.95f;
            float facade = center.z + side * depth * .5f;
            float z = facade + side * depthOfTread * .5f;
            float lastRise = roof - .50f;
            int treads = Mathf.Max(2, Mathf.CeilToInt((lastRise - firstRise) / 1.95f) + 1);
            float run = Mathf.Min(1.22f, (width - lastRun) / Mathf.Max(1, treads - 1));
            float start = center.x - width * .5f;
            for (int i = 0; i < treads; i++)
            {
                float top = Mathf.Lerp(firstRise, lastRise, (float)i / Mathf.Max(1, treads - 1));
                float length = i == treads - 1 ? lastRun : run;
                art.Box("Roof access terrace", new Vector3(start + i * run + length * .5f, top * .5f, z),
                    new Vector3(length + .01f, top, depthOfTread), i == 0 ? Turquoise : Stone,
                    solid: true, bake: false);
            }
            // Apoiar na primeira face, não no ar sobre a quina do salto.
            Vector3 marca = new(start+run, firstRise*.56f, z+side*(depthOfTread*.5f+.044f));
            art.BatchDecoration(marca,new(2.21f,.351f,.107f),Marinho);
            art.Sign("ACESSO AO TELHADO", marca+Vector3.forward*(side*.073f),
                .105f, LinenSign, side > 0 ? 180f : 0f);
        }

        private void Block(Vector3 center, float width, float depth, float height, int district = -1, bool walkableRoof = false)
        {
            Footprints.Add(new Rect(center.x - width * 0.5f, center.z - depth * 0.5f, width, depth));
            int hash = BlockHash(center);
            Color[] palette = district switch
            {
                0 => CaladoPalette,
                1 => VerticePalette,
                2 => VicePalette,
                _ => SantaLuzPalette
            };
            int surfaceVariant = (hash >> 8) & 3;
            Color facadeColor = palette[hash % palette.Length];
            if (district < 0)
            {
                if (center.z < 23f)
                    facadeColor = Color.Lerp(facadeColor, new Color(.48f, .55f, .53f), .54f);
                else if (center.x > 18f)
                    facadeColor = Color.Lerp(facadeColor, new Color(.92f, .85f, .70f), .35f);
                else if (center.x < -65f)
                    facadeColor = Color.Lerp(facadeColor, new Color(.69f, .48f, .35f), .32f);
            }
            if (surfaceVariant == 1)
                facadeColor = Color.Lerp(facadeColor, new Color(.57f, .52f, .45f), .15f);
            else if (surfaceVariant == 2)
                facadeColor = Color.Lerp(facadeColor, new Color(.78f, .84f, .82f), .17f);
            else if (surfaceVariant == 3)
                facadeColor = Color.Lerp(facadeColor, new Color(.69f, .63f, .55f), .22f);
            Color trimColor = district == 2
                ? (hash % 2 == 0 ? NeonPink : NeonCyan)
                : district == 1
                    ? Turquoise
                    : AwningPalette[(hash / 3) % AwningPalette.Length];

            art.Box("Commercial block", center + Vector3.up * (height / 2), new Vector3(width, height, depth),
                facadeColor, true, "Concrete", new Vector2(width / (2.65f + surfaceVariant * .21f),
                    height / (1.94f + surfaceVariant * .13f)), macico: true);

            float frontZ = center.z - depth * 0.5f;
            // Damp streaks sit beneath the corner runoff, not across shop windows or the doorway.
            if (hash % 3 == 0)
                art.Wear(3, new Vector3(center.x + width * .42f, .78f, frontZ - .051f),
                    new Vector2(.98f, 1.48f), Quaternion.identity);
            Vector3 capCenter = new(center.x, height + (walkableRoof ? .14f : .10f), center.z);
            Vector3 capSize = new(width + .32f, walkableRoof ? .28f : .36f, depth + .32f);
            Color capColor = district == 1 ? new Color(.24f, .34f, .40f) : Pavement;
            if (walkableRoof)
                art.Box("Walkable roof cap", capCenter, capSize, capColor, solid: true, bake: false);
            else
                art.BeiralDaRua(capCenter, capSize, capColor);

            // Ground-floor coastal awning (toldo) + storefront glazing
            float awningWidth = Mathf.Min(width - 1.2f, 6.4f);
            art.ToldoDaFachada(new Vector3(center.x, 3.02f, frontZ - .045f), awningWidth, trimColor);
            art.JanelaDistante(new Vector3(center.x, 1.55f, frontZ - 0.047f),
                new Vector2(awningWidth * 0.86f, 2.35f), Glass, perfilComercial: district == 2 ? 2 : district == 1 ? 1 : 0);

            // A face voltada para a avenida mantém a assinatura do bairro nos dois lados.
            if (district >= 0)
            {
                float lado = center.z < Districts[district].Center ? 1f : -1f;
                Vector3 fachada = center + Vector3.forward * (lado * (depth * .5f + .15f));
                if (district == RegiaoCalado)
                {
                    // Pórticos de madeira e cordão âmbar sobre as fachadas do cais.
                    for (int i = -1; i <= 1; i++)
                        art.BatchDecoration(fachada + new Vector3(i * width * .42f, 1.95f, 0),
                            new(.18f, 3.9f, .24f), new Color(.40f, .24f, .14f));
                    art.BatchDecoration(fachada + Vector3.up * 3.94f, new(width, .26f, .56f), AzulCalado);
                    art.NeonTrim(fachada + new Vector3(0, 3.8f, lado * .28f), new(width * .89f, .045f, .04f), NeonGold);
                }
                else if (district == 1)
                {
                    // Brises metálicos verticais do centro tecnológico.
                    for (int i = -2; i <= 2; i++)
                    {
                        Vector3 eixo = fachada + new Vector3(i * width * .2f, height * .5f + 2f, 0);
                        art.BatchDecoration(eixo, new(.23f, height - 4f, .44f), capColor);
                        if (i % 2 == 0)
                            art.NeonTrim(eixo + Vector3.forward * (.24f * lado), new(.07f, height - 4f, .04f), NeonCyan);
                    }
                }
                else
                {
                    // Marquises escalonadas do Mirante.
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 faixa = fachada + Vector3.up * (4.3f + i * .35f);
                        float largura = width * (.94f - i * .12f);
                        float profundidade = .70f - i * .14f;
                        if (i == 0) art.MarcarAbrigo(faixa, largura, .7f);
                        art.BatchDecoration(faixa, new(largura, .19f, profundidade), LinenSign);
                        art.NeonTrim(faixa + Vector3.forward * (lado * (profundidade * .5f + .02f)), new(largura, .08f, .05f),
                            i == 1 ? NeonCyan : NeonPink);
                    }
                }
            }

            // Costa Rosa & commercial neon roof/facade accents (zero realtime lights)
            if (district == 2)
            {
                Color glow = (hash % 3) switch { 0 => NeonPink, 1 => NeonCyan, _ => NeonGold };
                art.NeonTrim(new Vector3(center.x, height - 0.18f, frontZ - 0.08f), new Vector3(width - 0.4f, 0.16f, 0.12f), glow);
                art.NeonTrim(new Vector3(center.x - width * 0.46f, height * 0.55f, frontZ - 0.08f), new Vector3(0.14f, height * 0.55f, 0.12f), glow);
            }
            else if (district == 1 && hash % 2 == 0)
            {
                art.NeonTrim(new Vector3(center.x, height - 0.18f, frontZ - 0.08f), new Vector3(width - 0.6f, 0.14f, 0.10f), NeonCyan);
            }

            // Deterministic Brazilian storefront signs & street-art murals
            if (hash % 2 == 0)
            {
                string[] shopNames = district switch
                {
                    1 => LetreirosComerciaisVertice,
                    2 => LetreirosComerciaisMirante,
                    _ => StoreSigns
                };
                string label = shopNames[(hash / 5) % shopNames.Length];
                if (district == RegiaoCalado)
                {
                    string nomeLocal = LetreirosComerciaisCalado[(hash / 5) % LetreirosComerciaisCalado.Length];
                    PlacaDeCalado(nomeLocal, new Vector3(center.x, 3.56f, frontZ - .15f),
                        Mathf.Min(width - 1f, 5.4f), 0, comercial: true);
                    art.BatchDecoration(new Vector3(center.x, 2.795f, frontZ - 1.083f),
                        new Vector3(awningWidth * .91f, .032f, .033f), LinenSign);
                }
                else
                {
                    float panelWidth = Mathf.Min(width - 1f, 5.4f);
                    Color board = district == 2 ? new(.18f,.074f,.18f) :
                        district == 1 ? new(.065f,.17f,.22f) : new(.16f,.192f,.185f);
                    art.LetreiroComercial(new Vector3(center.x, 3.55f, frontZ - 0.10f),
                        new Vector3(panelWidth, 0.56f, 0.12f), board, district);
                    art.BatchDecoration(new Vector3(center.x, 3.31f, frontZ - .174f),
                        new Vector3(panelWidth * .9f, .042f, .028f), trimColor);
                    art.Sign(label, new Vector3(center.x, 3.56f, frontZ - 0.175f),
                        Mathf.Min(.129f, panelWidth / Mathf.Max(12, label.Length) * .51f), LinenSign);
                }
            }
            if (hash % 3 == 0)
            {
                int muralDesign = (hash / 7) % 4;
                bool rightWall = (hash & 1) == 0;
                float wallX = center.x + (rightWall ? width * 0.5f + 0.04f : -width * 0.5f - 0.04f);
                art.Mural(muralDesign, new Vector3(wallX, 2.25f, center.z), new Vector2(Mathf.Min(depth - 2f, 5.2f), 2.5f),
                    rightWall ? -90f : 90f);
            }

            // O eixo de parkour e o mirante em (-140,65) mantêm a silhueta e o
            // corredor livres. A platibanda fica na borda frontal, longe da casa
            // de máquinas, reservatório e área de serviço de DetalharQuadra.
            if (!walkableRoof && depth >= 9f && !(center.x == -140f && center.z == 65f))
            {
                bool leve = RuaLeve;
                var pe = new Vector3(center.x, capCenter.y + capSize.y * .5f, frontZ + .094f);
                var proporcao = new Vector3(Mathf.Min(width * .84f, 11f), Mathf.Clamp(height * .136f, .88f, 1.88f), 1);
                if (district == 1 || (district < 0 && ((hash >> 4) & 1) == 0))
                    art.MontarNaRua("CidadeCalado", leve ? "VelasDoPortoLeve" : "VelasDoPorto", pe, Stone, escala: proporcao);
                else
                    art.MontarNaRua("CidadeCalado", leve ? "CoroaDaBaiaLeve" : "CoroaDaBaia", pe, Stone, escala: proporcao);
            }
            DetalharQuadra(center, width, depth, height, district, hash, walkableRoof);
            Windows(center, width, depth, height, walkableRoof ? -1 : PartidoDaQuadra(center,district));
        }

        private static readonly string[] LetreirosComerciaisVertice =
        {
            "ATELIÊ CIRCUITO", "LIVRARIA PIXEL", "CAFÉ TERMINAL", "ÓTICA VETOR", "OFICINA RADAR", "ESTÚDIO LINHA"
        };
        private static readonly string[] LetreirosComerciaisMirante =
        {
            "VINIS DO MIRANTE", "CINE SOLAR", "GALERIA AZUL", "BRECHÓ DA LUA", "BAR SERENO", "PAPELARIA NEON"
        };
        private static readonly string[] LetreirosComerciaisCalado =
        {
            "ARMAZÉM DA MARÉ", "CAFÉ DAS DOCAS", "PEIXARIA PONTA NORTE",
            "CASA DAS REDES", "PADARIA DO MOLHE", "OFÍCIO DO CAIS"
        };
        private static readonly Color AzulCalado = new(.052f, .22f, .27f);
        private static readonly Color EsmalteCalado = new(.23f, .71f, .67f);

        private void PlacaDaOrlaDeCalado()
        {
            // O marco olha para o lado de terra. As peças continuam presas à
            // mesma moldura sólida; não avançam sobre a faixa do passeio.
            Vector3 face = LetreiroDeCalado;
            art.BatchDecoration(face + Vector3.right * .072f, new(.15f, 1.04f, 7.38f), EsmalteCalado);
            art.BatchDecoration(face, new(.042f, .88f, 7.07f), AzulCalado);
            for (int lado = -1; lado <= 1; lado += 2)
                art.FrisoDeEsmalteDaOrla(face + new Vector3(-.029f, .03f, lado * 2.99f), EsmalteCalado);
            art.Sign("ORLA DE CALADO", face + new Vector3(-.042f, .085f, 0),
                .294f, LinenSign, 90, raised: true);
            art.Sign("CALADO · LITORAL", face + new Vector3(-.044f, -.245f, 0),
                .088f, Color.Lerp(EsmalteCalado, LinenSign, .31f), 90);
        }

        private void PlacaDeCalado(string titulo, Vector3 frente, float largura, float yaw, bool comercial = false)
        {
            Quaternion rotacao = Quaternion.Euler(0, yaw, 0);
            Vector3 paraFora = rotacao * Vector3.back;
            Vector3 lateral = rotacao * Vector3.right;
            bool deLado = Mathf.Abs(paraFora.x) > .9f;
            art.BatchDecoration(frente - paraFora * .072f,
                deLado ? new(.15f, .80f, largura) : new(largura, .80f, .15f), EsmalteCalado);
            Vector3 face = deLado ? new(.042f, .70f, largura - .10f) : new(largura - .10f, .70f, .042f);
            if (comercial)
                art.LetreiroComercial(frente, face, AzulCalado, RegiaoCalado);
            else
                art.BatchDecoration(frente, face, AzulCalado);
            // Duas faixas de esmalte e um pequeno sinal de porto repetem a linguagem na cidade.
            foreach (float lado in new[] { -1f, 1f })
                art.BatchDecoration(frente + lateral * (lado * (largura * .5f - .18f)) + paraFora * .028f,
                    deLado ? new(.014f, .40f, .028f) : new(.028f, .40f, .014f), EsmalteCalado);
            art.Sign(titulo, frente + paraFora * .042f + Vector3.up * .074f,
                Mathf.Min(.155f, largura / Mathf.Max(12, titulo.Length) * .56f), LinenSign, yaw, raised: true);
            art.Sign("CALADO · LITORAL", frente + paraFora * .044f + Vector3.down * .212f,
                .048f, EsmalteCalado, yaw);
        }

        private void Windows(Vector3 center, float width, float depth, float height, int partido = -1)
        {
            float facade = center.z - depth * .5f;
            // Salas mais largas, vãos verticais ou janelas agrupadas acima
            // da sacada. O primeiro nível preserva o encaixe das venezianas.
            for (float y = 5.35f; y < height - 0.75f; y += 2.65f)
            {
                int desenho = y < 5.4f ? -1 : partido;
                float passo = desenho switch { 0 => 2.31f, 1 => 3.32f, 2 => 2.62f, 3 => 3.05f, _ => 2.75f };
                float h = desenho switch { 0 => 1.44f, 1 => 1.08f, 3 => 1.21f, _ => 1.32f };
                int coluna = 0;
                for (float x = -width * .5f + 2; x < width * .5f - .7f; x += passo, coluna++)
                {
                    float l = desenho switch
                    {
                        0 => 1.075f,
                        1 => 2.36f,
                        2 => (coluna & 1)==0 ? 1.76f : .93f,
                        3 => 2.04f,
                        _ => 1.54f
                    };
                    if (partido >= 0)
                        l = Mathf.Min(l, width - 2*Mathf.Abs(x) - .24f);
                    art.JanelaDistante(new(center.x + x, y, facade - .046f), new(l,h), Glass);
                    art.BatchDecoration(new(center.x + x, y - h*.5f + .01f, facade - .09f),
                        new(l+.14f, .11f, .23f), desenho==3 ? Brisa : Pavement);
                }
            }
        }

        private IEnumerable<float> BuildPark(CostaWorldBuildSlice fatia)
        {
            art.MarkFootFloor(art.Box("Park promenade", new(47,.023f,118), new(36,.045f,53), Pavement), Floor.Stone);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 47 + side * 15;
                art.MarkFootFloor(art.Box("Park grass bed", new(x,.031f,118), new(4.6f,.052f,46),
                    new Color(.22f,.52f,.28f)), Floor.Grass);
            }
            if (fatia.Exhausted) { yield return .1f; fatia.BeginFrame(); }
            art.Box("Entry canopy", ParkGate + new Vector3(0, 3.4f, 0), new Vector3(11, 0.30f, 1.9f), Turquoise);
            art.NeonTrim(ParkGate + new Vector3(0, 3.58f, -0.96f), new Vector3(10.8f, 0.10f, 0.08f), NeonGold);
            art.Sign("PARQUE MIRANTE", ParkGate + new Vector3(0, 3.29f, -1f), 0.18f, LinenSign);
            // Manter os troncos fora da academia, quadra, bilheteria e pistas.
            for (int side = -1; side <= 1; side += 2)
            {
                if (fatia.Exhausted) { yield return side < 0 ? .3f : .55f; fatia.BeginFrame(); }
                art.Box("Park entry post", ParkGate + new Vector3(side * 5.2f, 1.7f, 0),
                    new Vector3(0.4f, 3.4f, 0.5f), Brass, true);
                if (side > 0)
                {
                    var placaDoPasseio = ParkGate + new Vector3(5.2f, 1.64f, .265f);
                    art.Box("Park directions", placaDoPasseio, new(.99f, .26f, .055f), Turquoise);
                    art.Sign("RODA-GIGANTE", placaDoPasseio + Vector3.forward * .03f, .092f, LinenSign, 180f);
                }
                PlantarNoParque(side);
                for (int i = 0; i < 3; i++)
                    Lamp(new Vector3(47 + side * 13, 0.04f, 97 + i * 19), Vector3.left * side);
            }

            // Sem pausa dentro do loop das gôndolas: Animate lê gondolas[] cheio ou wheel nulo.
            wheel = new GameObject("Ferris wheel").transform;
            wheelAngleApplied = float.NaN;
            wheel.SetParent(root, false);
            wheel.position = ParkWheel + Vector3.up * 8.9f;
            Color steel = new(0.39f, 0.42f, 0.42f);
            ArmarRoda(Brass, steel);
            // O eixo une o centro dos raios às duas escoras, com mancais fixos.
            Vector3 cuboDaRoda = ParkWheel + Vector3.up * 8.9f;
            art.TravessaLitoral(cuboDaRoda + Vector3.back * .26f, cuboDaRoda + Vector3.forward * .72f, .34f, .32f, steel);
            art.TravessaLitoral(cuboDaRoda + Vector3.back * .31f, cuboDaRoda + Vector3.back * .16f, .79f, .72f, Brass);
            art.TravessaLitoral(cuboDaRoda + Vector3.forward * .31f, cuboDaRoda + Vector3.forward * .67f, .67f, .65f, Marinho);
            for (int i = 0; i < gondolas.Length; ++i)
            {
                Color gondolaTint = AwningPalette[i % AwningPalette.Length];
                gondolas[i] = art.Part(wheel, PrimitiveType.Cube, "Gondola", PontoDaRoda(i * 2) + Vector3.back * 0.47f,
                    new Vector3(1.16f, 0.73f, 0.75f), gondolaTint).transform;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Rail(root, ParkWheel + new Vector3(side * 4.5f, 0.3f, 1.2f),
                    ParkWheel + new Vector3(0, 8.9f, 0.4f), 0.35f, steel);
                art.Box("Wheel footing", ParkWheel + new Vector3(side * 4.5f, 0.37f, 1.2f),
                    new Vector3(1.4f, 0.74f, 1.3f), side < 0 ? Stone : Pavement, true);
            }

            if (fatia.Exhausted) { yield return .85f; fatia.BeginFrame(); }
            Fountain(new Vector3(42, 0, 101), Brass);
            Venue("BILHETERIA", new Vector3(35, 0, 133), 8, 8, 4.3f, Stone, Brass);
        }

        private void Desk(Vector3 point, Color color)
        {
            art.Box("Service counter", point + Vector3.up * 0.48f, new Vector3(2.6f, 0.96f, 0.62f), color, true);
            art.Box("Countertop", point + Vector3.up * 0.98f, new Vector3(2.74f, 0.10f, 0.74f), Stone);
        }

        private void Lamp(Vector3 point, Vector3 arm)
        {
            Transform lampRoot = new GameObject("Street lamp root").transform;
            lampRoot.SetParent(root, false);
            lampRoot.localPosition = point;
            GameObject pole = art.Part(lampRoot, PrimitiveType.Cylinder, "Street lamp", Vector3.up * 2.35f,
                new Vector3(0.13f, 2.35f, 0.13f), Glass, true);
            bool alongX = arm.x != 0;
            art.CarenagemDoPoste(lampRoot, arm, Color.Lerp(Glass, new Color(.28f, .36f, .38f), .65f));
            var poste = CostaKnockdownProp.Attach(lampRoot.gameObject, pole.GetComponent<Collider>());
            poste.MarcarTipo(CostaKnockdownProp.TipoProp.Poste);
            art.StreetLampDiffuser(point + Vector3.up * 4.574f + arm * 0.67f,
                alongX ? new Vector3(0.68f, 0.034f, 0.26f) : new Vector3(0.26f, 0.034f, 0.68f), poste);
            if (BlockHash(point) % 7 == 0)
            {
                Vector3 deslocamento = alongX ? new Vector3(0f, 0f, 1.4f) : new Vector3(1.4f, 0f, 0f);
                Hidrante(point + deslocamento);
            }
        }

        private void Hidrante(Vector3 point)
        {
            Transform hydrantRoot = new GameObject("Street hydrant").transform;
            hydrantRoot.SetParent(root, false);
            hydrantRoot.localPosition = point;
            Color vermelho = new Color(0.76f, 0.14f, 0.12f);
            GameObject corpo = art.Part(hydrantRoot, PrimitiveType.Cylinder, "Hydrant body",
                Vector3.up * 0.36f, new Vector3(0.24f, 0.36f, 0.24f), vermelho, true);
            art.Part(hydrantRoot, PrimitiveType.Cylinder, "Hydrant cap",
                Vector3.up * 0.72f, new Vector3(0.30f, 0.05f, 0.30f), vermelho, false);
            var col = corpo.GetComponent<Collider>();
            if (col != null)
            {
                var h = CostaKnockdownProp.Attach(hydrantRoot.gameObject, col);
                h.MarcarTipo(CostaKnockdownProp.TipoProp.Hidrante);
            }
        }

        private void Tree(Vector3 point)
        {
            int hash = BlockHash(point);
            if (hash % 3 != 0)
            {
                Palm(point);
                return;
            }
            var tree = new GameObject("Tropical street tree").transform;
            tree.SetParent(root, false);
            tree.localPosition = point;
            GameObject trunk = art.Part(tree, PrimitiveType.Cylinder, "Tree trunk", Vector3.up * 1.6f,
                new Vector3(.26f, 1.6f, .26f), new Color(.36f, .27f, .19f), true);
            art.Damage.Mark(trunk, CostaWorldDamage.Surface.Wood, 0);
            CostaKnockdownProp.Attach(tree.gameObject, trunk.GetComponent<Collider>());
            var copa = CostaAderecosVivos.CopaTropical(hash);
            GameObject crown = art.Part(tree, PrimitiveType.Sphere, "Tree crown", Vector3.up * 3.7f,
                new Vector3(3.15f, 2.95f, 2.85f), copa.Copa);
            GameObject offset = art.Part(tree, PrimitiveType.Sphere, "Tree crown", new Vector3(.72f, 3.25f, .22f),
                new Vector3(2.55f, 2.15f, 2.25f), copa.Ramo);
            offset.transform.localRotation = Quaternion.Euler(0f, copa.Giro, 0f);
            // O ramo distante herda este pivô e a tinta antes de registrar o vento.
            art.TreeDetail(tree, crown.GetComponent<Renderer>(), offset.GetComponent<Renderer>());
        }

        private void Palm(Vector3 point, bool litoral = false, float giroDaCopa = 0f,
            float porteDaCopa = 1f, float inclinacaoDaCopa = 0f)
        {
            int hash = BlockHash(point);
            float height = 4.6f + (hash % 3) * 0.75f;
            float leanYaw = litoral ? 162f + (hash % 5) * 7f : (hash % 8) * 45f;
            float lean = litoral ? 14f : 4.5f;
            float topOffset = height * Mathf.Sin(lean * Mathf.Deg2Rad);
            float vertical = height * Mathf.Cos(lean * Mathf.Deg2Rad);
            var palm = new GameObject("Tropical palm").transform;
            palm.SetParent(root, false);
            palm.localPosition = point;
            palm.localRotation = Quaternion.Euler(0, leanYaw, 0);

            Color bark = new(0.45f, 0.35f, 0.24f);
            Color frondDark = new(0.16f, 0.48f, 0.24f);
            Color frondLight = new(0.24f, 0.58f, 0.29f);
            GameObject trunk = art.Part(palm, PrimitiveType.Cylinder, "Tree trunk", new Vector3(topOffset * .5f, vertical * .5f, 0f),
                new Vector3(0.22f, height * 0.5f, 0.22f), bark, true);
            trunk.transform.localRotation = Quaternion.Euler(0, 0, -lean);
            art.Damage.Mark(trunk, CostaWorldDamage.Surface.Wood, 0);
            CostaKnockdownProp.Attach(palm.gameObject, trunk.GetComponent<Collider>());

            Vector3 top = new(topOffset, vertical - .10f, 0f);
            var fronds = new Renderer[5];
            for (int i = 0; i < 5; i++)
            {
                float a = i * (Mathf.PI * 2f / 5f);
                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                GameObject frond = art.Part(palm, PrimitiveType.Cube, "Palm frond",
                    top + dir * 1.15f + Vector3.up * 0.08f,
                    new Vector3(0.74f, .65f, 2.35f), i % 2 == 0 ? frondDark : frondLight);
                art.CurvarFronde(frond);
                frond.transform.localRotation = Quaternion.LookRotation(dir) * Quaternion.Euler(12f, 0f, 0f);
                fronds[i] = frond.GetComponent<Renderer>();
            }
            art.PalmDetail(palm, fronds, top + Vector3.up * 0.15f, giroDaCopa, porteDaCopa, inclinacaoDaCopa);
        }

        private void Fountain(Vector3 point, Color accent)
        {
            art.ColisaoCircular("Colisão da bacia", point + Vector3.up * .285f, 6.7f, .57f);
            art.ColisaoCircular("Colisão do pedestal", point + Vector3.up * .85f, 1.07f, 1.08f);
            art.FonteDaPraca(point, Stone, Color.Lerp(accent, Turquoise, .56f));
            art.Acoustics.MarcarFonte(CostaSinteseDaOrla.Timbre.Chafariz, point + Vector3.up * 1.52f);
            GameObject pool = art.Part(root, PrimitiveType.Cylinder, "Lâmina d’água da praça", point + Vector3.up * .497f,
                new Vector3(6.27f, .012f, 6.27f), Turquoise, false, HarborBlockout.Finish.Glass);
            pool.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private const int SegmentosDaRoda = 16;

        private static Vector3 PontoDaRoda(int i)
        {
            float angulo = i * Mathf.PI * 2 / SegmentosDaRoda;
            return new Vector3(Mathf.Cos(angulo) * 7, Mathf.Sin(angulo) * 7, 0);
        }

        private void ArmarRoda(Color aro, Color raios)
        {
            // Só as escoras rígidas giram juntas. As gôndolas nivelam a cada
            // quadro e os pilares não giram: nenhum dos dois entra nesses lotes.
            Mesh perfil = art.MalhaDoAtelie("CidadePasseio", "Escora");
            bool combinar = perfil != null && perfil.isReadable && perfil.subMeshCount == 1 &&
                perfil.vertexCount > 0 && perfil.vertexCount <= ushort.MaxValue / SegmentosDaRoda;
            var partes = combinar ? new CombineInstance[SegmentosDaRoda] : null;
            for (int grupo = 0; grupo < 2; ++grupo)
            {
                bool borda = grupo == 0;
                float largura = borda ? .16f : .077f;
                Color cor = borda ? aro : raios;
                if (combinar)
                {
                    for (int i = 0; i < SegmentosDaRoda; ++i)
                    {
                        Vector3 a = borda ? PontoDaRoda(i) : Vector3.zero;
                        Vector3 b = PontoDaRoda(borda ? i + 1 : i);
                        partes[i] = new CombineInstance
                        {
                            mesh = perfil,
                            transform = Matrix4x4.TRS((a + b) * .5f, Quaternion.FromToRotation(Vector3.up, b - a),
                                new Vector3(largura, Vector3.Distance(a, b) * .5f, largura))
                        };
                    }
                    var conjunto = new Mesh { name = borda ? "Aro do Mirante" : "Raios do Mirante" };
                    bool pronto = false;
                    try
                    {
                        conjunto.CombineMeshes(partes);
                        if (conjunto.vertexCount == perfil.vertexCount * SegmentosDaRoda &&
                            conjunto.GetIndexCount(0) == perfil.GetIndexCount(0) * SegmentosDaRoda)
                        {
                            conjunto.UploadMeshData(true);
                            pronto = true;
                        }
                    }
                    catch (System.Exception e) when (e is System.ArgumentException or System.InvalidOperationException or UnityException)
                    {
                        Debug.LogWarning($"Escoras individuais no Mirante: {e.Message}");
                    }
                    if (pronto)
                    {
                        art.FinishedModel(wheel, conjunto, cor, HarborBlockout.Finish.Standard);
                        continue;
                    }
                    Object.Destroy(conjunto);
                }
                // Álbum ausente ou perfil incompatível: preservar o desenho anterior.
                for (int i = 0; i < SegmentosDaRoda; ++i)
                    Rail(wheel, borda ? PontoDaRoda(i) : Vector3.zero, PontoDaRoda(borda ? i + 1 : i), largura, cor);
            }
        }

        private void Rail(Transform parent, Vector3 a, Vector3 b, float width, Color color)
        {
            Transform span = art.Part(parent, PrimitiveType.Cylinder, "Steel brace", (a + b) / 2,
                new Vector3(width, Vector3.Distance(a, b) / 2, width), color).transform;
            span.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        private void Shape(string name, PrimitiveType primitive, Vector3 center, Vector3 size, Color color)
        {
            GameObject part = art.Part(root, primitive, name, center, size, color,
                name == "Tree trunk");
            if (name == "Tree trunk")
                art.Damage.Mark(part, CostaWorldDamage.Surface.Wood, 0);
            if (name == "Tree crown" || name == "Street lamp")
                part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }
}
