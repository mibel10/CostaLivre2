using System;
using System.Linq;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // A cena injeta um carro parado. O protocolo, os pedidos, a disputa
        // pelo banco e a liberação ao desconectar usam o código da sessão.
        internal sealed class CostaTraffic
        {
            internal sealed class Car
            {
                public Vector3 position = new(-35, 0, 48);
                public float yaw, speed, tempoRetirada;
                public bool retirado;
            }
            internal sealed class CityEvent
            {
                public int site = -1;
                public int kind;
                public float remaining;
                public bool interceptado;
                public Vector3 escolta;
            }
            internal void AcompanharComboio(bool coletar) => throw new NotSupportedException();
            internal CityEvent Incident => null;
            internal Car[] Cars = { new() };
            private readonly CostaVehicle veiculo;
            internal CostaTraffic(CostaVehicle carro) => veiculo = carro;
            public static implicit operator CostaTraffic(global::CostaLivre.CostaTraffic original) =>
                throw new NotSupportedException();
            public static implicit operator global::CostaLivre.CostaTraffic(CostaTraffic cena) =>
                throw new NotSupportedException();
            internal bool Devolver(int i)
            {
                veiculo.RetiradoDoFluxo = Cars[i].retirado = false;
                return true;
            }
            internal void Simulate(float delta, float hora, Vector3? alvo, float tempo) { }
            internal void UpdateSignals(float hora) { }
            internal void AnimarRetiradas(Car[] quadro) { }
            internal void Reset() => veiculo.RetiradoDoFluxo = false;
            internal void Transferir(int i) => veiculo.RetiradoDoFluxo = Cars[i].retirado = true;
            internal void Present(Car[] quadro, CityEvent evento, float hora)
            {
                if (quadro != null) veiculo.RetiradoDoFluxo = quadro[0].retirado;
            }
        }

        private static void TestarDisputaDeCarro()
        {
            using var l = new Laboratorio(3, transito: true);
            const int indice = CostaVehicle.NetworkGarageSize;
            var alvo = l.Host.traffic.Cars[0];
            for (int i = 0; i < 3; i++)
                l.Posicionar(i, alvo.position + new Vector3(-2, 0, i - 1));
            l.salas[1].Request("tomar", indice);
            l.salas[2].Request("tomar", indice);
            l.Esperar(() => alvo.retirado && l.salas.All(s => s.CarRelevant(indice) &&
                s.Cars[indice].driver != 0 && (s.Cars[indice].glassMask & 2) != 0 &&
                s.Players.Any(p => p.vehicle == indice && p.doorTime == 0)), "tomada e vidro replicados");
            int id = l.Host.hostCars[indice].driver;
            foreach (var sala in l.salas)
                Verificar(sala.Cars[indice].driver == id && sala.Players.Single(p => p.vehicle == indice).id == id,
                    "o segundo pedido não pode deslocar o motorista nem ocupar outro banco");
            l.Cair(id == l.Id(1) ? 1 : 2);
            l.Esperar(() => l.Host.hostCars[indice].driver == 0, "liberação da posse");
            Verificar(alvo.retirado, "o trânsito não deve duplicar o carro após a queda");
        }
    }
}
