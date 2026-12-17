using System.Collections.Generic;
using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;
using Tipo = CostaLivre.CostaOrlaPorto.Peca;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // O galpão e a sede têm vãos físicos permanentes. Não são teletransportes
        // nem entradas indexadas em CostaInteriorPlan.All (ordem salva e replicada).
        private IEnumerable<float> AbrirOrlaDoPorto(bool leve)
        {
            AbrirSala(CostaOrlaPorto.Camara, false);
            EquiparCamara(leve);
            yield return .30f;
            AbrirSala(CostaOrlaPorto.Clube, true);
            EquiparSede(leve);
            yield return .53f;
            ConstruirParada();
            yield return .72f;
            CalcadaDaOrla(leve);
            yield return 1f;
        }

        private void AbrirSala(CostaOrlaPorto.Sala s, bool clube)
        {
            Color reboco = clube ? new(.75f, .68f, .52f) : new(.50f, .71f, .83f);
            Piso piso = clube ? Piso.Wood : Piso.Stone;
            foreach (var p in s.Volumes)
            {
                Color cor = p.Uso switch
                {
                    Tipo.Parede => reboco,
                    Tipo.Piso => clube ? new(.62f,.48f,.36f) : Stone,
                    Tipo.Estante => Marinho,
                    Tipo.Balcao => clube ? Argila : Brisa,
                    Tipo.Banco => Brisa,
                    _ => Pavement
                };
                string material = p.Uso switch
                {
                    Tipo.Piso => clube ? "CaisMadeira" : "LadrilhoInterno",
                    Tipo.Parede or Tipo.Teto => "Concrete",
                    Tipo.Balcao or Tipo.Banco when clube => "CaisMadeira",
                    _ => null
                };
                var caixa = art.Box((clube ? "Sede · " : "Câmara fria · ") + p.Uso,
                    new(p.X,p.Y,p.Z), new(p.L,p.A,p.P), cor, true, material, Vector2.one);
                if (p.Uso == Tipo.Piso)
                    art.MarkFootFloor(caixa, piso);
            }
            Bounds area = new(new(s.X, s.A * .5f - .05f, s.Z), new(s.L,s.A + .10f,s.P));
            if (clube)
                Footprints.Add(new Rect(s.X - s.L * .5f, s.Frente, s.L, s.P));
            else
                art.MarcarAbrigo(new(s.X, s.A, s.Z), s.L, s.P);
            art.Acoustics.AddRoom(area, piso, new Vector3(s.Sul.X, 0, s.Frente), s.LarguraPorta,
                saida: new Vector3(s.Norte.X, 0, s.Fundo));
            // A seleção global continua acendendo só o par mais próximo.
            VenueLighting.Add(root, area, clube ? new(1f,.76f,.49f) : new(.63f,.86f,1f),
                clube ? new(.38f,.82f,.78f) : new(.82f,.95f,1f), clube ? 2.35f : 3.08f);

            // Batentes do lado de fora do vão e fita sobre a saída oposta.
            foreach (var porta in new[] {s.Sul, s.Norte})
            {
                float sentido = porta.Z < s.Z ? -1f : 1f;
                float z = porta.Z + sentido * .033f;
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    float x = porta.X + (s.LarguraPorta * .5f + .072f) * lado;
                    art.BatchDecoration(new(x,s.AlturaPorta * .5f,z),new(.144f,s.AlturaPorta,.082f),Marinho);
                    art.BatchDecoration(new(x,.41f,z + sentido * .018f),new(.153f,.82f,.088f),Brass);
                }
                if (!clube || sentido > 0)
                    art.BatchDecoration(new(porta.X,s.AlturaPorta + .15f,z),new(s.LarguraPorta + .34f,.30f,.094f),Marinho);
                art.NeonTrim(new(porta.X,s.AlturaPorta + .049f,porta.Z - sentido * .24f),
                    new(s.LarguraPorta,.065f,.081f),NeonGold);
            }
        }

        private void EquiparCamara(bool leve)
        {
            var sala = CostaOrlaPorto.Camara;
            // Persiana enrolada acima da cabeça; nenhuma peça atravessa o vão.
            for (int i = 0; i < (leve ? 2 : 4); i++)
                art.BatchDecoration(new(sala.Sul.X,3.20f + .105f * i,sala.Frente - .075f),
                    new(2.86f,.089f,.141f),Zinco);
            art.BatchDecoration(new(sala.Norte.X,3.47f,sala.Fundo + .064f),new(4.14f,.62f,.135f),Marinho);
            art.Sign("02  ·  CÂMARA FRIA",new(sala.Norte.X,3.47f,sala.Fundo + .145f),.151f,LinenSign,180);
            art.Sign("SAÍDA  ·  ORLA",new(sala.Norte.X,3.19f,sala.Fundo - .21f),.139f,LinenSign);
            art.Sign("CAIS",new(sala.Sul.X,3.16f,sala.Frente + .211f),.15f,Marinho,180);
            art.BatchDecoration(new(5.39f,1.045f,7.32f),new(3.40f,.065f,.90f),Stone);
            art.BatchDecoration(new(5.39f,.65f,7.77f),new(2.75f,.46f,.068f),Marinho);
            art.Sign("RETIRADA  ·  GELO",new(5.39f,.65f,7.815f),.108f,LinenSign,180);
            art.BatchDecoration(new(4.47f,1.33f,7.30f),new(1.06f,.51f,.59f),Brisa);
            art.BatchDecoration(new(4.47f,1.61f,7.30f),new(1.12f,.09f,.64f),LinenSign);
            foreach (var v in sala.Volumes)
            {
                if (v.Uso != Tipo.Estante) continue;
                float face = v.X + (v.X < sala.X ? 1f : -1f) * (v.L * .5f + .026f);
                for (int n = 0; n < 3; n++)
                {
                    float y = .22f + n * .76f;
                    art.BatchDecoration(new(face,y,v.Z),new(.115f,.082f,v.P),Zinco);
                    int caixas = v.P > 4f ? 4 : 3;
                    for (int j = 0; j < caixas; j++)
                    {
                        float z = v.Z + v.P * ((j + .5f) / caixas - .5f);
                        Color tinta = (n + j) % 3 == 0 ? Brisa : Stone;
                        art.BatchDecoration(new(face,y + .32f,z),new(.084f,.53f,v.P / caixas - .16f),tinta);
                        if (!leve)
                            art.BatchDecoration(new(face,y + .385f,z),new(.093f,.103f,.32f),Marinho, fine:true);
                    }
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float z = 6.2f + 2.8f * i;
                art.BatchDecoration(new(8.5f,4.92f,z),new(10.2f,.227f,.21f),Marinho);
                art.NeonTrim(new(8.5f,4.78f,z),new(4.73f,.072f,.171f),NeonCyan);
            }
        }

        private void EquiparSede(bool leve)
        {
            // Mural de recados, mapas de maré e banco de leitura.
            art.BatchDecoration(new(36.03f,1.88f,45.92f),new(3.22f,1.42f,.099f),Marinho);
            art.BatchDecoration(new(36.03f,1.88f,45.86f),new(3.05f,1.27f,.025f),Brass);
            art.Sign("ESCALAS  ·  LINHA 02",new(36.03f,2.29f,45.825f),.109f,Marinho);
            for (int i = 0; i < 3; i++)
            {
                float x = 35.09f + .94f * i;
                art.BatchDecoration(new(x,1.725f,45.823f),new(.745f,.72f,.035f),LinenSign);
                art.BatchDecoration(new(x,1.96f,45.797f),new(.619f,.118f,.028f),
                    i == 0 ? Brisa : i == 1 ? Terracotta : Marinho);
                if (!leve)
                    for (int j = 0; j < 3; j++)
                        art.BatchDecoration(new(x-.047f,1.78f-.094f*j,45.80f),new(.52f,.031f,.032f),Zinco,fine:true);
            }
            art.BatchDecoration(new(35.66f,1.015f,45.49f),new(2.52f,.065f,.79f),Stone);
            art.BatchDecoration(new(41.68f,.775f,44.06f),new(.088f,.58f,2.02f),Argila);
            art.BatchDecoration(new(40.15f,1.79f,42.66f),new(2.02f,1.27f,.064f),Brisa);
            art.Sign("SANTA LUZ",new(40.15f,1.79f,42.704f),.117f,LinenSign,180);
            art.NeonTrim(new(36f,2.86f,45.41f),new(2.56f,.08f,.157f),NeonGold);
            art.Sign("HOSPITAL",new(39.76f,2.47f,45.964f),.127f,Marinho);
        }

        private void ConstruirParada()
        {
            foreach (var p in CostaOrlaPorto.Parada)
            {
                bool banco = p.Uso == Tipo.Banco;
                var volume = art.Box("Linha 02 · " + p.Uso, new(p.X,p.Y,p.Z), new(p.L,p.A,p.P),
                    banco ? Argila : Marinho, true, banco ? "CaisMadeira" : null, Vector2.one);
                if (p.Uso == Tipo.Teto)
                {
                    art.DobrarCoberturaDaLinha02(volume);
                    art.MarcarAbrigo(volume.transform.position,p.L,p.P);
                }
            }
            // Os dois textos são fixos e desenham o verso. Mantenha o anteparo com eles,
            // sem fixar no cenário o lote de azulejos da mesma cor e célula.
            art.Box("Fundo da placa · Linha 02", new(29f,2.52f,35.81f), new(6.39f,.42f,.12f), Brisa, bake:false);
            art.Sign("02    <  PORTO     ·     ORLA  >",new(29f,2.52f,35.74f),.123f,LinenSign);
            art.Sign("02    <  ORLA     ·     PORTO  >",new(29f,2.52f,35.88f),.123f,LinenSign,180);
            art.NeonTrim(new(29f,2.821f,35.714f),new(6.40f,.061f,.053f),NeonGold);
        }

        private void CalcadaDaOrla(bool leve)
        {
            // Linha contínua no lado norte da Rua do Mercado; o trecho leste
            // deixa livres a coleta, os quatro telhados e a pista do circuito.
            void PisoExterno(float x, float z, float largura, float fundo)
            {
                var p = art.Box("Calçadão da linha 02", new(x,.018f,z),new(largura,.036f,fundo),
                    Pavement, false, "ExposedPaving", Vector2.one);
                art.MarkFootFloor(p,Piso.Stone);
            }
            PisoExterno(42.9f,36.97f,35.7f,2.50f);
            PisoExterno(60.63f,53.87f,3.14f,31.28f);
            // A pintura antiga acabava no meio da pista. Agora ambas as
            // travessias ligam passeios e estão alinhadas ao sinal da esquina.
            for (int passo = 0; passo < 9; passo++)
            {
                var (i, ordem) = CostaOrlaPorto.TracoDaFaixa(passo, 4, 0);
                art.FaixaDePedestres(CostaOrlaPorto.FaixaPortoX,29f + i*.98f,1.90f,.48f,LinenSign,ordem);
                art.FaixaDePedestres(18f + i*1.04f,CostaOrlaPorto.FaixaLesteZ,.5f,1.68f,LinenSign,ordem);
            }
            for (int j = 0; j < 3; j++)
            {
                float x = j == 2 ? 23.64f : 12.42f;
                float z = j == 0 ? 23.41f : CostaOrlaPorto.FaixaLesteZ;
                if (j == 0) x = CostaOrlaPorto.FaixaPortoX;
                art.BatchDecoration(new(x,.106f,z),new(1.01f,.012f,.87f),Brass);
            }
            // Faixas de azulejo em duas cores: do vão norte até o mercado.
            for (int i = 0; i < 8; i++)
                art.PinturaDoPorto(Mathf.Lerp(6.75f,10.85f,i/7f),14.07f + 1.06f*i,.61f,.31f,
                    i % 3 == 0 ? Brass : LinenSign,-29);
            for (int i = 0; i < 22; i++)
            {
                float x = 25.82f + i * 1.61f;
                float y = .041f;
                art.BatchDecoration(new(x,y,36.10f),new(1.5f,.01f,.146f),Brisa);
                if (!leve)
                    art.BatchDecoration(new(x,y,36.30f),new(.43f,.01f,.103f),i % 2 == 0 ? Argila : Brass,fine:true);
            }
            for (int i = 0; i < 16; i++)
                art.BatchDecoration(new(61.96f,.041f,39.32f + i * 1.92f),new(.132f,.01f,1.76f),
                    i % 3 == 0 ? Brass : Brisa);
        }
    }
}
