using UnityEngine;
using Vista = CostaLivre.CostaPanorama;
using AcabamentoUrbano = CostaLivre.HarborBlockout.Finish;
using PisoUrbano = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private static readonly Color CalDoPasseio = new(.89f,.83f,.70f);
        private static readonly Color AzulDoAzulejo = new(.15f,.39f,.55f);
        private static readonly Color CarvaoDoPasseio = new(.19f,.22f,.24f);

        private void SinalizarVistaDaRodovia(float de, float ate, int trecho, bool leve)
        {
            float centro = (de+ate)*.5f;
            float x = HighwayArea.xMax-1.10f; // fora das duas faixas, no acostamento existente
            string titulo = trecho switch { 0 => "BAÍA DE SANTA LUZ", 1 => "COSTÃO DE CALADO", _ => "ENSEADA DO SOL" };
            // Reaproveita o eixo protegido do acostamento, sem objeto sólido na pista.
            Vector3 placa = new(x,1.63f,centro-4.7f);
            art.BatchDecoration(placa+Vector3.down*.79f,new(.09f,1.58f,.095f),Zinco);
            art.BatchDecoration(placa,new(.085f,.48f,2.12f),Marinho);
            art.Sign(titulo,placa+Vector3.left*.054f,.094f,LinenSign,90f);
            if (!leve)
                art.BatchDecoration(placa+new Vector3(-.05f,-.166f,0),
                    new(.023f,.032f,1.94f),Brisa, fine:true);
        }

        private void MontarVarandaDaQuadra(bool leve)
        {
            float baseY = TerracosDoMorro[3];
            float alto = baseY+Vista.Acrescimo;
            float meio = (Vista.RampaInicio+Vista.RampaFim)*.5f;
            float corrida = Vista.RampaFim-Vista.RampaInicio;
            float inclinacao = Mathf.Atan2(Vista.Acrescimo,corrida)*Mathf.Rad2Deg;
            Quaternion giro = Quaternion.Euler(0,0,inclinacao);
            const float espessura = .19f;
            var centroRampa = new Vector3(meio,baseY+Vista.Acrescimo*.5f,Vista.ZDaRampa)
                - giro*Vector3.up*(espessura*.5f);
            var tamanhoRampa = new Vector3(Mathf.Sqrt(corrida*corrida+Vista.Acrescimo*Vista.Acrescimo)+.042f,
                espessura,Vista.LarguraRampa);
            var rampa = art.Box("Varanda da Quadra · rampa acessível",centroRampa,tamanhoRampa,
                RebocoDoMorro,true,"Concrete",new(3f,1f),bake:false);
            rampa.transform.rotation = giro;
            art.AddNavigationBox(centroRampa,giro,tamanhoRampa);
            art.MarkFootFloor(rampa,PisoUrbano.Stone);

            float x = (Vista.RampaFim+Vista.DeckFim)*.5f, z=(Vista.DeckNorte+Vista.DeckSul)*.5f;
            float l=Vista.DeckFim-Vista.RampaFim+.04f, p=Vista.DeckNorte-Vista.DeckSul;
            var deck = art.Box("Varanda da Quadra · tablado",new(x,alto-.105f,z),new(l,.21f,p),
                MadeiraDosInteriores,true,"CaisMadeira",new(4f,1.5f));
            art.MarkFootFloor(deck,PisoUrbano.Wood);
            for (int i=0;i<3;i++)
                art.BatchDecoration(new(Vista.RampaFim+(i+.5f)*l/3f,baseY+Vista.Acrescimo*.43f,z),
                    new(.22f,Vista.Acrescimo-.18f,p-.24f),FerroDoMorro);
            // Limites baixos nas três bordas do tablado. Não corta a janela
            // panorâmica: o olho fica cerca de 60 cm acima da travessa.
            for (int lado=-1;lado<=1;lado+=2)
            {
                float borda = (lado>0 ? Vista.DeckNorte : Vista.DeckSul)-lado*.082f;
                art.Box("Varanda · corrimão",new(x,alto+.94f,borda),new(l,.11f,.13f),
                    FerroDoMorro,true,finish:AcabamentoUrbano.Metal);
                Vector3 faixa = new(x,alto+.39f,borda), volume = new(l,.74f,.065f);
                art.Box("Varanda · guarda discreta",faixa,volume,FerroDoMorro,true,bake:false)
                    .GetComponent<Renderer>().enabled=false;
                art.AddNavigationBox(faixa,Quaternion.identity,volume,AreaNaoCaminhavelMorro);
                for (int i=0;i<4;i++)
                    art.BatchDecoration(new(Vista.RampaFim+i*(l-.15f)/3f+.06f,alto+.48f,borda),
                        new(.088f,.96f,.086f),FerroDoMorro,AcabamentoUrbano.Metal);
                if (!leve)
                    for (int i=1;i<=2;i++)
                        art.BatchDecoration(new(x,alto+.30f+i*.196f,borda),new(l,.026f,.039f),
                            FerroDoMorro,AcabamentoUrbano.Metal,fine:true);

                // Proteção lateral na inclinação. Rotação idêntica ao piso.
                Vector3 pos = new(meio,baseY+Vista.Acrescimo*.5f+.89f,Vista.ZDaRampa+lado*(Vista.LarguraRampa*.5f-.05f));
                var barra = art.Box("Rampa · corrimão",pos,new(tamanhoRampa.x,.11f,.095f),
                    FerroDoMorro,true,bake:false,finish:AcabamentoUrbano.Metal);
                barra.transform.rotation=giro;
                var limiteRampa = pos - Vector3.up*.48f;
                Vector3 guarda = new(tamanhoRampa.x,.80f,.064f);
                var limite = art.Box("Rampa · guarda discreta",limiteRampa,guarda,FerroDoMorro,true,bake:false);
                limite.transform.rotation=giro;
                limite.GetComponent<Renderer>().enabled=false;
                art.AddNavigationBox(limiteRampa,giro,guarda,AreaNaoCaminhavelMorro);
            }
            Vector3 fim = new(Vista.DeckFim-.075f,alto+.51f,z), medidaFim = new(.12f,1.02f,p-.14f);
            var guardaFim = art.Box("Varanda · limite leste",fim,medidaFim,FerroDoMorro,true,bake:false);
            art.AddNavigationBox(fim,Quaternion.identity,medidaFim,AreaNaoCaminhavelMorro);
            guardaFim.GetComponent<Renderer>().enabled=false;
            art.BatchDecoration(new(Vista.DeckFim-.075f,alto+.94f,z),new(.15f,.11f,p-.13f),
                FerroDoMorro,AcabamentoUrbano.Metal);

            Vector3 letreiro = new(x,alto+.67f,Vista.DeckNorte-.074f);
            art.BatchDecoration(letreiro,new(2.19f,.32f,.07f),AzulDoAzulejo);
            art.Sign("VARANDA DA QUADRA",letreiro+Vector3.back*.043f,.108f,LinenSign);
            // Desenho de rosa-dos-ventos ao nível do tablado, não um objeto de colisão.
            foreach (float angulo in new[] { 0f,45f,90f,135f })
            {
                bool eixoDoMar = angulo == 90f;
                bool cardinal = eixoDoMar || angulo == 0f;
                float alcance = eixoDoMar ? 3.42f : cardinal ? 1.96f : 1.32f;
                art.MosaicoUrbano(new(x + (eixoDoMar ? .37f : 0f), alto + .009f + angulo * .000008f, z),
                    cardinal ? .165f : .105f, alcance, CalDoPasseio, angulo);
            }
        }

        private void MosaicoDasAvenidas(float avenida, int lado, float de, float ate, float largura, bool leve)
        {
            // Só no centro dos passeios já montados. Deixa rampa, meio-fio,
            // cruzamentos e acessos físicos com as medidas originais.
            float comprimento=ate-de;
            if (comprimento<7.5f || largura<1.75f) return;
            const float margem=1.38f;
            float passo = leve ? .46f : .26f;
            int blocos = Mathf.Max(1,Mathf.FloorToInt((comprimento-2f*margem)/passo));
            float fita=(comprimento-2f*margem)/blocos;
            float centroX=avenida+lado*(4.6f+largura*.5f);
            float eixoZ=(de+ate)*.5f;
            art.MosaicoUrbano(new(centroX,.105f,eixoZ),1.49f,comprimento-2f*margem,CalDoPasseio);
            for (int i=0;i<blocos;i++)
            {
                float z=de+margem+(i+.5f)*fita;
                float onde=Vista.OndaDaCalcada(z);
                float tom = Vista.OndaDaCalcada(z+.19f)-Vista.OndaDaCalcada(z-.19f);
                art.MosaicoUrbano(new(centroX+onde,.112f,z),.22f,fita*1.43f,CarvaoDoPasseio,tom*115f);
                if (avenida==67f)
                    art.MosaicoUrbano(new(centroX-onde*.70f,.118f,z),.109f,fita*1.29f,AzulDoAzulejo,-tom*80f);
                else if (!leve)
                    art.MosaicoUrbano(new(centroX+onde+.29f,.116f,z),.071f,fita*1.30f,AzulDoAzulejo,tom*100f);
            }
        }

        private void CeramicaDoComercio(Vector3 frente, bool cafe)
        {
            // Nas duas alas da entrada. Deixa soleira, vitrine, porta e aviso de
            // horário livres; painel inspirado em azulejos, sem marca copiada.
            Color baseAzulejo = cafe ? new Color(.73f,.41f,.28f) : AzulDoAzulejo;
            int quant = RuaLeve ? 5 : 9;
            float x = cafe ? 3.42f : 6.95f;
            for (int lado=-1;lado<=1;lado+=2)
            {
                Vector3 painel = frente+new Vector3(lado*x,.50f,-.228f);
                art.BatchDecoration(painel,new(2.19f,.56f,.025f),baseAzulejo);
                for (int j=0;j<quant;j++)
                {
                    float dx=(j+.5f)*2.10f/quant-1.05f;
                    // No café, duas curvas de azulejo emolduram a faixa central.
                    int doCentro = Mathf.Abs(j-quant/2);
                    float dy = cafe ? .181f-doCentro*.16f/(quant-1) : j%2==0 ? .101f : -.101f;
                    bool destaque = (cafe ? doCentro : j)%3==0;
                    art.BatchDecoration(painel+new Vector3(dx,dy,-.017f),
                        new(2.02f/quant,.181f,.010f),CalDoPasseio);
                    if (!RuaLeve)
                        art.BatchDecoration(painel+new Vector3(dx,-dy,-.019f),
                            new(1.98f/quant,.18f,.009f), destaque ? Brisa : baseAzulejo,fine:true);
                }
                string nome = cafe ? (lado<0 ? "CAFÉ COADO" : "BOLO DA CASA")
                        : (lado<0 ? "FRUTA DA ÉPOCA" : "DIRETO DO CAIS");
                var placa = frente+new Vector3(lado*x,2.83f,-.272f);
                art.BatchDecoration(placa,new(2.08f,.35f,.086f),baseAzulejo);
                art.Sign(nome,placa+Vector3.back*.053f,.093f,LinenSign);
            }
        }
    }
}
