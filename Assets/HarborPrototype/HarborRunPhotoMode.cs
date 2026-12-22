using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool photoActive, photoOrbit, photoHelp, photoDepthOfField, photoGrid;
        private bool photoCapturePending, photoFramePending, splitScreenSuspendedForPhoto;
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX)
        private bool capturandoComparacao;
        private string referenciaDoHud, comparacaoAtiva;
        private Action reverterCaptura;
#endif
        private string photoCaptureMessage;
        private GUIStyle photoHelpBox;
        private readonly GUIContent photoHelpContent = new();
        private string photoHelpTitle, photoHelpInstructions;
        private float photoHelpWidth, photoHelpMeasured;
        private float photoCaptureNoticeUntil;
        private Pose photoRestorePose;
        private float photoRestoreFov, photoRestoreTimeScale;
        private CursorLockMode photoRestoreCursor;
        private bool photoRestoreCursorVisible;
        private Vector3 photoPivot;
        private float photoYaw, photoPitch, photoRoll, photoRadius, photoSpeed, photoAperture;

        private bool IsSinglePlayer => session != null && !session.Online &&
            !session.Hosting && !session.Connecting && !session.EmRetomada && !wasOnline && !soloConnectionPending;

        private bool UpdatePhotoMode()
        {
            if (deposito != null || tutorialDaBalsaAtivo)
            {
                if (photoActive) EndPhotoMode();
                return false;
            }
            // A validação de sessão continua rodando sem foco, mas teclas,
            // captura e câmera não podem reagir a entrada acumulada no fundo.
            if (photoActive && !IsSinglePlayer)
            {
                EndPhotoMode();
                return true;
            }
            if (photoActive && !Application.isFocused)
            {
                RestaurarQualidadeDaFoto();
                LiberarToqueFoto23();
                return true;
            }

            if (lunetaAtiva)
                return AtualizarLunetaDoCobre();
            if (passeioNaRoda)
                return AtualizarPasseioNaRoda();

            Keyboard keys = Keyboard.current;
            Gamepad pad = CostaUi.MenuPad;
            bool toggle = keys?.f7Key.wasPressedThisFrame == true && (photoActive || !bindings.EmUso("<Keyboard>/f7"));
            bool padEnter = pad != null && pad.leftStickButton.isPressed && pad.rightStickButton.isPressed &&
                (pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame);

            if (photoActive && (toggle || pad?.selectButton.wasPressedThisFrame == true ||
                keys?.escapeKey.wasPressedThisFrame == true))
            {
                EndPhotoMode();
                return true;
            }
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX)
            if (capturandoComparacao)
                return true;
            if (photoActive && !photoCapturePending && !roteiroDiretor23.Rodando && keys?.f8Key.wasPressedThisFrame == true)
            {
                if (FotoCinematica)
                    AvisarCaptura(L("Turn off cinematic quality before comparing presets.",
                        "Desligue a qualidade cinematográfica antes de comparar perfis."));
                else if (Screen.width > 1280 || Screen.height > 720)
                    AvisarCaptura(L("For comparison, choose a resolution up to 1280 × 720.",
                        "Para comparar, use uma resolução de até 1280 × 720."));
                else if (keys.shiftKey.isPressed && menu.EscalaDoParFsr == 0)
                    AvisarCaptura(L("FSR 1.0 unavailable on this preset or device.",
                        "FSR 1.0 indisponível neste perfil ou dispositivo."));
                else
                    StartCoroutine(CapturarComparacao(keys.shiftKey.isPressed));
                return true;
            }
#endif
            if (!photoActive)
            {
                if ((!toggle && !padEnter) || !EntradaFotoSegura23)
                    return false;
                gamepad = padEnter;
                BeginPhotoMode();
                return true;
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (FotoCinematica && (menu?.PerfilCinematico ?? -1) < perfilAtivoDaFoto)
                RestaurarQualidadeDaFoto();
            if (AtualizarDiretor23(keys, pad, dt)) return true;
            bool padTilt = pad != null && pad.leftShoulder.isPressed && pad.rightShoulder.isPressed;
            if (!photoCapturePending && (keys?.f9Key.wasPressedThisFrame == true ||
                (padTilt && pad.dpad.down.wasPressedThisFrame)))
                AlternarQualidadeDaFoto();

            Vector2 cameraInput = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
            if (cameraInput.sqrMagnitude > 0f || keys?.anyKey.wasPressedThisFrame == true)
                gamepad = false;
            else if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > .01f ||
                pad.rightStick.ReadValue().sqrMagnitude > .01f || pad.buttonSouth.wasPressedThisFrame || padTilt))
                gamepad = true;
            cameraInput *= .16f;
            Vector2 tocarMovimento = Vector2.zero;
            float alturaToque = 0f;
            ControlesToqueFoto23(ref tocarMovimento, ref cameraInput, ref alturaToque);
            if (pad != null)
                cameraInput += pad.rightStick.ReadValue() * (145f * dt);
            photoYaw = Mathf.Repeat(photoYaw + cameraInput.x, 360f);
            photoPitch = Mathf.Clamp(photoPitch - cameraInput.y, -85f, 85f);
            bool tiltLeftKey = keys?.zKey.isPressed == true;
            bool tiltRightKey = keys?.cKey.isPressed == true;
            float tilt = PhotoAxis(tiltLeftKey || (padTilt && pad.dpad.left.isPressed),
                tiltRightKey || (padTilt && pad.dpad.right.isPressed));
            if ((tiltLeftKey && tiltRightKey) || (padTilt && pad.dpad.up.wasPressedThisFrame))
                photoRoll = 0f;
            else
                photoRoll = Mathf.Clamp(photoRoll + tilt * 70f * dt, -45f, 45f);
            Quaternion rotation = Quaternion.Euler(photoPitch, photoYaw, photoRoll);

            float speedChange = (Mouse.current?.scroll.ReadValue().y ?? 0f) / 120f;
            if (!padTilt && pad?.dpad.up.wasPressedThisFrame == true)
                speedChange++;
            if (!padTilt && pad?.dpad.down.wasPressedThisFrame == true)
                speedChange--;
            photoSpeed = Mathf.Clamp(photoSpeed * Mathf.Pow(1.25f, speedChange), .5f, 36f);

            Vector2 input = (pad?.leftStick.ReadValue() ?? Vector2.zero) + tocarMovimento;
            float rise = alturaToque;
            if (keys != null)
            {
                input.x += PhotoAxis(keys.dKey.isPressed, keys.aKey.isPressed);
                input.y += PhotoAxis(keys.wKey.isPressed, keys.sKey.isPressed);
                rise += PhotoAxis(keys.eKey.isPressed, keys.qKey.isPressed);
            }
            if (pad != null)
                rise += pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();

            if (keys?.oKey.wasPressedThisFrame == true || pad?.rightStickButton.wasPressedThisFrame == true)
                AlternarOrbitaDaFoto(ref rotation);

            Vector3 position;
            if (photoOrbit)
            {
                photoYaw = Mathf.Repeat(photoYaw + input.x * 60f * dt, 360f);
                photoPitch = Mathf.Clamp(photoPitch + rise * 45f * dt, -85f, 85f);
                rotation = Quaternion.Euler(photoPitch, photoYaw, photoRoll);
                photoRadius = Mathf.Clamp(photoRadius - input.y * photoSpeed * dt, 1f, 40f);
                position = photoPivot - rotation * Vector3.forward * photoRadius;
            }
            else
            {
                Vector3 direction = rotation * new Vector3(input.x, 0f, input.y) + Vector3.up * rise;
                position = followCamera.transform.position + Vector3.ClampMagnitude(direction, 1f) * (photoSpeed * dt);
            }
            followCamera.transform.SetPositionAndRotation(position, rotation);
            if (keys?.rKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
            {
                if (photoOrbit)
                    AvisarCaptura(L("Exit orbit to pick a new subject.", "Saia da órbita para escolher outro alvo."));
                else
                    PickPhotoSubject(position, rotation);
            }

            float fovAxis = PhotoAxis(keys?.rightBracketKey.isPressed == true || (!padTilt && pad?.dpad.right.isPressed == true),
                keys?.leftBracketKey.isPressed == true || (!padTilt && pad?.dpad.left.isPressed == true));
            followCamera.fieldOfView = Mathf.Clamp(followCamera.fieldOfView + fovAxis * 42f * dt, 20f, 100f);
            float apertureAxis = PhotoAxis(keys?.periodKey.isPressed == true || pad?.rightShoulder.isPressed == true,
                keys?.commaKey.isPressed == true || pad?.leftShoulder.isPressed == true);
            photoAperture = Mathf.Clamp(photoAperture + apertureAxis * 8f * dt, 1f, 16f);
            if (keys?.fKey.wasPressedThisFrame == true || pad?.buttonNorth.wasPressedThisFrame == true)
                photoDepthOfField = !photoDepthOfField;
            if (keys?.hKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true)
                photoHelp = !photoHelp;
            if (keys?.gKey.wasPressedThisFrame == true || (pad?.leftStickButton.wasPressedThisFrame == true &&
                !pad.rightStickButton.isPressed))
                photoGrid = !photoGrid;
            TentarCapturaDiretor23(keys, pad);
            return true;
        }


        private void AlternarOrbitaDaFoto(ref Quaternion rotation)
        {
            photoOrbit = !photoOrbit;
            if (photoOrbit)
            {
                Vector3 fromPivot = followCamera.transform.position - photoPivot;
                photoRadius = Mathf.Clamp(fromPivot.magnitude, 1f, 40f);
                if (fromPivot.sqrMagnitude > .01f)
                {
                    Vector3 angles = Quaternion.LookRotation(-fromPivot).eulerAngles;
                    photoYaw = angles.y;
                    photoPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -85f, 85f);
                    rotation = Quaternion.Euler(photoPitch, photoYaw, photoRoll);
                }
            }
        }

        private void PickPhotoSubject(Vector3 position, Quaternion rotation)
        {
            // Match the camera's center direction; query only when the player presses the shortcut.
            Vector3 forward = rotation * Vector3.forward;
            if (Physics.Raycast(position + forward * Mathf.Max(.05f, followCamera.nearClipPlane), forward,
                out RaycastHit hit, 18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                float distance = Vector3.Dot(hit.point - position, forward);
                // Orbit cannot start inside its minimum radius without jumping the camera.
                if (distance >= 1f && distance <= 18f)
                {
                    photoPivot = hit.point;
                    AvisarCaptura(L("New focus and orbit target.", "Novo alvo de foco e órbita."));
                    return;
                }
            }
            AvisarCaptura(L("Aim at a subject 1–18 m away.", "Mire em um alvo entre 1 e 18 m."));
        }

        private void BeginPhotoMode()
        {
            Transform view = followCamera.transform;
            photoRestorePose = new Pose(view.position, view.rotation);
            photoRestoreFov = followCamera.fieldOfView;
            photoRestoreTimeScale = Time.timeScale;
            photoRestoreCursor = Cursor.lockState;
            photoRestoreCursorVisible = Cursor.visible;
            Vector3 angles = view.eulerAngles;
            photoYaw = angles.y;
            photoPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -85f, 85f);
            photoPivot = (playerBody != null && playerBody.Head != null) ? playerBody.Head.position : Vector3.zero;
            photoSpeed = 5f;
            photoAperture = 4f;
            photoRoll = 0f;
            ClearFootInput();
            photoOrbit = false;
            photoHelp = true;
            photoCaptureMessage = null;
            photoActive = true;
            ReiniciarDiretor23();
            photoDepthOfField = false;
            if (secondPlayer != null)
            {
                splitScreenSuspendedForPhoto = true;
                if (followCamera != null)
                    followCamera.rect = singleViewport;
                if (secondCamera != null)
                    secondCamera.enabled = false;
            }
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void EndPhotoMode()
        {
            if (!photoActive)
                return;
            photoActive = false;
            if (passeioNaRoda)
            {
                passeioNaRoda = false;
                contaDaRoda = null;
                touch.ResetInput();
            }
            if (lunetaAtiva)
            {
                lunetaAtiva = false;
                contaDaLuneta = null;
                touch.ResetInput();
            }
            ReiniciarDiretor23();
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
            // Desativar o GameObject também encerra uma corrotina à espera do
            // fim do quadro. Não depender de ela voltar para devolver os controles.
            if (capturandoComparacao)
            {
                string cancelar = comparacaoAtiva;
                comparacaoAtiva = null;
                capturandoComparacao = photoCapturePending = photoFramePending = false;
                ExecutarCaptura(RestaurarComparacao);
                DescartarQuadros(cancelar);
            }
#endif
            // O ajuste mais interno da comparação sempre retorna antes do
            // perfil externo de foto, inclusive numa saída interrompida.
            RestaurarQualidadeDaFoto();
            if (splitScreenSuspendedForPhoto)
            {
                splitScreenSuspendedForPhoto = false;
                if (secondPlayer != null && followCamera != null)
                    AplicarVistaDaDupla();
                if (secondCamera != null)
                    secondCamera.enabled = true;
            }
            if (followCamera != null)
            {
                followCamera.transform.SetPositionAndRotation(photoRestorePose.position, photoRestorePose.rotation);
                followCamera.fieldOfView = photoRestoreFov;
            }
            Time.timeScale = photoRestoreTimeScale;
            Cursor.lockState = photoRestoreCursor;
            Cursor.visible = photoRestoreCursorVisible;
        }

#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX)
        private void RestaurarComparacao()
        {
            Action restaurar = reverterCaptura;
            reverterCaptura = null;
            referenciaDoHud = null;
            restaurar?.Invoke();
        }

        internal static float PanDoParFsr(int indice) => (Mathf.Clamp(indice, 0, 4) - 2) * .36f;

        private IEnumerator CapturarComparacao(bool fsr)
        {
            if (FotoCinematica)
                yield break;
            int largura = Screen.width, altura = Screen.height;
            int escala = fsr ? menu.EscalaDoParFsr : 0;
            Quaternion original = followCamera.transform.rotation;
            Vector3 posicao = followCamera.transform.position;
            float fov = followCamera.fieldOfView;
            int qualidade = menu.GraphicsPreset;
            var tabela = fsr ? new System.Text.StringBuilder("quadro,filtro,largura,altura,escala,preset,pan_miligraus\n", 512) : null;
            string destino = Path.Combine(Application.persistentDataPath, "Fotos",
                (fsr ? $"Par-FSR-{escala}-" : "Comparacao-") + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..8]);
            string temporaria = destino + ".tmp";
            bool Valida() => comparacaoAtiva == temporaria && photoActive && IsSinglePlayer && Application.isFocused &&
                largura == Screen.width && altura == Screen.height && largura <= 1280 && altura <= 720 &&
                (!fsr || (followCamera != null && posicao == followCamera.transform.position &&
                    Mathf.Approximately(fov, followCamera.fieldOfView) && menu.GraphicsPreset == qualidade));
            comparacaoAtiva = temporaria;
            capturandoComparacao = photoCapturePending = photoFramePending = true;
            bool salvou = false;
            bool dof = photoDepthOfField;
            photoDepthOfField = false;
            try
            {
                if (!ExecutarCaptura(() => Directory.CreateDirectory(temporaria)))
                    yield break;
                var perfis = fsr
                    ? new[] { (0, "linear"), (1, "fsr1") }
                    : new[] { (1, "leve"), (2, "equilibrado"), (HarborGraphics.MaxPreset, "qualidade") };
                var apresentado = new WaitForEndOfFrame();
                foreach (var (preset, nome) in perfis)
                {
                    if (!Valida()) yield break;
                    bool ligado = preset == 1;
                    if (!ExecutarCaptura(() => reverterCaptura = fsr
                        ? menu.PerfilDoParFsr(escala, ligado)
                        : menu.PerfilDaCaptura(preset))) yield break;
                    if (fsr)
                    {
                        // Mesmo cartão real de HUD nos dois lados da comparação; a
                        // diferença entre os filtros deve estar na cena e não no texto.
                        referenciaDoHud = $"HUD   {largura} × {altura}   ·   3D {escala}%";
                        followCamera.transform.rotation = original * Quaternion.Euler(0, PanDoParFsr(0), 0);
                        yield return null;
                        if (!Valida()) yield break;
                    }
                    for (int i = 0; i < (fsr ? 5 : 1); i++)
                    {
                        // Um giro local mantém o ponto de observação e não atravessa paredes.
                        if (fsr)
                            followCamera.transform.rotation = original * Quaternion.Euler(0, PanDoParFsr(i), 0);
                        yield return null;
                        yield return apresentado;
                        if (!Valida() || (fsr && !menu.ParFsrConfigurado(escala, ligado))) yield break;
                        string quadro = fsr ? $"{i:D2}-{nome}" : nome;
                        if (fsr && Quaternion.Angle(followCamera.transform.rotation,
                            original * Quaternion.Euler(0, PanDoParFsr(i), 0)) > .08f) yield break;
                        if (!ExecutarCaptura(() => GravarComparacao(temporaria, quadro))) yield break;
                        if (fsr)
                            tabela.Append(i).Append(',').Append(nome).Append(',').Append(largura).Append(',')
                                .Append(altura).Append(',').Append(escala).Append(',').Append(qualidade).Append(',')
                                .Append(Mathf.RoundToInt(PanDoParFsr(i) * 1000f)).Append('\n');
                    }
                    RestaurarComparacao();
                }
                if (fsr && !ExecutarCaptura(() =>
                    File.WriteAllText(Path.Combine(temporaria, "serie.csv"), tabela.ToString()))) yield break;
                salvou = ExecutarCaptura(() => Directory.Move(temporaria, destino));
            }
            finally
            {
                // Um cancelamento pode ter devolvido o controle e iniciado outra captura.
                // A corrotina antiga nunca restaura os ajustes da nova.
                if (comparacaoAtiva == temporaria)
                {
                    comparacaoAtiva = null;
                    ExecutarCaptura(RestaurarComparacao);
                    if (fsr && photoActive && followCamera != null) followCamera.transform.rotation = original;
                    photoDepthOfField = dof;
                    capturandoComparacao = photoCapturePending = photoFramePending = false;
                    if (!salvou) DescartarQuadros(temporaria);
                    if (photoActive)
                        AvisarCaptura(salvou ? L("Comparison saved in Fotos.", "Comparação salva em Fotos.")
                            : L("Comparison canceled or failed.", "Comparação cancelada ou não concluída."));
                }
            }
        }

        private static void DescartarQuadros(string pasta)
        {
            if (!string.IsNullOrEmpty(pasta))
                ExecutarCaptura(() => { if (Directory.Exists(pasta)) Directory.Delete(pasta, true); });
        }

        private static bool ExecutarCaptura(Action etapa)
        {
            try { etapa(); return true; }
            catch (Exception erro)
            {
                Debug.LogWarning("Não foi possível exportar comparação gráfica: " + erro.GetType().Name);
                return false;
            }
        }

        private static void GravarComparacao(string pasta, string nome)
        {
            Texture2D imagem = ScreenCapture.CaptureScreenshotAsTexture(1);
            if (imagem == null) throw new IOException("Captura indisponível");
            try
            {
                byte[] dados = imagem.EncodeToPNG();
                if (dados == null || dados.Length == 0 || dados.Length > 2 * 1024 * 1024)
                    throw new IOException("PNG de comparação maior que 2 MiB ou vazio");
                File.WriteAllBytes(Path.Combine(pasta, nome + ".png"), dados);
            }
            finally { Destroy(imagem); }
        }
#endif

        private IEnumerator CapturePhotoFrame()
        {
            yield return new WaitForEndOfFrame();
            Texture2D captura = null;
            RenderTexture tela = null;
            Task<bool> gravacao = null;
            try
            {
                if (!photoActive || !IsSinglePlayer)
                    yield break;
                if ((long)Screen.width * Screen.height > 9_000_000L)
                {
                    AvisarCaptura(L("Choose a resolution up to 9 megapixels for photo capture.",
                        "Escolha uma resolução de até 9 megapixels para fotografar."));
                    yield break;
                }
                string pasta = Path.Combine(Application.persistentDataPath, "Fotos");
                uint largura = (uint)Screen.width, altura = (uint)Screen.height;
                if (!leituraAssincronaIndisponivel && SystemInfo.supportsAsyncGPUReadback)
                {
                    try
                    {
                        tela = RenderTexture.GetTemporary((int)largura, (int)altura, 0, RenderTextureFormat.ARGB32);
                        ScreenCapture.CaptureScreenshotIntoRenderTexture(tela);
                        var leitura = SolicitarLeituraRgba(tela);
                        tela = null;
                        gravacao = GravarFotoAposLeitura(leitura, largura, altura, pasta);
                    }
                    catch (Exception e) when (e is ArgumentException or InvalidOperationException or UnityException)
                    {
                        leituraAssincronaIndisponivel = true;
                    }
                }
                if (gravacao == null)
                {
                    captura = ScreenCapture.CaptureScreenshotAsTexture(1);
                    if (captura == null)
                        throw new InvalidOperationException("Frame unavailable");
                    byte[] pixels = captura.GetRawTextureData();
                    var formato = captura.graphicsFormat;
                    uint w = (uint)captura.width, h = (uint)captura.height;
                    gravacao = Task.Run(() => GravarFoto(pixels, formato, w, h, pasta));
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                e is InvalidOperationException || e is UnityException)
            {
                AvisarFalhaDaFoto();
            }
            finally
            {
                if (captura != null)
                    Destroy(captura);
                if (tela != null)
                    RenderTexture.ReleaseTemporary(tela);
                photoFramePending = false;
                if (gravacao == null)
                    photoCapturePending = false;
            }

            if (gravacao == null)
                yield break;
            while (!gravacao.IsCompleted)
                yield return null;
            photoCapturePending = false;
            if (gravacao.Status == TaskStatus.RanToCompletion && gravacao.Result)
                AvisarCaptura(L("Photo saved in Fotos.", "Foto salva na pasta Fotos."));
            else
            {
                _ = gravacao.Exception;
                AvisarFalhaDaFoto();
            }
        }

        private async Task<bool> GravarFotoAposLeitura(Task<byte[]> leitura, uint largura, uint altura, string pasta)
        {
            byte[] pixels = await leitura;
            if (this == null) return false;
            if (pixels == null)
            {
                leituraAssincronaIndisponivel = true;
                return false;
            }
            return await Task.Run(() => GravarFoto(pixels,
                UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
                largura, altura, pasta));
        }

        private void AvisarFalhaDaFoto() => AvisarCaptura(L(
            "Could not save the photo. Check available storage.", "Não deu pra salvar a foto. Confira o espaço livre."));

        private static bool GravarFoto(byte[] pixels, UnityEngine.Experimental.Rendering.GraphicsFormat formato,
            uint largura, uint altura, string pasta)
        {
            string temporario = null;
            try
            {
                // EncodeArrayToPNG is documented thread-safe; this worker owns only plain data.
                byte[] png = ImageConversion.EncodeArrayToPNG(pixels, formato, largura, altura);
                if (png == null || png.Length == 0)
                    return false;
                Directory.CreateDirectory(pasta);
                string nome = $"CostaLivre_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.png";
                string destino = Path.Combine(pasta, nome);
                temporario = destino + ".tmp";
                using (var arquivo = new FileStream(temporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    arquivo.Write(png, 0, png.Length);
                File.Move(temporario, destino);
                temporario = null;
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                e is InvalidOperationException || e is ArgumentException || e is UnityException)
            {
                return false;
            }
            finally
            {
                if (temporario != null)
                {
                    try { File.Delete(temporario); }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                }
            }
        }

        private void AvisarCaptura(string aviso)
        {
            photoCaptureMessage = aviso;
            photoCaptureNoticeUntil = Time.unscaledTime + 3f;
        }

        private void DrawPhotoMode()
        {
            if (passeioNaRoda)
            {
                DesenharPasseioDaRoda();
                return;
            }
            if (lunetaAtiva)
            {
                DesenharLuneta();
                return;
            }
            DesenharDiretor23();
            if (Event.current.type != EventType.Repaint || !photoActive)
                return;
#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
            if (referenciaDoHud != null) hud?.ReferenciaDeNitidez(referenciaDoHud);
#endif
            if (photoFramePending) return;

            Rect area = Screen.safeArea;
            if (photoGrid)
                DrawPhotoGrid(followCamera.pixelRect);
            bool faixaToque = CostaTouch.Available && !diretor23 && area.height >= 180f && FaixaFoto23(area).width >= 184f;
            bool captureNoticeVisible = photoCapturePending || (photoCaptureMessage != null && Time.unscaledTime < photoCaptureNoticeUntil);
            if (captureNoticeVisible)
                GUI.Box(new Rect(area.x + 12, Screen.height - area.yMin - (faixaToque ? 88 : 47),
                    Mathf.Min(area.width - 24, 480), 34), photoCapturePending ? L("Saving photo…", "Salvando foto…") : photoCaptureMessage);
            if (!photoOrbit && (faixaToque || photoHelp && !diretor23))
                DrawPhotoTargetReticle(followCamera.pixelRect);
            if (!photoHelp || diretor23)
                return;
            bool xbox = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            bool pad = CostaUi.MenuPad != null && (gamepad || Keyboard.current == null);
            if (faixaToque && !pad) return; // Os atalhos de toque já são visíveis.
            string instructions = xbox
                ? L("Sticks: move / look   LT / RT: height   RS: orbit   D-pad: speed / FOV\nY: depth of field   LB / RB: aperture   X: save photo   View: exit\nA: pick subject   LS: framing grid   Menu: help\nHold LB + RB and use D-pad ← / → to tilt; ↑ to level",
                    "Analógicos: mover / olhar   LT / RT: altura   RS: órbita   Direcional: velocidade / FOV\nY: desfoque   LB / RB: abertura   X: salvar foto   Exibir (View): sair\nA: escolher alvo   LS: grade   Menu: ajuda\nSegure LB + RB e use ← / → para inclinar; ↑ para nivelar")
                : pad
                ? L("Sticks: fly / look   Triggers: height   R3: orbit   D-pad: speed / FOV\nY / △: depth of field   LB / RB: aperture   X / □: save photo   Select: exit\nA / ×: pick target   L3: framing grid   Start: help\nHold LB + RB and press D-pad ← / → to tilt; ↑ to level",
                    "Analógicos: voo / mira   Gatilhos: altura   R3: órbita   D-pad: velocidade / FOV\nY / △: profundidade de campo   LB / RB: abertura   X / □: salvar foto   Select: sair\nA / ×: escolher alvo   L3: grade de composição   Start: ajuda\nSegure LB + RB e use D-pad ← / → para inclinar; ↑ para nivelar")
                : L("WASD / mouse: fly / look   Q / E: height   O: orbit   Wheel: speed\n[ / ]: FOV   F: depth of field   , / .: aperture   P: save photo   F7 / Esc: exit\nR: pick target   G: framing grid   H: help\nHold Z / C to tilt; Z + C to level",
                    "WASD / mouse: voo / mira   Q / E: altura   O: órbita   Roda: velocidade\n[ / ]: FOV   F: profundidade de campo   , / .: abertura   P: salvar foto   F7 / Esc: sair\nR: escolher alvo   G: grade de composição   H: ajuda\nSegure Z / C para inclinar; Z + C para nivelar");
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX)
            if (!pad)
                instructions += L("\nF8: compare presets   Shift+F8: compare FSR in motion", "\nF8: comparar perfis   Shift+F8: comparar FSR em movimento");
#endif
            if (menu?.PerfilCinematicoDisponivel == true || FotoCinematica)
                instructions += pad ? L("\nLB + RB + ↓: cinematic quality", "\nLB + RB + ↓: qualidade cinematográfica") :
                    L("\nF9: cinematic quality", "\nF9: qualidade cinematográfica");
            instructions += L("\nF6 / LB+RB + X: director", "\nF6 / LB+RB + X: modo diretor");
            string titulo = !FotoCinematica ? L("Photo mode", "Modo foto") : perfilAtivoDaFoto == 4
                ? L("Cinematic photo · Ultra", "Foto cinematográfica · Ultra")
                : L("Cinematic photo · High", "Foto cinematográfica · Alta");
            float width = Mathf.Min(area.width - 24f, 720f);
            float heightLimit = area.height - (captureNoticeVisible ? 65f : 24f);
            if (width <= 0f || heightLimit <= 0f) return;
            photoHelpBox ??= new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft, wordWrap = true, fixedHeight = 0f
            };
            if (photoHelpWidth != width || photoHelpTitle != titulo || photoHelpInstructions != instructions)
            {
                photoHelpWidth = width;
                photoHelpTitle = titulo;
                photoHelpInstructions = instructions;
                photoHelpContent.text = titulo + "\n" + instructions;
                photoHelpMeasured = Mathf.Ceil(photoHelpBox.CalcHeight(photoHelpContent, width));
            }
            float height = Mathf.Min(heightLimit, photoHelpMeasured);
            GUI.Box(new Rect(area.x + 12f, Screen.height - area.yMax + 12f, width, height),
                photoHelpContent, photoHelpBox);
        }

        private static void DrawPhotoTargetReticle(Rect viewport)
        {
            Color previous = GUI.color;
            float x = Mathf.Round(viewport.center.x);
            float y = Mathf.Round(Screen.height - viewport.center.y);
            GUI.color = new Color(0f, 0f, 0f, .65f);
            GUI.DrawTexture(new Rect(x - 3f, y - 3f, 6f, 6f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, .85f);
            GUI.DrawTexture(new Rect(x - 1f, y - 1f, 2f, 2f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void DrawPhotoGrid(Rect viewport)
        {
            Color oldColor = GUI.color;
            float top = Screen.height - viewport.yMax;
            float thickness = Mathf.Clamp(Mathf.Round(viewport.height / 720f), 1f, 3f);
            for (int i = 1; i <= 2; i++)
            {
                float x = Mathf.Round(viewport.xMin + viewport.width * i / 3f);
                float y = Mathf.Round(top + viewport.height * i / 3f);
                GUI.color = new Color(0f, 0f, 0f, .5f);
                GUI.DrawTexture(new Rect(x - 1f, top, thickness + 2f, viewport.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(viewport.xMin, y - 1f, viewport.width, thickness + 2f), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, .58f);
                GUI.DrawTexture(new Rect(x, top, thickness, viewport.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(viewport.xMin, y, viewport.width, thickness), Texture2D.whiteTexture);
            }
            GUI.color = oldColor;
        }

        private static float PhotoAxis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
