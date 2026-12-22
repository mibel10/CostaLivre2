using UnityEngine;
using static CostaLivre.CostaText;
using Part = CostaLivre.CostaBuildTuning.Part;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private const int AzulDomingo = 0x176f9d;
        internal static readonly Vector3 PatioDomingoDaMare = new(-73f, 0f, -4.8f);
        private static readonly string[] NomesDomingo = { "Téo da Oficina", "Iara da Maré", "Seu Bento" };
        private static readonly int[] ModelosDomingo = { 7, 19, 24 };
        private static readonly int[] CoresDomingo = { 0xb45239, AzulDomingo, 0xcfad64 };
        private readonly CostaVehicle[] carrosDomingo = new CostaVehicle[3];
        private readonly HarborCharacter[] vizinhosDomingo = new HarborCharacter[3];
        private GameObject grupoDomingo;
        private float relerDomingo;
        private bool painelDomingo, apresentouDomingo;
        private string mensagemDomingo = "";
        private int DiaDomingoDaMare => CostaSantaLuzEventoRegras.Dia(soloDaySeconds,
            HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour), HarborDaylight.CycleSeconds);
        private bool DomingoAberto => CostaDomingoDaMare.Horario(DiaDomingoDaMare, InteriorHour);
        private bool MundoDomingo => worldReady && enteredRun && IsSinglePlayer && session != null &&
            !session.Online && !session.Hosting && !session.Connecting && CampanhaPrincipalPausada &&
            !CenaLocalIsolada && !trocandoSlot && !worldLoading && !blockingWorldLoad && !worldLoadFailed;
        private bool PertoDomingo => MundoDomingo && player != null && !deathScreen.BlocksGameplay && !pursuit &&
            wantedLevel == 0 && !OutroTrabalhoSantaLuzAtivo && !EventoSantaLuzAtivo && !BecoAtivo &&
            !mototaxiDaMare.Ativo && copaDaMare == null && !vehicleMotion.Active &&
            !EstouNaLancha && !Mergulhando && CurrentLift < 0 && CurrentSeat < 0 &&
            (car == null || CanUseDrivingControls && car.Speed <= .5f) &&
            ((car == null ? player.transform.position : car.Root.position) - PatioDomingoDaMare).sqrMagnitude < 9f;

        private static long PreparoDomingo(int i)
        {
            long preparo = CostaBuildTuning.Change(0, Part.Color, CoresDomingo[i]);
            preparo = CostaBuildTuning.Change(preparo, Part.Paint, i == 2 ? 2 : 1);
            preparo = CostaBuildTuning.Change(preparo, Part.Stripe, i == 0 ? 2 : 0);
            return CostaBuildTuning.Change(preparo, Part.Wheels, i == 0 ? 2 : 1);
        }

        private void PlacaDomingoDaMare()
        {
            var turquesa = new Color(.34f, .80f, .85f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                harbor.BatchDecoration(PatioDomingoDaMare + new Vector3(lado * 1.25f, .06f, 0f),
                    new(.07f, .015f, 5.5f), turquesa);
                harbor.BatchDecoration(PatioDomingoDaMare + new Vector3(0f, .06f, lado * 2.72f),
                    new(2.5f, .015f, .07f), turquesa);
            }
            var placa = PatioDomingoDaMare + new Vector3(-2.4f, 1.58f, -2.85f);
            harbor.Box("Placa · garagem de domingo", placa, new(3.05f, .66f, .11f), new(.10f, .17f, .22f), false, bake: false);
            harbor.Sign("DOMINGO NA MARÉ", placa + new Vector3(0f, .105f, .062f), .131f, turquesa, 180f);
            harbor.Sign("10:00 – 18:00", placa + new Vector3(0f, -.11f, .062f), .096f, Color.white, 180f);
        }

        private void AtualizarDomingoDaMare()
        {
            if (Time.unscaledTime < relerDomingo) return;
            relerDomingo = Time.unscaledTime + .35f;
            bool visivel = MundoDomingo && DomingoAberto && player != null && !inMenu &&
                (player.transform.position - PatioDomingoDaMare).sqrMagnitude < 45f * 45f;
            if (!visivel)
            {
                if (grupoDomingo != null && grupoDomingo.activeSelf) grupoDomingo.SetActive(false);
                return;
            }
            if (cars == null || harbor == null) return;
            if (grupoDomingo == null)
            {
                grupoDomingo = new GameObject("Encontro de Domingo · Morro da Maré");
                grupoDomingo.transform.SetParent(transform, false);
            }
            if (!grupoDomingo.activeSelf) grupoDomingo.SetActive(true);
            for (int i = 0; i < 3; i++)
            {
                if (carrosDomingo[i] != null) continue;
                int id = ModelosDomingo[i];
                if ((uint)id >= (uint)cars.Length || cars[id] == null) continue;
                var source = cars[id];
                Vector3 p = PatioDomingoDaMare + new Vector3(3.85f + i * 2.5f, 0f, -4.4f);
                var v = new CostaVehicle(harbor, grupoDomingo.transform, p, 0f, source.OriginalPaint,
                    style: source.VisualStyle, preview: true, entregaOrla: source.TemAcabamentoDaOrla);
                v.ApplyBuild(PreparoDomingo(i));
                carrosDomingo[i] = v;
                vizinhosDomingo[i] = harbor.Person(NomesDomingo[i], grupoDomingo.transform, p + new Vector3(-.68f, 0, 2.62f),
                    i == 0 ? new Color(.75f, .33f, .20f) : i == 1 ? new Color(.28f, .59f, .71f) : new Color(.73f, .61f, .38f));
                break; // Um conjunto por passo, nunca durante o carregamento.
            }
            for (int i = 0; i < 3; i++)
                if (vizinhosDomingo[i] is HarborCharacter pessoa)
                    pessoa.AnimateDistance(HarborCharacter.Motion.Idle, (player.transform.position - pessoa.Root.position).sqrMagnitude);
        }

        private void LimparDomingoDaMare()
        {
            for (int i = 0; i < 3; i++)
            {
                if (carrosDomingo[i] != null) harbor?.LiberarVeiculoDePrevia(carrosDomingo[i]);
                carrosDomingo[i] = null;
                vizinhosDomingo[i]?.Release();
                vizinhosDomingo[i] = null;
            }
            if (grupoDomingo != null) Destroy(grupoDomingo);
            grupoDomingo = null;
        }

        private bool AbrirDomingoDaMare()
        {
            if (!PertoDomingo) return false;
            if (!DomingoAberto)
            {
                ShowWorldNotice(L("The neighborhood meet opens Sunday, 10:00–18:00 (game time).",
                    "O encontro abre domingo, das 10h às 18h (horário do jogo)."));
                return true;
            }
            painelDomingo = true;
            apresentouDomingo = false;
            mensagemDomingo = "";
            rivalEmExibicao = carroEmExibicao = -1;
            OpenOverlay(FieldOverlay.Encontros);
            return true;
        }

        private string PromptDomingoDaMare(string use) => PertoDomingo
            ? textoConducao.Acao(use, DomingoAberto ? L("Sunday car meet", "Encontro de Domingo") :
                L("Car meet schedule", "Horário do encontro")) : null;

        private void DesenharDomingoDaMare()
        {
            int id = CarroInscritoEmPotencial();
            int destaque = (DiaDomingoDaMare / 7) % 3;
            bool podeGuardar = jobs.Ledger.Disponivel;
            bool desbloqueado = jobs.Account.azulDomingoDaMare;
            if (CostaUi.Button(new Rect(14, 62, 210, 42), (rivalEmExibicao < 0 ? "✓ " : "") +
                (id >= 0 ? NomeCarroDoEncontro(id) : L("My vehicle", "Meu carro")), serviceButton, focusId: 0x3D5400))
                rivalEmExibicao = -1;
            for (int i = 0; i < 3; i++)
                if (CostaUi.Button(new Rect(14, 112 + 46 * i, 210, 42),
                    (rivalEmExibicao == i ? "✓ " : "") + (i == destaque ? "★ " : "") + NomesDomingo[i],
                    serviceButton, focusId: 0x3D5401 + i))
                    rivalEmExibicao = i;
            if (rivalEmExibicao >= 0)
            {
                int n = rivalEmExibicao;
                ExibirCarroDoEncontro(ModelosDomingo[n], PreparoDomingo(n));
                string conversa = n switch
                {
                    0 => L("I built this one bolt by bolt. Keep the marks; they tell the story.",
                        "Montei esse aqui parafuso por parafuso. Deixa as marcas, elas contam a história."),
                    1 => L("This blue is the color of the sea you see from up here at dawn.",
                        "Esse azul é a cor do mar que a gente vê daqui de cima de manhã cedo."),
                    _ => L("Same car for twenty years. Never missed a Sunday.",
                        "É o mesmo carro há vinte anos. Nunca faltou um domingo.")
                };
                GUI.Label(new Rect(236, 267, 356, 74), NomeCarroDoEncontro(ModelosDomingo[n]) + " · " + conversa, serviceButton);
            }
            else
            {
                ExibirCarroDoEncontro(id, id >= 0 ? car.Build : 0);
                if (id < 0) GUI.Label(new Rect(236, 103, 356, 100), L(
                    "Bring a car from your garage and stop inside the marked bay. You can meet the neighbors on foot.",
                    "Traga um carro da sua garagem e pare na vaga marcada. Dá pra conhecer os vizinhos a pé."), serviceButton);
            }
            if (workshopImage != null) GUI.DrawTexture(new Rect(233, 62, 368, 200), workshopImage, ScaleMode.ScaleToFit);

            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && id >= 0 && podeGuardar && !apresentouDomingo;
            if (CostaUi.Button(new Rect(14, 259, 210, 48), L("Show my car", "Mostrar meu carro"), serviceButton, focusId: 0x3D5410) &&
                PertoDomingo && DomingoAberto && id == CarroInscritoEmPotencial())
            {
                if (desbloqueado) mensagemDomingo = L("The neighbors liked your car.", "Os vizinhos curtiram teu carro.");
                else if (jobs.Ledger.LiberarAzulDomingoDaMare(jobs.Account))
                {
                    desbloqueado = true;
                    mensagemDomingo = L("Iara unlocked Sunday Sea Blue for you!", "A Iara liberou a pintura Azul Maré de Domingo!");
                }
                else mensagemDomingo = L("Couldn't unlock the paint yet. Try again.", "Ainda não deu pra liberar a pintura. Tenta de novo.");
                apresentouDomingo = desbloqueado;
            }

            GUI.enabled = habilitado && id >= 0 && podeGuardar && desbloqueado &&
                CostaBuildTuning.Option(car.Build, Part.Color) != AzulDomingo;
            if (CostaUi.Button(new Rect(14, 317, 210, 50), L("Apply Sunday Sea Blue", "Aplicar Azul Maré de Domingo"), serviceButton, focusId: 0x3D5411) &&
                PertoDomingo && DomingoAberto && id == CarroInscritoEmPotencial())
            {
                long next = CostaBuildTuning.Change(car.Build, Part.Color, AzulDomingo);
                if (jobs.Ledger.ApplyExtraWorkshop(jobs.Account, id, car.ExtrasMask, 0, nextBuild: next))
                {
                    car.ApplyBuild(next);
                    rivalEmExibicao = -1;
                    mensagemDomingo = L("Paint applied and saved.", "Pintura aplicada e salva.");
                }
                else mensagemDomingo = L("Couldn't save the paint. Try again.", "Não deu pra salvar a pintura. Tenta de novo.");
            }
            GUI.enabled = habilitado;
            GUI.Label(new Rect(234, 345, 367, 79), mensagemDomingo, serviceButton);
            GUI.Label(new Rect(232, 423, 367, 28), L("Sunday · 10:00–18:00", "Domingo · 10h–18h"), serviceButton);
        }
    }
}
