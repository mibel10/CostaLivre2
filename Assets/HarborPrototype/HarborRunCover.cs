using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly Collider[] contatosDaEspiada = new Collider[12];
        private Vector3 normalCobertura;
        private Vector3 normalSuaveDaCobertura;
        private Vector3 espiada;
        private Vector3 espiadaDaCamera;
        private float proximaCobertura;
        private int ladoDeEspiada;
        private CostaDeslizeCobertura preferenciaDaEspiada;
        private Vector2 pesoDaEspiadaDoTronco;

        private Vector3 LinhaDaCobertura(Vector3 movimento, Vector3 paraFrente, bool aiming)
        {
            espiada = Vector3.zero;
            ladoDeEspiada = 0;
            if (!grounded || !crouching || Sliding || rollClock > 0f || knockbackTimer > 0f ||
                Time.unscaledTime < jumpBufferedUntil || Time.unscaledTime < rollBufferedUntil)
            {
                LimparCobertura();
                return movimento;
            }

            if (normalCobertura != Vector3.zero &&
                CostaDeslizeCobertura.Sair(movimento.sqrMagnitude, Vector3.Dot(movimento, normalCobertura)))
            {
                LimparCobertura();
                proximaCobertura = Time.time + .14f;
                return movimento;
            }

            if (Time.time >= proximaCobertura)
            {
                proximaCobertura = Time.time + (aiming ? .052f :
                    Application.isMobilePlatform ? .11f : .065f);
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
                float alinhamento = estavaPreso ? Vector3.Dot(antiga, nova) : 1f;
                if (nova != Vector3.zero && !CostaDeslizeCobertura.ConservarCanto(alinhamento,
                    Vector3.Dot(movimento, nova), movimento.sqrMagnitude))
                {
                    LimparCobertura();
                    proximaCobertura = Time.time + .14f;
                    return movimento;
                }
                normalCobertura = nova;
                if (!estavaPreso || nova == Vector3.zero || alinhamento < .20f)
                {
                    normalSuaveDaCobertura = nova;
                    preferenciaDaEspiada = default;
                    espiadaDaCamera = Vector3.zero;
                }
            }

            if (normalCobertura == Vector3.zero)
                return movimento;

            normalSuaveDaCobertura = Vector3.Slerp(normalSuaveDaCobertura, normalCobertura,
                1f - Mathf.Exp(-15f * Time.deltaTime)).normalized;
            Vector3 deslize = Vector3.ProjectOnPlane(movimento, normalSuaveDaCobertura);
            // Use the current collision normal as the final constraint even during a transition.
            float contraParede = Vector3.Dot(deslize, normalCobertura);
            if (contraParede < 0f)
                deslize -= normalCobertura * contraParede;
            return deslize;
        }

        // Consultar DEPOIS do Move: origem e orientação agora correspondem à
        // pose enviada na rede. Uma esquina cruzada neste quadro não reutiliza
        // o deslocamento do quadro anterior.
        private void AtualizarEspiada(bool mirando)
        {
            espiada = Vector3.zero;
            ladoDeEspiada = 0;
            bool podeEspiar = mirando && grounded && crouching && normalCobertura != Vector3.zero &&
                !ParkourActive && !Sliding && rollClock <= 0f && knockbackTimer <= 0f;
            if (podeEspiar && SondarCobertura(player.transform.position + Vector3.up * .75f,
                playerModel.forward, out Vector3 normal) && Vector3.Dot(normal, normalCobertura) > .84f &&
                Vector3.Dot(playerModel.forward, -normal) > .10f)
            {
                Vector3 origem = player.transform.position + Vector3.up * .90f;
                bool origemLivre = CostaEspiada.OrigemLivre(origem, contatosDaEspiada, player);
                for (int i = 0; origemLivre && i < 3; i++)
                {
                    int lado = preferenciaDaEspiada.Candidato(i, shoulderSide, Time.time);
                    if (!CostaEspiada.TentarDaOrigemLivre(origem, normal, lado, cameraHits, player, out espiada))
                        continue;
                    preferenciaDaEspiada.Confirmar(lado, shoulderSide, Time.time);
                    ladoDeEspiada = lado;
                    break;
                }
            }
            if (ladoDeEspiada == 0) preferenciaDaEspiada = default;
            if (!podeEspiar) espiadaDaCamera = Vector3.zero;
            if (ladoDeEspiada == 0 && pesoDaEspiadaDoTronco == Vector2.zero) return;
            Vector2 alvo = new(Vector3.Dot(espiada, playerModel.right), espiada.y);
            pesoDaEspiadaDoTronco = Vector2.MoveTowards(pesoDaEspiadaDoTronco, alvo, 4.4f * Time.deltaTime);
            if (grounded && crouching && !Sliding && rollClock <= 0f &&
                knockbackTimer <= 0f && pesoDaEspiadaDoTronco.sqrMagnitude > .0001f)
                playerBody.InclinarNaCobertura(pesoDaEspiadaDoTronco);
        }

        private bool SondarCobertura(Vector3 inicio, Vector3 direcao, out Vector3 normal) =>
            CostaEspiada.Sondar(inicio, direcao, out normal);

        private bool TemEspacoDaCobertura(Vector3 origem, Vector3 deslocamento) =>
            CostaEspiada.CaminhoLivre(origem, deslocamento, cameraHits, contatosDaEspiada, player);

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
            preferenciaDaEspiada = default;
            pesoDaEspiadaDoTronco = Vector2.zero;
            ladoDeEspiada = 0;
        }
    }

    internal sealed partial class HarborCharacter
    {
        private uint amostraDaEspiada;

        // Inclinar só o tronco: a cápsula, o apoio dos pés e a validação de
        // posição continuam no controlador. Não somar duas vezes à mesma pose.
        internal void InclinarNaCobertura(Vector2 peso)
        {
            if (amostraDaEspiada == AmostraVisual) return;
            amostraDaEspiada = AmostraVisual;
            float inclinar = peso.x * -25f, elevar = peso.y * -19f;
            Chest.rotation = Quaternion.AngleAxis(inclinar, Root.forward) *
                Quaternion.AngleAxis(elevar, Root.right) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-elevar * .75f, Root.right) *
                Quaternion.AngleAxis(-inclinar * .68f, Root.forward) * Head.rotation;
        }
    }
}
