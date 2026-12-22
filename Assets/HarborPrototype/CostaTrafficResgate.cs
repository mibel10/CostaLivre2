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
        private readonly CostaCentralResgate centralResgate = new();
        private CostaCentralResgate.Pedido destinoResgate;
        private CostaRelogioResgate relogioResgate;
        private int turnoBusca, ladoMaca, pontoMaca, ultimoPulso = -1;
        private double reverSaidaEm;

        internal void ReportarAcidente(Vector3 ponto, bool ferido = false)
        {
            if (!localPopulation || !CostaCitizenNavigation.Finite(ponto)) return;
            if (resgate != Resgate.Inativo && destinoResgate.MesmoLocal(ponto.x, ponto.y, ponto.z))
            {
                if (resgate is Resgate.Chegando or Resgate.Atendimento)
                {
                    if (ferido && !feridoNaOcorrencia)
                    {
                        destinoResgate.Ferido = feridoNaOcorrencia = true;
                        destinoResgate.Expira = simulationTime + 105d;
                        destinoResgate.X = ponto.x;
                        destinoResgate.Y = ponto.y;
                        destinoResgate.Z = ponto.z;
                        ondeFerido = ponto;
                        if (resgate == Resgate.Atendimento)
                            prazoResgate = simulationTime + 10d;
                    }
                    return;
                }
                if (simulationTime - destinoResgate.Aberto < 20d) return;
            }
            centralResgate.Solicitar(simulationTime, ponto.x, ponto.y, ponto.z, ferido);
        }

        private void PrepararAmbulancia(HarborBlockout art, Transform parent)
        {
            ambulancia = new CostaVehicle(art, parent, Vector3.zero, 0, new Color(.89f,.91f,.86f),
                style: CostaVehicle.Style.Kombi, traffic: true);
            ambulancia.Root.name = "Ambulância de Santa Luz";
            if (!art.ExporSocorro(ambulancia.Root, "Resgate", Color.white))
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
            if (!art.ExporSocorro(maca, "Maca", Color.white))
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

        private void EncerrarResgate(bool reiniciar = true)
        {
            ambulancia?.Root.gameObject.SetActive(false);
            socorrista?.Root.gameObject.SetActive(false);
            if (maca != null)
            {
                if (maca.gameObject.scene.isLoaded && ambulancia?.Root != null &&
                    ambulancia.Root.parent != null && ambulancia.Root.parent.gameObject.scene.isLoaded)
                    maca.SetParent(ambulancia.Root.parent, true);
                maca.gameObject.SetActive(false);
            }
            tamanhoResgate = passoResgate = 0;
            feridoNaOcorrencia = emTransporte = false;
            resgate = Resgate.Inativo;
            if (reiniciar)
            {
                siteAtendido = -1;
                centralResgate.Limpar();
                turnoBusca = 0;
            }
            ladoMaca = pontoMaca = 0;
            destinoResgate = default;
            relogioResgate = default;
            reverSaidaEm = tentarHospitalEm = prazoResgate = 0d;
            ultimoPulso = -1;
            reverResgateEm = simulationTime + (reiniciar ? 0d : 2d);
        }

        private void DirecionarMaca(Vector3 rumo, float dt, Vector3 destino)
        {
            float d = rumo.magnitude;
            if (d < .06f) return;
            Vector3 direcao = rumo / d;
            float passo = Mathf.Min(d, dt * 1.7f);
            Vector3 prox = maca.position + direcao * passo;
            if (observers.Blocks(maca.position, prox, .42f, 1.15f) ||
                Physics.SphereCast(maca.position, .28f, direcao, out _, passo + .27f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                !Physics.Raycast(prox + Vector3.up, Vector3.down, out RaycastHit chao, 1.8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || chao.normal.y < .65f ||
                Mathf.Abs(chao.point.y + .48f - prox.y) > .32f)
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

        private static bool PisoDeSocorro(Vector3 ponto, out Vector3 piso)
        {
            piso = ponto;
            if (!Physics.Raycast(ponto + Vector3.up * .72f, Vector3.down, out RaycastHit chao, 1.32f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || chao.normal.y < .72f ||
                Mathf.Abs(chao.point.y - ponto.y) > .42f) return false;
            piso = chao.point;
            return true;
        }

        private bool DespacharResgate()
        {
            if (simulationTime < reverResgateEm) return false;
            int indice = centralResgate.Selecionar(simulationTime, out var pedido);
            bool avulso = indice >= 0;
            if (!avulso)
            {
                if (incident.site < 0 || incident.kind != 1 || incident.site == siteAtendido)
                    return false;
                Vector3 local = EventSites[incident.site];
                pedido = new CostaCentralResgate.Pedido { X = local.x, Y = local.y, Z = local.z, Aberto = simulationTime };
            }

            Vector3 chamado = new(pedido.X, pedido.Y, pedido.Z);
            // ImpactPoint pode estar na lataria, acima do asfalto. A frota usa o
            // plano viário, não a altura da colisão, e exige piso nos dois extremos.
            chamado.y = 0f;
            bool leve = constrained || framePressure > .73f;
            int inicioBusca = avulso ? pedido.Tentativas * 2 : turnoBusca++ * 2;
            int limite = leve ? 2 : 4;
            for (int i = 0; i < limite; i++)
            {
                Vector3 direcao = ((inicioBusca + i) & 3) switch
                {
                    0 => Vector3.back, 1 => Vector3.forward, 2 => Vector3.left, _ => Vector3.right
                };
                Vector3 fim = chamado - direcao * 5f;
                Vector3 inicio = chamado - direcao * 43f;
                if (!observers.CanChange(inicio, null, 27f, new Vector3(5f, 2.5f, 5f)) ||
                    !PisoDeSocorro(inicio, out _) ||
                    !ambulancia.PodeRestaurarEm(inicio, Quaternion.LookRotation(direcao), null)) continue;
                // Os envolvidos no acidente podem ocupar a vaga junto ao ponto
                // de impacto. Ainda há atendimento se for possível parar antes.
                if (Blocked(ambulancia, inicio, direcao, 38f))
                {
                    if (Blocked(ambulancia, inicio, direcao, 34f)) continue;
                    fim -= direcao * 4f;
                }
                if (!PisoDeSocorro(fim, out _) || !PisoDeSocorro((inicio + fim) * .5f, out _)) continue;
                saidaDoResgate = inicio;
                alvoResgate = fim;
                destinoResgate = pedido;
                ondeFerido = chamado;
                feridoNaOcorrencia = pedido.Ferido;
                prazoResgate = simulationTime + 26d;
                ambulancia.ApplyNetwork(inicio, Yaw(direcao), 0f, true);
                ambulancia.Root.gameObject.SetActive(true);
                resgate = Resgate.Chegando;
                if (incident.site >= 0 && incident.kind == 1)
                {
                    Vector3 local = EventSites[incident.site];
                    if (pedido.MesmoLocal(local.x, local.y, local.z)) siteAtendido = incident.site;
                }
                centralResgate.Resultado(indice, true, simulationTime);
                return true;
            }
            // Outra chamada pode aproveitar o recurso quando esta rua está fechada.
            centralResgate.Resultado(indice, false, simulationTime);
            reverResgateEm = simulationTime + (leve ? 1.5d : .9d);
            return false;
        }

        private bool PontoLivreDeSocorro(Vector3 origem, out Vector3 ponto)
        {
            return PisoDeSocorro(origem, out ponto) &&
                !Physics.CheckCapsule(ponto + Vector3.up * .38f, ponto + Vector3.up * 1.45f, .35f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                !observers.Blocks(ponto, ponto, .5f, 1.7f);
        }

        private bool CorredorDaMaca(Vector3 de, Vector3 ate)
        {
            Vector3 rumo = ate - de;
            rumo.y = 0f;
            return !observers.Blocks(de, ate, .45f, 1.5f) &&
                !Physics.SphereCast(de + Vector3.up * .48f, .31f, rumo.normalized,
                    out _, rumo.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void AtenderNaCalcada(Transform corpo)
        {
            // Quando o ponto de impacto está na frente, ir reto até a traseira
            // atravessaria a própria Kombi. Escolha um corredor lateral utilizável.
            for (int lado = 1; lado >= -1; lado -= 2)
            {
                Vector3 faixa = corpo.position + corpo.right * (lado * 2.05f);
                if (!PontoLivreDeSocorro(faixa, out var apoio)) continue;
                float avanco = Mathf.Clamp(Vector3.Dot(ondeFerido - apoio, corpo.forward) - 2.5f, 0f, 5.2f);
                Vector3 carga = default;
                if (feridoNaOcorrencia)
                {
                    Vector3 tras = corpo.forward * DistanciaDaPorta;
                    if (!PontoLivreDeSocorro(apoio + corpo.forward * avanco, out carga) ||
                        !PontoLivreDeSocorro(apoio - tras, out Vector3 canto) ||
                        !PontoLivreDeSocorro(corpo.position - tras, out Vector3 porta) ||
                        !CorredorDaMaca(carga, canto) || !CorredorDaMaca(canto, porta))
                        continue;
                }
                ladoMaca = lado;
                socorrista.Root.SetPositionAndRotation(apoio, Quaternion.LookRotation(corpo.forward));
                socorrista.Root.gameObject.SetActive(true);
                if (feridoNaOcorrencia)
                {
                    maca.SetPositionAndRotation(carga + Vector3.up * .48f, corpo.rotation);
                    maca.gameObject.SetActive(true);
                }
                return;
            }
        }

        private float DistanciaDaPorta => ambulancia.BodyLength * .5f + .95f;

        private int RotaDeSocorro(Transform corpo)
        {
            Vector3 posicao = corpo.position;
            // A avenida intermunicipal tem arestas de até 100 m. Procurar
            // apenas nós num raio de 32 m deixa trechos inteiros sem saída ou
            // faz a viatura seguir para norte até o próximo retorno. Entramos
            // pela faixa sul existente, não por uma diagonal entre bairros.
            if (posicao.z >= CostaCity.HighwayStart && posicao.z <= CostaCity.HighwayEnd &&
                Mathf.Abs(posicao.x - CostaCity.HighwayX) <= 6f)
            {
                int sul = -1;
                float ateNo = float.PositiveInfinity;
                for (int i = 0; i < cruzamentos.Length; i++)
                {
                    Vector3 no = cruzamentos[i];
                    float trecho = posicao.z - no.z;
                    if (no.z < CostaCity.HighwayStart || trecho < 0f || trecho >= ateNo ||
                        Mathf.Abs(no.x - (CostaCity.HighwayX - 2.25f)) > .05f) continue;
                    ateNo = trecho;
                    sul = i;
                }
                if (sul >= 0)
                {
                    Vector3 rumo = cruzamentos[sul] - posicao;
                    if (rumo.sqrMagnitude <= .6f * .6f ||
                        !Blocked(ambulancia, posicao, rumo.normalized, Mathf.Min(rumo.magnitude, 6f)))
                    {
                        int n = rede.Buscar(sul, noHospital, trajetoResgate);
                        if (n >= 2) return n;
                    }
                }
            }
            int quantidade = TrajetoAoHospital(posicao, corpo.eulerAngles.y, trajetoResgate, ambulancia);
            return quantidade >= 2 ? quantidade :
                TrajetoAoHospital(posicao, corpo.eulerAngles.y + 180f, trajetoResgate, ambulancia);
        }

        private void RetomarTrajeto(Transform corpo)
        {
            // Perto do cruzamento há como regressar a ele e excluir a via
            // bloqueada. Mais longe procure outro acesso realmente desimpedido.
            if (passoResgate > 0 &&
                (corpo.position - cruzamentos[trajetoResgate[passoResgate - 1]]).sqrMagnitude < 36f)
            {
                int n = CostaCentralResgate.Desviar(rede, trajetoResgate, tamanhoResgate,
                    passoResgate, noHospital, consulta);
                if (n >= 2)
                {
                    tamanhoResgate = n;
                    passoResgate = 0;
                    return;
                }
            }
            int destino = trajetoResgate[passoResgate];
            int melhor = -1;
            float menor = 32f * 32f;
            for (int i = 0; i < cruzamentos.Length; i++)
            {
                if (i == destino || i == noHospital) continue;
                Vector3 v = cruzamentos[i] - corpo.position;
                if (v.sqrMagnitude < .7f * .7f || v.sqrMagnitude >= menor) continue;
                if (Blocked(ambulancia, corpo.position, v.normalized, v.magnitude + .4f)) continue;
                melhor = i;
                menor = v.sqrMagnitude;
            }
            if (melhor < 0) return;
            int anterior = passoResgate > 0 ? trajetoResgate[passoResgate - 1] : -1;
            int total = rede.Buscar(melhor, noHospital, consulta, anterior, destino);
            if (total < 2) return;
            System.Array.Copy(consulta, trajetoResgate, total);
            tamanhoResgate = total;
            passoResgate = 0;
        }

        private bool ForaDaVista(Transform corpo)
        {
            if (simulationTime < reverSaidaEm) return false;
            reverSaidaEm = simulationTime + .65d;
            return observers.CanChange(corpo.position, corpo, 20f, new Vector3(5f, 2.5f, 5f)) &&
                (!maca.gameObject.activeSelf || observers.CanChange(maca.position, maca, 20f, new Vector3(2f, 2f, 2f))) &&
                (!socorrista.Root.gameObject.activeSelf || observers.CanChange(socorrista.Root.position, socorrista.Root, 20f));
        }

        private bool AtualizarResgate(float dt, float night)
        {
            if (incident.site < 0) siteAtendido = -1;
            if (resgate == Resgate.Inativo) return DespacharResgate();

            Transform corpo = ambulancia.Root;
            int fase = CostaTvSettings.ReduzirClaroes ? 2 : (int)(simulationTime * 5d) & 1;
            if (fase != ultimoPulso)
            {
                ultimoPulso = fase;
                float pulso = fase == 2 ? .85f : fase == 0 ? 1.8f : .18f;
                hazard.Clear();
                hazard.SetColor(BaseColorId, new Color(.9f,.12f,.18f));
                hazard.SetColor(EmissionColorId, new Color(1f,.05f,.07f) * pulso);
                sinalDeResgate.SetPropertyBlock(hazard);
            }
            ambulancia.SetRunningLightsLevel(nivelDeLuzDaFrota);
            if (resgate == Resgate.EntregaHospitalar)
            {
                Vector3 porta = CostaInteriorPlan.Hospital.Entrance;
                // A diagonal da via até a porta corta a fachada oeste do prédio.
                // Antes de cruzar a calçada, contorne-a pelo lado de fora.
                Vector3 destino = pontoMaca switch
                {
                    0 => new Vector3(maca.position.x, porta.y, porta.z - 2.3f),
                    1 => porta + Vector3.back * 2.3f,
                    _ => porta
                };
                Vector3 trecho = destino - maca.position; trecho.y = 0f;
                if (pontoMaca < 2 && trecho.sqrMagnitude < .25f)
                {
                    pontoMaca++;
                    return false;
                }
                if (pontoMaca == 2 && trecho.sqrMagnitude < 1.4f * 1.4f ||
                    simulationTime >= prazoResgate && ForaDaVista(corpo))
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
                    DirecionarMaca(trecho, dt, destino);
                    return false;
                }
            }
            if (resgate == Resgate.Atendimento)
            {
                if ((!socorrista.Root.gameObject.activeSelf || feridoNaOcorrencia && !maca.gameObject.activeSelf)
                    && simulationTime >= tentarHospitalEm)
                {
                    tentarHospitalEm = simulationTime + .8d;
                    AtenderNaCalcada(corpo);
                }
                bool carregando = maca.gameObject.activeSelf && simulationTime >= prazoResgate - 7d;
                if (carregando)
                {
                    Vector3 traseira = corpo.position - corpo.forward * DistanciaDaPorta;
                    Vector3 alvo = pontoMaca == 0 ? traseira + corpo.right * (2.05f * ladoMaca) : traseira;
                    Vector3 deltaMaca = alvo - maca.position; deltaMaca.y = 0f;
                    if (pontoMaca == 0 && deltaMaca.sqrMagnitude < .16f) pontoMaca = 1;
                    else if (pontoMaca > 0 && deltaMaca.sqrMagnitude < .64f)
                    {
                        if (simulationTime >= tentarHospitalEm)
                        {
                            tentarHospitalEm = simulationTime + (constrained ? 3d : 1.5d);
                            tamanhoResgate = RotaDeSocorro(corpo);
                            if (tamanhoResgate >= 2)
                            {
                                maca.SetParent(corpo, true);
                                maca.gameObject.SetActive(false);
                                socorrista.Root.gameObject.SetActive(false);
                                emTransporte = true;
                                passoResgate = 0;
                                pontoMaca = 0;
                                resgate = Resgate.Hospital;
                                prazoResgate = simulationTime + 190d;
                                relogioResgate = default;
                                return false;
                            }
                        }
                    }
                    else DirecionarMaca(deltaMaca, dt, alvo);
                }
                else if (socorrista.Root.gameObject.activeSelf)
                {
                    socorrista.Animate(HarborCharacter.Motion.Idle);
                    socorrista.PlayGesture(HarborCharacter.Gesture.Reach, Mathf.PingPong((float)simulationTime, 1f),
                        socorrista.Root.position + socorrista.Root.forward * .65f + Vector3.up * .56f);
                }
                if (simulationTime < prazoResgate) return false;
                if (maca.gameObject.activeSelf && !ForaDaVista(corpo)) return false;
                if (feridoNaOcorrencia)
                    centralResgate.Recolocar(simulationTime, destinoResgate);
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
                relogioResgate.Avancou();
                if (passoResgate + 1 < tamanhoResgate) passoResgate++;
                else
                {
                    if (simulationTime < tentarHospitalEm) return false;
                    tentarHospitalEm = simulationTime + .6d;
                    ambulancia.ApplyNetwork(corpo.position, corpo.eulerAngles.y, 0f, true);
                    if (!PontoLivreDeSocorro(corpo.position + Vector3.right * 3.2f, out Vector3 lado))
                    {
                        if (simulationTime >= prazoResgate && ForaDaVista(corpo))
                        {
                            EncerrarResgate(false);
                            return true;
                        }
                        return false;
                    }
                    maca.SetParent(corpo.parent, true);
                    maca.SetPositionAndRotation(lado + Vector3.up * .48f, Quaternion.Euler(0f, 180f, 0f));
                    maca.gameObject.SetActive(emTransporte);
                    socorrista.Root.position = lado;
                    socorrista.Root.gameObject.SetActive(true);
                    resgate = Resgate.EntregaHospitalar;
                    prazoResgate = simulationTime + 24d;
                }
                return false;
            }
            if (chegando && restante < 1.3f)
            {
                ambulancia.ApplyNetwork(corpo.position, corpo.eulerAngles.y, 0f, true);
                resgate = Resgate.Atendimento;
                tentarHospitalEm = simulationTime;
                prazoResgate = simulationTime + 12d;
                relogioResgate = default;
                return false;
            }
            if ((!hospital && !chegando && restante < 1.2f) || simulationTime >= prazoResgate)
            {
                if (chegando) centralResgate.Recolocar(simulationTime, destinoResgate);
                if (ForaDaVista(corpo))
                {
                    EncerrarResgate(false);
                    return true;
                }
                if (simulationTime >= prazoResgate && chegando)
                {
                    resgate = Resgate.Saindo;
                    prazoResgate = simulationTime + 24d;
                    return false;
                }
                if (!hospital && !chegando && restante < 1.2f)
                {
                    if (ambulancia.Speed > .001f)
                        ambulancia.ApplyNetwork(corpo.position, corpo.eulerAngles.y, 0f, true);
                    return false;
                }
            }

            if (restante < .1f)
                return false;
            Vector3 heading = para / restante;
            float alinhamento = Vector3.Dot(heading, corpo.forward);
            // Ré curta para manobra. Não atravessar centenas de metros de
            // rodovia de ré nem iniciar a próxima via de lado.
            bool recuar = alinhamento < -.78f && (!hospital || passoResgate == 0 && restante <= 8f);
            float velocidade = recuar ? 3.2f : hospital ? 8.4f : 6.3f;
            if (hospital && !recuar && alinhamento < .35f) velocidade = 0f;
            float passo = Mathf.Min(restante, dt * velocidade);
            float giro = Mathf.MoveTowardsAngle(corpo.eulerAngles.y, Yaw(recuar ? -heading : heading), dt * 140f);
            if (!ambulancia.TrajetoLivre(corpo.position, corpo.position + heading * passo,
                    corpo.rotation, Quaternion.Euler(0, giro, 0)) ||
                !PisoDeSocorro(corpo.position + heading * passo, out _) ||
                Blocked(ambulancia, corpo.position, heading, passo + .9f))
            {
                if (ambulancia.Speed > .001f)
                    ambulancia.ApplyNetwork(corpo.position, corpo.eulerAngles.y, 0f, true);
                if (relogioResgate.Tentar(simulationTime, constrained || framePressure > .73f))
                {
                    if (hospital) RetomarTrajeto(corpo);
                    else if (chegando && restante < 4f)
                    {
                        // O último carro da fila pode cobrir a vaga original.
                        // Encostar onde já paramos em vez de atravessá-lo.
                        alvoResgate = corpo.position;
                    }
                }
                return false;
            }
            relogioResgate.Avancou();
            return ambulancia.ApplyNetwork(corpo.position + heading * passo,
                giro, recuar ? -velocidade : velocidade, true);
        }
    }
}
