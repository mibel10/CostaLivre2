#if UNITY_STANDALONE_LINUX
using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // Bancada headless com geometria isolada, sem alterar o mapa do jogo.
        private void ValidarDia27NoPlayer()
        {
            var pista = new GameObject("Dia27 · bancada de travessia");
            var inicio = new Vector3(2112f, 400f, 2112f);
            pista.transform.position = inicio;
            CriarCaixa("Piso", new Vector3(0f, -.25f, 0f), new Vector3(12f, .5f, 12f));
            var banco = CriarCaixa("Banco estreito", new Vector3(0f, .14f, .71f), new Vector3(2.8f, .28f, .50f));
            var bloqueio = CriarCaixa("Teto baixo", new Vector3(0f, 1.93f, 1.31f), new Vector3(2.8f, .36f, 1.21f));
            bloqueio.SetActive(false);
            var antes = player.transform.position;
            float degrau = player.stepOffset;
            try
            {
                Physics.SyncTransforms();
                Vector3 pe = inicio + Vector3.up * .015f;
                Verificar21(!CostaParkour.TryLedge(pe, Vector3.forward, false, out _),
                    "Dia27: atalho de banco ativado fora do modo local");
                Verificar21(CostaParkour.TryLedge(pe, Vector3.forward, false, out var borda, bancoEstreito: true),
                    "Dia27: banco estreito livre não detectado");
                Verificar21(CostaParkour.TryVault(borda, player, out var cofre) && cofre.End.z > borda.End.z &&
                    CostaParkour.ApoioAbaixoDoCofre(cofre.End, player),
                    "Dia27: banco detectado, mas a travessia não encontrou piso de retorno");
                bloqueio.SetActive(true);
                Physics.SyncTransforms();
                Verificar21(!CostaParkour.TryLedge(pe, Vector3.forward, false, out _, bancoEstreito: true),
                    "Dia27: travessia permitida através de teto baixo");

                // Valida a cápsula realmente usada pelo jogo, inclusive teto e chão.
                bloqueio.SetActive(false);
                banco.SetActive(false);
                player.enabled = false;
                player.transform.position = pe + Vector3.back;
                player.enabled = true;
                player.stepOffset = 0f;
                Physics.SyncTransforms();
                float alturaInicial = player.transform.position.y;
                AvancarCapsula(player, Vector3.up * .72f, 0f);
                Verificar21(player.transform.position.y > alturaInicial + .65f,
                    "Dia27: cápsula não subiu em área livre");
                var contato = AvancarCapsula(player, Vector3.down * 1.05f, 0f);
                Verificar21((contato & CollisionFlags.Below) != 0 && player.transform.position.y < inicio.y + .15f,
                    "Dia27: cápsula não voltou ao piso");
                Debug.Log("COSTA_DIA27_RUNTIME_OK: banco estreito, teto bloqueado e cápsula apoiada após salto.");
            }
            finally
            {
                player.enabled = false;
                player.transform.position = antes;
                player.enabled = true;
                player.stepOffset = degrau;
                Physics.SyncTransforms();
                Destroy(pista);
            }

            GameObject CriarCaixa(string nome, Vector3 posicao, Vector3 tamanho)
            {
                var caixa = new GameObject(nome);
                caixa.transform.SetParent(pista.transform, false);
                caixa.transform.localPosition = posicao;
                caixa.AddComponent<BoxCollider>().size = tamanho;
                return caixa;
            }
        }
    }
}
#endif
