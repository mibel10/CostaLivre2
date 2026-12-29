using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private RaycastHit[] contatosDaCameraViaria;
        private CostaCameraViaria viaria;
        private CostaManobraViaria manobra;
        private CostaCameraStunt stuntCam;
        private CostaTransicaoAerea transicaoAerea;
        private float escalaTempoStunt = 1f;
        private float escalaTempoRoda = 1f;
        private int ultimoQuadroViario = -1;
        private float rumoViario, exposicaoDeReferencia, adaptacaoDoPortal;
        private float vistaDoPortal = float.NaN;
        private Vector3 posicaoViaria;
        private float imersaoCabine, inicioDaCabine, limiteNaCalcada, fovDaRua;
        private bool reverSaida;
        private bool CabineEmUso => imersaoCabine > .001f;
        private bool OcultarOcupante => imersaoCabine >= .72f;
        private CostaVehicle carroDaPassagem;
        private Quaternion origemDaPassagem;
        private Pose olhoDaSaida, olhoDaEntrada;
        private Vector3 direitaDaSaida;
        private Vector3 ultimoFoco, retomarFoco;
        private int quadroDoFoco = -10;
        private bool embarcando;

        private float ExposicaoDoPortal(Vector3 observador, float atual)
        {
            // Não escureça a vista do outro jogador, o título, o modo foto
            // nem uma câmera de roteiro ao atravessar a área de sombra.
            if (inMenu || secondPlayer != null || photoActive || cinematics?.Active == true || EmCenaDoCais)
            {
                adaptacaoDoPortal = 0f;
                vistaDoPortal = float.NaN;
                return atual;
            }
            float alvo = CostaCameraViaria.PesoDoPortal(observador.x - CostaCity.HighwayX,
                CostaCity.HighwayEnd - observador.z, observador.y);
            if (alvo > 0f && followCamera != null)
            {
                // Centro do fundo escuro atrás da cancela. Não levantar a
                // rua toda quando a câmera vira para fora da entrada.
                Transform vista = followCamera.transform;
                Vector3 fundo = new Vector3(CostaCity.HighwayX, 3.4f, CostaCity.HighwayEnd + 4f) - vista.position;
                float peso = CostaCameraViaria.PesoDaVistaDoPortal(Vector3.Dot(vista.forward, fundo), fundo.sqrMagnitude);
                vistaDoPortal = CostaCameraViaria.AtenuarVistaDoPortal(vistaDoPortal, peso, Time.unscaledDeltaTime);
                alvo *= vistaDoPortal;
            }
            else vistaDoPortal = float.NaN;
            adaptacaoDoPortal = CostaCameraViaria.AdaptarPortal(adaptacaoDoPortal, alvo, Time.unscaledDeltaTime);
            return atual + .24f * adaptacaoDoPortal;
        }

        private float ConfortoViario => menu.ReduzirMovimento ? 0f : menu.BalancoCamera;
        private bool PerfilPcXboxAlto => menu != null && !menu.ReduzirMovimento &&
            !HarborGraphics.PerfilLeveDoLauncher && menu.GraphicsPreset >= 2;
        private bool PodeSlowMoSolo => session?.Online != true && !inMenu && !pauseMenu &&
            !blockingWorldLoad && deathScreen?.Active != true && !photoActive &&
            !menu.ReduzirMovimento && secondPlayer == null;

        private void IniciarTransicaoAerea(float duracao = CostaTransicaoAerea.DuracaoPadrao)
        {
            if (followCamera == null || secondPlayer != null || menu == null ||
                menu.ReduzirMovimento || HarborGraphics.PerfilLeveDoLauncher || UsaCameraDaCabine)
            {
                transicaoAerea.Cancelar();
                return;
            }
            transicaoAerea.Iniciar(duracao);
            HarborAtmosphereFeature.ResetCameraHistory(followCamera);
        }

        private void AtualizarEscalaTempoSolo()
        {
            if (!PodeSlowMoSolo)
            {
                escalaTempoStunt = 1f;
                escalaTempoRoda = 1f;
                if (session?.Online == true && Time.timeScale != 1f)
                    Time.timeScale = 1f;
                return;
            }
            float desejada = Mathf.Min(escalaTempoStunt, escalaTempoRoda);
            if (Mathf.Abs(Time.timeScale - desejada) > .005f)
                Time.timeScale = desejada;
        }

        private void AvancarCameraStuntETransicao(float dt, bool driving, CostaVehicle veiculo,
            Vector3 pivot, ref Vector3 posicao, ref Quaternion rotacao, ref float fov)
        {
            bool ativaStunt = driving && veiculo != null && !CabineEmUso && PerfilPcXboxAlto &&
                cameraAim <= 0.01f && secondPlayer == null && !inMenu && !pauseMenu;
            if (ativaStunt)
            {
                float alturaSolo = 0f;
                bool noAr = !Physics.Raycast(veiculo.Root.position + Vector3.up * .4f, Vector3.down,
                    out RaycastHit hit, 16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (!noAr)
                {
                    alturaSolo = Mathf.Max(0f, hit.distance - .4f);
                    noAr = alturaSolo >= CostaCameraStunt.AlturaMinima;
                }
                else alturaSolo = 16f;
                stuntCam.Avancar(Time.unscaledDeltaTime, noAr, alturaSolo, veiculo.Speed, ConfortoViario);
                if (stuntCam.Ativa)
                {
                    posicao += rotacao * new Vector3(stuntCam.DeslocamentoLateral, stuntCam.DeslocamentoVertical, 0f);
                    Vector3 paraAlvo = pivot - posicao;
                    if (paraAlvo.sqrMagnitude > .01f)
                        rotacao = Quaternion.Slerp(rotacao, Quaternion.LookRotation(paraAlvo, Vector3.up), stuntCam.Peso * .65f);
                }
                escalaTempoStunt = PodeSlowMoSolo ? stuntCam.EscalaTempoSolo : 1f;
            }
            else
            {
                stuntCam.Resetar();
                escalaTempoStunt = 1f;
            }
            AtualizarEscalaTempoSolo();

            if (transicaoAerea.Ativa)
            {
                transicaoAerea.Avancar(Time.unscaledDeltaTime, menu.ReduzirMovimento || HarborGraphics.PerfilLeveDoLauncher);
                if (transicaoAerea.Ativa)
                {
                    Vector3 tras = Vector3.ProjectOnPlane(rotacao * Vector3.back, Vector3.up);
                    if (tras.sqrMagnitude < .001f) tras = Vector3.back;
                    tras.Normalize();
                    Vector3 aerea = pivot + tras * transicaoAerea.Afastamento + Vector3.up * transicaoAerea.Altura;
                    posicao = Vector3.Lerp(posicao, aerea, Mathf.Clamp01(transicaoAerea.Altura / CostaTransicaoAerea.AltitudeInicial + .15f));
                    Vector3 olhar = pivot - posicao;
                    if (olhar.sqrMagnitude > .01f)
                        rotacao = Quaternion.Slerp(rotacao, Quaternion.LookRotation(olhar, Vector3.up),
                            Mathf.Clamp01(transicaoAerea.Inclinacao / 74f));
                    fov = Mathf.Lerp(fov, FovBaseAtual + 10f, transicaoAerea.Desfoque * .5f);
                    HarborAtmosphereFeature.SetObjectBlur(followCamera, transicaoAerea.Desfoque * .45f);
                }
            }
        }

        private void LerTrajetoria(float dt, bool livre, float antecipacao)
        {
            var raiz = car.Root;
            Vector3 atual = raiz.position;
            float rumo = raiz.eulerAngles.y;
            Vector3 delta = atual - posicaoViaria;
            int quadro = Time.frameCount;
            bool continua = quadro == ultimoQuadroViario + 1 && dt > .0001f &&
                delta.sqrMagnitude <= (1.5f + car.Speed * dt * 1.6f) * (1.5f + car.Speed * dt * 1.6f);
            ultimoQuadroViario = quadro;
            float giro = continua ? Mathf.DeltaAngle(rumoViario, rumo) / dt : 0f;
            rumoViario = rumo;
            posicaoViaria = atual;
            if (!continua || secondPlayer != null || menu.ReduzirMovimento || CabineEmUso || UsaCameraDaCabine)
            {
                viaria = default;
                if (!continua) manobra = default;
                return;
            }

            if (livre || car.SignedSpeed <= 0f)
            {
                viaria.Avancar(dt, 0f, 0f, 0f, 0f, 0f, ConfortoViario);
                return;
            }

            // Meça a tangente do movimento, não apenas o volante: em piso solto
            // o nariz aponta para um lado e a trajetória efetiva para outro.
            Vector3 frente = raiz.forward;
            float avanco = Vector3.Dot(delta, frente);
            float deriva = avanco > .008f ? Mathf.Atan2(Vector3.Dot(delta, raiz.right), avanco) * Mathf.Rad2Deg : 0f;
            float rodovia = Mathf.InverseLerp(CostaCity.HighwayWidth * .5f, 6f, Mathf.Abs(atual.x - CostaCity.HighwayX)) *
                Mathf.InverseLerp(CostaCity.HighwayStart, CostaCity.HighwayStart + 22f, atual.z) *
                Mathf.InverseLerp(CostaCity.HighwayEnd, CostaCity.HighwayEnd - 22f, atual.z) *
                Mathf.InverseLerp(.75f, .98f, Mathf.Abs(frente.z));
            viaria.Avancar(dt, car.SignedSpeed, giro, deriva, antecipacao, rodovia, ConfortoViario,
                car.NitroActive, car.NitroActive ? 18f : (car.Acceleration * Mathf.Max(0f, engineThrottle)));
        }

        // Sob um viaduto, prevalece o braço conhecido se a vista por cima
        // encontrar um teto. Uma segunda varredura apenas com a traseira
        // obstruída ou na recuperação; em rua livre, custo de uma só consulta.
        private float ProcurarVistaAlta(float dt, Vector3 pivo, CostaVehicle veiculo, bool permitido,
            ref float distancia, ref float limite, ref Vector3 direcao)
        {
            float peso = manobra.MedirDesvio(dt, permitido ? veiculo.BodyLength : 0f,
                limite - CameraWallCushion, permitido ? ConfortoViario : 0f);
            if (peso <= .005f || distancia < .01f) return 0f;
            float curto = Mathf.Clamp(limite - CameraWallCushion, .65f, distancia);
            Vector3 novo = direcao * Mathf.Lerp(distancia, curto, peso) + Vector3.up * (2.85f * peso);
            float alcance = novo.magnitude;
            if (alcance <= .01f) return 0f;
            Vector3 eixo = novo / alcance;
            float livre = CameraClearance(pivo, eixo, alcance + CameraWallCushion, veiculo, RaioDaCamera);
            if (livre < Mathf.Min(limite, alcance)) return 0f;
            direcao = eixo;
            distancia = alcance;
            limite = livre;
            return peso;
        }

        // Na saída o carro deixa de ser ignorado pela colisão da câmera.
        // Consulte uma vez a partir da posição final já validada pelo jogo:
        // o braço recolhe ainda durante a animação, não no quadro seguinte.
        private float MedirSaida(Quaternion rotacao)
        {
            Vector3 posicao = player.transform.position;
            Vector3 braco = rotacao * OmbroEmPe;
            if (Vector3.Dot(braco, vehicleMotion.CentroDaPorta - posicao) <= 0f)
                return float.PositiveInfinity;
            float alcance = braco.magnitude;
            float limite = CameraClearance(posicao + Vector3.up * AlturaEmPe, braco / alcance,
                alcance + CameraWallCushion, null, RaioDaCamera);
            return limite < alcance ? limite : float.PositiveInfinity;
        }

        private const float AlturaEmPe = 1.42f;
        private Vector3 OmbroEmPe => new(.80f * shoulder, .32f, -3.65f);
        private float RaioDaCamera => Mathf.Max(.17f, followCamera.nearClipPlane * .9f);

        // A posição lógica muda logo que o embarque é autorizado. A câmera
        // acompanha o corpo renderizado e entrega o foco ao chassi antes de sumir.
        private Vector3 FocoDaPassagem(bool snap, bool cabine, bool aiming, float dt, float pesoDoCarro,
            ref Quaternion rotacao)
        {
            int quadro = Time.frameCount;
            bool continuo = !snap && quadro >= quadroDoFoco && quadro - quadroDoFoco <= 2;
            quadroDoFoco = quadro;
            if (!continuo) fovDaRua = 0f;
            Vector3 foco = player.transform.position;
            if (vehicleMotion.Active)
            {
                var veiculo = vehicleMotion.Vehicle;
                float t = vehicleMotion.Progress;
                Vector3 centro = vehicleMotion.Entering ? veiculo.Root.position : vehicleMotion.CentroDaPorta;
                foco = Vector3.Lerp(playerModel.position, centro, pesoDoCarro);
                if (carroDaPassagem != veiculo || embarcando != vehicleMotion.Entering || !continuo)
                {
                    carroDaPassagem = veiculo;
                    embarcando = vehicleMotion.Entering;
                    inicioDaCabine = continuo && !veiculo.IsBike ? imersaoCabine : 0f;
                    origemDaPassagem = continuo ? followCamera.transform.rotation : rotacao;
                    limiteNaCalcada = embarcando ? float.PositiveInfinity : MedirSaida(rotacao);
                    reverSaida = float.IsFinite(limiteNaCalcada);
                    // O condutor pode partir com o passageiro ainda desembarcando.
                    // Não arraste a câmera de saída atrás de um veículo já liberado.
                    if (!embarcando && inicioDaCabine > 0f)
                    {
                        // Congele o mesmo referencial do banco, não só a
                        // translação: o carro já pode ter virado na primeira amostra.
                        Quaternion rumo = vehicleMotion.RumoDaPorta;
                        Quaternion ajuste = rumo * Quaternion.Inverse(veiculo.Root.rotation);
                        olhoDaSaida = veiculo.OlhoDaCabine();
                        olhoDaSaida.position = centro + ajuste * (olhoDaSaida.position - veiculo.Root.position);
                        olhoDaSaida.rotation = ajuste * olhoDaSaida.rotation;
                        direitaDaSaida = rumo * Vector3.right;
                    }
                    retomarFoco = Vector3.zero;
                }
                // Se o carro foi embora, libere o braço ainda antes do último
                // quadro; nunca consulte a rua continuamente por um veículo parado.
                if (reverSaida && t >= .45f && ((veiculo.Root.position - centro).sqrMagnitude > .36f ||
                    Vector3.Dot(veiculo.Root.right, vehicleMotion.RumoDaPorta * Vector3.right) < .985f))
                {
                    limiteNaCalcada = MedirSaida(rotacao);
                    reverSaida = false;
                }

                // Uma mudança de yaw recebida do host não rouba um quadro da entrada.
                if (embarcando && cabine)
                {
                    olhoDaEntrada = veiculo.OlhoDaCabine();
                    rotacao = olhoDaEntrada.rotation;
                }
                rotacao = Quaternion.Slerp(origemDaPassagem, rotacao, Mathf.SmoothStep(0f, 1f, t));
                float percurso = CostaCameraViaria.Cabine(embarcando, t);
                imersaoCabine = embarcando ? (cabine ? percurso : 0f) : inicioDaCabine * percurso;
                // Somente a apresentação local: a câmera não deve atravessar
                // a cabeça do motorista. O estado de rede e a pose continuam.
                if (playerModel.gameObject.activeSelf == OcultarOcupante)
                    playerModel.gameObject.SetActive(!OcultarOcupante);
            }
            else
            {
                if (carroDaPassagem != null && continuo && embarcando && car == null &&
                    (ultimoFoco - foco).sqrMagnitude < 10.6f)
                    retomarFoco = ultimoFoco - foco;
                carroDaPassagem = null;
                if (!continuo || aiming || menu.ReduzirMovimento || car == null || car.IsBike || !CanUseDrivingControls)
                    imersaoCabine = cabine ? 1f : 0f;
                else
                    imersaoCabine = Mathf.MoveTowards(imersaoCabine, cabine ? 1f : 0f, dt * 3.4f);
                // Cancelamento voluntário na soleira: só o resíduo visual se dissipa.
                if (!continuo || aiming) retomarFoco = Vector3.zero;
                else if (retomarFoco.sqrMagnitude > .000001f)
                {
                    retomarFoco *= Mathf.Exp(-dt * 17f);
                    foco += retomarFoco;
                }
            }
            ultimoFoco = foco;
            return foco;
        }

        // Caminho pela janela, não pelo centro do teto. O segundo teste de
        // obstrução do arco só existe durante o cruzamento da porta.
        private bool UsaCameraDaCabine => CanUseDrivingControls && !car.IsBike && menu.CameraInterna;

        private void ProcessarAtalhosDeCamera(bool alterouSinalMareAlta)
        {
            bool vTecladoPressionado = UnityEngine.InputSystem.Keyboard.current?.vKey.wasPressedThisFrame == true;
            bool toqueCurtoV = !alterouSinalMareAlta && TryConsumirToqueCurtoV();
            bool trocaOmbro = !alterouSinalMareAlta &&
                (toqueCurtoV || (!vTecladoPressionado && Pressed(shoulderSwap, CostaTouch.Control.Shoulder)));
            bool motoristaComCabine = CanUseDrivingControls && !car.IsBike;
            bool teclaDaCabine = motoristaComCabine && cameraModeKey.WasPressedThisFrame();
            if (motoristaComCabine && (teclaDaCabine || trocaOmbro))
            {
                // O atalho e as Opções alteram a mesma câmera, uma vez por quadro.
                menu.AlternarCameraInterna();
                ShowWorldNotice(UsaCameraDaCabine ? CostaText.L("Cabin camera", "Câmera 1ª pessoa") :
                    CostaText.L("Chase camera", "Câmera externa"));
            }
            else if (trocaOmbro)
            {
                shoulderSide = cameraAPe.Trocar(Time.unscaledTime, shoulderSide);
                if (car == null && !vehicleMotion.Active && !EstouNaLancha && !Mergulhando && !usandoJet)
                    ShowWorldNotice(shoulderSide > 0f ? CostaText.L("Camera · Right shoulder", "Câmera · Ombro direito")
                        : CostaText.L("Camera · Left shoulder", "Câmera · Ombro esquerdo"));
            }
        }

        private void EnquadrarCabine(CostaVehicle veiculo, bool livre, ref Vector3 posicao,
            ref Quaternion rotacao, ref float fov)
        {
            bool saida = vehicleMotion.Active && !vehicleMotion.Entering;
            Pose olho = saida ? olhoDaSaida : vehicleMotion.Active ? olhoDaEntrada : veiculo.OlhoDaCabine();
            float t = vehicleMotion.Active ? imersaoCabine : Mathf.SmoothStep(0f, 1f, imersaoCabine);
            if (t >= 1f)
            {
                posicao = olho.position;
                if (!vehicleMotion.Active && (veiculo.SignedSpeed < -.6f || Time.unscaledTime >= olharCabineAte))
                    olharCabine = Vector2.Lerp(olharCabine, Vector2.zero, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
                rotacao = olho.rotation * Quaternion.Euler(olharCabine.y, olharCabine.x, 0f);
                fov = 81f;
                // A primeira entrada de toque/analógico deve partir da imagem
                // que o condutor vê, não do ângulo da câmera externa invisível.
                if (!vehicleMotion.Active && !livre)
                {
                    Vector3 angulos = olho.rotation.eulerAngles;
                    yaw = angulos.y;
                    pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angulos.x), -25f, 55f);
                }
                return;
            }
            Transform raiz = veiculo.Root;
            Vector3 centro = saida ? vehicleMotion.CentroDaPorta : raiz.position;
            Vector3 lado = (saida ? direitaDaSaida : raiz.right) * (vehicleMotion.Active ? vehicleMotion.LadoDaPorta : -1);
            Vector3 janela = olho.position + lado * (1.28f - Vector3.Dot(olho.position - centro, lado))
                + Vector3.up * .09f;
            // A câmera pode vir do lado oposto do carro. Mantenha altura até
            // contornar a coluna, inclusive na Kombi, em vez de cortar a fileira de bancos.
            var (u, banco) = CostaCameraViaria.Arco(t);
            Vector3 proxima = Vector3.Lerp(posicao, janela, u);
            float arco = Mathf.InverseLerp(.45f, -1f, Vector3.Dot(posicao - centro, lado));
            proxima += Vector3.up * ((.14f + .85f * arco) * 4f * u * (1f - u));
            proxima = Vector3.Lerp(proxima, olho.position, banco);
            Vector3 segmento = proxima - olho.position;
            float distancia = segmento.magnitude;
            if (distancia > .001f)
            {
                Vector3 direcao = segmento / distancia;
                float limite = CameraClearance(olho.position, direcao, distancia, veiculo, RaioDaCamera);
                proxima = olho.position + direcao * Mathf.Min(distancia, limite);
            }
            posicao = proxima;
            if (!livre && !vehicleMotion.Active) rotacao = Quaternion.Slerp(rotacao, olho.rotation, t);
            fov = Mathf.Lerp(fov, 81f, t);
        }
    }
}
