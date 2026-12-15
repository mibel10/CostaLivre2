using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;
using Sala = CostaLivre.CostaOrlaPorto.Sala;
using Peca = CostaLivre.CostaOrlaPorto.Peca;

namespace CostaLivre
{
    internal static class CostaEnderecos
    {
        internal static readonly CostaLugares.Posto[] Postos =
        {
            new(CostaCity.Districts[0].Center), new(CostaCity.Districts[1].Center), new(CostaCity.Districts[2].Center)
        };

    }

    internal sealed partial class CostaCity
    {
        // As salas atravessáveis usam a mesma planta da sede da orla. A
        // estrutura participa do bake de navegação; o miolo visual vai no lote.
        private void AbrirEspaco(Sala s, string nome, Color parede, Color acento,
            int abre = 0, int fecha = 0)
        {
            foreach (var p in s.Volumes)
            {
                Color cor = p.Uso switch
                {
                    Peca.Piso => Pavement, Peca.Parede => parede, Peca.Teto => Stone,
                    Peca.Banco => acento, Peca.Estante => Marinho, _ => Argila
                };
                string material = p.Uso switch
                {
                    Peca.Piso => "LadrilhoInterno", Peca.Parede or Peca.Teto => "Concrete",
                    Peca.Banco or Peca.Balcao => "CaisMadeira", _ => null
                };
                var caixa = art.Box(nome + " · " + p.Uso, new(p.X,p.Y,p.Z), new(p.L,p.A,p.P),
                    cor, true, material, Vector2.one);
                if (p.Uso == Peca.Piso) art.MarkFootFloor(caixa,Piso.Stone);
            }
            var area = new Bounds(new(s.X, s.A*.5f, s.Z), new(s.L,s.A,s.P));
            art.MarcarAbrigo(new(s.X,s.A,s.Z),s.L,s.P);
            art.Acoustics.AddRoom(area, Piso.Stone, new Vector3(s.Sul.X,0,s.Frente),s.LarguraPorta);
            VenueLighting.Add(root,area,new(1f,.81f,.60f),acento,2.35f,abre,fecha);
        }

        private void MontarPosto(int regiao, float altura)
        {
            Sala s = CostaEnderecos.Postos[regiao].Sala;
            string faixa = regiao switch { 0 => "CAFÉ DO CAIS", 1 => "MAPOTECA", _ => "ESTÚDIO LUZ" };
            Color tinta = Districts[regiao].Accent;
            AbrirEspaco(s,faixa,Stone,tinta);
            Footprints.Add(new Rect(s.X-s.L*.5f,s.Frente,s.L,s.P));
            // O antigo quarteirão maciço preserva a altura e a linha de telhado.
            art.Box("Pavimentos sobre a sala",new(s.X,(s.A+altura)*.5f,s.Z),
                new(s.L,altura-s.A,s.P),Stone,true,"Concrete",new(4,2));
            for (int lado=-1;lado<=1;lado+=2)
            {
                float z = s.Z + lado*(s.P*.5f+.06f);
                art.BatchDecoration(new(s.X,3.11f,z),new(6.8f,.71f,.12f),Marinho);
                art.Sign(faixa,new(s.X,3.11f,z+lado*.073f),.154f,LinenSign,lado>0?180f:0f);
                for (int n=-1;n<=1;n++)
                {
                    float x = s.X + n*3.1f;
                    art.BatchDecoration(new(x,4.78f,z),new(2.45f,1.26f,.12f),Glass);
                    art.BatchDecoration(new(x,4.14f,z),new(2.68f,.10f,.32f),tinta);
                }
            }
            art.BatchDecoration(new(s.X-5.11f,.766f,s.Z),new(.19f,.76f,3.81f),tinta);
            art.Mural(regiao%2+1,new(s.X-5.28f,1.92f,s.Z),new(3.66f,1.4f),270f);
            art.BatchDecoration(new(s.X+3.52f,1.06f,s.Z+.62f),new(3.16f,.09f,.91f),Stone);
            // Caixotes de feira, escaninhos de cartas náuticas e medidor de áudio.
            if (regiao==0)
            {
                Engradado(new(s.X+2.76f,1.11f,s.Z+.62f),NeonGold);
                Engradado(new(s.X+4.21f,1.11f,s.Z+.62f),Musgo);
            }
            for (int i=0;i<6;i++)
            {
                float x = s.X+2.13f+i*.50f;
                float tamanho = regiao==2 ? .22f+(i*7%5)*.26f : 1.05f;
                art.BatchDecoration(new(x,.73f+tamanho*.5f,s.Z-2.61f),
                    new(.384f,tamanho,.06f),i%2==0?tinta:Brass);
                if (regiao==1 && !RuaLeve)
                    for (int j=0;j<3;j++)
                        art.BatchDecoration(new(x,.84f+j*.37f,s.Z-2.57f),new(.29f,.062f,.045f),LinenSign,fine:true);
            }
            art.NeonTrim(new(s.X,3.32f,s.Z),new(2.32f,.069f,.22f),tinta);
        }
    }
}
