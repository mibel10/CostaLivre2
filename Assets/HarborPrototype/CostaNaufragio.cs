using UnityEngine;

namespace CostaLivre
{
    internal static class CostaNaufragio
    {
        internal enum Etapa { Pedido, Busca, Entrega, Concluida }
        internal static readonly Vector3 Morador = new(153f, 0f, 62f);
        internal static readonly Vector3 Cais = new(139f, .08f, 62f);
        internal static readonly Vector3 Entrada = new(138f, -.75f, 65.2f);
        internal static readonly Vector3 Caixa = new(138.1f, -3.65f, 73f);
        internal const float Folego = 35f;
        internal static bool Perto(Vector3 a, Vector3 b, float r) => (a - b).sqrMagnitude <= r * r;

        internal static Vector3 Nadar(Vector3 pos, Vector3 comando, float delta)
        {
            pos += Vector3.ClampMagnitude(comando, 1f) * (3.1f * delta);
            return new Vector3(Mathf.Clamp(pos.x, 134.4f, 142.2f), Mathf.Clamp(pos.y, -5.3f, -.75f),
                Mathf.Clamp(pos.z, 65f, 77.5f));
        }

        internal static GameObject Montar(HarborBlockout arte)
        {
            arte.Sign("DONA LUZIA · VILA DAS GARÇAS", Morador + new Vector3(0, 1.88f, 1.9f), .13f, new Color(.92f, .78f, .49f));
            arte.Box("Banca de Dona Luzia", Morador + new Vector3(0, .53f, 1.25f), new Vector3(2f, 1.06f, .51f),
                new Color(.43f, .33f, .24f), true);
            arte.Sign("PONTO DE MERGULHO", Cais + new Vector3(0, 1.5f, 1.4f), .12f, CostaArquipelago.Azul);
            arte.Box("Casco naufragado", Caixa + new Vector3(0, -.58f, 0), new Vector3(4.1f, .65f, 6.5f),
                new Color(.23f, .20f, .17f), bake: false);
            for (int lado = -1; lado <= 1; lado += 2)
                arte.Box("Costado partido", Caixa + new Vector3(lado * 1.95f, .01f, -.4f),
                    new Vector3(.19f, 1.6f, 5f), new Color(.27f, .22f, .17f), bake: false);
            return arte.Box("Caixa de lembranças", Caixa, new Vector3(.67f, .53f, .58f),
                new Color(.94f, .63f, .23f), bake: false);
        }
    }
}
