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
            TestarSelecaoInterrompida(Exigir);
            Console.WriteLine($"{testes} verificações de troca de cena com seleção de slot em disco.");
        }

        private static void TestarSelecaoInterrompida(Action<bool, string> exigir)
        {
            string anterior = Application.persistentDataPath;
            try
            {
                foreach (bool emReserva in new[] { false, true })
                foreach (bool comAnterior in new[] { false, true })
                {
                    var pasta = Directory.CreateTempSubdirectory("costa-selecao-interrompida-");
                    try
                    {
                        Application.persistentDataPath = pasta.FullName;
                        CostaSlots.AtivarSelecionado();
                        exigir(CostaSlots.Atual == 0 && !CostaSlots.SelecaoInsegura, "um seletor ainda não criado não é falha");
                        if (comAnterior)
                            exigir(CostaSlots.Selecionar(1), "seleção anterior");
                        exigir(CostaSlots.Selecionar(2), "escolha mais recente");
                        int fallback = comAnterior ? 1 : 0;
                        string chave = comAnterior ? "CostaSlot2.A" : "A";

                        string destino = Path.Combine(pasta.FullName, "CostaSlotSelecionado." + (comAnterior ? 1 : 0));
                        if (emReserva)
                        {
                            File.Move(destino, destino + ".anterior");
                            destino += ".anterior";
                        }
                        byte[] selecao = File.ReadAllBytes(destino);

                        for (int i = 0; i < CostaSlots.Quantidade; i++)
                        {
                            var livro = new CostaLedger(CostaSlots.ArquivoDoSaldo(i));
                            var conta = livro.Get("solo", 100 * (i + 1));
                            livro.MigrateSolo(conta, 0, 0, 0, new int[CostaBag.Catalog.Length]);
                            exigir(livro.SaveSolo(conta), "progresso distinto em cada partida");
                        }

                        using (File.Open(destino, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                        {
                            CostaSlots.AtivarSelecionado();
                            exigir(CostaSlots.SelecaoInsegura && CostaSlots.Atual == fallback &&
                                CostaSlots.ChaveProgresso("A") == chave, "fallback fica marcado e usa suas próprias chaves");
                            exigir(!CostaSlots.Selecionar(0) && !CostaSlots.Selecionar(2), "nenhuma escolha é gravada no escuro");
                            exigir(new CostaLedger(CostaSlots.ArquivoDoSaldo(CostaSlots.Atual)).ContaSoloExistente.cash ==
                                100 * (fallback + 1), "a UI provisória corresponde ao livro correto");
                        }
                        exigir(CostaSlots.SelecaoInsegura && CostaSlots.Atual == fallback &&
                            CostaSlots.ChaveProgresso("A") == chave, "desbloquear o disco não troca o slot em jogo");
                        exigir(File.ReadAllBytes(destino).SequenceEqual(selecao), "a seleção persistida não mudou");
                        CostaSlots.AtivarSelecionado(); // próxima cena, chamada pelo Awake
                        exigir(!CostaSlots.SelecaoInsegura && CostaSlots.Atual == 2 &&
                            CostaSlots.ChaveProgresso("A") == "CostaSlot3.A" &&
                            new CostaLedger(CostaSlots.ArquivoDoSaldo(CostaSlots.Atual)).ContaSoloExistente.cash == 300,
                            "reabrir confirma escolha mais recente, saldo e chaves juntos");
                        for (int i = 0; i < CostaSlots.Quantidade; i++)
                            exigir(new CostaLedger(CostaSlots.ArquivoDoSaldo(i)).ContaSoloExistente.cash == 100 * (i + 1),
                                "as três partidas permanecem intocadas");
                    }
                    finally { pasta.Delete(true); }
                }
            }
            finally
            {
                Application.persistentDataPath = anterior;
                CostaSlots.AtivarSelecionado();
            }
        }
    }
}
