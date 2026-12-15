using UnityEngine;
using Troca = CostaLivre.CostaCicloDeCena.Troca;

namespace CostaLivre
{
    // Usa o diretório temporário do percurso e o arquivo real de seleção dos
    // saves. Só a aceitação da cena pelo engine é simulada.
    internal static class TrocaDeCena
    {
        internal static void Testar()
        {
            int testes = 0;
            void Exigir(bool passou, string motivo)
            {
                if (!passou) throw new Exception(motivo);
                testes++;
            }

            string trava = Path.Combine(Application.persistentDataPath, "CostaSlotSelecionado.writer-lock");
            FileStream Travar() => File.Open(trava, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            CostaSlots.AtivarSelecionado();
            Exigir(CostaSlots.Atual == 0, "Seleção inicial");
            using (var cena = new CostaCicloDeCena())
            {
                bool abriu = false;
                using (Travar())
                    Exigir(cena.TrocarSlot(0, 1, CostaSlots.Selecionar, () => abriu = true) == Troca.Recusada &&
                        !abriu && !cena.Saindo, "Não recarregar se falhar a gravação");
                Exigir(cena.TrocarSlot(0, 1, CostaSlots.Selecionar, () => false) == Troca.Recusada,
                    "Unity recusou a cena");
                CostaSlots.AtivarSelecionado();
                Exigir(CostaSlots.Atual == 0, "Rollback do arquivo de seleção");
                try { cena.TrocarSlot(0, 2, CostaSlots.Selecionar, () => throw new InvalidOperationException()); }
                catch (InvalidOperationException) { }
                CostaSlots.AtivarSelecionado();
                Exigir(!cena.Saindo && CostaSlots.Atual == 0, "Rollback em exceção");
                Exigir(cena.TrocarSlot(0, 1, CostaSlots.Selecionar, () => true) == Troca.Aceita &&
                    CostaSlots.Atual == 0 && cena.Saindo, "A cena antiga mantém o livro e as chaves originais");
                Exigir(cena.TrocarSlot(0, 2, CostaSlots.Selecionar, () => true) == Troca.Recusada,
                    "Não substituir escolha já aceita");
            }
            CostaSlots.AtivarSelecionado();
            Exigir(CostaSlots.Atual == 1, "Ativa somente na próxima inicialização");
            using (var cena = new CostaCicloDeCena())
            {
                FileStream bloqueio = null;
                try
                {
                    var resultado = cena.TrocarSlot(1, 2, CostaSlots.Selecionar,
                        () => { bloqueio = Travar(); return false; });
                    Exigir(resultado == Troca.RestauracaoPendente && !cena.Saindo, "Falha ao restaurar no disco");
                    Exigir(CostaSlots.Atual == 1 && CostaSlots.ChaveProgresso("A") == "CostaSlot2.A",
                        "Recusa e rollback falho não misturam chaves do usuário");
                }
                finally { bloqueio?.Dispose(); }
            }
            CostaSlots.AtivarSelecionado();
            Exigir(CostaSlots.Atual == 2, "Seleção persistida só entra em vigor ao reiniciar");
            Console.WriteLine($"{testes} verificações de troca de cena com seleção de slot em disco.");
        }
    }
}
