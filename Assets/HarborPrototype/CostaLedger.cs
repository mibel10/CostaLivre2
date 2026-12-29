using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        private static readonly ProfilerMarker EsperaNaSuspensaoMarker = new("Costa.Save.Suspend.BankWait");
        internal const int Limit = 1000000000;
        internal enum Operation { Deposit, Withdraw, ToBusiness, ToPersonal, Transfer, Reward, Purchase, Workshop, Payroll, PropertyFee, Dealer, TerritoryIncome, DirtyGain, EnterpriseBuy, EnterpriseUpgrade, Launder, PhoneService, CrewAction, MotelStay, ArmoredLoot, ViralBounty }
        [Serializable] internal sealed class Entry
        {
            public string id;
            public long utc;
            public int amount;
            public Operation operation;
        }

        [Serializable] private sealed class HistoriaAnterior
        {
            public CostaCampaign.Progress ativa, reserva;
            public CostaCheckpoint ponto, pontoReserva;
        }

        [Serializable] internal sealed class Account
        {
            public string key;
            public int cash = 4500;
            public int personal;
            public int business;
            public int serial;
            public long nextPropertyFee;
            public bool autoProperty;
            public int weapons;
            public int properties;
            public int estiloCasa, estiloGaragem;
            public bool naufragioConcluido, ultimaBalsaConcluida;
            public bool becoDaMareAceso, azulDomingoDaMare;
            public int ultimoFrete;
            public long ultimoFreteGravadoEmUtc;
            public long ultimoFreteOrdemGravacao;
            public CostaBancoCampanha.Estado bancoDasMares;
            public int ultimoDepositoPremios;
            public CostaComercio.Conta comercio;
            public CostaInvestigacao.Caderno investigacao;
            public int completedJobs;
            public int servicoPendente, eventoPendente;
            public int[] soloBag;
            public bool soloMigrated;
            public int relics;
            // Day 24: separate bits preserve all 12 legacy relic IDs.
            public int segredos24;
            public int postaisFoto;
            public Entry[] history = Array.Empty<Entry>();
            public int versaoNarrativa;
            public string narrativaAnterior;
            public CostaCampaign.Progress campaign;
            public CostaCheckpoint checkpoint, retomadaLivre;
            public CostaCampaign.Progress campanhaArquivada;
            public CostaCheckpoint checkpointCampanhaArquivada;
            public long[] mods = new long[CostaVehicle.GarageSize];
            public int[] vehicleExtras = new int[CostaVehicle.GarageSize];
            public CostaCondicaoVeicular.Estado[] condicaoVeicular;
            public int dirtyCash;
            public CostaEmpireSave empire;
            public CostaCrewSave crew;
            public int chopShopDay, chopShopMask;
            public CostaDuoSave duo;
            public int trunkMask;
            public CostaBodyStatsSave bodyStats;
            public CostaOrlaGramSave orlaGram;
            // Contratos emergentes (Caça a Recompensas, Exportação Portuária, Encontros 2.0).
            // Saves antigos não possuem este campo (null = zerado de forma retrocompatível).
            public CostaContratosSave contratosEmergentes;
            public int motelsMask;
            public int ownedVehicles;
            // Slots locais solo (28..33) separados para preservar compatibilidade com saves e rede (0..27).
            public int ownedVehiclesLocal;
            public int activeGarageVehicle = -1;

            internal long OwnedVehiclesMask =>
                ((long)(uint)ownedVehicles & ((1L << CostaVehicle.NetworkGarageSize) - 1L)) |
                (((long)(uint)ownedVehiclesLocal & ((1L << (CostaVehicle.GarageSize - CostaVehicle.NetworkGarageSize)) - 1L))
                    << CostaVehicle.NetworkGarageSize);

            internal bool OwnsVehicle(int index) =>
                (uint)index < (uint)CostaVehicle.GarageSize && (OwnedVehiclesMask & (1L << index)) != 0;

            internal void SetOwnedVehicle(int index)
            {
                if (index < 0 || index >= CostaVehicle.GarageSize) return;
                if (index < CostaVehicle.NetworkGarageSize) ownedVehicles |= 1 << index;
                else ownedVehiclesLocal |= 1 << (index - CostaVehicle.NetworkGarageSize);
            }
            public CostaRacha.Recordes recordesRacha;
            public int territoryMask;
            public int territoryVault;
            public int fashionOwned;
            public long fashionEquipped;
            public int[] networkBag;
            public CostaHeistConsequences.Estado heists;
            // Saque solo com relógio UTC: máscara por casa/item e restauração por casa/local.
            // Save antigo não tem estes campos: nulo/0 significa "nada saqueado" (comportamento anterior).
            public int[] furtivoSaqueMascara = Array.Empty<int>();
            public long[] furtivoRestauraEmUtc = Array.Empty<long>();
            public int furtivoBonusMascara;
            public long[] assaltoRestauraEmUtc = Array.Empty<long>();
        }

        [Serializable] private sealed class Book
        {
            public int version = 1;
            public Account[] accounts = Array.Empty<Account>();
            public CostaHeistRun[] heists = Array.Empty<CostaHeistRun>();
            public CostaHeistReceipt[] heistReceipts = Array.Empty<CostaHeistReceipt>();
        }

        private readonly CostaArquivoTransacional arquivo;
        private readonly Func<byte[], bool> gravarParaTeste;
        private readonly object gate = new();
        private Book book;
        private bool available;
        private Task<bool> bankWrite;
        private byte[] stagedBytes;
        private bool staging;
        private Action<bool> publishBank;
        private (Account Conta, CostaCheckpoint Ponto) autosaveNaFila;
        private Account contaDoUltimoAutosave;
        private CostaCheckpoint ultimoAutosave;
        private long ultimoAutosaveConcluidoEm;
        internal bool BankWritePending => bankWrite != null;

        internal bool Disponivel => available;
        internal bool LeituraInsegura { get; private set; }
        internal bool GravandoProgresso { get; private set; }
        internal int RevisaoDoAviso { get; private set; }
        internal bool UltimoProgressoGravado { get; private set; }

        private void PublicarResultadoDoProgresso(bool sucesso)
        {
            GravandoProgresso = false;
            UltimoProgressoGravado = sucesso;
            RevisaoDoAviso++;
        }

        internal Account ContaSoloExistente
        {
            get { lock (gate) return FindByKey("solo"); }
        }

        internal CostaLedger(string path, Func<byte[], bool> gravarParaTeste = null)
        {
            this.gravarParaTeste = gravarParaTeste;
            arquivo = new CostaArquivoTransacional(path);
            book = arquivo.Ler(bytes => LerLivro(System.Text.Encoding.UTF8.GetString(bytes)));
            // Certo de que o arquivo está ausente ou a geração é inválida:
            // migração e fallback normais. Uma falha de leitura incerta não
            // autoriza abrir uma conta com dados antigos ou migrar um legado.
            bool encontrou = arquivo.EncontrouGeracao;
            LeituraInsegura = arquivo.LeituraInsegura;
            if (!LeituraInsegura && !encontrou)
            {
                try { book = LerLegado(path, ref encontrou) ?? LerLegado(path + ".old", ref encontrou); }
                catch (Exception erro) when (erro is IOException or UnauthorizedAccessException or NotSupportedException)
                {
                    // Um JSON inacessível não é um JSON inválido. A cópia .old
                    // só vale quando o principal está ausente ou foi rejeitado.
                    LeituraInsegura = true;
                }
            }
            if (LeituraInsegura) book = null;
            available = !LeituraInsegura && (book != null || !encontrou);
            book ??= new Book();
            RestaurarPagamentosServico();
            if (!available)
                Debug.LogWarning("Nenhum save válido de Costa Livre. Os arquivos foram preservados.");
        }

        private static Book LerLegado(string caminho, ref bool encontrou)
        {
            StreamReader leitor;
            try { leitor = File.OpenText(caminho); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            encontrou = true;
            using (leitor) return LerLivro(leitor.ReadToEnd());
        }

        // Chamado apenas na abertura do solo. Nem um autosave ou pagamento
        // indireto pode publicar um livro cuja origem não foi confirmada.
        internal void BloquearMigracaoIncerta()
        {
            LeituraInsegura = true;
            available = false;
        }

        private static Book LerLivro(string json)
        {
            try
            {
                Book result = JsonUtility.FromJson<Book>(json);
                if (result?.version != 1 || result.accounts == null)
                    return null;
                var keys = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
                foreach (Account a in result.accounts)
                {
                    if (a == null || string.IsNullOrEmpty(a.key) || a.cash is < 0 or > Limit
                        || a.personal is < 0 or > Limit || a.business is < 0 or > Limit
                        || a.dirtyCash is < 0 or > Limit
                        || a.servicoPendente is < 0 or > Limit || a.eventoPendente is < 0 or > Limit
                        || !CostaVehicle.ValidGarageSize(a.mods?.Length ?? 0) || a.history == null || a.history.Length > 12 || a.serial < 0 || !keys.Add(a.key)
                        || (a.fashionOwned & ~CostaFashion.InventoryMask) != 0
                        || !CostaFashion.OwnsLook(a.fashionOwned, a.fashionEquipped)
                        || Array.Exists(a.history, entry => entry == null || string.IsNullOrEmpty(entry.id)
                            || entry.utc < 0 || entry.utc > 253402300799L || !Enum.IsDefined(typeof(Operation), entry.operation))
                        || a.soloMigrated && (a.soloBag == null || (a.soloBag.Length != CostaBag.Catalog.Length && a.soloBag.Length != CostaBag.LegacyCatalogSize)))
                        return null;
                    if (a.territoryVault is < 0 or > Limit || (a.segredos24 & ~CostaLedger.MascaraSegredos24) != 0
                        || (a.ownedVehicles & ~((1 << CostaVehicle.NetworkGarageSize) - 1)) != 0
                        || (a.ownedVehiclesLocal & ~((1 << (CostaVehicle.GarageSize - CostaVehicle.NetworkGarageSize)) - 1)) != 0)
                        return null;
                    // Álbum opcional: save antigo começa em zero; descarte bits desconhecidos.
                    a.postaisFoto = CostaFotografia.NormalizarPostais(a.postaisFoto);
                    if (a.versaoNarrativa == 0)
                {
                    // Copiar antes de validar pontos contra a nova história. A gravação
                    // transacional seguinte persiste cópia e versão no mesmo livro.
                    if (a.campaign != null || a.campanhaArquivada != null || a.checkpoint != null ||
                        a.checkpointCampanhaArquivada != null)
                        a.narrativaAnterior = JsonUtility.ToJson(new HistoriaAnterior
                        {
                            ativa = a.campaign, reserva = a.campanhaArquivada,
                            ponto = a.checkpoint, pontoReserva = a.checkpointCampanhaArquivada
                        });
                    a.campaign = a.campanhaArquivada = null;
                    if (a.checkpoint?.node != CostaCheckpoint.Livre) a.checkpoint = null;
                    a.checkpointCampanhaArquivada = null;
                    a.versaoNarrativa = 1;
                }
                CostaVehicle.ExpandGarage(ref a.mods);
                    SanearCondicaoVeicular(a);
                    if (a.vehicleExtras == null)
                        a.vehicleExtras = new int[CostaVehicle.GarageSize];
                    else if (a.vehicleExtras.Length != CostaVehicle.GarageSize)
                        Array.Resize(ref a.vehicleExtras, CostaVehicle.GarageSize);
                    InicializarSistemasCosteiros(a);
                    if (a.chopShopDay < 0) a.chopShopDay = 0;
                    if (a.chopShopMask < 0) a.chopShopMask = 0;
                    if (a.trunkMask < 0) a.trunkMask = 0;
                    a.motelsMask &= 7;
                    if (a.activeGarageVehicle is < -1 or >= CostaVehicle.GarageSize ||
                        a.activeGarageVehicle >= 0 && !a.OwnsVehicle(a.activeGarageVehicle))
                        a.activeGarageVehicle = -1;
                    if (a.checkpoint != null && !a.checkpoint.Valid(a.campaign?.node ?? a.checkpoint.node))
                        a.checkpoint = null;
                    if (a.retomadaLivre != null && !a.retomadaLivre.Valid(CostaCheckpoint.Livre))
                        a.retomadaLivre = null;
                    // JsonUtility grava a mochila de rede ainda não inicializada como [].
                    if (a.networkBag is { Length: 0 })
                        a.networkBag = null;
                    if ((a.ultimoDepositoPremios & ~15) != 0) a.ultimoDepositoPremios = 0;
                    if (a.ultimoFrete is < 0 or > 2)
                        a.ultimoFrete = 0;
                    // Campos novos de saque: ausência/vazio em save antigo é solo sem saque pendente.
                    a.furtivoSaqueMascara ??= Array.Empty<int>();
                    a.furtivoRestauraEmUtc ??= Array.Empty<long>();
                    a.assaltoRestauraEmUtc ??= Array.Empty<long>();
                    if (a.furtivoSaqueMascara.Length > 128) Array.Resize(ref a.furtivoSaqueMascara, 128);
                    if (a.furtivoRestauraEmUtc.Length > 128) Array.Resize(ref a.furtivoRestauraEmUtc, 128);
                    if (a.assaltoRestauraEmUtc.Length > 128) Array.Resize(ref a.assaltoRestauraEmUtc, 128);
                    if (a.furtivoBonusMascara < 0) a.furtivoBonusMascara = 0;
                    for (int i = 0; i < a.furtivoSaqueMascara.Length; i++)
                        if (a.furtivoSaqueMascara[i] < 0) a.furtivoSaqueMascara[i] = 0;
                    for (int i = 0; i < a.furtivoRestauraEmUtc.Length; i++)
                        if (a.furtivoRestauraEmUtc[i] < 0) a.furtivoRestauraEmUtc[i] = 0;
                    for (int i = 0; i < a.assaltoRestauraEmUtc.Length; i++)
                        if (a.assaltoRestauraEmUtc[i] < 0) a.assaltoRestauraEmUtc[i] = 0;
                }
                result.heists ??= Array.Empty<CostaHeistRun>();
                result.heistReceipts ??= Array.Empty<CostaHeistReceipt>();
                if (!ValidarJournalDeAssaltos(result)) return null;
                return result;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private Account FindByKey(string key)
        {
            Account[] accounts = book.accounts;
            for (int i = 0; i < accounts.Length; i++)
                if (accounts[i].key == key)
                    return accounts[i];
            return null;
        }

        private bool ContainsAccount(Account account)
        {
            Account[] accounts = book.accounts;
            for (int i = 0; i < accounts.Length; i++)
                if (ReferenceEquals(accounts[i], account))
                    return true;
            return false;
        }

        internal bool ContaExiste(string key)
        {
            lock (gate)
                return FindByKey(key) != null;
        }

        // Um slot novo usa os mesmos defaults que um slot carregado do disco.
        private static void InicializarSistemasCosteiros(Account a)
        {
            a.empire = CostaEmpireSave.Validar(a.empire);
            a.crew = CostaCrewSave.Validar(a.crew);
            a.duo = CostaDuoSave.Validar(a.duo);
            a.bodyStats = CostaBodyStatsSave.Validar(a.bodyStats);
            a.orlaGram = CostaOrlaGramSave.Validar(a.orlaGram);
            a.investigacao = CostaInvestigacao.Validar(a.investigacao);
            a.bancoDasMares = CostaBancoCampanha.Validar(a.bancoDasMares);
        }

        internal Account Get(string key, int initial = 4500)
        {
            lock (gate)
            {
                Account a = FindByKey(key);
                if (a != null)
                    return a;
                a = new Account { versaoNarrativa = 1, key = key, cash = Mathf.Clamp(initial, 0, Limit) };
                if (key == "solo") InicializarSistemasCosteiros(a);
                Array.Resize(ref book.accounts, book.accounts.Length + 1);
                book.accounts[^1] = a;
                return a;
            }
        }

        internal void MigrateSolo(Account account, int weapons, int properties, int completed, int[] bag)
        {
            lock (gate)
            {
                if (account.soloMigrated)
                    return;
                account.weapons = weapons;
                account.properties = properties;
                account.completedJobs = completed;
                account.soloBag = (int[])bag.Clone();
                account.soloMigrated = true;
                // The next successful transaction persists this migration with its data.
            }
        }

        private static bool MochilaSoloValida(int[] itens)
        {
            if (itens == null || (itens.Length != CostaBag.Catalog.Length && itens.Length != CostaBag.LegacyCatalogSize))
                return false;
            int espaco = CostaBag.Capacity;
            foreach (int item in itens)
            {
                if (item < 0 || item > espaco)
                    return false;
                espaco -= item;
            }
            return true;
        }

        internal bool SaveSolo(Account account, int cashDelta = 0, int property = 0,
            int completed = 0, int[] bag = null)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) || !account.soloMigrated ||
                    (bag != null && !MochilaSoloValida(bag)) ||
                    (account.properties & property) != 0 || (account.completedJobs & completed) != 0)
                    return false;
                long cash = (long)account.cash + cashDelta;
                if (cash is < 0 or > Limit)
                    return false;
                var previous = (account.cash, account.properties, account.completedJobs, account.soloBag, account.history);
                account.cash = (int)cash;
                account.properties |= property;
                account.completedJobs |= completed;
                if (bag != null)
                    account.soloBag = (int[])bag.Clone();
                if (cashDelta != 0)
                    Append(account, cashDelta > 0 ? Operation.Reward : Operation.Purchase, cashDelta, Guid.NewGuid().ToString("N"));
                if (Write())
                    return true;
                (account.cash, account.properties, account.completedJobs, account.soloBag, account.history) = previous;
                return false;
            }
        }

        // Prêmio e estado de restauração do saque furtivo na mesma gravação: relançar não repete o saque.
        internal bool SalvarSaqueFurtivo(Account conta, int casa, int mascaraSaque, long restauraEmUtc,
            bool bonusPago, int recompensa)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(conta) || !conta.soloMigrated ||
                    casa is < 0 or > 30 || mascaraSaque < 0 || restauraEmUtc < 0 ||
                    recompensa is < 0 or > Limit || (long)conta.cash + recompensa > Limit)
                    return false;
                var anterior = (conta.cash, conta.history, conta.furtivoSaqueMascara,
                    conta.furtivoRestauraEmUtc, conta.furtivoBonusMascara);
                int tamanho = Math.Max(Math.Max(conta.furtivoSaqueMascara?.Length ?? 0,
                    conta.furtivoRestauraEmUtc?.Length ?? 0), casa + 1);
                var mascaras = new int[tamanho];
                var restauras = new long[tamanho];
                if (conta.furtivoSaqueMascara != null)
                    Array.Copy(conta.furtivoSaqueMascara, mascaras, Math.Min(conta.furtivoSaqueMascara.Length, tamanho));
                if (conta.furtivoRestauraEmUtc != null)
                    Array.Copy(conta.furtivoRestauraEmUtc, restauras, Math.Min(conta.furtivoRestauraEmUtc.Length, tamanho));
                mascaras[casa] = mascaraSaque;
                restauras[casa] = restauraEmUtc;
                conta.cash += recompensa;
                conta.furtivoSaqueMascara = mascaras;
                conta.furtivoRestauraEmUtc = restauras;
                conta.furtivoBonusMascara = bonusPago
                    ? conta.furtivoBonusMascara | (1 << casa)
                    : conta.furtivoBonusMascara & ~(1 << casa);
                if (recompensa > 0)
                    Append(conta, Operation.Reward, recompensa, Guid.NewGuid().ToString("N"));
                if (Write())
                    return true;
                (conta.cash, conta.history, conta.furtivoSaqueMascara,
                    conta.furtivoRestauraEmUtc, conta.furtivoBonusMascara) = anterior;
                return false;
            }
        }

        // Mochila e restauração do local de assalto na mesma gravação, como em SaveSolo com bag.
        internal bool SalvarSaqueDeAssalto(Account conta, int[] mochila, int local, long restauraEmUtc)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(conta) || !conta.soloMigrated ||
                    !MochilaSoloValida(mochila) || local < 0 || restauraEmUtc < 0)
                    return false;
                var anterior = (conta.soloBag, conta.assaltoRestauraEmUtc);
                var restauras = new long[Math.Max(conta.assaltoRestauraEmUtc?.Length ?? 0, local + 1)];
                if (conta.assaltoRestauraEmUtc != null)
                    Array.Copy(conta.assaltoRestauraEmUtc, restauras,
                        Math.Min(conta.assaltoRestauraEmUtc.Length, restauras.Length));
                restauras[local] = restauraEmUtc;
                conta.soloBag = (int[])mochila.Clone();
                conta.assaltoRestauraEmUtc = restauras;
                if (Write())
                    return true;
                (conta.soloBag, conta.assaltoRestauraEmUtc) = anterior;
                return false;
            }
        }

        // Só a confirmação de I/O publica o saldo e a conclusão do contrato.
        internal bool IniciarMudancaSolo(Account conta, int saldo, int concluido, int imovel, Action<bool> confirmar)
        {
            lock (gate)
            {
                if (bankWrite != null || !ContainsAccount(conta) || confirmar == null ||
                    !(saldo > 0 && concluido != 0 && imovel == 0 || saldo < 0 && imovel != 0 && concluido == 0))
                    return false;

                var anterior = (conta.cash, conta.completedJobs, conta.properties, conta.history);
                staging = true;
                try
                {
                    if (!SaveSolo(conta, saldo, property: imovel, completed: concluido))
                        return false;
                    var resultado = (conta.cash, conta.completedJobs, conta.properties, conta.history);
                    byte[] bytes = stagedBytes;
                    bankWrite = Task.Run(() => GravarBytes(bytes));
                    publishBank = sucesso =>
                    {
                        if (sucesso)
                            (conta.cash, conta.completedJobs, conta.properties, conta.history) = resultado;
                        confirmar(sucesso);
                    };
                    return true;
                }
                finally
                {
                    staging = false;
                    stagedBytes = null;
                    (conta.cash, conta.completedJobs, conta.properties, conta.history) = anterior;
                }
            }
        }

        // Prepare on the simulation thread. Only immutable bytes reach the I/O worker.
        internal bool BeginBank(Account account, Operation operation, int amount, int serial,
            Account target, Action<bool> completion)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || completion == null || !ContainsAccount(account) ||
                    operation is < Operation.Deposit or > Operation.Transfer ||
                    (operation == Operation.Transfer ? target == null || target == account || !ContainsAccount(target) : target != null))
                    return false;

                var before = new BalanceState(account);
                BalanceState targetBefore = target == null ? default : new BalanceState(target);
                staging = true;
                bool accepted;
                try { accepted = Apply(account,operation,amount,serial,target); }
                finally { staging = false; }
                if (!accepted)
                    return false;
                var after = new BalanceState(account);
                BalanceState targetAfter = target == null ? default : new BalanceState(target);
                before.Restore(account);
                if (target != null) targetBefore.Restore(target);
                byte[] bytes = stagedBytes;
                stagedBytes = null;
                bankWrite = Task.Run(() => GravarBytes(bytes));
                publishBank = success =>
                {
                    if (success)
                    {
                        after.Restore(account);
                        if (target != null) targetAfter.Restore(target);
                    }
                    completion(success);
                };
                return true;
            }
        }

        internal bool GravacaoOcupada
        {
            get { lock (gate) return bankWrite != null; }
        }

        internal void FinishBank(bool wait = false)
        {
            while (true)
            {
                Task<bool> pendente;
                lock (gate)
                {
                    pendente = bankWrite;
                    if (pendente == null || !wait && !pendente.IsCompleted)
                        return;
                    if (pendente.IsCompleted)
                    {
                        bool success = pendente.Status == TaskStatus.RanToCompletion && pendente.Result;
                        _ = pendente.Exception;
                        bankWrite = null;
                        Action<bool> publish = publishBank;
                        publishBank = null;
                        try { publish(success); }
                        finally { ConsumirAutosaveNaFila(); }
                        if (!wait)
                            return;
                        continue;
                    }
                }

                // Explicit waits never hold the ledger lock during I/O.
                try { pendente.GetAwaiter().GetResult(); }
                catch (Exception) when (pendente.IsFaulted || pendente.IsCanceled) { }
            }
        }

        private void ConsumirAutosaveNaFila()
        {
            var pendente = autosaveNaFila;
            autosaveNaFila = default;
            if (pendente.Ponto != null)
                IniciarAutosave(pendente.Conta, pendente.Ponto);
        }

        internal void FinalizarGravacoesNaInterrupcao(int limiteMs)
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            while (bankWrite is Task<bool> pendente)
            {
                int restante = limiteMs - (int)relogio.ElapsedMilliseconds;
                if (!pendente.IsCompleted)
                {
                    if (restante <= 0)
                        return;
                    try
                    {
                        using (EsperaNaSuspensaoMarker.Auto())
                            if (!pendente.Wait(restante)) return;
                    }
                    catch (AggregateException) { /* FinishBank publishes failure below. */ }
                }
                FinishBank();
            }
        }

        private readonly struct BalanceState
        {
            private readonly int cash, personal, business, serial;
            private readonly Entry[] history;
            internal BalanceState(Account account)
            {
                cash = account.cash; personal = account.personal; business = account.business;
                serial = account.serial; history = account.history;
            }
            internal void Restore(Account account)
            {
                account.cash = cash; account.personal = personal; account.business = business;
                account.serial = serial; account.history = history;
            }
        }

        internal enum EstadoOperacao
        {
            NaoTentada, LivroIndisponivel, BancoOcupado, RegraInvalida, LimiteEconomico,
            SerializacaoFalhou, Preparada, TentouGravar
        }

        // Resultado desta operação, não um "último erro" partilhado entre contas ou threads.
        internal readonly struct DiagnosticoOperacao
        {
            internal readonly EstadoOperacao Estado;
            internal readonly CostaArquivoTransacional.Gravacao Escrita;
            internal DiagnosticoOperacao(EstadoOperacao estado,
                CostaArquivoTransacional.Gravacao escrita = CostaArquivoTransacional.Gravacao.NaoTentada)
            {
                Estado = estado;
                Escrita = escrita;
            }
        }

        internal bool Apply(Account account, Operation op, int amount, int serial = 0, Account target = null,
            int vehicle = -1, long build = 0, bool fromBank = false, int weapon = -1, int relic = -1) =>
            AplicarComDiagnostico(account, op, amount, out _, serial, target, vehicle, build, fromBank, weapon, relic);

        private bool AplicarComDiagnostico(Account account, Operation op, int amount,
            out DiagnosticoOperacao diagnostico, int serial = 0, Account target = null, int vehicle = -1,
            long build = 0, bool fromBank = false, int weapon = -1, int relic = -1)
        {
            lock (gate)
            {
                if (!available)
                {
                    diagnostico = new(EstadoOperacao.LivroIndisponivel);
                    return false;
                }
                if (bankWrite != null)
                {
                    diagnostico = new(EstadoOperacao.BancoOcupado);
                    return false;
                }
                diagnostico = new(EstadoOperacao.RegraInvalida);
                if (amount <= 0 || amount > Limit || serial < 0
                    || !ContainsAccount(account) || serial != 0 && serial <= account.serial
                    || op != Operation.Transfer && target != null)
                    return false;
                if (relic >= 0 && (op != Operation.Reward || relic >= 12 || (account.relics & (1 << relic)) != 0))
                    return false;
                int cash = account.cash, personal = account.personal, business = account.business;
                switch (op)
                {
                    case Operation.Deposit: cash -= amount; personal += amount; break;
                    case Operation.Withdraw: personal -= amount; cash += amount; break;
                    case Operation.ToBusiness: personal -= amount; business += amount; break;
                    case Operation.ToPersonal: business -= amount; personal += amount; break;
                    case Operation.Transfer:
                        if (target == null || target == account || target.personal > Limit - amount
                            || !ContainsAccount(target))
                            return false;
                        personal -= amount; break;
                    case Operation.Reward: cash += amount; break;
                    case Operation.Payroll: personal += amount; break;
                    case Operation.Workshop:
                        if (vehicle < 0 || vehicle >= account.mods.Length)
                            return false;
                        if (fromBank) personal -= amount; else cash -= amount;
                        break;
                    case Operation.Purchase:
                        if (weapon >= 31 || weapon >= 0 && (account.weapons & (1 << weapon)) != 0) return false;
                        cash -= amount;
                        break;
                    default: return false;
                }
                if (cash is < 0 or > Limit || personal is < 0 or > Limit || business is < 0 or > Limit)
                {
                    diagnostico = new(EstadoOperacao.LimiteEconomico);
                    return false;
                }
                var prev = (account.cash, account.personal, account.business, account.serial, account.history, account.weapons, account.relics);
                long oldMod = op == Operation.Workshop ? account.mods[vehicle] : 0;
                Entry[] targetHistory = target?.history;
                string id = Guid.NewGuid().ToString("N");
                account.cash = cash; account.personal = personal; account.business = business;
                if (serial != 0)
                    account.serial = serial;
                Append(account, op, op is Operation.Transfer or Operation.Purchase or Operation.Workshop ? -amount : amount, id);
                if (op == Operation.Workshop)
                    account.mods[vehicle] = build;
                if (op == Operation.Purchase && weapon >= 0)
                    account.weapons |= 1 << weapon;
                if (relic >= 0)
                    account.relics |= 1 << relic;
                if (op == Operation.Transfer)
                {
                    target.personal += amount;
                    Append(target, op, amount, id);
                }
                if (Write(out diagnostico))
                    return true;
                (account.cash, account.personal, account.business, account.serial, account.history, account.weapons, account.relics) = prev;
                if (op == Operation.Workshop)
                    account.mods[vehicle] = oldMod;
                if (op == Operation.Transfer)
                {
                    target.personal -= amount;
                    target.history = targetHistory;
                }
                return false;
            }
        }

        internal bool ApplyDirty(Account account, int dirtyDelta, Operation op = Operation.DirtyGain,
            int serial = 0, int chopDay = -1, int chopMask = -1)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) || serial < 0 ||
                    serial != 0 && serial <= account.serial)
                    return false;
                long nextDirty = (long)account.dirtyCash + dirtyDelta;
                if (nextDirty is < 0 or > Limit)
                    return false;
                int prevDirty = account.dirtyCash, prevSerial = account.serial;
                int prevDay = account.chopShopDay, prevMask = account.chopShopMask;
                Entry[] prevHistory = account.history;
                account.dirtyCash = (int)nextDirty;
                if (serial != 0) account.serial = serial;
                if (chopDay >= 0) account.chopShopDay = chopDay;
                if (chopMask >= 0) account.chopShopMask = chopMask;
                if (dirtyDelta != 0)
                    Append(account, op, dirtyDelta, Guid.NewGuid().ToString("N"));
                if (Write(out _))
                    return true;
                account.dirtyCash = prevDirty;
                account.serial = prevSerial;
                account.chopShopDay = prevDay;
                account.chopShopMask = prevMask;
                account.history = prevHistory;
                return false;
            }
        }

        internal bool ApplyExtraWorkshop(Account account, int vehicle, int nextExtras, int cleanCost,
            bool fromBank = false, int serial = 0, long? nextBuild = null)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) ||
                    vehicle < 0 || vehicle >= CostaVehicle.GarageSize || cleanCost < 0 || cleanCost > Limit ||
                    serial < 0 || serial != 0 && serial <= account.serial)
                    return false;
                account.vehicleExtras ??= new int[CostaVehicle.GarageSize];
                if (account.vehicleExtras.Length != CostaVehicle.GarageSize)
                    Array.Resize(ref account.vehicleExtras, CostaVehicle.GarageSize);
                int cash = account.cash, personal = account.personal;
                if (fromBank) personal -= cleanCost; else cash -= cleanCost;
                if (cash is < 0 or > Limit || personal is < 0 or > Limit)
                    return false;
                int prevCash = account.cash, prevPersonal = account.personal, prevSerial = account.serial;
                int prevExtra = account.vehicleExtras[vehicle];
                long prevMod = account.mods[vehicle];
                Entry[] prevHistory = account.history;
                account.cash = cash;
                account.personal = personal;
                if (serial != 0) account.serial = serial;
                account.vehicleExtras[vehicle] = nextExtras;
                if (nextBuild.HasValue)
                    account.mods[vehicle] = nextBuild.Value;
                if (cleanCost > 0)
                    Append(account, Operation.Workshop, -cleanCost, Guid.NewGuid().ToString("N"));
                if (Write(out _))
                    return true;
                account.cash = prevCash;
                account.personal = prevPersonal;
                account.serial = prevSerial;
                account.vehicleExtras[vehicle] = prevExtra;
                account.mods[vehicle] = prevMod;
                account.history = prevHistory;
                return false;
            }
        }

        internal bool ApplyEmpire(Account account, CostaEmpireSave nextEmpire, int cleanDelta, int dirtyDelta,
            Operation op, bool toBank = true, int serial = 0)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) || nextEmpire == null ||
                    serial < 0 || serial != 0 && serial <= account.serial)
                    return false;
                long nextClean = (long)(toBank ? account.personal : account.cash) + cleanDelta;
                long nextDirty = (long)account.dirtyCash + dirtyDelta;
                if (nextClean is < 0 or > Limit || nextDirty is < 0 or > Limit)
                    return false;
                int prevCash = account.cash, prevPersonal = account.personal, prevDirty = account.dirtyCash, prevSerial = account.serial;
                CostaEmpireSave prevEmpire = account.empire;
                Entry[] prevHistory = account.history;
                if (toBank) account.personal = (int)nextClean; else account.cash = (int)nextClean;
                account.dirtyCash = (int)nextDirty;
                if (serial != 0) account.serial = serial;
                account.empire = CostaEmpireSave.Validar(nextEmpire.Copiar());
                if (cleanDelta != 0 || dirtyDelta != 0)
                    Append(account, op, cleanDelta != 0 ? cleanDelta : dirtyDelta, Guid.NewGuid().ToString("N"));
                if (Write(out _))
                    return true;
                account.cash = prevCash;
                account.personal = prevPersonal;
                account.dirtyCash = prevDirty;
                account.serial = prevSerial;
                account.empire = prevEmpire;
                account.history = prevHistory;
                return false;
            }
        }

        internal bool ApplyCrew(Account account, CostaCrewSave nextCrew, int cleanDelta,
            Operation op = Operation.CrewAction, int serial = 0)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) || nextCrew == null ||
                    serial < 0 || serial != 0 && serial <= account.serial)
                    return false;
                long nextCash = (long)account.cash + cleanDelta;
                if (nextCash is < 0 or > Limit)
                    return false;
                int prevCash = account.cash, prevSerial = account.serial;
                CostaCrewSave prevCrew = account.crew;
                Entry[] prevHistory = account.history;
                account.cash = (int)nextCash;
                if (serial != 0) account.serial = serial;
                account.crew = CostaCrewSave.Validar(nextCrew.Copiar());
                if (cleanDelta != 0)
                    Append(account, op, cleanDelta, Guid.NewGuid().ToString("N"));
                if (Write(out _))
                    return true;
                account.cash = prevCash;
                account.serial = prevSerial;
                account.crew = prevCrew;
                account.history = prevHistory;
                return false;
            }
        }

        internal bool ApplyPhoneService(Account account, int cleanCost, int vehicle = -1, int nextExtras = 0,
            bool updateExtras = false, int serial = 0)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) || cleanCost < 0 ||
                    cleanCost > Limit || serial < 0 || serial != 0 && serial <= account.serial)
                    return false;
                if (updateExtras && (vehicle < 0 || vehicle >= CostaVehicle.GarageSize))
                    return false;
                long nextCash = (long)account.cash - cleanCost;
                long nextPersonal = account.personal;
                if (nextCash < 0)
                {
                    nextCash = account.cash;
                    nextPersonal -= cleanCost;
                }
                if (nextCash is < 0 or > Limit || nextPersonal is < 0 or > Limit)
                    return false;
                int prevCash = account.cash, prevPersonal = account.personal, prevSerial = account.serial;
                int prevExtra = updateExtras ? account.vehicleExtras[vehicle] : 0;
                Entry[] prevHistory = account.history;
                account.cash = (int)nextCash;
                account.personal = (int)nextPersonal;
                if (serial != 0) account.serial = serial;
                if (updateExtras)
                {
                    account.vehicleExtras ??= new int[CostaVehicle.GarageSize];
                    account.vehicleExtras[vehicle] = nextExtras;
                }
                if (cleanCost > 0)
                    Append(account, Operation.PhoneService, -cleanCost, Guid.NewGuid().ToString("N"));
                if (Write(out _))
                    return true;
                account.cash = prevCash;
                account.personal = prevPersonal;
                account.serial = prevSerial;
                if (updateExtras) account.vehicleExtras[vehicle] = prevExtra;
                account.history = prevHistory;
                return false;
            }
        }

        internal bool SalvarTrocaDeProtagonista(Account conta, CostaDuoSave proximo)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta?.key != "solo" || !ContainsAccount(conta) ||
                    conta.duo == null || proximo?.profiles is not { Length: 2 } ||
                    proximo.profiles[0] == null || proximo.profiles[1] == null ||
                    proximo.activeIndex is < 0 or > 1 || proximo.activeIndex == conta.duo.activeIndex ||
                    proximo.profiles[proximo.activeIndex].pocketCash is < 0 or > Limit)
                    return false;
                // Créditos recebidos durante a transição ainda pertencem a quem saiu.
                proximo.profiles[conta.duo.activeIndex].pocketCash = conta.cash;
                var anterior = (conta.duo, conta.cash);
                conta.duo = proximo;
                conta.cash = proximo.profiles[proximo.activeIndex].pocketCash;
                if (Write()) return true;
                (conta.duo, conta.cash) = anterior;
                return false;
            }
        }

        internal bool RegistrarEstadia(Account conta, int motel, int preco, int vida, float folego, double horario)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta?.key != "solo" || !ContainsAccount(conta) ||
                    motel is < 0 or >= 3 || preco <= 0 || conta.cash < preco ||
                    vida is < 1 or > 125 || !float.IsFinite(folego) || folego < 0 || !double.IsFinite(horario) || horario < 0)
                    return false;
                var anterior = (conta.cash, conta.motelsMask, conta.checkpoint, conta.retomadaLivre, conta.history);
                conta.cash -= preco;
                conta.motelsMask |= 1 << motel;
                conta.checkpoint = ComDescanso(conta.checkpoint);
                conta.retomadaLivre = ComDescanso(conta.retomadaLivre);
                Append(conta, Operation.MotelStay, -preco, Guid.NewGuid().ToString("N"));
                if (Write()) return true;
                (conta.cash, conta.motelsMask, conta.checkpoint, conta.retomadaLivre, conta.history) = anterior;
                return false;
            }

            CostaCheckpoint ComDescanso(CostaCheckpoint anterior)
            {
                if (anterior == null) return null;
                var pronto = anterior.CopiarParaGravacao();
                pronto.health = pronto.healthMaximum = vida;
                pronto.stamina = folego;
                pronto.daylight = Math.Max(pronto.daylight, horario);
                return pronto;
            }
        }

        internal bool AplicarPortaMalas(Account conta, int mascara)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta?.key != "solo" || !ContainsAccount(conta) || mascara < 0)
                    return false;
                if (mascara == conta.trunkMask) return true;
                int anterior = conta.trunkMask;
                conta.trunkMask = mascara;
                if (Write()) return true;
                conta.trunkMask = anterior;
                return false;
            }
        }

        internal bool ApplyCoastalState(Account account, int cleanDelta, int dirtyDelta, Operation op, int serial = 0)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) ||
                    serial < 0 || serial != 0 && serial <= account.serial)
                    return false;
                long nextCash = (long)account.cash + cleanDelta;
                long nextDirty = (long)account.dirtyCash + dirtyDelta;
                if (nextCash is < 0 or > Limit || nextDirty is < 0 or > Limit)
                    return false;
                int prevCash = account.cash, prevDirty = account.dirtyCash, prevSerial = account.serial;
                Entry[] prevHistory = account.history;
                account.cash = (int)nextCash;
                account.dirtyCash = (int)nextDirty;
                if (serial != 0) account.serial = serial;
                if (cleanDelta != 0 || dirtyDelta != 0)
                    Append(account, op, cleanDelta != 0 ? cleanDelta : dirtyDelta, Guid.NewGuid().ToString("N"));
                if (Write(out _))
                    return true;
                account.cash = prevCash;
                account.dirtyCash = prevDirty;
                account.serial = prevSerial;
                account.history = prevHistory;
                return false;
            }
        }

        internal bool RewardGroup(IReadOnlyList<Account> members, int total)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || members.Count is < 1 or > 4 || total < members.Count)
                    return false;
                int share = total / members.Count;
                int remainder = total % members.Count;
                for (int i = 0; i < members.Count; i++)
                {
                    Account member = members[i];
                    if (member == null || !ContainsAccount(member) || member.cash > Limit - share - (i == 0 ? remainder : 0))
                        return false;
                    for (int j = 0; j < i; j++)
                        if (ReferenceEquals(member, members[j]))
                            return false;
                }

                var prior = new Entry[members.Count][];
                string id = Guid.NewGuid().ToString("N");
                for (int i = 0; i < members.Count; i++)
                {
                    Account member = members[i];
                    int amount = share + (i == 0 ? remainder : 0);
                    prior[i] = member.history;
                    member.cash += amount;
                    Append(member, Operation.Reward, amount, id);
                }
                if (Write())
                    return true;
                for (int i = 0; i < members.Count; i++)
                {
                    members[i].cash -= share + (i == 0 ? remainder : 0);
                    members[i].history = prior[i];
                }
                return false;
            }
        }

        internal bool PropertyBilling(Account account, int amount, long day, bool? automatic = null)
        {
            lock(gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account)) return false;
                var prior = (account.autoProperty, account.nextPropertyFee,account.personal,account.history);
                if (automatic.HasValue)
                {
                    if (automatic.Value == account.autoProperty) return true;
                    account.autoProperty=automatic.Value;
                    if (account.autoProperty && account.nextPropertyFee==0) account.nextPropertyFee=day+1;
                }
                else
                {
                    if(!account.autoProperty || amount<=0 || day<account.nextPropertyFee || account.personal<amount)
                        return false;
                    account.personal-=amount;
                    account.nextPropertyFee=day+1;
                    Append(account,Operation.PropertyFee,-amount,Guid.NewGuid().ToString("N"));
                }
                if(Write()) return true;
                (account.autoProperty,account.nextPropertyFee,account.personal,account.history)=prior;
                return false;
            }
        }

        private static long ProximaOrdemDeGravacao(Account conta)
        {
            long atual = Math.Max(conta.ultimoFreteOrdemGravacao,
                Math.Max(conta.checkpoint?.ordemGravacao ?? 0L, conta.retomadaLivre?.ordemGravacao ?? 0L));
            return atual == long.MaxValue ? long.MaxValue : Math.Max(atual, 0L) + 1;
        }

        private static void MarcarGravacao(Account conta, CostaCheckpoint ponto)
        {
            ponto.ordemGravacao = ProximaOrdemDeGravacao(conta);
            ponto.gravadoEmUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        internal bool SaveCampaign(Account account,string expected,int serial,CostaCampaign.Progress progress,int reward,CostaCheckpoint checkpoint = null)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || account.campaign?.node != expected || serial < 0 || serial != 0 && serial <= account.serial
                    || !ContainsAccount(account) || reward < 0 || account.cash > Limit-reward
                    || checkpoint != null && !checkpoint.Valid(progress?.node))
                    return false;
                var previous = (account.campaign, account.cash, account.serial, account.history, account.checkpoint, account.retomadaLivre);
                account.campaign = progress;
                if (checkpoint != null)
                {
                    var salvo = checkpoint.CopiarParaGravacao();
                    MarcarGravacao(account, salvo);
                    account.checkpoint = salvo;
                }
                account.retomadaLivre = null;
                account.cash += reward;
                if (serial != 0) account.serial = serial;
                if (reward > 0) Append(account,Operation.Reward,reward,Guid.NewGuid().ToString("N"));
                if (Write(mostrarProgresso: account.key == "solo")) return true;
                (account.campaign, account.cash, account.serial, account.history, account.checkpoint, account.retomadaLivre) = previous;
                return false;
            }
        }

        // O livro inteiro é transacional. Não fazer N SaveCampaign em sequência: uma
        // falha no segundo membro deixaria o grupo em capítulos/etapas diferentes.
        internal bool SalvarEtapaCompartilhada(Account[] contas, CostaCampaignExecution.State etapa)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || contas == null || contas.Length is < 2 or > 4 ||
                    etapa == null || string.IsNullOrEmpty(etapa.node)) return false;
                var antigos = new CostaCampaign.Progress[contas.Length];
                var proximos = new CostaCampaign.Progress[contas.Length];
                for (int i = 0; i < contas.Length; i++)
                {
                    var conta = contas[i];
                    var p = conta?.campaign;
                    if (p == null || conta.key == "solo" || !ContainsAccount(conta) || p.node != etapa.node ||
                        p.stage > etapa.stage || p.consequenceVersion > CostaCampaignConsequences.Version) return false;
                    for (int j = 0; j < i; j++) if (contas[j].key == conta.key) return false;
                    antigos[i] = p;
                    var proximo = proximos[i] = CostaCampaign.CopyProgress(p);
                    proximo.stage = etapa.stage;
                    proximo.execution = etapa.Copy();
                    proximo.execution.savePending = false;
                }
                for (int i = 0; i < contas.Length; i++) contas[i].campaign = proximos[i];
                if (Write()) return true;
                for (int i = 0; i < contas.Length; i++) contas[i].campaign = antigos[i];
                return false;
            }
        }

        internal bool TrocarCampanhaSolo(Account conta, bool paraMare)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta?.key != "solo" || !ContainsAccount(conta) ||
                    conta.campaign?.node == null || CostaMareDeVirada.Pertence(conta.campaign.node) == paraMare)
                    return false;
                var arquivo = conta.campanhaArquivada;
                var pontoArquivo = conta.checkpointCampanhaArquivada;
                if (arquivo == null && !paraMare ||
                    arquivo != null && CostaMareDeVirada.Pertence(arquivo.node) != paraMare)
                    return false;

                var ativo = conta.campaign;
                var pontoAtivo = conta.checkpoint;
                conta.campaign = arquivo ?? new CostaCampaign.Progress { node = CostaMareDeVirada.Primeiro };
                conta.checkpoint = pontoArquivo?.Valid(conta.campaign.node) == true ? pontoArquivo : null;
                conta.campanhaArquivada = ativo;
                conta.checkpointCampanhaArquivada = pontoAtivo;
                if (Write(mostrarProgresso: true))
                    return true;

                conta.campaign = ativo;
                conta.checkpoint = pontoAtivo;
                conta.campanhaArquivada = arquivo;
                conta.checkpointCampanhaArquivada = pontoArquivo;
                return false;
            }
        }

        internal bool AcenderBecoDaMare(Account conta)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta == null || conta.key != "solo" ||
                    !conta.soloMigrated || !ContainsAccount(conta))
                    return false;
                if (conta.becoDaMareAceso) return true;
                conta.becoDaMareAceso = true;
                if (Write(out var diagnostico, mostrarProgresso: true)) return true;
                conta.becoDaMareAceso = false;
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

        internal bool LiberarAzulDomingoDaMare(Account conta)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta == null || conta.key != "solo" ||
                    !conta.soloMigrated || !ContainsAccount(conta))
                    return false;
                if (conta.azulDomingoDaMare) return true;
                conta.azulDomingoDaMare = true;
                if (Write(out var diagnostico, mostrarProgresso: true)) return true;
                conta.azulDomingoDaMare = false;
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

        internal bool SaveCheckpoint(Account account, CostaCheckpoint checkpoint, bool preservarModoLivre = false)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || checkpoint == null ||
                    !checkpoint.Valid(account.campaign?.node ?? checkpoint.node) || !ContainsAccount(account))
                    return false;
                var anterior = (account.checkpoint, account.retomadaLivre);
                var salvo = checkpoint.CopiarParaGravacao();
                MarcarGravacao(account, salvo);
                account.checkpoint = salvo;
                if (!preservarModoLivre)
                    account.retomadaLivre = null;
                if (Write(mostrarProgresso: true))
                    return true;
                (account.checkpoint, account.retomadaLivre) = anterior;
                return false;
            }
        }

        internal bool IniciarAutosave(Account conta, CostaCheckpoint snapshot, bool enfileirarSeOcupado = false)
        {
            lock (gate)
            {
                if (!available || !ContainsAccount(conta) || snapshot?.Valid(CostaCheckpoint.Livre) != true)
                    return false;
                if (enfileirarSeOcupado && bankWrite == null && ReferenceEquals(contaDoUltimoAutosave, conta) &&
                    ReferenceEquals(conta.retomadaLivre, ultimoAutosave) &&
                    System.Diagnostics.Stopwatch.GetTimestamp() - ultimoAutosaveConcluidoEm <=
                        System.Diagnostics.Stopwatch.Frequency * 2L &&
                    snapshot.EquivalenteNoModoLivre(ultimoAutosave, mesmaInterrupcao: true))
                    return true;
                if (bankWrite != null)
                {
                    if (!enfileirarSeOcupado) return false;
                    if (ReferenceEquals(autosaveNaFila.Conta, conta) &&
                        snapshot.EquivalenteNoModoLivre(autosaveNaFila.Ponto, mesmaInterrupcao: true))
                        return true;
                    autosaveNaFila = (conta, snapshot);
                    GravandoProgresso = true;
                    return true;
                }
                CostaCheckpoint anterior = conta.retomadaLivre;
                byte[] bytes;
                var salvo = snapshot.CopiarParaGravacao();
                MarcarGravacao(conta, salvo);
                conta.retomadaLivre = salvo;
                try { bytes = Serializar(); }
                catch (Exception erro) when (erro is ArgumentException or InvalidOperationException or NotSupportedException)
                {
                    PublicarResultadoDoProgresso(false);
                    return false;
                }
                finally { conta.retomadaLivre = anterior; }
                GravandoProgresso = true;
                bankWrite = Task.Run(() => GravarBytes(bytes));
                publishBank = success =>
                {
                    if (success)
                    {
                        conta.retomadaLivre = salvo;
                        contaDoUltimoAutosave = conta;
                        ultimoAutosave = salvo;
                        ultimoAutosaveConcluidoEm = System.Diagnostics.Stopwatch.GetTimestamp();
                        // Focus e Pause podem oferecer o mesmo ponto; só dispense a segunda
                        // gravação se a primeira realmente persistiu. Em falha, a fila ainda tenta.
                        if (ReferenceEquals(autosaveNaFila.Conta, conta) &&
                            salvo.EquivalenteNoModoLivre(autosaveNaFila.Ponto, mesmaInterrupcao: true))
                            autosaveNaFila = default;
                    }
                    else
                        Debug.LogWarning("Não foi possível gravar a posição do modo livre.");
                    PublicarResultadoDoProgresso(success);
                };
                return true;
            }
        }

        internal bool SalvarUltimoFrete(Account conta, int etapa)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(conta) ||
                    etapa is < 1 or > 2 || etapa != conta.ultimoFrete + 1)
                    return false;
                var anterior = (conta.ultimoFrete, conta.ultimoFreteGravadoEmUtc, conta.ultimoFreteOrdemGravacao);
                conta.ultimoFreteOrdemGravacao = ProximaOrdemDeGravacao(conta);
                conta.ultimoFrete = etapa;
                conta.ultimoFreteGravadoEmUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (Write(mostrarProgresso: true))
                    return true;
                (conta.ultimoFrete, conta.ultimoFreteGravadoEmUtc, conta.ultimoFreteOrdemGravacao) = anterior;
                return false;
            }
        }

        // Recibos aditivos por save local. Um retry grava prêmio e recibo juntos.
        internal bool ConcluirUltimoDeposito(Account conta, int recibos, out int valor)
        {
            lock (gate)
            {
                valor = 0;
                if (!available || bankWrite != null || conta == null || !ContainsAccount(conta) ||
                    recibos <= 0 || (recibos & ~15) != 0 || ((recibos & 4) != 0 && (recibos & 3) != 3) ||
                    ((recibos & 8) != 0 && (recibos != 8 || (conta.ultimoDepositoPremios & 2) == 0))) return false;
                int novos = recibos & ~conta.ultimoDepositoPremios;
                if (novos == 0) return true;
                int premio = ((novos & 1) != 0 ? 1800 : 0) + ((novos & 4) != 0 ? 900 : 0) +
                    ((novos & 8) != 0 ? 650 : 0);
                if (conta.cash > Limit - premio) return false;
                var anterior = (conta.cash, conta.history, conta.ultimoDepositoPremios);
                conta.ultimoDepositoPremios |= novos;
                conta.cash += premio;
                if (premio > 0) Append(conta, Operation.Reward, premio, Guid.NewGuid().ToString("N"));
                if (!Write())
                {
                    (conta.cash, conta.history, conta.ultimoDepositoPremios) = anterior;
                    return false;
                }
                valor = premio;
                return true;
            }
        }

        internal bool AgirNoBanco(Account conta, int revisao, CostaBancoCampanha.Acao acao, int valor, out int recebido)
        {
            lock (gate)
            {
                recebido = 0;
                if (!available || bankWrite != null || conta == null || !ContainsAccount(conta) ||
                    !CostaBancoCampanha.Avancar(conta.bancoDasMares, revisao, acao, valor, out var novo, out int premio) ||
                    conta.cash > Limit - premio)
                    return false;
                var anterior = (conta.bancoDasMares, conta.cash, conta.history);
                conta.bancoDasMares = novo;
                if (premio > 0)
                {
                    conta.cash += premio;
                    Append(conta, Operation.Reward, premio, Guid.NewGuid().ToString("N"));
                }
                if (!Write())
                {
                    (conta.bancoDasMares, conta.cash, conta.history) = anterior;
                    return false;
                }
                recebido = premio;
                return true;
            }
        }

        internal bool BuyFashion(Account account, int id) =>
            CostaFashion.TryGet(id, out CostaFashion.Piece piece) && piece.Unlock == CostaFashion.Source.Shop &&
            SaveFashion(account, CostaFashion.Bit(id), null, piece.Price);

        internal bool DecorarImovel(Account conta, bool garagem, int estilo)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta == null || (conta.properties & 1) == 0 ||
                    !ContainsAccount(conta) || estilo is < 0 or > 3)
                    return false;
                ref int atual = ref (garagem ? ref conta.estiloGaragem : ref conta.estiloCasa);
                int anterior = atual;
                atual = estilo;
                if (Write())
                    return true;
                atual = anterior;
                return false;
            }
        }

        internal bool AvancarInvestigacao(Account conta, int escolha, Vector3 onde)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta == null || !ContainsAccount(conta))
                    return false;
                var anterior = conta.investigacao;
                if (!CostaInvestigacao.Avancar(ref conta.investigacao, escolha, onde))
                    return false;
                if (Write())
                    return true;
                conta.investigacao = anterior;
                return false;
            }
        }

        internal bool OperarComercio(Account conta, int local, int acao, int saldoExibido = -1, long ultimoPedido = -1)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta == null || !ContainsAccount(conta))
                    return false;
                // Mesmo se o saldo voltar ao valor anterior, não repetir uma
                // compra velha após o período de espera ou uma reconexão.
                if ((acao is CostaComercio.Pastel or CostaComercio.Suco) &&
                    (saldoExibido != conta.cash || ultimoPedido != conta.comercio.proximoLanche))
                    return false;
                var anterior = (conta.comercio, conta.cash);
                if (!CostaComercio.Aplicar(ref conta.comercio, ref conta.cash, local, acao, DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
                    return false;
                if (Write())
                    return true;
                (conta.comercio, conta.cash) = anterior;
                return false;
            }
        }

        internal bool RegistrarNaufragio(IReadOnlyList<string> equipe)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || equipe.Count is < 1 or > 2)
                    return false;
                var alteradas = new List<Account>(2);
                foreach (string chave in equipe)
                {
                    Account conta = FindByKey(chave);
                    if (conta == null)
                        return false;
                    if (!conta.naufragioConcluido)
                        alteradas.Add(conta);
                }
                if (alteradas.Count == 0)
                    return true;
                foreach (var conta in alteradas)
                    conta.naufragioConcluido = true;
                if (Write())
                    return true;
                foreach (var conta in alteradas)
                    conta.naufragioConcluido = false;
                return false;
            }
        }

        internal bool EquipFashion(Account account, long look) => SaveFashion(account, 0, look, 0);

        internal bool GrantFashion(Account account, CostaFashion.Source source, int city = -1)
        {
            if (source == CostaFashion.Source.Shop)
                return false;
            int items = CostaFashion.Rewards(source, city);
            return items != 0 && SaveFashion(account, items, null, 0);
        }

        private bool SaveFashion(Account account, int items, long? look, int price)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || account == null ||
                    !ContainsAccount(account) || account.cash < price ||
                    price > 0 && (account.fashionOwned & items) != 0 ||
                    look.HasValue && !CostaFashion.OwnsLook(account.fashionOwned, look.Value))
                    return false;
                int owned = account.fashionOwned | items;
                long equipped = look ?? account.fashionEquipped;
                if (owned == account.fashionOwned && equipped == account.fashionEquipped)
                    return true;
                var previous = (account.fashionOwned, account.fashionEquipped, account.cash, account.history);
                account.fashionOwned = owned;
                account.fashionEquipped = equipped;
                account.cash -= price;
                if (price > 0)
                    Append(account, Operation.Purchase, -price, Guid.NewGuid().ToString("N"));
                if (Write())
                    return true;
                (account.fashionOwned, account.fashionEquipped, account.cash, account.history) = previous;
                return false;
            }
        }

        internal bool BuyVehicle(Account account, int vehicleIndex, int price, int serial = 0, bool fromBank = false)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account)
                    || vehicleIndex < 0 || vehicleIndex >= CostaVehicle.GarageSize
                    || price <= 0 || price > Limit || serial < 0 || serial != 0 && serial <= account.serial
                    || account.OwnsVehicle(vehicleIndex))
                    return false;
                int cash = account.cash, personal = account.personal;
                if (fromBank) personal -= price; else cash -= price;
                if (cash < 0 || personal < 0)
                    return false;
                var prev = (account.cash, account.personal, account.serial, account.history, account.ownedVehicles, account.ownedVehiclesLocal, account.activeGarageVehicle);
                account.cash = cash;
                account.personal = personal;
                if (serial != 0) account.serial = serial;
                account.SetOwnedVehicle(vehicleIndex);
                account.activeGarageVehicle = vehicleIndex;
                Append(account, Operation.Dealer, -price, Guid.NewGuid().ToString("N"));
                if (Write())
                    return true;
                (account.cash, account.personal, account.serial, account.history, account.ownedVehicles, account.ownedVehiclesLocal, account.activeGarageVehicle) = prev;
                return false;
            }
        }

        internal bool SetGarageVehicle(Account account, int vehicleIndex)
        {
            lock (gate)
            {
                if (!available || vehicleIndex < 0 || vehicleIndex >= CostaVehicle.GarageSize ||
                    !ContainsAccount(account) || !account.OwnsVehicle(vehicleIndex))
                    return false;
                if (account.activeGarageVehicle == vehicleIndex)
                    return true;
                if (bankWrite != null)
                    return false;
                int prev = account.activeGarageVehicle;
                account.activeGarageVehicle = vehicleIndex;
                if (Write())
                    return true;
                account.activeGarageVehicle = prev;
                return false;
            }
        }

        internal bool SaveTerritoryState(Account account, int mask, int vaultDelta = 0, int bonus = 0)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) ||
                    bonus < 0 || (long)account.cash + bonus > Limit)
                    return false;
                var anterior = (account.territoryMask, account.territoryVault, account.cash, account.history);
                account.territoryMask = mask;
                account.territoryVault = (int)Math.Min(Limit, Math.Max(0L, (long)account.territoryVault + vaultDelta));
                account.cash += bonus;
                if (bonus > 0) Append(account, Operation.Reward, bonus, Guid.NewGuid().ToString("N"));
                if (Write())
                    return true;
                (account.territoryMask, account.territoryVault, account.cash, account.history) = anterior;
                return false;
            }
        }

        internal bool CollectTerritoryVault(Account account, int serial, out int collected)
        {
            collected = 0;
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(account) || account.territoryVault <= 0
                    || serial < 0 || serial != 0 && serial <= account.serial)
                    return false;
                int amount = Mathf.Min(account.territoryVault, Limit - account.cash);
                if (amount <= 0)
                    return false;
                var prev = (account.cash, account.territoryVault, account.serial, account.history);
                account.cash += amount;
                account.territoryVault -= amount;
                if (serial != 0) account.serial = serial;
                Append(account, Operation.TerritoryIncome, amount, Guid.NewGuid().ToString("N"));
                if (Write())
                {
                    collected = amount;
                    return true;
                }
                (account.cash, account.territoryVault, account.serial, account.history) = prev;
                return false;
            }
        }

        private static void Append(Account a, Operation op, int amount, string id)
        {
            int copy = Math.Min(a.history.Length, 11);
            var result = new Entry[copy+1];
            Array.Copy(a.history, Math.Max(0,a.history.Length-copy), result, 0, copy);
            result[^1] = new Entry { operation = op, amount = amount, id = id, utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() };
            a.history = result;
        }

        private byte[] Serializar() => System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(book));

        // Os caminhos síncrono e assíncrono compartilham a mesma gravação. Nos testes,
        // uma falha de disco atinge também o banco, não apenas compras síncronas.
        private bool GravarBytes(byte[] bytes) =>
            GravarBytesComDiagnostico(bytes) == CostaArquivoTransacional.Gravacao.Confirmada;

        private CostaArquivoTransacional.Gravacao GravarBytesComDiagnostico(byte[] bytes) =>
            gravarParaTeste == null ? arquivo.GravarComDiagnostico(bytes)
            // O adaptador booleano de teste não fornece garantias em caso de falha.
            : gravarParaTeste(bytes) ? CostaArquivoTransacional.Gravacao.Confirmada
                : CostaArquivoTransacional.Gravacao.PublicacaoIndeterminada;

        private bool Write(bool mostrarProgresso = false) => Write(out _, mostrarProgresso);

        private bool Write(out DiagnosticoOperacao diagnostico, bool mostrarProgresso = false)
        {
            byte[] bytes;
            try { bytes = Serializar(); }
            catch (Exception erro) when (erro is ArgumentException or InvalidOperationException or NotSupportedException)
            {
                diagnostico = new(EstadoOperacao.SerializacaoFalhou);
                if (mostrarProgresso && !staging) PublicarResultadoDoProgresso(false);
                return false;
            }
            if (staging)
            {
                diagnostico = new(EstadoOperacao.Preparada);
                stagedBytes = bytes;
                return true;
            }
            var resultado = GravarBytesComDiagnostico(bytes);
            diagnostico = new(EstadoOperacao.TentouGravar, resultado);
            bool gravado = resultado == CostaArquivoTransacional.Gravacao.Confirmada;
            if (mostrarProgresso)
                PublicarResultadoDoProgresso(gravado);
            if (gravado)
                return true;
            Debug.LogWarning("Não foi possível gravar o progresso de Costa Livre.");
            return false;
        }
    }

    [Serializable]
    internal sealed class CostaEmpireSave
    {
        internal const int SchemeCount = 4;

        public int ownedMask;
        public int[] securityLevel = new int[SchemeCount];
        public int[] capacityLevel = new int[SchemeCount];
        public int[] launderLevel = new int[SchemeCount];
        public int[] dirtyStock = new int[SchemeCount];
        public int[] pausedUntilUtc = new int[SchemeCount];
        public int heat;
        public long lastTickUtc;

        internal CostaEmpireSave Copiar()
        {
            var c = new CostaEmpireSave
            {
                ownedMask = ownedMask,
                heat = heat,
                lastTickUtc = lastTickUtc
            };
            if (securityLevel != null) Array.Copy(securityLevel, c.securityLevel, Math.Min(securityLevel.Length, SchemeCount));
            if (capacityLevel != null) Array.Copy(capacityLevel, c.capacityLevel, Math.Min(capacityLevel.Length, SchemeCount));
            if (launderLevel != null) Array.Copy(launderLevel, c.launderLevel, Math.Min(launderLevel.Length, SchemeCount));
            if (dirtyStock != null) Array.Copy(dirtyStock, c.dirtyStock, Math.Min(dirtyStock.Length, SchemeCount));
            if (pausedUntilUtc != null) Array.Copy(pausedUntilUtc, c.pausedUntilUtc, Math.Min(pausedUntilUtc.Length, SchemeCount));
            return c;
        }

        internal static CostaEmpireSave Validar(CostaEmpireSave estado)
        {
            estado ??= new CostaEmpireSave();
            estado.ownedMask &= (1 << SchemeCount) - 1;
            estado.heat = Math.Clamp(estado.heat, 0, 100);
            if (estado.lastTickUtc < 0) estado.lastTickUtc = 0;
            Normalizar(ref estado.securityLevel, 0, 3);
            Normalizar(ref estado.capacityLevel, 0, 3);
            Normalizar(ref estado.launderLevel, 0, 3);
            Normalizar(ref estado.dirtyStock, 0, CostaLedger.Limit);
            Normalizar(ref estado.pausedUntilUtc, 0, int.MaxValue);
            return estado;
        }

        private static void Normalizar(ref int[] vetor, int min, int max)
        {
            if (vetor == null) vetor = new int[SchemeCount];
            else if (vetor.Length != SchemeCount) Array.Resize(ref vetor, SchemeCount);
            for (int i = 0; i < SchemeCount; i++)
                vetor[i] = Math.Clamp(vetor[i], min, max);
        }
    }

    [Serializable]
    internal sealed class CostaCrewSave
    {
        internal const int MaxRoster = 4;
        internal const int MaxActive = 2;

        [Serializable]
        internal sealed class Member
        {
            public int role; // 0 = Motorista, 1 = Atirador, 2 = Hacker, 3 = Olheiro
            public int level = 1;
            public int xp;
            public int loyalty = 70;
            public long recoverUntilUtc;
            public bool hired;

            internal Member Copiar() => (Member)MemberwiseClone();
        }

        public Member[] members = new Member[MaxRoster];
        public int activeSlot0 = -1;
        public int activeSlot1 = -1;

        internal CostaCrewSave Copiar()
        {
            var c = new CostaCrewSave
            {
                activeSlot0 = activeSlot0,
                activeSlot1 = activeSlot1
            };
            for (int i = 0; i < MaxRoster; i++)
                c.members[i] = members != null && i < members.Length && members[i] != null
                    ? members[i].Copiar() : new Member { role = i };
            return c;
        }

        internal static CostaCrewSave Validar(CostaCrewSave estado)
        {
            estado ??= new CostaCrewSave();
            if (estado.members == null) estado.members = new Member[MaxRoster];
            else if (estado.members.Length != MaxRoster) Array.Resize(ref estado.members, MaxRoster);
            for (int i = 0; i < MaxRoster; i++)
            {
                var m = estado.members[i] ??= new Member { role = i };
                m.role = Math.Clamp(m.role, 0, 3);
                m.level = Math.Clamp(m.level, 1, 5);
                m.xp = Math.Max(0, m.xp);
                m.loyalty = Math.Clamp(m.loyalty, 0, 100);
                if (m.recoverUntilUtc < 0) m.recoverUntilUtc = 0;
            }
            if (estado.activeSlot0 is < -1 or >= MaxRoster ||
                estado.activeSlot0 >= 0 && !estado.members[estado.activeSlot0].hired)
                estado.activeSlot0 = -1;
            if (estado.activeSlot1 is < -1 or >= MaxRoster ||
                estado.activeSlot1 == estado.activeSlot0 ||
                estado.activeSlot1 >= 0 && !estado.members[estado.activeSlot1].hired)
                estado.activeSlot1 = -1;
            return estado;
        }
    }

    [Serializable]
    internal sealed class CostaDuoSave
    {
        [Serializable]
        internal sealed class Profile
        {
            public string name;
            public float x, y, z, yaw;
            public int health = 100;
            public int equippedWeapon;
            public int outfit;
            public long fashion;
            public int pocketCash = 2250;
            public bool initialized;

            internal Profile Copiar() => (Profile)MemberwiseClone();
        }

        public int activeIndex; // 0 = Lúcia, 1 = Jason
        public Profile[] profiles = new Profile[2];

        internal CostaDuoSave Copiar() => new()
        {
            activeIndex = activeIndex,
            profiles = new[] { profiles[0].Copiar(), profiles[1].Copiar() }
        };

        internal static CostaDuoSave Validar(CostaDuoSave estado)
        {
            estado ??= new CostaDuoSave();
            estado.activeIndex = Math.Clamp(estado.activeIndex, 0, 1);
            if (estado.profiles == null) estado.profiles = new Profile[2];
            else if (estado.profiles.Length != 2) Array.Resize(ref estado.profiles, 2);

            for (int i = 0; i < 2; i++)
            {
                var p = estado.profiles[i] ??= new Profile();
                if (string.IsNullOrEmpty(p.name)) p.name = i == 0 ? "Lúcia" : "Jason";
                if (!p.initialized)
                {
                    p.outfit = i == 0 ? 18 : 42;
                    p.fashion = i == 0 ? 0x15L : 0x0AL;
                    p.health = 100;
                    p.x = i == 0 ? -24f : -36f;
                    p.z = i == 0 ? 22f : 38f;
                    p.initialized = true;
                }
                p.health = Math.Clamp(p.health, 1, 200);
                p.pocketCash = Math.Clamp(p.pocketCash, 0, CostaLedger.Limit);
            }
            return estado;
        }
    }

    [Serializable]
    internal sealed class CostaBodyStatsSave
    {
        public int stamina = 15;
        public int shooting = 15;
        public int driving = 15;
        public int respect = 10;

        internal static CostaBodyStatsSave Validar(CostaBodyStatsSave s)
        {
            s ??= new CostaBodyStatsSave();
            s.stamina = Math.Clamp(s.stamina, 0, 100);
            s.shooting = Math.Clamp(s.shooting, 0, 100);
            s.driving = Math.Clamp(s.driving, 0, 100);
            s.respect = Math.Clamp(s.respect, 0, 100);
            return s;
        }
    }

    [Serializable]
    internal sealed class CostaOrlaGramSave
    {
        public int viralFame;
        public int postsCount;
        public string lastTag = "";
        public bool bountyActive;

        internal static CostaOrlaGramSave Validar(CostaOrlaGramSave o)
        {
            o ??= new CostaOrlaGramSave();
            o.viralFame = Math.Clamp(o.viralFame, 0, 100);
            o.postsCount = Math.Max(0, o.postsCount);
            o.lastTag ??= "";
            return o;
        }
    }
}
