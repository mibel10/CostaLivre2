using UnityEngine;

namespace CostaLivre
{
    // A silhueta é extraída da peça original antes de UploadMeshData: não depende
    // da categoria, do tamanho da roda ou de uma leitura da GPU durante a corrida.
    internal static class CostaContornoDePneu
    {
        private const int Setores = 16;
        internal static (Vector3[] Pontos, Vector3[] Normais, int[] Indices) Perfil(Vector3[] original)
        {
            float esquerda = float.PositiveInfinity, direita = float.NegativeInfinity;
            float interno = float.PositiveInfinity, externo = 0f;
            foreach (var p in original)
            {
                float r2 = p.y * p.y + p.z * p.z;
                interno = Mathf.Min(interno, r2);
                externo = Mathf.Max(externo, r2);
                esquerda = Mathf.Min(esquerda, p.x);
                direita = Mathf.Max(direita, p.x);
            }
            if (!(interno > .0001f && externo > interno && direita - esquerda > .001f)) return default;
            interno = Mathf.Sqrt(interno);
            externo = Mathf.Sqrt(externo);
            float recuo = (direita - esquerda) * .103f;
            var pontos = new Vector3[Setores * 4];
            var normais = new Vector3[pontos.Length];
            var faces = new int[Setores * 18];
            int n = 0;
            for (int i = 0; i < Setores; i++)
            {
                int a = i * 4, b = ((i + 1) % Setores) * 4;
                float angulo = i * (Mathf.PI * 2f / Setores);
                var radial = new Vector3(0, Mathf.Sin(angulo), Mathf.Cos(angulo));
                pontos[a] = Vector3.right * esquerda + radial * interno;
                pontos[a + 1] = Vector3.right * (esquerda + recuo) + radial * externo;
                pontos[a + 2] = Vector3.right * (direita - recuo) + radial * externo;
                pontos[a + 3] = Vector3.right * direita + radial * interno;
                normais[a] = Vector3.left;
                normais[a + 1] = (radial + Vector3.left * .48f).normalized;
                normais[a + 2] = (radial + Vector3.right * .48f).normalized;
                normais[a + 3] = Vector3.right;
                for (int j = 0; j < 3; j++)
                {
                    faces[n++] = a+j; faces[n++] = b+j+1; faces[n++] = b+j;
                    faces[n++] = a+j; faces[n++] = a+j+1; faces[n++] = b+j+1;
                }
            }
            return (pontos, normais, faces);
        }

        internal static Mesh Criar(Vector3[] original)
        {
            var (pontos, normais, indices) = Perfil(original);
            if (pontos == null) return null;
            var uv = new Vector2[pontos.Length];
            CostaOrlaModels.UvPneu(ref pontos, ref normais, ref uv, indices, false);
            var malha = new Mesh { name = "Pneu · contorno", vertices = pontos, normals = normais,
                uv = uv, triangles = indices };
            malha.RecalculateTangents();
            malha.UploadMeshData(true);
            return malha;
        }
    }

    internal sealed partial class CostaVehicle
    {
        private void InstalarLodDosPneus(CostaOrlaModels.Piece[] pecas)
        {
            Mesh lado0 = null, lado1 = null;
            foreach (var peca in pecas)
            {
                if (peca.Kind != 10) continue;
                if (peca.Parent == 3) lado0 = peca.Contorno;
                if (peca.Parent == 4) lado1 = peca.Contorno;
            }
            if (lado0 == null || lado1 == null) return;
            var perto = new Renderer[4];
            var longe = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                var pneu = wheels[i].Find("Tire");
                if (pneu == null || !pneu.TryGetComponent(out perto[i])) return;
            }
            for (int i = 0; i < 4; i++)
            {
                // A deformação, a suspensão e a direção continuam no pivô original.
                var anel = new GameObject("Aro externo distante");
                anel.transform.SetParent(perto[i].transform, false);
                anel.AddComponent<MeshFilter>().sharedMesh = i < 2 ? lado0 : lado1;
                var r = anel.AddComponent<MeshRenderer>();
                r.sharedMaterial = perto[i].sharedMaterial;
                r.shadowCastingMode = perto[i].shadowCastingMode;
                r.receiveShadows = perto[i].receiveShadows;
                r.reflectionProbeUsage = perto[i].reflectionProbeUsage;
                r.lightProbeUsage = perto[i].lightProbeUsage;
                longe[i] = r;
            }

            // Uma transição para as quatro rodas, não quatro verificações por Update.
            var lod = shell.gameObject.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.CrossFade;
            lod.animateCrossFading = false;
            float h = Application.isMobilePlatform ? .142f : .094f;
            lod.SetLODs(new[] { new LOD(h, perto) { fadeTransitionWidth = h * .24f / (1f - h) },
                new LOD(0f, longe) });
            lod.RecalculateBounds();
        }
    }
}
