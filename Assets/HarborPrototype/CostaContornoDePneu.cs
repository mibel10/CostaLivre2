using UnityEngine;

namespace CostaLivre
{
    // A silhueta é extraída da peça original antes de UploadMeshData: não depende
    // da categoria, do tamanho da roda ou de uma leitura da GPU durante a corrida.
    internal static class CostaContornoDePneu
    {
        private const int Setores = CostaAroDistante.Setores;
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

        internal static Mesh CriarLiga(Vector3[] original, bool direita)
        {
            float raio2 = 0, face = direita ? float.NegativeInfinity : float.PositiveInfinity;
            foreach (var v in original)
            {
                raio2 = Mathf.Max(raio2, v.y*v.y + v.z*v.z);
                face = direita ? Mathf.Max(face, v.x) : Mathf.Min(face, v.x);
            }
            var (perfil, indices) = CostaAroDistante.Perfil(Mathf.Sqrt(raio2), face, direita);
            if (perfil == null) return null;
            // O verso tem sua própria normal. Compartilhar essa borda com a
            // frente faria as normais dos triângulos de trás anularem o brilho.
            var pontos = new Vector3[perfil.Length];
            var uv = new Vector2[pontos.Length];
            for (int i = 0; i < pontos.Length; i++)
            {
                var p = perfil[i];
                pontos[i] = new Vector3(p.X, p.Y, p.Z);
                uv[i] = new Vector2(p.Y, p.Z);
            }
            var malha = new Mesh { name = "Aro · silhueta", vertices = pontos, uv = uv, triangles = indices };
            malha.RecalculateNormals();
            malha.RecalculateTangents();
            malha.UploadMeshData(true);
            return malha;
        }

        // A calota cheia piscava prata no corte de LOD. Preserve os cinco
        // raios, borda e cubo frontais do CLV1, com as próprias normais e UV.
        internal static Mesh Raios(Vector3[] pontos, Vector3[] normais, Vector2[] uv, ushort[] faces, bool direita)
        {
            if (pontos.Length > 96 || faces.Length > 96 * 3) return null;
            var frente = new int[CostaAroDistante.TriangulosDeLiga * 3];
            int n = 0;
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = faces[i], b = faces[i+1], c = faces[i+2];
                Vector3 u = pontos[b] - pontos[a], v = pontos[c] - pontos[a];
                if (!CostaAroDistante.Frente(u.y, u.z, v.y, v.z, direita)) continue;
                if (n == frente.Length) return null;
                frente[n++] = a; frente[n++] = b; frente[n++] = c;
            }
            // Outro catálogo: não abra frestas nem extrapole o custo anterior.
            if (n != frente.Length) return null;
            var malha = new Mesh { name = "Aro · cinco raios", vertices = pontos,
                normals = normais, uv = uv, triangles = frente };
            malha.RecalculateTangents();
            malha.UploadMeshData(true);
            return malha;
        }

        internal static Mesh Criar(Vector3[] original, bool fundo = false)
        {
            var (pontos, normais, indices) = Perfil(original);
            if (pontos == null) return null;
            var uv = new Vector2[pontos.Length];
            CostaOrlaModels.UvPneu(ref pontos, ref normais, ref uv, indices, false);
            if (fundo)
            {
                // Acrescente só depois da costura UV. Mapeamento plano na faixa
                // lateral neutra, sem esticar os sulcos da banda até o centro.
                var (miolo, faces) = CostaAroDistante.Fundo(pontos[0].x, pontos[3].x, pontos[0].z);
                if (miolo == null) return null;
                int inicio = pontos.Length, k = indices.Length;
                System.Array.Resize(ref pontos, inicio + miolo.Length);
                System.Array.Resize(ref normais, pontos.Length);
                System.Array.Resize(ref uv, pontos.Length);
                System.Array.Resize(ref indices, k + faces.Length);
                for (int i = 0; i < miolo.Length; i++)
                {
                    var (x, y, z) = miolo[i];
                    pontos[inicio+i] = new Vector3(x, y, z);
                    normais[inicio+i] = new Vector3(Mathf.Sign(x), -2f*y, -2f*z).normalized;
                    uv[inicio+i] = new Vector2(.5f + y, .05f + z * .12f);
                }
                foreach (int i in faces) indices[k++] = inicio + i;
            }
            var malha = new Mesh { name = "Pneu · contorno", vertices = pontos, normals = normais,
                uv = uv, triangles = indices };
            malha.RecalculateTangents();
            malha.UploadMeshData(true);
            return malha;
        }
    }

    internal sealed partial class CostaVehicle
    {
        private void InstalarLodDosPneus(CostaOrlaModels.Piece[] pecas, Mesh[] trafego)
        {
            Mesh lado0 = null, lado1 = null, liga0 = null, liga1 = null;
            foreach (var peca in pecas)
            {
                if (peca.Kind == 10)
                {
                    if (peca.Parent == 3) lado0 = peca.Contorno;
                    if (peca.Parent == 4) lado1 = peca.Contorno;
                }
                if (peca.Kind == 11)
                {
                    if (peca.Parent == 3) liga0 = peca.Contorno;
                    if (peca.Parent == 4) liga1 = peca.Contorno;
                }
            }
            if (lado0 == null || lado1 == null) return;
            bool liga = liga0 != null && liga1 != null;
            if (liga && trafego != null && trafego[0] != null && trafego[1] != null &&
                trafego[2] != null && trafego[3] != null)
            {
                lado0 = trafego[0]; lado1 = trafego[1];
                liga0 = trafego[2]; liga1 = trafego[3];
            }
            var perto = new Renderer[liga ? 12 : 4];
            var longe = new Renderer[liga ? 8 : 4];
            for (int i = 0; i < 4; i++)
            {
                var pneu = wheels[i].Find("Tire");
                if (pneu == null || !pneu.TryGetComponent(out perto[i])) return;
                if (!liga) continue;
                var aro = wheels[i].Find("Alloy rim");
                var disco = wheels[i].Find("Brake disc");
                if (aro == null || disco == null || !aro.TryGetComponent(out perto[i+4]) ||
                    !disco.TryGetComponent(out perto[i+8])) return;
            }
            for (int i = 0; i < 4; i++)
            {
                longe[i] = Distante(perto[i], i < 2 ? lado0 : lado1, true);
                if (liga) longe[i+4] = Distante(perto[i+4], i < 2 ? liga0 : liga1, false);
            }

            static Renderer Distante(Renderer modelo, Mesh malha, bool pneu)
            {
                var anel = new GameObject(pneu ? "Aro externo distante" : "Aro de liga distante");
                // A borracha herda a escala do original. A liga recebe pintura e
                // escala diretamente da oficina, por isso é irmã e não filha.
                anel.transform.SetParent(pneu ? modelo.transform : modelo.transform.parent, false);
                if (!pneu)
                {
                    anel.transform.localPosition = modelo.transform.localPosition;
                    anel.transform.localRotation = modelo.transform.localRotation;
                    anel.transform.localScale = modelo.transform.localScale;
                }
                anel.AddComponent<MeshFilter>().sharedMesh = malha;
                var r = anel.AddComponent<MeshRenderer>();
                r.sharedMaterial = modelo.sharedMaterial;
                r.shadowCastingMode = modelo.shadowCastingMode;
                r.receiveShadows = modelo.receiveShadows;
                r.reflectionProbeUsage = modelo.reflectionProbeUsage;
                r.lightProbeUsage = modelo.lightProbeUsage;
                return r;
            }

            // Uma transição para as quatro rodas, não quatro verificações por Update.
            var lod = shell.gameObject.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.CrossFade;
            lod.animateCrossFading = false;
            float h = Application.isMobilePlatform ? .142f : .094f;
            lod.SetLODs(new[] { new LOD(h, perto) { fadeTransitionWidth = CostaPerfisVisuais.FaixaDeLod(1f, h, Application.isMobilePlatform ? .19f : .27f) },
                new LOD(0f, longe) });
            lod.RecalculateBounds();
            lodDosPneusDaOficina = lod;
        }
    }
}
