using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaDiretor23 roteiroDiretor23 = new();
        private readonly MarcaDiretor23[] marcasDiretor23 = new MarcaDiretor23[CostaDiretor23.Limite];
        private bool diretor23, cursorDiretor23;
        private float duracaoDiretor23 = 3f;
        private int lenteDiretor23 = 1;
        private static readonly float[] LentesDiretor23 = { 75f, 54f, 32f };
        private int dedoMover23 = -1, dedoOlhar23 = -1;
        private Vector2 inicioMover23;

        private readonly struct MarcaDiretor23
        {
            internal readonly Vector3 Posicao;
            internal readonly Quaternion Rotacao;
            internal readonly float Fov;
            internal MarcaDiretor23(Camera camera)
            {
                Posicao = camera.transform.position;
                Rotacao = camera.transform.rotation;
                Fov = camera.fieldOfView;
            }
        }

        private bool EntradaFotoSegura23 => Application.isFocused && IsSinglePlayer && worldReady &&
            !worldLoading && !inMenu && overlay == FieldOverlay.None && cinematics?.Active != true &&
            futebolDaSedeSolo == false && football == null && minigames?.BlocksWorld != true &&
            !deathScreen.BlocksGameplay && !vehicleMotion.Active && !pausedForFocus &&
            !aplicativoSuspenso && !ParkourActive && state is not (RunState.Delivered or RunState.Caught) &&
            deposito == null && !tutorialDaBalsaAtivo && !boliche22.Ativo && !ceu22.Ativo && followCamera != null &&
            !MissaoCriada23Ativa && !CorridaCriada23Ativa;

        private bool TentarAbrirDiretor23()
        {
            if (!EntradaFotoSegura23 || photoActive) return false;
            BeginPhotoMode();
            diretor23 = true;
            photoHelp = false;
            return true;
        }

        private void ReiniciarDiretor23()
        {
            roteiroDiretor23.Limpar();
            diretor23 = cursorDiretor23 = false;
            LiberarToqueFoto23();
            duracaoDiretor23 = 3f;
            lenteDiretor23 = 1;
        }

        private void AlternarDiretor23()
        {
            diretor23 = !diretor23;
            if (diretor23) photoHelp = false;
            else
            {
                roteiroDiretor23.Pausar();
                LerRotacaoDiretor23();
                ControlarCursorDiretor23(false);
            }
        }

        private void ControlarCursorDiretor23(bool aberto)
        {
            cursorDiretor23 = aberto;
            Cursor.lockState = aberto ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = aberto;
        }

        private void LerRotacaoDiretor23()
        {
            Vector3 angulo = followCamera.transform.eulerAngles;
            photoYaw = angulo.y;
            photoPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angulo.x), -85f, 85f);
            photoRoll = Mathf.Clamp(Mathf.DeltaAngle(0f, angulo.z), -45f, 45f);
        }

        private void MarcarDiretor23()
        {
            int indice = roteiroDiretor23.Total;
            if (roteiroDiretor23.Adicionar(duracaoDiretor23))
                marcasDiretor23[indice] = new MarcaDiretor23(followCamera);
            else if (!roteiroDiretor23.Rodando)
                AvisarCaptura(L("Shot list full (8 frames).", "Sequência cheia (8 marcas)."));
        }

        private void RodarDiretor23()
        {
            if (roteiroDiretor23.Rodando)
            {
                roteiroDiretor23.Pausar();
                LerRotacaoDiretor23();
            }
            else if (roteiroDiretor23.Iniciar())
            {
                LiberarToqueFoto23();
                photoOrbit = false;
                AplicarMarcaDiretor23(marcasDiretor23[0]);
            }
            else AvisarCaptura(L("Add at least two frames.", "Adicione ao menos duas marcas."));
        }

        private void AplicarMarcaDiretor23(MarcaDiretor23 marca)
        {
            followCamera.transform.SetPositionAndRotation(marca.Posicao, marca.Rotacao);
            followCamera.fieldOfView = marca.Fov;
        }

        private void CiclarLenteDiretor23()
        {
            if (roteiroDiretor23.Rodando) return;
            lenteDiretor23 = (lenteDiretor23 + 1) % LentesDiretor23.Length;
            followCamera.fieldOfView = LentesDiretor23[lenteDiretor23];
        }

        private bool AtualizarDiretor23(Keyboard keys, Gamepad pad, float dt)
        {
            bool combo = pad?.leftShoulder.isPressed == true && pad.rightShoulder.isPressed;
            if (keys?.f6Key.wasPressedThisFrame == true || (combo && pad.buttonWest.wasPressedThisFrame))
            {
                AlternarDiretor23();
                return true;
            }
            if (ProcessarBotoesDiretorToque23()) return true;
            if (!diretor23) return false;
            if (cursorDiretor23 && Cursor.lockState != CursorLockMode.None) ControlarCursorDiretor23(true);
            if (keys?.tabKey.wasPressedThisFrame == true) ControlarCursorDiretor23(!cursorDiretor23);
            if (keys?.digit1Key.wasPressedThisFrame == true || (combo && pad.buttonSouth.wasPressedThisFrame))
            { MarcarDiretor23(); return true; }
            if (keys?.digit2Key.wasPressedThisFrame == true || (combo && pad.buttonNorth.wasPressedThisFrame))
            { roteiroDiretor23.Remover(); return true; }
            if (keys?.digit3Key.wasPressedThisFrame == true || (combo && pad.buttonEast.wasPressedThisFrame))
            { RodarDiretor23(); return true; }
            if (keys?.digit4Key.wasPressedThisFrame == true)
            { CiclarLenteDiretor23(); return true; }
            if (keys?.digit5Key.wasPressedThisFrame == true || (combo && pad.rightStickButton.wasPressedThisFrame))
            { AjustarTempoDiretor23(1f); return true; }
            if (keys?.digit6Key.wasPressedThisFrame == true || (combo && pad.leftStickButton.wasPressedThisFrame))
            { AjustarTempoDiretor23(-1f); return true; }
            if (roteiroDiretor23.Rodando)
            {
                // O gatilho de fotografia continua funcionando durante a prévia.
                if (roteiroDiretor23.Avancar(dt))
                {
                    AplicarMarcaDiretor23(marcasDiretor23[roteiroDiretor23.Total - 1]);
                    LerRotacaoDiretor23();
                }
                else
                {
                    var a = marcasDiretor23[roteiroDiretor23.Trecho];
                    var b = marcasDiretor23[roteiroDiretor23.Trecho + 1];
                    float t = roteiroDiretor23.Progresso;
                    followCamera.transform.SetPositionAndRotation(Vector3.Lerp(a.Posicao, b.Posicao, t),
                        Quaternion.Slerp(a.Rotacao, b.Rotacao, t));
                    followCamera.fieldOfView = Mathf.Lerp(a.Fov, b.Fov, t);
                }
                TentarCapturaDiretor23(keys, pad);
                return true;
            }
            if (!cursorDiretor23) return false;
            TentarCapturaDiretor23(keys, pad);
            return true;
        }

        private void AjustarTempoDiretor23(float delta) =>
            duracaoDiretor23 = Mathf.Clamp(duracaoDiretor23 + delta, 1f, 12f);

        private void TentarCapturaDiretor23(Keyboard keys, Gamepad pad)
        {
            if (keys?.pKey.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true)
                IniciarCapturaDiretor23();
        }

        private void IniciarCapturaDiretor23()
        {
            if (photoCapturePending || !photoActive) return;
            photoCapturePending = photoFramePending = true;
            StartCoroutine(CapturePhotoFrame());
        }

        private Rect PainelDiretor23(Rect area)
        {
            float w = Mathf.Min(area.width - 24f, 530f);
            float h = CostaTouch.Available ? 128f : 110f;
            return new Rect(area.x + 12f, Screen.height - area.yMax + 12f, w, h);
        }

        private void LiberarToqueFoto23()
        {
            dedoMover23 = dedoOlhar23 = -1;
            inicioMover23 = default;
        }

        private void ControlesToqueFoto23(ref Vector2 direcao, ref Vector2 olhar, ref float altura)
        {
            if (!CostaTouch.Available || Touchscreen.current == null)
            {
                LiberarToqueFoto23();
                return;
            }
            Rect area = Screen.safeArea;
            Rect painel = PainelDiretor23(area);
            bool moveVivo = false, olhaVivo = false;
            foreach (var dedo in Touchscreen.current.touches)
            {
                if (!dedo.press.isPressed) continue;
                int id = dedo.touchId.ReadValue();
                Vector2 pos = dedo.position.ReadValue();
                // Os dedos dos botões nunca viram um gesto de altura ao serem arrastados.
                if (!diretor23 && AcaoNaFaixaFoto23(area, CostaTouch.ScreenPoint(dedo.startPosition.ReadValue())) >= 0)
                    continue;
                if (dedo.press.wasPressedThisFrame &&
                    !painel.Contains(new Vector2(pos.x, Screen.height - pos.y)) &&
                    pos.y < area.yMax - 130f && pos.y > area.yMin + 56f)
                {
                    if (pos.x <= area.center.x && dedoMover23 < 0)
                    { dedoMover23 = id; inicioMover23 = pos; }
                    else if (pos.x > area.center.x && dedoOlhar23 < 0) dedoOlhar23 = id;
                }
                if (id == dedoMover23)
                { moveVivo = true; direcao += Vector2.ClampMagnitude((pos - inicioMover23) / 68f, 1f); }
                if (id == dedoOlhar23)
                {
                    olhaVivo = true;
                    olhar += dedo.delta.ReadValue() * .18f;
                    // Um segundo dedo do lado do olhar sobe/desce sem mexer na mira.
                }
                else if (id != dedoMover23 && dedoOlhar23 >= 0 && pos.x > area.center.x)
                    altura += Mathf.Clamp(dedo.delta.ReadValue().y * .10f, -1f, 1f);
            }
            if (!moveVivo) dedoMover23 = -1;
            if (!olhaVivo) dedoOlhar23 = -1;
        }

        private static Rect BotaoAbrirDiretor23(Rect area) =>
            new(area.xMax - 138f, Screen.height - area.yMax + 12f, 126f, 40f);

        private static Rect BotaoDiretor23(Rect p, int i)
        {
            float w = (p.width - 21f) / 3f;
            return new Rect(p.x + 6f + i % 3 * w, p.y + 25f + i / 3 * 38f, w - 3f, 34f);
        }

        private static Rect FaixaFoto23(Rect area)
        {
            float largura = Mathf.Min(448f, Mathf.Max(0f, area.width - 24f));
            return new Rect(area.center.x - largura * .5f,
                Screen.height - area.yMin - 48f, largura, 38f);
        }

        private static int BotoesDaFaixaFoto23(Rect faixa) => faixa.width >= 230f ? 5 : 4;

        private static int ComandoDaFaixaFoto23(int indice, int botoes) =>
            botoes == 4 && indice == 3 ? 4 : indice;

        private static Rect BotaoDaFaixaFoto23(Rect faixa, int indice)
        {
            float largura = faixa.width / BotoesDaFaixaFoto23(faixa);
            return new Rect(faixa.x + largura * indice, faixa.y, Mathf.Max(0, largura - 4f), faixa.height);
        }

        private static int AcaoNaFaixaFoto23(Rect area, Vector2 pos)
        {
            Rect faixa = FaixaFoto23(area);
            if (area.height < 180f || faixa.width < 184f || !faixa.Contains(pos)) return -1;
            int botoes = BotoesDaFaixaFoto23(faixa);
            for (int i = 0; i < botoes; i++)
                if (BotaoDaFaixaFoto23(faixa, i).Contains(pos)) return ComandoDaFaixaFoto23(i, botoes);
            return -1;
        }

        private bool ExecutarAcaoFotoToque23(int indice)
        {
            if (!photoActive || diretor23 || lunetaAtiva || passeioNaRoda || photoFramePending ||
                !IsSinglePlayer || aplicativoSuspenso || pausedForFocus || !Application.isFocused)
                return false;
            switch (indice)
            {
                case 0:
                    if (photoOrbit)
                        AvisarCaptura(L("Exit orbit to pick a new subject.", "Saia da órbita para escolher outro alvo."));
                    else
                    {
                        Transform view = followCamera.transform;
                        PickPhotoSubject(view.position, view.rotation);
                    }
                    break;
                case 1: photoGrid = !photoGrid; break;
                case 2: IniciarCapturaDiretor23(); break;
                case 3:
                    Quaternion rotacao = followCamera.transform.rotation;
                    AlternarOrbitaDaFoto(ref rotacao);
                    break;
                case 4: EndPhotoMode(); break;
                default: return false;
            }
            return true;
        }

        private bool ProcessarBotoesDiretorToque23()
        {
            if (!CostaTouch.Available || Touchscreen.current == null || photoFramePending) return false;
            Rect area = Screen.safeArea;
            Rect painel = PainelDiretor23(area);
            foreach (var dedo in Touchscreen.current.touches)
            {
                if (!dedo.press.wasPressedThisFrame) continue;
                Vector2 pos = CostaTouch.ScreenPoint(dedo.position.ReadValue());
                if (!diretor23)
                {
                    if (BotaoAbrirDiretor23(area).Contains(pos))
                    {
                        AlternarDiretor23();
                        return true;
                    }
                    if (ExecutarAcaoFotoToque23(AcaoNaFaixaFoto23(area, pos))) return true;
                    continue;
                }
                for (int i = 0; i < 6; i++)
                {
                    if (!BotaoDiretor23(painel, i).Contains(pos)) continue;
                    AcaoDiretor23(i, toque: true);
                    return true;
                }
            }
            return false;
        }

        private void AcaoDiretor23(int i, bool toque)
        {
            switch (i)
            {
                case 0: MarcarDiretor23(); break;
                case 1: roteiroDiretor23.Remover(); break;
                case 2: RodarDiretor23(); break;
                case 3: CiclarLenteDiretor23(); break;
                case 4: if (toque) IniciarCapturaDiretor23(); else AjustarTempoDiretor23(1f); break;
                case 5: if (toque) EndPhotoMode(); else AjustarTempoDiretor23(-1f); break;
            }
        }

        private void DesenharDiretor23()
        {
            if (photoFramePending) return;
            Rect area = Screen.safeArea;
            if (CostaTouch.Available && !diretor23)
            {
                GUI.Box(BotaoAbrirDiretor23(area), L("Director", "Diretor"));
                Rect faixa = FaixaFoto23(area);
                int botoes = BotoesDaFaixaFoto23(faixa);
                if (area.height >= 180f && faixa.width >= 184f)
                    for (int i = 0; i < botoes; i++)
                        GUI.Box(BotaoDaFaixaFoto23(faixa, i), ComandoDaFaixaFoto23(i, botoes) switch
                        {
                            0 => L("Focus", "Foco"),
                            1 => L("Grid", "Grade"),
                            2 => L("Shot", "Foto"),
                            3 => L("Orbit", "Órbita"),
                            _ => L("Exit", "Sair")
                        });
                return;
            }
            if (!diretor23) return;
            Rect p = PainelDiretor23(area);
            int tomada = roteiroDiretor23.Rodando ? roteiroDiretor23.Trecho + 1 : 0;
            int total = roteiroDiretor23.Total;
            string estado = tomada != 0 ? $" · {tomada}/{total - 1}" : "";
            GUI.Box(p, L($"DIRECTOR  ·  {total}/8  ·  {duracaoDiretor23:0}s per shot{estado}",
                          $"DIRETOR  ·  {total}/8  ·  {duracaoDiretor23:0}s por tomada{estado}"));
            bool toque = CostaTouch.Available;
            for (int i = 0; i < 6; i++)
            {
                string nome = i switch
                {
                    0 => toque ? L("Mark", "Marcar") : L("1 Mark", "1 Marcar"),
                    1 => toque ? L("Undo", "Desfazer") : L("2 Undo", "2 Desfazer"),
                    2 => roteiroDiretor23.Rodando ? L("Stop", "Parar") : toque ? L("Preview", "Prévia") : L("3 Preview", "3 Prévia"),
                    3 => toque ? L("Lens", "Lente") : L("4 Lens", "4 Lente"),
                    4 => toque ? L("Photo", "Foto") : "5 +1s",
                    _ => toque ? L("Exit", "Sair") : "6 −1s"
                };
                Rect b = BotaoDiretor23(p, i);
                if (toque) GUI.Box(b, nome);
                else if (GUI.Button(b, nome)) AcaoDiretor23(i, toque: false);
            }
            if (toque)
                GUI.Label(new Rect(p.x + 6f, p.yMax - 23f, p.width - 12f, 22f),
                    L("Left: fly · Right: look · 2 fingers: height", "Esquerda: voar · Direita: olhar · 2 dedos: altura"));
            else
                GUI.Label(new Rect(area.x + 12f, p.yMax, Mathf.Min(area.width - 24f, 640f), 24f),
                    L("Tab: cursor · F6: close · LB+RB + X/A/Y/B", "Tab: cursor · F6: fechar · LB+RB + X/A/Y/B"));
        }
    }
}
