using UnityEngine;
namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // A pista fica fora do terreno do morro e antes da primeira travessa.
        // Pinos dinâmicos são criados e removidos pelo minijogo ao entrar e sair.
        internal static Vector3 EntradaBoliche22 => new(-140f,0f,19.5f);
        internal void MontarBoliche22()
        {
            var madeira=new Color(.59f,.38f,.21f);
            var claro=new Color(.93f,.88f,.73f);
            var azul=new Color(.16f,.43f,.47f);
            art.Box("Boliche · piso da pista",new Vector3(-140,.035f,12f),
                new Vector3(4.4f,.07f,10f),madeira, false);
            for(int i=-2;i<=2;i++)
                art.BatchDecoration(new Vector3(-140+i*.78f,.075f,12f),new Vector3(.045f,.01f,9.8f),claro);
            art.BatchDecoration(new Vector3(-140,.08f,16.48f),new Vector3(4.25f,.012f,.08f),azul);
            // Cinco setas de mira afunilam para os pinos; pintura plana, sem colisão.
            for(int i=-2;i<=2;i++)
            for(int lado=-1;lado<=1;lado+=2)
                art.MosaicoUrbano(new Vector3(-140f+i*.49f+lado*.043f,.087f,13.26f+Mathf.Abs(i)*.27f),
                    .058f,.19f,azul,lado*32f);
            art.BatchDecoration(new Vector3(-142.24f,1.55f,17.1f),new Vector3(.15f,3.1f,.15f),azul);
            art.BatchDecoration(new Vector3(-137.76f,1.55f,17.1f),new Vector3(.15f,3.1f,.15f),azul);
            art.BatchDecoration(new Vector3(-140,2.9f,17.1f),new Vector3(4.5f,.45f,.15f),azul);
            art.Sign("BOLICHE DA COSTA",new Vector3(-140,2.93f,17.19f),.14f,claro,180f);
        }
    }
}
