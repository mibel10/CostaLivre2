using UnityEngine;

namespace CostaLivre.Editor
{
    internal static class CostaGerarRosto
    {
        private const string Pasta = "Assets/HarborPrototype/Resources/Harbor/";
        private static readonly string[] canais = { CostaCanaisDoRosto.Fala, CostaCanaisDoRosto.Acolher,
            CostaCanaisDoRosto.Tensao, CostaCanaisDoRosto.Palpebras };

        internal static void Importar(string caminho, GameObject modelo)
        {
            CostaFormaFacial.Perfil perfil;
            switch (caminho)
            {
                case Pasta + "Walker.fbx": perfil = CostaFormaFacial.Perfil.Walker; break;
                case Pasta + "ProtagonistaCalado.fbx": perfil = CostaFormaFacial.Perfil.Calado; break;
                default: return;
            }
            var pele = modelo.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (pele == null || pele.sharedMesh == null) return;
            var malha = pele.sharedMesh;
            // Respeitar morphs autorais que venham a substituir este conjunto.
            if (malha.blendShapeCount != 0) return;
            Transform bacia = modelo.transform.Find("skeleton/hips");
            Transform cabeca = bacia?.Find("spine/spine1/chest/neck/head");
            Transform e = cabeca?.Find("eye_L"), d = cabeca?.Find("eye_R");
            Transform peE = bacia?.Find("thigh_L/calf_L/foot_L"), peD = bacia?.Find("thigh_R/calf_R/foot_R");
            if (e == null || d == null || peE == null || peD == null) return;

            Vector3 centro = (e.position + d.position) * .5f;
            Vector3 lateral = e.position - d.position;
            float escala = lateral.magnitude / .0638f;
            if (!(escala > 1e-5f && escala < 1e5f)) return;
            lateral.Normalize();
            Vector3 alto = Vector3.ProjectOnPlane(cabeca.position - (peE.position + peD.position) * .5f, lateral).normalized;
            Vector3 frente = Vector3.Cross(lateral, alto).normalized;
            if (Vector3.Dot(centro - cabeca.position, frente) < 0) frente = -frente;
            float altura = Vector3.Dot(centro - cabeca.position, alto) / escala;
            float recuo = Vector3.Dot(centro - cabeca.position, frente) / escala;
            if (!(altura > .043f && altura < .054f && recuo > .070f && recuo < .085f))
            {
                Debug.LogWarning("Costa Livre: proporções da cabeça mudaram em " + caminho + ". Mantido o rig original.");
                return;
            }

            // Apenas no import. Sem Read/Write no Player, malhas por instância,
            // alteração dos FBX de origem, de pesos, de bindposes ou dos clipes.
            Matrix4x4 mundo = pele.transform.localToWorldMatrix;
            Matrix4x4 local = mundo.inverse;
            Vector3[] pontos = malha.vertices;
            var quadros = new Vector3[canais.Length][];
            for (int i = 0; i < canais.Length; ++i) quadros[i] = new Vector3[pontos.Length];
            int[] contagem = new int[canais.Length];
            for (int j = 0; j < pontos.Length; ++j)
            {
                Vector3 p = (mundo.MultiplyPoint3x4(pontos[j]) - centro) / escala;
                float x = Vector3.Dot(p, lateral), y = Vector3.Dot(p, alto), z = Vector3.Dot(p, frente);
                for (int i = 0; i < canais.Length; i++)
                {
                    var delta = CostaFormaFacial.Deslocar(perfil, canais[i], x, y, z);
                    if (delta == default) continue;
                    Vector3 v = lateral * delta.x + alto * delta.y + frente * delta.z;
                    quadros[i][j] = local.MultiplyVector(v * escala);
                    contagem[i]++;
                }
            }
            for (int i = 0; i < canais.Length; i++)
                if (contagem[i] < 12)
                {
                    Debug.LogWarning("Costa Livre: máscara incompleta em " + caminho + ". Mantido o rig original.");
                    return;
                }
            for (int i = 0; i < canais.Length; i++)
                malha.AddBlendShapeFrame(canais[i], 100f, quadros[i], null, null);

            // Formas neutras do elenco empilhadas por baixo dos quatro
            // canais da fala. Só o importador precisa ler a malha.
            var identidades = perfil == CostaFormaFacial.Perfil.Calado
                ? new[] { CostaPapelDeCena.Calado }
                : new[] { CostaPapelDeCena.Lia, CostaPapelDeCena.Duda, CostaPapelDeCena.Rui,
                          CostaPapelDeCena.Rafa, CostaPapelDeCena.Varela };
            var molde = new Vector3[pontos.Length];
            foreach (var papel in identidades)
            {
                int mudam = 0;
                for (int j = 0; j < pontos.Length; j++)
                {
                    Vector3 p = (mundo.MultiplyPoint3x4(pontos[j]) - centro) / escala;
                    var dif = CostaElencoPrincipal.Esculpir(papel, Vector3.Dot(p,lateral), Vector3.Dot(p,alto),
                        Vector3.Dot(p,frente));
                    if (dif != default) mudam++;
                    molde[j] = local.MultiplyVector((lateral*dif.x + alto*dif.y + frente*dif.z)*escala);
                }
                if (mudam >= 24)
                    malha.AddBlendShapeFrame(CostaElencoPrincipal.Canal(papel), 100f, molde, null, null);
            }
        }
    }
}
