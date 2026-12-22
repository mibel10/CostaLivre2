using System.Collections.Generic;
using UnityEngine;
using Floor = CostaLivre.CostaAcousticScene.Floor;
using Perfil = CostaLivre.HarborBlockout.PerfilLitoral;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // Não usar o eixo do parkour, que fica ao sul das respectivas avenidas.
        // A faixa começa além das fachadas (x=33,5) e termina antes da mureta (x=50).
        internal static Rect ParqueRegional(int indice) => new(36f,Districts[indice].Center+10f,13f,48f);
        internal static Vector3 EntradaDoParque(int indice) => new(42.5f,0,ParqueRegional(indice).yMin+3);

        private IEnumerable<float> MontarParqueRegional(int indice)
        {
            bool bosque = indice == 1;
            Rect area = ParqueRegional(indice);
            float x = area.center.x, z = area.yMin;
            Color cor = bosque ? Brisa : NeonPink;
            Color relva = bosque ? new(.29f,.48f,.29f) : new(.39f,.54f,.31f);
            // A via central comporta dois pedestres; a alameda lateral retorna
            // pelas duas travessas, sem beco sem saída atrás dos equipamentos.
            for (int i=0; i<3; i++)
                art.MarkFootFloor(art.Box("Gramado costeiro",new(x,.011f,z+8f+i*16),
                    new(area.width,.022f,16),relva),Floor.Grass);
            Caminho(x,z+24,2.68f,48);
            Caminho(x+4.64f,z+24,1.86f,38);
            Caminho(x+3.455f,z+4,4.23f,2);
            Caminho(x+3.455f,z+44,4.23f,2);
            Caminho(x-3.62f,z+25,4.56f,3.8f);
            yield return .2f;

            for(int lado=-1;lado<=1;lado+=2)
            {
                Vector3 pe = new(x+lado*2.42f,0,z+1.6f);
                art.Box("Pé da pérgula",pe+Vector3.up*1.67f,new(.23f,3.34f,.23f),Argila,true);
                art.BatchDecoration(pe+Vector3.up*3.4f,new(.26f,.22f,2.08f),Pavement);
            }
            art.BatchDecoration(new(x,3.04f,z+1.45f),new(4.86f,.62f,.16f),Marinho);
            art.Sign(bosque ? "BOSQUE DA BRISA" : "PARQUE DAS FITAS",new(x,3.04f,z+1.35f),.163f,LinenSign);
            for (int i=0;i<5;i++)
                art.BatchDecoration(new(x,3.6f,z+.74f+i*.42f),new(5.7f,.2f,.21f),i==0?cor:Argila);
            for (int i=0;i<3;i++)
            {
                Vector3 banco = new(x-2.15f,0,z+8+i*13);
                art.ImprimirRua(HarborBlockout.Marca.Contato, banco, .96f, 2.76f);
                art.Box("Banco da alameda",banco+Vector3.up*.22f,new(.62f,.44f,2.32f),Stone,true);
                art.BatchDecoration(banco+Vector3.up*.46f,new(.69f,.058f,2.36f),Argila);
                art.BatchDecoration(banco+new Vector3(-.272f,.67f,0),new(.094f,.48f,2.33f),cor);
            }
            yield return .48f;
            if (bosque)
            {
                // Galeria botânica vazada: canteiros largos sob uma treliça,
                // cabeça livre a 3,2 m; a sombra desenhada está fora da passagem.
                for (int lado=-1; lado<=1; lado+=2)
                {
                    float apoio = x+lado*1.9f;
                    for (int i=0; i<=2; i++)
                        art.Box("Coluna do bosque",new(apoio,1.6f,z+12+4*i),
                            new(.18f,3.2f,.18f),Argila,true);
                    art.BatchDecoration(new(apoio,3.31f,z+16),new(.26f,.22f,8.94f),Brisa);
                }
                for (int i=0;i<11;i++)
                    art.BatchDecoration(new(x,3.51f,z+11.85f+i*.83f),new(4.52f,.18f,.26f),Pavement);
            }
            else
            {
                // Arcos de fitas com perfis em onda, projetados só acima de 3 m.
                // A mesma travessia livre de 3,4 m nos dois perfis.
                for (int i=0; i<6; i++)
                {
                    float linha = z+12f+2.13f*i;
                    Color fita = (i%3) switch { 0 => NeonPink, 1 => Turquoise, _ => NeonGold };
                    float crista = Mathf.Sin(i * (Mathf.PI / 5f));
                    float deriva = (i % 2 == 0 ? -1f : 1f) * (.24f + .66f * crista);
                    Vector3 alto = new(x + deriva, 3.86f + 1.01f * crista, linha);
                    for(int lado=-1;lado<=1;lado+=2)
                    {
                        Vector3 pe = new(x+lado*1.9f,0,linha);
                        art.Box("Arco das fitas",pe+Vector3.up*1.57f,new(.16f,3.14f,.22f),fita,true);
                        art.TravessaLitoral(pe+Vector3.up*3.08f,alto,.29f,.19f,fita);
                    }
                }
            }
            yield return .73f;
            // Área de encontro ao fundo, visível pelas duas alamedas.
            art.FusteLitoral(new(x,.021f,z+40),3.3f,.032f,Stone);
            // O bosque emoldura os quatro sinos do carrilhão sem tocar nas
            // bases. No Parque das Fitas, duas curvas opostas dão outro
            // desenho ao piso. Os mesmos doze discos entram no lote cênico.
            for (int i=0;i<12;i++)
            {
                float t, distancia, raio;
                if (bosque)
                {
                    int ponta = i % 3;
                    t = (i / 3) * Mathf.PI * .5f + (ponta - 1) * .20f;
                    distancia = ponta == 1 ? 2.94f : 2.78f;
                    raio = ponta == 1 ? .18f : .14f;
                }
                else
                {
                    int trecho = i % 6;
                    t = trecho * .36f + (i / 6) * Mathf.PI;
                    distancia = 1.08f + trecho * .32f;
                    raio = .13f + trecho * .012f;
                }
                art.FusteLitoral(new(x+distancia*Mathf.Cos(t),.053f,z+40+distancia*Mathf.Sin(t)),raio,.006f,cor);
            }
            yield return .81f;
            ArborizarParque(area,bosque);
            yield return .95f;
            MarcoDoParque(area,bosque);
            yield return 1f;

            void Caminho(float px,float pz,float largura,float fundo)
            {
                var via = art.Box("Alameda de pedestres",new(px,.031f,pz),
                    new(largura,.018f,fundo),Pavement, surface:"ExposedPaving", tiling:new(largura*.5f,fundo*.5f));
                art.MarkFootFloor(via,Floor.Stone);
            }
        }
    }
}
