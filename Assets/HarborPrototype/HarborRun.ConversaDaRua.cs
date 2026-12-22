using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int pessoaDaConversa, geracaoDaConversa, slotDaConversa;
        private uint corpoDaConversa;
        private CostaLedger.Account contaDaConversa;
        private float cumprimentouEm;

        private readonly struct DicaDeMorador
        {
            internal readonly Vector3 P;
            internal readonly int Regiao;
            internal readonly string En,Pt;
            internal readonly bool Abrigo;
            internal DicaDeMorador(Vector3 p,int regiao,string en,string pt,bool abrigo=false)
            { P=p;Regiao=regiao;En=en;Pt=pt;Abrigo=abrigo; }
        }

        private static readonly DicaDeMorador[] PontosDosMoradores = {
            new(CostaCity.ParkGate,4,"Mirante Park","Parque Mirante",true),
            new(new Vector3(42,0,18),4,"Sails Beach","Praia das Velas"),
            new(CostaCity.EntradaMorroDaMare,4,"Maré Hill","Morro da Maré"),
            new(CostaCity.EntradaTerminalCalado,0,"Calado freight terminal","Entreposto Calado"),
            new(CostaCity.EntradaDoParque(1),1,"Breeze Grove","Bosque da Brisa",true),
            new(CostaCity.MarcoDoEixoCorporativoAntutu,1,"Antutu business district","Eixo Corporativo Antutu"),
            new(CostaCity.EntradaDoParque(2),2,"Ribbon Park","Parque das Fitas"),
            new(CostaCity.EntradaResortVice,2,"Nacre Resort","Resort Nácar"),
            new(CostaCity.VisitaFarol,5,"Copper Lighthouse","Farol do Cobre")
        };
        private static readonly string[] RumosDaConversaPt={ "N","NE","L","SE","S","SO","O","NO" };
        private static readonly string[] RumosDaConversaEn={ "N","NE","E","SE","S","SW","W","NW" };

        private void HabilitarConversaDaRua(int id,int geracao,uint corpo)
        {
            pessoaDaConversa=id;
            geracaoDaConversa=geracao;
            corpoDaConversa=corpo;
            slotDaConversa=CostaSlots.Atual;
            contaDaConversa=jobs.Account;
            cumprimentouEm=Time.unscaledTime;
        }

        private void LimparConversaDaRua()
        {
            pessoaDaConversa=0;
            contaDaConversa=null;
        }

        private bool PodePedirDicaAoMorador(Vector3 p,bool confirmar)
        {
            if (pessoaDaConversa == 0 || livingWorld == null || !ContextoAcenoDaRua || idAcenoAtivo != 0 ||
                Time.unscaledTime < proximoAceno) return false;
            if (!CostaConversaDaRua.AindaPode(Time.unscaledTime - cumprimentouEm,true,
                slotDaConversa == CostaSlots.Atual && ReferenceEquals(contaDaConversa,jobs?.Account)))
            {
                LimparConversaDaRua();
                return false;
            }
            if (!livingWorld.MoradorRespondeAceno(pessoaDaConversa,geracaoDaConversa,out var pessoa) ||
                pessoa.RevisaoDoCorpo != corpoDaConversa) return false;
            Vector3 d = pessoa.transform.position - p, f = playerModel.forward;
            return float.IsFinite(AcenoElegivel(d,f)) && (!confirmar || LinhaParaAceno(p,pessoa));
        }

        private static float AcenoElegivel(Vector3 d,Vector3 f) =>
            CostaAcenoDaRua.DistanciaElegivel(d.x,d.y,d.z,f.x,f.z);

        private bool PedirDicaAoMorador(Vector3 p)
        {
            if (!PodePedirDicaAoMorador(p,true)) return false;
            LimparConversaDaRua();
            bool ilha = CostaArquipelago.Ilha.Contains(new Vector2(p.x,p.z));
            int regiao = ilha ? 5 : CostaCity.RegionAt(p);
            float nota = float.PositiveInfinity;
            bool chuva = climaDosMoradores.RainAt(p) >= .40f;
            DicaDeMorador alvo = default;
            foreach (var local in PontosDosMoradores)
            {
                if (local.Regiao != regiao) continue;
                Considerar(local);
            }
            if (!ilha)
                foreach (var abrigo in CostaCity.MarcosRemakeLigacoes)
                    if (CostaCity.RegionAt(abrigo.Ponto) == regiao)
                        Considerar(new DicaDeMorador(abrigo.Abrigo,regiao,abrigo.Ingles,abrigo.Nome,true));
            if (!float.IsFinite(nota))
            {
                ShowWorldNotice(L("Resident: I don't know a place near here.", "Morador: não conheço um lugar aqui perto."));
                return true;
            }
            Vector3 d = alvo.P - p;
            int rumo = CostaConversaDaRua.Rumo(d.x,d.z);
            if (rumo < 0) return true;
            string nome = L(alvo.En,alvo.Pt);
            string seta = (Portuguese ? RumosDaConversaPt : RumosDaConversaEn)[rumo];
            int metros = Mathf.RoundToInt(Mathf.Sqrt(d.x*d.x+d.z*d.z)/5f)*5;
            ShowWorldNotice(alvo.Abrigo && chuva
                ? L($"Resident: Shelter at {nome} · {seta}, ~{metros} m direct.",
                    $"Morador: tem abrigo em {nome} · {seta}, ~{metros} m em linha reta.")
                : L($"Resident: Try {nome} · {seta}, ~{metros} m direct.",
                    $"Morador: conheça {nome} · {seta}, ~{metros} m em linha reta."));
            return true;

            void Considerar(DicaDeMorador local)
            {
                Vector3 delta=local.P-p;
                float valor=CostaConversaDaRua.Nota(delta.x,delta.z,local.Abrigo,chuva);
                if (valor >= nota) return;
                nota=valor;
                alvo=local;
            }
        }
    }
}
