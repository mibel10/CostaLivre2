using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaJobs
    {
        internal enum Action { Inspect, Checkpoint, Drive, Alert, Breach, Collect, Fight, Seize, DeliverVehicle }
        internal enum Haul { Case, Bullion, Gems, Drives, Records, Artifact }
        internal const int OriginalCount = 6;

        internal readonly struct Step
        {
            internal readonly Vector3 Point;
            internal readonly Action Mode;
            internal readonly int Count;
            internal readonly int Vehicle;
            internal readonly Haul Loot;
            private readonly string english;
            private readonly string portuguese;

            internal string Title => L(english, portuguese);
            internal float Radius => Mode switch
            {
                Action.Drive or Action.DeliverVehicle => 5.4f,
                Action.Checkpoint => 3.4f,
                Action.Seize => 3.25f,
                _ => 2.15f
            };

            internal Step(Vector3 point, Action action, string en, string pt, int count = 1, int vehicle = -1,
                Haul loot = Haul.Case)
            {
                Point = point;
                Mode = action;
                Count = count;
                Vehicle = vehicle;
                Loot = loot;
                english = en;
                portuguese = pt;
            }
        }

        internal sealed class Job
        {
            internal readonly int Reward;
            internal readonly float TimeLimit;
            internal readonly Step[] Steps;
            private readonly string english;
            private readonly string portuguese;

            internal string Title => L(english, portuguese);

            internal Job(string en, string pt, int reward, float limit, params Step[] steps)
            {
                english = en;
                portuguese = pt;
                Reward = reward;
                TimeLimit = limit;
                Steps = steps;
            }
        }

        private static readonly Job[] Original =
        {
            new("Hotel courier", "Entrega no hotel", 3500, 0,
                new(CostaCity.CitySpawn + Vector3.left * 4, Action.Inspect, "Pick up the guest package", "Recolha o pacote do hóspede"),
                new(CostaCity.HotelDrop, Action.Inspect, "Hand it in at hotel reception", "Entregue na recepção do hotel")),
            new("Museum inventory", "Inventário do museu", 3900, 0,
                new(CostaCity.Museum + new Vector3(-7, 0, 4), Action.Inspect, "Scan the bronze sculpture", "Catalogue a escultura de bronze"),
                new(CostaCity.Museum + new Vector3(0, 0, 4), Action.Inspect, "Scan the center exhibit", "Catalogue a peça central"),
                new(CostaCity.Museum + new Vector3(7, 0, 4), Action.Inspect, "File the final inventory entry", "Registre a última peça")),
            new("City sprint", "Circuito de Santa Luz", 5200, 80,
                new(new Vector3(-29, 0, 31), Action.Drive, "Drive through the start", "Passe de carro pela largada"),
                new(new Vector3(-30, 0, 76), Action.Drive, "Reach the boulevard checkpoint", "Passe pelo ponto na avenida"),
                new(new Vector3(18, 0, 76), Action.Drive, "Cross the eastern intersection", "Cruze o entroncamento leste"),
                new(new Vector3(18, 0, 123), Action.Drive, "Follow the road to Mirante", "Siga pela avenida do Mirante"),
                new(new Vector3(65, 0, 123), Action.Drive, "Finish by the amusement park", "Termine ao lado do parque")),
            new("Aurea display", "Vitrine Áurea", 4500, 65,
                new(CostaCity.Jeweler, Action.Inspect, "Collect the display sample", "Retire a amostra da vitrine"),
                new(CostaCity.Gallery, Action.Inspect, "Deliver the sample to the museum", "Leve a amostra ao museu")),
            new("Station recovery", "Recuperação na delegacia", 6100, 0,
                new(CostaCity.Station + new Vector3(0, 0, 4), Action.Alert, "Collect the marked evidence case", "Recolha a maleta de provas marcada"),
                new(HarborBlockout.Safehouse, Action.Checkpoint, "Evade the responding officers", "Despiste os policiais até o esconderijo")),
            new("Property survey", "Vistoria de imóveis", 4300, 0,
                new(CostaCity.Estate[0] + Vector3.back * 4, Action.Inspect, "Inspect Vila 01", "Vistorie a Vila 01"),
                new(CostaCity.Estate[1] + Vector3.back * 4, Action.Inspect, "Inspect Vila 02", "Vistorie a Vila 02"),
                new(CostaCity.Estate[2] + Vector3.back * 4, Action.Inspect, "Submit the final property report", "Entregue o laudo da última vila"))
        };

        internal static readonly Job[] List = BuildList();

        private static Job[] BuildList()
        {
            Job[] list = new Job[Original.Length + CostaContracts.List.Length];
            Original.CopyTo(list, 0);
            CostaContracts.List.CopyTo(list, Original.Length);
            return list;
        }

        internal static readonly int[] Prices = { 3800, 7200, 12900 };
        private GameObject[] doors = System.Array.Empty<GameObject>();
        internal static readonly int[] WeaponPrices = { 1200, 2700, 3400, 4900, 6200 };
        private int stage;
        private float deadline;
        private float messageUntil;
        private float proximaTentativaDePremio;
        private readonly System.Collections.Generic.Queue<(int Id, int Segundos)> premiosPendentes = new();
        private readonly CostaArquivoTransacional arquivoPremios;
        private readonly int[] premiosRegistrados;
        internal bool SlotRequerReleitura => Ledger.LeituraInsegura || arquivoPremios.LeituraInsegura;
        internal bool PodeAbrirSlot => Ledger.Disponivel && !arquivoPremios.LeituraInsegura;
        private int segundosParaRegistrar = -1;
        internal bool RegistroDePremioPendente => segundosParaRegistrar >= 0;
        private string noticeEn = "";
        private string noticePt = "";

        internal CostaBag Bag { get; }
        internal readonly CostaLedger Ledger;
        internal CostaLedger.Account Account { get; }

        internal CostaJobs()
        {
            int slot = CostaSlots.Atual;
            Ledger = new CostaLedger(CostaSlots.ArquivoDoSaldo(slot));
            bool precisaLegado = slot == 0 && Ledger.Disponivel && Ledger.ContaSoloExistente?.soloMigrated != true;
            var fonte = precisaLegado ? CostaPreferencias.FonteParaMigracao() : null;
            if (precisaLegado && fonte == null)
                Ledger.BloquearMigracaoIncerta();
            Bag = fonte != null ? CostaBag.Load(fonte.LerString("CostaBag")) : new CostaBag();
            Account = Ledger.Get("solo", fonte?.LerInt("CostaCredits", 4500) ?? 4500);
            if (Ledger.Disponivel && !Account.soloMigrated)
            {
                int concluidas = (fonte?.LerInt("CostaCompleted") ?? 0)
                    | ((fonte?.LerInt("CostaPortPaid") ?? 0) != 0 ? PortCompletion : 0);
                Ledger.MigrateSolo(Account, fonte?.LerInt("CostaArsenal") ?? 0, fonte?.LerInt("CostaOwned") ?? 0,
                    concluidas, Bag.Amounts);
            }
            Bag.Replace(Account.soloBag);

            // Journal lives beside each save, independently of an in-flight ledger write.
            arquivoPremios = new CostaArquivoTransacional(CostaSlots.ArquivoDoSaldo(slot) + ".contratos-pendentes");
            var registros = arquivoPremios.Ler(LerPremios);
            premiosRegistrados = PodeAbrirSlot && registros != null ? registros : new int[List.Length];
            for (int id = 0; id < premiosRegistrados.Length; id++)
                if (premiosRegistrados[id] != 0 && !Completed(id))
                    premiosPendentes.Enqueue((id, premiosRegistrados[id] - 1));
        }
        internal int DailyPropertyCost => ((Owned(0)?1:0)+(Owned(1)?1:0)+(Owned(2)?1:0))*100;
        internal static long BankDay => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()/86400;
        internal int Credits => Account.cash;
        internal int Active { get; private set; } = -1;
        internal bool InProgress => Active >= 0;
        internal Step Current => InProgress && Active < List.Length && stage >= 0 && stage < List[Active].Steps.Length ? List[Active].Steps[stage] : default;
        internal int StepNumber => stage + 1;
        internal float Remaining => deadline > 0 ? Mathf.Max(0, deadline - Time.time) : -1;
        internal string Notice => Time.time < messageUntil ? L(noticeEn, noticePt)
            : RegistroDePremioPendente
                ? L("Could not record completion yet. Keep the game open to retry.",
                    "Conclusão ainda não registrada. Mantenha o jogo aberto para tentar de novo.")
                : premiosPendentes.Count > 0 ? L("Contract reward queued", "Recompensa do contrato na fila") : "";

        internal void AttachDoors(GameObject[] entrances)
        {
            doors = entrances;
            SetOnlineDoors(false);
        }

        internal void SetOnlineDoors(bool online)
        {
            for (int i = 0; i < doors.Length; i++)
                SetDoorObstacle(doors[i], online || !Owned(i));
        }

        private static void SetDoorObstacle(GameObject door, bool solid)
        {
            var doorCollider = door != null ? door.GetComponent<Collider>() : null;
            if (doorCollider != null) doorCollider.enabled = solid;
            var obstacle = door != null ? door.GetComponent<UnityEngine.AI.NavMeshObstacle>() : null;
            if (obstacle != null) obstacle.enabled = solid;
        }

        internal bool Completed(int job) => (Account.completedJobs & (1 << job)) != 0;
        internal bool Owned(int index) => (Account.properties & (1 << index)) != 0;

        internal bool OwnsWeapon(int slot) => slot >= 0 && slot < WeaponPrices.Length && (slot == 0 || (Account.weapons & (1 << slot)) != 0);

        internal bool BuyWeapon(int slot, System.Func<int, int> priceFor)
        {
            if (slot < 0 || slot >= WeaponPrices.Length || OwnsWeapon(slot))
                return false;

            int price = priceFor(WeaponPrices[slot]);
            return Credits >= price && Ledger.Apply(Account,CostaLedger.Operation.Purchase,price,weapon:slot);
        }

        private float pausedAt, inicioDoContrato;

        internal void PauseForSession() => pausedAt = Time.time;

        internal void ResumeAfterSession()
        {
            float pausa = Time.time - pausedAt;
            if (deadline > 0)
                deadline += pausa;
            if (InProgress)
                inicioDoContrato += pausa;
        }

        internal void Select(int job)
        {
            if (RegistroDePremioPendente)
                return;
            Active = job;
            inicioDoContrato = Time.time;
            stage = 0;
            deadline = 0;
        }

        internal void CheckClock()
        {
            if (InProgress && !RegistroDePremioPendente && deadline > 0 && Time.time >= deadline)
            {
                Select(-1);
                Message("Time expired. Restart the job from the board.", "Tempo esgotado. Reinicie a missão no quadro.");
            }
        }

        internal bool Advance(Vector3 position, bool driving, bool interact)
        {
            if (!InProgress || RegistroDePremioPendente)
                return false;

            Step step = Current;
            if (step.Mode > Action.Alert || !Near(position, step.Point, step.Radius))
                return false;

            bool reached = step.Mode == Action.Checkpoint || (step.Mode == Action.Drive ? driving : !driving && interact);
            if (!reached)
                return false;

            CompleteStep();
            return step.Mode == Action.Alert;
        }

        internal int CompletionSerial { get; private set; }
        internal (string titulo, int etapas, int segundos, int premio) UltimoContrato { get; private set; }

        internal void CompleteStep()
        {
            if (!InProgress || RegistroDePremioPendente)
                return;
            Job job = List[Active];
            if (stage == 0 && job.TimeLimit > 0)
                deadline = Time.time + job.TimeLimit;

            stage++;
            if (stage == job.Steps.Length)
            {
                if (!Completed(Active))
                {
                    segundosParaRegistrar = Mathf.Clamp(Mathf.RoundToInt(Time.time - inicioDoContrato), 0, 86400);
                    deadline = 0;
                    if (!RegistrarConclusaoPendente())
                        Message("Could not record completion yet. Keep the game open to retry.",
                            "Conclusão ainda não registrada. Mantenha o jogo aberto para tentar de novo.");
                    else
                        proximaTentativaDePremio = 0f;
                    return;
                }
                Message("Job complete", "Missão concluída");
                UltimoContrato = (job.Title, job.Steps.Length, Mathf.Max(0, Mathf.RoundToInt(Time.time - inicioDoContrato)), 0);
                CompletionSerial++;
                Select(-1);
            }
        }

        private static int[] LerPremios(byte[] dados)
        {
            // Per contract ID: seconds + 1, little endian; zero means absent.
            if (dados.Length == 0 || dados.Length % sizeof(int) != 0 || dados.Length > List.Length * sizeof(int))
                return null;
            var registros = new int[List.Length];
            for (int id = 0; id < dados.Length / sizeof(int); id++)
            {
                int off = id * sizeof(int);
                int valor = dados[off] | dados[off + 1] << 8 | dados[off + 2] << 16 | dados[off + 3] << 24;
                if (valor is < 0 or > 86401)
                    return null;
                registros[id] = valor;
            }
            return registros;
        }

        private bool RegistrarConclusaoPendente()
        {
            if (!RegistroDePremioPendente || Active < 0 || Active >= premiosRegistrados.Length)
                return false;
            int id = Active, segundos = segundosParaRegistrar;
            if (!Completed(id) && premiosRegistrados[id] == 0)
            {
                var dados = new byte[premiosRegistrados.Length * sizeof(int)];
                for (int i = 0; i < premiosRegistrados.Length; i++)
                {
                    int valor = i == id ? segundos + 1 : premiosRegistrados[i];
                    int off = i * sizeof(int);
                    dados[off] = (byte)(valor & 255);
                    dados[off + 1] = (byte)((valor >> 8) & 255);
                    dados[off + 2] = (byte)((valor >> 16) & 255);
                    dados[off + 3] = (byte)((valor >> 24) & 255);
                }
                if (!arquivoPremios.Gravar(dados))
                    return false;
                premiosRegistrados[id] = segundos + 1;
                premiosPendentes.Enqueue((id, segundos));
            }
            segundosParaRegistrar = -1;
            Select(-1);
            Message("Contract complete. Reward queued for payment.",
                "Contrato concluído. Recompensa na fila para pagamento.");
            return true;
        }

        internal bool PremioPendente(int id) => id >= 0 && id < premiosRegistrados.Length &&
            (id == Active && RegistroDePremioPendente || premiosRegistrados[id] != 0 && !Completed(id));

        private bool premioAcabouDeSerPago;

        internal bool AtualizarPremiosPendentes()
        {
            bool avisarPagamento = premioAcabouDeSerPago;
            premioAcabouDeSerPago = false;
            if ((!RegistroDePremioPendente && premiosPendentes.Count == 0) || Time.unscaledTime < proximaTentativaDePremio)
                return avisarPagamento;
            proximaTentativaDePremio = Time.unscaledTime + 3f;
            if (RegistroDePremioPendente)
                RegistrarConclusaoPendente();
            if (premiosPendentes.Count == 0 || !Ledger.Disponivel || Ledger.BankWritePending)
                return avisarPagamento;
            var pendente = premiosPendentes.Peek();
            Job job = List[pendente.Id];

            void PublicarPremio(int valor)
            {
                premiosPendentes.Dequeue();
                UltimoContrato = (job.Title, job.Steps.Length, pendente.Segundos, valor);
                CompletionSerial++;
                Message("Contract reward saved", "Recompensa do contrato salva");
                premioAcabouDeSerPago |= valor > 0;
            }

            // A conclusão e o pagamento são gravados juntos; o bit também impede pagar duas vezes.
            if (Completed(pendente.Id))
                PublicarPremio(0);
            else
                Ledger.IniciarMudancaSolo(Account, job.Reward, 1 << pendente.Id, 0, sucesso =>
                {
                    if (sucesso) PublicarPremio(job.Reward);
                });
            return avisarPagamento;
        }

        internal int NearbyProperty(Vector3 position)
        {
            for (int i = 0; i < CostaCity.Estate.Length; i++)
            {
                if (Near(position, CostaCity.Estate[i] + Vector3.back * 3.1f, 2.45f))
                    return i;
            }
            return -1;
        }

        internal bool Buy(int index, System.Action comprado)
        {
            if (index < 0 || index >= Prices.Length || index >= doors.Length || Owned(index))
                return false;
            if (Credits < Prices[index])
            {
                Message("Insufficient cash", "Saldo insuficiente");
                return false;
            }

            if (!Ledger.IniciarMudancaSolo(Account, -Prices[index], 0, 1 << index, sucesso =>
                {
                    if (!sucesso)
                    {
                        Message("Purchase could not be saved.", "Não foi possível salvar a compra.");
                        return;
                    }
                    SetDoorObstacle(doors[index], false);
                    Message($"Vila {index + 1:00} purchased", $"Vila {index + 1:00} comprada");
                    comprado?.Invoke();
                }))
            {
                Message("Save busy. Try again.", "Gravação ocupada. Tente novamente.");
                return false;
            }
            Message("Saving purchase…", "Salvando compra…");
            return true;
        }

        // Mochila e restauração UTC do local na mesma gravação: relançar não repete o assalto.
        internal bool AddLoot(int site, int localAssalto, long restauraEmUtc)
        {
            if (!Bag.AddLoot(site))
                return false;
            if (Ledger.SalvarSaqueDeAssalto(Account, Bag.Amounts, localAssalto, restauraEmUtc))
                return true;
            Bag.Replace(Account.soloBag);
            Message("Backpack could not be saved.", "Não foi possível salvar a mochila.");
            return false;
        }

        internal void ConfiscateLoot()
        {
            Bag.Clear();
            if (!Ledger.SaveSolo(Account, bag: Bag.Amounts))
                Bag.Replace(Account.soloBag);
        }

        internal void SellLoot(int item)
        {
            if (Bag.PriceOfSale(item) <= 0)
                return;
            bool vendido = Ledger.VenderSaqueSolo(Account, item, Bag.Amounts, out int valor);
            Bag.Replace(Account.soloBag);
            if (vendido)
                Message($"Sale saved: +${valor:N0}", $"Venda salva: +${valor:N0}");
            else
                Message("Sale not completed. Check your backpack and available cash.",
                    "Venda não concluída. Confira a mochila e o saldo disponível.");
        }

        // The contract board has fewer than 31 entries. Keep the legacy port tutorial in its own bit.
        private const int PortCompletion = int.MinValue;
        internal bool FinishPort()
        {
            if ((Account.completedJobs & PortCompletion) != 0
                || Ledger.SaveSolo(Account, 3200, completed: PortCompletion))
                return true;
            Message("Save failed. Retrying…", "Falha ao salvar. Tentando novamente…");
            return false;
        }

        private void Message(string en, string pt)
        {
            noticeEn = en;
            noticePt = pt;
            messageUntil = Time.time + 4.8f;
        }

        internal static bool Near(Vector3 position, Vector3 target, float radius)
        {
            Vector2 difference = new(position.x - target.x, position.z - target.z);
            return difference.sqrMagnitude <= radius * radius;
        }
    }
}
