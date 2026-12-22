using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CostaLivre
{
    internal sealed partial class CostaOrlaModels
    {
        // Uma textura com mipmaps por acabamento, e não por carro/roda. As cópias
        // de material são da frota e nunca alteram a paleta de prédios ou roupas.
        private Texture2D estrada, piso, barro;
        // Só o carro que está sendo dirigido alterna o mapa, sem material por instância.
        private readonly List<Renderer> faixas = new(64);

        internal int Depositar(Transform carro, MaterialPropertyBlock bloco, int camada)
        {
            if (estrada == null || carro == null) return 0;
            int aplicados=0;
            Texture textura = camada == 0 ? Texture2D.whiteTexture : camada == 1 ? estrada : barro;
            carro.GetComponentsInChildren<Renderer>(true, faixas);
            try
            {
                foreach (var r in faixas)
                {
                    // Só componentes CLV1 mapeados em UvTerra. Nada no teto,
                    // adesivos, interior, luzes, vidro ou pinturas do modelo anterior.
                    if(r==null)continue;
                    Material m = r.sharedMaterial;
                    if (m == null || !m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") != estrada) continue;
                    r.GetPropertyBlock(bloco);
                    bloco.SetTexture("_BaseMap", textura);
                    r.SetPropertyBlock(bloco);
                    aplicados++;
                }
            }
            finally
            {
                faixas.Clear();
                bloco.Clear();
            }
            return aplicados;
        }
        internal bool TemRevestimento(Transform carro)
        {
            if (estrada == null || carro == null) return false;
            carro.GetComponentsInChildren<Renderer>(true, faixas);
            try
            {
                foreach (var r in faixas)
                {
                    if (r == null) continue;
                    Material m = r.sharedMaterial;
                    if (m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") == estrada)
                        return true;
                }
                return false;
            }
            finally
            {
                faixas.Clear();
            }
        }
        internal bool TemRevestimentoDePoeira => estrada!=null;
        private readonly Dictionary<(Material, bool), Material> revestimentos = new();

        internal void Revestir(Transform peca, bool borracha)
        {
            Renderer r = peca.GetComponent<Renderer>();
            var original = r.sharedMaterial;
            if (!original.HasProperty("_BaseMap")) return;
            var key = (original, borracha);
            if (!revestimentos.TryGetValue(key, out var material))
            {
                if (borracha && piso == null) piso = GerarTextura(true);
                if (!borracha && estrada == null) estrada = GerarTextura(false);
                material = new Material(original);
                if (borracha) material.color = new Color(.153f, .156f, .16f);
                material.SetTexture("_BaseMap", borracha ? piso : estrada);
                material.SetTextureScale("_BaseMap", Vector2.one);
                material.SetTextureOffset("_BaseMap", Vector2.zero);
                revestimentos.Add(key, material);
            }
            r.sharedMaterial = material;
        }

        private void LiberarRevestimentos()
        {
            foreach (var material in revestimentos.Values) Object.Destroy(material);
            revestimentos.Clear();
            Object.Destroy(estrada);
            Object.Destroy(piso);
            Object.Destroy(barro);
            estrada = piso = barro = null;
        }

        private Texture2D GerarTextura(bool borracha)
        {
            const int largura = 256, altura = 128;
            var textura = new Texture2D(largura, altura, TextureFormat.RGBA32, true)
            {
                name = borracha ? "Orla · radial" : "Orla · sal e terra",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 2
            };
            if (borracha) textura.wrapModeU = TextureWrapMode.Repeat;
            // Pneu: pintar o mip zero RGBA32 antes de Apply invalidar a vista.
            // A estrada ainda precisa dos pixels depois do upload para gerar o barro.
            var apoio = borracha ? null : new Color32[largura * altura];
            var pixels = borracha ? textura.GetPixelData<Color32>(0).AsSpan() : apoio.AsSpan();
            uint semente = 2379;
            for (int y = 0; y < altura; y++)
                for (int x = 0; x < largura; x++)
                {
                    semente = unchecked(semente * 1664525u + 1013904223u);
                    float grao = (semente >> 24) / 255f;
                    float u = (x + .5f) / largura, v = (y + .5f) / altura;
                    pixels[y * largura + x] = borracha ? Desenho(u, v, grao) : Poeira(u, v, grao);
                }
            if (!borracha) textura.SetPixels32(apoio);
            textura.Apply(true, true);
            if (!borracha)
            {
                // Reaproveite o buffer de geração. Sem cópias legíveis em RAM
                // nem alteração de textura ou upload por veículo em movimento.
                barro = new Texture2D(largura, altura, TextureFormat.RGBA32, true)
                {
                    name = "Orla · terra acumulada",
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = 2
                };
                for (int i = 0; i < apoio.Length; i++) apoio[i] = TerraAcumulada(apoio[i]);
                barro.SetPixels32(apoio);
                barro.Apply(true, true);
            }
            return textura;
        }

        private static Color32 TerraAcumulada(Color32 baseLeve)
        {
            static byte Tom(int x) => (byte)Mathf.Max(0, 255 - ((255 - x) * 7 / 4));
            return new Color32(Tom(baseLeve.r), Tom(baseLeve.g), Tom(baseLeve.b), baseLeve.a);
        }

        // Banda direcional com sulcos longitudinais, ombro sujo e frisos laterais.
        private static Color Desenho(float u, float v, float grao)
        {
            float d = Mathf.Abs(v - .5f);
            float linha = Mathf.Repeat(32f * u - 4.4f * d, 1f);
            float nervura = Mathf.Abs(d - .083f) < .011f || Mathf.Abs(d - .16f) < .008f ? .39f : 0;
            float face = d < .20f
                ? .58f - nervura - (linha < .19f ? .31f : linha < .31f ? -.12f : 0)
                : .42f + (Mathf.Abs(d - .28f) < .009f || Mathf.Abs(d - .345f) < .008f ? .19f : 0)
                    + (d < .27f && Mathf.Repeat(u * 64, 1f) < .36f ? .12f : 0f);
            face = Mathf.Clamp(face + .07f * grao, .145f, .8f);
            float terra = (1f - Mathf.Clamp01(Mathf.Abs(d - .216f) * 13f)) * (.15f + .53f * grao);
            return Color.Lerp(new Color(face, face, face), new Color(.87f, .72f, .53f), terra);
        }

        // Correspondência em metros com o perfil do arco das malhas CLV1 (R=.409).
        private static Color Poeira(float u, float v, float grao)
        {
            float z = (u - .5f) * 4.8f, y = v * 2.1f;
            float dz = Mathf.Abs(z) - 1.4f, dy = Mathf.Max(0f, y - .35f);
            float arco = 1 - Mathf.Clamp01(Mathf.Abs(Mathf.Sqrt(dz * dz + dy * dy) - .409f) * 5.6f);
            float saia = 1 - Mathf.InverseLerp(.18f, .51f + .035f * Mathf.Sin(z * 14f), y);
            float manchas = .41f + .15f * Mathf.Sin(z * 18f + 3f * y) + grao * grao * .51f;
            float po = Mathf.Clamp01(Mathf.Max(arco, saia) * manchas);
            return Color.Lerp(Color.white, new Color(.82f, .71f, .55f), po);
        }

        internal static Vector2 UvTerra(Vector3 p, int parte, bool executivo)
        {
            // Os para-choques têm pivô próprio e são projetados pela frente.
            float z = parte is 13 or 14 ? p.x * .84f :
                (executivo ? p.z * (1.4f / 1.5f) : p.z) + .033f * p.x;
            // Uma inclinação quase imperceptível conserva a base da tangente em
            // tampas horizontais, sem esticar o detalhe normal em uma única linha.
            return new Vector2(.5f + z / 4.8f, (p.y + .0051f * p.x + .0032f * p.z) / 2.1f);
        }

        internal static void UvPneu(ref Vector3[] pontos, ref Vector3[] normais, ref Vector2[] uv,
            int[] indices, bool moto)
        {
            // O eixo da roda é X. Desdobrar a seção até o talão não estica a
            // banda pelo flanco. CLM2 de motos tem uma seção mais estreita.
            int n = pontos.Length;
            for (int i = 0; i < n; i++)
            {
                var p = pontos[i];
                float r = Mathf.Sqrt(p.y * p.y + p.z * p.z);
                float d = p.x * (moto ? 2.22f : 1.79f) + Mathf.Sign(p.x) *
                    Mathf.Max(0f, (moto ? .339f : .350f) - r) * 1.46f;
                uv[i] = new Vector2(.5f + Mathf.Atan2(p.y, p.z) / (Mathf.PI * 2), .5f + d);
            }

            // Duplique só a costura 1→0 para a GPU não interpolar pela volta inteira.
            var cortes = new Dictionary<int, int>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                float a = uv[indices[i]].x, b = uv[indices[i+1]].x, c = uv[indices[i+2]].x;
                if (Mathf.Max(a, Mathf.Max(b, c)) - Mathf.Min(a, Mathf.Min(b, c)) < .5f) continue;
                for (int j = i; j < i + 3; j++)
                {
                    int original = indices[j];
                    if (uv[original].x >= .5f) continue;
                    if (!cortes.TryGetValue(original, out int copia))
                        cortes.Add(original, copia = n + cortes.Count);
                    indices[j] = copia;
                }
            }
            if (cortes.Count == 0) return;
            Array.Resize(ref pontos, n + cortes.Count);
            Array.Resize(ref normais, n + cortes.Count);
            Array.Resize(ref uv, n + cortes.Count);
            foreach (var par in cortes)
            {
                pontos[par.Value] = pontos[par.Key];
                normais[par.Value] = normais[par.Key];
                uv[par.Value] = uv[par.Key] + Vector2.right;
            }
        }

        // A segunda UV marca o filete e o curso das janelas. Não duplicar a superfície
        // transparente inteira: custo só nas arestas livres, mesmo draw/mesma avaria.
        internal static Vector4[] Laminar(ref Vector3[] pontos, ref Vector3[] normais,
            ref Vector2[] uv, ref int[] indices)
        {
            var lados = new Dictionary<(int, int), (int, int)>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                Aresta(a, b); Aresta(b, c); Aresta(c, a);
            }
            void Aresta(int a, int b)
            {
                var chave = a < b ? (a, b) : (b, a);
                if (!lados.Remove(chave)) lados.Add(chave, (a, b));
            }
            if (lados.Count == 0 || lados.Count > 1024) return null;
            int v = pontos.Length, t = indices.Length;
            Array.Resize(ref pontos, v + 4 * lados.Count);
            Array.Resize(ref normais, pontos.Length);
            Array.Resize(ref uv, pontos.Length);
            Array.Resize(ref indices, t + 6 * lados.Count);
            var espessura = new Vector4[pontos.Length];
            // Os quatro panos CLV1 compartilham um único renderer. Guardar em ZW
            // o lado e a altura da janela permite recolhê-la sem fatiar o draw,
            // afetar para-brisa/tampa traseira ou deixar vidro no caminho do corpo.
            float peitoril = float.PositiveInfinity, topo = float.NegativeInfinity;
            for (int i = 0; i < v; i++)
            {
                // X negativo identifica o pano automotivo; +1 é o filete,
                // 0 continua reservado para vidro sem UV de laminação.
                espessura[i].x = -1f;
                if (Mathf.Abs(normais[i].x) < .18f || Mathf.Abs(pontos[i].x) < .45f) continue;
                espessura[i].z = Mathf.Sign(pontos[i].x);
                if (Mathf.Abs(pontos[i].z) <= .77f)
                {
                    peitoril = Mathf.Min(peitoril, pontos[i].y);
                    topo = Mathf.Max(topo, pontos[i].y);
                }
            }
            if (topo > peitoril)
                for (int i = 0; i < v; i++)
                    espessura[i].w = Mathf.InverseLerp(peitoril, topo, pontos[i].y);
            foreach (var lado in lados.Values)
            {
                int a = lado.Item1, b = lado.Item2;
                pontos[v] = pontos[a]; pontos[v + 1] = pontos[b];
                pontos[v + 2] = pontos[b] - normais[b] * .009f;
                pontos[v + 3] = pontos[a] - normais[a] * .009f;
                Vector3 normal = Vector3.Cross(pontos[b] - pontos[a], normais[a]).normalized;
                for (int i = 0; i < 4; i++)
                {
                    normais[v+i] = normal;
                    uv[v+i] = new Vector2(i is 1 or 2 ? 1f : 0f, i < 2 ? 0f : 1f);
                    var janela = espessura[i is 1 or 2 ? b : a];
                    espessura[v+i] = new Vector4(1f, uv[v+i].y, janela.z, janela.w);
                }
                indices[t++] = v; indices[t++] = v + 2; indices[t++] = v + 1;
                indices[t++] = v; indices[t++] = v + 3; indices[t++] = v + 2;
                v += 4;
            }
            return espessura;
        }
    }

    internal sealed partial class HarborBlockout
    {
        internal float FilmeDaRua => wetness;
    }

    internal sealed partial class CostaVehicle
    {
        private readonly HarborBlockout pinturaDaRua;
        private float metrosDePo, cargaDePo = .5f;
        private int camadaDePo = 1;

        // Estado estritamente visual e local. O cálculo só ocorre na mesma
        // amostragem de piso do carro dirigido, sem sondagens ou mensagens extras.
        private static float AcumuloDePo(float carga, CostaAcousticScene.Floor piso, float metros, float agua)
        {
            float deposito = piso switch
            {
                CostaAcousticScene.Floor.Sand => .011f,
                CostaAcousticScene.Floor.Earth => .008f,
                CostaAcousticScene.Floor.Grass => .004f,
                CostaAcousticScene.Floor.Water => -.028f,
                _ => 0f
            };
            float lavar = .007f * Mathf.InverseLerp(.46f, .91f, agua);
            if (deposito == 0f && lavar == 0f)
                return Mathf.MoveTowards(carga, .5f, metros * .0008f);
            return Mathf.Clamp01(carga + (deposito - lavar) * metros);
        }

        private static int GraduarPo(float carga, int anterior) =>
            carga >= .78f || (anterior == 2 && carga > .61f) ? 2 :
            carga <= .22f || (anterior == 0 && carga < .36f) ? 0 : 1;

        private sbyte revestimentoDePo;
        internal bool PodeLavarPintura
        {
            get
            {
                if (camadaDePo == 0 || IsBike || pinturaDaRua?.Orla.TemRevestimentoDePoeira != true)
                    return false;
                if (revestimentoDePo == 0)
                    revestimentoDePo = pinturaDaRua.Orla.TemRevestimento(shell) ? (sbyte)1 : (sbyte)-1;
                return revestimentoDePo > 0;
            }
        }
        internal bool LavarPintura()
        {
            if(!PodeLavarPintura||Wrecked||FuelBurning)return false;
            if(pinturaDaRua.Orla.Depositar(shell,paintBlock,0)==0)return false;
            cargaDePo=0f;
            metrosDePo=0f;
            camadaDePo=0;
            return true;
        }

        private void AplicarPo(int camada)
        {
            metrosDePo = 0;
            if (camada == camadaDePo) return;
            if(pinturaDaRua?.Orla.Depositar(shell,paintBlock,camada)>0)
                camadaDePo=camada;
        }
    }
}
