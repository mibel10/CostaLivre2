using UnityEngine;

namespace CostaLivre
{
    internal static class CostaEspiada
    {
        private const float Raio = .10f;
        private const int Camadas = Physics.DefaultRaycastLayers;
        private const QueryTriggerInteraction Gatilhos = QueryTriggerInteraction.Ignore;

        internal static bool Sondar(Vector3 origem, Vector3 direcao, out Vector3 normal)
        {
            normal = Vector3.zero;
            if (!Physics.Raycast(origem, direcao, out RaycastHit hit, 1.02f, Camadas, Gatilhos) ||
                hit.collider is CharacterController || Mathf.Abs(hit.normal.y) >= .2f)
                return false;
            normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            return normal != Vector3.zero;
        }

        internal static bool CaminhoLivre(Vector3 origem, Vector3 deslocamento, RaycastHit[] buffer,
            Collider[] sobreposicoes, Collider proprio)
        {
            float alcance = deslocamento.magnitude;
            if (alcance < .001f)
                return true;
            return OrigemLivre(origem, sobreposicoes, proprio) &&
                VarrerOrigemLivre(origem, deslocamento, alcance, buffer, proprio);
        }

        internal static bool OrigemLivre(Vector3 origem, Collider[] sobreposicoes, Collider proprio)
        {
            // SphereCast não garante detectar um volume já sobreposto na origem.
            // Impede espiar de dentro de um obstáculo móvel ou recém-carregado.
            int contatosNaOrigem = Physics.OverlapSphereNonAlloc(origem, Raio, sobreposicoes, Camadas, Gatilhos);
            if (contatosNaOrigem >= sobreposicoes.Length)
                return false;
            for (int i = 0; i < contatosNaOrigem; i++)
                if (sobreposicoes[i] != proprio)
                    return false;

            return true;
        }

        private static bool VarrerOrigemLivre(Vector3 origem, Vector3 deslocamento, float alcance,
            RaycastHit[] buffer, Collider proprio)
        {
            int total = Physics.SphereCastNonAlloc(origem, Raio, deslocamento / alcance, buffer, alcance, Camadas, Gatilhos);
            if (total >= buffer.Length)
                return false;
            for (int i = 0; i < total; i++)
                if (buffer[i].collider != proprio)
                    return false;
            return true;
        }

        internal static bool Tentar(Vector3 origem, Vector3 normal, int lado, RaycastHit[] buffer,
            Collider[] sobreposicoes, Collider proprio, out Vector3 deslocamento)
        {
            if (OrigemLivre(origem, sobreposicoes, proprio))
                return TentarDaOrigemLivre(origem, normal, lado, buffer, proprio, out deslocamento);
            deslocamento = Vector3.zero;
            return false;
        }

        // Reutiliza a mesma consulta de sobreposição ao testar os três lados no mesmo quadro.
        internal static bool TentarDaOrigemLivre(Vector3 origem, Vector3 normal, int lado, RaycastHit[] buffer,
            Collider proprio, out Vector3 deslocamento)
        {
            deslocamento = lado == 2 ? Vector3.up * .55f :
                (lado is -1 or 1) ? Vector3.Cross(Vector3.up, normal) * (.53f * lado) : Vector3.zero;
            if (deslocamento.sqrMagnitude > .01f &&
                VarrerOrigemLivre(origem, deslocamento, deslocamento.magnitude, buffer, proprio) &&
                !Physics.Raycast(origem + deslocamento, -normal, 1.18f, Camadas, Gatilhos))
                return true;
            deslocamento = Vector3.zero;
            return false;
        }
    }
}
