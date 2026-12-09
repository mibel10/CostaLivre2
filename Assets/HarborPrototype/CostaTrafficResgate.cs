using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class CostaTraffic
    {
        private enum Resgate { Inativo, Chegando, Atendimento, Saindo }
        private Resgate resgate;
        private CostaVehicle ambulancia;
        private HarborCharacter socorrista;
        private Renderer sinalDeResgate;
        private Vector3 alvoResgate, saidaDoResgate;
        private int siteAtendido = -1;
        private double prazoResgate, reverResgateEm;
        private bool servicoSolicitado;

        internal void ReportarAcidente(Vector3 ponto)
        {
            if (!localPopulation || resgate != Resgate.Inativo || servicoSolicitado ||
                !CostaCitizenNavigation.Finite(ponto))
                return;
            servicoSolicitado = true;
            alvoResgate = ponto;
            prazoResgate = simulationTime + 20d;
        }

        private void PrepararAmbulancia(HarborBlockout art, Transform parent)
        {
            ambulancia = new CostaVehicle(art, parent, Vector3.zero, 0, new Color(.89f,.91f,.86f),
                style: CostaVehicle.Style.Kombi, traffic: true);
            ambulancia.Root.name = "Ambulância de Santa Luz";
            art.Part(ambulancia.Root, PrimitiveType.Cube, "Faixa do resgate",
                new Vector3(0, 1.17f, -1.94f), new Vector3(1.32f, .15f, .05f), new Color(.82f,.12f,.16f));
            sinalDeResgate = art.Part(ambulancia.Root, PrimitiveType.Cube, "Luz da ambulância",
                new Vector3(0, 2.03f, .38f), new Vector3(.65f, .12f, .28f), Color.white).GetComponent<Renderer>();
            sinalDeResgate.shadowCastingMode = ShadowCastingMode.Off;
            sinalDeResgate.sharedMaterial = art.RunningLightMaterial(sinalDeResgate.sharedMaterial);
            socorrista = art.Person("Socorrista", parent, Vector3.zero, new Color(.82f,.29f,.14f));
        }

        private void EncerrarResgate()
        {
            ambulancia?.Root.gameObject.SetActive(false);
            socorrista?.Root.gameObject.SetActive(false);
            resgate = Resgate.Inativo;
            siteAtendido = -1;
            servicoSolicitado = false;
            reverResgateEm = simulationTime + 9d;
        }

        private bool AtualizarResgate(float dt, float night)
        {
            if (resgate == Resgate.Inativo)
            {
                if (simulationTime < reverResgateEm)
                    return false;
                if (servicoSolicitado && simulationTime > prazoResgate)
                    servicoSolicitado = false;
                if (incident.site < 0) siteAtendido = -1;
                bool chamadaViaria = incident.site >= 0 && incident.kind == 1 && incident.site != siteAtendido;
                if (!chamadaViaria && !servicoSolicitado)
                    return false;
                reverResgateEm = simulationTime + 2d;
                Vector3 chamado = servicoSolicitado ? alvoResgate : EventSites[incident.site];
                // Usa um corredor com via física livre; nunca cria a ambulância dentro da vista.
                for (int sentido = -1; sentido <= 1; sentido += 2)
                {
                    Vector3 direcao = Vector3.forward * sentido;
                    Vector3 fim = chamado - direcao * 5f;
                    Vector3 inicio = chamado - direcao * 43f;
                    if (!observers.CanChange(inicio, null, 27f, new Vector3(3f, 2.5f, 5f)) ||
                        !Physics.Raycast(inicio + Vector3.up, Vector3.down, 1.5f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        !Physics.Raycast(fim + Vector3.up, Vector3.down, 1.5f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                        Blocked(ambulancia, inicio, direcao, 6f))
                        continue;
                    saidaDoResgate = inicio;
                    alvoResgate = fim;
                    prazoResgate = simulationTime + 26d;
                    ambulancia.ApplyNetwork(inicio, Yaw(direcao), 0f, true);
                    ambulancia.Root.gameObject.SetActive(true);
                    resgate = Resgate.Chegando;
                    if (chamadaViaria) siteAtendido = incident.site;
                    servicoSolicitado = false;
                    return true;
                }
                return false;
            }

            Transform corpo = ambulancia.Root;
            float pulso = (int)(simulationTime * 9d) % 2 == 0 ? 1.8f : .18f;
            hazard.Clear();
            hazard.SetColor(BaseColorId, new Color(.9f,.12f,.18f));
            hazard.SetColor(EmissionColorId, new Color(1f,.05f,.07f) * pulso);
            sinalDeResgate.SetPropertyBlock(hazard);
            ambulancia.SetRunningLights(night);
            if (resgate == Resgate.Atendimento)
            {
                socorrista.Animate(HarborCharacter.Motion.Idle);
                socorrista.PlayGesture(HarborCharacter.Gesture.Reach, Mathf.PingPong((float)simulationTime, 1f),
                    socorrista.Root.position + socorrista.Root.forward * .65f + Vector3.up * .56f);
                if (simulationTime < prazoResgate)
                    return false;
                socorrista.Root.gameObject.SetActive(false);
                resgate = Resgate.Saindo;
                prazoResgate = simulationTime + 24d;
            }

            bool chegando = resgate == Resgate.Chegando;
            Vector3 para = (chegando ? alvoResgate : saidaDoResgate) - corpo.position;
            para.y = 0;
            float restante = para.magnitude;
            if (chegando && restante < 1.3f)
            {
                ambulancia.ApplyNetwork(corpo.position, corpo.eulerAngles.y, 0f, true);
                Vector3 lado = corpo.position + corpo.right * 1.95f;
                if (!Physics.CheckCapsule(lado + Vector3.up * .28f, lado + Vector3.up * 1.45f, .24f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    socorrista.Root.SetPositionAndRotation(lado, Quaternion.LookRotation(-corpo.right));
                    socorrista.Root.gameObject.SetActive(true);
                }
                resgate = Resgate.Atendimento;
                prazoResgate = simulationTime + 8d;
                return false;
            }
            if (!chegando && restante < 1.2f || simulationTime >= prazoResgate)
            {
                if (observers.CanChange(corpo.position, corpo, 20f, new Vector3(3f, 2.5f, 5f)))
                {
                    int site = siteAtendido;
                    EncerrarResgate();
                    siteAtendido = site;
                    return true;
                }
                if (simulationTime >= prazoResgate && chegando)
                    resgate = Resgate.Saindo;
            }

            if (restante < .1f)
                return false;
            Vector3 heading = para / restante;
            float passo = Mathf.Min(restante, dt * 6.3f);
            if (!Physics.Raycast(corpo.position + heading * passo + Vector3.up, Vector3.down, 1.4f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Blocked(ambulancia, corpo.position, heading, passo + .9f))
            {
                ambulancia.ApplyNetwork(corpo.position, corpo.eulerAngles.y, 0f, true);
                return false;
            }
            return ambulancia.ApplyNetwork(corpo.position + heading * passo, Yaw(heading), 6.3f, true);
        }
    }
}
