using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private Mesh prega;
        // Um molde de costura compartilhado. A dobra em viés não é um anel
        // perfeitamente horizontal; um lado se acumula antes do outro.
        internal Transform CosturaFlexivel(Transform raiz, Finish material)
        {
            if (prega == null)
            {
                const int lados = 12, linhas = 9;
                var vertices = new Vector3[lados * linhas];
                var uv = new Vector2[vertices.Length];
                var faces = new int[6 * lados * (linhas - 1)];
                int k = 0;
                for (int i = 0; i < linhas; i++)
                {
                    float t = i / (linhas - 1f);
                    float raio = i switch { 0 => .78f, 1 => .88f, 2 => .80f, 3 => .95f,
                        4 => .87f, 5 => .98f, 6 => .94f, 7 => 1f, _ => .89f };
                    for (int j = 0; j < lados; j++)
                    {
                        float a = j * (2f * Mathf.PI / lados);
                        float x = Mathf.Cos(a), z = Mathf.Sin(a);
                        float altura = t + (.051f * x + .022f * Mathf.Sin(a * 2f + i)) * Mathf.Sin(t * Mathf.PI);
                        int v = i * lados + j;
                        vertices[v] = new Vector3(x * raio, altura, z * raio * .96f);
                        uv[v] = new Vector2(x * .5f + .5f, altura);
                        if (i == linhas - 1) continue;
                        int n = i * lados + (j + 1) % lados;
                        faces[k++] = v; faces[k++] = v + lados; faces[k++] = n;
                        faces[k++] = n; faces[k++] = v + lados; faces[k++] = n + lados;
                    }
                }
                prega = new Mesh { name = "Costura em viés", vertices = vertices, uv = uv, triangles = faces };
                prega.RecalculateNormals();
                prega.RecalculateTangents();
                prega.UploadMeshData(true);
                models.Add(prega);
            }
            Transform faixa = FinishedModel(raiz, prega, Color.white, material, true);
            faixa.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return faixa;
        }
    }

    internal sealed partial class HarborCharacter
    {
        internal Transform Braco(bool direito) => direito ? rightShoulder : leftShoulder;
        internal Transform Antebraco(bool direito) => direito ? rightElbow : leftElbow;
        internal Transform Joelho(bool direito) => direito ? rightCalf : leftCalf;
        private List<Dobra> dobras;

        private struct Dobra
        {
            internal readonly Transform Faixa, Acima, Junta, Abaixo;
            internal readonly float Raio, Altura;
            internal CostaClimaVisual.ValorVisual<(Vector3 Acima,Vector3 Centro,Vector3 Abaixo)> UltimaPose;
            internal bool Ativa;
            internal Dobra(Transform faixa, Transform acima, Transform junta, Transform abaixo, float raio, float altura)
            {
                Faixa = faixa;
                Acima = acima;
                Junta = junta;
                Abaixo = abaixo;
                Raio = raio;
                Altura = altura;
                UltimaPose=default;
                Ativa=false;
            }
        }

        internal void VestirDobra(Transform faixa, bool braco, bool direito, float raio, float altura)
        {
            var dobra = new Dobra(faixa, braco ? Braco(direito) : direito ? rightThigh : leftThigh,
                braco ? Antebraco(direito) : Joelho(direito),
                braco ? direito ? rightHand : leftHand : direito ? rightFoot : leftFoot, raio, altura);
            dobras ??= new List<Dobra>(4);
            dobras.Add(dobra);
            faixa.localScale = new Vector3(raio, altura, raio);
        }

        private void AtualizarDobras()
        {
            if (Application.isMobilePlatform && ((Time.frameCount + idDaPose) & 1) != 0)
                return;
            for (int i = 0; i < dobras.Count; i++)
            {
                var d = dobras[i];
                if (!d.Faixa.gameObject.activeInHierarchy)
                {
                    if(d.Ativa)
                    {
                        d.UltimaPose.Invalidar();
                        d.Ativa=false;
                        dobras[i]=d;
                    }
                    continue;
                }
                Vector3 centro=d.Junta.position, acima=d.Acima.position, abaixo=d.Abaixo.position;
                // Várias fases de pose podem pedir a mesma dobra. A amostra
                // é exata, sem quantização e sem mudar cadência do movimento.
                if(!d.UltimaPose.Mudou((acima,centro,abaixo)))continue;
                d.Ativa=true;
                dobras[i]=d;
                float cosseno=Vector3.Dot((acima-centro).normalized,(centro-abaixo).normalized);
                float pressao = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.97f, .04f, cosseno));
                float raio = d.Raio * (1f + .085f * pressao);
                // A costura prende no extremo superior. O punho sobe ao dobrar o
                // cotovelo e a bainha enruga sobre o joelho, nunca sob a canela.
                float recuo = pressao * Mathf.Min(.026f, d.Altura * .18f);
                d.Faixa.localPosition = Vector3.up * recuo;
                d.Faixa.localScale = new Vector3(raio, d.Altura - recuo, raio);
            }
        }
    }
}
