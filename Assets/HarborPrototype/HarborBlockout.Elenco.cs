using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // O ateliê exporta em metros, +Z à frente, na pose de repouso de Walker.
        // Vestir antes de tocar o primeiro clipe, inclusive nas vagas dos interiores.
        private Transform FixarTraje(HarborCharacter corpo, Transform osso, string nome,
            PecaDoAtelie[] pecas, Color cor)
        {
            var suporte = new GameObject(nome).transform;
            suporte.SetParent(corpo.Root, false);
            suporte.SetParent(osso, true);
            suporte.gameObject.layer = osso.gameObject.layer;
            foreach (var peca in pecas)
            {
                Transform parte = InstalarPeca(suporte, peca, cor);
                parte.gameObject.layer = osso.gameObject.layer;
                var renderer = parte.GetComponent<MeshRenderer>();
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (Application.isMobilePlatform)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            return suporte;
        }

        private GameObject[] FardaDaRonda(HarborCharacter corpo, bool elite)
        {
            string album = Application.isMobilePlatform ? "RondaLeve" : "Ronda";
            var cobertura = ConsultarAtelie(album, elite ? "Casco" : "Quepe");
            var tunica = ConsultarAtelie(album, elite ? "RondaEspecial" : "RondaLocal");
            if (cobertura == null || tunica == null) return null;
            Color tinta = elite ? new(.105f,.167f,.211f) : new(.158f,.263f,.384f);
            Transform topo = FixarTraje(corpo, corpo.Head, "Cobertura da ronda", cobertura, tinta);
            Transform peito = FixarTraje(corpo, corpo.Chest, "Farda da ronda", tunica, tinta);
            return new[] { topo.gameObject, peito.gameObject };
        }
    }
}
