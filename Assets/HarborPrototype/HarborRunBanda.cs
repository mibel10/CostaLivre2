using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaBanda bandaSolo = new();
        private readonly CostaAderecosVivos aderecosVivos = new();
        private readonly AudioSource[] audioDosPalcos = new AudioSource[3];
        private readonly AudioClip[,] notasDaBanda = new AudioClip[3, 3];
        private readonly int[] ultimasNotasDaBanda = new int[3];
        private int sessaoDaBanda, palcoAberto, ultimoPulsoDaBanda = -1;
        private int ultimoQuadroDaBanda = -1;
        private CostaBanda.Vista bandaSoloVista, bandaVistaAnterior;
        private float bandaVistaEm;
        private const float InicioDaNoiteDoMirante = 20f, FimDaNoiteDoMirante = 22f;
        private GameObject noiteDoMirante;
        private HarborCharacter[] publicoDoMirante;
        private Light luzDoMirante;
        private AudioSource ambienteDoMirante;
        private float proximaConversaDoMirante;

        internal static bool HorarioDaNoiteDoMirante(float hora) =>
            hora >= InicioDaNoiteDoMirante && hora < FimDaNoiteDoMirante;

        private bool NoiteDoMiranteAtiva => noiteDoMirante != null && noiteDoMirante.activeSelf;

        private CostaBanda.Vista BandaAtual
        {
            get
            {
                if (session.Online)
                    return session.BandaRecebida;
                if (ultimoQuadroDaBanda != Time.frameCount)
                {
                    ultimoQuadroDaBanda = Time.frameCount;
                    bandaSoloVista = bandaSolo.Para(Time.unscaledTime);
                }
                return bandaSoloVista;
            }
        }

        private void MontarPalcos()
        {
            for (int i = 0; i < CostaBanda.Locais.Length; i++)
            {
                Vector3 p = CostaBanda.Locais[i];
                if (i > 0)
                {
                    harbor.Box("Piso do palco", p + new Vector3(0, .02f, 1.65f), new(4.9f, .04f, 3.1f), new(.24f,.19f,.14f), bake: false);
                    var placa = harbor.Sign(CostaBanda.Local(i), p + new Vector3(0, 2.28f, 2.85f), .47f, HarborBlockout.Amber);
                    if (placa != null)
                        aderecosVivos.Adicionar(placa.gameObject, CostaAderecosVivos.Tipo.Placa);
                }
                var tecido = harbor.Box("Tecido do palco", p + new Vector3(1.7f, 1.39f, 2.52f), new(.52f, 1.3f, .08f),
                    new(.19f,.58f,.54f), finish: HarborBlockout.Finish.Tecido, bake: false);
                aderecosVivos.Adicionar(tecido, CostaAderecosVivos.Tipo.Tecido);
                AudioSource fonte = new GameObject("Som do palco").AddComponent<AudioSource>();
                fonte.transform.SetParent(transform, false);
                fonte.transform.position = p + Vector3.up * .7f;
                CostaAudioMix.Roteiar(fonte, CostaAudioMix.Canal.Musica);
                fonte.playOnAwake = false;
                fonte.dopplerLevel = 0f;
                fonte.spatialBlend = .83f;
                fonte.rolloffMode = AudioRolloffMode.Linear;
                fonte.minDistance = 3f;
                fonte.maxDistance = 24f;
                audioDosPalcos[i] = fonte;
            }
        }

        private void MontarNoiteDoMirante()
        {
            Vector3 palco = CostaBanda.Locais[PalcoDoRefrao];
            noiteDoMirante = new GameObject("Noite do Mirante");
            Transform raiz = noiteDoMirante.transform;
            raiz.SetParent(transform, false);
            bool android = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android;
            publicoDoMirante = new HarborCharacter[android ? 3 : 5];
            Color[] roupas = { new(.23f, .55f, .55f), new(.68f, .38f, .29f), new(.48f, .34f, .64f) };
            for (int i = 0; i < publicoDoMirante.Length; i++)
            {
                int coluna = i % 3;
                Vector3 posicao = palco + new Vector3(-2.8f + coluna * 1.2f, 0, -3.9f - i / 3 * 1.45f);
                var pessoa = harbor.Person("Público do Mirante", raiz, posicao, roupas[coluna]);
                pessoa.Root.rotation = Quaternion.LookRotation(palco + Vector3.forward * 1.6f - posicao);
                pessoa.Animate(HarborCharacter.Motion.Idle, snap: true);
                publicoDoMirante[i] = pessoa;
            }

            Color quente = new(1f, .63f, .31f);
            Color fria = new(.30f, .72f, .88f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 ponto = palco + new Vector3(lado * 2.28f, 1.11f, 2.55f);
                Color cor = lado < 0 ? fria : quente;
                var luminariaDeCena = harbor.Part(raiz, PrimitiveType.Cube, "Coluna luminosa", ponto, new(.07f, 2.08f, .08f), cor);
                var renderer = luminariaDeCena.GetComponent<Renderer>();
                renderer.sharedMaterial = harbor.MaterialNeon(cor);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            TextMesh placa = harbor.Sign("NOITE NO MIRANTE", palco + new Vector3(0, 2.65f, 2.79f), .23f, quente);
            if (placa != null)
                placa.transform.SetParent(raiz, true);

            var cabine = new GameObject("Ambiência da plateia").transform;
            cabine.SetParent(raiz, false);
            cabine.position = palco + new Vector3(-1.5f, 1.4f, -4.3f);
            ambienteDoMirante = cabine.gameObject.AddComponent<AudioSource>();
            CostaAudioMix.Roteiar(ambienteDoMirante, CostaAudioMix.Canal.Ambiente);
            ambienteDoMirante.playOnAwake = false;
            ambienteDoMirante.clip = Resources.Load<AudioClip>("Harbor/CityAudio/Conversation2");
            ambienteDoMirante.spatialBlend = 1f;
            ambienteDoMirante.dopplerLevel = 0f;
            ambienteDoMirante.rolloffMode = AudioRolloffMode.Linear;
            ambienteDoMirante.minDistance = 2f;
            ambienteDoMirante.maxDistance = 15f;
            ambienteDoMirante.volume = .22f;

            var luminaria = new GameObject("Luz do Mirante").transform;
            luminaria.SetParent(raiz, false);
            luminaria.position = palco + new Vector3(0, 3.1f, 1.16f);
            luzDoMirante = luminaria.gameObject.AddComponent<Light>();
            luzDoMirante.type = LightType.Point;
            luzDoMirante.color = quente;
            luzDoMirante.range = android ? 5.2f : 7.2f;
            luzDoMirante.shadows = LightShadows.None;
        }

        private void AtualizarNoiteDoMirante()
        {
            bool podeAparecer = worldReady && enteredRun && !inMenu && !aplicativoSuspenso && !trocandoSlot &&
                !pausedForFocus && Application.isFocused && IsSinglePlayer &&
                !desafioDeRitmo.Ativo && !deathScreen.BlocksGameplay && !FalhaDaCampanhaAtiva &&
                cinematics?.Active != true && !CampaignShowcaseActive && football == null &&
                minigames?.BlocksWorld != true && secondPlayer == null && wantedLevel == 0 &&
                !FreteAtivo && (overlay == FieldOverlay.None || overlay == FieldOverlay.Banda) &&
                HorarioDaNoiteDoMirante(InteriorHour) &&
                (player.transform.position - CostaBanda.Locais[PalcoDoRefrao]).sqrMagnitude <= 28f * 28f &&
                BandaAtual == null;
            if (!podeAparecer)
            {
                OcultarNoiteDoMirante();
                return;
            }
            if (noiteDoMirante == null)
                MontarNoiteDoMirante();
            if (!noiteDoMirante.activeSelf)
                noiteDoMirante.SetActive(true);
            float agora = Time.unscaledTime;
            luzDoMirante.intensity = 2.45f + .4f * Mathf.Sin(agora * .63f);
            if (ambienteDoMirante.clip != null && agora >= proximaConversaDoMirante)
            {
                ambienteDoMirante.Play();
                proximaConversaDoMirante = agora + Mathf.Max(8f, ambienteDoMirante.clip.length + 4f);
            }
            Vector3 observador = followCamera.transform.position;
            foreach (HarborCharacter pessoa in publicoDoMirante)
                pessoa.AnimateDistance(HarborCharacter.Motion.Idle, (observador - pessoa.Root.position).sqrMagnitude);
        }

        private void OcultarNoiteDoMirante()
        {
            if (!NoiteDoMiranteAtiva)
                return;
            ambienteDoMirante.Stop();
            noiteDoMirante.SetActive(false);
        }

        private bool PertoDoShow() => car == null && !session.UsesChaosRounds && CostaBanda.Perto(player.transform.position) > 0;

        private bool UsarPalco()
        {
            if (!PertoDoShow())
                return false;
            AbrirBanda(CostaBanda.Perto(player.transform.position));
            return true;
        }

        private void AbrirBanda(int palco)
        {
            palcoAberto = palco;
            OpenOverlay(FieldOverlay.Banda);
        }

        private void AtualizarPalcos()
        {
            float agora = Time.unscaledTime;
            if (!session.Online)
            {
                var solo = BandaAtual;
                if (solo != null && CostaBanda.Perto(player.transform.position) != solo.local)
                    bandaSolo.Sair(1);
                bandaSolo.Atualizar(agora);
            }
            var banda = BandaAtual;
            if (!ReferenceEquals(bandaVistaAnterior, banda))
            {
                bandaVistaAnterior = banda;
                bandaVistaEm = agora;
            }
            if (banda == null)
            {
                sessaoDaBanda = 0;
                return;
            }
            if (banda.id != sessaoDaBanda)
            {
                sessaoDaBanda = banda.id;
                ultimoPulsoDaBanda = -1;
                Array.Clear(ultimasNotasDaBanda, 0, ultimasNotasDaBanda.Length);
            }
            if ((followCamera.transform.position - CostaBanda.Locais[banda.local]).sqrMagnitude > 25f * 25f)
                return;
            AudioSource som = audioDosPalcos[banda.local];
            float tempo = TempoDaBanda(banda);
            if (banda.fase == CostaBanda.Fase.Tocando && tempo >= 0)
            {
                int pulso = Mathf.FloorToInt(tempo / CostaBanda.Intervalo);
                if (pulso < CostaBanda.Batidas && pulso != ultimoPulsoDaBanda)
                {
                    ultimoPulsoDaBanda = pulso;
                    som.PlayOneShot(NotaDePalco(0, 1), .17f);
                }
            }
            for (int i = 0; i < CostaBanda.Instrumentos; i++)
                if (banda.sequencias[i] != ultimasNotasDaBanda[i] && banda.notas[i] is >= 0 and < 3)
                {
                    ultimasNotasDaBanda[i] = banda.sequencias[i];
                    som.PlayOneShot(NotaDePalco(i, banda.notas[i]), .66f);
                }
        }

        private float TempoDaBanda(CostaBanda.Vista banda) => banda.tempo +
            (session.Online && banda.fase == CostaBanda.Fase.Tocando ? Mathf.Min(.22f, Time.unscaledTime - bandaVistaEm) : 0f);

        private AudioClip NotaDePalco(int instrumento, int nota)
        {
            if (notasDaBanda[instrumento, nota] != null)
                return notasDaBanda[instrumento, nota];
            const int hz = 22050;
            float tom = (instrumento == 0 ? 105f : instrumento == 1 ? 110f : 277.18f) * Mathf.Pow(2f, nota * 2f / 12f);
            var amostras = new float[instrumento == 0 ? 3308 : 6615];
            for (int i = 0; i < amostras.Length; i++)
            {
                float t = i / (float)hz;
                float fundamental = Mathf.Sin(t * tom * Mathf.PI * 2f);
                float parcial = Mathf.Sin(t * tom * (instrumento == 0 ? 16f : 4f) * Mathf.PI);
                amostras[i] = (fundamental * .67f + parcial * .19f) * Mathf.Min(1f, t * 340f) *
                    Mathf.Exp(-t * (instrumento == 0 ? 31f : 15f)) * (1f - i / (float)amostras.Length);
            }
            AudioClip clip = AudioClip.Create($"Instrumento {instrumento + 1} · nota {nota + 1}", amostras.Length, 1, hz, false);
            clip.SetData(amostras, 0);
            notasDaBanda[instrumento, nota] = clip;
            return clip;
        }

        private void LiberarNotasDaBanda()
        {
            PararCalibracaoDoRefrao();
            if (clipCalibracao != null) Destroy(clipCalibracao);
            if (publicoDoMirante != null)
                foreach (HarborCharacter pessoa in publicoDoMirante)
                    pessoa.Release();
            foreach (AudioClip clip in notasDaBanda)
                if (clip != null)
                    Destroy(clip);
        }

        private void DesenharBanda()
        {
            if (palcoAberto == PalcoDoRefrao && !session.Online)
            {
                DesenharRefraoSolo();
                return;
            }

            var banda = BandaAtual;
            int eu = session.Online ? session.Local.id : 1;
            DrawServiceFrame(CostaBanda.Local(palcoAberto), 362);
            if (banda != null && banda.local != palcoAberto)
                GUI.Label(new Rect(22, 70, 566, 28), L("The band is playing at another venue.", "A banda está em outro palco."));
            else if (banda?.fase == CostaBanda.Fase.Tocando)
                DesenharRitmo(banda, eu);
            else if (banda?.fase == CostaBanda.Fase.Resultado)
                GUI.Label(new Rect(22, 64, 566, 28), L($"Band score · {banda.notasCertas}", $"Placar da banda · {banda.notasCertas}"));
            else
                DesenharInscricaoDaBanda(banda, eu);

            if (palcoAberto == 0)
                for (int i = 1; i < CostaBanda.Locais.Length; i++)
                    if (CostaUi.Button(new Rect(22 + (i - 1) * 288, 304, 273, 35), L("Mark ", "Marcar ") + CostaBanda.Local(i), serviceButton))
                    {
                        cityMap.Marcar(CostaBanda.Locais[i], CostaBanda.Local(i));
                        CloseOverlay();
                    }
            EndServiceFrame();
        }

        private readonly CostaCalibracaoRitmica calibracaoRefrao = new();
        private AudioSource fonteCalibracao;
        private AudioClip clipCalibracao;
        private bool calibrandoRefrao;
        private string resultadoCalibracao;
        private double ultimoCliqueCalibracao;

        private void PararCalibracaoDoRefrao()
        {
            calibrandoRefrao = false;
            if (fonteCalibracao != null) fonteCalibracao.Stop();
        }

        private void IniciarCalibracaoDoRefrao()
        {
            const int hz = 22050;
            if (clipCalibracao == null)
            {
                var pcm = new float[(int)Math.Ceiling((CostaCalibracaoRitmica.Total - .4) * CostaCalibracaoRitmica.Periodo * hz)];
                for (int i = 0; i < CostaCalibracaoRitmica.Total; i++)
                {
                    int pos = (int)Math.Round(i * CostaCalibracaoRitmica.Periodo * hz);
                    for (int x = 0; x < hz / 36; x++)
                    {
                        double envelope = Math.Min(1, x / 35d) * Math.Exp(-x / 115d);
                        pcm[pos + x] = (float)(Math.Sin(x * (2 * Math.PI) * 1000 / hz) * envelope * .55);
                    }
                }
                clipCalibracao = AudioClip.Create("Pulso de calibração", pcm.Length, 1, hz, false);
                if (!clipCalibracao.SetData(pcm, 0))
                {
                    Destroy(clipCalibracao);
                    clipCalibracao = null;
                    resultadoCalibracao = L("Audio unavailable.", "Áudio indisponível.");
                    return;
                }
            }
            if (fonteCalibracao == null)
            {
                fonteCalibracao = gameObject.AddComponent<AudioSource>();
                fonteCalibracao.playOnAwake = false;
                fonteCalibracao.spatialBlend = 0;
                fonteCalibracao.clip = clipCalibracao;
                CostaAudioMix.Roteiar(fonteCalibracao, CostaAudioMix.Canal.Efeitos);
            }
            resultadoCalibracao = null;
            ultimoCliqueCalibracao = double.NegativeInfinity;
            calibracaoRefrao.Iniciar(AudioSettings.dspTime + .6);
            fonteCalibracao.PlayScheduled(calibracaoRefrao.Inicio);
            calibrandoRefrao = true;
        }

        private void DesenharCalibracaoDoRefrao()
        {
            double agora = AudioSettings.dspTime;
            if (calibrandoRefrao && !Application.isFocused)
            {
                PararCalibracaoDoRefrao();
                resultadoCalibracao = L("Calibration interrupted.", "Calibração interrompida.");
            }
            if (calibrandoRefrao && agora >= calibracaoRefrao.Fim)
            {
                PararCalibracaoDoRefrao();
                if (calibracaoRefrao.Estimar(out int ms))
                {
                    PlayerPrefs.SetInt("costa.refrao.latencia", ms);
                    PlayerPrefs.Save();
                    resultadoCalibracao = L($"Measured offset: {ms:+0;-0;0} ms", $"Atraso estimado: {ms:+0;-0;0} ms");
                }
                else
                    resultadoCalibracao = L("Not enough consistent taps. Try again.", "Poucos toques consistentes. Tente outra vez.");
            }
            string texto = calibrandoRefrao
                ? L($"Tap on each sound · {calibracaoRefrao.Capturadas}/10", $"Toque a cada som · {calibracaoRefrao.Capturadas}/10")
                : resultadoCalibracao ?? L("Use this device's usual audio output.", "Use a saída de áudio com que você costuma jogar.");
            GUI.Label(new Rect(264, 331, 323, 35), texto);
            if (CostaUi.Button(new Rect(22, 326, 220, 44),
                calibrandoRefrao ? L("TAP ON THE BEEP", "TOQUE NO BIP") : L("Measure latency", "Medir latência"), serviceButton))
            {
                if (!calibrandoRefrao) IniciarCalibracaoDoRefrao();
                else if (agora - ultimoCliqueCalibracao > .07 && calibracaoRefrao.Tocar(agora))
                    ultimoCliqueCalibracao = agora;
            }
        }

        private void DesenharRefraoSolo()
        {
            string nome = NomeDoDesafio(CostaDesafioDeRitmo.Missao.Refrao);
            DrawServiceFrame(nome, 392);
            GUI.Label(new Rect(22, 59, 570, 26),
                L("Join Manon and Daniela on Lookout Stage.", "Complete o trio com Manon e Daniela no Palco do Mirante."));
            bool perto = CostaBanda.Perto(player.transform.position) == PalcoDoRefrao;
            bool disponivel = perto && PodeIniciarDesafio && !calibrandoRefrao;
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && disponivel;
            bool iniciar = CostaUi.Button(new Rect(22, 96, 330, 42),
                L("Play Last Chorus (KATSEYE)", "Jogar Último Refrão (KATSEYE)"), serviceButton);
            GUI.enabled = habilitado;
            if (!disponivel)
                GUI.Label(new Rect(22, 148, 570, 27), perto ? RequisitoDoDesafio() :
                    L("Get closer to the stage.", "Aproxime-se do palco."));
            GUI.Label(new Rect(22, 174, 570, 26), NoiteDoMiranteAtiva
                ? L("Lookout Night · the audience has arrived", "Noite no Mirante · o público já chegou")
                : L("Lookout Night · every evening, 20:00–22:00", "Noite no Mirante · todo dia, das 20h às 22h"));
            bool marcarRoda = NoiteDoMiranteAtiva && CostaUi.Button(new Rect(22, 215, 330, 36),
                L("Mark the Ferris wheel", "Marcar a roda-gigante"), serviceButton);
            string nivel = dificuldadeDoRefrao switch
            {
                CostaPulsoMusical.Nivel.Assistido => L("Assisted", "Assistido"),
                CostaPulsoMusical.Nivel.Expert => L("Expert", "Especialista"),
                _ => L("Normal", "Normal")
            };
            if (CostaUi.Button(new Rect(22, 269, 222, 37), L("Timing: ", "Ritmo: ") + nivel, serviceButton))
            {
                PlayerPrefs.SetInt("costa.refrao.nivel", ((int)dificuldadeDoRefrao + 1) % 3);
                PlayerPrefs.Save();
            }
            if (CostaUi.Button(new Rect(256, 269, 65, 37), "−10", serviceButton))
            {
                PlayerPrefs.SetInt("costa.refrao.latencia", CostaPulsoMusical.Milissegundos(atrasoDoRefrao - 10));
                PlayerPrefs.Save();
            }
            if (CostaUi.Button(new Rect(330, 269, 65, 37), "+10", serviceButton))
            {
                PlayerPrefs.SetInt("costa.refrao.latencia", CostaPulsoMusical.Milissegundos(atrasoDoRefrao + 10));
                PlayerPrefs.Save();
            }
            GUI.Label(new Rect(405, 273, 179, 28), L($"Offset {atrasoDoRefrao} ms", $"Latência {atrasoDoRefrao} ms"));
            DesenharCalibracaoDoRefrao();
            EndServiceFrame();
            if (marcarRoda)
            {
                cityMap.Marcar(CostaCity.ParkWheel, L("Ferris wheel", "Roda-gigante"));
                CloseOverlay();
            }
            if (iniciar)
            {
                CloseOverlay();
                IniciarDesafio(CostaDesafioDeRitmo.Missao.Refrao);
            }
        }

        private void DesenharInscricaoDaBanda(CostaBanda.Vista banda, int eu)
        {
            if (palcoAberto > 0 && !session.Online)
            {
                GUI.Label(new Rect(22, 70, 560, 28), L("Band concerts require two musicians in one room.",
                    "Shows da banda exigem dois músicos na mesma sala."));
                return;
            }
            bool enabled = GUI.enabled;
            int presentes = 0;
            for (int i = 0; i < CostaBanda.Instrumentos; i++)
            {
                int ocupante = banda?.musicos[i] ?? 0;
                if (ocupante > 0) presentes++;
                GUI.enabled = enabled && (ocupante == 0 || ocupante == eu);
                string rotulo = CostaBanda.Instrumento(i) + (ocupante == eu ? " ✓" : ocupante > 0 ? " · " + L("Taken", "Ocupado") : "");
                if (CostaUi.Button(new Rect(22 + i * 187, 77, 179, 46), rotulo, serviceButton))
                {
                    if (session.Online) session.Request("banda_inscrever", palcoAberto * 3 + i);
                    else bandaSolo.Inscrever(eu, palcoAberto, i, Time.unscaledTime);
                }
            }
            GUI.enabled = enabled && banda?.lider == eu && (palcoAberto == 0 || presentes >= 2);
            if (CostaUi.Button(new Rect(22, 143, 270, 42), L("Begin performance", "Começar apresentação"), serviceButton) && banda != null)
            {
                if (session.Online) session.Request("banda_iniciar", banda.id);
                else bandaSolo.Iniciar(eu, banda.id, Time.unscaledTime);
            }
            GUI.enabled = enabled;
            if (banda != null && Array.IndexOf(banda.musicos, eu) >= 0 &&
                CostaUi.Button(new Rect(309, 143, 274, 42), L("Leave band", "Sair da banda"), serviceButton))
            {
                if (session.Online) session.Request("banda_sair");
                else bandaSolo.Sair(eu);
            }
        }

        private void DesenharRitmo(CostaBanda.Vista banda, int eu)
        {
            int instrumento = Array.IndexOf(banda.musicos, eu);
            float tempo = TempoDaBanda(banda);
            if (tempo < -.28f)
            {
                GUI.Label(new Rect(22, 64, 568, 30), L($"Starting in {Mathf.CeilToInt(-tempo)}", $"Começa em {Mathf.CeilToInt(-tempo)}"));
                return;
            }
            GUI.Label(new Rect(22, 63, 570, 32), L($"Band score · {banda.notasCertas}", $"Placar da banda · {banda.notasCertas}"));
            if (instrumento < 0)
                return;
            int alvo = Mathf.Clamp(Mathf.RoundToInt(tempo / CostaBanda.Intervalo), 0, CostaBanda.Batidas - 1);
            if (alvo <= banda.batidas[instrumento])
                alvo++;
            if (alvo >= CostaBanda.Batidas)
                return;
            int notaCorreta = CostaBanda.NotaDaBatida(instrumento, alvo);
            float ate = alvo * CostaBanda.Intervalo - tempo;
            string hora = Mathf.Abs(ate) <= .23f ? L("NOW", "AGORA") : L("Next beat", "Próxima batida");
            GUI.Label(new Rect(22, 99, 568, 30), $"{CostaBanda.Instrumento(instrumento)} · {alvo + 1}/{CostaBanda.Batidas} · {hora}");
            Color cor = GUI.color;
            for (int i = 0; i < 3; i++)
            {
                GUI.color = i == notaCorreta ? (Mathf.Abs(ate) <= .23f ? HarborBlockout.Mint : HarborBlockout.Amber) : cor;
                bool tocar = CostaUi.Button(new Rect(22 + i * 187, 151, 178, 62), $"{i + 1}", serviceButton, focusId: 0x6210001 + i);
                var teclado = Keyboard.current;
                if (Event.current.type == EventType.Repaint && teclado != null)
                    tocar |= i == 0 ? teclado.digit1Key.wasPressedThisFrame : i == 1 ? teclado.digit2Key.wasPressedThisFrame : teclado.digit3Key.wasPressedThisFrame;
                if (!tocar)
                    continue;
                if (session.Online) session.EnviarNota(banda.id, i);
                else if (bandaSolo.Tocar(eu, banda.id, i, Time.unscaledTime))
                    ultimoQuadroDaBanda = -1;
            }
            GUI.color = cor;
        }
    }
}
