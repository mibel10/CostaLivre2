using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private sealed class PainelVinil
        {
            internal readonly Renderer Peca;
            internal readonly Vector4 PlanoX, PlanoY, PlanoZ;
            internal Material[] Originais, ComVinil;

            internal PainelVinil(Renderer renderer, Matrix4x4 matriz)
            {
                Peca = renderer;
                PlanoX = matriz.GetRow(0);
                PlanoY = matriz.GetRow(1);
                PlanoZ = matriz.GetRow(2);
            }
        }

        private List<PainelVinil> paineisDeVinil;
        private Transform neonDaOficina;
        private Renderer tubosDeNeon, haloDeNeon;
        private int faixaAplicada, neonAplicado;
        private static readonly int VinilX = Shader.PropertyToID("_CostaVinilX");
        private static readonly int VinilY = Shader.PropertyToID("_CostaVinilY");
        private static readonly int VinilZ = Shader.PropertyToID("_CostaVinilZ");
        private static readonly int PadraoVinil = Shader.PropertyToID("_CostaPadraoVinil");
        private static readonly int CorDoHalo = Shader.PropertyToID("_CostaCorDoHalo");

        private void RegistrarPainelVinil(Renderer renderer)
        {
            // Uma segunda passagem no último submesh. As malhas de pintura atuais
            // têm exatamente um: não sacrificar nenhum painel de um modelo futuro.
            if (renderer.GetComponent<MeshFilter>()?.sharedMesh is not Mesh malha || malha.subMeshCount != 1) return;
            Vector3 escala = IsBike ? new(.31f, 1.24f, 1.12f) : new(1.06f, 1.60f, 2.22f);
            Matrix4x4 plano = Matrix4x4.Scale(new(1f / escala.x, 1f / escala.y, 1f / escala.z)) *
                shell.worldToLocalMatrix * renderer.localToWorldMatrix;
            (paineisDeVinil ??= new List<PainelVinil>(6)).Add(new PainelVinil(renderer, plano));
        }

        private bool AplicarEnvelopamento(int nivel)
        {
            if (nivel == faixaAplicada) return true;
            if (paineisDeVinil == null) return false;
            Material material = nivel == 0 ? null : workshopArt.MaterialDoVinil();
            if (nivel != 0 && material == null) return false;
            bool aplicado = nivel == 0;
            foreach (PainelVinil painel in paineisDeVinil)
            {
                Renderer renderer = painel.Peca;
                if (renderer == null) continue;
                if (nivel == 0)
                {
                    if (painel.Originais != null) renderer.sharedMaterials = painel.Originais;
                    continue;
                }
                if (painel.ComVinil == null)
                {
                    painel.Originais = renderer.sharedMaterials;
                    if (painel.Originais.Length != 1)
                    {
                        painel.Originais = null;
                        continue;
                    }
                    painel.ComVinil = new[] { painel.Originais[0], material };
                }

                // Capturar o mapeamento uma vez na pose fechada. A estampa
                // acompanha portas, frisos amassados e todas as escalas do modelo.
                // Preservar o mesmo bloco com parâmetros de pintura, poeira e gotas.
                renderer.GetPropertyBlock(paintBlock);
                paintBlock.SetVector(VinilX, painel.PlanoX);
                paintBlock.SetVector(VinilY, painel.PlanoY);
                paintBlock.SetVector(VinilZ, painel.PlanoZ);
                paintBlock.SetFloat(PadraoVinil, nivel);
                renderer.SetPropertyBlock(paintBlock);
                paintBlock.Clear();
                if (faixaAplicada == 0) renderer.sharedMaterials = painel.ComVinil;
                aplicado = true;
            }
            if (aplicado) faixaAplicada = nivel;
            return aplicado;
        }

        private void AplicarNeonDaOficina(int nivel)
        {
            if (nivel == neonAplicado) return;
            if (nivel == 0)
            {
                if (neonDaOficina != null) neonDaOficina.gameObject.SetActive(false);
                neonAplicado = 0;
                return;
            }

            Color neon = nivel switch
            {
                1 => new Color(.98f, .21f, .54f),
                2 => new Color(.10f, .82f, .94f),
                _ => new Color(1f, .65f, .17f)
            };
            if (neonDaOficina == null)
            {
                neonDaOficina = new GameObject("Neon sob a carroceria").transform;
                neonDaOficina.SetParent(shell, false);
                neonDaOficina.gameObject.layer = shell.gameObject.layer;
                tubosDeNeon = MontarNeon("Barras emissivas", workshopArt.MalhaDasBarrasNeon(IsBike));
                if (workshopArt.MaterialDoHaloNeon() is Material halo)
                {
                    haloDeNeon = MontarNeon("Reflexo difuso do neon", workshopArt.MalhaDoHaloNeon(IsBike));
                    haloDeNeon.sharedMaterial = halo;
                }
            }
            tubosDeNeon.sharedMaterial = workshopArt.MaterialNeon(neon);
            if (haloDeNeon != null)
            {
                // Mesh aditivo local, limitado ao entorno do chassi, sem nova Light,
                // GBuffer, sombra, sondas ou atualização contínua.
                paintBlock.SetColor(CorDoHalo, neon * .40f);
                haloDeNeon.SetPropertyBlock(paintBlock);
                paintBlock.Clear();
            }
            neonDaOficina.gameObject.SetActive(true);
            neonAplicado = nivel;
        }

        private Renderer MontarNeon(string nome, Mesh malha)
        {
            var go = new GameObject(nome);
            go.layer = shell.gameObject.layer;
            go.transform.SetParent(neonDaOficina, false);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // O halo não contribui para motion vectors nem pós-processamento de
            // profundidade. O brilho é apenas a cor do efeito na imagem final.
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return renderer;
        }
    }

    internal sealed partial class HarborBlockout
    {
        private Material materialVinil, materialHaloNeon;
        private bool consultouVinil, consultouHaloNeon;
        private readonly Mesh[] barrasDeNeon = new Mesh[2];
        private readonly Mesh[] halosDeNeon = new Mesh[2];

        private static Material MaterialEspecialDaOficina(string nome)
        {
            Shader shader = Resources.Load<Shader>("Harbor/" + nome);
            return shader != null && shader.isSupported ? new Material(shader) { name = nome } : null;
        }

        internal Material MaterialDoVinil()
        {
            if (!consultouVinil) materialVinil = MaterialEspecialDaOficina("CostaVinilOficina");
            consultouVinil = true;
            return materialVinil;
        }

        internal Material MaterialDoHaloNeon()
        {
            if (!consultouHaloNeon) materialHaloNeon = MaterialEspecialDaOficina("CostaHaloNeon");
            consultouHaloNeon = true;
            return materialHaloNeon;
        }

        internal Mesh MalhaDasBarrasNeon(bool moto)
        {
            int indice = moto ? 1 : 0;
            if (barrasDeNeon[indice] != null) return barrasDeNeon[indice];
            float lateral = moto ? .214f : .774f;
            float meio = moto ? .046f : 0f;
            float comprimento = moto ? .98f : 2.76f;
            float espessura = moto ? .031f : .042f;
            float altura = moto ? .23f : .155f;
            var pontos = new List<Vector3>(32);
            var triangulos = new List<int>(144);
            Caixa(-lateral, meio, espessura, comprimento);
            Caixa(lateral, meio, espessura, comprimento);
            if (!moto)
            {
                Caixa(0, comprimento * .54f, lateral * 1.84f, espessura);
                Caixa(0, -comprimento * .54f, lateral * 1.84f, espessura);
            }

            var malha = new Mesh { name = moto ? "Neon compartilhado · moto" : "Neon compartilhado · carro" };
            malha.SetVertices(pontos);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateNormals();
            malha.UploadMeshData(true);
            return barrasDeNeon[indice] = malha;

            void Caixa(float x, float z, float largura, float fundo)
            {
                int i = pontos.Count;
                for (int j = 0; j < 8; j++)
                    pontos.Add(new Vector3(x + ((j & 1) == 0 ? -.5f : .5f) * largura,
                        altura + ((j & 2) == 0 ? -.5f : .5f) * espessura,
                        z + ((j & 4) == 0 ? -.5f : .5f) * fundo));
                Face(0, 2, 3, 1); Face(4, 5, 7, 6); Face(0, 4, 6, 2);
                Face(1, 3, 7, 5); Face(0, 1, 5, 4); Face(2, 6, 7, 3);
                void Face(int a, int b, int c, int d)
                {
                    triangulos.Add(i + a); triangulos.Add(i + b); triangulos.Add(i + c);
                    triangulos.Add(i + a); triangulos.Add(i + c); triangulos.Add(i + d);
                }
            }
        }

        internal Mesh MalhaDoHaloNeon(bool moto)
        {
            int indice = moto ? 1 : 0;
            if (halosDeNeon[indice] != null) return halosDeNeon[indice];
            float x = moto ? .62f : 1.28f, z = moto ? .94f : 2.10f;
            const float y = .043f;
            var halo = new Mesh
            {
                name = moto ? "Halo compartilhado · moto" : "Halo compartilhado · carro",
                vertices = new Vector3[] { new(-x, y, -z), new(-x, y, z), new(x, y, -z), new(x, y, z) },
                uv = new Vector2[] { new(0, 0), new(0, 1), new(1, 0), new(1, 1) },
                triangles = new[] { 0, 1, 2, 2, 1, 3 }
            };
            halo.UploadMeshData(true);
            return halosDeNeon[indice] = halo;
        }

        private void LiberarVisuaisDaOficina()
        {
            Object.Destroy(materialVinil);
            Object.Destroy(materialHaloNeon);
            foreach (Mesh malha in barrasDeNeon) Object.Destroy(malha);
            foreach (Mesh malha in halosDeNeon) Object.Destroy(malha);
        }
    }
}
