using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class CostaTraffic
    {
        private enum Resgate { Inativo, Chegando, Atendimento, Hospital, EntregaHospitalar, Saindo }
        private Resgate resgate;
        private CostaVehicle ambulancia;
        private HarborCharacter socorrista, paciente;
        private Transform maca;
        private Vector3 ondeFerido;
        private int[] trajetoResgate;
        private int passoResgate, tamanhoResgate;
        private bool feridoNaOcorrencia, emTransporte;
        private Renderer sinalDeResgate;
        private Vector3 alvoResgate, saidaDoResgate;
        private int siteAtendido = -1;
        private double prazoResgate, reverResgateEm, tentarHospitalEm;
        private bool servicoSolicitado;

        internal void ReportarAcidente(Vector3 ponto, bool ferido = false)
        {
            if (!localPopulation || resgate != Resgate.Inativo || servicoSolicitado ||
                !CostaCitizenNavigation.Finite(ponto))
                return;
            servicoSolicitado = true;
            feridoNaOcorrencia = ferido;
            ondeFerido = alvoResgate = ponto;
            prazoResgate = simulationTime + 20d;
        }

        private void PrepararAmbulancia(HarborBlockout art, Transform parent)
        {
            ambulancia = new CostaVehicle(art, parent, Vector3.zero, 0, new Color(.89f,.91f,.86f),
                style: CostaVehicle.Style.Kombi, traffic: true);
            ambulancia.Root.name = "Ambulância de Santa Luz";
            if (!art.ExporAtelie(ambulancia.Root, "Socorro", "Resgate", Color.white))
                art.Part(ambulancia.Root, PrimitiveType.Cube, "Faixa do resgate",
                    new Vector3(0, 1.17f, -1.94f), new Vector3(1.32f, .15f, .05f), new Color(.82f,.12f,.16f));
            sinalDeResgate = art.Part(ambulancia.Root, PrimitiveType.Cube, "Luz da ambulância",
                new Vector3(0, 2.03f, .38f), new Vector3(.65f, .12f, .28f), Color.white).GetComponent<Renderer>();
            sinalDeResgate.shadowCastingMode = ShadowCastingMode.Off;
            sinalDeResgate.sharedMaterial = art.RunningLightMaterial(sinalDeResgate.sharedMaterial);
            socorrista = art.Person("Socorrista", parent, Vector3.zero, new Color(.82f,.29f,.14f));
            paciente = art.Person("Ocupante em atendimento", parent, Vector3.zero, new Color(.38f,.49f,.61f));
            maca = new GameObject("Maca de resgate").transform;
            maca.SetParent(parent, false);
            if (!art.ExporAtelie(maca, "Socorro", "Maca", Color.white))
            {
                art.Part(maca, PrimitiveType.Cube, "Maca: plataforma", new Vector3(0f, .05f, 0f),
                    new Vector3(.63f,.08f,1.95f), new Color(.83f,.80f,.65f));
                art.Part(maca, PrimitiveType.Cube, "Maca: apoio", new Vector3(0f, -.19f, 0f),
                    new Vector3(.47f,.36f,1.08f), new Color(.29f,.32f,.35f), finish: HarborBlockout.Finish.Metal);
            }
            paciente.Root.SetParent(maca, false);
            paciente.Root.SetLocalPositionAndRotation(new Vector3(0f,.1f,-.83f), Quaternion.Euler(90f,0f,0f));
            trajetoResgate = new int[rede.Total];
        }

        private void EncerrarResgate()
        {
            ambulancia?.Root.gameObject.SetActive(false);
            socorrista?.Root.gameObject.SetActive(false);
            if (maca != null)
            {
                maca.SetParent(ambulancia.Root.parent, true);
                maca.gameObject.SetActive(false);
            }
            tamanhoResgate = passoResgate = 0;
            feridoNaOcorrencia = emTransporte = false;
            resgate = Resgate.Inativo;
            siteAtendido = -1;
            servicoSolicitado = false;
            reverResgateEm = simulationTime + 9d;
        }

        private void DirecionarMaca(Vector3 rumo, float dt, Vector3 destino)
        {
            float d = rumo.magnitude;
            if (d < .06f) return;
            Vector3 direcao = rumo / d;
            float passo = Mathf.Min(d, dt * 1.7f);
            Vector3 prox = maca.position + direcao * passo;
            if (Physics.SphereCast(maca.position, .28f, direcao, out _, passo + .27f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                !Physics.Raycast(prox + Vector3.up, Vector3.down, out RaycastHit chao, 1.8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || chao.normal.y < .65f)
                return;
            maca.SetPositionAndRotation(chao.point + Vector3.up * .48f, Quaternion.LookRotation(direcao));
            if (socorrista.Root.gameObject.activeSelf)
            {
                Vector3 posicao = chao.point - direcao * 1.1f;
                socorrista.Root.SetPositionAndRotation(posicao, Quaternion.LookRotation(direcao));
                socorrista.Animate(HarborCharacter.Motion.Walk);
                socorrista.PlayGesture(HarborCharacter.Gesture.Reach, .5f,
                    Vector3.MoveTowards(maca.position, destino, .12f));
            }
        }

        private bool AtualizarResgate(float dt, float night)
        {
            if (resgate == Resgate.Inativo)
            {
                if (simulationTime < reverResgateEm)
                    return false;
                if (servicoSolicitado && simulationTime > prazoResgate)
                {
                    servicoSolicitado = false;
                    feridoNaOcorrencia = false;
                }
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
                        !ambulancia.PodeRestaurarEm(inicio, Quaternion.LookRotation(direcao), null) ||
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
            if (resgate == Resgate.EntregaHospitalar)
            {
                Vector3 porta = CostaInteriorPlan.Hospital.Entrance;
                Vector3 trecho = porta - maca.position; trecho.y = 0f;
                bool chegou = trecho.sqrMagnitude < 1.4f * 1.4f;
                bool foraDeVista = simulationTime >= prazoResgate &&
                    observers.CanChange(maca.position, maca, 20f, new Vector3(2f, 2f, 2f));
                if (chegou || foraDeVista)
                {
                    maca.gameObject.SetActive(false);
                    socorrista.Root.gameObject.SetActive(false);
                    emTransporte = false;
                    resgate = Resgate.Saindo;
                    saidaDoResgate = corpo.position + Vector3.back * 31f;
                    prazoResgate = simulationTime + 20d;
                }
                else
                {
                    DirecionarMaca(trecho, dt, porta);
                    return false;
                }
            }
            if (resgate == Resgate.Atendimento)
            {
                if (maca.gameObject.activeSelf && simulationTime >= prazoResgate - 4d)
                {
                    Vector3 traseira = corpo.position - corpo.forward * 2.65f;
                    Vector3 deltaMaca = traseira - maca.position; deltaMaca.y = 0f;
                    DirecionarMaca(deltaMaca, dt, traseira);
                    if (deltaMaca.sqrMagnitude < 1.15f * 1.15f && simulationTime >= tentarHospitalEm)
                    {
                        tentarHospitalEm = simulationTime + .85d;
                        tamanhoResgate = TrajetoAoHospital(corpo.position, corpo.eulerAngles.y, trajetoResgate, ambulancia);
                        if (tamanhoResgate >= 2)
                        {
                            maca.SetParent(corpo, true);
                            maca.gameObject.SetActive(false);
                            socorrista.Root.gameObject.SetActive(false);
                            emTransporte = true;
                            passoResgate = 0;
                            resgate = Resgate.Hospital;
                            prazoResgate = simulationTime + 190d;
                            return false;
                        }
                    }
                }
                socorrista.Animate(HarborCharacter.Motion.Idle);
                socorrista.PlayGesture(HarborCharacter.Gesture.Reach, Mathf.PingPong((float)simulationTime, 1f),
                    socorrista.Root.position + socorrista.Root.forward * .65f + Vector3.up * .56f);
                if (simulationTime < prazoResgate)
                    return false;
                if (maca.gameObject.activeSelf && !observers.CanChange(maca.position, maca, 20f, new Vector3(2f, 2f, 2f)))
                {
                    prazoResgate = simulationTime + 2d;
                    return false;
                }
                socorrista.Root.gameObject.SetActive(false);
                maca.gameObject.SetActive(false);
                resgate = Resgate.Saindo;
                prazoResgate = simulationTime + 24d;
            }

            bool hospital = resgate == Resgate.Hospital;
            bool chegando = resgate == Resgate.Chegando;
            Vector3 para = (hospital ? cruzamentos[trajetoResgate[passoResgate]]
                : chegando ? alvoResgate : saidaDoResgate) - corpo.position;
            para.y = 0;
            float restante = para.magnitude;
            if (hospital && restante < .85f)
            {
                if (++passoResgate >= tamanhoResgate)
                {
                    ambulancia.ApplyNetwork(corpo.position, corpo.eulerAngles.y, 0f, true);
                    maca.SetParent(corpo.parent, true);
                    Vector3 lado = corpo.position + Vector3.right * 2.65f;
                    maca.SetPositionAndRotation(lado + Vector3.up * .48f, Quaternion.Euler(0f, 90f, 0f));
                    maca.gameObject.SetActive(emTransporte);
                    socorrista.Root.position = lado;
                    socorrista.Root.gameObject.SetActive(true);
                    resgate = Resgate.EntregaHospitalar;
                    prazoResgate = simulationTime + 15d;
                }
                return false;
            }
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
                if (feridoNaOcorrencia && socorrista.Root.gameObject.activeSelf)
                {
                    Vector3 ladoSeguro = lado + Vector3.ClampMagnitude(ondeFerido - lado, 3.2f);
                    if (Physics.Raycast(ladoSeguro + Vector3.up, Vector3.down, out RaycastHit chao, 1.6f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && chao.normal.y > .72f &&
                        !Physics.CheckSphere(chao.point + Vector3.up * .55f, .4f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        maca.SetPositionAndRotation(chao.point + Vector3.up * .48f, corpo.rotation);
                        maca.gameObject.SetActive(true);
                    }
                }
                resgate = Resgate.Atendimento;
                tentarHospitalEm = simulationTime;
                prazoResgate = simulationTime + 10d;
                return false;
            }
            if (!hospital && !chegando && restante < 1.2f || simulationTime >= prazoResgate)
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
            float velocidade = hospital ? 8.4f : 6.3f;
            float passo = Mathf.Min(restante, dt * velocidade);
            float giro = Mathf.MoveTowardsAngle(corpo.eulerAngles.y, Yaw(heading), dt * 140f);
            if (!ambulancia.TrajetoLivre(corpo.position, corpo.position + heading * passo,
                    corpo.rotation, Quaternion.Euler(0, giro, 0)) ||
                !Physics.Raycast(corpo.position + heading * passo + Vector3.up, Vector3.down, 1.4f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                Blocked(ambulancia, corpo.position, heading, passo + .9f))
            {
                ambulancia.ApplyNetwork(corpo.position, corpo.eulerAngles.y, 0f, true);
                return false;
            }
            return ambulancia.ApplyNetwork(corpo.position + heading * passo,
                giro, velocidade, true);
        }
    }
}
