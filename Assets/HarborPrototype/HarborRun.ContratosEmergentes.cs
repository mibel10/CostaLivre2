using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    // Integração em gameplay e cenas 3D leves (zero-GC, mobile-safe) para:
    // 1) Quadro físico de contratos no cais do Porto/Orla + Zona de Entrega Portuária
    // 2) Caça a Recompensas / Fugitivos (captura viva 100%+20% vs neutralizado 60%)
    // 3) Exportação Portuária de Carros Raros (integridade, bônus Impecável >= 90%, combo)
    // 4) Encontros de Rua 2.0 (pool reutilizável de até 2 NPCs + 2 props/carros leves + 2 escolhas)
    // 5) Sincronização autoritativa com CostaSession (Protocolo 63).
    public sealed partial class HarborRun
    {
        private CostaCacaRecompensasCore cacaSolo;
        private CostaExportacaoPortuariaCore exportacaoSolo;
        private CostaContratosHudCache contratosHudCache;
        private int sementeContratosSolo = 7;

        private bool painelContratosAberto;
        private int focoPainelContratos;
        private bool pertoQuadroContratos;
        private bool pertoFugitivoCaptura;
        private bool pertoEncontro2;
        private bool alertaProcuraExportacaoDado;
        private int ultimoSeqEncontroAnunciado;
        private int ultimoSeqContratoAnunciado;

        // Pool 3D fixo (criado sob demanda, destruído em LiberarContratosEmergentes).
        private GameObject quadroContratos3D;
        private GameObject caisEntregaBeacon3D;
        private Light luzQuadroContratos;
        private Light luzCaisEntrega;
        private Material matQuadroContratos;
        private Material matBeaconCais;
        private Material matBeaconEncontro;

        private HarborCharacter fugitivoCorpo3D;
        private int fugitivoVidaSolo = 100;
        private float fugitivoTiroEm;

        private CostaVehicle carroExportacao3D;
        private int carroExportacaoAlvoId = -1;
        private bool entrouNoCarroExportacao;

        private readonly HarborCharacter[] encontroNpcs3D = new HarborCharacter[2];
        private GameObject encontroBeacon3D;
        private GameObject encontroProp3D;
        private bool poolEncontroCriado;

        // Estado pré-cacheados para HarborHud (zero-GC)
        private string faixaContratoHud;
        private float progressoContratoHud = -1f;
        private bool destaqueContratoHud;

        private bool ContratosPermitidosAgora =>
            worldReady && !CenaLocalIsolada && !UsandoPlanoSolo && !AberturaAtiva &&
            session?.UsesChaosRounds != true && !deathScreen.BlocksGameplay && prisao?.Ativa != true;

        private bool TemContratoEmergenteAtivo
        {
            get
            {
                if (session?.Online == true)
                    return session.MundoVivoAtual is { tipoContrato: > 0 };
                return cacaSolo.Ativo || exportacaoSolo.Ativo;
            }
        }

        internal void AbrirContratosEmergentes()
        {
            if (!ContratosPermitidosAgora) return;
            if (inMenu) ResumeRun();
            painelContratosAberto = true;
            focoPainelContratos = 0;
        }

        private void FecharPainelContratos()
        {
            painelContratosAberto = false;
        }

        internal void IniciarContratoEmergente(TipoContratoEmergente tipo)
        {
            if (!ContratosPermitidosAgora || tipo == TipoContratoEmergente.Nenhum) return;
            painelContratosAberto = false;
            if (session?.Online == true)
            {
                session.PedirIniciarContrato(tipo);
                ShowWorldNotice(tipo == TipoContratoEmergente.CacaRecompensas
                    ? L("Requesting bounty contract...", "Solicitando contrato de recompensa...")
                    : L("Requesting port export contract...", "Solicitando contrato de exportação..."));
                return;
            }
            if (cacaSolo.Ativo || exportacaoSolo.Ativo)
            {
                ShowWorldNotice(L("Finish your active contract first", "Conclua o contrato ativo primeiro"));
                return;
            }

            sementeContratosSolo = unchecked(sementeContratosSolo * 1664525 + 1013904223);
            if (tipo == TipoContratoEmergente.CacaRecompensas)
            {
                if (cacaSolo.Iniciar(sementeContratosSolo, Time.time))
                {
                    fugitivoVidaSolo = 100;
                    fugitivoTiroEm = Time.time + 2f;
                    var f = cacaSolo.Ficha;
                    string reg = CostaContratosEmergentesRegras.NomeRegiao(f.Regiao, Portuguese);
                    string msg = L($"Bounty active: {f.Nome(false)} in {reg}",
                        $"Recompensa ativa: {f.Nome(true)} em {reg}");
                    ShowWorldNotice(msg);
                    radio?.PublicarMancheteMemoria(msg);
                    effects?.Play(Cue.Alert, 0.35f);
                }
            }
            else if (tipo == TipoContratoEmergente.ExportacaoPortuaria)
            {
                var save = CostaContratosSave.Normalizar(jobs?.Account?.contratosEmergentes);
                if (exportacaoSolo.Iniciar(sementeContratosSolo, save.listaExportacaoMascara,
                    save.sequenciaExportacao, Time.time))
                {
                    alertaProcuraExportacaoDado = false;
                    entrouNoCarroExportacao = false;
                    var f = exportacaoSolo.Ficha;
                    string reg = CostaContratosEmergentesRegras.NomeRegiao(f.Regiao, Portuguese);
                    string msg = L($"Port Export: Find {f.Nome(false)} in {reg}",
                        $"Exportação: Busque {f.Nome(true)} em {reg}");
                    ShowWorldNotice(msg);
                    radio?.PublicarMancheteMemoria(msg);
                    effects?.Play(Cue.Alert, 0.35f);
                }
            }
        }

        private void CancelarContratoEmergenteAtivo()
        {
            if (session?.Online == true)
            {
                painelContratosAberto = false;
                return;
            }
            if (cacaSolo.Ativo)
            {
                cacaSolo.Cancelar(Time.time);
                OcultarFugitivo3D();
                ShowWorldNotice(L("Bounty contract cancelled", "Contrato de recompensa cancelado"));
            }
            else if (exportacaoSolo.Ativo)
            {
                exportacaoSolo.Falhar(Time.time);
                if (jobs?.Account != null)
                    CostaContratosSave.ZerarSequenciaExportacao(ref jobs.Account.contratosEmergentes);
                LimparCarroExportacao3D();
                ShowWorldNotice(L("Export cancelled (combo reset)", "Exportação cancelada (combo zerado)"));
            }
            painelContratosAberto = false;
        }

        private Material CriarMaterialContrato(Color cor)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color")
                ?? Shader.Find("Sprites/Default");
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
            if (m.HasProperty("_Color")) m.SetColor("_Color", cor);
            return m;
        }

        private void GarantirEstruturasPorto3D()
        {
            if (quadroContratos3D != null || harbor == null) return;
            matQuadroContratos = CriarMaterialContrato(new Color(0.12f, 0.72f, 0.80f, 1f));
            matBeaconCais = CriarMaterialContrato(new Color(0.95f, 0.74f, 0.22f, 0.85f));
            matBeaconEncontro = CriarMaterialContrato(new Color(0.32f, 0.68f, 1f, 0.85f));

            // Quadro físico no cais/orla de Santa Luz
            quadroContratos3D = new GameObject("QuadroContratosPorto");
            quadroContratos3D.transform.SetParent(transform, false);
            quadroContratos3D.transform.position = new Vector3(
                CostaContratosEmergentesRegras.QuadroX, 0f, CostaContratosEmergentesRegras.QuadroZ);

            var poste = GameObject.CreatePrimitive(PrimitiveType.Cube);
            poste.transform.SetParent(quadroContratos3D.transform, false);
            poste.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            poste.transform.localScale = new Vector3(0.22f, 2.3f, 0.22f);
            poste.GetComponent<Renderer>().sharedMaterial = matQuadroContratos;

            var placa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            placa.transform.SetParent(quadroContratos3D.transform, false);
            placa.transform.localPosition = new Vector3(0f, 1.65f, 0.14f);
            placa.transform.localScale = new Vector3(1.8f, 1.05f, 0.12f);
            placa.GetComponent<Renderer>().sharedMaterial = matQuadroContratos;
            Object.Destroy(placa.GetComponent<Collider>());

            // Zona iluminada de entrega portuária
            caisEntregaBeacon3D = new GameObject("ZonaEntregaExportacaoPorto");
            caisEntregaBeacon3D.transform.SetParent(transform, false);
            caisEntregaBeacon3D.transform.position = new Vector3(
                CostaContratosEmergentesRegras.CaisEntregaX, 0.08f, CostaContratosEmergentesRegras.CaisEntregaZ);
            var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disco.transform.SetParent(caisEntregaBeacon3D.transform, false);
            disco.transform.localScale = new Vector3(CostaContratosEmergentesRegras.RaioCaisEntrega * 1.4f, 0.05f,
                CostaContratosEmergentesRegras.RaioCaisEntrega * 1.4f);
            disco.GetComponent<Renderer>().sharedMaterial = matBeaconCais;
            Object.Destroy(disco.GetComponent<Collider>());
            caisEntregaBeacon3D.SetActive(false);

            // Luzes pontuais apenas em PC/Xbox (perfil leve no Android)
            if (!Application.isMobilePlatform)
            {
                var lq = new GameObject("LuzQuadroContratos");
                lq.transform.SetParent(quadroContratos3D.transform, false);
                lq.transform.localPosition = new Vector3(0f, 2.6f, 0.7f);
                luzQuadroContratos = lq.AddComponent<Light>();
                luzQuadroContratos.type = LightType.Point;
                luzQuadroContratos.range = 7f;
                luzQuadroContratos.intensity = 1.6f;
                luzQuadroContratos.color = new Color(0.28f, 0.88f, 0.94f);

                var lc = new GameObject("LuzCaisEntrega");
                lc.transform.SetParent(caisEntregaBeacon3D.transform, false);
                lc.transform.localPosition = new Vector3(0f, 3.2f, 0f);
                luzCaisEntrega = lc.AddComponent<Light>();
                luzCaisEntrega.type = LightType.Point;
                luzCaisEntrega.range = 14f;
                luzCaisEntrega.intensity = 2.2f;
                luzCaisEntrega.color = new Color(0.98f, 0.78f, 0.28f);
            }
        }

        private void GarantirPoolEncontro3D()
        {
            if (poolEncontroCriado || harbor == null) return;
            poolEncontroCriado = true;
            encontroBeacon3D = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            encontroBeacon3D.name = "EncontroRua2Beacon";
            encontroBeacon3D.transform.SetParent(transform, false);
            encontroBeacon3D.transform.localScale = new Vector3(2.8f, 0.04f, 2.8f);
            encontroBeacon3D.GetComponent<Renderer>().sharedMaterial = matBeaconEncontro;
            Object.Destroy(encontroBeacon3D.GetComponent<Collider>());
            encontroBeacon3D.SetActive(false);

            encontroProp3D = GameObject.CreatePrimitive(PrimitiveType.Cube);
            encontroProp3D.name = "EncontroRua2Prop";
            encontroProp3D.transform.SetParent(transform, false);
            encontroProp3D.transform.localScale = new Vector3(1.1f, 0.75f, 0.75f);
            encontroProp3D.GetComponent<Renderer>().sharedMaterial = matBeaconCais;
            encontroProp3D.SetActive(false);

            for (int i = 0; i < 2; i++)
            {
                Color cor = i == 0 ? new Color(0.92f, 0.42f, 0.30f) : new Color(0.32f, 0.72f, 0.90f);
                encontroNpcs3D[i] = harbor.Person($"EncontroNPC_{i}", transform, Vector3.zero, cor, usarProtagonista: false);
                encontroNpcs3D[i].Root.gameObject.SetActive(false);
            }
        }

        private void GarantirFugitivo3D(Vector3 pos)
        {
            if (fugitivoCorpo3D == null && harbor != null)
                fugitivoCorpo3D = harbor.Person("FugitivoAlvo", transform, pos, new Color(0.88f, 0.22f, 0.24f), usarProtagonista: false);
            if (fugitivoCorpo3D?.Root != null)
            {
                fugitivoCorpo3D.Root.gameObject.SetActive(true);
                fugitivoCorpo3D.Root.position = pos;
            }
        }

        private void OcultarFugitivo3D()
        {
            if (fugitivoCorpo3D?.Root != null && fugitivoCorpo3D.Root.gameObject.activeSelf)
                fugitivoCorpo3D.Root.gameObject.SetActive(false);
        }

        private void LimparCarroExportacao3D()
        {
            if (carroExportacao3D != null && car != carroExportacao3D)
            {
                if (carroExportacao3D.Root != null)
                    Destroy(carroExportacao3D.Root.gameObject);
            }
            carroExportacao3D = null;
            carroExportacaoAlvoId = -1;
            entrouNoCarroExportacao = false;
        }

        private void AtualizarContratosEmergentes(float dt)
        {
            faixaContratoHud = null;
            progressoContratoHud = -1f;
            destaqueContratoHud = false;
            pertoQuadroContratos = false;
            pertoFugitivoCaptura = false;
            pertoEncontro2 = false;

            if (!worldReady || player == null)
            {
                if (cityMap != null)
                {
                    cityMap.BountyTargetPoint = null;
                    cityMap.ExportVehiclePoint = null;
                    cityMap.ExportDockPoint = null;
                    cityMap.StreetEncounterPoint = null;
                }
                return;
            }

            bool permitido = ContratosPermitidosAgora;
            if (!permitido)
            {
                painelContratosAberto = false;
                if (cityMap != null)
                {
                    cityMap.BountyTargetPoint = null;
                    cityMap.ExportVehiclePoint = null;
                    cityMap.ExportDockPoint = null;
                    cityMap.StreetEncounterPoint = null;
                }
                if (caisEntregaBeacon3D != null) caisEntregaBeacon3D.SetActive(false);
                if (encontroBeacon3D != null) encontroBeacon3D.SetActive(false);
                if (encontroProp3D != null) encontroProp3D.SetActive(false);
                return;
            }

            GarantirEstruturasPorto3D();
            Vector3 pPos = player.transform.position;
            bool inputLivre = !inMenu && overlay == FieldOverlay.None && !pausedForFocus &&
                !deathScreen.BlocksGameplay && !chatOpen && !painelContratosAberto;

            var kb = Keyboard.current;
            Gamepad padP1 = P1VinculadoLocal
                ? (VinculoLocalUsaTeclado ? null : ControleVinculadoLocal)
                : promptGamepad ?? Gamepad.current;
            bool apertaAcao = inputLivre && (kb?.eKey.wasPressedThisFrame == true || padP1?.buttonWest.wasPressedThisFrame == true);
            bool apertaSec = inputLivre && (kb?.gKey.wasPressedThisFrame == true || padP1?.buttonNorth.wasPressedThisFrame == true);

            // Quadro físico no Porto
            float distQuadro = CostaContratosEmergentesRegras.Distancia2D(
                pPos.x, pPos.z, CostaContratosEmergentesRegras.QuadroX, CostaContratosEmergentesRegras.QuadroZ);
            pertoQuadroContratos = distQuadro <= CostaContratosEmergentesRegras.RaioQuadro && car == null;
            if (pertoQuadroContratos && apertaAcao)
            {
                AbrirContratosEmergentes();
                apertaAcao = false;
            }

            if (session?.Online == true)
            {
                AtualizarContratosOnline(pPos, apertaAcao, apertaSec);
                return;
            }

            streetEncounters.LimparRemoto();
            AtualizarContratosSolo(dt, pPos, apertaAcao, apertaSec);
        }

        private void AtualizarContratosOnline(Vector3 pPos, bool apertaAcao, bool apertaSec)
        {
            var q = session.MundoVivoAtual;
            streetEncounters.SincronizarRemoto(q);
            AtualizarCenaEncontro2(pPos, out pertoEncontro2);

            if (pertoEncontro2 && q != null && q.sequenciaEncontro > 0 && (apertaAcao || apertaSec))
            {
                var esc = apertaAcao ? EscolhaEncontroRua2.Ajudar : EscolhaEncontroRua2.SaqueOuConfronto;
                session.PedirEscolhaEncontro(q.sequenciaEncontro, esc);
                apertaAcao = apertaSec = false;
            }

            if (q == null)
            {
                OcultarFugitivo3D();
                if (caisEntregaBeacon3D != null) caisEntregaBeacon3D.SetActive(false);
                if (cityMap != null)
                {
                    cityMap.BountyTargetPoint = null;
                    cityMap.ExportVehiclePoint = null;
                    cityMap.ExportDockPoint = null;
                    cityMap.StreetEncounterPoint = streetEncounters.Active ? streetEncounters.ActivePoint : null;
                }
                return;
            }

            if (q.tipoContrato == (int)TipoContratoEmergente.CacaRecompensas)
            {
                Vector3 fPos = new(q.x, q.y, q.z);
                GarantirFugitivo3D(fPos);
                if (caisEntregaBeacon3D != null) caisEntregaBeacon3D.SetActive(false);
                if (ultimoSeqContratoAnunciado != q.sequenciaContrato)
                {
                    ultimoSeqContratoAnunciado = q.sequenciaContrato;
                    var f = CostaCacaRecompensasCore.Catalogo[Mathf.Clamp(q.alvoId, 0, CostaCacaRecompensasCore.Catalogo.Length - 1)];
                    string msg = L($"Bounty active: {f.Nome(false)}", $"Recompensa ativa: {f.Nome(true)}");
                    ShowWorldNotice(msg);
                    radio?.PublicarMancheteMemoria(msg);
                }
                float distFug = CostaContratosEmergentesRegras.Distancia2D(pPos.x, pPos.z, fPos.x, fPos.z);
                pertoFugitivoCaptura = distFug <= CostaContratosEmergentesRegras.RaioCapturaFugitivo;
                if (pertoFugitivoCaptura && apertaAcao)
                {
                    session.PedirAcaoContrato(q.sequenciaContrato, 1, 1f);
                    effects?.Play(Cue.Cuffs, 0.45f);
                    haptics.Play(CostaHaptics.Cue.DriveKick, 0.5f);
                }
                else if (apertaSec && distFug <= 32f)
                {
                    session.PedirAcaoContrato(q.sequenciaContrato, 2, 1f);
                    effects?.Play(Cue.Alert, 0.35f);
                }
                if (cityMap != null)
                {
                    cityMap.BountyTargetPoint = fPos;
                    cityMap.ExportVehiclePoint = null;
                    cityMap.ExportDockPoint = null;
                }
                faixaContratoHud = contratosHudCache.ObterTexto(
                    TipoContratoEmergente.CacaRecompensas, q.alvoId,
                    (EstadoFugitivo)q.estadoFugitivo, 1f, 0, Portuguese);
            }
            else if (q.tipoContrato == (int)TipoContratoEmergente.ExportacaoPortuaria)
            {
                OcultarFugitivo3D();
                Vector3 vPos = new(q.x, q.y, q.z);
                Vector3 dockPos = new(CostaContratosEmergentesRegras.CaisEntregaX, 0f,
                    CostaContratosEmergentesRegras.CaisEntregaZ);
                if (caisEntregaBeacon3D != null) caisEntregaBeacon3D.SetActive(true);
                float distCais = CostaContratosEmergentesRegras.Distancia2D(pPos.x, pPos.z, dockPos.x, dockPos.z);
                if (distCais <= CostaContratosEmergentesRegras.RaioCaisEntrega && car != null && apertaAcao)
                {
                    session.PedirAcaoContrato(q.sequenciaContrato, 3, car.IntegridadeVisual01);
                    haptics.Play(CostaHaptics.Cue.DriveKick, 0.6f);
                }
                if (cityMap != null)
                {
                    cityMap.BountyTargetPoint = null;
                    cityMap.ExportVehiclePoint = vPos;
                    cityMap.ExportDockPoint = dockPos;
                }
                float integridade = car != null ? car.IntegridadeVisual01 : q.integridade;
                faixaContratoHud = contratosHudCache.ObterTexto(
                    TipoContratoEmergente.ExportacaoPortuaria, q.alvoId,
                    EstadoFugitivo.Inativo, integridade, q.comboExportacao, Portuguese);
                progressoContratoHud = Mathf.Clamp01(integridade);
                destaqueContratoHud = integridade >= CostaExportacaoPortuariaCore.LimiarImpecavel;
            }
            else
            {
                OcultarFugitivo3D();
                if (caisEntregaBeacon3D != null) caisEntregaBeacon3D.SetActive(false);
                if (cityMap != null)
                {
                    cityMap.BountyTargetPoint = null;
                    cityMap.ExportVehiclePoint = null;
                    cityMap.ExportDockPoint = null;
                }
            }

            if (cityMap != null)
                cityMap.StreetEncounterPoint = streetEncounters.Active ? streetEncounters.ActivePoint : null;
        }

        private void AtualizarContratosSolo(float dt, Vector3 pPos, bool apertaAcao, bool apertaSec)
        {
            // Encontros de Rua 2.0
            streetEncounters.Tick(Time.time, dt, pPos, permitido: true, out string encAnnouncement);
            if (!string.IsNullOrEmpty(encAnnouncement) && streetEncounters.SequenciaAtual != ultimoSeqEncontroAnunciado)
            {
                ultimoSeqEncontroAnunciado = streetEncounters.SequenciaAtual;
                ShowWorldNotice(encAnnouncement);
                radio?.PublicarMancheteMemoria(encAnnouncement);
                effects?.Play(Cue.Alert, 0.30f);
            }
            AtualizarCenaEncontro2(pPos, out pertoEncontro2);
            if (pertoEncontro2 && (apertaAcao || apertaSec))
            {
                var esc = apertaAcao ? EscolhaEncontroRua2.Ajudar : EscolhaEncontroRua2.SaqueOuConfronto;
                if (streetEncounters.ResolverComEscolha(esc, pPos, Time.time, gravarEncontroDeRua,
                    out int premio, out int resp, out _, out int estrelas, out string encNotice))
                {
                    if (jobs?.Account != null)
                    {
                        CostaBodyStats.AddRespect(jobs.Account.bodyStats, resp);
                        CostaContratosSave.RegistrarEncontro(ref jobs.Account.contratosEmergentes);
                    }
                    if (estrelas > 0 && wantedLevel < estrelas)
                    {
                        wantedLevel = estrelas;
                        pursuit = true;
                    }
                    effects?.Play(Cue.Reward, 0.40f);
                    haptics.Play(CostaHaptics.Cue.DriveKick, 0.45f);
                    ShowWorldNotice(encNotice);
                    apertaAcao = apertaSec = false;
                }
            }

            // Caça a Recompensas solo
            if (cacaSolo.Ativo)
            {
                if (!cacaSolo.Atualizar(dt, Time.time, out bool expirou))
                {
                    OcultarFugitivo3D();
                    if (expirou)
                        ShowWorldNotice(L("Bounty target escaped!", "O fugitivo escapou!"));
                }
                else
                {
                    Vector3 fPos = new(cacaSolo.X, cacaSolo.Y, cacaSolo.Z);
                    GarantirFugitivo3D(fPos);
                    float distFug = CostaContratosEmergentesRegras.Distancia2D(pPos.x, pPos.z, fPos.x, fPos.z);
                    // Movimento simples de fuga afastando do jogador até render-se ou ser alcançado
                    if (cacaSolo.Estado != EstadoFugitivo.Rendido)
                    {
                        Vector3 afastar = fPos - pPos;
                        afastar.y = 0f;
                        if (distFug < 18f && distFug > 0.5f)
                        {
                            Vector3 dir = afastar.normalized;
                            fPos += dir * (3.1f * dt);
                            cacaSolo.AtualizarPosicao(fPos.x, 0f, fPos.z);
                            fugitivoCorpo3D.Root.position = fPos;
                            fugitivoCorpo3D.Root.rotation = Quaternion.LookRotation(dir);
                        }
                        if (distFug < 7.5f && fugitivoVidaSolo <= 60)
                            cacaSolo.MarcarRendido();
                        else if (distFug < 14f && Time.time >= fugitivoTiroEm)
                        {
                            fugitivoTiroEm = Time.time + 2.4f;
                            cacaSolo.AtualizarEstadoCombate(true);
                            effects?.PlayAt(Cue.Alert, fPos + Vector3.up * 1.4f, 0.25f);
                        }
                    }

                    pertoFugitivoCaptura = distFug <= CostaContratosEmergentesRegras.RaioCapturaFugitivo && car == null;
                    if (pertoFugitivoCaptura && apertaAcao)
                    {
                        ConcluirFugitivoSolo(vivo: true);
                    }
                    else if (apertaSec && distFug <= 28f && arsenal?.HasFirearm == true)
                    {
                        fugitivoVidaSolo -= 50;
                        effects?.PlayAt(Cue.Hurt, fPos + Vector3.up * 1.2f, 0.45f);
                        haptics.Play(CostaHaptics.Cue.HeavyStep, 0.35f);
                        if (fugitivoVidaSolo <= 0)
                            ConcluirFugitivoSolo(vivo: false);
                        else
                            ShowWorldNotice(L("Target hit! Close in [E] to capture alive",
                                "Alvo atingido! Chegue perto [E] para capturar vivo"));
                    }

                    faixaContratoHud = contratosHudCache.ObterTexto(
                        TipoContratoEmergente.CacaRecompensas, cacaSolo.AlvoId,
                        cacaSolo.Estado, 1f, 0, Portuguese);
                }
            }
            else
            {
                OcultarFugitivo3D();
            }

            // Exportação Portuária solo
            if (exportacaoSolo.Ativo)
            {
                if (!exportacaoSolo.Atualizar(dt, Time.time, out bool expirou))
                {
                    if (expirou)
                    {
                        if (jobs?.Account != null)
                            CostaContratosSave.ZerarSequenciaExportacao(ref jobs.Account.contratosEmergentes);
                        LimparCarroExportacao3D();
                        ShowWorldNotice(L("Export contract expired (combo reset)", "Exportação expirou (combo zerado)"));
                    }
                }
                else
                {
                    if (caisEntregaBeacon3D != null) caisEntregaBeacon3D.SetActive(true);
                    var ficha = exportacaoSolo.Ficha;
                    if (carroExportacao3D == null || carroExportacaoAlvoId != exportacaoSolo.AlvoId)
                    {
                        LimparCarroExportacao3D();
                        carroExportacaoAlvoId = exportacaoSolo.AlvoId;
                        Vector3 spawn = new(ficha.SpawnX, 0f, ficha.SpawnZ);
                        var estilo = (CostaVehicle.Style)Mathf.Clamp(ficha.EstiloVeiculo, 0, (int)CostaVehicle.Style.Ambulancia);
                        carroExportacao3D = new CostaVehicle(harbor, transform, spawn, 0f,
                            new Color(0.14f, 0.72f, 0.84f), style: estilo, traffic: false);
                        carroExportacao3D.Root.name = "VeiculoExportacaoPorto";
                    }
                    if (carroExportacao3D.Wrecked)
                    {
                        exportacaoSolo.Falhar(Time.time);
                        if (jobs?.Account != null)
                            CostaContratosSave.ZerarSequenciaExportacao(ref jobs.Account.contratosEmergentes);
                        LimparCarroExportacao3D();
                        ShowWorldNotice(L("Export vehicle wrecked! (combo reset)", "Carro destruído! (combo zerado)"));
                    }
                    else
                    {
                        float integridade = carroExportacao3D.IntegridadeVisual01;
                        Vector3 vPos = carroExportacao3D.Root.position;
                        exportacaoSolo.AtualizarPoseEIntegridade(vPos.x, vPos.y, vPos.z, integridade);
                        if (!entrouNoCarroExportacao && car == carroExportacao3D)
                        {
                            entrouNoCarroExportacao = true;
                            if (!alertaProcuraExportacaoDado && wantedLevel < ficha.EstrelasProcura)
                            {
                                alertaProcuraExportacaoDado = true;
                                wantedLevel = ficha.EstrelasProcura;
                                pursuit = true;
                                ShowWorldNotice(L("Hot car! Deliver to the Port Dock!",
                                    "Carro procurado! Entregue no Cais do Porto!"));
                            }
                        }
                        float distCais = CostaContratosEmergentesRegras.Distancia2D(
                            vPos.x, vPos.z,
                            CostaContratosEmergentesRegras.CaisEntregaX,
                            CostaContratosEmergentesRegras.CaisEntregaZ);
                        if (car == carroExportacao3D && distCais <= CostaContratosEmergentesRegras.RaioCaisEntrega)
                            ConcluirExportacaoSolo(integridade);

                        faixaContratoHud = contratosHudCache.ObterTexto(
                            TipoContratoEmergente.ExportacaoPortuaria, exportacaoSolo.AlvoId,
                            EstadoFugitivo.Inativo, integridade, exportacaoSolo.ComboAtual, Portuguese);
                        progressoContratoHud = Mathf.Clamp01(integridade);
                        destaqueContratoHud = integridade >= CostaExportacaoPortuariaCore.LimiarImpecavel;
                    }
                }
            }
            else if (caisEntregaBeacon3D != null && caisEntregaBeacon3D.activeSelf)
            {
                caisEntregaBeacon3D.SetActive(false);
            }

            if (cityMap != null)
            {
                cityMap.BountyTargetPoint = cacaSolo.Ativo ? new Vector3(cacaSolo.X, cacaSolo.Y, cacaSolo.Z) : null;
                cityMap.ExportVehiclePoint = exportacaoSolo.Ativo ? new Vector3(exportacaoSolo.X, exportacaoSolo.Y, exportacaoSolo.Z) : null;
                cityMap.ExportDockPoint = exportacaoSolo.Ativo
                    ? new Vector3(CostaContratosEmergentesRegras.CaisEntregaX, 0f, CostaContratosEmergentesRegras.CaisEntregaZ)
                    : null;
                cityMap.StreetEncounterPoint = streetEncounters.Active ? streetEncounters.ActivePoint : null;
            }
        }

        private void ConcluirFugitivoSolo(bool vivo)
        {
            var ficha = cacaSolo.Ficha;
            if (!cacaSolo.Concluir(vivo, Time.time, out int premio, out int bonusVivo)) return;
            if (gravarEncontroDeRua?.Invoke(premio) != true)
                return;
            if (jobs?.Account != null)
            {
                CostaContratosSave.RegistrarFugitivo(ref jobs.Account.contratosEmergentes, vivo);
                CostaBodyStats.AddRespect(jobs.Account.bodyStats, vivo ? 4 : 2);
            }
            OcultarFugitivo3D();
            effects?.Play(vivo ? Cue.Cuffs : Cue.Reward, 0.5f);
            haptics.Play(CostaHaptics.Cue.DriveKick, 0.65f);
            string titulo = vivo
                ? L("BOUNTY CAPTURED ALIVE", "FUGITIVO CAPTURADO VIVO")
                : L("BOUNTY NEUTRALIZED", "FUGITIVO NEUTRALIZADO");
            string sub = vivo
                ? $"{ficha.Nome(Portuguese)} · +${premio:N0} (+${bonusVivo:N0} {L("bonus", "bônus")})"
                : $"{ficha.Nome(Portuguese)} · +${premio:N0} (60%)";
            ExibirCartaoMissaoConcluida(titulo, sub);
            radio?.PublicarMancheteMemoria(titulo + " — " + ficha.Nome(Portuguese));
        }

        private void ConcluirExportacaoSolo(float integridade)
        {
            var ficha = exportacaoSolo.Ficha;
            int alvoId = exportacaoSolo.AlvoId;
            if (!exportacaoSolo.ConcluirEntrega(integridade, Time.time, out int premio,
                out bool impecavel, out int bonusImp, out int bonusCombo))
                return;
            if (gravarEncontroDeRua?.Invoke(premio) != true)
                return;
            if (jobs?.Account != null)
                CostaContratosSave.RegistrarExportacao(ref jobs.Account.contratosEmergentes, alvoId, impecavel);
            // Se o jogador ainda está dentro do carro entregue, retira-o com segurança antes de limpar.
            if (car == carroExportacao3D)
                car = null;
            LimparCarroExportacao3D();
            effects?.Play(Cue.Reward, 0.55f);
            haptics.Play(CostaHaptics.Cue.DriveKick, 0.7f);
            string titulo = L("EXPORT DELIVERED", "EXPORTAÇÃO ENTREGUE");
            string tag = impecavel ? L("PRISTINE +25%", "IMPECÁVEL +25%") : $"{Mathf.RoundToInt(integridade * 100f)}%";
            string comboTag = bonusCombo > 0 ? $" · Combo +${bonusCombo:N0}" : "";
            string sub = $"{ficha.Nome(Portuguese)} · +${premio:N0} ({tag}{comboTag})";
            ExibirCartaoMissaoConcluida(titulo, sub);
            radio?.PublicarMancheteMemoria(titulo + " — " + ficha.Nome(Portuguese));
        }

        private void AtualizarCenaEncontro2(Vector3 pPos, out bool perto)
        {
            perto = false;
            if (!streetEncounters.Active)
            {
                if (encontroBeacon3D != null) encontroBeacon3D.SetActive(false);
                if (encontroProp3D != null) encontroProp3D.SetActive(false);
                if (poolEncontroCriado)
                {
                    for (int i = 0; i < 2; i++)
                        if (encontroNpcs3D[i]?.Root != null)
                            encontroNpcs3D[i].Root.gameObject.SetActive(false);
                }
                return;
            }

            GarantirPoolEncontro3D();
            Vector3 ep = streetEncounters.ActivePoint;
            encontroBeacon3D.SetActive(true);
            encontroBeacon3D.transform.position = ep + Vector3.up * 0.05f;
            encontroProp3D.SetActive(true);
            encontroProp3D.transform.position = ep + new Vector3(1.6f, 0.38f, 0.5f);
            for (int i = 0; i < 2; i++)
            {
                if (encontroNpcs3D[i]?.Root == null) continue;
                encontroNpcs3D[i].Root.gameObject.SetActive(true);
                encontroNpcs3D[i].Root.position = ep + new Vector3(i == 0 ? -0.9f : 0.9f, 0f, -0.4f);
            }
            float dist = CostaContratosEmergentesRegras.Distancia2D(pPos.x, pPos.z, ep.x, ep.z);
            perto = dist <= CostaContratosEmergentesRegras.RaioInteracaoEncontro;
        }

        private void DesenharPainelContratos()
        {
            if (painelContratosAberto)
            {
                var kb = Keyboard.current;
                Gamepad pad = CostaUi.MenuPad ?? Gamepad.current;
                if (kb?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
                {
                    FecharPainelContratos();
                    return;
                }
                if (kb?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true)
                    focoPainelContratos = (focoPainelContratos + 1) % 3;
                if (kb?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true)
                    focoPainelContratos = (focoPainelContratos + 2) % 3;

                Rect safe = SafeAreaFitter.AreaDaTela;
                float sw = safe.width;
                float sh = safe.height;
                float pw = Mathf.Min(460f, sw - 32f);
                float ph = 300f;
                Rect box = new(safe.x + (sw - pw) * 0.5f, (Screen.height - safe.yMax) + (sh - ph) * 0.5f, pw, ph);
                Color prev = GUI.color;
                GUI.color = new Color(0.03f, 0.08f, 0.12f, CostaTvSettings.ContrasteNaTv ? 0.98f : 0.93f);
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = prev;

                var save = CostaContratosSave.Normalizar(jobs?.Account?.contratosEmergentes);
                GUI.Label(new Rect(box.x + 18, box.y + 14, box.width - 36, 28),
                    L("PORT CONTRACTS · FREE ROAM", "CONTRATOS DO PORTO · MODO LIVRE"));
                GUI.Label(new Rect(box.x + 18, box.y + 42, box.width - 36, 24),
                    L($"Bounties: {save.fugitivosVivos} alive / {save.fugitivosNeutralizados} neutralized · Exports: {save.carrosExportados} (Combo x{save.sequenciaExportacao})",
                      $"Fugitivos: {save.fugitivosVivos} vivos / {save.fugitivosNeutralizados} neut. · Export.: {save.carrosExportados} (Combo x{save.sequenciaExportacao})"));

                bool ativo = TemContratoEmergenteAtivo;
                if (GUI.Button(new Rect(box.x + 18, box.y + 82, box.width - 36, 44),
                    L("Start Bounty Hunt (Alive +20% / Neutralize 60%)", "Iniciar Caça a Recompensas (Vivo +20% / Neut. 60%)")))
                    IniciarContratoEmergente(TipoContratoEmergente.CacaRecompensas);

                if (GUI.Button(new Rect(box.x + 18, box.y + 136, box.width - 36, 44),
                    L("Start Port Export (Pristine >=90% +25% · Combo)", "Iniciar Exportação Portuária (Impecável +25% · Combo)")))
                    IniciarContratoEmergente(TipoContratoEmergente.ExportacaoPortuaria);

                if (ativo && GUI.Button(new Rect(box.x + 18, box.y + 190, box.width - 36, 38),
                    L("Cancel active contract", "Cancelar contrato ativo")))
                    CancelarContratoEmergenteAtivo();

                if (GUI.Button(new Rect(box.x + 18, box.y + 242, box.width - 36, 40),
                    L("Close [Esc / B]", "Fechar [Esc / B]")))
                    FecharPainelContratos();
                return;
            }

            if (inMenu || overlay != FieldOverlay.None || pausedForFocus || deathScreen.BlocksGameplay || chatOpen)
                return;

            string linha = null;
            if (pertoQuadroContratos)
                linha = L("[E] Port Contracts Board", "[E] Quadro de Contratos do Porto");
            else if (pertoFugitivoCaptura)
                linha = L("[E] Capture Alive (+20% bonus)  ·  [G] Neutralize", "[E] Capturar Vivo (+20% bônus)  ·  [G] Neutralizar");
            else if (pertoEncontro2 && streetEncounters.Active)
                linha = $"[E] {streetEncounters.RotuloAjudar}  ·  [G] {streetEncounters.RotuloConfrontar}";

            if (string.IsNullOrEmpty(linha)) return;
            Rect s = SafeAreaFitter.AreaDaTela;
            float w = Mathf.Min(540f, s.width - 32f);
            Rect r = new(s.x + (s.width - w) * 0.5f, (Screen.height - s.yMax) + s.height - 134f, w, 34f);
            Color cAnt = GUI.color;
            GUI.color = new Color(0.02f, 0.06f, 0.10f, CostaTvSettings.ContrasteNaTv ? 0.96f : 0.86f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = cAnt;
            estiloHudGta6 ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 13 };
            estiloHudGta6.normal.textColor = Color.white;
            GUI.Label(r, linha, estiloHudGta6);
        }

        private void LiberarContratosEmergentes()
        {
            painelContratosAberto = false;
            cacaSolo.Reset();
            exportacaoSolo.Reset();
            LimparCarroExportacao3D();
            if (quadroContratos3D != null) Destroy(quadroContratos3D);
            if (caisEntregaBeacon3D != null) Destroy(caisEntregaBeacon3D);
            if (fugitivoCorpo3D?.Root != null) Destroy(fugitivoCorpo3D.Root.gameObject);
            if (encontroBeacon3D != null) Destroy(encontroBeacon3D);
            if (encontroProp3D != null) Destroy(encontroProp3D);
            for (int i = 0; i < encontroNpcs3D.Length; i++)
                if (encontroNpcs3D[i]?.Root != null) Destroy(encontroNpcs3D[i].Root.gameObject);
            if (matQuadroContratos != null) Destroy(matQuadroContratos);
            if (matBeaconCais != null) Destroy(matBeaconCais);
            if (matBeaconEncontro != null) Destroy(matBeaconEncontro);
            quadroContratos3D = null;
            caisEntregaBeacon3D = null;
            luzQuadroContratos = null;
            luzCaisEntrega = null;
            fugitivoCorpo3D = null;
            encontroBeacon3D = null;
            encontroProp3D = null;
            poolEncontroCriado = false;
            matQuadroContratos = null;
            matBeaconCais = null;
            matBeaconEncontro = null;
        }
    }
}
