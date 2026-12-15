using UnityEngine;
using static CostaLivre.CostaText;
using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private enum AberturaDaOrla { Inativa, Escutar, Escolher, Energia, Mesa, Recado, Final, Saida }
        private static readonly Vector3 SaidaDaAbertura = new(23f, .13f, 265f);
        private bool perseguiuNaAbertura;
        private AberturaDaOrla aberturaDaOrla;
        private bool pelaTecnica;
        private GameObject postoDaAbertura;
        private Light luzDaAbertura;
        private HarborCharacter dudaDaAbertura, liaDaAbertura;
        private AudioSource somDaAbertura;
        private HarborCharacter interlocutorDaOrla;
        private CostaCinematic planoDaAbertura;
        private static string ChaveDaEtapaDaOrla => CostaSlots.ChaveProgresso("CostaNoiteDaOrla.etapa.v1");

        private void GravarEtapaDaOrla(int etapa)
        {
            // Um único valor mantém rota e etapa consistentes sem alterar o banco de saves.
            PlayerPrefs.SetInt(ChaveDaEtapaDaOrla, etapa == 0 ? 0 : etapa * 2 + (pelaTecnica ? 1 : 0));
            PlayerPrefs.Save();
        }

        private bool ExibirPlanoDaOrla(bool chegada, System.Action fim)
        {
            if (cinematics == null || cinematics.Active || playerBody?.Root == null || player == null)
                return false;
            if (planoDaAbertura == null)
                planoDaAbertura = ScriptableObject.CreateInstance<CostaCinematic>();
            planoDaAbertura.name = chegada ? "Passagem de som · orla" : "A última transmissão";
            var origem = playerBody.Root.position;
            var inv = Quaternion.Inverse(playerBody.Root.rotation);
            Vector3 Local(Vector3 v) => inv * (v - origem);
            CostaCinematic.Shot Plano(Vector3 foco, Vector3 a, Vector3 b, float tempo, float fov) =>
                new() {
                    seconds = tempo, dissolve = .41f, fieldOfView = fov,
                    start = Local(foco + a), finish = Local(foco + b), lookAt = Local(foco)
                };
            Vector3 mesa = MesaDaAbertura + Vector3.up * 1.35f;
            Vector3 energia = EnergiaDaAbertura + Vector3.up * 1.1f;
            Vector3 radio = RecadoDaAbertura + Vector3.up * .23f;
            if (chegada)
            {
                planoDaAbertura.shots = new[] {
                    Plano(mesa, new(-7,4.2f,-8), new(-4,3.6f,-6), 2.0f, 57),
                    Plano(energia, new(-2.2f,.7f,-3.3f), new(-1.5f,.6f,-2.5f), 1.5f, 49),
                    Plano(mesa, new(2.1f,.7f,-3.4f), new(1.6f,.45f,-2.7f), 1.65f, 48)
                };
                planoDaAbertura.lines = new[] {
                    CostaCinematic.FalaLocal("orla_passagem", "Duda", .8f, 2.4f,
                        "Rafa, over here. Something's wrong with the sound.", "Rafa, aqui. Tem alguma coisa errada no som.")
                };
            }
            else
            {
                planoDaAbertura.shots = new[] {
                    Plano(radio, new(.96f, .47f, -1.72f), new(.73f,.34f,-1.32f), 1.55f, 40),
                    Plano(mesa, new(-3.3f,.65f,-4.1f), new(-2.65f,.52f,-3.5f), 2.1f, 49)
                };
                planoDaAbertura.lines = new[] {
                    CostaCinematic.FalaLocal("orla_transmissao", "Rádio", .47f, 2.4f,
                        "Move before dawn. Take the manifest before anyone sees.",
                        "Antes do amanhecer. Peguem o manifesto sem deixar ninguém ver.")
                };
            }
            float yawAntes = yaw, pitchAntes = pitch;
            if (!cinematics.Play(planoDaAbertura, playerBody, player, () =>
            {
                yaw = yawAntes;
                pitch = pitchAntes;
                SetCursor(true);
                fim?.Invoke();
            }, resposta: chegada ? dudaDaAbertura : null, narracaoLocal: true))
                return false;
            touch?.ResetInput();
            ClearFootInput();
            SetCursor(false);
            return true;
        }

        private float orlaFalaAte, orlaPesoDaFala;

        private void ReagirNaOrla(HarborCharacter pessoa, float expressao)
        {
            interlocutorDaOrla?.ClearExpression();
            interlocutorDaOrla = pessoa;
            orlaPesoDaFala = expressao;
            orlaFalaAte = Time.unscaledTime + 1.9f;
        }

        private void AnimarConversaDaOrla(Vector3 jogador)
        {
            if (interlocutorDaOrla == null) return;
            float restante = orlaFalaAte - Time.unscaledTime;
            if (restante <= 0f)
            {
                interlocutorDaOrla.ClearExpression();
                interlocutorDaOrla = null;
                return;
            }
            Vector3 separacao = jogador - interlocutorDaOrla.Root.position;
            if (separacao.sqrMagnitude > 12f * 12f)
            {
                interlocutorDaOrla.ClearExpression();
                interlocutorDaOrla = null;
                return;
            }
            Vector3 olhar = jogador + Vector3.up * 1.5f;
            Vector3 rumo = Vector3.ProjectOnPlane(separacao, Vector3.up);
            if (rumo.sqrMagnitude > .03f)
                interlocutorDaOrla.Root.rotation = Quaternion.RotateTowards(interlocutorDaOrla.Root.rotation,
                    Quaternion.LookRotation(rumo), 130f * Mathf.Min(.06f, Time.deltaTime));
            // Não simula fala gravada quando uma cena só tem texto.
            bool leve = Application.isMobilePlatform;
            interlocutorDaOrla.Speak(0f, orlaPesoDaFala * (leve ? .5f : 1f), 1f - restante / 1.9f,
                olhar, gesticular: !leve, atencao: CostaPlanos.Atencao(1.9f - restante, 1.9f), segundos: 1.9f - restante);
        }

        private static readonly Vector3 OrlaDaAbertura = new(46f, .13f, 277f);
        private static readonly Vector3 MesaDaAbertura = new(46.3f, .13f, 290f);
        private static readonly Vector3 RecadoDaAbertura = new(47.8f, .13f, 287.3f);
        private GameObject radioDoRecado;
        private static readonly Vector3 EnergiaDaAbertura = new(44.1f, .13f, 284.6f);
        private static string ChaveDaAbertura => CostaSlots.ChaveProgresso("CostaNoiteDaOrla.v1");
        private bool AberturaAtiva => aberturaDaOrla != AberturaDaOrla.Inativa;
        private Vector3? DestinoDaAbertura => aberturaDaOrla switch
        {
            AberturaDaOrla.Escutar or AberturaDaOrla.Escolher or AberturaDaOrla.Mesa or AberturaDaOrla.Final => MesaDaAbertura,
            AberturaDaOrla.Energia => EnergiaDaAbertura, AberturaDaOrla.Recado => RecadoDaAbertura,
            AberturaDaOrla.Saida => SaidaDaAbertura, _ => null
        };

        private bool IniciarAberturaDaOrla()
        {
            if (session.Online || session.Hosting || session.Connecting || PlayerPrefs.GetInt(ChaveDaAbertura) != 0) return false;
            if (postoDaAbertura == null)
            {
                postoDaAbertura = new GameObject("Passagem de Som · Calado");
                postoDaAbertura.transform.SetParent(transform, false);
                var madeira = new Color(.29f, .23f, .18f);
                var metal = new Color(.10f, .16f, .19f);
                void Equipamento(string modelo, Vector3 local, Color cor, string nome, Vector3 medidas)
                {
                    var pecas = harbor.ConsultarAtelie("CidadeFesta", modelo);
                    if (pecas == null)
                    {
                        harbor.Part(postoDaAbertura.transform, PrimitiveType.Cube, nome, local, medidas, cor);
                        return;
                    }
                    foreach (var peca in pecas)
                    {
                        var parte = harbor.InstalarPeca(postoDaAbertura.transform, peca, cor);
                        parte.localPosition += local;
                    }
                }
                Equipamento("Mixagem", MesaDaAbertura + Vector3.up * .85f, metal, "Mesa de som", new(1.43f, .19f, .60f));
                for (int i = -1; i <= 1; i += 2)
                {
                    harbor.Part(postoDaAbertura.transform, PrimitiveType.Cube, "Suporte da mesa",
                        MesaDaAbertura + new Vector3(i*.53f,.42f,0f), new(.09f,.82f,.45f), madeira);
                    Equipamento("CaixaAtiva", MesaDaAbertura + new Vector3(i * 1.36f, .81f, .54f),
                        metal, "Caixa do palco", new(.43f, .95f, .42f));
                }
                harbor.Part(postoDaAbertura.transform, PrimitiveType.Cube, "Quadro isolado do palco",
                    EnergiaDaAbertura + Vector3.up*.58f, new(.48f,1.05f,.24f), metal);
                radioDoRecado = harbor.Part(postoDaAbertura.transform, PrimitiveType.Cube, "Rádio de emergência",
                    RecadoDaAbertura + Vector3.up * .16f, new(.22f,.18f,.21f), new Color(.65f,.44f,.22f));
                dudaDaAbertura = harbor.Person("Duda · Mesa de som", postoDaAbertura.transform,
                    MesaDaAbertura + new Vector3(.0f,0f,.86f), new Color(.36f,.63f,.68f));
                dudaDaAbertura.Root.rotation = Quaternion.Euler(0,180,0);
                liaDaAbertura = harbor.Person("Lia · Técnica do palco", postoDaAbertura.transform,
                    EnergiaDaAbertura + new Vector3(.0f,0f,.72f), new Color(.86f,.55f,.21f));
                liaDaAbertura.Root.rotation = Quaternion.Euler(0,180,0);
                luzDaAbertura = new GameObject("Luz de passagem").AddComponent<Light>();
                luzDaAbertura.transform.SetParent(postoDaAbertura.transform, false);
                luzDaAbertura.transform.position = MesaDaAbertura + Vector3.up * 2.9f;
                luzDaAbertura.type = LightType.Point;
                luzDaAbertura.color = new Color(1f, .67f, .37f);
                luzDaAbertura.range = 8f;
                luzDaAbertura.intensity = 2.8f;
                luzDaAbertura.shadows = LightShadows.None;
                somDaAbertura = luzDaAbertura.gameObject.AddComponent<AudioSource>();
                somDaAbertura.playOnAwake = false;
                somDaAbertura.spatialBlend = 1f;
                somDaAbertura.loop = true;
                somDaAbertura.rolloffMode = AudioRolloffMode.Linear;
                somDaAbertura.minDistance = 2.6f;
                somDaAbertura.maxDistance = 27f;
                somDaAbertura.clip = Resources.Load<AudioClip>("Harbor/Score/Shore");
                CostaAudioMix.Roteiar(somDaAbertura, CostaAudioMix.Canal.Musica);
            }
            postoDaAbertura.SetActive(true);
            radioDoRecado.SetActive(false);
            player.enabled = false;
            player.transform.position = OrlaDaAbertura;
            player.enabled = true;
            ResetFootMotion();
            yaw = 0f; pitch = 4f;
            PositionCamera(false, true);
            transitions.ResetDiscovery(OrlaDaAbertura);
            int salvo = Mathf.Clamp(PlayerPrefs.GetInt(ChaveDaEtapaDaOrla), 0, 5);
            aberturaDaOrla = (salvo >> 1) switch { 1 => AberturaDaOrla.Recado, 2 => AberturaDaOrla.Final, _ => AberturaDaOrla.Escutar };
            pelaTecnica = (salvo & 1) != 0;
            perseguiuNaAbertura = false;
            radioDoRecado.SetActive(aberturaDaOrla == AberturaDaOrla.Recado);
            luzDaAbertura.enabled = true;
            somDaAbertura.volume = .35f;
            if (somDaAbertura.clip != null) somDaAbertura.Play();
            void MostrarCartao() => transitions.Begin(L("Soundcheck", "Passagem de som"), 2.6f, 0f,
                L("Calado promenade · before Low Tide", "Orla de Calado · antes de Maré Baixa"));
            if (salvo == 0 && ExibirPlanoDaOrla(true, MostrarCartao))
                return true;
            MostrarCartao();
            return true;
        }

        private string ObjetivoDaAbertura() => aberturaDaOrla switch
        {
            AberturaDaOrla.Escutar => L("Follow the music to the sound desk", "Siga a música até a mesa de som"),
            AberturaDaOrla.Escolher => L("Duda: restart the sound desk · Lia: check the power box",
                "Duda: reiniciar a mesa de som · Lia: conferir o quadro de energia"),
            AberturaDaOrla.Energia => L("Help Lia restore the stage power", "Ajude Lia a religar o palco"),
            AberturaDaOrla.Mesa => L("Help Duda restart the sound desk", "Ajude Duda a reiniciar a mesa de som"),
            AberturaDaOrla.Recado => L("Pick up the emergency radio. Duda recognized the voice.",
                "Pegue o rádio de emergência. Duda reconheceu a voz."),
            AberturaDaOrla.Final => L("Give Duda the intercepted message", "Conte à Duda o recado interceptado"),
            AberturaDaOrla.Saida when pursuit || wantedLevel > 0 =>
                L("Lose the patrol and reach the crossing", "Despiste a patrulha e chegue ao cruzamento"),
            AberturaDaOrla.Saida => L("Leave by the crossing · on foot or by car", "Saia pelo cruzamento · a pé ou de carro"),
            _ => ""
        };

        private bool PertoDaAbertura(Vector3 point, Vector3 alvo) =>
            (new Vector2(point.x-alvo.x, point.z-alvo.z)).sqrMagnitude < 2.45f*2.45f && Mathf.Abs(point.y-alvo.y)<1.2f;

        private string PromptDaAbertura(Vector3 point, string use)
        {
            if (aberturaDaOrla == AberturaDaOrla.Escolher)
                return PertoDaAbertura(point, MesaDaAbertura) ? L($"{use} Restart with Duda", $"{use} Reiniciar com Duda") :
                    PertoDaAbertura(point, EnergiaDaAbertura) ? L($"{use} Check power with Lia", $"{use} Checar a energia com Lia") : "";
            if (aberturaDaOrla == AberturaDaOrla.Mesa && PertoDaAbertura(point, MesaDaAbertura))
                return L($"{use} Test the PA", $"{use} Testar a mesa");
            if (aberturaDaOrla == AberturaDaOrla.Recado && PertoDaAbertura(point, RecadoDaAbertura))
                return L($"{use} Listen to the emergency radio", $"{use} Ouvir o rádio de emergência");
            if (aberturaDaOrla == AberturaDaOrla.Final && PertoDaAbertura(point, MesaDaAbertura))
                return L($"{use} Finish soundcheck", $"{use} Encerrar passagem de som");
            return "";
        }

        private bool AtualizarAberturaDaOrla(bool use)
        {
            if (!AberturaAtiva) return false;
            Vector3 pos = player.transform.position;
            if (session.Online || session.Hosting || session.Connecting || (pos - OrlaDaAbertura).sqrMagnitude > (aberturaDaOrla == AberturaDaOrla.Saida ? 155f*155f : 90f*90f))
            { EncerrarAberturaDaOrla(false); return false; }
            bool dudaVisivel = dudaDaAbertura?.AnimateDistance(HarborCharacter.Motion.Idle,
                (pos-MesaDaAbertura).sqrMagnitude, essencial: interlocutorDaOrla == dudaDaAbertura) == true;
            bool liaVisivel = liaDaAbertura?.AnimateDistance(HarborCharacter.Motion.Idle,
                (pos-EnergiaDaAbertura).sqrMagnitude, essencial: interlocutorDaOrla == liaDaAbertura) == true;
            if (dudaVisivel && aberturaDaOrla is AberturaDaOrla.Mesa or AberturaDaOrla.Final && (pos-MesaDaAbertura).sqrMagnitude < 14f*14f)
                dudaDaAbertura?.PausaDePedestre(3, Mathf.Repeat(Time.time,2.6f), 2.6f);
            if (liaVisivel && aberturaDaOrla == AberturaDaOrla.Energia && (pos-EnergiaDaAbertura).sqrMagnitude < 14f*14f)
                liaDaAbertura?.PausaDePedestre(4, Mathf.Repeat(Time.time,2.1f), 2.1f);
            AnimarConversaDaOrla(pos);
            if (aberturaDaOrla == AberturaDaOrla.Escutar && PertoDaAbertura(pos, MesaDaAbertura))
            {
                somDaAbertura.Stop();
                luzDaAbertura.enabled = false;
                effects.PlayAt(CostaEffects.Cue.PanelClose, MesaDaAbertura, .48f);
                aberturaDaOrla = AberturaDaOrla.Escolher;
                ReagirNaOrla(liaDaAbertura, -.62f);
                ShowWorldNotice(L("Lia: The stage went dark. The sound desk and the power box are both here.",
                    "Lia: Apagou tudo. Dá pra tentar na mesa ou conferir o quadro ali do lado."));
                return false;
            }
            if (aberturaDaOrla == AberturaDaOrla.Saida)
            {
                float distancia = (pos - SaidaDaAbertura).sqrMagnitude;
                // Quando entrar de carro pelo lado vigiado, usa a perseguição
                // do mundo existente. O trajeto a pé continua possível.
                if (!perseguiuNaAbertura && car != null && CanUseDrivingControls &&
                    distancia > 64f && distancia < 32f * 32f && !pursuit && wantedLevel == 0)
                {
                    perseguiuNaAbertura = true;
                    wantedLevel = 1;
                    StartPursuit(.7f);
                    ShowWorldNotice(L("A patrol spotted the car. Shake it off.", "A patrulha viu o carro. Despista ela."));
                }
                if (distancia <= 6f * 6f && wantedLevel == 0 && !pursuit)
                    EncerrarAberturaDaOrla(true);
                return false;
            }
            if (!use || car != null || !grounded) return false;
            if (aberturaDaOrla == AberturaDaOrla.Escolher)
            {
                if (!PertoDaAbertura(pos, MesaDaAbertura) && !PertoDaAbertura(pos, EnergiaDaAbertura)) return false;
                pelaTecnica = PertoDaAbertura(pos, EnergiaDaAbertura);
                aberturaDaOrla = pelaTecnica ? AberturaDaOrla.Energia : AberturaDaOrla.Mesa;
                if (!pelaTecnica)
                {
                    effects.PlayAt(CostaEffects.Cue.Lock, MesaDaAbertura, .44f);
                    ShowWorldNotice(L("Duda: It is back on. Give the PA one quick test.", "Duda: Voltou o sinal. Testa a mesa rapidinho."));
                    return true;
                }
            }
            if (aberturaDaOrla == AberturaDaOrla.Energia && PertoDaAbertura(pos, EnergiaDaAbertura) ||
                aberturaDaOrla == AberturaDaOrla.Mesa && PertoDaAbertura(pos, MesaDaAbertura))
            {
                effects.PlayAt(CostaEffects.Cue.PanelOpen, pos, .52f);
                luzDaAbertura.enabled = true;
                if (somDaAbertura.clip != null) somDaAbertura.Play();
                aberturaDaOrla = AberturaDaOrla.Recado;
                ReagirNaOrla(pelaTecnica ? liaDaAbertura : dudaDaAbertura, -.75f);
                GravarEtapaDaOrla(1);
                radioDoRecado.SetActive(true);
                effects.PlayAt(CostaEffects.Cue.PanelClose, RecadoDaAbertura, .38f);
                ShowWorldNotice(pelaTecnica
                    ? L("Lia: This wasn't an outage. Someone cut the stage cable.", "Lia: Não foi pane. Alguém cortou o cabo do palco.")
                    : L("Duda: The desk recorded someone giving orders. Check the radio.", "Duda: A mesa gravou alguém dando ordens. Confere o rádio."));
                return true;
            }
            if (aberturaDaOrla == AberturaDaOrla.Recado && PertoDaAbertura(pos, RecadoDaAbertura))
            {
                radioDoRecado.SetActive(false);
                aberturaDaOrla = AberturaDaOrla.Final;
                ReagirNaOrla(dudaDaAbertura, .7f);
                GravarEtapaDaOrla(2);
                void MostrarRecado() => ShowWorldNotice(L("Radio: Clear the quay. Varela wants the manifest gone.",
                    "Rádio: Esvaziem o cais. Varela quer o manifesto sumido."));
                if (!ExibirPlanoDaOrla(false, MostrarRecado)) MostrarRecado();
                return true;
            }
            if (aberturaDaOrla == AberturaDaOrla.Final && PertoDaAbertura(pos, MesaDaAbertura))
            {
                aberturaDaOrla = AberturaDaOrla.Saida;
                ShowWorldNotice(L("Duda: Take the crossing. The avenue is under watch.",
                    "Duda: Vai pelo cruzamento. Tão vigiando a avenida."));
                return true;
            }
            return false;
        }

        private void AtualizarSomDaAbertura(bool ouvir)
        {
            if (somDaAbertura != null && somDaAbertura.isPlaying)
                somDaAbertura.volume = Mathf.MoveTowards(somDaAbertura.volume, ouvir ? .35f : 0f,
                    Time.unscaledDeltaTime * 2.4f);
        }

        private void EncerrarAberturaDaOrla(bool completed)
        {
            if (!AberturaAtiva) return;
            aberturaDaOrla = AberturaDaOrla.Inativa;
            interlocutorDaOrla?.ClearExpression();
            interlocutorDaOrla = null;
            somDaAbertura.Stop();
            postoDaAbertura.SetActive(false);
            if (!completed) return;
            PlayerPrefs.SetInt(ChaveDaAbertura, pelaTecnica ? 2 : 1);
            GravarEtapaDaOrla(0);
            Vector3? cais = campaignRunner?.Objective;
            if (!cais.HasValue && CostaCampaign.TryPoint("cais", out Vector3 destino)) cais = destino;
            if (cais.HasValue) cityMap.Marcar(cais.Value, L("Low Tide · Santa Luz quay", "Maré Baixa · Cais de Santa Luz"));
            transitions.Begin(L("The last transmission", "A última transmissão"), 3.6f, .11f,
                pelaTecnica ? L("Lia: I'll follow the cut cable. Rafa, head to the quay.",
                    "Lia: Eu sigo o cabo cortado. Rafa, vai pro cais.") :
                    L("Duda: Keep that transmission quiet. Meet me at the quay.",
                    "Duda: Não espalha o que ouviu. Me encontra no cais."));
        }
    }
}
