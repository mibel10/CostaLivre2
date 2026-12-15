using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // As peças são autoria local: uma curva de arco por mundo.
        // Geometria e materiais entram nas células
        // existentes; "models" é a lista liberada junto com HarborBlockout.
        private Mesh arcadaDoCentro;

        private void ModuloDeSantaLuz(Mesh malha, Vector3 centro, Vector3 escala, Color tinta, float giro = 0)
        {
            modulosUrbanos.Add((centro, malha, Matrix4x4.TRS(centro, Quaternion.Euler(0,giro,0), escala),
                SolidMaterial(tinta, Finish.Standard)));
        }

        internal void ArcoDeSantaLuz(Vector3 centro, float largura, Color cor)
        {
            if (arcadaDoCentro == null)
            {
                arcadaDoCentro = CostaMesh.Loft("Santa Luz · arco abatido",
                    new(-.5f,.12f,0,.52f),new(-.47f,.12f,.17f,.52f),new(-.37f,.12f,.29f,.52f),
                    new(-.21f,.12f,.39f,.52f),new(0,.12f,.43f,.52f),new(.21f,.12f,.39f,.52f),
                    new(.37f,.12f,.29f,.52f),new(.47f,.12f,.17f,.52f),new(.5f,.12f,0,.52f));
                models.Add(arcadaDoCentro);
            }
            ModuloDeSantaLuz(arcadaDoCentro,centro,new(1,1,largura),cor,90);
        }
    }
}
