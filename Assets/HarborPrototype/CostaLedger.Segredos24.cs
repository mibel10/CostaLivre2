using System;
using System.Threading.Tasks;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        internal const int TotalSegredos24 = 20;
        internal const int MascaraSegredos24 = (1 << TotalSegredos24) - 1;

        // Foto já gravada: persiste somente a coleção deste save, sem
        // prêmio ou histórico de transações, pelo mesmo canal serial do livro.
        internal bool IniciarRegistroPostais(Account conta, int mascara, Action<bool> concluir)
        {
            lock (gate)
            {
                int conhecida = CostaFotografia.MascaraPostais;
                if (!available || bankWrite != null || conta?.key != "solo" || !conta.soloMigrated ||
                    !ContainsAccount(conta) || (mascara & ~conhecida) != 0)
                    return false;
                int anterior = conta.postaisFoto;
                int seguinte = CostaFotografia.NormalizarPostais(anterior) | mascara;
                if (seguinte == anterior)
                {
                    concluir?.Invoke(true);
                    return true;
                }
                byte[] bytes;
                conta.postaisFoto = seguinte;
                try { bytes = Serializar(); }
                catch (Exception erro) when (erro is ArgumentException or InvalidOperationException or NotSupportedException)
                { return false; }
                finally { conta.postaisFoto = anterior; }
                var diagnostico = default(CostaArquivoTransacional.Gravacao);
                bankWrite = Task.Run(() =>
                {
                    diagnostico = GravarBytesComDiagnostico(bytes);
                    return diagnostico == CostaArquivoTransacional.Gravacao.Confirmada;
                });
                publishBank = sucesso =>
                {
                    if (sucesso) conta.postaisFoto = seguinte;
                    else if (diagnostico is CostaArquivoTransacional.Gravacao.PublicacaoIndeterminada or
                        CostaArquivoTransacional.Gravacao.ConflitoDeBase or CostaArquivoTransacional.Gravacao.LeituraAnteriorInsegura)
                    {
                        available = false;
                        LeituraInsegura = true;
                    }
                    concluir?.Invoke(sucesso);
                };
                return true;
            }
        }

        // Solo only: caller must confirm proximity and context in gameplay;
        // reward, ownership and discovery are committed to disk together.
        internal bool ResgatarSegredo24(Account conta, int i, int premio, int veiculo = -1)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta == null || conta.key != "solo" || !conta.soloMigrated || !ContainsAccount(conta) ||
                    (uint)i >= TotalSegredos24 || CostaSegredos24.Todos.Length != TotalSegredos24 ||
                    (conta.segredos24 & ~MascaraSegredos24) != 0 ||
                    premio != CostaSegredos24.Todos[i].Premio || veiculo != CostaSegredos24.Todos[i].Veiculo ||
                    premio <= 0 || premio > Limit || conta.cash < 0 || conta.cash > Limit - premio ||
                    veiculo < -1 || veiculo >= CostaVehicle.GarageSize || (conta.segredos24 & (1 << i)) != 0)
                    return false;

                var anterior = (conta.cash, conta.history, conta.segredos24, conta.ownedVehicles);
                conta.cash += premio;
                conta.segredos24 |= 1 << i;
                if (veiculo >= 0) conta.ownedVehicles |= 1 << veiculo;
                Append(conta, Operation.Reward, premio, Guid.NewGuid().ToString("N"));
                if (Write(out var diagnostico, mostrarProgresso: conta.key == "solo"))
                    return true;
                (conta.cash, conta.history, conta.segredos24, conta.ownedVehicles) = anterior;
                // Indeterminate disk publication must never allow a second grant
                // from a potentially stale in-memory book. Reopen before retry.
                if (diagnostico.Escrita is CostaArquivoTransacional.Gravacao.PublicacaoIndeterminada or
                    CostaArquivoTransacional.Gravacao.ConflitoDeBase or
                    CostaArquivoTransacional.Gravacao.LeituraAnteriorInsegura)
                {
                    available = false;
                    LeituraInsegura = true;
                }
                return false;
            }
        }
    }
}
