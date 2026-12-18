#if UNITY_STANDALONE_LINUX
using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Bancada de PhysX; só roda no cenário batch com save descartável.
        private void ValidarDia26NoPlayer()
        {
            CostaVehicle carro = null;
            foreach (CostaVehicle candidato in soloFleet)
                if (candidato != null && !candidato.IsBike && !candidato.Wrecked)
                {
                    carro = candidato;
                    break;
                }
            Verificar21(carro != null, "Dia26: nenhum carro para testar");

            var baseTeste = new Vector3(2080f, 400f, 2080f);
            var pista = new GameObject("Dia26 · bancada de colisão");
            pista.transform.position = baseTeste - Vector3.up * .30f;
            pista.AddComponent<BoxCollider>().size = new Vector3(32f, .6f, 40f);
            var parede = new GameObject("Parede de teste");
            parede.transform.SetParent(pista.transform, false);
            parede.transform.localPosition = new Vector3(0f, 2f, 7f);
            var obstaculo = parede.AddComponent<BoxCollider>();
            obstaculo.size = new Vector3(12f, 4f, .45f);

            carro.Root.GetPositionAndRotation(out Vector3 inicio, out Quaternion rumo);
            Vector2 danoAnterior = carro.Damage;
            try
            {
                Physics.SyncTransforms();
                Bater(false);
                Bater(true);
                carro.SetDamage(Vector2.zero);
                Verificar21(carro.Damage == Vector2.zero, "Dia26: reparo não limpou avarias");
                Debug.Log("COSTA_DIA26_RUNTIME_OK: impacto dianteiro e traseiro, barreira, pressão contínua e reparo.");
            }
            finally
            {
                carro.SetDamage(danoAnterior);
                carro.ApplyNetwork(inicio, rumo.eulerAngles.y, 0f, snap: true);
                Destroy(pista);
            }

            void Bater(bool re)
            {
                carro.SetDamage(Vector2.zero);
                carro.ApplyNetwork(baseTeste, re ? 180f : 0f, re ? -20f : 20f, snap: true);
                var entrada = new Vector2(0f, re ? -1f : 1f);
                bool tocou = false;
                for (int i = 0; i < 36 && !tocou; i++)
                {
                    carro.Drive(entrada, braking: false, elapsed: .02f);
                    tocou = carro.DriveObstacle == obstaculo;
                }
                Verificar21(tocou && carro.Root.position.z < baseTeste.z + 6.775f,
                    "Dia26: o carro não registrou a parede ou atravessou a barreira");
                Vector2 dano = carro.Damage;
                Verificar21(re ? dano.y > 0f && dano.x == 0f : dano.x > 0f && dano.y == 0f,
                    "Dia26: frente e traseira não foram diferenciadas");
                for (int i = 0; i < 45; i++)
                    carro.Drive(entrada, braking: false, elapsed: .02f);
                Verificar21((carro.Damage - dano).sqrMagnitude < .000001f,
                    "Dia26: pressão contra parede parada acumulou dano");
            }
        }
    }
}
#endif
