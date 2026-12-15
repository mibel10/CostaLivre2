#if CL2_QA_GEOMETRIA || UNITY_EDITOR
using System;
using UnityEngine;

namespace CostaLivre
{
#if CL2_QA_GEOMETRIA
    internal static class CostaProvaDeVarredura
    {
        private static void Main() =>
            Console.WriteLine($"Varredura em plano: {Executar()} casos com obstáculos pontuais. Sem PhysX.");
#else
    public sealed class CostaProvaDeVarredura : MonoBehaviour
    {
        [ContextMenu("Executar varredura de teste")]
        private void Rodar()
        {
            if (!Application.isPlaying)
                throw new InvalidOperationException("Executar somente no Play Mode, em cena vazia.");
            Debug.Log($"Varredura no Play Mode: {Executar()} casos.");
        }
#endif
        private static int Executar()
        {
            var raiz = new GameObject("QA · volume do chassi");
            var filho = new GameObject("QA · parte do mesmo veículo");
            filho.transform.SetParent(raiz.transform, false);
            var proprio = filho.AddComponent<BoxCollider>();
            proprio.size = Vector3.one * .04f;
            var objeto = new GameObject("QA · obstáculo");
            var poste = objeto.AddComponent<BoxCollider>();
            poste.size = Vector3.one * .04f;
            int casos = 0;
            try
            {
                var origem = new Vector3(0, 20, 0);
                var centro = new Vector3(0, .8f, 0);
                var metade = new Vector3(1f, .6f, 2.1f);
                var caixa = new Collider[8];
                var impacto = new RaycastHit[8];
                filho.transform.position = origem + centro;
                void Conferir(bool livre, Vector3 obstaculo, Vector3 deslocamento, float de, float giro, string rotulo)
                {
                    objeto.transform.position = origem + obstaculo;
                    Physics.SyncTransforms();
                    bool resultado = CostaVarredura.Livre(origem, origem + deslocamento,
                        Quaternion.Euler(0, de, 0), Quaternion.Euler(0, de + giro, 0),
                        centro, metade, raiz.transform, caixa, impacto);
                    if (resultado != livre)
                        throw new Exception($"Varredura {casos}: {rotulo}, início {de}, giro {giro}, livre={resultado}");
                    casos++;
                }

                Vector3 reta = Vector3.forward * 32f;
                Conferir(false, centro, reta, 0, 0, "sobreposição inicial");
                Conferir(false, centro + reta * .5f, reta, 0, 0, "poste no meio");
                Conferir(false, centro - reta * .5f, -reta, 0, 0, "ré");
                Conferir(true, reta * .5f, reta, 0, 0, "abaixo do chassi");
                Conferir(true, centro + reta * .5f + Vector3.right * 1.4f, reta, 0, 0, "passagem lateral");
                poste.isTrigger = true;
                Conferir(true, centro + reta * .5f, reta, 0, 0, "gatilho e filho não bloqueiam");
                poste.isTrigger = false;
                Conferir(false, centro + new Vector3(1.42f, 0, 1.42f), Vector3.zero, 0, 90, "canto só na curva");
                Conferir(true, centro + Vector3.forward * 3f, Vector3.zero, 0, 90, "giro livre");
                foreach (float metros in new[] { 0f, .25f, 4f, 32f })
                foreach (float inicial in new[] { 0f, 172f, -103f })
                foreach (float giro in new[] { -150f, -49f, -5f, 5f, 49f, 150f })
                foreach (float instante in new[] { 0f, .17f, .5f, .79f, 1f })
                foreach (int lado in new[] { -1, 1 })
                {
                    Vector3 percurso = new Vector3(.6f, 0, .8f) * metros;
                    // O ponto está dentro do volume real em um instante conhecido.
                    // Nada depende da quantidade de subpassos escolhida pelo código de produção.
                    Quaternion q = Quaternion.Euler(0, inicial + giro * instante, 0);
                    Vector3 canto = new Vector3(lado * .94f, 0, 2.02f);
                    Conferir(false, centro + percurso * instante + q * canto, percurso, inicial, giro, "giro e deslocamento");
                }
                // A lista está cheia só com um filho. Não se pode concluir que
                // outros contatos, eventualmente truncados, também sejam próprios.
                caixa = new Collider[1];
                Conferir(false, centro + Vector3.right * 20f, Vector3.zero, 0, 0, "saturação de sobreposição");
                caixa = new Collider[8];
                impacto = new RaycastHit[1];
                filho.transform.position = origem + centro + reta * .5f;
                Conferir(false, centro + Vector3.right * 20f, reta, 0, 0, "saturação de varredura");
                return casos;
            }
            finally
            {
#if CL2_QA_GEOMETRIA
                Physics.Pontos.Clear();
#else
                raiz.SetActive(false);
                objeto.SetActive(false);
                UnityEngine.Object.Destroy(raiz);
                UnityEngine.Object.Destroy(objeto);
#endif
            }
        }
    }
}
#endif
