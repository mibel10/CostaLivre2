// O trecho real do HarborRun avança o relógio de cada carro sob responsabilidade
// da partida local. As respostas de renderização e de dano entram como sondas.
using UnityEngine;

namespace CostaLivre;

internal partial class CostaVehicle
{
    private Transform fuelFlame;
    private int danosIntegrais;
    private void SetDamage(Comando dano) { if (dano == Comando.one) danosIntegrais++; }

    internal sealed class CostaEffects
    {
        internal int Explosoes;
        internal void Explosion(Vector3 _) => Explosoes++;
    }

    private partial class Partida
    {
        internal readonly CostaEffects effects = new();
        internal readonly Collider player = new GameObject().AddComponent<Collider>();
        private readonly Transform playerModel = new GameObject().transform;
        private sealed class Sonda
        {
            internal int Dano;
            internal void TakeDamage(int dano) => Dano += dano;
            internal void Clear() {}
            internal void SetVisible(bool b) {}
            internal void Refresh() {}
        }
        private readonly Sonda encounter = new(), robberies = new(), arsenal = new(), vehicleMotion = new();
        internal int Dano => encounter.Dano;
        internal CostaVehicle[] cars, soloFleet;
        internal CostaVehicle car;
        internal Trafego traffic;
        internal (bool Online, bool Hosting) session;
        private bool grounded;
        private float verticalSpeed;
        private void ShowWorldNotice(string _) {}
        private static string L(string en, string pt) => pt;
        private void ResetFootMotion() {}
        private void ApplyVehiclePresentation() {}
    }

    private void TestarCombustao()
    {
        Time.deltaTime = .125f;
        foreach (bool tomado in new[] { false, true })
        foreach (bool aBordo in new[] { false, true })
        foreach (bool perto in new[] { false, true })
        {
            var alvo = new CostaVehicle { RetiradoDoFluxo = tomado };
            var npc = new CostaVehicle();
            var partida = new Partida
            {
                car = aBordo ? alvo : null,
                traffic = new Trafego { VehiclesForAudio = tomado ? new[] { alvo, npc } : new[] { npc } }
            };
            partida.cars = partida.soloFleet = tomado ? new[] { new CostaVehicle() } : new[] { alvo };
            partida.player.enabled = !aBordo;
            partida.player.transform.position = Vector3.forward * (perto ? 1 : 15);
            alvo.AvaliarIncendioPorImpacto(28f);
            npc.AvaliarIncendioPorImpacto(28f);
            string cenario = $"tomado {tomado}, a bordo {aBordo}, perto {perto}";
            partida.session = (true, false);
            for (int i = 0; i < 25; i++) partida.Quadro();
            Exigir(alvo.FuelBurnTimer == 2.5f && partida.Dano == 0, "cliente não avança incêndio: " + cenario);
            partida.session = default;
            for (int i = 0; i < 19; i++) partida.Quadro();
            Exigir(alvo.FuelBurnTimer == .125f && !alvo.Wrecked && partida.Dano == 0, "relógio único: " + cenario);
            partida.Quadro();
            Exigir(alvo.Wrecked && !alvo.FuelBurning && alvo.danosIntegrais == 1 && partida.car == null && partida.player.enabled,
                "encerra incêndio e devolve controle: " + cenario);
            int esperado = aBordo ? 45 : perto ? 30 : 0;
            for (int i = 0; i < 30; i++) partida.Quadro();
            Exigir(partida.Dano == esperado && partida.effects.Explosoes == 1,
                "um evento e dano por proximidade: " + cenario);
            Exigir(!npc.Wrecked && npc.FuelBurnTimer == 2.5f, "ignora condutor automático: " + cenario);
        }

        // Percurso completo: sem condutor, tombando, já sem velocidade.
        Time.deltaTime = .02f;
        var vazio = new CostaVehicle { RetiradoDoFluxo = true, slip = -9f };
        vazio.Root.position = Vector3.up * .03f;
        vazio.vooDaRampa.Velocidade = -9f;
        vazio.SimularAcrobacias(0f, Time.deltaTime);
        var pouso = new Partida { traffic = new Trafego { VehiclesForAudio = new[] { vazio } } };
        pouso.cars = pouso.soloFleet = Array.Empty<CostaVehicle>();
        for (int i = 0; i < 200; i++) pouso.Quadro();
        Exigir(vazio.tombo == 180f && vazio.FuelBurning && !vazio.Wrecked && vazio.FuelBurnTimer < 2.5f,
            "giro completo seguido de incêndio com relógio ativo");
        for (int i = 0; i < 200; i++) pouso.Quadro();
        Exigir(vazio.Wrecked && !vazio.FuelBurning && pouso.effects.Explosoes == 1 && pouso.Dano == 30,
            "carro capotado termina o ciclo sem condutor");

        Time.deltaTime = .125f;
        var trafego = new CostaVehicle { RetiradoDoFluxo = true };
        var teste = new Partida { traffic = new Trafego { VehiclesForAudio = new[] { trafego } } };
        teste.cars = teste.soloFleet = Array.Empty<CostaVehicle>();
        trafego.AvaliarIncendioPorImpacto(28f);
        teste.session = (false, true);
        teste.Quadro();
        Exigir(trafego.FuelBurnTimer == 2.5f, "não assume veículos de tráfego do host");
        teste.session = default;
        teste.cars = new[] { trafego };
        teste.Quadro();
        Exigir(trafego.FuelBurnTimer == 2.375f, "a frota compartilhada já contém os carros do trânsito");
        teste.traffic = null;
        teste.Quadro();
        Exigir(trafego.FuelBurnTimer == 2.25f, "frota principal avança sem gerenciador de trânsito");
    }
}
