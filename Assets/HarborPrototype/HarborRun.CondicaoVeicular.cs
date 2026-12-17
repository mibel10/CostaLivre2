using UnityEngine;
using static CostaLivre.CostaText;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaVehicle condicaoVeiculoConsultado;
        private int condicaoIndice = -1;
        private float proximaGravacaoVeicular;
        private int combustivelHud = -1, desgasteHud = -1;
        private bool idiomaCondicao;
        private string condicaoHud = "";

        private int IndiceCivilDaCondicao()
        {
            if (condicaoVeiculoConsultado == car)
                return condicaoIndice;
            condicaoVeiculoConsultado = car;
            int i = car != null ? System.Array.IndexOf(cars, car) : -1;
            condicaoIndice = CostaPostosVeiculares.Civil(i) ? i : -1;
            return condicaoIndice;
        }

        private bool CondicaoVeicularAtiva =>
            CanUseDrivingControls && (session.Online ? session.TemCondicaoVeicular : CampanhaPrincipalPausada &&
                !UsandoPlanoSolo && !AberturaAtiva && !tutorialDaBalsaAtivo && !FreteAtivo &&
                IndiceCivilDaCondicao() >= 0);

        private CostaCondicaoVeicular.Estado CondicaoAtualDoVeiculo() => CondicaoVeicularAtiva
            ? session.Online ? session.CondicaoDoPiloto : CostaLedger.EstadoDaFrota(jobs.Account, IndiceCivilDaCondicao())
            : default;

        private void RegistrarRodagemSolo(CostaCondicaoVeicular.Estado estado, Vector3 anterior)
        {
            Vector3 deslocamento = car.Root.position - anterior;
            float metros = Mathf.Sqrt(deslocamento.x * deslocamento.x + deslocamento.z * deslocamento.z);
            if (!car.PercorreuNoDrive || metros < .0001f ||
                !estado.Rodar(metros, car.Speed, car.NitroActive, car.IsBike, car.Drifting)) return;
            jobs.Ledger.RegistrarCondicaoVeicular(jobs.Account, IndiceCivilDaCondicao(), estado);
            if (Time.unscaledTime < proximaGravacaoVeicular) return;
            proximaGravacaoVeicular = Time.unscaledTime + 18f;
            jobs.Ledger.GravarCondicaoVeicular();
        }

        private string ResumoCondicaoVeicular()
        {
            if (!CondicaoVeicularAtiva) return "";
            var estado = CondicaoAtualDoVeiculo();
            int tanque = Mathf.RoundToInt(estado.Combustivel * 100f);
            int desgaste = Mathf.RoundToInt(estado.desgaste * 100f);
            if (combustivelHud != tanque || desgasteHud != desgaste || idiomaCondicao != Portuguese)
            {
                combustivelHud = tanque;
                desgasteHud = desgaste;
                idiomaCondicao = Portuguese;
                condicaoHud = tanque <= 1
                    ? L($"Fuel {tanque}% · Wear {desgaste}% · Limp mode",
                        $"Combustível {tanque}% · Desgaste {desgaste}% · Marcha de emergência")
                    : L($"Fuel {tanque}% · Wear {desgaste}%", $"Combustível {tanque}% · Desgaste {desgaste}%");
            }
            return condicaoHud;
        }

        private bool CotarServicoDoVeiculo(out bool manutencao, out int preco)
        {
            preco = 0;
            manutencao = false;
            if (!CondicaoVeicularAtiva || vehicleMotion.Active || car.Wrecked || car.FuelBurning ||
                car.AcrobaciaPendente) return false;
            var estado = CondicaoAtualDoVeiculo();
            if (CostaPostosVeiculares.Cotar(car.Root.position, car.Speed, false, estado, out preco))
                return true;
            manutencao = true;
            return CostaPostosVeiculares.Cotar(car.Root.position, car.Speed, true, estado, out preco);
        }

        private string PromptServicoVeicular(string use)
        {
            if (!CotarServicoDoVeiculo(out bool manutencao, out int preco)) return "";
            string acao = manutencao ? L("Service · ", "Fazer revisão · ") : L("Refuel · ", "Abastecer · ");
            return textoConducao.Acao(use, acao + "$" + preco);
        }

        private bool UsarServicoDoVeiculo()
        {
            if (!CotarServicoDoVeiculo(out bool manutencao, out int preco)) return false;
            if (session.Online)
                session.PedirServicoVeicular(manutencao);
            else if (jobs.Ledger.ComprarServicoVeicular(jobs.Account, IndiceCivilDaCondicao(),
                CondicaoAtualDoVeiculo(), manutencao, 0, out _))
            {
                effects.Play(Cue.Purchase, .30f);
                ShowWorldNotice(manutencao ? L("Vehicle serviced", "Revisão concluída") :
                    L("Tank filled", "Tanque abastecido"));
            }
            else
                ShowWorldNotice(jobs.Credits < preco ? L("Not enough cash", "Dinheiro insuficiente") :
                    L("Could not save the service", "Não foi possível salvar o serviço"));
            return true;
        }
    }
}
