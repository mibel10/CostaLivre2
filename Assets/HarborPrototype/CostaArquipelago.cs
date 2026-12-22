using System;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaArquipelago
    {
        internal const float SulDaMarina = 55.6f, NorteDaMarina = 60.4f;
        internal static readonly Vector3 Porto = new(85.5f, .08f, 58f);
        internal static readonly Vector3 Atracadouro = new(136.1f, .08f, 62f);
        internal static readonly Vector3 Vila = new(155f, 0f, 62f);
        internal static readonly Rect Ilha = new(143f, 49f, 36f, 31f);
        internal static readonly Rect Passarela = new(134.7f, 59.6f, 9.3f, 4.8f);
        internal static readonly Rect PierDaMarina = new(77f, 55.6f, 10f, 4.8f);
        internal static readonly Vector3 AmarraDaMarina = new(89.6f, -.25f, 58f);
        internal static readonly Vector3 AmarraDaIlha = new(132.1f, -.25f, 62f);
        private static readonly Rect AguaNavegavel = Rect.MinMaxRect(89f, 42f, 133f, 77f);
        internal static readonly Color Azul = new(.27f, .83f, .91f);

        [Serializable]
        internal sealed class Barco
        {
            public Vector3 pos = AmarraDaMarina;
            public float rumo = 90f, velocidade;
            public int piloto, passageiro;
            public bool destinoIlha = true;

            internal bool ABordo(int id) => id > 0 && (piloto == id || passageiro == id);

            internal Vector3 Assento(int id) => pos + Vector3.up * .52f +
                Quaternion.Euler(0, rumo, 0) * new Vector3(0, 0, piloto == id ? .55f : -.78f);
        }

        internal static bool Terra(Vector3 pos)
        {
            var plano = new Vector2(pos.x, pos.z);
            return Ilha.Contains(plano) || Passarela.Contains(plano) || PierDaMarina.Contains(plano);
        }

        internal static Vector3 CaisMaisProximo(Vector3 ponto) =>
            (ponto - AmarraDaMarina).sqrMagnitude <= (ponto - AmarraDaIlha).sqrMagnitude ? Porto : Atracadouro;

        private static Vector3 Amarra(Vector3 cais) => cais == Porto ? AmarraDaMarina : AmarraDaIlha;

        internal enum EstadoDaAtracacao { Longe, Reduzir, Atracado }

        internal static EstadoDaAtracacao EstadoNoCais(Barco barco, out Vector3 cais)
        {
            cais = CaisMaisProximo(barco.pos);
            if (!CostaJobs.Near(barco.pos, Amarra(cais), 2.2f))
                return EstadoDaAtracacao.Longe;
            return Mathf.Abs(barco.velocidade) <= 1.15f
                ? EstadoDaAtracacao.Atracado : EstadoDaAtracacao.Reduzir;
        }

        internal static bool Atracado(Barco barco, out Vector3 cais)
        {
            cais = CaisMaisProximo(barco.pos);
            return Mathf.Abs(barco.velocidade) <= 1.15f && CostaJobs.Near(barco.pos, Amarra(cais), 2.2f);
        }

        internal static bool Embarcar(Barco barco, int id, Vector3 pe)
        {
            Vector3 cais = CaisMaisProximo(pe);
            if (id <= 0 || barco.ABordo(id) || barco.piloto != 0 && barco.passageiro != 0 ||
                Mathf.Abs(pe.y - cais.y) > .8f || !CostaJobs.Near(pe, cais, 2.45f) ||
                barco.piloto != 0 && (!Atracado(barco, out Vector3 amarrado) || amarrado != cais))
                return false;
            barco.pos = Amarra(cais);
            barco.velocidade = 0;
            if (barco.piloto == 0)
            {
                barco.piloto = id;
                barco.destinoIlha = cais == Porto;
            }
            else
                barco.passageiro = id;
            return true;
        }

        internal static void Liberar(Barco barco, int id)
        {
            if (id == barco.piloto)
            {
                barco.piloto = barco.passageiro;
                barco.passageiro = 0;
            }
            else if (id == barco.passageiro)
                barco.passageiro = 0;
            if (barco.piloto == 0)
            {
                Vector3 cais = CaisMaisProximo(barco.pos);
                barco.pos = Amarra(cais);
                barco.velocidade = 0;
            }
        }

        internal static void Navegar(Barco barco, float acelerador, float leme, float dt)
        {
            float alvo = acelerador >= 0 ? Mathf.Clamp01(acelerador) * 8f : Mathf.Clamp(acelerador, -1f, 0f) * 3.7f;
            barco.velocidade = Mathf.MoveTowards(barco.velocidade, alvo, dt * (Mathf.Abs(acelerador) < .04f ? 4.8f : 3.6f));
            barco.rumo = Mathf.Repeat(barco.rumo + Mathf.Clamp(leme, -1, 1) *
                (Mathf.Abs(barco.velocidade) > .6f ? 69f : 90f) * dt, 360f);
            Vector3 pos = barco.pos + Quaternion.Euler(0, barco.rumo, 0) * Vector3.forward * (barco.velocidade * dt);
            float x = Mathf.Clamp(pos.x, AguaNavegavel.xMin, AguaNavegavel.xMax);
            float z = Mathf.Clamp(pos.z, AguaNavegavel.yMin, AguaNavegavel.yMax);
            if (x != pos.x || z != pos.z)
                barco.velocidade = 0f;
            barco.pos = new Vector3(x, AmarraDaMarina.y, z);
        }

        internal static bool PosicaoValida(Vector3 pos) => pos.x >= AguaNavegavel.xMin && pos.x <= AguaNavegavel.xMax &&
            pos.z >= AguaNavegavel.yMin && pos.z <= AguaNavegavel.yMax && Mathf.Abs(pos.y - AmarraDaMarina.y) < .1f;

        internal static Transform Construir(HarborBlockout arte, Transform pai, CostaAderecosVivos aderecos)
        {
            Color areia = new(.77f, .70f, .52f), madeira = new(.47f, .33f, .23f);
            Color pedra = new(.49f, .49f, .42f), telha = new(.55f, .23f, .17f);
            Piso("Cais da marina", PierDaMarina, .08f, madeira, CostaAcousticScene.Floor.Wood);
            Piso("Atracadouro da ilha", Passarela, .08f, madeira, CostaAcousticScene.Floor.Wood);
            Piso("Terreno da Ilha das Garças", Ilha, 0f, areia, CostaAcousticScene.Floor.Sand);
            foreach (Rect cais in new[] { PierDaMarina, Passarela })
            {
                Mureta(cais.xMin == PierDaMarina.xMin ? cais.xMax : cais.xMin, cais.center.y, .20f, cais.height);
                Mureta(cais.center.x, cais.yMin, cais.width, .20f);
                Mureta(cais.center.x, cais.yMax, cais.width, .20f);
            }
            Mureta(Ilha.center.x, Ilha.yMin, Ilha.width, .25f);
            Mureta(Ilha.center.x, Ilha.yMax, Ilha.width, .25f);
            Mureta(Ilha.xMax, Ilha.center.y, .25f, Ilha.height);
            Mureta(Ilha.xMin, (Ilha.yMin + Passarela.yMin) * .5f, .25f, Passarela.yMin - Ilha.yMin);
            Mureta(Ilha.xMin, (Ilha.yMax + Passarela.yMax) * .5f, .25f, Ilha.yMax - Passarela.yMax);
            var caminho = arte.Box("Caminho da vila", new(153, .011f, 62), new(19, .022f, 2.9f), pedra, bake: false);
            arte.MarkFootFloor(caminho, CostaAcousticScene.Floor.Stone);
            var raso = arte.Box("Poça salgada", new(146.5f, .018f, 72f), new(3.9f, .036f, 4.3f),
                new Color(.29f, .63f, .67f, .65f), finish: HarborBlockout.Finish.VidroTransparente, bake: false);
            arte.MarkFootFloor(raso, CostaAcousticScene.Floor.Water);
            arte.Sign("MARINA DE SANTA LUZ", Porto + new Vector3(-2f, 1.8f, 1.9f), .17f, Azul);
            arte.Sign("ILHA DAS GARÇAS", Vila + new Vector3(-6f, 1.9f, 2f), .17f, Azul);
            for (int i = 1; i <= 3; i++)
            {
                Vector3 ponto = Vector3.Lerp(AmarraDaMarina, AmarraDaIlha, i * .25f);
                var vermelha = arte.Box("Boia vermelha", ponto + new Vector3(0, .14f, -3f), new Vector3(.38f, .57f, .38f),
                    new Color(.83f, .29f, .18f), bake: false);
                var verde = arte.Box("Boia verde", ponto + new Vector3(0, .14f, 3f), new Vector3(.38f, .57f, .38f),
                    new Color(.28f, .67f, .42f), bake: false);
                arte.Acoustics.MarcarFonte(CostaSinteseDaOrla.Timbre.Boia, vermelha.transform.position);
                arte.Acoustics.MarcarFonte(CostaSinteseDaOrla.Timbre.Boia, verde.transform.position);
                aderecos.Adicionar(vermelha, CostaAderecosVivos.Tipo.Boia);
                aderecos.Adicionar(verde, CostaAderecosVivos.Tipo.Boia);
            }
            for (int i = 0; i < 5; i++)
            {
                float x = 151f + i % 3 * 7.1f;
                float z = i < 3 ? 69f : 55f;
                Color parede = Color.Lerp(new Color(.88f, .72f, .47f), new Color(.42f, .72f, .66f), (i % 3) * .5f);
                arte.Box("Casa da vila", new(x, 1.55f, z), new(5.1f, 3.10f, 4.5f), parede, true, "Concrete");
                // Beiral maior para a porta e cumeeira mais alta na casa central.
                float frente = i < 3 ? -1f : 1f;
                bool central = i % 3 == 1;
                float alturaDoTelhado = central ? .51f : .39f;
                arte.Box("Telhado da vila", new(x, 3.084f + alturaDoTelhado * .5f, z + frente * .14f),
                    new(5.58f, alturaDoTelhado, central ? 5.40f : 5.18f), telha);
                arte.MontarNaRua("CidadeOrla", "Vila", new Vector3(x, 0, z), i % 2 == 0 ? telha : madeira, i >= 3);
                arte.Box("Porta da vila", new(x, 1.01f, z + (i < 3 ? -2.27f : 2.27f)),
                    new(.84f, 2.02f, .10f), madeira);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = 148f + i * 7.5f;
                arte.Box("Jardim da vila", new(x, .20f, 76), new(2.2f, .4f, 1.15f), pedra);
                for (int folha = -1; folha <= 1; folha++)
                {
                    var grupo = arte.Box("Folhas costeiras", new(x + folha * .48f, .48f, 76), new(.67f, .27f, .83f),
                        new Color(.28f, .46f, .29f), bake: false);
                    grupo.transform.localRotation = Quaternion.Euler(0, folha * 22f, folha * 13f);
                    aderecos.Adicionar(grupo, CostaAderecosVivos.Tipo.Folha);
                }
            }
            var lancha = new GameObject("Lancha da travessia").transform;
            lancha.SetParent(pai, false);
            if (arte.ExporAtelie(lancha, HarborBlockout.AlbumBaia, "Travessia", Azul)) return lancha;
            arte.FinishedModel(lancha, "Casco da lancha", Azul, HarborBlockout.Finish.Paint,
                new(-2.14f, .94f, -.16f, .45f), new(-1.69f, 1.02f, -.26f, .48f),
                new(.88f, .99f, -.22f, .50f), new(1.80f, .68f, -.12f, .59f), new(2.40f, .14f, .18f, .67f));
            arte.Part(lancha, PrimitiveType.Cube, "Convés", new Vector3(0, .50f, -.50f), new Vector3(1.68f, .08f, 2.70f), areia);
            arte.Part(lancha, PrimitiveType.Cube, "Console de bordo", new Vector3(0, .87f, .97f), new Vector3(.65f, .68f, .34f), pedra);
            arte.Part(lancha, PrimitiveType.Cube, "Banco", new Vector3(0, .71f, -.18f), new Vector3(.99f, .31f, .44f), madeira);
            return lancha;

            void Piso(string nome, Rect area, float altura, Color cor, CostaAcousticScene.Floor som)
            {
                // O cais usa as réguas métricas de madeira já presentes na orla.
                string superficie = som == CostaAcousticScene.Floor.Wood ? "CaisMadeira" : "Concrete";
                var piso = arte.Box(nome, new Vector3(area.center.x, altura - .54f, area.center.y),
                    new Vector3(area.width, 1.08f, area.height), cor, true, superficie);
                arte.MarkFootFloor(piso, som);
            }

            void Mureta(float x, float z, float largura, float fundo)
            {
                var limite = arte.Box("Guarda-corpo costeiro", new Vector3(x, 1.24f, z),
                    new Vector3(largura, 2.48f, fundo), pedra, solid: true, bake: false);
                limite.GetComponent<Renderer>().enabled = false;
                arte.AddNavigationBox(limite.transform.position, limite.transform.rotation, new(largura, 2.48f, fundo));
                // A barreira invisível acima mantém a física original, independente da travessa.
                if (arte.Talha("Guarda de madeira", PrimitiveType.Cube, new Vector3(largura, .95f, fundo)) == null)
                    arte.Box("Corrimão do cais", new Vector3(x, .89f, z),
                        new Vector3(largura, .12f, fundo), madeira, bake: false);
                else
                    arte.Box("Guarda de madeira", new Vector3(x, .475f, z),
                        new Vector3(largura, .95f, fundo), madeira, bake: false);
            }
        }
    }
}
