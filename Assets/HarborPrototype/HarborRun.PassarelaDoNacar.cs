using UnityEngine;
using static CostaLivre.CostaText;
using Ponte = CostaLivre.CostaPassarelaDoNacar;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Ponte passarelaDoNacar;
        private Transform cenarioDaPassarela, tabuaDaPassarela;
        private GameObject chaoDaPassarela;
        private Collider[] contatosDaPassarela;
        private CostaLedger.Account contaDaPassarela;
        private int slotDaPassarela;
        private static readonly float EixoPassarela = CostaCity.Districts[2].Center;
        private static readonly Vector3 ComandoSulDaPassarela = new(10.56f, .03f, EixoPassarela + 51.01f);
        private static readonly Vector3 ComandoNorteDaPassarela = new(10.56f, .03f, EixoPassarela + 61.30f);
        private static float EixoVisualDaPassarela => EixoPassarela + Ponte.PivotZRelativo;
        private bool MundoDaPassarela => IsSinglePlayer && worldReady && enteredRun &&
            CampanhaPrincipalPausada && !CenaLocalIsolada && secondPlayer == null && !trocandoSlot &&
            !worldLoading && !worldLoadFailed && !blockingWorldLoad && !deathScreen.BlocksGameplay;
        private bool PodeUsarPassarela => MundoDaPassarela && !inMenu && overlay == FieldOverlay.None &&
            !photoActive && !aplicativoSuspenso && !pausedForFocus && cinematics?.Active != true &&
            car == null && grounded && !Sliding && rollClock <= 0f && !ParkourActive && !EstouNaLancha &&
            !Mergulhando && !vehicleMotion.Active && CurrentSeat < 0 && CurrentLift < 0 &&
            !AberturaAtiva && !pursuit && wantedLevel == 0 && jobs?.Account != null;

        private static bool PertoDaManivela(Vector3 p) =>
            (p - ComandoSulDaPassarela).sqrMagnitude <= 1.22f * 1.22f ||
            (p - ComandoNorteDaPassarela).sqrMagnitude <= 1.22f * 1.22f;

        private string DicaPassarela(Vector3 p, string usar)
        {
            if (!PertoDaManivela(p) || !PodeUsarPassarela) return "";
            if (passarelaDoNacar.Estado == Ponte.Fase.Esperando && !MesmoDonoDaPassarela) return "";
            return textoConducao.Acao(usar, passarelaDoNacar.Estado switch
            {
                Ponte.Fase.Aberta => L("Raise the footbridge", "Recolher passarela"),
                Ponte.Fase.Esperando => L("Keep the footbridge open", "Manter passarela aberta"),
                Ponte.Fase.Baixando => L("Stop lowering", "Parar descida"),
                _ => L("Lower the footbridge", "Baixar passarela")
            });
        }

        private bool MesmoDonoDaPassarela => contaDaPassarela != null &&
            ReferenceEquals(contaDaPassarela, jobs?.Account) && slotDaPassarela == CostaSlots.Atual;

        private bool UsarPassarela()
        {
            if (!PertoDaManivela(player.transform.position) || !PodeUsarPassarela) return false;
            if (passarelaDoNacar.Estado == Ponte.Fase.Esperando && !MesmoDonoDaPassarela) return false;
            if (cenarioDaPassarela == null) MontarPassarelaDoNacar();
            contaDaPassarela = jobs.Account;
            slotDaPassarela = CostaSlots.Atual;
            passarelaDoNacar.Alternar();
            effects?.Play(CostaEffects.Cue.Lock, .32f);
            ShowWorldNotice(passarelaDoNacar.Estado switch
            {
                Ponte.Fase.Esperando => L("Footbridge will rise when clear.", "A passarela vai subir quando estiver livre."),
                Ponte.Fase.Baixando => L("Wait for the footbridge to lower.", "Espere a passarela baixar antes de atravessar."),
                Ponte.Fase.Aberta => L("Footbridge stays open for now.", "A passarela fica aberta por enquanto."),
                _ => L("Lowering stopped.", "Descida interrompida.")
            });
            return true;
        }

        private void MontarPassarelaDoNacar()
        {
            cenarioDaPassarela = new GameObject("Passarela do Nácar").transform;
            cenarioDaPassarela.SetParent(transform, false);
            var madeira = new Color(.60f, .40f, .25f);
            var escuro = new Color(.26f, .23f, .19f);
            var latao = new Color(.91f, .72f, .38f);
            tabuaDaPassarela = new GameObject("Folha da passarela").transform;
            tabuaDaPassarela.SetParent(cenarioDaPassarela, false);
            tabuaDaPassarela.position = new Vector3(Ponte.CentroX, Ponte.Topo, EixoVisualDaPassarela);
            var meio = new Vector3(0f, -.080f, Ponte.Comprimento * .5f);
            harbor.Part(tabuaDaPassarela, PrimitiveType.Cube, "Madeira móvel", meio,
                new(Ponte.Largura, .159f, Ponte.Comprimento), madeira);
            // Só três faixas transversais, agrupadas na própria folha visual.
            for (int i = 1; i <= 3; ++i)
                harbor.Part(tabuaDaPassarela, PrimitiveType.Cube, "Rebite transversal",
                    new(0f, -.001f, Ponte.Comprimento * .25f * i),
                    new(Ponte.Largura - .12f, .008f, .052f), latao);
            for (int lado = -1; lado <= 1; lado += 2)
                harbor.Part(tabuaDaPassarela, PrimitiveType.Cube, "Longarina da folha",
                    new(lado * .81f, .28f, Ponte.Comprimento * .5f),
                    new(.09f, .11f, Ponte.Comprimento - .2f), escuro);

            chaoDaPassarela = new GameObject("Piso seguro da Passarela do Nácar");
            chaoDaPassarela.transform.SetParent(cenarioDaPassarela, false);
            Vector3 centro = tabuaDaPassarela.position + meio;
            var piso = harbor.Part(chaoDaPassarela.transform, PrimitiveType.Cube, "Colisão da passarela", centro,
                new(Ponte.Largura, .159f, Ponte.Comprimento), madeira, solid: true);
            piso.GetComponent<Renderer>().enabled = false;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var rail = harbor.Part(chaoDaPassarela.transform, PrimitiveType.Cube, "Guarda da passarela",
                    centro + new Vector3(lado * .81f, .40f, 0f), new(.11f, .65f, Ponte.Comprimento - .2f), escuro, solid: true);
                rail.GetComponent<Renderer>().enabled = false;
            }
            Rampa(Ponte.SulSeco, Ponte.PivotZRelativo + .125f);
            Rampa(Ponte.NorteSeco, Ponte.PivotZRelativo + Ponte.Comprimento - .125f);
            chaoDaPassarela.SetActive(false);
            Manivela(ComandoSulDaPassarela, 0f);
            Manivela(ComandoNorteDaPassarela, 180f);
            tabuaDaPassarela.localRotation = Quaternion.Euler(passarelaDoNacar.Angulo, 0f, 0f);

            void Rampa(float seco, float topo)
            {
                Vector3 a = new(Ponte.CentroX, .045f, EixoPassarela + seco);
                Vector3 b = new(Ponte.CentroX, Ponte.Topo, EixoPassarela + topo);
                Vector3 delta = b - a;
                var rotacao = Quaternion.LookRotation(delta, Vector3.up);
                var rampa = harbor.Part(chaoDaPassarela.transform, PrimitiveType.Cube, "Rampa da passarela",
                    (a + b) * .5f - rotacao * Vector3.up * .087f, new(Ponte.Largura, .174f, delta.magnitude + .075f),
                    madeira, solid: true);
                rampa.transform.rotation = rotacao;
            }

            void Manivela(Vector3 p, float yaw)
            {
                var q = Quaternion.Euler(0f, yaw, 0f);
                p += new Vector3(.30f, 0f, 0f);
                harbor.Part(cenarioDaPassarela, PrimitiveType.Cylinder, "Pedestal da manivela", p + Vector3.up * .48f,
                    new(.16f, .48f, .16f), escuro);
                harbor.Part(cenarioDaPassarela, PrimitiveType.Cube, "Cabeça da manivela", p + Vector3.up * .994f,
                    new(.28f, .16f, .17f), latao);
                var placa = harbor.Sign("PASSARELA DO NÁCAR", p + Vector3.up * 1.20f + q * Vector3.back * .09f,
                    .077f, new Color(.95f, .91f, .77f), yaw);
                if (placa != null) placa.transform.SetParent(cenarioDaPassarela, true);
            }
        }

        private bool P1SobrePassarelaDoNacar => passarelaDoNacar.Apoio && CorpoNaPassarela(player);

        private static bool CorpoNaPassarela(CharacterController corpo)
        {
            if (corpo == null) return false;
            Vector3 p = corpo.transform.position;
            return Ponte.NaPassarela(p.x, p.y, p.z - EixoPassarela);
        }

        private bool VerificarOcupacaoDaPassarela()
        {
            if (CorpoNaPassarela(player) || CorpoNaPassarela(secondPlayer)) return true;
            float z = EixoPassarela + (Ponte.LimiteInferior + Ponte.LimiteSuperior) * .5f;
            contatosDaPassarela ??= new Collider[40];
            int n = Physics.OverlapBoxNonAlloc(new Vector3(Ponte.CentroX, 1.13f, z), new Vector3(1.33f, 1.32f,
                (Ponte.LimiteSuperior - Ponte.LimiteInferior) * .5f), contatosDaPassarela,
                Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool ocupada = n >= contatosDaPassarela.Length;
            for (int i = 0; i < n; ++i)
            {
                var c = contatosDaPassarela[i];
                contatosDaPassarela[i] = null;
                if (c == null || c == player || c == secondPlayer || c.transform.IsChildOf(cenarioDaPassarela)) continue;
                if (c is CharacterController || c.attachedRigidbody != null ||
                    c.GetComponentInParent<CostaNpcReactions>() != null) ocupada = true;
            }
            return ocupada;
        }

        private void AtualizarPassarela()
        {
            if (player == null || !worldReady) return;
            Vector3 pos = player.transform.position;
            bool perto = Mathf.Abs(pos.x - Ponte.CentroX) < 36f && Mathf.Abs(pos.z - EixoPassarela - Ponte.CentroZRelativo) < 39f;
            bool solo = MundoDaPassarela;
            if (cenarioDaPassarela == null)
            {
                if (!solo || !perto || inMenu) return;
                MontarPassarelaDoNacar();
            }
            // Ao sair do solo, nunca deixar a geometria nova no caminho
            // da rede/P2. Se a cena ainda é a mesma e alguém está sobre
            // uma plataforma já aberta, preserve o apoio até pisar fora.
            bool ocupadoPorJogador = passarelaDoNacar.Apoio && (CorpoNaPassarela(player) || CorpoNaPassarela(secondPlayer));
            if ((!solo || !MesmoDonoDaPassarela) && passarelaDoNacar.Ativa)
            {
                if (!ocupadoPorJogador || trocandoSlot || !enteredRun)
                    EncerrarPassarela();
                else passarelaDoNacar.PedirRecolher();
            }
            // Não congele a contagem de recolhimento quando P1 sai de Costa Rosa.
            // Uma travessia temporariamente usada por NPC/veículo também
            // só perde apoio quando sua própria área está livre.
            bool suporteRetidoAoLonge = !perto && passarelaDoNacar.Apoio && VerificarOcupacaoDaPassarela();
            if (!perto && passarelaDoNacar.Ativa)
            {
                if (suporteRetidoAoLonge) passarelaDoNacar.PedirRecolher();
                else EncerrarPassarela();
            }
            bool mostrar = solo && perto && (!inMenu || passarelaDoNacar.Apoio) || ocupadoPorJogador || suporteRetidoAoLonge;
            if (cenarioDaPassarela.gameObject.activeSelf != mostrar) cenarioDaPassarela.gameObject.SetActive(mostrar);
            if (!mostrar || !passarelaDoNacar.Ativa || inMenu || overlay != FieldOverlay.None || photoActive ||
                pausedForFocus || aplicativoSuspenso || Time.timeScale <= 0f) return;
            var antes = passarelaDoNacar.Estado;
            bool sondar = antes is Ponte.Fase.Baixando or Ponte.Fase.Esperando or Ponte.Fase.Subindo;
            bool ocupado = sondar && VerificarOcupacaoDaPassarela();
            passarelaDoNacar.Avancar(Time.deltaTime, ocupado);
            tabuaDaPassarela.localRotation = Quaternion.Euler(passarelaDoNacar.Angulo, 0f, 0f);
            if (chaoDaPassarela.activeSelf != passarelaDoNacar.Apoio)
            {
                chaoDaPassarela.SetActive(passarelaDoNacar.Apoio);
                effects?.Play(CostaEffects.Cue.DoorOpen, .31f);
            }
        }

        private void EncerrarPassarela()
        {
            passarelaDoNacar.Limpar();
            contaDaPassarela = null;
            if (chaoDaPassarela != null) chaoDaPassarela.SetActive(false);
            if (tabuaDaPassarela != null) tabuaDaPassarela.localRotation = Quaternion.Euler(passarelaDoNacar.Angulo, 0f, 0f);
        }
    }
}
