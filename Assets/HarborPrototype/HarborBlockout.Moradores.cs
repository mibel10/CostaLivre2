using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // A cabeça é vinculada na pose de repouso, não quando a vaga do pool é
        // reutilizada (nessa hora o personagem anterior pode estar abaixado).
        internal sealed class SilhuetaDeRua
        {
            internal readonly MeshFilter Forma;
            internal readonly MeshRenderer Cor;

            internal SilhuetaDeRua(HarborCharacter corpo)
            {
                var modelo = new GameObject("Silhueta da orla");
                modelo.layer = corpo.Head.gameObject.layer;
                modelo.transform.SetParent(corpo.Root, false);
                modelo.transform.localPosition = new Vector3(0f, 1.70f, -.018f);
                modelo.transform.SetParent(corpo.Head, true);
                Forma = modelo.AddComponent<MeshFilter>();
                Cor = modelo.AddComponent<MeshRenderer>();
                Cor.shadowCastingMode = ShadowCastingMode.Off;
                Cor.reflectionProbeUsage = ReflectionProbeUsage.Off;
                Cor.enabled = false;
            }
        }

        private static readonly string[] Silhuetas =
        {
            "Ondas", "Cachos", "Coque", "Trancas", "Trilha", "RiscaPraia",
            "Bossa", "Pescaria", "Jangada", "Lenço", "QuebraMar", "Fole"
        };
        private static readonly Color32[] TonsDeCabelo =
        {
            new(38, 29, 26, 255), new(63, 44, 35, 255), new(113, 69, 42, 255), new(26, 25, 32, 255),
            new(61, 48, 40, 255), new(148, 111, 75, 255), new(89, 63, 46, 255)
        };
        private static readonly Color32[] TonsDeLona =
        {
            new(240, 215, 168, 255), new(43, 124, 127, 255), new(184, 78, 55, 255),
            new(34, 61, 95, 255), new(214, 159, 58, 255)
        };

        internal static int SilhuetaPorPerfil(int id)
        {
            // Determinístico também nas réplicas; o mesmo figurino, 24 IDs
            // depois, encontra outro cabelo. Não depende do índice da vaga.
            int n = id - 1;
            return (n * 5 + n / 12) % 12;
        }

        internal void VestirMorador(SilhuetaDeRua visual, int id)
        {
            if (visual == null) return;
            int estilo = SilhuetaPorPerfil(id);
            var paleta = estilo < 7 ? TonsDeCabelo : TonsDeLona;
            var cor = paleta[(int)(CostaCitizenRules.Hash(id) % (uint)paleta.Length)];
            Mesh malha = MalhaDoAtelie("Moradores", Silhuetas[estilo]);
            visual.Forma.sharedMesh = malha;
            visual.Cor.sharedMaterial = malha == null ? null : SolidMaterial(cor, Finish.Tecido);
            visual.Cor.enabled = malha != null;
        }
    }
}
