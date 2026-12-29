using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Diante da bancada de calibração já existente. Só P1 a pé.
        private static readonly Vector3 PontoDaVistoria = CostaBuildTuning.CityWorkshop + new Vector3(-6.05f, .06f, -.78f);
        private static readonly Vector3 CentroDaVagaDeVistoria = CostaBuildTuning.CityWorkshop + new Vector3(-2.8f, .06f, 0f);

        private bool PodeConsultarVistoria(Vector3 pos) =>
            (pos - PontoDaVistoria).sqrMagnitude <= 1.12f * 1.12f &&
            Lazer22Livre && car == null && grounded && !Sliding && rollClock <= 0f &&
            !photoActive && !usandoJet && !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot &&
            !worldLoadFailed && !pursuit && wantedLevel == 0 && jobs?.Account != null;

        private string DicaVistoria(Vector3 pos, string usar) => PodeConsultarVistoria(pos)
            ? textoConducao.Acao(usar, L("Inspect parked vehicle", "Consultar vistoria")) : "";

        private bool UsarVistoria()
        {
            if (!PodeConsultarVistoria(player.transform.position)) return false;
            if (cars == null) return false;
            CostaVehicle escolhido = null;
            int indice = -1;
            float distancia = float.PositiveInfinity;
            float outraDistancia = float.PositiveInfinity;
            for (int i = 0; i < Mathf.Min(cars.Length, CostaVehicle.GarageSize); i++)
            {
                if (!PossuiNaColecao(jobs.Account.OwnedVehiclesMask, i) || !CostaPostosVeiculares.Civil(i)) continue;
                CostaVehicle v = cars[i];
                if (v?.Root == null || !v.Root.gameObject.activeInHierarchy) continue;
                Vector3 n = v.Root.position - CentroDaVagaDeVistoria;
                float d = CostaVistoriaCosteira.PosicaoNaVaga(n.x, n.y, n.z, v.Speed, v.AcrobaciaPendente);
                if (d < distancia)
                {
                    outraDistancia = distancia;
                    distancia = d;
                    escolhido = v;
                    indice = i;
                }
                else if (d < outraDistancia) outraDistancia = d;
            }
            if (escolhido == null)
                ShowWorldNotice(L("Park your own vehicle between the yellow lift posts.",
                    "Estacione um veículo seu entre as colunas amarelas."));
            else if (CostaVistoriaCosteira.Ambigua(distancia, outraDistancia))
                ShowWorldNotice(L("Leave just one vehicle in the inspection bay.", "Deixe só um veículo na vaga de vistoria."));
            else
            {
                var estado = CostaLedger.EstadoDaFrota(jobs.Account, indice);
                int tanque = CostaVistoriaCosteira.Percentual(estado.Combustivel);
                int desgaste = CostaVistoriaCosteira.Percentual(estado.desgaste);
                int pneus = CostaVistoriaCosteira.Pneus(escolhido.TireMask);
                var dano = escolhido.Damage;
                var prioridade = CostaVistoriaCosteira.Prioridade(escolhido.Wrecked, escolhido.FuelBurning,
                    pneus, dano.x, dano.y, tanque, desgaste);
                ShowWorldNotice(prioridade switch
                {
                    5 => L("Total loss · Do not drive", "Perda total · Não dirija"),
                    4 => L("Fire · Keep away from the vehicle", "Incêndio · Afaste-se do veículo"),
                    3 => L($"Flat tires: {pneus} · Repair first", $"Pneus furados: {pneus} · Repare antes de sair"),
                    2 => L("Body damage · Visit the workshop", "Carroceria danificada · Passe na oficina"),
                    1 => L($"Low fuel: {tanque}% · Refuel", $"Combustível baixo: {tanque}% · Abasteça"),
                    0 => L($"High wear: {desgaste}% · Service due", $"Desgaste alto: {desgaste}% · Faça a revisão"),
                    _ => L($"Inspection clear · Fuel: {tanque}% · Wear: {desgaste}%",
                        $"Vistoria em dia · Tanque: {tanque}% · Desgaste: {desgaste}%")
                });
            }
            return true;
        }
    }
}
