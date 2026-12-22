using UnityEngine;
using static CostaLivre.CostaText;
using Opcao = CostaLivre.CostaPorcoesDaCidade.Opcao;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private (string Tecla, Opcao Tipo, bool Restaurante, bool Pt, int Preco, int Vida) chaveDoBalcao;
        private string linhaDoBalcao;
        private bool PodeEscolherPorcao => Lazer22Livre && car == null && grounded &&
            encounter != null && encounter.Health > 0 && jobs?.Account != null;

        private (Opcao Tipo, int Preco, int Vida, float Folego) EscolherPorcao(bool restaurante)
        {
            int faltaVida = encounter.MaximumHealth - encounter.Health;
            float faltaFolego = MaxStamina > 0f ? Mathf.Clamp01(1f - stamina / MaxStamina) : 0f;
            int precoMenor = CotarNaCidade(restaurante ? 34 : 18, 0);
            int precoCompleto = CotarNaCidade(restaurante ? 65 : 35, 0);
            int vidaMenor = restaurante ? 30 : 15;
            float folegoMenor = restaurante ? .40f : .20f;
            Opcao tipo = CostaPorcoesDaCidade.Escolher(faltaVida, faltaFolego, jobs.Credits, precoCompleto,
                precoMenor, vidaMenor, folegoMenor);
            return tipo switch
            {
                Opcao.Pequeno => (tipo, precoMenor, Mathf.Min(faltaVida, vidaMenor), folegoMenor),
                Opcao.Completo => (tipo, precoCompleto, Mathf.Min(faltaVida, restaurante ? 70 : 35),
                    restaurante ? .85f : .45f),
                _ => (tipo, precoMenor, 0, 0f)
            };
        }

        private string PromptPorcao(CostaWorldInteractive.Node node, string usar)
        {
            if (node.Kind != CostaWorldInteractive.NodeKind.Food ||
                (node.Id != "food_santaluz" && node.Id != "food_calado") ||
                !PodeEscolherPorcao || !CostaWorldInteractive.IsOpen(node, InteriorHour))
                return null;

            bool restaurante = node.Id == "food_calado";
            var porcao = EscolherPorcao(restaurante);
            var chave = (usar, porcao.Tipo, restaurante, Portuguese, porcao.Preco, porcao.Vida);
            if (linhaDoBalcao != null && chaveDoBalcao == chave) return linhaDoBalcao;
            chaveDoBalcao = chave;
            linhaDoBalcao = porcao.Tipo switch
            {
                Opcao.SemNecessidade => L("Health and stamina full · No order needed",
                    "Vida e fôlego cheios · Não precisa pedir"),
                Opcao.SemDinheiro => L($"Not enough cash · From ${porcao.Preco}",
                    $"Dinheiro insuficiente · A partir de ${porcao.Preco}"),
                _ => L($"{usar} {NomeDaPorcao(restaurante, porcao.Tipo)} · ${porcao.Preco} · +{porcao.Vida} HP",
                    $"{usar} {NomeDaPorcao(restaurante, porcao.Tipo)} · ${porcao.Preco} · +{porcao.Vida} Vida")
            };
            return linhaDoBalcao;
        }

        private static string NomeDaPorcao(bool restaurante, Opcao tipo) => tipo == Opcao.Pequeno
            ? restaurante ? L("Half plate", "Meio prato") : L("Small snack", "Lanche pequeno")
            : restaurante ? L("Full plate", "Prato feito") : L("Snack & coffee", "Lanche e café");

        private bool ComprarPorcao(int precoBase)
        {
            if (precoBase is not (35 or 65) || !PodeEscolherPorcao) return false;
            bool restaurante = precoBase == 65;
            var porcao = EscolherPorcao(restaurante);
            if (porcao.Tipo == Opcao.SemNecessidade)
            {
                ShowWorldNotice(L("You're already rested. Nothing charged.", "Você já está bem. Nada foi cobrado."));
                return true;
            }
            if (porcao.Tipo == Opcao.SemDinheiro || !TrySpendSolo(porcao.Preco))
            {
                if (porcao.Tipo == Opcao.SemDinheiro)
                    ShowWorldNotice(L("Not enough cash!", "Dinheiro insuficiente!"));
                return true;
            }
            RegistrarCompraDaCidade(0);
            encounter.RestoreHealth(porcao.Vida);
            stamina = Mathf.Min(MaxStamina, stamina + MaxStamina * porcao.Folego);
            worldInteractive?.AddReputation(player.transform.position, 10);
            string nome = NomeDaPorcao(restaurante, porcao.Tipo);
            ShowWorldNotice(L($"{nome} (-${porcao.Preco} · +{porcao.Vida} HP)",
                $"{nome} (-${porcao.Preco} · +{porcao.Vida} Vida)"));
            return true;
        }
    }
}
