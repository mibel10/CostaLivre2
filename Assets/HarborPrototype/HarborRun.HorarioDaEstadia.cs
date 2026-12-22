using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool CotarHorarioDaEstadia(out double horario, out int hora)
        {
            horario = soloDaySeconds;
            hora = 0;
            return crouching && grounded && !Sliding && rollClock <= 0f && knockbackTimer <= 0 &&
                !photoActive && !pursuit && wantedLevel == 0 && !trocandoSlot && Lazer22Livre &&
                !AberturaAtiva && !UsandoPlanoSolo && !BecoAtivo && !EventoSantaLuzAtivo &&
                !mototaxiDaMare.Ativo && !bandejaDoMorro.Ativa &&
                CostaHorarioDaEstadia.ProximaVirada(soloDaySeconds,
                    HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour), HarborDaylight.DaySeconds,
                    HarborDaylight.CycleSeconds, out horario, out hora);
        }

        private string DicaDaEstadia(string usar)
        {
            bool outraHora = CotarHorarioDaEstadia(out _, out int hora);
            return textoConducao.Acao(usar, outraHora
                ? hora == 6 ? L("Rest to 06:00 · $", "Descansar até 06:00 · $") + CostaMotels.StayPrice
                            : L("Rest to 18:00 · $", "Descansar até 18:00 · $") + CostaMotels.StayPrice
                : L("Motel Rest · $", "Descansar no Motel · $") + CostaMotels.StayPrice);
        }
    }
}
