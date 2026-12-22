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
        private (int Preco, bool Manutencao, int Parcial, bool Pt) chaveDaCotacaoVeicular;
        private string textoDaCotacaoVeicular;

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
            proximaGravacaoVeicular = Time.unscaledTime + (jobs.Ledger.IniciarGravacaoDeRodagem() ? 18f : 1f);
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

        private bool PodeAbastecerParcial => IsSinglePlayer && secondPlayer == null && !session.Online;

        private bool CotarServicoDoVeiculo(out bool manutencao, out int preco, out int parcial)
        {
            preco = 0;
            parcial = -1;
            manutencao = false;
            if (!CondicaoVeicularAtiva || vehicleMotion.Active || car.Wrecked || car.FuelBurning ||
                car.AcrobaciaPendente) return false;
            var estado = CondicaoAtualDoVeiculo();
            if (CostaPostosVeiculares.Cotar(car.Root.position, car.Speed, false, estado, out preco))
            {
                if (PodeAbastecerParcial && estado.CotarAbastecimentoParcial(jobs.Credits, out int custo, out var tanque))
                {
                    preco = custo;
                    parcial = Mathf.RoundToInt(tanque.Combustivel * 100f);
                }
                return true;
            }
            manutencao = true;
            return CostaPostosVeiculares.Cotar(car.Root.position, car.Speed, true, estado, out preco);
        }

        private string PromptServicoVeicular(string use)
        {
            if (!CotarServicoDoVeiculo(out bool manutencao, out int preco, out int parcial)) return "";
            var cotacao = (Preco: preco, Manutencao: manutencao, Parcial: parcial, Pt: Portuguese);
            if (textoDaCotacaoVeicular == null || chaveDaCotacaoVeicular != cotacao)
            {
                chaveDaCotacaoVeicular = cotacao;
                string acao = manutencao ? L("Service · ", "Fazer revisão · ") : L("Refuel · ", "Abastecer · ");
                textoDaCotacaoVeicular = parcial >= 0
                    ? L($"Partial refuel · {Money(preco)} · Tank to {parcial}%",
                        $"Abastecer parcial · {Money(preco)} · Tanque até {parcial}%")
                    : acao + Money(preco);
            }
            return textoConducao.Acao(use, textoDaCotacaoVeicular);
        }

        private bool UsarServicoDoVeiculo()
        {
            if (!CotarServicoDoVeiculo(out bool manutencao, out int preco, out _)) return false;
            if (session.Online)
                session.PedirServicoVeicular(manutencao);
            else if (jobs.Ledger.ComprarServicoVeicular(jobs.Account, IndiceCivilDaCondicao(),
                CondicaoAtualDoVeiculo(), manutencao, 0, out var pronto, permitirParcialSolo: PodeAbastecerParcial))
            {
                effects.Play(Cue.Purchase, .30f);
                int percentual = Mathf.RoundToInt((manutencao ? pronto.desgaste : pronto.Combustivel) * 100f);
                ShowWorldNotice(manutencao
                    ? L($"Serviced · Wear {percentual}%", $"Revisão feita · Desgaste {percentual}%")
                    : L($"Refueled · Tank {percentual}%", $"Abastecido · Tanque {percentual}%"));
            }
            else if (jobs.Credits < preco)
            {
                string falta = Money(preco - jobs.Credits);
                ShowWorldNotice(L($"Cash short by {falta}", $"Faltam {falta} em dinheiro"));
            }
            else
                ShowWorldNotice(L("Could not save the service", "Não foi possível salvar o serviço"));
            return true;
        }
    }
}
