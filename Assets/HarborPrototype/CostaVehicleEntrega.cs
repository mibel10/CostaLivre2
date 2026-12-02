using UnityEngine;
using Acabamento = CostaLivre.HarborBlockout.Finish;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private GameObject bancosDaEntrega;
        internal bool TemAcabamentoDaOrla => bancosDaEntrega != null;

        private void MontarAcabamentoDaEntrega(HarborBlockout arte)
        {
            Color grafite = new(.10f, .13f, .15f);
            Color areia = new(.47f, .34f, .23f);
            Color metal = new(.53f, .60f, .60f);
            Color turquesa = new(.18f, .78f, .70f);
            bancosDaEntrega = new GameObject("Bancos da entrega");
            bancosDaEntrega.transform.SetParent(shell, false);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float x = lado * .43f;
                arte.Part(bancosDaEntrega.transform, PrimitiveType.Cube, "Almofada do banco",
                    new(x, .81f, -.11f), new(.39f, .15f, .46f), areia, finish: Acabamento.Tecido);
                var encosto = arte.Part(bancosDaEntrega.transform, PrimitiveType.Cube, "Encosto do banco",
                    new(x, 1.01f, -.34f), new(.37f, .39f, .11f), areia, finish: Acabamento.Tecido);
                encosto.transform.localRotation = Quaternion.Euler(-12, 0, 0);
                arte.Part(bancosDaEntrega.transform, PrimitiveType.Cube, "Apoio de cabeça",
                    new(x, 1.25f, -.39f), new(.22f, .13f, .10f), grafite, finish: Acabamento.Tecido);
                Transform porta = doors[DoorIndex(lado)];
                arte.Part(porta, PrimitiveType.Cube, "Faixa da equipe da orla",
                    new(lado * .025f, .007f, -.60f), new(.018f, .076f, 1.12f), turquesa);
                arte.Part(porta, PrimitiveType.Cube, "Revestimento interno da porta",
                    new(-lado * .044f, .12f, -.64f), new(.054f, .19f, 1.04f), grafite, finish: Acabamento.Tecido);
                arte.Part(shell, PrimitiveType.Cube, "Acabamento da soleira",
                    new(lado * .91f, .39f, -.18f), new(.087f, .042f, 1.87f), grafite, finish: Acabamento.Rubber);
            }
            arte.Part(shell, PrimitiveType.Cube, "Painel do sedã", new(0, .94f, .59f),
                new(1.25f, .14f, .23f), grafite, finish: Acabamento.Rubber);
            arte.Part(shell, PrimitiveType.Cube, "Console central", new(0, .89f, .11f),
                new(.22f, .14f, .58f), grafite, finish: Acabamento.Rubber);
            var instrumentos = arte.Part(shell, PrimitiveType.Cube, "Mostrador analógico",
                new(-.43f, 1.04f, .53f), new(.29f, .09f, .10f), metal, finish: Acabamento.Metal);
            instrumentos.transform.localRotation = Quaternion.Euler(-22, 0, 0);
            for (int i = -1; i <= 1; i++)
            {
                var haste = arte.Part(shell, PrimitiveType.Cube, "Raio do volante", new(-.43f, 1.04f, .35f),
                    new(.028f, .27f, .032f), grafite, finish: Acabamento.Rubber);
                haste.transform.localRotation = Quaternion.Euler(-23, 0, i * 60);
            }
            arte.Part(shell, PrimitiveType.Cube, "Placa de identificação da orla", new(0, .61f, -2.225f),
                new(.38f, .13f, .025f), turquesa, finish: Acabamento.Paint);
        }
    }
}
