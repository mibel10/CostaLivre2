using UnityEngine;
using static CostaLivre.CostaText;
using Freada = CostaLivre.CostaTreinoDeFreada;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Freada treinoDeFreada;
        private readonly Freada.Selo[] selosDaFrota=new Freada.Selo[CostaVehicle.GarageSize];
        private CostaLedger.Account contaDosSelos;
        private int slotDosSelos=-1;

        private bool DonoDosSelos => IsSinglePlayer&&jobs?.Account!=null&&!trocandoSlot;
        private void PrepararSelosDeTreino()
        {
            if(!DonoDosSelos)return;
            if(!ReferenceEquals(contaDosSelos,jobs.Account)||slotDosSelos!=CostaSlots.Atual)
            {
                System.Array.Clear(selosDaFrota,0,selosDaFrota.Length);
                contaDosSelos=jobs.Account;slotDosSelos=CostaSlots.Atual;
            }
        }
        private int ProgressoDoSelo(int indice)
        {
            if(!DonoDosSelos||cars==null||(uint)indice>=(uint)selosDaFrota.Length||
                (uint)indice>=(uint)cars.Length||cars[indice]==null||
                !PossuiNaColecao(jobs.Account.OwnedVehiclesMask,indice))return -1;
            PrepararSelosDeTreino();
            return selosDaFrota[indice].Total(cars[indice].Build);
        }
        private string RegistrarSeloDaSessao(bool re)
        {
            int i=IndiceCivilDaCondicao();
            if(car==null||car!=carroDoTreinoDeFreada||
                !ReferenceEquals(contaDoTreinoDeFreada,jobs?.Account)||slotDoTreinoDeFreada!=CostaSlots.Atual||
                ProgressoDoSelo(i)<0)return "";
            bool ganhou=selosDaFrota[i].Registrar(car.Build,re);
            int total=selosDaFrota[i].Total(car.Build);
            return ganhou?L(" · Precision seal earned!"," · Selo de precisão conquistado!"):
                L($" · Practice {total}/2",$" · Treino {total}/2");
        }

        private CostaTreinoDeRe treinoDeRe;
        private CostaTreinoNaVaga treinoNaVaga;
        private int regiaoDaVaga=-1;
        private Vector3? AlvoDoTreinoNaVaga=>treinoNaVaga.Ativo&&regiaoDaVaga>=0?
            CostaPostosVeiculares.PontoTreinoNaVaga(regiaoDaVaga):null;
        private CostaTreinoDeRe.Recorde recordeDeRe;
        private CostaVehicle carroDoRecordeDeRe;
        private CostaLedger.Account contaDoRecordeDeRe;
        private int slotDoRecordeDeRe;
        private long preparoDoRecordeDeRe;
        private bool TreinoVeicularAtivo=>treinoDeFreada.Atual!=Freada.Etapa.Inativa||treinoDeRe.Ativo||treinoNaVaga.Ativo;
        private CostaVehicle carroDoTreinoDeFreada;
        private CostaLedger.Account contaDoTreinoDeFreada;
        private int slotDoTreinoDeFreada;
        private CostaVehicle carroDoMelhorFreio;
        private CostaLedger.Account contaDoMelhorFreio;
        private int slotDoMelhorFreio;
        private long preparoDoMelhorFreio;
        private float melhorFreio = float.PositiveInfinity;
        private static float EixoTreinoDeFreada => CostaCity.PatioTerminalCalado.center.y;

        private bool ContextoTreinoDeFreada => !inMenu && overlay == FieldOverlay.None && ContextoManterTreinoDeFreada;

        private bool ContextoManterTreinoDeFreada => Lazer22ContextoValido && LazerExclusivoDisponivel(LazerAtividade.Freada) && !BecoAtivo && !EventoSantaLuzAtivo && car != null && CanUseDrivingControls &&
            !car.IsBike && !car.Wrecked && !car.FuelBurning && !car.AcrobaciaPendente &&
            !photoActive && !usandoJet && !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot &&
            !worldLoadFailed && !pursuit && wantedLevel == 0 && jobs?.Account != null && !despachoDeCalado.Ativo;

        private bool NaLargadaDoTreino()
        {
            Vector3 p = car.Root.position;
            float lateral = p.z-EixoTreinoDeFreada;
            if (!Freada.PosicaoNoInicio(p.x,lateral,p.y)) return false;
            return Freada.NoInicio(p.x,lateral,p.y,car.Root.forward.x,car.SignedSpeed);
        }

        private bool NaLargadaDoTreinoDeRe()
        {
            Vector3 p = car.Root.position;
            return CostaTreinoDeRe.NoInicio(p.x, p.z - EixoTreinoDeFreada, p.y, car.Root.forward.x, car.SignedSpeed);
        }

        private bool NaPartidaDaVaga(out int regiao)
        {
            regiao=-1;
            if(car==null)return false;
            Vector3 pos=car.Root.position;
            // Todas as garagens usam o mesmo eixo x de vagas externas.
            if(Mathf.Abs(pos.x+94.45f)>.66f||!PossuiNaColecao(CurrentOwnedVehicles,IndiceCivilDaCondicao()))return false;
            var tamanho=car.DimensoesNaVaga;
            if(tamanho.x>CostaTreinoNaVaga.Largura-.1f||tamanho.z>CostaTreinoNaVaga.Comprimento-.1f)return false;
            for(int i=0;i<CostaEnderecos.Postos.Length;i++)
            {
                Vector3 d=pos-CostaPostosVeiculares.PontoTreinoNaVaga(i);
                if(!CostaTreinoNaVaga.NoInicio(d.x,d.z,d.y,car.Root.forward.x,car.SignedSpeed))continue;
                regiao=i;return true;
            }
            return false;
        }

        private (CostaTreinoDeRe.Dica Acao, int Distancia, string Tecla, bool Pt) chaveDicaDeRe;
        private string dicaDeReCache;
        private string DicaDeRe(string usar)
        {
            Vector3 p = car.Root.position;
            var (acao, distancia) = CostaTreinoDeRe.Guia(p.x, p.z - EixoTreinoDeFreada, car.Root.forward.x, car.SignedSpeed);
            var chave = (acao, distancia, usar, Portuguese);
            if (dicaDeReCache == null || chaveDicaDeRe != chave)
            {
                chaveDicaDeRe = chave;
                string orientar = acao switch
                {
                    CostaTreinoDeRe.Dica.Alinhar => L("Align with the lane", "Alinhe na faixa"),
                    CostaTreinoDeRe.Dica.Frear => L("Brake at the center", "Freie no centro"),
                    CostaTreinoDeRe.Dica.Segurar => L("Hold still", "Mantenha parado"),
                    CostaTreinoDeRe.Dica.Re => L($"Reverse {distancia/10f:0.0} m", $"Ré {distancia/10f:0.0} m"),
                    _ => L($"Ahead {distancia/10f:0.0} m", $"Avance {distancia/10f:0.0} m")
                };
                dicaDeReCache = orientar + " · " + textoConducao.Acao(usar, L("Cancel", "Encerrar"));
            }
            return dicaDeReCache;
        }

        private string DicaTreinoDeFreada(string usar) => !ContextoTreinoDeFreada ? "" :
            treinoNaVaga.Ativo?DicaDaVaga(usar):
            treinoDeRe.Ativo ? DicaDeRe(usar) :
            treinoDeFreada.Atual != Freada.Etapa.Inativa ? textoConducao.Acao(usar,L("End braking practice","Encerrar treino de freada")) :
            NaLargadaDoTreino()?textoConducao.Acao(usar,L("Practice a controlled stop","Treinar freada controlada"))+SeloNoTreino():
            NaLargadaDoTreinoDeRe()?textoConducao.Acao(usar,L("Practice precision reversing","Treinar ré de precisão"))+SeloNoTreino():
            NaPartidaDaVaga(out _)?textoConducao.Acao(usar,L("Practice bay parking","Treinar estacionamento na vaga")):"";

        private (int estado,string tecla,bool pt) chaveDaDicaVaga;
        private string textoDaDicaVaga;
        private string DicaDaVaga(string usar)
        {
            Vector3 d=car.Root.position-CostaPostosVeiculares.PontoTreinoNaVaga(regiaoDaVaga),
                f=car.Root.forward,m=car.DimensoesNaVaga;
            bool dentro=CostaTreinoNaVaga.Dentro(d.x,d.z,f.x,f.z,m.z,m.x);
            int estado=dentro?(car.Speed<=.17f?0:1):d.x>1.3f?2:3;
            var chave=(estado,usar,Portuguese);
            if(textoDaDicaVaga==null||chaveDaDicaVaga!=chave)
            {
                chaveDaDicaVaga=chave;
                textoDaDicaVaga=(estado switch{
                    0=>L("Hold still","Mantenha parado"),
                    1=>L("Brake smoothly","Freie suavemente"),
                    2=>L("Reverse slowly into R1","Dê ré devagar na R1"),
                    _=>L("Center and align the whole car","Centralize e alinhe o carro inteiro")
                })+" · "+textoConducao.Acao(usar,L("Cancel","Encerrar"));
            }
            return textoDaDicaVaga;
        }

        private string SeloNoTreino()
        {
            int total=ProgressoDoSelo(IndiceCivilDaCondicao());
            return total<0?"":total==2?L(" · Precision ✓"," · Precisão ✓"):
                L($" · Seal {total}/2",$" · Selo {total}/2");
        }

        private bool UsarTreinoDeFreada()
        {
            if (!ContextoTreinoDeFreada) return false;
            if (TreinoVeicularAtivo) { EncerrarTreinoDeFreada(); return true; }
            bool re=NaLargadaDoTreinoDeRe();
            bool vaga=NaPartidaDaVaga(out int regiao);
            if(!re&&!vaga&&!NaLargadaDoTreino())return false;
            if(vaga){regiaoDaVaga=regiao;treinoNaVaga.Iniciar(Time.time);}
            else if(re)treinoDeRe.Iniciar(Time.time,car.Root.position.x);
            else treinoDeFreada.Iniciar(Time.time);
            carroDoTreinoDeFreada = car;
            contaDoTreinoDeFreada = jobs.Account;
            slotDoTreinoDeFreada = CostaSlots.Atual;
            if(vaga)
            {
                ShowWorldNotice(L("Reverse into R1 and stop centered for a moment.","Entre de ré na R1, alinhe e mantenha o carro parado."));
                return true;
            }
            if (re)
            {
                ShowWorldNotice(L("Reverse slowly. Stop centered in the yellow zone.", "Vá de ré devagar. Pare no centro da faixa amarela."));
                return true;
            }
            string frear = CostaUi.DicasDeToque || CostaUi.DicasDeControle ? NomeDoAtalho(1,"Brake","Frear") : bindings.Name(1);
            ShowWorldNotice(L($"13–19 km/h · In the yellow zone, hold {frear}.",
                $"13–19 km/h · Na faixa amarela, segure {frear}."));
            return true;
        }

        private void MontarFaixasDoTreinoDeFreada()
        {
            float z = EixoTreinoDeFreada;
            var c = new Color(.27f,.75f,.79f);
            var a = new Color(.93f,.68f,.25f);
            harbor.BatchDecoration(new(Freada.XInicial,.052f,z), new(.16f,.014f,3.12f), c);
            harbor.BatchDecoration(new(CostaTreinoDeRe.Inicio,.052f,z), new(.16f,.014f,3.12f), c);
            harbor.BatchDecoration(new(Freada.IniciarFreio,.052f,z), new(.17f,.014f,3.12f), a);
            harbor.BatchDecoration(new(Freada.FimDaFaixa,.052f,z), new(.17f,.014f,3.12f), a);
            harbor.BatchDecoration(new(CostaTreinoDeRe.Alvo,.052f,z), new(.065f,.014f,2.95f),
                new Color(.91f,.88f,.72f));
            for (int lado=-1;lado<=1;lado+=2)
                harbor.BatchDecoration(new((Freada.IniciarFreio+Freada.FimDaFaixa)*.5f,.052f,z+lado*1.48f),
                    new(Freada.FimDaFaixa-Freada.IniciarFreio,.014f,.14f), a);
        }

        private void ConferirTreinoDeFreada()
        {
            if (TreinoVeicularAtivo &&
                (!ContextoManterTreinoDeFreada || carroDoTreinoDeFreada != car ||
                !ReferenceEquals(contaDoTreinoDeFreada,jobs.Account) || slotDoTreinoDeFreada != CostaSlots.Atual))
                EncerrarTreinoDeFreada();
        }

        private void ObservarTreinoDeFreada(Vector3 anterior,float velocidadeAntes,bool freio,bool nitro)
        {
            if (!TreinoVeicularAtivo) return;
            ConferirTreinoDeFreada();
            if (!TreinoVeicularAtivo) return;
            Vector3 p = car.Root.position;
            if(treinoNaVaga.Ativo)
            {
                ObservarTreinoNaVaga(anterior,p,nitro);
                return;
            }
            if (treinoDeRe.Ativo)
            {
                ObservarTreinoDeRe(anterior, p, nitro);
                return;
            }
            var r = treinoDeFreada.Observar(Time.time,anterior.x,p.x,p.z-EixoTreinoDeFreada,p.y,
                car.Root.forward.x,velocidadeAntes,car.SignedSpeed,freio,nitro,
                car.DriveObstacle != null && car.ImpactNormalSpeed > .40f);
            if (r == Freada.Resposta.Nada) return;
            if (r == Freada.Resposta.Completo)
            {
                string mensagem=ResultadoDoTreinoDeFreada()+RegistrarSeloDaSessao(false);
                EncerrarTreinoDeFreada();
                ShowWorldNotice(mensagem);
                return;
            }
            if (treinoDeFreada.Atual == Freada.Etapa.Inativa) EncerrarTreinoDeFreada();
            ShowWorldNotice(r switch
            {
                Freada.Resposta.Freou => L("Hold the brake until the car stops.","Segure o freio até o carro parar."),
                Freada.Resposta.FreouCedo => L("Too soon · Brake inside the yellow zone.","Cedo demais · Freie na faixa amarela."),
                Freada.Resposta.FreouTarde => L("Too late · Brake inside the yellow zone.","Tarde demais · Freie na faixa amarela."),
                Freada.Resposta.Impacto => L("Run ended · Obstacle in the path.","Treino encerrado · Obstáculo no caminho."),
                Freada.Resposta.Soltou => L("Keep holding the brake until stopped.","Segure o freio até parar."),
                Freada.Resposta.Lento => L("Approach at 13–19 km/h.","Chegue à faixa a 13–19 km/h."),
                Freada.Resposta.Rapido => L("Slow down · No boost during practice.","Vá mais devagar · Sem nitro no treino."),
                _ => L("Run ended · Return to the blue line.","Treino encerrado · Volte à linha azul.")
            });
        }

        private void ObservarTreinoNaVaga(Vector3 anterior,Vector3 atual,bool nitro)
        {
            Vector3 centro=CostaPostosVeiculares.PontoTreinoNaVaga(regiaoDaVaga);
            Vector3 a=anterior-centro,p=atual-centro,f=car.Root.forward,m=car.DimensoesNaVaga;
            var r=treinoNaVaga.Observar(Time.time,a.x,a.z,p.x,p.z,p.y,f.x,f.z,m.z,m.x,
                car.SignedSpeed,nitro,car.DriveObstacle!=null&&car.ImpactNormalSpeed>.40f);
            if(r==CostaTreinoNaVaga.Resposta.Nada)return;
            string msg=r==CostaTreinoNaVaga.Resposta.Completo?
                L($"Parked · {treinoNaVaga.Erro*100f:0} cm · {treinoNaVaga.Angulo:0}°",
                  $"Estacionou · {treinoNaVaga.Erro*100f:0} cm · {treinoNaVaga.Angulo:0}°"):
                r==CostaTreinoNaVaga.Resposta.Rapido?L("Slow down · No boost","Devagar · Sem nitro"):
                r==CostaTreinoNaVaga.Resposta.Impacto?L("Obstacle hit","Tocou um obstáculo"):
                r==CostaTreinoNaVaga.Resposta.Expirou?L("Parking time expired","Tempo de estacionamento acabou"):
                L("Keep within the parking area","Mantenha-se na área da garagem");
            if(r==CostaTreinoNaVaga.Resposta.Completo)
                msg+=treinoNaVaga.Medalha==3?L(" · Gold"," · Ouro"):
                    treinoNaVaga.Medalha==2?L(" · Silver"," · Prata"):L(" · Bronze"," · Bronze");
            EncerrarTreinoDeFreada();
            ShowWorldNotice(msg);
        }

        private void ObservarTreinoDeRe(Vector3 anterior, Vector3 p, bool nitro)
        {
            var r = treinoDeRe.Observar(Time.time, anterior.x, p.x, p.z - EixoTreinoDeFreada, p.y,
                car.Root.forward.x, car.SignedSpeed, nitro, car.DriveObstacle != null && car.ImpactNormalSpeed > .40f);
            if (r == CostaTreinoDeRe.Resposta.Nada) return;
            string mensagem;
            if (r == CostaTreinoDeRe.Resposta.Completo)
            {
                if (!ReferenceEquals(contaDoRecordeDeRe, contaDoTreinoDeFreada) || slotDoRecordeDeRe != slotDoTreinoDeFreada ||
                    carroDoRecordeDeRe != car || preparoDoRecordeDeRe != car.Build)
                {
                    recordeDeRe = default;
                    contaDoRecordeDeRe = contaDoTreinoDeFreada;
                    slotDoRecordeDeRe = slotDoTreinoDeFreada;
                    carroDoRecordeDeRe = car;
                    preparoDoRecordeDeRe = car.Build;
                }
                bool recorde = recordeDeRe.Registrar(treinoDeRe.Erro, treinoDeRe.Duracao);
                mensagem = L($"Reverse complete · error {treinoDeRe.Erro*100f:0} cm · {treinoDeRe.Duracao:0.0}s",
                    $"Ré concluída · erro {treinoDeRe.Erro*100f:0} cm · {treinoDeRe.Duracao:0.0}s") +
                    (recorde ? L(" · Session best", " · Melhor da sessão") : "")+RegistrarSeloDaSessao(true);
            }
            else mensagem = r switch
            {
                CostaTreinoDeRe.Resposta.Rapido => L("Reverse more slowly. No boost.", "Vá de ré mais devagar. Sem nitro."),
                CostaTreinoDeRe.Resposta.Impacto => L("Obstacle hit · Practice ended.", "Tocou um obstáculo · Treino encerrado."),
                CostaTreinoDeRe.Resposta.Expirou => L("Time's up · Return to the blue line.", "Tempo acabou · Volte à linha azul."),
                _ => L("Keep aligned in the parking lane.", "Mantenha o carro alinhado na faixa de manobra.")
            };
            EncerrarTreinoDeFreada();
            ShowWorldNotice(mensagem);
        }

        private string ResultadoDoTreinoDeFreada()
        {
            string atual = L($"Stopped in {treinoDeFreada.Distancia:0.0} m · {treinoDeFreada.Velocidade*3.6f:0} km/h",
                $"Parou em {treinoDeFreada.Distancia:0.0} m · {treinoDeFreada.Velocidade*3.6f:0} km/h");
            if (carroDoTreinoDeFreada == null || contaDoTreinoDeFreada == null) return atual;
            if (!ReferenceEquals(contaDoMelhorFreio, contaDoTreinoDeFreada) || slotDoMelhorFreio != slotDoTreinoDeFreada ||
                carroDoMelhorFreio != carroDoTreinoDeFreada || preparoDoMelhorFreio != carroDoTreinoDeFreada.Build)
            {
                contaDoMelhorFreio = contaDoTreinoDeFreada;
                slotDoMelhorFreio = slotDoTreinoDeFreada;
                carroDoMelhorFreio = carroDoTreinoDeFreada;
                preparoDoMelhorFreio = carroDoTreinoDeFreada.Build;
                melhorFreio = float.PositiveInfinity;
            }
            float indice = Freada.IndiceDaParada(treinoDeFreada.Distancia, treinoDeFreada.Velocidade);
            if (!float.IsFinite(indice)) return atual;
            bool melhorou = indice < melhorFreio - .005f;
            if (melhorou) melhorFreio = indice;
            return melhorou ? atual + L(" · Session best", " · Melhor da sessão") :
                atual + L($" · Best {melhorFreio:0.0} m (18 km/h equiv.)", $" · Melhor {melhorFreio:0.0} m (equiv. 18 km/h)");
        }

        private void EncerrarTreinoDeFreada()
        {
            treinoDeFreada.Cancelar();
            treinoDeRe.Cancelar();
            treinoNaVaga.Cancelar();regiaoDaVaga=-1;
            carroDoTreinoDeFreada = null;
            contaDoTreinoDeFreada = null;
        }
    }
}
