using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Vector3 normalCobertura;
        private Vector3 espiada;
        private float proximaCobertura;

        private Vector3 LinhaDaCobertura(Vector3 movimento, Vector3 paraFrente, bool aiming)
        {
            espiada = Vector3.zero;
            if (session.Online || !grounded || !crouching || Sliding || rollClock > 0f ||
                Time.unscaledTime < jumpBufferedUntil || Time.unscaledTime < rollBufferedUntil)
            {
                LimparCobertura();
                return movimento;
            }

            if (Time.time >= proximaCobertura)
            {
                proximaCobertura = Time.time + .08f;
                Vector3 procurar = normalCobertura == Vector3.zero ? paraFrente : -normalCobertura;
                Vector3 peito = player.transform.position + Vector3.up * .75f;
                normalCobertura = Physics.Raycast(peito, procurar, 1.02f, out RaycastHit hit,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < .2f
                    ? Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized : Vector3.zero;
            }

            if (normalCobertura == Vector3.zero)
                return movimento;
            if (Vector3.Dot(movimento, normalCobertura) > .34f)
            {
                LimparCobertura();
                return movimento;
            }

            if (aiming && Vector3.Dot(paraFrente, -normalCobertura) > .1f)
            {
                Vector3 baseMira = player.transform.position + Vector3.up * .90f;
                Vector3 lateral = Vector3.Cross(Vector3.up, normalCobertura) * (.53f * Mathf.Sign(shoulderSide));
                if (PodeEspiar(baseMira, lateral))
                    espiada = lateral;
                else if (PodeEspiar(baseMira, Vector3.up * .55f))
                    espiada = Vector3.up * .55f;
            }
            return Vector3.ProjectOnPlane(movimento, normalCobertura);
        }

        private bool PodeEspiar(Vector3 start, Vector3 deslocamento)
        {
            Vector3 end = start + deslocamento;
            return !Physics.Linecast(start, end, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                !Physics.Raycast(end, -normalCobertura, 1.18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void LimparCobertura()
        {
            normalCobertura = espiada = Vector3.zero;
            proximaCobertura = 0f;
        }
    }
}
