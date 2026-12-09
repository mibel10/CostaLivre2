using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Vector3 normalCobertura;
        private Vector3 normalSuaveDaCobertura;
        private Vector3 espiada;
        private Vector3 espiadaDaCamera;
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

            if (normalCobertura != Vector3.zero && Vector3.Dot(movimento, normalCobertura) > .34f)
            {
                LimparCobertura();
                proximaCobertura = Time.time + .14f;
                return movimento;
            }

            if (Time.time >= proximaCobertura)
            {
                proximaCobertura = Time.time + (Application.isMobilePlatform ? .11f : .065f);
                Vector3 peito = player.transform.position + Vector3.up * .75f;
                bool estavaPreso = normalCobertura != Vector3.zero;
                Vector3 antiga = normalCobertura;
                Vector3 procurar = estavaPreso ? -antiga : paraFrente;
                // Try around a corner ahead of the capsule only while sliding along the cover.
                if (!SondarCobertura(peito, procurar, out Vector3 nova) && estavaPreso &&
                    movimento.sqrMagnitude > .04f)
                {
                    Vector3 lateral = Vector3.ProjectOnPlane(movimento, antiga);
                    if (lateral.sqrMagnitude > .04f)
                    {
                        lateral.Normalize();
                        if (TemEspacoDaCobertura(peito, lateral * .30f))
                            SondarCobertura(peito + lateral * .30f,
                                Vector3.Slerp(procurar, lateral, .54f), out nova);
                    }
                }
                normalCobertura = nova;
                // An unrelated face must never reverse input across the obstruction.
                if (!estavaPreso || nova == Vector3.zero || Vector3.Dot(antiga, nova) < .20f)
                    normalSuaveDaCobertura = nova;
            }

            if (normalCobertura == Vector3.zero)
                return movimento;

            normalSuaveDaCobertura = Vector3.Slerp(normalSuaveDaCobertura, normalCobertura,
                1f - Mathf.Exp(-15f * Time.deltaTime)).normalized;
            if (aiming && Vector3.Dot(paraFrente, -normalCobertura) > .1f)
            {
                Vector3 baseMira = player.transform.position + Vector3.up * .90f;
                Vector3 lateral = Vector3.Cross(Vector3.up, normalCobertura) * (.53f * Mathf.Sign(shoulderSide));
                if (PodeEspiar(baseMira, lateral))
                    espiada = lateral;
                else if (PodeEspiar(baseMira, Vector3.up * .55f))
                    espiada = Vector3.up * .55f;
                else if (PodeEspiar(baseMira, -lateral))
                    espiada = -lateral;
            }
            Vector3 deslize = Vector3.ProjectOnPlane(movimento, normalSuaveDaCobertura);
            // Use the current collision normal as the final constraint even during a transition.
            float contraParede = Vector3.Dot(deslize, normalCobertura);
            if (contraParede < 0f)
                deslize -= normalCobertura * contraParede;
            return deslize;
        }

        private bool SondarCobertura(Vector3 inicio, Vector3 direcao, out Vector3 normal)
        {
            normal = Vector3.zero;
            if (!Physics.Raycast(inicio, direcao, out RaycastHit hit, 1.02f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                hit.collider == player || hit.collider is CharacterController ||
                Mathf.Abs(hit.normal.y) >= .2f)
                return false;
            normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            return normal != Vector3.zero;
        }

        private bool TemEspacoDaCobertura(Vector3 origem, Vector3 deslocamento)
        {
            float alcance = deslocamento.magnitude;
            if (alcance < .001f)
                return true;
            int total = Physics.SphereCastNonAlloc(origem, .10f, deslocamento / alcance, cameraHits, alcance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (total == cameraHits.Length)
                return false; // fail closed when the query buffer ran out
            for (int i = 0; i < total; i++)
                if (cameraHits[i].collider != player)
                    return false;
            return true;
        }

        private bool PodeEspiar(Vector3 start, Vector3 deslocamento)
        {
            return TemEspacoDaCobertura(start, deslocamento) &&
                !Physics.Raycast(start + deslocamento, -normalCobertura, 1.18f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private Vector3 EspiadaDaCamera(Vector3 origem)
        {
            Vector3 passo = Vector3.MoveTowards(espiadaDaCamera, espiada, 4.4f * Time.deltaTime);
            espiadaDaCamera = TemEspacoDaCobertura(origem, passo) ? passo : Vector3.zero;
            return espiadaDaCamera;
        }

        private void LimparCobertura()
        {
            normalCobertura = normalSuaveDaCobertura = espiada = espiadaDaCamera = Vector3.zero;
            proximaCobertura = 0f;
        }
    }
}
