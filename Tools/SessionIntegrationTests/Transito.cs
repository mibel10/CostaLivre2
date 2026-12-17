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
                public bool retirado, oculto;
                public float frente, tras;
            }
            internal sealed class CityEvent
            {
                public int site = -1;
                public int kind;
                public float remaining;
                public bool interceptado;
                public Vector3 escolta;
            }
            internal void AcompanharComboio(bool coletar)
            {
                // O tráfego real define a posição e o instante da interceptação. A cena de
                // teste fornece a condição espacial e preserva as duas fases da missão.
                if (Incident == null) throw new NotSupportedException();
                if (coletar && !Incident.interceptado) throw new InvalidOperationException("coleta antes da parada");
            }
            internal CityEvent Incident { get; set; }
            internal readonly Car[] Cars;
            private readonly CostaVehicle[] veiculos;
            internal CostaTraffic(params CostaVehicle[] carros)
            {
                veiculos = carros;
                Cars = new Car[carros.Length];
                for (int i = 0; i < Cars.Length; ++i)
                    Cars[i] = new Car { position = new Vector3(-35f - i * 6f, 0, 48f) };
            }
            public static implicit operator CostaTraffic(global::CostaLivre.CostaTraffic original) =>
                throw new NotSupportedException();
            public static implicit operator global::CostaLivre.CostaTraffic(CostaTraffic cena) =>
                throw new NotSupportedException();
            internal bool Devolver(int i)
            {
                veiculos[i].RetiradoDoFluxo = Cars[i].retirado = false;
                return true;
            }
            internal void Simulate(float delta, float hora, Vector3? alvo, float tempo) { }
            internal void UpdateSignals(float hora) { }
            internal void AnimarRetiradas(Car[] quadro) { }
            internal void Reset()
            {
                foreach (var veiculo in veiculos) veiculo.RetiradoDoFluxo = false;
            }
            internal void Transferir(int i) => veiculos[i].RetiradoDoFluxo = Cars[i].retirado = true;
            internal void CancelarTransferencia(int i)
            {
                Cars[i].tempoRetirada = 0;
                Devolver(i);
            }
            internal int testemunhos;
            internal Action<int, Vector3, RaycastHit> ContatoDaFrota;
            internal void FrearAposContato(int i) => Cars[i].speed = 0;
            internal void Testemunhar(int i) => testemunhos++;
            internal void Present(Car[] quadro, CityEvent evento, float hora)
            {
                if (quadro == null) return;
                for (int i = 0; i < Math.Min(quadro.Length, veiculos.Length); ++i)
                    veiculos[i].RetiradoDoFluxo = quadro[i].retirado;
            }
        }

        private static void TestarEmbarqueDaEscolta()
        {
            var viagem = new CostaSideJobs();
            var carro = new CostaVehicle { portaBloqueada = 2 };
            Vector3 origem = Vector3.left * 3f, destino = Vector3.forward * 50f;
            bool Passo(Vector3 pos, float velocidade = 0f, float dt = .05f) =>
                viagem.Escoltar(origem, destino, carro, pos, velocidade, dt);
            for (int i = 0; i < 60; i++) Passo(default, 0, 1f);
            Verificar(!viagem.Current.boarded && viagem.Timer < 0 && viagem.Current.passageiro == origem,
                "bloqueio prolongado não toma tempo nem faz o pedestre atravessar a porta");
            carro.portaBloqueada = -1;
            carro.desviar = true;
            Passo(default);
            Verificar(viagem.Current.lado == 1 && viagem.Current.passo.z > .8f && viagem.Current.andando,
                "escolheu a porta livre com desvio");
            carro.desviar = false;
            carro.portaBloqueada = 1;
            for (int i = 0; i < 80 && viagem.Current.transicao <= 0; ++i) Passo(default);
            Verificar(viagem.Current.lado == -1 && viagem.Current.transicao > 0 && viagem.Timer < 0,
                "recalculou a aproximação sem começar o prazo");
            Passo(Vector3.forward, -3f);
            Verificar(!viagem.Current.boarded && viagem.Current.transicao == 0 && viagem.Timer < 0, "ré cancela a entrada");
            for (int i = 0; i < 100 && !viagem.Current.boarded; ++i) Passo(default);
            Verificar(viagem.Timer > 0 && viagem.Current.boarded && viagem.Current.target == destino,
                "cronômetro liberado após sentar");
            Passo(destino);
            Verificar(viagem.Current.transicao > 0, "abriu para sair");
            carro.portaBloqueada = 2;
            Passo(destino);
            Verificar(viagem.Current.transicao == 0 && viagem.Current.boarded, "saída bloqueada não entrega");
            carro.portaBloqueada = 0;
            bool terminou = false;
            for (int i = 0; i < 30 && !terminou; ++i) terminou = Passo(destino);
            Verificar(terminou && !viagem.Active, "desembarque completo sem pagamento avulso");
            for (int i = 0; i < 100 && !viagem.Current.boarded; ++i) Passo(default);
            Verificar(!Passo(default, 0f, viagem.Timer + 1f) && viagem.TempoEsgotado && !viagem.Active,
                "falha explicita ao esgotar o prazo");
        }

        private static void TestarInterrupcaoNoFluxo()
        {
            using var l = new Laboratorio(2, transito: true);
            var local = l.salas[1];
            var host = l.Host;
            const int i = CostaVehicle.NetworkGarageSize;
            var npc = host.traffic.Cars[0];
            void Recusar(Vector3 offset, float velocidade)
            {
                npc.speed = velocidade;
                l.Posicionar(1, npc.position + offset);
                local.Request("tomar", i);
                for (int k = 0; k < 7; ++k) l.Passo();
                Verificar(!npc.retirado && host.hostCars[i].driver == 0, "rejeita tomada inválida");
            }
            Recusar(Vector3.left * 5, 0);
            Recusar(Vector3.right * 2, 0);
            Recusar(Vector3.left * 2, -2.21f);
            Recusar(Vector3.left * 2, 2.2f);
            npc.speed = 0;
            local.Request("tomar", i);
            l.Esperar(() => npc.retirado, "reserva inicial");
            l.Cair(1);
            Verificar(!npc.retirado && host.hostCars[i].driver == 0 && host.hostCars[i].glassMask == 0 &&
                host.traffic.testemunhos == 0, "queda antes da quebra devolve veículo sem crime");
            l.Voltar(1);
            Verificar(local.Local.vehicle < 0, "não retoma carro em circulação");
            l.Posicionar(1, npc.position + Vector3.left * 2);
            local.Request("tomar", i);
            l.Esperar(() => (host.hostCars[i].glassMask & 2) != 0, "quebra autorizada");
            l.Cair(1);
            Verificar(npc.retirado && host.hostCars[i].driver == 0 && host.traffic.testemunhos == 1,
                "queda após a quebra mantém carro, motorista sai uma única vez");
            l.Voltar(1);
            Verificar(local.Local.vehicle < 0, "não retoma reserva interrompida");
        }

        private static void TestarReparoNoFluxo()
        {
            using var l = new Laboratorio(2, transito: true);
            var local = l.salas[1];
            var host = l.Host;
            const int i = CostaVehicle.NetworkGarageSize;
            var npc = host.traffic.Cars[0];
            host.AvariarFrota(i, npc.position + Vector3.forward, 13f, l.Agora, true);
            l.Posicionar(1, npc.position + Vector3.left * 2);
            local.Request("tomar", i);
            l.Esperar(() => l.salas.All(s => s.CarRelevant(i) && s.Cars[i].frontDamage > 0 &&
                s.Cars[i].glassMask == 2 && s.Players.Any(p => p.vehicle == i && p.doorTime == 0)),
                "avaria da frota e vidro replicados após a posse");
            int antes = local.Cash;
            local.PedirReparoFluxo();
            local.PedirReparoFluxo();
            l.Esperar(() => local.Cash == antes - PrecoReparoFluxo && l.salas.All(s =>
                s.Cars[i].glassMask == 0 && s.Cars[i].frontDamage == 0), "reparo completo em todas as réplicas");
            for (int k = 0; k < 12; ++k) l.Passo();
            Verificar(l.Par(1).Account.cash == antes - PrecoReparoFluxo, "não cobra reparo duplicado");
            int revisao = local.Local.revision;
            host.AvariarFrota(i, npc.position - Vector3.forward, 11f, l.Agora, true);
            l.Esperar(() => local.Local.revision > revisao && l.salas.All(s => s.Cars[i].rearDamage > 0),
                "posição reconciliada e avaria traseira replicada");
        }

        private static void TestarRampaPorAmostras()
        {
            // A posição planar de rede avança em pacotes de 100 ms, mas o
            // relógio do host roda também nos quadros sem nova pose do piloto.
            static (float pico, float impacto) Saltar(int hz, int intervalo, bool parar)
            {
                var voo = new CostaRampas.Voo();
                Vector3 pos = new(-22, 0, 184);
                float pico = 0, impacto = 0;
                for (int i = 0; i < hz * 3; i++)
                {
                    if (i % intervalo == 0)
                        pos.z = 184f + Mathf.Min(parar ? 8f : 40f, 20f * i / hz);
                    pos.y = voo.Passo(pos, 1f / hz, out float pouso);
                    pico = Mathf.Max(pico, pos.y);
                    if (pouso > 0)
                    {
                        Verificar(impacto == 0f, "mais de um impacto na aterrissagem");
                        impacto = pouso;
                    }
                }
                Verificar(parar ? pos.y == 2f && voo.Velocidade == 0f : pos.y == 0f,
                    "altura após parada ou pouso");
                return (pico, impacto);
            }
            foreach (int hz in new[] { 30, 60, 120 })
            {
                var solo = Saltar(hz, 1, false);
                var rede = Saltar(hz, hz / 10, false);
                Verificar(solo.pico > 2.7f && rede.pico > 2.7f && Mathf.Abs(solo.pico - rede.pico) < .3f &&
                    Mathf.Abs(rede.impacto - solo.impacto) < .7f, "perdeu impulso entre pacotes a " + hz + " Hz");
                Verificar(Saltar(hz, hz / 10, true).impacto == 0f, "parada gerou impacto");
            }
        }

        private static void TestarAcrobaciasNaSala()
        {
            using var l = new Laboratorio(2);
            var host = l.Host;
            var convidado = l.salas[1];
            var carro = host.hostCars[0];
            carro.yaw = l.Par(1).Pose.yaw;
            l.Posicionar(1, carro.pos + Vector3.left * 2f);
            l.Posicionar(0, carro.pos + Vector3.right * 2f);
            convidado.Request("enter", 0);
            l.Esperar(() => convidado.Local.vehicle == 0 && convidado.Local.doorTime == 0, "piloto no carro");

            // O contato é injetado. A rotação, a recuperação pelo motorista e as
            // réplicas passam pelo relógio e pelo transporte de CostaSession.
            host.MarcarImpactoAcrobatico(0, Vector3.right, 16f);
            l.Esperar(() => Mathf.Abs(convidado.Cars[0].capotamento) >= 179f, "carro virou");
            for (int i = 0; i < 10; i++)
                l.Passo(.05f, (indice, pose) => pose.pedirDesvirar = indice == 1);
            Verificar(carro.capotamento == 0f && carro.sentidoTombo == 0f && carro.tempoCapotado == 0f &&
                convidado.Cars[0].capotamento == 0f, "recuperação pelo piloto e confirmação pelo host");

            // A bancada só tem um veículo. Trocar sua classe sem alterar o piloto.
            foreach (var sala in l.salas) sala.sceneVehicles[0].IsBike = true;
            host.Request("enter", 0);
            l.Esperar(() => host.Local.vehicle == 0 && host.Local.seatIndex == 1 && host.Local.doorTime == 0,
                "garupa na moto");
            for (int i = 0; i < 38; i++)
                l.Passo(.05f, (indice, pose) =>
                {
                    if (indice != 1) return;
                    pose.held = CostaVehicle.EncodeSpeed(Mathf.Min(3.8f, carro.speed + .45f));
                    pose.pedirGrau = true;
                });
            Verificar(carro.grau == 30f && convidado.Cars[0].grau == 30f, "grau replicado");
            int saude = convidado.Local.health, dano = CostaVehicle.DanoDaEjecao(18f);
            host.MarcarImpactoAcrobatico(0, Vector3.back, 18f);
            l.Esperar(() => host.Local.ejetado && convidado.Local.ejetado, "ejeção dos dois ocupantes");
            Verificar(carro.driver == 0 && host.Local.vehicle == -1 && convidado.Local.vehicle == -1 &&
                Mathf.Abs(host.Local.pos.x - convidado.Local.pos.x) > 1f,
                "piloto e garupa precisam de saídas separadas quando ambos os lados estão livres");
            l.Esperar(() => !host.Local.ejetado && !convidado.Local.ejetado, "fim da queda");
            Verificar(host.Local.health == saude - dano && convidado.Local.health == saude - dano &&
                host.Local.pos.y == 0f && convidado.Local.pos.y == 0f && carro.grau == 0f,
                "dano único, pouso e fim da empinada");
        }

        private static void TestarAbandonoNoFluxo()
        {
            using var l = new Laboratorio(3, transito: true);
            const int i = CostaVehicle.NetworkGarageSize;
            var npc = l.Host.traffic.Cars[0];
            for (int k = 0; k < 3; ++k) l.Posicionar(k, npc.position + Vector3.left * 2);
            l.salas[1].Request("tomar", i);
            l.Esperar(() => l.salas[1].Local.vehicle == i && l.salas[1].Local.doorTime == 0, "condutor entrou");
            l.salas[2].Request("enter", i);
            l.Esperar(() => l.salas[2].Local.seatIndex == 1 && l.salas[2].Local.doorTime == 0, "passageiro entrou");
            l.salas[1].ExitVehicle(-1);
            l.Esperar(() => l.salas[1].Local.vehicle < 0 && l.salas[1].Local.doorTime > 0, "início da saída");
            l.Cair(1);
            l.Posicionar(0, new Vector3(-25, 0, 405));
            for (int k = 0; k < 80; k++) l.Passo(.5f);
            Verificar(npc.retirado && l.Host.SeatOccupied(i, 1), "carona impede reciclagem sem condutor");
            l.salas[2].ExitVehicle(1);
            l.Esperar(() => l.salas[2].Local.vehicle < 0 && l.salas[2].Local.doorTime == 0, "carona saiu");
            l.Posicionar(2, new Vector3(-25, 0, 409));
            l.Esperar(() => !npc.retirado, "só retorna após afastamento e prazo de abandono", 100, .5f);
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
