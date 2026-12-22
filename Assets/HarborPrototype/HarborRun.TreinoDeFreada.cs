using UnityEngine;
using static CostaLivre.CostaText;
using Freada = CostaLivre.CostaTreinoDeFreada;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Freada treinoDeFreada;
        private CostaVehicle carroDoTreinoDeFreada;
        private CostaLedger.Account contaDoTreinoDeFreada;
        private int slotDoTreinoDeFreada;
        private static float EixoTreinoDeFreada => CostaCity.PatioTerminalCalado.center.y;

        private bool ContextoTreinoDeFreada => !inMenu && overlay == FieldOverlay.None && ContextoManterTreinoDeFreada;

        private bool ContextoManterTreinoDeFreada => Lazer22ContextoValido && car != null && CanUseDrivingControls &&
            !car.IsBike && !car.Wrecked && !car.FuelBurning && !car.AcrobaciaPendente &&
            !photoActive && !usandoJet && !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot &&
            !worldLoadFailed && !pursuit && wantedLevel == 0 && jobs?.Account != null && !despachoDeCalado.Ativo;

        private bool NaLargadaDoTreino()
        {
            Vector3 p = car.Root.position;
            return Freada.NoInicio(p.x,p.z-EixoTreinoDeFreada,p.y,car.Root.forward.x,car.SignedSpeed);
        }

        private string DicaTreinoDeFreada(string usar) => !ContextoTreinoDeFreada ? "" :
            treinoDeFreada.Atual != Freada.Etapa.Inativa ? textoConducao.Acao(usar,L("End braking practice","Encerrar treino de freada")) :
            NaLargadaDoTreino() ? textoConducao.Acao(usar,L("Practice a controlled stop","Treinar freada controlada")) : "";

        private bool UsarTreinoDeFreada()
        {
            if (!ContextoTreinoDeFreada) return false;
            if (treinoDeFreada.Atual != Freada.Etapa.Inativa) { EncerrarTreinoDeFreada(); return true; }
            if (!NaLargadaDoTreino()) return false;
            treinoDeFreada.Iniciar(Time.time);
            carroDoTreinoDeFreada = car;
            contaDoTreinoDeFreada = jobs.Account;
            slotDoTreinoDeFreada = CostaSlots.Atual;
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
            harbor.BatchDecoration(new(Freada.IniciarFreio,.052f,z), new(.17f,.014f,3.12f), a);
            harbor.BatchDecoration(new(Freada.FimDaFaixa,.052f,z), new(.17f,.014f,3.12f), a);
            for (int lado=-1;lado<=1;lado+=2)
                harbor.BatchDecoration(new((Freada.IniciarFreio+Freada.FimDaFaixa)*.5f,.052f,z+lado*1.48f),
                    new(Freada.FimDaFaixa-Freada.IniciarFreio,.014f,.1f), a);
        }

        private void ConferirTreinoDeFreada()
        {
            if (treinoDeFreada.Atual != Freada.Etapa.Inativa &&
                (!ContextoManterTreinoDeFreada || carroDoTreinoDeFreada != car ||
                !ReferenceEquals(contaDoTreinoDeFreada,jobs.Account) || slotDoTreinoDeFreada != CostaSlots.Atual))
                EncerrarTreinoDeFreada();
        }

        private void ObservarTreinoDeFreada(Vector3 anterior,float velocidadeAntes,bool freio,bool nitro)
        {
            if (treinoDeFreada.Atual == Freada.Etapa.Inativa) return;
            ConferirTreinoDeFreada();
            if (treinoDeFreada.Atual == Freada.Etapa.Inativa) return;
            Vector3 p = car.Root.position;
            var r = treinoDeFreada.Observar(Time.time,anterior.x,p.x,p.z-EixoTreinoDeFreada,p.y,
                car.Root.forward.x,velocidadeAntes,car.SignedSpeed,freio,nitro,
                car.DriveObstacle != null && car.ImpactNormalSpeed > .40f);
            if (r == Freada.Resposta.Nada) return;
            if (treinoDeFreada.Atual == Freada.Etapa.Inativa) EncerrarTreinoDeFreada();
            ShowWorldNotice(r switch
            {
                Freada.Resposta.Freou => L("Hold the brake until the car stops.","Segure o freio até o carro parar."),
                Freada.Resposta.Completo => L($"Stopped in {treinoDeFreada.Distancia:0.0} m · {treinoDeFreada.Velocidade*3.6f:0} km/h",
                    $"Parou em {treinoDeFreada.Distancia:0.0} m · {treinoDeFreada.Velocidade*3.6f:0} km/h"),
                Freada.Resposta.FreouCedo => L("Too soon · Brake inside the yellow zone.","Cedo demais · Freie na faixa amarela."),
                Freada.Resposta.FreouTarde => L("Too late · Brake inside the yellow zone.","Tarde demais · Freie na faixa amarela."),
                Freada.Resposta.Impacto => L("Run ended · Obstacle in the path.","Treino encerrado · Obstáculo no caminho."),
                Freada.Resposta.Soltou => L("Keep holding the brake until stopped.","Segure o freio até parar."),
                Freada.Resposta.Lento => L("Approach at 13–19 km/h.","Chegue à faixa a 13–19 km/h."),
                Freada.Resposta.Rapido => L("Slow down · No boost during practice.","Vá mais devagar · Sem nitro no treino."),
                _ => L("Run ended · Return to the blue line.","Treino encerrado · Volte à linha azul.")
            });
        }

        private void EncerrarTreinoDeFreada()
        {
            treinoDeFreada.Cancelar();
            carroDoTreinoDeFreada = null;
            contaDoTreinoDeFreada = null;
        }
    }
}
