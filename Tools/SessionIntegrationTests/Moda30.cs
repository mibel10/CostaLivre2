using System;
using System.IO;
using System.Globalization;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarGuardaRoupa30()
        {
            var pasta = Directory.CreateTempSubdirectory("costa-moda30-");
            try
            {
                int visuaisTestados = 0;
                for (int cidade = 0; cidade < CostaFashion.Cities; cidade++)
                for (int categoria = 0; categoria < CostaFashion.Slots; categoria++)
                for (int cor = 0; cor < CostaFashion.Colors; cor++)
                {
                    var slot = (CostaFashion.Slot)categoria;
                    var peca = CostaFashion.ForCity(cidade, slot);
                    long visual = CostaFashion.Choose(0, slot, peca.Id, cor);
                    string texto = visual.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    int possuidas = CostaFashion.Bit(peca.Id);
                    Verificar(CostaFashion.LerVisualSalvo(texto, possuidas, out long lido) && lido == visual,
                        "preset preserva peça e cor");
                    Verificar(!CostaFashion.LerVisualSalvo(texto, 0, out _), "preset não entrega item");
                    Verificar(CostaFashion.SelecaoDaPeca(lido, slot, -1) == (cidade, cor), "guarda-roupa segue a peça e a cor");
                    int outraLoja = (cidade + 1) % CostaFashion.Cities;
                    Verificar(CostaFashion.SelecaoDaPeca(lido, slot, outraLoja) == (outraLoja, 0),
                        "provador de loja não troca o catálogo da região");
                    visuaisTestados++;
                }
                foreach (string invalido in new[] { "", " ", "-1", "1", "2", "3", "99999999999999", "4398046511104" })
                    Verificar(!CostaFashion.LerVisualSalvo(invalido, CostaFashion.InventoryMask, out _), "preset inválido ignorado");
                Verificar(CostaFashion.LerVisualSalvo("0", 0, out long original) && original == 0, "preset civil original válido");

                string livroDaModa30 = Path.Combine(pasta.FullName, "moda30");
                var moda30 = new CostaLedger(livroDaModa30);
                var perfil30 = moda30.Get("solo", 1000);
                var camisa30 = CostaFashion.ForCity(0, CostaFashion.Slot.Top);
                long conjunto30 = CostaFashion.Choose(0, CostaFashion.Slot.Top, camisa30.Id, 2);
                Verificar(!moda30.EquipFashion(perfil30, conjunto30) && perfil30.fashionEquipped == 0, "sem peça não equipa");
                Verificar(moda30.BuyFashion(perfil30, camisa30.Id) && perfil30.cash == 1000 - camisa30.Price, "compra cobra apenas uma vez");
                Verificar(CostaFashion.LerVisualSalvo(conjunto30.ToString(CultureInfo.InvariantCulture), perfil30.fashionOwned, out long previu30) &&
                    perfil30.fashionEquipped == 0, "prévia não muda a roupa aplicada");
                Verificar(moda30.EquipFashion(perfil30, previu30), "confirma equipar prévia");
                var modaReaberta30 = new CostaLedger(livroDaModa30).ContaSoloExistente;
                Verificar(modaReaberta30 != null && modaReaberta30.fashionEquipped == conjunto30 &&
                    modaReaberta30.cash == 1000 - camisa30.Price, "roupa aplicada e saldo após reabrir");
                Console.WriteLine($"Guarda-roupa: {visuaisTestados} combinações, registros inválidos, prévia, compra e persistência conferidos.");
            }
            finally { pasta.Delete(true); }
        }
    }
}
