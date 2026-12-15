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
            internal readonly MeshFilter[] Roupa;
            internal readonly MeshRenderer[] Tecido;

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

                // Um suporte por acabamento na vaga, não por cidadão materializado.
                // O molde já vem em metros nas coordenadas de repouso do Walker.
                int n = Application.isMobilePlatform ? 1 : 2;
                Roupa = new MeshFilter[n];
                Tecido = new MeshRenderer[n];
                for (int i = 0; i < n; i++)
                {
                    var parte = new GameObject(i == 0 ? "Vestuário da rua" : "Acabamento da rua");
                    parte.layer = corpo.Chest.gameObject.layer;
                    parte.transform.SetParent(corpo.Root, false);
                    parte.transform.SetParent(corpo.Chest, true);
                    Roupa[i] = parte.AddComponent<MeshFilter>();
                    var tinta = Tecido[i] = parte.AddComponent<MeshRenderer>();
                    tinta.shadowCastingMode = ShadowCastingMode.Off;
                    tinta.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    tinta.enabled = false;
                }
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

        private static string TrajePorPerfil(int id)
        {
            // Mesma divisão de quadras e turnos de CostaDailyRoutines.BuildProfiles.
            int local = (id - 1) % 16;
            if (id <= 16) return (local / 4) switch
            {
                0 => "Feira", 1 => "Brisa", 2 => "CineRua", _ => "Estudio"
            };
            if (local < 8) return local % 3 == 0 ? "Amanhecer" : "TurnoDoCais";
            if (CostaDailyRoutines.Profiles[id - 1].NightShift) return "Estudio";
            return (local % 4) switch
            {
                0 => "Feira", 1 => "CineRua", 2 => "Amanhecer", _ => "Brisa"
            };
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

            var traje = ConsultarAtelie(Application.isMobilePlatform ? "TrajesRuaLeve" : "TrajesRua",
                TrajePorPerfil(id));
            Color tecido = TonsDeLona[(int)(CostaCitizenRules.Hash(id + 71) % (uint)TonsDeLona.Length)];
            for (int i = 0; i < visual.Tecido.Length; i++)
            {
                var superficie = visual.Tecido[i];
                if (traje == null || i >= traje.Length)
                {
                    superficie.enabled = false;
                    visual.Roupa[i].sharedMesh = null;
                    superficie.sharedMaterial = null;
                    continue;
                }
                var parte = traje[i];
                visual.Roupa[i].sharedMesh = parte.Malha;
                superficie.sharedMaterial = SolidMaterial(parte.Cor.a == 0 ? tecido : (Color)parte.Cor, parte.Acabamento);
                superficie.enabled = true;
            }
        }
    }
}
