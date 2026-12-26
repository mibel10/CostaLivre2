using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaAudioDirector : MonoBehaviour
    {
        private AudioSource radio;
        private AudioClip squelchPadraoClip;
        private AudioClip squelchUrgenteClip;
        private AudioClip squelchLimpoClip;
        private AudioClip squelchFechamentoClip;
        private float nextRadio;
        private int lastWanted;
        private FaseProcura ultimaFase;
        private CostaDespachoPolicial despachoLocal;
        private CostaDespachoNet despachoVisivel;
        private int ultimaSeqRecebida;
        private float despachoAte;
        private float fecharPttEm;
        private int cacheSeq = -1;
        private bool cachePt;
        private string cacheTexto = "";
        private static readonly string[] radioPt = { "Central, suspeito em fuga.", "Todas as unidades, atenção.", "Código 2 na área.", "Reforço solicitado.", "Suspeito armado, cuidado." };
        private static readonly string[] radioEn = { "Central, suspect fleeing.", "All units, stand by.", "Code 2 in the area.", "Backup requested.", "Armed suspect, caution." };

        internal string TextoDespachoAtual
        {
            get
            {
                if (despachoVisivel.evento == (int)EventoDespachoPolicial.Nenhum || Time.unscaledTime >= despachoAte)
                    return "";
                bool pt = CostaText.Portuguese;
                if (cacheSeq != despachoVisivel.seq || cachePt != pt)
                {
                    cacheSeq = despachoVisivel.seq;
                    cachePt = pt;
                    cacheTexto = CostaDespachoPolicial.FormatarTexto(in despachoVisivel, pt);
                }
                return cacheTexto;
            }
        }

        internal void ResetDespacho()
        {
            despachoLocal.Reset();
            despachoVisivel = default;
            ultimaSeqRecebida = 0;
            despachoAte = 0f;
            fecharPttEm = 0f;
            cacheSeq = -1;
            cacheTexto = "";
            lastWanted = 0;
            ultimaFase = FaseProcura.Nenhuma;
        }

        internal void CancelarPttPendente() => fecharPttEm = 0f;

        internal void Tick(int wantedLevel, FaseProcura fase)
        {
            AtualizarFechamentoPtt(true);
            if (wantedLevel > 0 && (wantedLevel != lastWanted || fase != ultimaFase))
                nextRadio = Time.unscaledTime + (fase == FaseProcura.Contato ? 1f : 2.6f);
            lastWanted = wantedLevel;
            ultimaFase = fase;
            if (wantedLevel > 0 && Time.unscaledTime >= nextRadio)
            {
                nextRadio = Time.unscaledTime + (fase == FaseProcura.Contato ? Random.Range(7f, 12f) : Random.Range(11f, 16f));
                TocarClipe(EventoDespachoPolicial.ContatoVisual);
            }
        }

        internal void TickDespachoSolo(
            int estrelas,
            FaseProcura fase,
            int regiao,
            CategoriaVeiculoDespacho categoria,
            bool armado,
            bool swatAtiva,
            bool heliAtivo,
            bool permitirSom,
            bool presoOuMorto)
        {
            AtualizarFechamentoPtt(permitirSom);
            lastWanted = estrelas;
            ultimaFase = fase;
            if (despachoLocal.Atualizar(estrelas, fase, regiao, categoria, armado, swatAtiva, heliAtivo,
                    Time.unscaledTime, presoOuMorto))
                ExibirDespacho(despachoLocal.Atual, permitirSom);
        }

        internal void AplicarDespachoRemoto(in CostaDespachoNet despacho, bool permitirSom)
        {
            AtualizarFechamentoPtt(permitirSom);
            if (!CostaDespachoPolicial.ValidarDespachoNet(in despacho))
                return;
            if (despacho.evento == (int)EventoDespachoPolicial.Nenhum || despacho.seq <= ultimaSeqRecebida)
                return;
            ultimaSeqRecebida = despacho.seq;
            ExibirDespacho(in despacho, permitirSom);
        }

        private void ExibirDespacho(in CostaDespachoNet despacho, bool permitirSom)
        {
            despachoVisivel = despacho;
            cacheSeq = -1;
            despachoAte = Time.unscaledTime + 5.5f;
            if (permitirSom)
            {
                TocarClipe((EventoDespachoPolicial)despacho.evento);
                fecharPttEm = Time.unscaledTime + 1.35f;
            }
        }

        private void AtualizarFechamentoPtt(bool permitirSom = true)
        {
            if (!permitirSom)
            {
                fecharPttEm = 0f;
                return;
            }
            if (fecharPttEm > 0f && Time.unscaledTime >= fecharPttEm)
            {
                fecharPttEm = 0f;
                GarantirFonte();
                if (squelchFechamentoClip == null) squelchFechamentoClip = MakeSquelchFechamento();
                if (squelchFechamentoClip != null) radio.PlayOneShot(squelchFechamentoClip, 0.22f);
            }
        }

        private void GarantirFonte()
        {
            if (radio != null) return;
            radio = gameObject.AddComponent<AudioSource>();
            radio.playOnAwake = false;
            radio.spatialBlend = 0f;
            radio.reverbZoneMix = 0f;
            CostaAudioMix.Roteiar(radio, CostaAudioMix.Canal.Efeitos);
        }

        private void TocarClipe(EventoDespachoPolicial evento)
        {
            GarantirFonte();
            AudioClip clip;
            float ganho;
            if (evento is EventoDespachoPolicial.ReforcoSwat or EventoDespachoPolicial.Helicoptero)
            {
                if (squelchUrgenteClip == null) squelchUrgenteClip = MakeSquelchUrgente();
                clip = squelchUrgenteClip;
                ganho = 0.42f;
            }
            else if (evento == EventoDespachoPolicial.FugaConfirmada)
            {
                if (squelchLimpoClip == null) squelchLimpoClip = MakeSquelchLimpo();
                clip = squelchLimpoClip;
                ganho = 0.34f;
            }
            else
            {
                if (squelchPadraoClip == null) squelchPadraoClip = MakeSquelchPadrao();
                clip = squelchPadraoClip;
                ganho = 0.36f;
            }
            if (clip != null) radio.PlayOneShot(clip, ganho);
        }

        private void OnDestroy()
        {
            if (squelchPadraoClip != null) Destroy(squelchPadraoClip);
            if (squelchUrgenteClip != null) Destroy(squelchUrgenteClip);
            if (squelchLimpoClip != null) Destroy(squelchLimpoClip);
            if (squelchFechamentoClip != null) Destroy(squelchFechamentoClip);
        }

        private static AudioClip MakeSquelchPadrao()
        {
            const int sr = 22050;
            int len = sr / 5; // 200 ms: estática curta + bipe duplo 1040 -> 1320 Hz
            float[] data = new float[len];
            uint seed = 0x51A7BEEFu;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float s = 0f;
                if (t < 0.055f)
                {
                    seed = seed * 1664525u + 1013904223u;
                    float noise = ((seed >> 16) / 32768f) - 1f;
                    s += noise * 0.28f * (1f - t / 0.055f);
                }
                else if (t < 0.115f)
                {
                    float e = Mathf.Sin(((t - 0.055f) / 0.06f) * Mathf.PI);
                    s += Mathf.Sin(t * 1040f * Mathf.PI * 2f) * e * 0.42f;
                }
                else if (t >= 0.13f)
                {
                    float p = Mathf.Clamp01((t - 0.13f) / 0.07f);
                    s += Mathf.Sin(t * 1320f * Mathf.PI * 2f) * (1f - p) * 0.40f;
                }
                data[i] = Mathf.Clamp(s, -0.9f, 0.9f);
            }
            return CostaAudioPcm.Criar("dispatch_std", data, sr);
        }

        private static AudioClip MakeSquelchUrgente()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.30f);
            float[] data = new float[len];
            uint seed = 0x77AA31E1u;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float s = 0f;
                if (t < 0.045f)
                {
                    seed = seed * 1664525u + 1013904223u;
                    float noise = ((seed >> 16) / 32768f) - 1f;
                    s += noise * 0.34f * (1f - t / 0.045f);
                }
                else
                {
                    float bt = (t - 0.045f) % 0.085f;
                    if (bt < 0.06f)
                    {
                        float f = t < 0.17f ? 1480f : 1760f;
                        float e = Mathf.Sin((bt / 0.06f) * Mathf.PI);
                        s += Mathf.Sin(t * f * Mathf.PI * 2f) * e * 0.46f;
                    }
                }
                data[i] = Mathf.Clamp(s, -0.9f, 0.9f);
            }
            return CostaAudioPcm.Criar("dispatch_urgent", data, sr);
        }

        private static AudioClip MakeSquelchLimpo()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.24f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float s = t < 0.11f
                    ? Mathf.Sin(t * 987.77f * Mathf.PI * 2f) * (1f - t / 0.11f) * 0.38f
                    : Mathf.Sin(t * 659.25f * Mathf.PI * 2f) * (1f - (t - 0.11f) / 0.13f) * 0.34f;
                data[i] = s;
            }
            return CostaAudioPcm.Criar("dispatch_clear", data, sr);
        }

        private static AudioClip MakeSquelchFechamento()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.035f);
            float[] data = new float[len];
            uint seed = 0x19C35A0Bu;
            for (int i = 0; i < len; i++)
            {
                float p = i / (float)len;
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed >> 16) / 32768f) - 1f;
                data[i] = (noise * 0.25f + Mathf.Sin(p * 12f) * 0.18f) * (1f - p);
            }
            return CostaAudioPcm.Criar("dispatch_ptt_end", data, sr);
        }

        internal string RadioHint(int wantedLevel)
        {
            if (wantedLevel <= 0) return null;
            string[] arr = CostaText.Portuguese ? radioPt : radioEn;
            return arr[Mathf.Clamp(wantedLevel - 1, 0, arr.Length - 1)];
        }
    }
}
