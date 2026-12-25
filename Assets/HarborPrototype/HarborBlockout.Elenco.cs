using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // O ateliê exporta em metros, +Z à frente, na pose de repouso de Walker.
        // O encaixe vem da pose original, mesmo em vagas já animadas nos interiores.
        internal Transform FixarTraje(HarborCharacter corpo, Transform osso, string nome,
            PecaDoAtelie[] pecas, Color cor, Vector3 origem = default)
        {
            var suporte = new GameObject(nome).transform;
            corpo.Rig.Fixar(suporte, osso, origem);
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

        internal void VestirCena(HarborCharacter corpo, string molde, Color tinta)
        {
            string album = Application.isMobilePlatform ? "BastidoresLeve" : "Bastidores";
            var roupa = ConsultarAtelie(album, molde);
            if (roupa == null) return;
            FixarTraje(corpo, corpo.Chest, molde, roupa, tinta);
            // Os moldes existentes de cabeça usam uma origem própria na testa.
            string topo = molde switch
            {
                "Diretoria" => "RiscaPraia", "Estafeta" => "QuebraMar",
                "Arquivo" => "Coque", "Marujo" => "Jangada",
                "Faroleiro" => "Ondas", _ => "Trancas"
            };
            var cabelo = ConsultarAtelie("Moradores", topo);
            Color tom = molde is "Estafeta" or "Marujo" ? tinta : new(.18f,.109f,.068f);
            if (cabelo != null)
                FixarTraje(corpo, corpo.Head, topo, cabelo, tom, new(0,1.70f,-.018f));
            if (molde is "Diretoria" or "Arquivo")
            {
                var oculos = ConsultarAtelie(album, molde == "Diretoria" ? "OculosSolar" : "OculosLeitura");
                if (oculos != null) FixarTraje(corpo, corpo.Head, "Óculos", oculos, tinta);
            }
        }

        internal HarborCharacter CriarPassageiroDoResgate(int pessoa, Transform pai, Vector3 ponto)
        {
            bool lia = pessoa == 1;
            var tinta = lia ? Mint : new Color(.16f, .29f, .55f);
            string nome = lia ? "Lia" : "Rui";
            var corpo = Person(nome, pai, ponto, tinta);
            VestirCena(corpo, lia ? "Arquivo" : "Faroleiro", tinta);
            return corpo;
        }

        internal HarborCharacter CriarAliadoDaCampanha(string nome, Transform pai, Vector3 ponto)
        {
            if (nome == "Lia") return CriarPassageiroDoResgate(1, pai, ponto);
            if (nome == "Rui") return CriarPassageiroDoResgate(2, pai, ponto);
            bool celia = nome == "Célia";
            Color tinta = celia ? new Color(.20f, .44f, .52f) : new Color(.56f, .39f, .22f);
            var corpo = Person(nome, pai, ponto, tinta);
            VestirCena(corpo, celia ? "Marujo" : "Estafeta", tinta);
            return corpo;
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
