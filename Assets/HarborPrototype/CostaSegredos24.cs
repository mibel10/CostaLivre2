using UnityEngine;

namespace CostaLivre
{
    // Índices permanentes 0..19: não reordenar, são identificadores dos saves.
    // A máscara destes achados é independente das 12 relíquias preexistentes.
    internal static class CostaSegredos24
    {
        internal readonly struct Segredo
        {
            internal readonly Vector3 Posicao;
            internal readonly string NomePt, NomeEn, PistaPt, PistaEn;
            internal readonly int Premio, Veiculo;
            internal Segredo(float x, float y, float z, string pt, string en,
                string pistaPt, string pistaEn, int premio, int veiculo = -1)
            {
                Posicao = new Vector3(x,y,z);
                NomePt = pt; NomeEn = en; PistaPt = pistaPt; PistaEn = pistaEn;
                Premio = premio; Veiculo = veiculo;
            }
        }

        // Metadados são dicas, não GPS. Não revelar coordenadas antes da descoberta.
        internal static readonly Segredo[] Todos =
        {
            // Três chaves de modelos que já existem no catálogo; nunca veículos novos.
            new(-97,0, 8, "Chave da Maré", "Tide Key",
                "Quem sobe o morro passa sob o seu nome.", "The hill announces its name to everyone climbing it.", 2500, 16),
            new(20.25f,0,313.7f, "Chave do Entreposto", "Warehouse Key",
                "O pátio de carga guarda mais do que encomendas.", "The loading yard keeps more than parcels.", 2500, 21),
            new(19.85f,0,770.2f, "Chave do Nácar", "Nacre Key",
                "A entrada do resort mira o jardim e o mar.", "The resort entrance faces the garden and the sea.", 2500, 27),

            // Santa Luz: 5 novos pontos (inclui a chave).
            new(-115f,0,-8.3f, "Fotografia da Quadra", "Court Photograph",
                "Perto da arquibancada, a torcida guardou uma lembrança.", "A supporter left a keepsake near the stands.", 750),
            new(-49f,0,25f, "Bilhete da Primeira Viagem", "First Trip Ticket",
                "Procure onde a cidade começa a encontrar o cais.", "Look where the city first meets the quay.", 650),
            new(10f,0,79f, "Peça de Azulejo", "Tile Fragment",
                "Uma peça azul descansa perto da avenida.", "A blue fragment rests close to the avenue.", 700),
            new(-149f,0,129f, "Rastro da Rua Oeste", "West Street Trace",
                "A oeste da cidade, a última calçada tem uma marca.", "At the city's western edge the last sidewalk holds a mark.", 800),

            // Calado: praça e bordas da avenida, fora das pegadas dos prédios.
            new(5f,0,248f, "Mapa de Embarque", "Departure Map",
                "Uma praça perto do cais foi desenhada num papel antigo.", "An old paper sketches the plaza by the quay.", 800),
            new(29f,0,254f, "Selo da Feira", "Market Stamp",
                "A feira se lembra de quem caminha pelo lado leste.", "The market remembers walkers on its eastern side.", 700),
            new(-57f,0,247f, "Placa de Ferro", "Iron Plaque",
                "Antes do mercado, procure à sombra da rua sul.", "Before the market, search along the southern street.", 750),
            new(42f,0,302f, "Bilhete de Carga", "Freight Slip",
                "A trilha do leste conduz à área de carga.", "The eastern path leads to the freight yard.", 850),

            // Vértice: corredores abertos e calçadas do eixo; nunca dentro de torres.
            new(4f,0,470f, "Passe da Galeria", "Gallery Pass",
                "No corredor entre as torres o chão aponta o caminho.", "Between the towers, the ground marks the way.", 900),
            new(21f,0,443f, "Esboço do Circuito", "Circuit Sketch",
                "O pátio do sul guarda o desenho de um marco.", "The southern courtyard holds a landmark sketch.", 950),
            new(-64f,0,477f, "Cartão Perfurado", "Punch Card",
                "Atravesse a avenida e procure na calçada sul.", "Cross the avenue and search the southern sidewalk.", 750),
            new(-89f,0,512f, "Negativo de Vértice", "Vértice Negative",
                "Um negativo foi esquecido no lado norte da avenida.", "A negative was left on the avenue's northern side.", 800),
            new(36f,0,513f, "Chave de Luz", "Light Key",
                "Leste da avenida: o chão revela um pequeno brilho.", "East of the avenue, a small glint lies near the ground.", 850),

            // Costa Rosa: acessos ao resort e rua; não colocar dentro do espelho d'água.
            new(25f,0,767.2f, "Postal de Nácar", "Nacre Postcard",
                "A entrada sul do Nácar tem história para contar.", "Nacre's southern entrance has a story to tell.", 950),
            new(38f,0,776f, "Moeda do Jardim", "Garden Coin",
                "A passagem do parque e do resort tem uma curva discreta.", "The park's passage to the resort bends quietly.", 900),
            new(-58f,0,704f, "Pulseira Neon", "Neon Wristband",
                "O lado sul da avenida ainda lembra a última festa.", "The avenue's southern side remembers the last party.", 800),
            new(32f,0,739f, "Ficha da Orla", "Waterfront Token",
                "A luz de Costa Rosa muda de cor no lado leste.", "Costa Rosa changes color on its eastern side.", 750)
        };

        // Chama uma vez por ponto no carregamento, depois use SetActive(false)
        // quando o ledger confirmar a descoberta. Sem luz, partículas ou collider.
        internal static GameObject CriarVisual(HarborBlockout art, Transform parent, int indice)
        {
            Segredo segredo = Todos[indice];
            var root = new GameObject("Achado Costeiro " + (indice + 1));
            root.transform.SetParent(parent, false);
            root.transform.position = segredo.Posicao;
            Color caixa = (indice % 4) switch
            {
                0 => new Color(.15f,.31f,.33f),
                1 => new Color(.45f,.27f,.16f),
                2 => new Color(.28f,.30f,.40f),
                _ => new Color(.36f,.24f,.25f)
            };
            var metal = new Color(.86f,.68f,.37f);
            var baseVisual = art.Part(root.transform, PrimitiveType.Cube, "Caixa de lembranças", new Vector3(0,.13f,0),
                new Vector3(.50f,.26f,.34f), caixa);
            var tampaVisual = art.Part(root.transform, PrimitiveType.Cube, "Tampa", new Vector3(0,.275f,0),
                new Vector3(.52f,.045f,.36f), caixa);
            var fechoVisual = art.Part(root.transform, PrimitiveType.Cube, "Fecho", new Vector3(0,.20f,.173f),
                new Vector3(.10f,.105f,.018f), metal, finish: HarborBlockout.Finish.Metal);
            foreach (var part in new[] { baseVisual, tampaVisual, fechoVisual })
            {
                var renderer = part.GetComponent<Renderer>();
                if (renderer != null)
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }
    }
}
