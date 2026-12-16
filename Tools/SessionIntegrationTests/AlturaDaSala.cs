using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarQuedaEmPisoElevado()
        {
            using var l = new Laboratorio(2);
            var host = l.Host;
            var carro = host.hostCars[0];
            var modelo = host.sceneVehicles[0];
            // Os limites simulam apenas o curso vertical livre do BoxCast.
            modelo.CorredorVertical = (2f, 3f);
            carro.pos.y = 2.8f;
            carro.voo.Velocidade = 9f;
            host.AtualizarAcrobaciasDoCarro(0, carro, .05f, l.Agora);
            Verificar(carro.pos.y == 3f && carro.voo.Velocidade == 0f && carro.arfagem == 0f &&
                carro.frontDamage == 0f, "colisão de teto sem impulso residual nem dano de pouso");

            carro.pos.y = 2.1f;
            carro.voo.Velocidade = -9f;
            host.AtualizarAcrobaciasDoCarro(0, carro, .05f, l.Agora);
            float dano = carro.frontDamage;
            Verificar(carro.pos.y == 2f && dano > 0f && carro.voo.Velocidade == 0f && carro.arfagem == 0f,
                "pouso em piso elevado perdeu o impacto de descida");

            foreach (float hz in new[] { 30f, 60f, 120f })
                for (int i = 0; i < 20; i++)
                {
                    host.AtualizarAcrobaciasDoCarro(0, carro, 1f / hz, l.Agora);
                    Verificar(carro.pos.y == 2f && carro.voo.Velocidade == 0f && carro.arfagem == 0f &&
                        carro.frontDamage == dano, "instabilidade ou dano repetido sobre a plataforma a " + hz + " Hz");
                }
            l.Esperar(() => l.salas[1].Cars[0].pos.y == 2f && l.salas[1].Cars[0].frontDamage == dano &&
                l.salas[1].Cars[0].arfagem == 0f, "réplica não recebeu o pouso validado");
        }
    }
}
