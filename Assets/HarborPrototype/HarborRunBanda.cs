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
        private int palcoComSom = -1;
        private int ultimoQuadroDaBanda = -1;
        private uint revisaoDaBandaSolo;
        private CostaBanda.Vista bandaSoloVista, bandaVistaAnterior;
        private float bandaVistaEm;
        // IMGUI redesenha a mesma batida várias vezes. Guarde só as duas linhas visíveis.
        private string prefixoDaBanda, marcadorDaBanda, horaDaBatida, textoDaBatida;
        private int valorDaBanda, instrumentoDaBatida, alvoDaBatida;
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
                int quadro = Time.frameCount;
                uint revisao = bandaSolo.RevisaoDaVista;
                // Para guarda um retrato da fase, mas referencia os arrays da banda.
                // Uma mutação no mesmo quadro pode tornar o retrato incoerente.
                if (ultimoQuadroDaBanda != quadro || revisaoDaBandaSolo != revisao)
                {
                    ultimoQuadroDaBanda = quadro;
                    revisaoDaBandaSolo = revisao;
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
            Vector3 palco = CostaBanda.Locais[2];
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
                !deathScreen.BlocksGameplay && !FalhaDaCampanhaAtiva &&
                cinematics?.Active != true && !CampaignShowcaseActive && football == null &&
                minigames?.BlocksWorld != true && secondPlayer == null && wantedLevel == 0 &&
                !FreteAtivo && (overlay == FieldOverlay.None || overlay == FieldOverlay.Banda) &&
                HorarioDaNoiteDoMirante(InteriorHour) &&
                (player.transform.position - CostaBanda.Locais[2]).sqrMagnitude <= 28f * 28f &&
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
            if (ambienteDoMirante.clip != null && agora >= proximaConversaDoMirante && !AudioDePrimeiroPlano &&
                (player.transform.position - ambienteDoMirante.transform.position).sqrMagnitude < 15f * 15f &&
                CostaAudioMix.TentarConversa(2, ambienteDoMirante.clip))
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

        private bool PodeEnsaiarEmPalcoPublico => worldReady && enteredRun && IsSinglePlayer &&
            CampanhaPrincipalPausada && secondPlayer == null && !trocandoSlot && !worldLoading && !worldLoadFailed &&
            !inMenu && !pausedForFocus && !aplicativoSuspenso && !photoActive && !pursuit && wantedLevel == 0 &&
            !deathScreen.BlocksGameplay && !CenaLocalIsolada && !AberturaAtiva && !UsandoPlanoSolo &&
            !OutroTrabalhoSantaLuzAtivo && car == null && !EstouNaLancha && !Mergulhando &&
            CurrentSeat < 0 && CurrentLift < 0 && overlay == FieldOverlay.Banda;

        private void AtualizarPalcos()
        {
            if (bandaSolo.EnsaioPublicoSolo && !PodeEnsaiarEmPalcoPublico)
                bandaSolo.CancelarEnsaioPublico();
            float agora = Time.unscaledTime;
            if (!session.Online)
            {
                int local = bandaSolo.LocalAtivo;
                if (local >= 0 && CostaBanda.Perto(player.transform.position) != local)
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
                PararSomDePalco();
                sessaoDaBanda = 0;
                return;
            }
            if (banda.id != sessaoDaBanda)
            {
                PararSomDePalco();
                sessaoDaBanda = banda.id;
                ultimoPulsoDaBanda = -1;
                Array.Clear(ultimasNotasDaBanda, 0, ultimasNotasDaBanda.Length);
            }
            float tempo = TempoDaBanda(banda);
            int pulso = banda.fase == CostaBanda.Fase.Tocando && tempo >= 0f
                ? Mathf.FloorToInt(tempo / CostaBanda.Intervalo) : -1;
            AudioSource som = audioDosPalcos[banda.local];
            if (som == null || (followCamera.transform.position - CostaBanda.Locais[banda.local]).sqrMagnitude > 25f * 25f)
            {
                // As notas têm uma componente 2D; a distância só impediria
                // disparos novos, não o final de um PlayOneShot já iniciado.
                PararSomDePalco();
                if (pulso is >= 0 and < CostaBanda.Batidas) ultimoPulsoDaBanda = pulso;
                Array.Copy(banda.sequencias, ultimasNotasDaBanda, ultimasNotasDaBanda.Length);
                return;
            }
            if (palcoComSom != banda.local)
            {
                PararSomDePalco();
                palcoComSom = banda.local;
            }
            som.volume = CostaAudioMix.GanhoLocalDaMusica;
            if (pulso is >= 0 and < CostaBanda.Batidas && pulso != ultimoPulsoDaBanda)
            {
                ultimoPulsoDaBanda = pulso;
                som.PlayOneShot(NotaDePalco(0, 1), .17f);
            }
            for (int i = 0; i < CostaBanda.Instrumentos; i++)
                if (banda.sequencias[i] != ultimasNotasDaBanda[i] && banda.notas[i] is >= 0 and < 3)
                {
                    ultimasNotasDaBanda[i] = banda.sequencias[i];
                    som.PlayOneShot(NotaDePalco(i, banda.notas[i]), .66f);
                }
        }

        private void PararSomDePalco()
        {
            if (palcoComSom < 0) return;
            AudioSource fonte = audioDosPalcos[palcoComSom];
            palcoComSom = -1;
            if (fonte != null) fonte.Stop();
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
            PararSomDePalco();
            if (publicoDoMirante != null)
                foreach (HarborCharacter pessoa in publicoDoMirante)
                    pessoa.Release();
            foreach (AudioClip clip in notasDaBanda)
                if (clip != null)
                    Destroy(clip);
        }

        private void DesenharBanda()
        {
            var banda = BandaAtual;
            int eu = session.Online ? session.Local.id : 1;
            DrawServiceFrame(CostaBanda.Local(palcoAberto), 362);
            if (banda != null && banda.local != palcoAberto)
                GUI.Label(new Rect(22, 70, 566, 28), L("The band is playing at another venue.", "A banda está em outro palco."));
            else if (banda?.fase == CostaBanda.Fase.Tocando)
                DesenharRitmo(banda, eu);
            else if (banda?.fase == CostaBanda.Fase.Resultado)
                GUI.Label(new Rect(22, 64, 566, 28), MarcadorDaBanda(banda.notasCertas));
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

        private void DesenharInscricaoDaBanda(CostaBanda.Vista banda, int eu)
        {
            bool ensaioPublico = palcoAberto > 0 && PodeEnsaiarEmPalcoPublico;
            if (palcoAberto > 0 && !session.Online && !ensaioPublico)
            {
                GUI.Label(new Rect(22, 70, 560, 28), L("Public rehearsal is available in solo Free Roam.",
                    "Ensaio público disponível no Modo Livre solo."));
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
            GUI.enabled = enabled && banda?.lider == eu && (palcoAberto == 0 || presentes >= 2 || ensaioPublico);
            if (CostaUi.Button(new Rect(22, 143, 270, 42), ensaioPublico ? L("Start solo rehearsal","Começar ensaio solo") :
                L("Begin performance", "Começar apresentação"), serviceButton) && banda != null)
            {
                if (session.Online) session.Request("banda_iniciar", banda.id);
                else bandaSolo.Iniciar(eu, banda.id, Time.unscaledTime, permitirEnsaioPublico: ensaioPublico);
            }
            GUI.enabled = enabled;
            bool inscrito = banda != null && Array.IndexOf(banda.musicos, eu) >= 0;
            if (inscrito && CostaUi.Button(new Rect(309, 143, 274, 42), L("Leave band", "Sair da banda"), serviceButton))
            {
                if (session.Online) session.Request("banda_sair");
                else bandaSolo.Sair(eu);
            }
            string aviso = !inscrito
                ? presentes >= CostaBanda.Instrumentos
                    ? L("All instruments are taken.", "Todos os instrumentos estão ocupados.")
                    : L("Choose a free instrument.", "Escolha um instrumento livre.")
                : ensaioPublico ? L("Practice only · No payouts.", "Só ensaio · Sem prêmio.")
                : palcoAberto > 0 && presentes < 2
                    ? L($"Musicians: {presentes}/2 to start.", $"Músicos: {presentes}/2 para começar.")
                    : banda.lider != eu ? L("Waiting for the band leader.", "Aguardando o líder da banda.") : "";
            if (aviso.Length > 0) menu.GaragemTexto(new Rect(22, 193, 561, 24), aviso);
        }

        private string MarcadorDaBanda(int valor, bool contagem = false)
        {
            string prefixo = contagem ? L("Starting in ", "Começa em ") : L("Band score · ", "Placar da banda · ");
            if (prefixo != prefixoDaBanda || valor != valorDaBanda)
            {
                prefixoDaBanda = prefixo;
                valorDaBanda = valor;
                marcadorDaBanda = $"{prefixo}{valor}";
            }
            return marcadorDaBanda;
        }

        private void DesenharRitmo(CostaBanda.Vista banda, int eu)
        {
            int instrumento = Array.IndexOf(banda.musicos, eu);
            float tempo = TempoDaBanda(banda);
            if (tempo < -.28f)
            {
                GUI.Label(new Rect(22, 64, 568, 30), MarcadorDaBanda(Mathf.CeilToInt(-tempo), contagem: true));
                return;
            }
            GUI.Label(new Rect(22, 63, 570, 32), MarcadorDaBanda(banda.notasCertas));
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
            if (hora != horaDaBatida || instrumento != instrumentoDaBatida || alvo != alvoDaBatida)
            {
                horaDaBatida = hora;
                instrumentoDaBatida = instrumento;
                alvoDaBatida = alvo;
                textoDaBatida = $"{CostaBanda.Instrumento(instrumento)} · {alvo + 1}/{CostaBanda.Batidas} · {hora}";
            }
            GUI.Label(new Rect(22, 99, 568, 30), textoDaBatida);
            Color cor = GUI.color;
            for (int i = 0; i < 3; i++)
            {
                GUI.color = i == notaCorreta ? (Mathf.Abs(ate) <= .23f ? HarborBlockout.Mint : HarborBlockout.Amber) : cor;
                string tecla = i == 0 ? "1" : i == 1 ? "2" : "3";
                bool tocar = CostaUi.Button(new Rect(22 + i * 187, 151, 178, 62), tecla, serviceButton, focusId: 0x6210001 + i);
                var teclado = Keyboard.current;
                if (Event.current.type == EventType.Repaint && teclado != null)
                    tocar |= i == 0 ? teclado.digit1Key.wasPressedThisFrame : i == 1 ? teclado.digit2Key.wasPressedThisFrame : teclado.digit3Key.wasPressedThisFrame;
                if (!tocar)
                    continue;
                if (session.Online) session.EnviarNota(banda.id, i);
                else bandaSolo.Tocar(eu, banda.id, i, Time.unscaledTime);
            }
            GUI.color = cor;
        }
    }
}
