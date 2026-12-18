#if UNITY_STANDALONE_LINUX
using System.Collections;
using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Só é chamado pelo smoke em batch, com perfil de teste descartável.
        private IEnumerator ValidarDia25NoPlayer()
        {
            CostaVehicle carro = null;
            foreach (CostaVehicle candidato in soloFleet)
                if (candidato != null && !candidato.IsBike && !candidato.Wrecked)
                {
                    carro = candidato;
                    break;
                }
            Verificar21(carro != null, "Dia25: nenhum carro disponível");

            var piso = new GameObject("Dia25 · bancada de suspensão");
            var caixa = piso.AddComponent<BoxCollider>();
            caixa.size = new Vector3(10f, .5f, 8f);
            var baseTeste = new Vector3(2048f, 400f, 2048f);
            piso.transform.position = baseTeste - Vector3.up * .25f;
            carro.Root.GetPositionAndRotation(out Vector3 inicio, out Quaternion rotacao);
            try
            {
                Physics.SyncTransforms();
                carro.ApplyNetwork(baseTeste, 0f, 0f, snap: true);
                Verificar21(carro.TestarApoiosDia25(caixa, 4),
                    "Dia25: o piso plano não sustenta as quatro rodas");

                // A borda da plataforma fica entre os eixos: somente duas rodas.
                yield return new WaitForSecondsRealtime(.38f);
                carro.ApplyNetwork(baseTeste + Vector3.forward * 4f, 0f, 0f, snap: true);
                Verificar21(carro.TestarApoiosDia25(caixa, 2),
                    "Dia25: contato parcial na borda não distingue os eixos");

                // Ainda dentro do alcance do raio de alguns chassis, mas fora
                // do curso da suspensão: não é piso para pneu, poeira ou mola.
                yield return new WaitForSecondsRealtime(.38f);
                carro.ApplyNetwork(baseTeste + Vector3.up * .23f, 0f, 0f, snap: true);
                Verificar21(carro.TestarApoiosDia25(caixa, 0),
                    "Dia25: piso abaixo do curso foi registrado como apoio");

                yield return new WaitForSecondsRealtime(.38f);
                carro.ApplyNetwork(baseTeste, 0f, 0f, snap: true);
                Verificar21(carro.TestarApoiosDia25(caixa, 4),
                    "Dia25: as rodas não retomaram o apoio ao voltar ao piso");
                // A rampa existente está propositalmente fora da máscara
                // padrão dos veículos; só a sondagem da suspensão deve vê-la.
                Vector3 rampa = CostaRampas.PrimeiraRampa + Vector3.forward * 4f;
                Verificar21(CostaRampas.Altura(rampa, out float altura), "Dia25: rampa de teste não cadastrada");
                rampa.y = altura;
                carro.ApplyNetwork(rampa, 0f, 0f, snap: true);
                Verificar21(carro.TestarApoioDaRampaDia25(), "Dia25: rodas dianteiras não assentaram na rampa");
                Debug.Log("COSTA_DIA25_RUNTIME_OK: piso inteiro, borda, sem apoio, retorno e rampa.");
            }
            finally
            {
                carro.ApplyNetwork(inicio, rotacao.eulerAngles.y, 0f, snap: true);
                Destroy(piso);
            }
        }
    }

    internal sealed partial class CostaVehicle
    {
        internal bool TestarApoioDaRampaDia25()
        {
            int dianteiras = 0;
            for (int i = 0; i < wheels.Length; i++)
                if (wheelRest[i].z > 0f && CostaRampas.EhRampa(contatoDeRoda[i])) dianteiras++;
            return dianteiras == 2;
        }

        internal bool TestarApoiosDia25(Collider piso, int esperado)
        {
            if (esperado == 0 ? apoioDePneu != null : apoioDePneu != piso) return false;
            int vistos = 0;
            foreach (Collider c in contatoDeRoda)
            {
                if (c == piso) vistos++;
                else if (c != null) return false;
            }
            return vistos == esperado;
        }
    }
}
#endif
