using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Versão leve. Três cubos pré-filtrados, compartilhados por volumes fixos:
    // sem câmera de captura, sem RenderTexture e sem sonda seguindo o jogador.
    internal sealed class CostaReflexosLocais
    {
        private const int Lado = 32, Niveis = 6, BytesPorFace = 5460;
        private const int Rua = 0, Oficina = 1, Orla = 2;
        private readonly Cubemap[] mapas = new Cubemap[3];
        private ReflectionProbe[] zonas;
        private bool ativo, tentativa;
        private int luzRua = -1, luzOrla = -1, luzInterior = -1;
        private float proximaCor;

        internal static bool Valido(byte[] dados)
        {
            if (dados == null || dados.Length != 4 + 3 * 6 * BytesPorFace ||
                dados[0] != 'C' || dados[1] != 'L' || dados[2] != 'R' || dados[3] != '1') return false;
            // Somente na primeira carga. Não enviar uma face truncada/corrompida à GPU.
            uint assinatura = 2166136261u;
            foreach (byte b in dados) assinatura = unchecked((assinatura ^ b) * 16777619u);
            return assinatura == 0x8e149912u; // Tools/Visual/assinar_ambientes.py
        }

        internal static int InicioDosPixels(int mapa, int face, int mip) =>
            4 + (mapa * 6 + face) * BytesPorFace +
            4 * (Lado * Lado - ((Lado * Lado) >> (2 * mip))) * 4 / 3;

        internal bool Atualizar(Transform raiz, bool usar, float noite, float nuvens)
        {
            if (usar && !tentativa)
            {
                tentativa = true;
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && SystemInfo.maxCubemapSize >= Lado &&
                    SystemInfo.SupportsTextureFormat(TextureFormat.RGBA32))
                {
                    try { Criar(raiz); }
                    catch (System.Exception erro)
                    {
                        // Textura ausente/incompatível: fica o céu da própria cena.
                        Liberar();
                        Debug.LogWarning("Costa: reflexo ambiente indisponível (" + erro.GetType().Name + ").");
                    }
                }
            }
            if (zonas == null) return false;
            if (ativo != usar)
            {
                ativo = usar;
                foreach (var sonda in zonas) sonda.enabled = usar;
                proximaCor = 0f;
            }
            if (!ativo) return false;
            float agora = Time.unscaledTime;
            if (agora < proximaCor) return true;
            proximaCor = agora + .25f;
            int rua = Mathf.RoundToInt(48f * CostaLuzDetalhe.IntensidadeDoReflexo(noite, nuvens, false, false));
            int orla = Mathf.RoundToInt(48f * CostaLuzDetalhe.IntensidadeDoReflexo(noite, nuvens, false, true));
            int interior = Mathf.RoundToInt(48f * CostaLuzDetalhe.IntensidadeDoReflexo(noite, nuvens, true, false));
            if (rua == luzRua && orla == luzOrla && interior == luzInterior) return true;
            int fimDaOrla = 4 + CostaCity.Districts.Length;
            for (int i = 0; i < zonas.Length; i++)
            {
                bool dentro = i == 1 || i == 2 || i == zonas.Length - 1;
                bool costa = i >= 3 && i < fimDaOrla;
                int luz = dentro ? interior : costa ? orla : rua;
                int anterior = dentro ? luzInterior : costa ? luzOrla : luzRua;
                if (luz != anterior) zonas[i].intensity = luz / 48f;
            }
            luzRua = rua;
            luzOrla = orla;
            luzInterior = interior;
            return true;
        }

        private void Criar(Transform raiz)
        {
            var fonte = Resources.Load<TextAsset>("Harbor/CostaAmbientes");
            if (fonte == null) return;
            byte[] dados;
            try { dados = fonte.bytes; }
            finally { Resources.UnloadAsset(fonte); }
            if (!Valido(dados)) return;
            for (int i = 0; i < mapas.Length; i++)
            {
                var mapa = new Cubemap(Lado, TextureFormat.RGBA32, true);
                mapas[i] = mapa;
                mapa.wrapMode = TextureWrapMode.Clamp;
                mapa.filterMode = FilterMode.Trilinear;
                for (int face = 0; face < 6; face++)
                    for (int mip = 0; mip < Niveis; mip++)
                        mapa.SetPixelData(dados, mip, (CubemapFace)face, InicioDosPixels(i, face, mip));
                mapa.Apply(false, true);
            }
            int inicioQuadras = 4 + CostaCity.Districts.Length;
            zonas = new ReflectionProbe[inicioQuadras + 5];
            Zona(0, Rua, new Vector3(-25, 4, 367), new Vector3(300, 66, 902), 12);
            // O vão da oficina e a rampa da garagem ficam dentro da borda
            // de mistura, para a lataria perder o teto antes de ganhar o céu.
            Zona(1, Oficina, CostaBuildTuning.CityWorkshop + new Vector3(-2.5f, 2.2f, 0),
                new Vector3(13.6f, 6f, 11.5f), 2.4f);
            var garagem = CostaInteriorPlan.Garage;
            Zona(2, Oficina, new Vector3(garagem.Entry.x, garagem.Height * .5f, (garagem.Front + garagem.Back) * .5f),
                new Vector3(garagem.Width + 2.1f, garagem.Height + 1, garagem.Depth + 2.3f), 2f);
            Zona(3, Orla, new Vector3(64, 3, 56), new Vector3(59, 38, 161), 9);
            for (int i = 0; i < CostaCity.Districts.Length; i++)
                Zona(i + 4, Orla, new Vector3(51, 3, CostaCity.Districts[i].Center),
                    new Vector3(33, 38, 143), 8);

            // Entre cruzamentos, o ponto de fuga do toldo desliza sobre a lataria.
            // Reutilizar o cubo da rua, não gerar nem capturar quatro cubos adicionais.
            for (int i = 0; i < 4; i++)
                Zona(inicioQuadras + i, Rua, new Vector3(i < 2 ? -30 : 18, 4, i % 2 == 0 ? 52.5f : 99.5f),
                    new Vector3(22, 16, 42), 5f);

            // Projeção fechada também para materiais Lit dentro da galeria.
            Zona(zonas.Length - 1, Oficina, new Vector3(CostaCity.HighwayX, 2.8f, CostaCity.HighwayEnd + 5f),
                new Vector3(17.5f, 6.4f, 16f), 2.6f);

            void Zona(int i, int tipo, Vector3 posicao, Vector3 tamanho, float borda)
            {
                var ancora = new GameObject("Costa · Ambiente " + i);
                ancora.SetActive(false);
                ancora.transform.SetParent(raiz, false);
                ancora.transform.localPosition = posicao;
                var sonda = ancora.AddComponent<ReflectionProbe>();
                zonas[i] = sonda;
                sonda.enabled = false;
                sonda.mode = ReflectionProbeMode.Custom;
                sonda.customBakedTexture = mapas[tipo];
                sonda.size = tamanho;
                sonda.blendDistance = borda;
                sonda.importance = tipo == Oficina ? 4 : i == 0 ? 1 : 2;
                sonda.boxProjection = tipo == Oficina || i >= inicioQuadras;
                ancora.SetActive(true);
            }
        }

        internal void Liberar()
        {
            if (zonas != null)
                foreach (var sonda in zonas)
                    if (sonda != null)
                    {
                        sonda.enabled = false;
                        Object.Destroy(sonda.gameObject);
                    }
            zonas = null;
            for (int i = 0; i < mapas.Length; i++)
            {
                if (mapas[i] != null) Object.Destroy(mapas[i]);
                mapas[i] = null;
            }
            ativo = false;
            luzRua = luzOrla = luzInterior = -1;
            proximaCor = 0f;
        }
    }
}
