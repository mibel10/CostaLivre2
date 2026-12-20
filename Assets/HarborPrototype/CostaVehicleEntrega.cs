using UnityEngine;
using Acabamento = CostaLivre.HarborBlockout.Finish;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private GameObject bancosOriginais;
        internal bool TemAcabamentoDaOrla { get; private set; }

        private void MontarBancos(HarborBlockout arte, Color tecido, float escala)
        {
            Color grafite = new(.10f, .13f, .15f);
            var (cor,fibra) = AssentoDeFabrica(tecido);
            bancosOriginais = new GameObject("Bancos originais");
            bancosOriginais.transform.SetParent(shell, false);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 baseBanco = CentroDoBanco(lado);
                float x = baseBanco.x, y = baseBanco.y, z = baseBanco.z;
                var assento = arte.Part(bancosOriginais.transform, PrimitiveType.Cube, "Almofada do banco",
                    new(x, y, z), new Vector3(style == Style.Kombi ? .544f : .44f, .15f, .46f) * escala, tecido, finish: Acabamento.Tecido);
                var encosto = arte.Part(bancosOriginais.transform, PrimitiveType.Cube, "Encosto do banco",
                    new(x, y + .20f * escala, z - .23f * escala), new Vector3(style == Style.Kombi ? .52f : .414f, .48f, .11f) * escala,
                    tecido, finish: Acabamento.Tecido);
                encosto.transform.localRotation = Quaternion.Euler(CabineBaixa ? -27 : -12, 0, 0);
                var apoio = arte.Part(bancosOriginais.transform, PrimitiveType.Cube, "Apoio de cabeça",
                    new(x, y + .51f * escala, z - (CabineBaixa ? .39f : .28f) * escala), new Vector3(.22f, .13f, .10f) * escala,
                    grafite, finish: Acabamento.Tecido);
                RegistrarAcabamentoCabine(arte,assento,cor,fibra);
                RegistrarAcabamentoCabine(arte,encosto,cor,fibra);
                RegistrarAcabamentoCabine(arte,apoio,cor,fibra,detalhe:true);
            }
        }

        private void MontarAcabamentoDaEntrega(HarborBlockout arte)
        {
            Color grafite = new(.10f, .13f, .15f);
            Color metal = new(.53f, .60f, .60f);
            Color turquesa = new(.18f, .78f, .70f);
            TemAcabamentoDaOrla = true;
            MontarBancos(arte, new Color(.47f, .34f, .23f), 1f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Transform porta = doors[DoorIndex(lado)];
                arte.Part(porta, PrimitiveType.Cube, "Faixa da equipe da orla",
                    new(lado * .025f, .007f, -.60f), new(.018f, .076f, 1.12f), turquesa);
                arte.Part(porta, PrimitiveType.Cube, "Revestimento interno da porta",
                    new(-lado * .044f, .12f, -.64f), new(.054f, .19f, 1.04f), grafite, finish: Acabamento.Tecido);
                arte.Part(shell, PrimitiveType.Cube, "Acabamento da soleira",
                    new(lado * .91f, .39f, -.18f), new(.087f, .042f, 1.87f), grafite, finish: Acabamento.Rubber);
            }
            // O painel antigo atravessava o aro animado. Mantenha a peça da
            // entrega atrás dele e o mostrador auxiliar à direita, como no console.
            arte.Part(shell, PrimitiveType.Cube, "Painel do sedã", new(0, .89f, .881f),
                new(1.25f, .14f, .23f), grafite, finish: Acabamento.Rubber);
            arte.Part(shell, PrimitiveType.Cube, "Console central", new(0, .70f, .318f),
                new(.22f, .14f, .58f), grafite, finish: Acabamento.Rubber);
            var instrumentos = arte.Part(shell, PrimitiveType.Cube, "Mostrador analógico",
                new(.309f, .918f, .76f), new(.29f, .09f, .10f), metal, finish: Acabamento.Metal);
            instrumentos.transform.localRotation = Quaternion.Euler(-22, 0, 0);
            for (int i = -1; i <= 1; i++)
            {
                var haste = arte.Part(steeringPivot, PrimitiveType.Cube, "Raio do volante", new(0f, 0f, -.031f),
                    new(.009f, .065f, .007f), turquesa, finish: Acabamento.Rubber);
                haste.transform.localRotation = Quaternion.Euler(0, 0, i * 60);
            }
            arte.MontarPlacaDaEquipe(shell, portasDaOrla);
        }
    }
}
