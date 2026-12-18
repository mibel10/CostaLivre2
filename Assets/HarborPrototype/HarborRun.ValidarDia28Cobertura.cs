#if UNITY_STANDALONE_LINUX
using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private void ValidarDia28CoberturaNoPlayer()
        {
            var pista = new GameObject("Dia28 · bancada de cobertura");
            pista.transform.position = new Vector3(2128f, 416f, 2128f);
            try
            {
                Vector3 peito = pista.transform.position + Vector3.up * .75f;
                Vector3 origem = pista.transform.position + Vector3.up * .90f;
                var parede = Criar("Mureta", new Vector3(0, .5f, .7f), new Vector3(.55f, 1f, .2f));
                var origemContaminada = Criar("Obstáculo junto à origem", new Vector3(0, .9f, 0),
                    new Vector3(.18f, .18f, .18f));
                origemContaminada.enabled = false;
                var varreduras = new RaycastHit[12];
                var sobreposicoes = new Collider[12];
                Physics.SyncTransforms();
                Verificar21(CostaEspiada.Sondar(peito, Vector3.forward, out Vector3 normal),
                    "Dia28: mureta não encontrada");
                foreach (int lado in new[] { -1, 1, 2 })
                    Verificar21(CostaEspiada.Tentar(origem, normal, lado, varreduras, sobreposicoes, null,
                        out Vector3 abertura) && abertura.sqrMagnitude > .21f, "Dia28: abertura livre recusada");

                parede.size = new Vector3(1.6f, 1f, .2f);
                Physics.SyncTransforms();
                Verificar21(!CostaEspiada.Tentar(origem, normal, -1, varreduras, sobreposicoes, null,
                    out Vector3 bloqueada) && bloqueada == Vector3.zero, "Dia28: espiada através da mureta");
                Verificar21(CostaEspiada.Tentar(origem, normal, 2, varreduras, sobreposicoes, null,
                    out _), "Dia28: abertura por cima da mureta ignorada");

                origemContaminada.enabled = true;
                Physics.SyncTransforms();
                Vector3 deslocamento = Vector3.up * .55f;
                Verificar21(!CostaEspiada.CaminhoLivre(origem, deslocamento, varreduras, sobreposicoes, null),
                    "Dia28: abertura aprovada a partir de origem sobreposta");
                Verificar21(CostaEspiada.CaminhoLivre(origem, deslocamento, varreduras, sobreposicoes,
                    origemContaminada), "Dia28: próprio colisor bloqueou a espiada");
                Verificar21(!CostaEspiada.CaminhoLivre(origem, deslocamento, varreduras, new Collider[1],
                    origemContaminada), "Dia28: consulta saturada deve bloquear");
                int camadaOriginal = origemContaminada.gameObject.layer;
                origemContaminada.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                Physics.SyncTransforms();
                Verificar21(CostaEspiada.CaminhoLivre(origem, deslocamento, varreduras, sobreposicoes, null),
                    "Dia28: colisor na camada dos jogadores bloqueou a validação do host");
                origemContaminada.gameObject.layer = camadaOriginal;
                origemContaminada.isTrigger = true;
                Physics.SyncTransforms();
                Verificar21(CostaEspiada.CaminhoLivre(origem, deslocamento, varreduras, sobreposicoes, null),
                    "Dia28: gatilho invisível bloqueou a espiada");

                origemContaminada.isTrigger = false;
                origemContaminada.transform.position = origem + deslocamento * .5f;
                Physics.SyncTransforms();
                Verificar21(!CostaEspiada.CaminhoLivre(origem, deslocamento, varreduras, sobreposicoes, null),
                    "Dia28: obstáculo no meio da passagem ignorado");
                Debug.Log("COSTA_DIA28_COBERTURA_RUNTIME_OK: aberturas, obstáculos, gatilhos e colisor próprio.");
            }
            finally
            {
                pista.SetActive(false);
                Destroy(pista);
                Physics.SyncTransforms();
            }

            BoxCollider Criar(string nome, Vector3 posicao, Vector3 tamanho)
            {
                var caixa = new GameObject(nome);
                caixa.transform.SetParent(pista.transform, false);
                caixa.transform.localPosition = posicao;
                var forma = caixa.AddComponent<BoxCollider>();
                forma.size = tamanho;
                return forma;
            }
        }
    }
}
#endif
