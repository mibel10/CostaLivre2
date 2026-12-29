using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class CostaTraffic
    {
        // Não há outro cidadão na simulação nem outro Animator, collider, sombra,
        // inventário ou ID na rede: o busto faz parte da apresentação do veículo.
        private void ApresentarCondutores(Vector3 principal, Camera segunda)
        {
            bool dupla = segunda != null && segunda.isActiveAndEnabled;
            Vector3 outro = dupla ? segunda.transform.position : principal;
            float alcance = constrained ? 17f : 28f;
            for (int i = Time.frameCount & 1; i < cars.Length; i += 2)
            {
                var carro = cars[i];
                if (carro == null || !carro.Root.gameObject.activeSelf || carro.RetiradoDoFluxo) continue;
                Vector3 pos = carro.Root.position;
                float d2 = (pos - principal).sqrMagnitude;
                if (dupla) d2 = Mathf.Min(d2, (pos - outro).sqrMagnitude);
                carro.ApresentarCondutor(d2, alcance);
            }
        }
    }

    internal sealed partial class CostaVehicle
    {
        private GameObject condutorDoTrafego;
        internal bool RetiradoDoFluxo { get; private set; }

        internal void RetirarDoFluxo(bool retirar)
        {
            RetiradoDoFluxo = retirar;
            IluminarFreio(0f);
            condutorDoTrafego?.SetActive(false);
            VerCabineDoTrafego(retirar);
            if (!retirar) ResetCombat();
        }

        internal void PrepararCondutor(HarborBlockout arte, int perfil)
        {
            if (condutorDoTrafego != null) return;
            condutorDoTrafego = arte.BustoDeCondutor(shell, perfil);
            var t = condutorDoTrafego.transform;
            if (IsBike)
            {
                // Motos no trânsito sempre exibem piloto no assento (sem motos fantasmas).
                t.localPosition = new Vector3(0f, .62f, -.18f);
                t.localRotation = Quaternion.Euler(14f, 0f, 0f);
                t.localScale = new Vector3(.95f, .95f, .95f);
                condutorDoTrafego.SetActive(true);
            }
            else
            {
                t.localPosition = RaizNoBanco(0);
                float estatura = .963f + (perfil % 3) * .015f;
                t.localScale = new Vector3(1f, estatura * (CabineBaixa ? .866f : 1f),
                    style == Style.Kombi ? .78f : 1f);
                condutorDoTrafego.SetActive(false);
            }
        }

        internal void ApresentarCondutor(float distancia2, float alcance)
        {
            if (condutorDoTrafego == null) return;
            if (IsBike) alcance *= 1.35f;
            if (condutorDoTrafego.activeSelf) alcance += 4.5f;
            bool perto = !Wrecked && distancia2 <= alcance * alcance;
            if (perto == condutorDoTrafego.activeSelf) return;
            condutorDoTrafego.SetActive(perto);
            VerCabineDoTrafego(perto);
        }
    }

    internal sealed partial class HarborBlockout
    {
        private Mesh bustoDoTransito;

        internal GameObject BustoDeCondutor(Transform cabine, int perfil)
        {
            if (bustoDoTransito == null)
            {
                GeometriaDoCondutor(out var pontos, out var roupa, out var pele);
                bustoDoTransito = new Mesh { name = "Morador a bordo", vertices = pontos, subMeshCount = 2 };
                bustoDoTransito.SetTriangles(roupa, 0);
                bustoDoTransito.SetTriangles(pele, 1);
                bustoDoTransito.RecalculateNormals();
                bustoDoTransito.UploadMeshData(true);
                models.Add(bustoDoTransito);
            }
            var pessoa = new GameObject("Motorista · tráfego");
            pessoa.transform.SetParent(cabine, false);
            pessoa.AddComponent<MeshFilter>().sharedMesh = bustoDoTransito;
            var r = pessoa.AddComponent<MeshRenderer>();
            Color tecido = (perfil % 5) switch
            {
                0 => new(.07f,.12f,.17f), 1 => new(.16f,.08f,.07f),
                2 => new(.08f,.16f,.16f), 3 => new(.34f,.27f,.16f), _ => new(.16f,.24f,.32f)
            };
            Color peleDoPerfil = (perfil % 4) switch
            {
                0 => new(.40f,.25f,.19f), 1 => new(.72f,.46f,.32f),
                2 => new(.55f,.32f,.22f), _ => new(.84f,.63f,.47f)
            };
            r.sharedMaterials = new[] { SolidMaterial(tecido, Finish.Standard), SolidMaterial(peleDoPerfil, Finish.Standard) };
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return pessoa;
        }

        // Superfícies fechadas por perfis de oito lados. Braços seguem +Z;
        // tronco, gola, queixo e cabelo seguem +Y. Duas seções de material.
        internal static void GeometriaDoCondutor(out Vector3[] pontos, out int[] tecido, out int[] pele)
        {
            const int n = 8;
            var v = new List<Vector3>(232);
            var a = new List<int>(780);
            var b = new List<int>(540);
            void Anel(List<int> malha, bool braco, params (float x, float y, float z, float rx, float r)[] secoes)
            {
                int inicio = v.Count;
                for (int i = 0; i < secoes.Length; i++)
                {
                    var s = secoes[i];
                    for (int j = 0; j < n; j++)
                    {
                        double angulo = j * (Math.PI * 2d / n);
                        float x = s.x + s.rx * (float)Math.Cos(angulo);
                        float h = s.r * (float)Math.Sin(angulo);
                        v.Add(braco ? new Vector3(x,s.y - h,s.z) : new Vector3(x,s.y,s.z + h));
                        if (i == 0) continue;
                        int p = inicio + (i - 1) * n + j;
                        int q = inicio + (i - 1) * n + (j + 1) % n;
                        malha.Add(p); malha.Add(p + n); malha.Add(q);
                        malha.Add(q); malha.Add(p + n); malha.Add(q + n);
                    }
                }
                int fim = v.Count - n;
                for (int j = 1; j < n - 1; j++)
                {
                    malha.Add(inicio); malha.Add(inicio + j); malha.Add(inicio + j + 1);
                    malha.Add(fim); malha.Add(fim + j + 1); malha.Add(fim + j);
                }
            }
            Anel(a, false, (0,.41f,.052f,.147f,.122f), (0,.706f,.015f,.162f,.137f),
                (0,.87f,0,.208f,.112f), (0,.927f,-.012f,.16f,.094f), (0,.965f,0,.083f,.072f));
            Anel(b, false, (0,.94f,0,.068f,.05f), (0,1.00f,.027f,.064f,.073f),
                (0,1.032f,.063f,.067f,.081f), (0,1.09f,.044f,.099f,.116f), (0,1.159f,.04f,.098f,.108f));
            Anel(a, false, (0,1.08f,-.014f,.089f,.08f), (0,1.154f,.026f,.108f,.122f),
                (0,1.217f,.023f,.076f,.092f), (0,1.226f,.021f,.038f,.046f));
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Anel(a, true, (lado * .155f,.852f,-.062f,.059f,.082f),
                    (lado * .195f,.858f,.075f,.068f,.08f), (lado * .223f,.744f,.25f,.053f,.058f),
                    (lado * .162f-.04f,.885f,.496f,.044f,.042f));
                Anel(b, true, (lado * .162f-.04f,.885f,.49f,.039f,.038f),
                    (lado * .134f-.05f,.943f,.563f,.038f,.055f),
                    (lado * .134f-.05f,.942f,.601f,.028f,.039f));
            }
            pontos = v.ToArray(); tecido = a.ToArray(); pele = b.ToArray();
        }
    }
}
