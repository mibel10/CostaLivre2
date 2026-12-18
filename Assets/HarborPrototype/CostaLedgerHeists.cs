using System;
using System.Collections.Generic;
using static CostaLivre.CostaHeistPlan;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        private static bool ValidarJournalDeAssaltos(Book livro)
        {
            var chaves = new HashSet<string>(StringComparer.Ordinal);
            foreach (var conta in livro.accounts)
            {
                if (conta == null) continue;
                // O catálogo antigo era um prefixo do atual. Expandir sem transformar
                // uma quantidade negativa ou uma mochila acima do limite em saldo válido.
                if (conta.networkBag?.Length == CostaBag.LegacyCatalogSize)
                    Array.Resize(ref conta.networkBag, CostaBag.Catalog.Length);
                if (conta.networkBag != null && !MochilaValida(conta.networkBag)) return false;
                chaves.Add(conta.key);
            }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var run in livro.heists)
            {
                if (run?.Valido() != true || !ids.Add(run.id)) return false;
                foreach (var membro in run.membros)
                    if (!chaves.Contains(membro.chave)) return false;
            }
            ids.Clear();
            foreach (var recibo in livro.heistReceipts)
                if (recibo?.Valido() != true || !ids.Add(recibo.run + ":" + recibo.beneficiario) ||
                    !chaves.Contains(recibo.beneficiario)) return false;
            return true;
        }

        private static bool MochilaValida(int[] mochila)
        {
            if (mochila?.Length != CostaBag.Catalog.Length) return false;
            int total = 0;
            foreach (int quantidade in mochila)
            {
                if (quantidade < 0 || quantidade > CostaBag.Capacity) return false;
                total += quantidade;
            }
            return total <= CostaBag.Capacity;
        }

        internal CostaHeistRun Assalto(string id)
        {
            lock (gate) return Array.Find(book.heists, run => run.id == id)?.Copiar();
        }

        internal CostaHeistRun[] Assaltos()
        {
            lock (gate) return Array.ConvertAll(book.heists, run => run.Copiar());
        }

        internal bool SalvarAssalto(CostaHeistRun run, int esperado = -1, bool equipeIntacta = false)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || run?.Valido() != true) return false;
                foreach (var membro in run.membros) if (FindByKey(membro.chave) == null) return false;
                int indice = Array.FindIndex(book.heists, r => r.id == run.id);
                if (indice < 0 ? esperado != -1 || run.revisao != 0 : book.heists[indice].revisao != esperado ||
                    book.heists[indice].Encerrado || run.revisao != esperado + 1 || book.heists[indice].autoridade != run.autoridade) return false;
                // Não descartar recibos antigos para abrir espaço: ao atingir o limite, novos planos aguardam manutenção.
                if (indice < 0 && book.heists.Length >= 16384) return false;
                var anterior = book.heists;
                var proximo = new CostaHeistRun[anterior.Length + (indice < 0 ? 1 : 0)];
                Array.Copy(anterior, proximo, anterior.Length);
                proximo[indice < 0 ? anterior.Length : indice] = run.Copiar();
                // O direito ao bônus nasce na última extração aceita. Persista-o
                // na mesma transação, antes de tentar qualquer crédito em carteira.
                // Não inferir bônus de planos pendentes antigos: eles já podiam ter
                // recebido esse adicional diretamente em versões anteriores.
                var recibosAnteriores = book.heistReceipts;
                if (equipeIntacta)
                {
                    if (indice < 0 || anterior[indice].fase != Fase.Fuga || run.solo ||
                        run.fase != Fase.PagamentoPendente || !Array.TrueForAll(run.membros, m => m.extraido))
                        return false;
                    int bonus = CostaHeistCoopRegras.BonusEquipeIntacta(Premio(run), run.membros.Length,
                        Array.Exists(run.membros, m => m.papel == Papel.Apoio), true);
                    if (bonus > 0)
                    {
                        // Mesmo journal, outra chave por beneficiário. Efeito zero
                        // deixa a contagem de conclusões só no recibo principal.
                        var pedidos = Array.ConvertAll(run.membros, m => new CostaHeistReceipt
                            { run = "apoio:" + run.id, beneficiario = m.chave, valor = bonus, efeito = 0 });
                        if (!CostaHeistReceipt.Acrescentar(recibosAnteriores, pedidos, out var recibos)) return false;
                        book.heistReceipts = recibos;
                    }
                }
                book.heists = proximo;
                if (Write(mostrarProgresso: run.solo)) return true;
                book.heistReceipts = recibosAnteriores;
                book.heists = anterior;
                return false;
            }
        }

        // Resultado e recebíveis são duráveis ANTES de a operação sair do RoomWork.
        // Um saldo cheio não elimina o direito; o crédito será tentado depois.
        internal bool ResolverAssalto(string id)
        {
            lock (gate)
            {
                if (!available || bankWrite != null) return false;
                int indice = Array.FindIndex(book.heists, r => r.id == id);
                if (indice < 0) return false;
                var run = book.heists[indice];
                bool sucesso = run.fase == Fase.PagamentoPendente;
                if (!sucesso && !run.Encerrado) return false;
                if (run.fase == Fase.Concluido) return true;
                var pedidos = new CostaHeistReceipt[run.membros.Length];
                for (int i = 0; i < pedidos.Length; i++)
                    pedidos[i] = new CostaHeistReceipt { run = run.id, beneficiario = run.membros[i].chave,
                        valor = sucesso ? Parcela(run, i) : 0,
                        efeito = sucesso ? CostaHeistConsequences.Efeito(run) : 3 };
                if (!CostaHeistReceipt.Acrescentar(book.heistReceipts, pedidos, out var recibos)) return false;
                // Falha terminal já registrada (recibos valor 0 existentes): repetir não muda o livro.
                if (!sucesso && recibos.Length == book.heistReceipts.Length) return true;
                var anterior = (book.heists, book.heistReceipts);
                book.heistReceipts = recibos;
                book.heists = (CostaHeistRun[])book.heists.Clone();
                if (sucesso)
                {
                    var final = run.Copiar(); final.Encerrar(Fase.Concluido, "Resultado e recebíveis gravados");
                    book.heists[indice] = final;
                }
                if (Write(mostrarProgresso: run.solo)) return true;
                (book.heists, book.heistReceipts) = anterior;
                return false;
            }
        }

        internal int Recebivel(string chave)
        {
            lock (gate)
            {
                long total = 0;
                foreach (var recibo in book.heistReceipts) if (recibo.beneficiario == chave && !recibo.pago) total += recibo.valor;
                return (int)Math.Min(Limit, total);
            }
        }

        internal void PagarRecebiveis(int limite = 4)
        {
            lock (gate)
            {
                if (!available || bankWrite != null) return;
                for (int i = 0; i < book.heistReceipts.Length && limite > 0; i++)
                {
                    var recibo = book.heistReceipts[i];
                    if (recibo.pago) continue;
                    var conta = FindByKey(recibo.beneficiario);
                    if (conta == null || (long)conta.cash + recibo.valor > Limit) continue;
                    var anterior = (conta.cash, conta.history, conta.heists);
                    conta.cash += recibo.valor;
                    conta.heists = CostaHeistConsequences.Aplicar(conta.heists, recibo.efeito);
                    if (recibo.valor > 0) Append(conta, Operation.Reward, recibo.valor, recibo.run);
                    var pago = recibo.Copiar(); pago.pago = true;
                    book.heistReceipts[i] = pago;
                    if (!Write())
                    {
                        (conta.cash, conta.history, conta.heists) = anterior;
                        book.heistReceipts[i] = recibo;
                        return;
                    }
                    limite--;
                }
            }
        }

        internal bool RegistrarRecebiveis(CostaHeistReceipt[] pedidos)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || pedidos == null ||
                    !CostaHeistReceipt.Acrescentar(book.heistReceipts, pedidos, out var novo)) return false;
                foreach (var pedido in pedidos) if (FindByKey(pedido.beneficiario) == null) return false;
                var anterior = book.heistReceipts;
                book.heistReceipts = novo;
                if (Write()) return true;
                book.heistReceipts = anterior;
                return false;
            }
        }

        // O espelho do Peer só recebe o resultado depois do commit. Não aceitar uma
        // mochila pós-operação ou um preço de quem solicitou a mudança.
        private bool AbrirMochila(Account conta, out CostaBag copia)
        {
            copia = null;
            if (!available || bankWrite != null || !ContainsAccount(conta) || conta.key == "solo" ||
                conta.networkBag != null && !MochilaValida(conta.networkBag)) return false;
            copia = new CostaBag();
            copia.Replace(conta.networkBag);
            return true;
        }

        internal bool RecolherSaque(Account conta, int local)
        {
            lock (gate)
            {
                if (!AbrirMochila(conta, out var mochila) || !mochila.AddLoot(local)) return false;
                return GravarMochilas(conta, mochila.Amounts);
            }
        }

        internal bool ApreenderMochila(Account conta)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(conta) || conta.key == "solo") return false;
                return GravarMochilas(conta, new int[CostaBag.Catalog.Length]);
            }
        }

        internal bool TransferirSaque(Account origem, Account destino, int local)
        {
            lock (gate)
            {
                if (origem == destino || !AbrirMochila(origem, out var de) || !AbrirMochila(destino, out var para) ||
                    !de.TransferLoot(local, para)) return false;
                return GravarMochilas(origem, de.Amounts, destino, para.Amounts);
            }
        }

        // Somente dentro de gate, com arrays novos exclusivos do livro.
        private bool GravarMochilas(Account origem, int[] mochila, Account destino = null, int[] outra = null)
        {
            var anterior = origem.networkBag;
            var anteriorDestino = destino?.networkBag;
            origem.networkBag = mochila;
            if (destino != null) destino.networkBag = outra;
            if (Write()) return true;
            origem.networkBag = anterior;
            if (destino != null) destino.networkBag = anteriorDestino;
            return false;
        }

        internal bool VenderSaqueSolo(Account conta, int item, int[] mochilaExibida, out int recebido)
        {
            lock (gate)
            {
                recebido = 0;
                if (!available || bankWrite != null || !ContainsAccount(conta) || !conta.soloMigrated ||
                    mochilaExibida?.Length != CostaBag.Catalog.Length)
                    return false;

                var mochila = new CostaBag();
                // Normaliza os saves legados exatamente como a leitura da
                // mochila no modo solo, sem publicar nenhuma mutação ainda.
                mochila.Replace(conta.soloBag);
                for (int i = 0; i < mochila.Amounts.Length; i++)
                    if (mochila.Amounts[i] != mochilaExibida[i])
                        return false;

                int valor = CostaHeistConsequences.ValorDeVenda(conta.heists, mochila.Sell(item));
                if (valor <= 0 || !SaveSolo(conta, valor, bag: mochila.Amounts))
                    return false;
                recebido = valor;
                return true;
            }
        }

        internal bool VenderSaque(Account conta, int item, int serial, bool emEquipe, CostaHeistReceipt[] bonus)
        {
            lock (gate)
            {
                if (serial <= 0 || conta == null || serial <= conta.serial || bonus == null ||
                    !AbrirMochila(conta, out var mochila)) return false;
                int baseVenda = mochila.Sell(item);
                if (baseVenda <= 0) return false;
                int valor = CostaHeistConsequences.ValorDeVenda(conta.heists,
                    emEquipe ? baseVenda + baseVenda / 5 : baseVenda);
                if (valor <= 0 || (long)conta.cash + valor > Limit) return false;
                var recibos = book.heistReceipts;
                if (bonus.Length != 0)
                {
                    if (!CostaHeistReceipt.Acrescentar(book.heistReceipts, bonus, out recibos)) return false;
                    foreach (var recibo in bonus) if (FindByKey(recibo.beneficiario) == null) return false;
                }
                // Inclusive quando há dois itens iguais, repetir o mesmo comando após a
                // reconexão nunca vende uma segunda unidade nem publica outro bônus.
                var anterior = (conta.cash, conta.serial, conta.history, conta.networkBag, book.heistReceipts);
                conta.cash += valor;
                conta.serial = serial;
                conta.networkBag = mochila.Amounts;
                book.heistReceipts = recibos;
                Append(conta, Operation.Reward, valor, Guid.NewGuid().ToString("N"));
                if (Write()) return true;
                (conta.cash, conta.serial, conta.history, conta.networkBag, book.heistReceipts) = anterior;
                return false;
            }
        }
    }
}
