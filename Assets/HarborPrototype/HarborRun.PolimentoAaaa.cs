using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Integração em gameplay dos sistemas AAAA (Etapas B e C):
    // - Pool 3D fixo de Memória da Cidade (fita zebrada amarelo/preto + perícia)
    // - Vida Noturna & Cultura de Rua (encontro de tuning / comboio de motos / paredão)
    // - IK Procedural, Desgaste Veicular (MaterialPropertyBlock), Micro-Física Zero-GC
    // - Áudio Espacial DSP (reverb por zona/túnel, Doppler, rádio vazando, estalos térmicos)
    // - Câmera Cinematográfica sob demanda (V) cedendo controle no input
    // - Balística Tátil por altura/lateral do RaycastHit (sem colliders extras)
    // - Tour automático real de Benchmark Visual (~24s) restaurando estado ao final/cancelar
    public sealed partial class HarborRun
    {
        private readonly CostaMemoriaCidade memoriaCidadeMundo = new();
        private CostaMicroFisicaMundo microFisicaMundo;
        private CostaIkProcedural ikProtagonista;
        private CostaDesgasteVeicular desgasteCarroAtual;
        private CostaNoiteViral noiteViralMundo;
        private CostaCulturaDeRua culturaRuaMundo;
        private CostaCameraCinematicaAaaa cameraCinemaAaaa;
        private CostaBenchmarkVisual tourBenchmarkVisual;

        private readonly GameObject[] cenasCrimePool = new GameObject[2];
        private Material matFitaCenaCrime;
        private MaterialPropertyBlock blocoSujeiraVeiculo;
        private float proximoEstaloMotor;
        private float proximoRangidoCaco;
        private float anguloOrbitaCinema;
        private float temperaturaMotor01;
        private float proximoAvaliarTuning;
        private int marchaHapticaAnterior;
        private float vSeguradoPor;
        private bool vAlternouCinema;
        private bool vToqueCurtoPendente;
        private bool benchHookVinculado;
        private bool benchTourAtivo;
        private float benchTourInicio;
        private int benchEtapaAnterior = -1;
        private Vector3 benchPosOriginal;
        private float benchYawOriginal;
        private float benchHoraOriginal;
        private bool benchEscuroOriginal;

        internal float EyeAdaptationEv { get; private set; }
        internal PerfilReverbUrbano PerfilReverbAtual { get; private set; }
        internal float GanhoRadioExternoAtual { get; private set; } = 1f;
        internal bool CameraCinemaAaaaAtiva => cameraCinemaAaaa.ModoCinemaAtivo;
        internal bool TourBenchmarkVisualAtivo => benchTourAtivo;

        private static readonly (Vector3 Pos, float Yaw, float Hora, bool Chuva, string Nome)[] CenasBenchmark =
        {
            (new Vector3(0f, 1f, 65f), 0f, 12.5f, false, "Orla Dia"),
            (new Vector3(-18f, 1f, 240f), 30f, 17.8f, false, "Vértice Crepúsculo"),
            (new Vector3(-52f, 1f, 390f), -25f, 22.0f, true, "Costa Rosa Chuva/Noite"),
            (new Vector3(-25f, 1f, 155f), 10f, 14.0f, false, "Túnel Eye Adaptation"),
        };

        internal void RegistrarCacoVidroMundo(Vector3 ponto)
        {
            GarantirMicroFisica();
            microFisicaMundo.RegistrarCaco(ponto.x, ponto.z);
        }

        private void GarantirMicroFisica()
        {
            microFisicaMundo ??= new CostaMicroFisicaMundo(Application.isMobilePlatform);
            blocoSujeiraVeiculo ??= new MaterialPropertyBlock();
        }

        internal void RegistrarCrimeMemoriaCidade(int siteIndex, string bairro, string descricaoCarro,
            bool lojaAssaltada, Vector3? pontoOcorrencia = null)
        {
            if (session?.Online == true && !session.Hosting) return;
            memoriaCidadeMundo.RegistrarCrime(siteIndex, bairro, descricaoCarro, Time.time, lojaAssaltada);
            if (lojaAssaltada)
                robberies?.InterditarTemporariamente(siteIndex, bairro, descricaoCarro);
            string manchete = memoriaCidadeMundo.UltimaManchete(Time.time, CostaText.Portuguese);
            if (!string.IsNullOrEmpty(manchete))
                radio?.PublicarMancheteMemoria(manchete);
            if (pontoOcorrencia.HasValue)
                AtivarCenaCrime3D(pontoOcorrencia.Value);
        }

        private void AtivarCenaCrime3D(Vector3 pos)
        {
            int limite = Application.isMobilePlatform ? 1 : cenasCrimePool.Length;
            int slot = Mathf.Abs(Mathf.RoundToInt(Time.time)) % limite;
            if (cenasCrimePool[slot] == null)
            {
                var root = new GameObject($"CenaCrime_{slot}");
                root.transform.SetParent(transform, false);
                if (matFitaCenaCrime == null)
                {
                    Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
                    if (sh != null)
                    {
                        matFitaCenaCrime = new Material(sh);
                        matFitaCenaCrime.color = new Color(0.98f, 0.82f, 0.08f);
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    var poste = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    poste.transform.SetParent(root.transform, false);
                    poste.transform.localPosition = new Vector3(side * 2.2f, 0.6f, 0f);
                    poste.transform.localScale = new Vector3(0.08f, 0.6f, 0.08f);
                    var col = poste.GetComponent<Collider>(); if (col != null) Destroy(col);
                }
                var fita = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fita.name = "FitaZebrada";
                fita.transform.SetParent(root.transform, false);
                fita.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                fita.transform.localScale = new Vector3(4.5f, 0.10f, 0.04f);
                var fcol = fita.GetComponent<Collider>(); if (fcol != null) Destroy(fcol);
                if (matFitaCenaCrime != null)
                    fita.GetComponent<Renderer>().sharedMaterial = matFitaCenaCrime;
                cenasCrimePool[slot] = root;
            }
            cenasCrimePool[slot].transform.position = pos;
            cenasCrimePool[slot].SetActive(true);
        }

        internal static (float MultiplicadorDano, ReacaoAcerto Reacao) AvaliarZonaPorHit(
            Vector3 hitPos, Vector3 npcRoot, bool comColete)
        {
            float relY = hitPos.y - npcRoot.y;
            ZonaAcerto zona = relY >= 1.52f ? ZonaAcerto.Cabeca
                : relY >= 0.92f ? (comColete ? ZonaAcerto.TroncoColete : ZonaAcerto.Tronco)
                : relY >= 0.55f ? ZonaAcerto.Braco
                : ZonaAcerto.Perna;
            return CostaBalisticaTatil.AvaliarAcerto(zona, comColete);
        }

        private void AtualizarPolimentoAaaa(float dt)
        {
            if (!worldReady) return;
            GarantirMicroFisica();
            if (!benchHookVinculado && menu != null)
            {
                benchHookVinculado = true;
                menu.AoIniciarBenchmarkVisual = IniciarTourBenchmarkVisual;
            }

            var kb = Keyboard.current;
            if (kb != null && !inMenu && overlay == FieldOverlay.None && !chatOpen)
            {
                if (kb.vKey.isPressed)
                {
                    vSeguradoPor += Time.unscaledDeltaTime;
                    if (!vAlternouCinema && vSeguradoPor > 0.30f)
                    {
                        vAlternouCinema = true;
                        cameraCinemaAaaa.AlternarModoCinema(menu?.ReduzirMovimento == true);
                        ShowWorldNotice(cameraCinemaAaaa.ModoCinemaAtivo
                            ? L("Cinematic camera ON (move to release)", "Câmera cinema LIGADA (mova para liberar)")
                            : L("Cinematic camera OFF", "Câmera cinema DESLIGADA"));
                    }
                }
                else
                {
                    if (vSeguradoPor > 0f && !vAlternouCinema)
                        vToqueCurtoPendente = true;
                    vSeguradoPor = 0f;
                    vAlternouCinema = false;
                }
            }
            else
            {
                vSeguradoPor = 0f;
                vAlternouCinema = false;
                vToqueCurtoPendente = false;
            }
            if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f)
                cameraCinemaAaaa.ProcessarInputCamera(true);
            Gamepad padP1 = P1VinculadoLocal
                ? (VinculoLocalUsaTeclado ? null : ControleVinculadoLocal)
                : promptGamepad ?? Gamepad.current;
            if (padP1 != null && padP1.rightStick.ReadValue().sqrMagnitude > 0.04f)
                cameraCinemaAaaa.ProcessarInputCamera(true);
            cameraCinemaAaaa.Atualizar(transitions?.TransicaoZeroCorteAtiva == true, npcSocialAlvo != null,
                menu?.ReduzirMovimento == true, dt);
            if (cameraCinemaAaaa.ModoCinemaAtivo)
                anguloOrbitaCinema = Mathf.Repeat(anguloOrbitaCinema + dt * 14f, 360f);

            // IK Procedural protagonista
            float volante = car != null ? MovementInput().x * 95f : 0f;
            float curvatura = car == null ? MovementInput().x : 0f;
            float alvoOlharYaw = car == null && playerModel != null
                ? Mathf.DeltaAngle(playerModel.eulerAngles.y, yaw) : 0f;
            float pisoEsq = 0f, pisoDir = 0f;
            if (car == null && !Application.isMobilePlatform && playerBody?.LeftFoot != null && playerBody.RightFoot != null)
            {
                if (Physics.Raycast(playerBody.LeftFoot.position + Vector3.up * 0.35f, Vector3.down, out RaycastHit he, 0.7f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    pisoEsq = Mathf.Clamp(he.point.y - player.transform.position.y, -0.25f, 0.25f);
                if (Physics.Raycast(playerBody.RightFoot.position + Vector3.up * 0.35f, Vector3.down, out RaycastHit hd, 0.7f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    pisoDir = Mathf.Clamp(hd.point.y - player.transform.position.y, -0.25f, 0.25f);
            }
            ikProtagonista.Atualizar(true, pisoEsq, pisoDir, curvatura, volante, alvoOlharYaw, pitch, dt);
            if (playerBody != null) playerBody.AvancarRecuperacao(dt);

            // Desgaste & sujeira progressiva + estalos térmicos do motor
            if (car != null)
            {
                float vel = Mathf.Abs(car.SignedSpeed);
                if (worldWeather.Rain > 0.45f)
                    desgasteCarroAtual.Lavar(worldWeather.Rain, dt);
                else if (player.transform.position.x > 48f)
                    desgasteCarroAtual.AcumularPiso(TipoSujeiraPiso.Areia, vel, dt);
                else if (worldWeather.Wet > 0.25f)
                    desgasteCarroAtual.AcumularPiso(TipoSujeiraPiso.Respingo, vel, dt);

                temperaturaMotor01 = Mathf.Clamp01(temperaturaMotor01 + (vel > 4f ? 0.08f : -0.02f) * dt);
                float saude01 = car.Wrecked ? 0.05f : (car.TireMask != 0 ? 0.45f : 1f);
                desgasteCarroAtual.AtualizarEstrutura(saude01, vel, car.TireMask != 0, dt);
                AplicarSujeiraNoVeiculo(car);
                car.AplicarDetalhesMecanicosVisuais(effects);

                if (vel < 0.8f && CostaAudioEspacialAaaa.EstaloTermicoMotor(temperaturaMotor01, ref proximoEstaloMotor, Time.time))
                    effects?.PlayAt(CostaEffects.Cue.MetalHit, car.Root.position + Vector3.up * 0.6f, 0.14f);

                int marchaAtual = vel < 5f ? 0 : vel < 12f ? 1 : vel < 20f ? 2 : 3;
                if (marchaAtual != marchaHapticaAnterior && marchaAtual > 0 &&
                    !inMenu && !pausedForFocus && overlay == FieldOverlay.None && menu.GanhoVibracaoMotor > 0f)
                    haptics?.Play(CostaHaptics.Cue.GearShift, 0.2f * menu.GanhoVibracaoMotor);
                marchaHapticaAnterior = marchaAtual;
            }
            else
            {
                marchaHapticaAnterior = 0;
            }

            // Micro-física: gotejamento e cacos
            microFisicaMundo.AvancarGotejamento(dt);
            if (car == null && groundVelocity.sqrMagnitude > 0.25f && Time.unscaledTime >= proximoRangidoCaco &&
                microFisicaMundo.RangidoAoPassar(player.transform.position.x, player.transform.position.z))
            {
                proximoRangidoCaco = Time.unscaledTime + 0.55f;
                effects?.PlayAt(CostaEffects.Cue.Glass, player.transform.position, 0.14f);
                if (!inMenu && !pausedForFocus && overlay == FieldOverlay.None &&
                    menu.VibracaoAderencia && menu.GanhoVibracaoPiso > 0f)
                    haptics?.Play(CostaHaptics.Cue.GlassCrunch, 0.22f * menu.GanhoVibracaoPiso);
            }

            // Áudio espacial por zona + vazamento do rádio
            int regiao = CostaCity.RegionAt(player.transform.position);
            PerfilReverbAtual = regiao == 1 ? PerfilReverbUrbano.VerticeCorredor
                : regiao == 4 ? PerfilReverbUrbano.SantaLuzPraia
                : PerfilReverbUrbano.Interior;
            bool portaOuVidroAberto = car != null && (car.GlassMask != 0 || vehicleMotion?.Active == true);
            GanhoRadioExternoAtual = CostaAudioMix.GanhoRadioExterno(car != null, portaAberta: portaOuVidroAberto, 3.5f);

            // Vida Noturna & Cultura de Rua
            float hora = InteriorHour;
            noiteViralMundo.AtualizarBoate(hora, false, 18f);
            culturaRuaMundo.AtualizarOrla(hora, regiao == 4);
            if (car != null && culturaRuaMundo.ComboioMotosAtivo && Time.unscaledTime >= proximoAvaliarTuning)
            {
                proximoAvaliarTuning = Time.unscaledTime + 12f;
                int score = culturaRuaMundo.AvaliarTuning(2, 2, 2, 2, 2);
                if (score >= 220)
                    CostaBodyStats.AddRespect(jobs?.Account?.bodyStats, 1);
            }

            // Eye adaptation suave em túneis/interiores/abrigos reais
            bool emTunelOuInterior = exposicaoDeReferencia > 0.05f ||
                (atmosphere != null && atmosphere.AbrigoDaChuva > 0.5f);
            EyeAdaptationEv = CostaFotografia.AdaptacaoOcularSuave(EyeAdaptationEv, emTunelOuInterior, dt);

            AtualizarTourBenchmarkVisual(kb);
        }

        private void AplicarSujeiraNoVeiculo(CostaVehicle v)
        {
            if (v == null) return;
            v.AplicarSujeiraPiso(desgasteCarroAtual.Sujeira, blocoSujeiraVeiculo);
        }

        internal bool TryObterOverrideBenchmarkVisual(out float horaBench, out bool chuvaBench)
        {
            if (benchTourAtivo && benchEtapaAnterior >= 0 && benchEtapaAnterior < CenasBenchmark.Length)
            {
                var cena = CenasBenchmark[benchEtapaAnterior];
                horaBench = cena.Hora;
                chuvaBench = cena.Chuva;
                return true;
            }
            horaBench = 0f;
            chuvaBench = false;
            return false;
        }

        internal void IniciarTourBenchmarkVisual()
        {
            if (benchTourAtivo || player == null) return;
            if (session?.Online == true || session?.Hosting == true)
            {
                ShowWorldNotice(L("Visual Benchmark runs in solo mode only.", "Benchmark visual funciona apenas no modo solo."));
                return;
            }
            benchTourAtivo = true;
            benchTourInicio = Time.unscaledTime;
            benchEtapaAnterior = -1;
            benchPosOriginal = player.transform.position;
            benchYawOriginal = yaw;
            benchHoraOriginal = InteriorHour;
            benchEscuroOriginal = false;
            tourBenchmarkVisual.Iniciar();
            ShowWorldNotice(L("Visual Benchmark started (Esc / B to cancel)", "Benchmark visual iniciado (Esc / B para cancelar)"));
        }

        private void AtualizarTourBenchmarkVisual(Keyboard kb)
        {
            if (!benchTourAtivo) return;
            Gamepad padBench = promptGamepad ?? Gamepad.current;
            bool cancelarPad = padBench?.buttonEast.wasPressedThisFrame == true;
            if (kb?.escapeKey.wasPressedThisFrame == true || cancelarPad)
            {
                FinalizarTourBenchmarkVisual(cancelado: true);
                return;
            }
            float decorrido = Time.unscaledTime - benchTourInicio;
            int etapa = Mathf.FloorToInt(decorrido / 6f);
            if (etapa >= CenasBenchmark.Length)
            {
                FinalizarTourBenchmarkVisual(cancelado: false);
                return;
            }
            if (etapa != benchEtapaAnterior)
            {
                benchEtapaAnterior = etapa;
                var cena = CenasBenchmark[etapa];
                player.transform.position = cena.Pos;
                yaw = cena.Yaw;
                ShowWorldNotice(L($"Benchmark {etapa + 1}/4 · {cena.Nome}", $"Benchmark {etapa + 1}/4 · {cena.Nome}"));
            }
        }

        private void FinalizarTourBenchmarkVisual(bool cancelado)
        {
            benchTourAtivo = false;
            benchEtapaAnterior = -1;
            tourBenchmarkVisual.Cancelar();
            if (player != null)
            {
                player.transform.position = benchPosOriginal;
                yaw = benchYawOriginal;
            }
            ShowWorldNotice(cancelado
                ? L("Visual Benchmark cancelled — state restored.", "Benchmark visual cancelado — estado restaurado.")
                : L("Visual Benchmark finished — state restored.", "Benchmark visual concluído — estado restaurado."));
        }

        internal bool TryConsumirToqueCurtoV()
        {
            if (!vToqueCurtoPendente) return false;
            vToqueCurtoPendente = false;
            return true;
        }

        private void LiberarPolimentoAaaa()
        {
            for (int i = 0; i < cenasCrimePool.Length; i++)
            {
                if (cenasCrimePool[i] != null)
                {
                    Destroy(cenasCrimePool[i]);
                    cenasCrimePool[i] = null;
                }
            }
            if (matFitaCenaCrime != null)
            {
                Destroy(matFitaCenaCrime);
                matFitaCenaCrime = null;
            }
        }
    }
}
