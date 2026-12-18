using UnityEngine;
namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // A pista fica fora do terreno do morro e antes da primeira travessa.
        // Cada pino e faixa é decorativo; o minijogo registra os pinos reais.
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
            for(int r=0;r<4;r++)
                for(int i=0;i<=r;i++)
                {
                    float x=-140+(i-r*.5f)*.28f,z=8.4f-r*.31f;
                    art.BatchDecoration(new Vector3(x,.16f,z),new Vector3(.14f,.20f,.14f),claro);
                    art.BatchDecoration(new Vector3(x,.23f,z),new Vector3(.15f,.035f,.15f),new Color(.79f,.19f,.17f));
                }
            art.BatchDecoration(new Vector3(-142.24f,1.55f,17.1f),new Vector3(.15f,3.1f,.15f),azul);
            art.BatchDecoration(new Vector3(-140,2.9f,17.1f),new Vector3(4.5f,.45f,.15f),azul);
            art.Sign("BOLICHE DA COSTA",new Vector3(-140,2.93f,17.19f),.14f,claro,180f);
        }
    }
}
