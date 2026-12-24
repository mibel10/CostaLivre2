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
        private DicaDeMorador? dicaParaMarcarNaRua;

        private readonly struct DicaDeMorador
        {
            internal readonly Vector3 P;
            internal readonly int Regiao;
            internal readonly string En,Pt;
            internal readonly bool Abrigo, Cuidado, FeiraNoturna;
            internal readonly CostaWorldInteractive.Node Atendimento;
            internal DicaDeMorador(Vector3 p,int regiao,string en,string pt,bool abrigo=false,bool cuidado=false,
                CostaWorldInteractive.Node atendimento=null,bool feiraNoturna=false)
            { P=p;Regiao=regiao;En=en;Pt=pt;Abrigo=abrigo;Cuidado=cuidado;Atendimento=atendimento;FeiraNoturna=feiraNoturna; }
            internal bool Aberta(float hora)=>CostaConversaDaRua.DicaDisponivel(FeiraNoturna,
                Atendimento==null||CostaWorldInteractive.IsOpen(Atendimento,hora),hora);
        }

        private static readonly DicaDeMorador[] PontosDosMoradores = {
            new(CostaCity.ParkGate,4,"Mirante Park","Parque Mirante",true),
            new(new Vector3(42,0,18),4,"Sails Beach","Praia das Velas"),
            new(CostaCity.EntradaMorroDaMare,4,"Maré Hill","Morro da Maré"),
            new(CostaCity.QuadraDoMorroDaMare,4,"Maré court","Quadra da Maré"),
            new(CostaCity.MiranteDasLajes,4,"Rooftop lookout","Mirante das Lajes"),
            new(PosicaoDaFeira(CostaFeiraDoBeco.Etapa.Conversa),4,"Maré night market","Feirinha do Beco da Maré",feiraNoturna:true),
            new(CostaCity.EntradaTerminalCalado,0,"Calado freight terminal","Entreposto Calado"),
            new(CostaCity.EntradaDoParque(1),1,"Breeze Grove","Bosque da Brisa",true),
            new(CostaCity.MarcoDoEixoCorporativoVertice,1,"Vértice business district","Eixo Corporativo Vértice"),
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
            dicaParaMarcarNaRua=null;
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
                pessoa.RevisaoDoCorpo != corpoDaConversa)
            {
                // Corpos do pool podem ser reutilizados no mesmo bairro.
                // Não deixar a conversa/cache pertencer a uma geração anterior.
                LimparConversaDaRua();return false;
            }
            Vector3 d = pessoa.transform.position - p, f = playerModel.forward;
            return float.IsFinite(AcenoElegivel(d,f)) && (!confirmar || LinhaParaAceno(p,pessoa));
        }

        private static float AcenoElegivel(Vector3 d,Vector3 f) =>
            CostaAcenoDaRua.DistanciaElegivel(d.x,d.y,d.z,f.x,f.z);

        private bool PedirDicaAoMorador(Vector3 p)
        {
            if (!PodePedirDicaAoMorador(p,true)) return false;
            if (dicaParaMarcarNaRua is DicaDeMorador dica)
            {
                LimparConversaDaRua();
                if (cityMap == null)
                { ShowWorldNotice(L("Map unavailable.","Mapa indisponível.")); return true; }
                bool aberto=dica.Aberta(InteriorHour);
                if(!aberto)
                { ShowWorldNotice(L("Resident: It just closed. Ask for another tip.","Morador: acabou de fechar. Peça outra dica.")); return true; }
                var rota = RotaVisualDaPartida(null);
                if (!CostaConversaDaRua.PodeMarcarDica(cityMap != null, cityMap?.Waypoint.HasValue == true,
                        rota.Obrigatorio.HasValue, rota.Missao.HasValue,aberto))
                {
                    ShowWorldNotice(L("Current route kept.", "Rota atual mantida."));
                    return true;
                }
                if(!cityMap.Marcar(dica.P))
                {
                    ShowWorldNotice(L("Couldn't mark this tip. No route changed.","Não foi possível marcar a dica. Nenhuma rota alterada."));
                    return true;
                }
                ShowWorldNotice(L($"Resident: {dica.En} marked on your map.", $"Morador: {dica.Pt} marcado no mapa."));
                return true;
            }
            bool ilha = CostaArquipelago.Ilha.Contains(new Vector2(p.x,p.z));
            int regiao = ilha ? 5 : CostaCity.RegionAt(p);
            float nota = float.PositiveInfinity;
            bool chuva = climaDosMoradores.RainAt(p) >= .40f;
            bool precisa=encounter!=null&&CostaConversaDaRua.PrecisaDeCuidados(encounter.Health,encounter.MaximumHealth);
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
            if(precisa&&!ilha)
            {
                // Encaminha para os estabelecimentos existentes, abertos.
                // O GPS não compra nada nem altera vida, dinheiro ou missões.
                Vector3 hospital=CostaInteriorPlan.Hospital.Entrance;
                if(CostaCity.RegionAt(hospital)==regiao)
                    Considerar(new DicaDeMorador(hospital,regiao,"Coastal Hospital","Hospital Costeiro",true,true));
                if(worldInteractive!=null)
                    foreach(var node in worldInteractive.Nodes)
                        if(node.Kind==CostaWorldInteractive.NodeKind.Food&&CostaWorldInteractive.IsOpen(node,InteriorHour)&&
                            CostaCity.RegionAt(node.Position)==regiao)
                            Considerar(new DicaDeMorador(node.Position,regiao,node.TitleEn,node.TitlePt,true,true,node));
            }
            if (!float.IsFinite(nota))
            {
                LimparConversaDaRua();
                ShowWorldNotice(L("Resident: I don't know a place near here.", "Morador: não conheço um lugar aqui perto."));
                return true;
            }
            Vector3 d = alvo.P - p;
            int rumo = CostaConversaDaRua.Rumo(d.x,d.z);
            if (rumo < 0) { LimparConversaDaRua(); return true; }
            dicaParaMarcarNaRua = alvo;
            cumprimentouEm = Time.unscaledTime;
            string nome = L(alvo.En,alvo.Pt);
            string seta = (Portuguese ? RumosDaConversaPt : RumosDaConversaEn)[rumo];
            int metros = Mathf.RoundToInt(Mathf.Sqrt(d.x*d.x+d.z*d.z)/5f)*5;
            string nivel= d.y>=2.5f?L(" · Uphill"," · Subida"):
                d.y<=-2.5f?L(" · Downhill"," · Descida"):"";
            string conselho=alvo.Cuidado?
                L($"Resident: {nome} · Recover health · {seta}, ~{metros} m direct.",
                    $"Morador: {nome} · Recuperar vida · {seta}, ~{metros} m em linha reta.") :
                alvo.Abrigo && chuva
                ? L($"Resident: Shelter at {nome} · {seta}, ~{metros} m direct.",
                    $"Morador: tem abrigo em {nome} · {seta}, ~{metros} m em linha reta.")
                : L($"Resident: Try {nome} · {seta}, ~{metros} m direct.",
                    $"Morador: conheça {nome} · {seta}, ~{metros} m em linha reta.");
            ShowWorldNotice(conselho+nivel);
            return true;

            void Considerar(DicaDeMorador local)
            {
                if(!local.Aberta(InteriorHour))return;
                Vector3 delta=local.P-p;
                float valor=CostaConversaDaRua.Nota(delta.x,delta.z,local.Abrigo,chuva,local.Cuidado,precisa,delta.y);
                if (valor >= nota) return;
                nota=valor;
                alvo=local;
            }
        }
    }
}
