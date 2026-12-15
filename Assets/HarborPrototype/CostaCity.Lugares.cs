using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;
using Sala = CostaLivre.CostaOrlaPorto.Sala;
using Peca = CostaLivre.CostaOrlaPorto.Peca;

namespace CostaLivre
{
    internal static class CostaEnderecos
    {
        internal static readonly CostaLugares.Comercio Emporio = new("EMPÓRIO SANTA LUZ",-42f,38f,6,23);
        internal static readonly CostaLugares.Comercio Restaurante = new("RESTAURANTE CALADO",-69f,CostaCity.Districts[0].Center-15f,7,24);
        // A entrada antiga em +9.1 disputava o mesmo espaço com o caixa (+10).
        internal static readonly CostaLugares.Comercio Fliperama = new("ARCADE NEON",14f,CostaCity.Districts[2].Center+15.2f,9,24,true);
        internal static Vector3 Balcao(CostaLugares.Comercio c) => new(c.Atendimento.X,0,c.Atendimento.Z);

        internal static Vector3 Guiche(int indice)
        {
            var guiche = Postos[indice].Retirada;
            return new(guiche.X,0,guiche.Z);
        }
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
                string modelo = p.Uso == Peca.Estante && s == CostaEnderecos.Fliperama.Sala
                    ? "Arcade cabinet" : nome + " · " + p.Uso;
                var caixa = art.Box(modelo, new(p.X,p.Y,p.Z), new(p.L,p.A,p.P),
                    cor, true, material, Vector2.one);
                if (p.Uso == Peca.Piso) art.MarkFootFloor(caixa,Piso.Stone);
            }
            var area = new Bounds(new(s.X, s.A*.5f, s.Z), new(s.L,s.A,s.P));
            art.MarcarAbrigo(new(s.X,s.A,s.Z),s.L,s.P);
            art.Acoustics.AddRoom(area, Piso.Stone, new Vector3(s.Sul.X,0,s.Frente),s.LarguraPorta);
            VenueLighting.Add(root,area,new(1f,.81f,.60f),acento,2.35f,abre,fecha);
        }

        private void MontarLoja(CostaLugares.Comercio loja, Color cor)
        {
            var s = loja.Sala;
            bool arcade = loja == CostaEnderecos.Fliperama;
            bool feira = loja == CostaEnderecos.Emporio;
            AbrirEspaco(s,loja.Nome,arcade ? Marinho : Stone,cor,loja.Abre,loja.Fecha);
            Footprints.Add(new Rect(s.X-s.L*.5f,s.Frente,s.L,s.P));
            art.Box(loja.Nome+" awning",new(s.X,2.63f,s.Frente-.46f),new(5.8f,.22f,1.34f),cor);
            art.MarcarAbrigo(new(s.X,2.63f,s.Frente-.46f),5.8f,1.34f);
            art.BatchDecoration(new(s.X,3.14f,s.Frente-.06f),new(5.52f,.67f,.12f),Marinho);
            art.Sign(loja.Nome,new(s.X,3.14f,s.Frente-.139f),.147f,LinenSign);
            art.NeonTrim(new(s.X,2.82f,s.Frente-.13f),new(5.53f,.042f,.048f),cor);
            art.NeonTrim(new(s.X,3.34f,s.Z),new(.145f,.08f,2.86f),arcade ? NeonCyan : NeonGold);
            if (arcade)
            {
                foreach (var p in s.Volumes)
                    if (p.Uso == Peca.Estante &&
                        !art.MontarNaRua("CidadeBar","Fichas",new(p.X,0,p.Z),cor))
                        art.Box("Arcade screen",new(p.X,1.35f,p.Z-.37f),new(.55f,.42f,.04f),cor,
                            finish:HarborBlockout.Finish.Glass);
                for (int i=0;i<6;i++)
                    art.NeonTrim(new(s.X-2.55f,.69f+i*.286f,s.Z),new(.058f,.074f,2.6f-.32f*i),
                        i%2==0 ? NeonPink : NeonCyan);
                return;
            }
            art.BatchDecoration(new(s.X+1.95f,.99f,s.Z),new(1.11f,.079f,2.96f),Argila);
            art.BatchDecoration(new(s.X+1.93f,1.21f,s.Z-.92f),new(.42f,.38f,.49f),Marinho);
            art.BatchDecoration(new(s.X+1.70f,1.29f,s.Z-.92f),new(.05f,.16f,.33f),Brisa);
            if (feira)
                Engradado(new(s.X+1.96f,1.035f,s.Z+.51f),NeonGold);
            else
                for (int i=0;i<3;i++)
                {
                    var prato = new Vector3(s.X+1.94f,1.06f,s.Z-.14f+i*.53f);
                    art.BatchDecoration(prato,new(.84f,.05f,.42f),LinenSign);
                    art.BatchDecoration(prato+Vector3.up*.063f,new(.67f,.079f,.31f),
                        i==0 ? Musgo : i==1 ? Brass : Argila);
                }
            for (int n=0;n<3;n++)
            {
                float y = .42f+n*.55f;
                art.BatchDecoration(new(s.X-2.02f,y,s.Z),new(.19f,.073f,2.52f),cor);
                for (int i=0;i<(RuaLeve ? 3 : 6);i++)
                    art.BatchDecoration(new(s.X-1.99f,y+.19f,s.Z+(RuaLeve ? i-.99f : (i-2.5f)*.5f)*.71f),
                        new(.12f,.29f,RuaLeve ? .47f : .22f), (n+i)%2==0 ? Brass : LinenSign,fine:!RuaLeve);
            }
        }

        private void MontarGaragem(int regiao, float altura)
        {
            var patio = CostaEnderecos.Postos[regiao];
            var s = patio.Sala;
            var cor = Districts[regiao].Accent;
            var centro = CostaEnderecos.Guiche(regiao);
            float frente = centro.z+4f;
            Footprints.Add(new Rect(s.X-5.5f,s.Fundo,11f,8f));
            foreach (var p in patio.Estrutura)
                art.Box("Garagem · "+p.Uso,new(p.X,p.Y,p.Z),new(p.L,p.A,p.P),
                    Stone,true,"Concrete",new(4,2));
            art.MarcarAbrigo(centro+Vector3.up*3.22f,11f,8f);
            var area = new Bounds(centro+Vector3.up*1.61f,new(10.4f,3.22f,8f));
            art.Acoustics.AddRoom(area,Piso.Asphalt,new Vector3(centro.x,0,frente),10.4f);
            art.Box("Pavimentos sobre a garagem",centro+Vector3.up*((s.A+altura)*.5f),
                new(11f,altura-s.A,8f),Stone,true,"Concrete",new(4,2));
            for(int andar = 0;4.65f+andar*2.45f < altura-.67f;andar++)
                for(int i=-1;i<=1;i++)
                    art.BatchDecoration(new(s.X+i*3.12f,4.65f+andar*2.45f,frente+.07f),
                        new(2.54f,1.2f,.17f),Glass);
            art.BatchDecoration(new(s.X,3.54f,frente+.115f),new(11.08f,.64f,.24f),Marinho);
            art.Sign("GARAGEM   /   "+Districts[regiao].Name.ToUpperInvariant(),
                new(s.X,3.54f,frente+.25f),.161f,LinenSign,180f);
            art.NeonTrim(new(s.X,3.86f,frente+.255f),new(11f,.08f,.058f),cor);
            art.BatchDecoration(centro+Vector3.up*.018f,new(1.61f,.024f,1.73f),cor);
            for (int lado=-1;lado<=1;lado+=2)
                art.BatchDecoration(centro+new Vector3(lado*.79f,3.12f,0),new(.05f,.21f,.05f),Marinho);
            art.BatchDecoration(centro+Vector3.up*2.81f,new(1.98f,.51f,.17f),Marinho);
            art.Sign("RETIRADA",centro+new Vector3(0,2.81f,.099f),.104f,LinenSign,180);
            art.Sign("RETIRADA",centro+new Vector3(0,2.81f,-.099f),.104f,LinenSign);
            for(int i=0;i<2;i++)
            {
                var v = patio.Cobertas[i];
                art.NeonTrim(new(v.X,3.15f,v.Z),new(.14f,.09f,5.36f),NeonGold);
                art.Sign(i==0?"A":"B",new(v.X,2.24f,s.Fundo+.019f),.37f,Marinho,180f);
                for(int lado=-1;lado<=1;lado+=2)
                    art.BatchDecoration(new(v.X+lado*1.73f,.02f,v.Z),new(.106f,.029f,6.91f),LinenSign);
                art.BatchDecoration(new(v.X,.019f,v.Z-3.12f),new(3.48f,.025f,.16f),Brass);
            }
            foreach (var v in patio.Externas)
            {
                art.BatchDecoration(new(v.X,.022f,v.Z+1.76f),new(5.8f,.029f,.12f),LinenSign);
                art.BatchDecoration(new(v.X,.022f,v.Z-1.76f),new(5.8f,.029f,.12f),LinenSign);
                art.BatchDecoration(new(v.X-2.91f,.022f,v.Z),new(.14f,.029f,3.66f),Brass);
            }
            // Nenhum poste no corredor que liga o acesso da rua às vagas.
            var totem = new Vector3(-102.1f,1.40f,centro.z+21f);
            art.Box("Totem do estacionamento",totem,new(.29f,2.8f,.26f),Marinho,true);
            art.BatchDecoration(totem+Vector3.up*.86f,new(1.34f,1.30f,.21f),cor);
            art.Sign("E",totem+new Vector3(0,.86f,.15f),.40f,LinenSign,180f);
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
                art.BatchDecoration(new(s.X,2.94f,z),new(6.8f,.51f,.12f),Marinho);
                art.Sign(faixa,new(s.X,2.94f,z+lado*.073f),.154f,LinenSign,lado>0?180f:0f);
                if (lado>0) continue;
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
            MontarGaragem(regiao,altura);
        }
    }
}
