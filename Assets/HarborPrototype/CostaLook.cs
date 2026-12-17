using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaLook
    {
        private readonly HarborCharacter body;
        private readonly HarborBlockout art;
        private readonly GameObject[] police;
        private readonly GameObject[][] options;
        private readonly GameObject[] civilianDetails;
        private readonly GameObject hair;
        private readonly Vector3 escalaOriginalDoCabelo;
        private readonly GameObject legacyVest;
        private readonly Renderer etiqueta;
        private readonly Dictionary<int, List<GameObject>> pieces = new();
        private readonly List<GameObject>[] equipped = new List<GameObject>[CostaFashion.Slots];
        private readonly MaterialPropertyBlock tint = new();
        private readonly Dictionary<int, Texture2D> wardrobeTextures = new();
        private readonly List<Renderer> tintRenderers = new(8);
        private readonly Dictionary<int, Color> lastTintByPiece = new();
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private int current = -1;
        private long currentFashion;
        private bool isPolice;
        private int lastTexture = -1;
        private int perfil = -1;
        private int kitAtual = -1;
        private readonly Dictionary<int, List<GameObject>> pecasDoElenco = new();

        internal CostaLook(HarborBlockout art, HarborCharacter body)
        {
            this.body = body;
            this.art = art;
            police = art.PoliceUniform(body);
            civilianDetails = BuildCivilianDetails(art, body, out GameObject vest, out etiqueta);
            legacyVest = vest;
            hair = BuildHair(art, body);
            escalaOriginalDoCabelo = hair.transform.localScale;
            options = new[] { BuildHats(art, body), BuildAccessories(art, body) };
            DefinirPerfil(0);
            Apply(0, false);
        }

        internal void DefinirPerfil(int jogador)
        {
            int variante = jogador & 1;
            if (variante == perfil)
                return;
            perfil = variante;
            hair.transform.localScale = variante == 0 ? escalaOriginalDoCabelo :
                Vector3.Scale(escalaOriginalDoCabelo, new Vector3(.97f, .77f, 1.04f));
            etiqueta.GetPropertyBlock(tint);
            Color cor = variante == 0 ? new(.20f, .67f, .61f) : new(.83f, .42f, .24f);
            tint.SetColor(BaseColor, cor);
            tint.SetColor(ColorProperty, cor);
            etiqueta.SetPropertyBlock(tint);
        }

        private static readonly long[] uniformesDaSala = CriarLooksDaSala();

        private static long[] CriarLooksDaSala()
        {
            var looks = new long[CostaVagasVisuais.Total];
            for (int i = 0; i < looks.Length; i++)
            {
                var kit = CostaVagasVisuais.Combinacao(i);
                looks[i] = PecasDaDupla(kit.Topo, kit.Calca, kit.Sapato, kit.Cabelo, kit.Cor);
            }
            return looks;
        }

        private static long PecasDaDupla(int topo, int calca, int sapato, int cabelo, int cor)
        {
            int Escolha(CostaFashion.Slot s, int cidade) => CostaFashion.ForCity(cidade, s).Id;
            long roupa = CostaFashion.Choose(0, CostaFashion.Slot.Top, Escolha(CostaFashion.Slot.Top, topo), cor);
            roupa = CostaFashion.Choose(roupa, CostaFashion.Slot.Pants, Escolha(CostaFashion.Slot.Pants, calca), (cor+1)%3);
            roupa = CostaFashion.Choose(roupa, CostaFashion.Slot.Shoes, Escolha(CostaFashion.Slot.Shoes, sapato), cor);
            return CostaFashion.Choose(roupa, CostaFashion.Slot.Hair, Escolha(CostaFashion.Slot.Hair, cabelo), (cor+2)%3);
        }

        internal void VestirParceiroLocal()
        {
            DefinirPerfil(1);
            long roupa = PecasDaDupla(2, 3, 1, 2, 1);
            // A bolsa agora faz parte do anoraque, sem acessórios soltos no peito.
            Apply(11, false, roupa, CostaVagasVisuais.ParceiroLocal);
        }

        internal void AplicarOnline(int slot, int id, int outfit, bool policeRole, long fashion)
        {
            int i = slot - 1;
            bool vaga = (uint)i < uniformesDaSala.Length;
            DefinirPerfil(vaga ? i : id - 1);
            bool trajeDaSala = vaga && !policeRole && outfit == 0 && fashion == 0;
            if (trajeDaSala)
            {
                outfit = 1 + i;
                fashion = uniformesDaSala[i];
            }
            Apply(outfit, policeRole, fashion, trajeDaSala ? i : -1);
        }

        internal void Apply(int outfit, bool policeRole, long fashion = 0, int kitElenco = -1)
        {
            outfit = Mathf.Clamp(outfit, 0, 242);
            if (policeRole || !CostaFashion.Valid(fashion))
            {
                fashion = 0;
                kitElenco = -1;
            }
            if (current == outfit && isPolice == policeRole && currentFashion == fashion && kitAtual == kitElenco)
                return;
            current = outfit;
            currentFashion = fashion;
            kitAtual = kitElenco;
            isPolice = policeRole;
            bool modeloCalado = body.VisualCalado(!policeRole && outfit == 0 && fashion == 0);
            int textureIndex = policeRole ? 4 : outfit % 27;
            if (lastTexture != textureIndex)
            {
                lastTexture = textureIndex;
                if (!wardrobeTextures.TryGetValue(textureIndex, out Texture2D texture))
                {
                    texture = Resources.Load<Texture2D>($"Harbor/Wardrobe/look-{textureIndex}");
                    if (texture != null)
                        wardrobeTextures[textureIndex] = texture;
                }
                body.WearTexture(texture);
            }
            bool pulseira = CostaFashion.TryGet(CostaFashion.PieceId(CostaFashion.Code(fashion, CostaFashion.Slot.Accessory)),
                out CostaFashion.Piece pulso) && pulso.City == 0;
            foreach (GameObject part in civilianDetails)
                if (part != null)
                {
                    bool replaced = part.name == "Wristwatch" && pulseira ||
                        (part == legacyVest || part.name == "Cós") && CostaFashion.Code(fashion, CostaFashion.Slot.Top) != 0 ||
                        (part.name is "Left sneaker sole" or "Right sneaker sole") &&
                        CostaFashion.Code(fashion, CostaFashion.Slot.Shoes) != 0;
                    part.SetActive(!modeloCalado && !policeRole && !replaced);
                }
            foreach (GameObject part in police)
                part.SetActive(policeRole);
            bool wearingHat = CostaFashion.Code(fashion, CostaFashion.Slot.Hat) != 0;
            for (int category = 0; category < options.Length; category++)
            {
                int selected = outfit / (category == 0 ? 27 : 81) % 3;
                if (CostaFashion.Code(fashion, category == 0 ? CostaFashion.Slot.Hat : CostaFashion.Slot.Accessory) != 0)
                    selected = 0;
                if (category == 0 && !policeRole && selected > 0)
                    wearingHat = true;
                for (int option = 0; option < options[category].Length; option++)
                {
                    GameObject detail = options[category][option];
                    bool visible = !policeRole && selected == option + 1;
                    if (detail.activeSelf != visible)
                        detail.SetActive(visible);
                }
            }
            if (hair != null)
                hair.SetActive(!modeloCalado && !policeRole && !wearingHat && CostaFashion.Code(fashion, CostaFashion.Slot.Hair) == 0);
            for (int i = 0; i < equipped.Length; i++)
            {
                if (equipped[i] != null)
                    foreach (GameObject part in equipped[i])
                        part.SetActive(false);
                equipped[i] = null;
                var slot = (CostaFashion.Slot)i;
                int code = CostaFashion.Code(fashion, slot);
                if (slot == CostaFashion.Slot.Hair && wearingHat ||
                    !CostaFashion.TryGet(CostaFashion.PieceId(code), out CostaFashion.Piece piece))
                    continue;
                List<GameObject> autoral = ModeloDoElenco(kitElenco, slot);
                if (autoral != null)
                {
                    foreach (var parte in autoral)
                        parte.SetActive(true);
                    equipped[i] = autoral;
                    continue;
                }
                if (!pieces.TryGetValue(piece.Id, out List<GameObject> model))
                    pieces.Add(piece.Id, model = BuildPiece(piece));
                Color color = CostaFashion.Tint(piece, CostaFashion.Variant(code));
                bool tintChanged = !lastTintByPiece.TryGetValue(piece.Id, out Color lastTint) || lastTint != color;
                foreach (GameObject part in model)
                {
                    if (tintChanged)
                        TintPiece(part, color);
                    part.SetActive(true);
                }
                if (tintChanged)
                    lastTintByPiece[piece.Id] = color;
                equipped[i] = model;
            }
        }

        private List<GameObject> ModeloDoElenco(int kit, CostaFashion.Slot categoria)
        {
            if (kit < 0 || kit > CostaVagasVisuais.ParceiroLocal ||
                categoria != CostaFashion.Slot.Top && categoria != CostaFashion.Slot.Hair)
                return null;
            bool local = kit == CostaVagasVisuais.ParceiroLocal;
            bool cabeca = categoria == CostaFashion.Slot.Hair;
            // Quatro cortes e quatro peças de torso compartilhados pelas 16 vagas.
            int variante = local ? 4 : cabeca ? kit & 3 : kit >> 2;
            int chave = variante + (cabeca ? 5 : 0);
            if (pecasDoElenco.TryGetValue(chave, out var pronto)) return pronto;
            string nome = cabeca ? CostaVagasVisuais.Corte(kit) : CostaVagasVisuais.Traje(kit);
            string album = cabeca ? "Moradores" : Application.isMobilePlatform ? "ElencoJogavelLeve" : "ElencoJogavel";
            var pecas = art.ConsultarAtelie(album, nome);
            if (pecas == null)
            {
                pecasDoElenco.Add(chave, null);
                return null; // Preserva as peças do guarda-roupa caso o catálogo não esteja disponível.
            }
            Color cor = cabeca ? CoresDeCabelo[variante] : CoresDeRoupa[variante];
            Transform parte = art.FixarTraje(body, cabeca ? body.Head : body.Chest, nome, pecas, cor,
                cabeca ? new Vector3(0, 1.70f, -.018f) : Vector3.zero);
            var lista = new List<GameObject>(cabeca ? 2 : 1) { parte.gameObject };
            if (cabeca && art.ConsultarAtelie("RostosJogaveis", nome) is { } detalhe)
                lista.Add(art.FixarTraje(body, body.Head, "Detalhe facial do elenco", detalhe, cor).gameObject);
            pecasDoElenco.Add(chave, lista);
            return lista;
        }

        private static readonly Color[] CoresDeRoupa =
        {
            new(.20f,.44f,.42f), new(.45f,.18f,.28f), new(.63f,.57f,.38f),
            new(.23f,.28f,.43f), new(.72f,.30f,.19f)
        };
        private static readonly Color[] CoresDeCabelo =
        {
            new(.10f,.08f,.069f), new(.24f,.15f,.089f), new(.13f,.073f,.055f),
            new(.069f,.064f,.081f), new(.23f,.127f,.075f)
        };

        private void TintPiece(GameObject model, Color color)
        {
            model.GetComponentsInChildren(includeInactive: true, tintRenderers);
            for (int i = 0; i < tintRenderers.Count; i++)
            {
                Renderer renderer = tintRenderers[i];
                Color shade = renderer.sharedMaterial.color * color;
                renderer.GetPropertyBlock(tint);
                tint.SetColor(BaseColor, shade);
                tint.SetColor(ColorProperty, shade);
                renderer.SetPropertyBlock(tint);
            }
        }

        private List<GameObject> BuildPiece(CostaFashion.Piece piece)
        {
            var model = new List<GameObject>(2);
            Color lining = new(.48f, .52f, .57f);
            Color trim = new(1f, .94f, .83f);
            int city = piece.City;
            switch (piece.Category)
            {
                case CostaFashion.Slot.Top:
                {
                    Transform torso = FashionAnchor(model, body.Chest, "Streetwear top", new(0, 1.28f, .028f));
                    float width = city >= 2 ? .412f : .382f;
                    FashionPart(torso, city == 2 ? PrimitiveType.Capsule : PrimitiveType.Sphere,
                        "Jacket body", default, new(width, city == 2 ? .223f : .435f, .274f), Color.white,
                        city == 2 ? HarborBlockout.Finish.Couro : HarborBlockout.Finish.Tecido);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (city != 0)
                            Punho(model, side > 0, true, city == 2 ? .102f : .086f,
                                city == 2 ? HarborBlockout.Finish.Couro : HarborBlockout.Finish.Tecido);
                        Transform line = FashionPart(torso, PrimitiveType.Cube, "Contrasting lapel",
                            new(side * .068f, .083f, .139f), new(city == 3 ? .052f : .028f, .16f, .016f), trim);
                        line.localRotation = Quaternion.Euler(0, side * 12f, side * -25f);
                    }
                    FashionPart(torso, PrimitiveType.Cube, city == 0 ? "Jersey stripe" : "Jacket waist band",
                        new(0, -.115f, .124f), new(width * .8f, city == 0 ? .048f : .03f, .015f), lining);
                    break;
                }
                case CostaFashion.Slot.Pants:
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Transform leg = FashionAnchor(model, side < 0 ? body.LeftThigh : body.RightThigh,
                            "Trouser leg", new(side * .10f, .77f, .008f));
                        FashionPart(leg, PrimitiveType.Capsule, "Trouser fabric", default,
                            new(city >= 2 ? .222f : .197f, .218f, .205f), Color.white,
                            city == 1 ? HarborBlockout.Finish.Tecido : HarborBlockout.Finish.Jeans);
                        Punho(model, side > 0, false, city >= 2 ? .094f : .086f,
                            city == 1 ? HarborBlockout.Finish.Tecido : HarborBlockout.Finish.Jeans);
                        FashionPart(leg, PrimitiveType.Cube, city == 1 ? "Track stripe" : "Side pocket",
                            new(side * .075f, -.028f, .043f), new(.033f, city == 1 ? .25f : .102f, .079f), trim);
                    }
                    break;
                }
                case CostaFashion.Slot.Shoes:
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Transform foot = side < 0 ? body.LeftFoot : body.RightFoot;
                        Transform shoe = FashionAnchor(model, foot, "Sneaker", Origem(foot));
                        FashionPart(shoe, PrimitiveType.Sphere, "Sneaker upper", new(0, .008f, .038f),
                            new(.132f, .087f, .247f), Color.white);
                        FashionPart(shoe, PrimitiveType.Cube, "Sneaker sole", new(0, -.036f, .040f),
                            new(.13f, city == 3 ? .059f : .033f, .254f), trim);
                    }
                    break;
                }
                case CostaFashion.Slot.Hair:
                {
                    Transform head = FashionAnchor(model, body.Head, "Styled hair", new(0, 1.72f, -.008f));
                    FashionPart(head, PrimitiveType.Sphere, "Hair base", new(0, -.019f, 0), new(.211f, .114f, .217f), lining);
                    int layers = city is 2 or 3 ? 5 : 3;
                    for (int i = 0; i < layers; i++)
                    {
                        float t = i / (layers - 1f);
                        FashionPart(head, PrimitiveType.Sphere, "Coiffure",
                            new(city == 3 ? 0 : (t - .5f) * .14f, city == 3 ? .087f : .042f, city == 3 ? (t - .5f) * .15f : .029f),
                            new(city == 3 ? .061f : .096f, city == 3 ? .175f : .087f, .084f), Color.white);
                    }
                    break;
                }
                case CostaFashion.Slot.Hat:
                {
                    Transform head = FashionAnchor(model, body.Head, "Headwear", new(0, 1.71f, 0));
                    FashionPart(head, PrimitiveType.Sphere, "Crown", new(0, .034f, 0),
                        new(.237f, city == 3 ? .053f : .124f, .241f), Color.white);
                    FashionPart(head, city == 2 ? PrimitiveType.Cylinder : PrimitiveType.Cube, "Brim",
                        new(0, 0, city == 2 ? 0 : .139f),
                        new(city >= 2 ? .335f : .198f, .022f, city == 2 ? .335f : .158f), trim);
                    break;
                }
                default:
                {
                    if (city == 0)
                    {
                        Vector3 cotovelo = Origem(body.LeftForearm), mao = Origem(body.LeftHand);
                        Transform pulso = FashionAnchor(model, body.LeftForearm, "Pulseira", Vector3.Lerp(cotovelo, mao, .84f));
                        pulso.localRotation *= Quaternion.FromToRotation(Vector3.up, mao - cotovelo);
                        for (int i = 0; i < 10; i++)
                        {
                            float a = i * (2f * Mathf.PI / 10f);
                            Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * .04f;
                            FashionPart(pulso, PrimitiveType.Sphere, "Bead", p, Vector3.one * .025f, i == 0 ? trim : Color.white);
                        }
                        break;
                    }
                    Transform accent = FashionAnchor(model, body.Chest, "Accessory", new(.06f, 1.38f, .141f));
                    if (city == 1)
                        FashionPart(accent, PrimitiveType.Capsule, "Crossbody bag", new(0, -.16f, .016f),
                            new(.238f, .105f, .107f), Color.white);
                    else
                        for (int i = 0; i < 7; i++)
                        {
                            float spread = (i - 3) * .031f;
                            FashionPart(accent, PrimitiveType.Sphere, "Bead", new(spread, spread * spread * 4f, 0),
                                Vector3.one * (city == 3 ? .043f : .028f), i == 3 ? trim : Color.white);
                        }
                    body.RegisterAttachment(accent, .46f);
                    break;
                }
            }
            return model;
        }

        private Vector3 Origem(Transform osso) => body.Rig.Origem(osso);

        private void Punho(List<GameObject> model, bool direita, bool manga, float raio, HarborBlockout.Finish material)
        {
            Transform acima = manga ? body.Braco(direita) : direita ? body.RightThigh : body.LeftThigh;
            Vector3 junta = Origem(manga ? body.Antebraco(direita) : body.Joelho(direita));
            Vector3 eixo = Origem(acima) - junta;
            Transform costura = FashionAnchor(model, acima, manga ? "Manga" : "Joelho", junta - eixo.normalized * .009f);
            costura.localRotation *= Quaternion.FromToRotation(Vector3.up, eixo);
            body.VestirDobra(art.CosturaFlexivel(costura, material), manga, direita, raio,
                manga ? eixo.magnitude + .029f : .122f);
        }

        private Transform FashionAnchor(List<GameObject> model, Transform bone, string name, Vector3 point)
        {
            Transform anchor = Attach(body, bone, name, point);
            model.Add(anchor.gameObject);
            return anchor;
        }

        private Transform FashionPart(Transform root, PrimitiveType shape, string name, Vector3 position, Vector3 scale, Color color,
            HarborBlockout.Finish finish = HarborBlockout.Finish.Standard) =>
            art.Part(root, shape, name, position, scale, color, finish: finish).transform;

        private static GameObject BuildHair(HarborBlockout art, HarborCharacter body)
        {
            Transform scalp = Attach(body, body.Head, "Sculpted hair", new Vector3(0, 1.675f, -0.008f));
            Color darkHair = new(0.11f, 0.085f, 0.072f);
            Color hairHighlight = new(0.16f, 0.125f, 0.105f);
            // Layered modern tropical fade + textured top volume
            art.Part(scalp, PrimitiveType.Sphere, "Hair base", new(0, 0.025f, -0.005f),
                new(0.214f, 0.145f, 0.224f), darkHair);
            var quiff = art.Part(scalp, PrimitiveType.Sphere, "Hair top volume", new(0, 0.068f, 0.026f),
                new(0.175f, 0.095f, 0.195f), hairHighlight).transform;
            quiff.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            art.Part(scalp, PrimitiveType.Cube, "Hair nape", new(0, -0.028f, -0.092f),
                new(0.142f, 0.082f, 0.045f), darkHair);
            var mecha = art.Part(scalp, PrimitiveType.Sphere, "Mecha lateral", new(-.037f, .060f, .064f),
                new(.093f, .058f, .122f), Color.Lerp(darkHair, hairHighlight, .65f));
            mecha.transform.localRotation = Quaternion.Euler(-13f, -25f, 0f);
            return scalp.gameObject;
        }

        private static GameObject[] BuildCivilianDetails(HarborBlockout art, HarborCharacter body,
            out GameObject vestModel, out Renderer etiqueta)
        {
            var parts = new System.Collections.Generic.List<GameObject>(5);

            // Facial eyebrows for sharper expression (stay visible in all roles)
            Transform brows = Attach(body, body.Head, "Eyebrows", new Vector3(0, 1.635f, 0.096f));
            Color browColor = new(0.12f, 0.09f, 0.075f);
            for (int side = -1; side <= 1; side += 2)
            {
                var brow = art.Part(brows, PrimitiveType.Sphere, "Sobrancelha", new(side * .036f, 0, 0),
                    new(.041f, .008f, .012f), browColor).transform;
                brow.localRotation = Quaternion.Euler(0, side * 14f, side * -5f);
            }

            // Layered open tropical overshirt / jacket + gold chain + belt
            Transform vest = Attach(body, body.Chest, "Tailored jacket details", new Vector3(0, 1.26f, 0.129f));
            vestModel = vest.gameObject;
            Color fabric = new(0.15f, 0.19f, 0.22f);
            Color seam = new(0.32f, 0.36f, 0.38f);
            Color gold = new(0.88f, 0.70f, 0.32f);
            Color leather = new(0.22f, 0.15f, 0.11f);
            art.Part(vest, PrimitiveType.Cube, "Recessed front seam", new(0, -0.055f, 0.016f),
                new(0.017f, 0.28f, 0.012f), fabric, finish: HarborBlockout.Finish.Tecido);
            art.Part(vest, PrimitiveType.Cube, "Zipper pull", new(0, 0.073f, 0.027f),
                new(0.012f, 0.026f, 0.012f), gold, finish: HarborBlockout.Finish.Metal);

            // Gold chain necklace
            var chain = art.Part(vest, PrimitiveType.Cylinder, "Gold chain", new(0, 0.176f, -0.022f),
                new(0.148f, 0.009f, 0.148f), gold, finish: HarborBlockout.Finish.Metal).transform;
            chain.localRotation = Quaternion.Euler(14f, 0f, 0f);
            var pendant = art.Part(vest, PrimitiveType.Cube, "Chain pendant", new(0, 0.132f, 0.038f),
                new(0.018f, 0.024f, 0.009f), gold, finish: HarborBlockout.Finish.Metal).transform;
            body.RegisterAttachment(pendant, 0.45f);

            // O cinto acompanha a bacia e não o giro alto do peito. Mantemos
            // o mesmo lugar em repouso e o mesmo controle de visibilidade.
            Transform cintura = Attach(body, body.Rig["hips"], "Cós", new(0, 1.005f, .007f));
            parts.Add(cintura.gameObject);
            art.Part(cintura, PrimitiveType.Cube, "Belt strap", Vector3.zero,
                new(0.335f, 0.044f, 0.235f), leather);
            art.Part(cintura, PrimitiveType.Cube, "Belt buckle", new(0, 0, .124f),
                new(0.054f, 0.046f, 0.020f), gold, finish: HarborBlockout.Finish.Metal);

            for (int side = -1; side <= 1; side += 2)
            {
                var collar = art.Part(vest, PrimitiveType.Cube, "Collar facing",
                    new(side * 0.062f, 0.168f, 0.008f), new(0.052f, 0.105f, 0.028f), fabric,
                    finish: HarborBlockout.Finish.Tecido).transform;
                collar.localRotation = Quaternion.Euler(0, side * 11, side * -26);
                body.RegisterAttachment(collar, 0.22f);
                var lapel = art.Part(vest, PrimitiveType.Cube, "Jacket lapel",
                    new(side * 0.072f, 0.055f, 0.014f), new(0.044f, 0.13f, 0.018f), seam).transform;
                lapel.localRotation = Quaternion.Euler(0, side * 8, side * 12);
                var pocket = art.Part(vest, PrimitiveType.Cube, "Pocket welt",
                    new(side * 0.105f, -0.098f, 0.008f), new(0.082f, 0.020f, 0.020f), seam).transform;
                pocket.localRotation = Quaternion.Euler(0, side * 11, side * 15);
                art.Part(vest, PrimitiveType.Cube, "Pocket button",
                    new(side * 0.105f, -0.086f, 0.020f), new(0.012f, 0.012f, 0.008f), gold, finish: HarborBlockout.Finish.Metal);
            }

            etiqueta = art.Part(vest, PrimitiveType.Cube, "Etiqueta de tecido da jaqueta",
                new(-.109f, -.134f, .019f), new(.037f, .020f, .008f), Color.white,
                finish: HarborBlockout.Finish.Tecido).GetComponent<Renderer>();
            parts.Add(vest.gameObject);

            // Wristwatch on left forearm/wrist
            if (body.LeftForearm != null && body.LeftHand != null)
            {
                Vector3 cotovelo = body.Rig.Origem(body.LeftForearm);
                Vector3 mao = body.Rig.Origem(body.LeftHand);
                Vector3 eixo = (mao - cotovelo).normalized;
                Transform watch = Attach(body, body.LeftForearm, "Wristwatch", Vector3.Lerp(cotovelo, mao, .84f));
                watch.localRotation *= Quaternion.LookRotation(Vector3.ProjectOnPlane(-Vector3.right, eixo), eixo);
                art.Part(watch, PrimitiveType.Cylinder, "Watch band", Vector3.zero,
                    new(0.076f, 0.016f, 0.076f), gold, finish: HarborBlockout.Finish.Metal);
                art.Part(watch, PrimitiveType.Cylinder, "Watch dial", new(0, 0, .037f),
                    new(.042f, .006f, .042f), new Color(.07f, .14f, .18f), finish: HarborBlockout.Finish.Glass)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                parts.Add(watch.gameObject);
            }

            // Clean coastal white sneaker soles on both feet
            Color sneakerSole = new(0.94f, 0.92f, 0.88f);
            foreach (Transform foot in new[] { body.LeftFoot, body.RightFoot })
            {
                if (foot == null)
                    continue;
                string name = foot == body.LeftFoot ? "Left sneaker sole" : "Right sneaker sole";
                Transform anchor = Attach(body, foot, name + " anchor", body.Rig.Origem(foot));
                parts.Add(art.Part(anchor, PrimitiveType.Cube, name, new(0, -0.032f, 0.035f),
                    new(0.105f, 0.030f, 0.245f), sneakerSole));
            }

            return parts.ToArray();
        }

        private static GameObject[] BuildHats(HarborBlockout art, HarborCharacter body)
        {
            Transform cap = Attach(body, body.Head, "Tropical cap", new Vector3(0, 1.68f, 0));
            Color teal = new(0.12f, 0.44f, 0.48f);
            Color cream = new(0.94f, 0.90f, 0.82f);
            Color coral = new(0.90f, 0.42f, 0.36f);
            art.Part(cap, PrimitiveType.Sphere, "Cap crown", new(0, 0.046f, 0.012f), new(0.228f, 0.130f, 0.236f), teal);
            art.Part(cap, PrimitiveType.Cube, "Cap visor", new(0, 0.014f, 0.138f), new(0.180f, 0.018f, 0.138f), coral);
            art.Part(cap, PrimitiveType.Cube, "Cap emblem", new(0, 0.056f, 0.118f), new(0.052f, 0.036f, 0.014f), cream);

            Transform hat = Attach(body, body.Head, "Coastal bucket hat", new Vector3(0, 1.70f, 0.004f));
            art.Part(hat, PrimitiveType.Sphere, "Bucket crown", new(0, 0.044f, 0), new(0.226f, 0.142f, 0.230f), cream);
            art.Part(hat, PrimitiveType.Cylinder, "Bucket band", new(0, 0.014f, 0), new(0.224f, 0.018f, 0.226f), teal);
            art.Part(hat, PrimitiveType.Cylinder, "Bucket brim", new(0, -0.006f, 0), new(0.315f, 0.014f, 0.315f), cream);
            return new[] { cap.gameObject, hat.gameObject };
        }

        private static GameObject[] BuildAccessories(HarborBlockout art, HarborCharacter body)
        {
            Transform visor = Attach(body, body.Head, "Aviator glasses", new Vector3(0, 1.615f, 0.102f));
            Color lensTint = new(0.08f, 0.14f, 0.18f);
            Color gold = new(0.88f, 0.70f, 0.32f);
            for (int side = -1; side <= 1; side += 2)
            {
                art.Part(visor, PrimitiveType.Cube, "Lens", new(side * 0.052f, -0.003f, 0),
                    new(0.078f, 0.040f, 0.010f), lensTint, finish: HarborBlockout.Finish.Glass);
                art.Part(visor, PrimitiveType.Cube, "Rim", new(side * 0.052f, 0.019f, 0),
                    new(0.082f, 0.007f, 0.012f), gold, finish: HarborBlockout.Finish.Metal);
                art.Part(visor, PrimitiveType.Cube, "Temple arm", new(side * 0.095f, 0.006f, -0.065f),
                    new(0.008f, 0.009f, 0.135f), gold, finish: HarborBlockout.Finish.Metal);
            }
            art.Part(visor, PrimitiveType.Cube, "Bridge", new(0, 0.012f, 0), new(0.044f, 0.008f, 0.010f), gold, finish: HarborBlockout.Finish.Metal);

            Transform pouch = Attach(body, body.Chest, "Sling bag", new Vector3(0.17f, 1.20f, 0.12f));
            art.Part(pouch, PrimitiveType.Capsule, "Sling case", new(0, -0.009f, 0.02f),
                new(0.215f, 0.135f, 0.12f), new Color(0.20f, 0.24f, 0.26f));
            art.Part(pouch, PrimitiveType.Cube, "Sling zip", new(0, 0.025f, 0.082f),
                new(0.145f, 0.014f, 0.012f), gold, finish: HarborBlockout.Finish.Metal);
            body.RegisterAttachment(pouch, 0.8f);
            Transform strap = art.Part(pouch, PrimitiveType.Cube, "Sling strap", new(-0.142f, 0.12f, 0),
                new(0.044f, 0.36f, 0.022f), new Color(0.12f, 0.14f, 0.16f)).transform;
            strap.localRotation = Quaternion.Euler(0, 0, 44);
            return new[] { visor.gameObject, pouch.gameObject };
        }

        private static Transform Attach(HarborCharacter body, Transform bone, string name, Vector3 point)
        {
            Transform anchor = new GameObject(name).transform;
            body.Rig.Fixar(anchor, bone, point);
            return anchor;
        }
    }
}
