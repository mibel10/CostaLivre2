using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool PodeConsultarProfissoes => CanResume() && !CenaLocalIsolada &&
            !tutorialDaBalsaAtivo && (session?.Online == true
                ? !session.UsesChaosRounds : CampanhaPrincipalPausada);

        private void AbrirGuiaDeProfissoes()
        {
            if (!PodeConsultarProfissoes) return;
            ResumeRun();
            OpenOverlay(FieldOverlay.Profissoes);
        }

        private static string NomeProfissao21(int indice) => indice switch
        {
            0 => L("Taxi driver", "Taxista"),
            1 => L("Courier", "Entregador"),
            2 => L("Private driver", "Motorista particular"),
            3 => L("Freight driver", "Caminhoneiro"),
            4 => L("Tow operator", "Guincho"),
            5 => L("Mechanic", "Mecânico"),
            _ => L("Emergency response", "Serviços de emergência")
        };

        private static string DicaProfissao21(int indice) => indice switch
        {
            0 => L("Stop for a fare and take the passenger to the destination.", "Pare para pegar um passageiro e leve-o ao destino."),
            1 => L("Pick up packages and reach their addresses on time.", "Pegue as encomendas e chegue aos endereços a tempo."),
            2 => L("Pick up a client and prioritize a smooth ride.", "Busque o cliente e priorize uma direção suave."),
            3 => L("Load at the depot and deliver in the truck or a utility vehicle.", "Carregue no pátio e entregue com o caminhão ou um utilitário."),
            4 => L("Take recovery jobs or tow an owned car with permission.", "Faça resgates ou use o guincho para mover um carro autorizado."),
            5 => L("Take on a roadside repair assignment.", "Aceite um chamado de reparo na rua."),
            _ => L("Borrow the ambulance and bring the patient to the hospital.", "Pegue a ambulância e leve o paciente ao hospital.")
        };

        private Vector3 BaseProfissao21(int indice) => indice switch
        {
            0 => CostaSideJobs.TaxiStand,
            1 => CostaSideJobs.DeliveryHub,
            2 => CostaSideJobs.PrivateStand,
            3 => PontoEntradaCarga21(0),
            4 => PontoEntradaCarga21(1),
            5 => PontoEntradaServico21(0),
            _ => PontoEntradaServico21(1)
        };

        private bool TemProfissaoAtiva => sideJobs?.Active == true || Carga21Ativa || Servico21Ativo;
        private bool LivreParaTransporte21 => !Carga21Ativa && VistaCarga21?.p != 1 && !Servico21Ativo &&
            !RachaEmCurso && CheckpointDaTemporada == null && CheckpointDaProva == null;

        private void EncerrarProfissoes21()
        {
            if (sideJobs?.Active == true)
            {
                if (session.Online) session.Request("side_job_cancel");
                else sideJobs.Cancel();
            }
            if (Carga21Ativa) CancelarCarga21();
            if (Servico21Ativo) CancelarServico21();
        }

        private void DesenharGuiaDeProfissoes()
        {
            bool ativo = TemProfissaoAtiva;
            DrawServiceFrame(L("PROFESSIONS · FREE ROAM", "PROFISSÕES · MODO LIVRE"), ativo ? 490 : 440, temaPausa: true);
            if (overlay != FieldOverlay.Profissoes)
            {
                EndServiceFrame();
                return;
            }
            menu.GaragemTexto(new Rect(15, 48, 580, 31),
                L("Set your GPS, then accept the job when you arrive.",
                  "Marque no GPS e aceite o serviço quando chegar."));
            for (int indice = 0; indice < 7; ++indice)
            {
                float y = 84 + indice * 49;
                string nome = NomeProfissao21(indice);
                menu.GaragemCartao(new Rect(14, y, 588, 44));
                menu.GaragemTexto(new Rect(24, y, 424, 24), nome, destaque: true);
                menu.GaragemTexto(new Rect(24, y + 23, 424, 20), DicaProfissao21(indice));
                if (!menu.GaragemBotao(new Rect(477, y + 4, 119, 36),
                    L("Set GPS", "Marcar GPS"), 0x3D1010 + indice, centralizar: true))
                    continue;
                cityMap.Marcar(BaseProfissao21(indice), nome);
                CloseOverlay();
                EndServiceFrame();
                return;
            }
            if (ativo && menu.GaragemBotao(new Rect(14, 438, 588, 41),
                L("End current job", "Encerrar serviço atual"), 0x3D1017, centralizar: true))
            {
                EncerrarProfissoes21();
                CloseOverlay();
            }
            EndServiceFrame();
        }
    }
}
