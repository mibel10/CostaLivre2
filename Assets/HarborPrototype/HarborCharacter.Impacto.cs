using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        // O grafo é manual e pode pular quadros por distância. Desfazer o passe
        // anterior antes de uma nova amostra impede a soma de rotações no LOD.
        private bool abaloAplicado;
        private Quaternion toraxSemAbalo, cabecaSemAbalo;

        internal void RetirarAbalo()
        {
            if (!abaloAplicado) return;
            abaloAplicado = false;
            if (Chest != null) Chest.localRotation = toraxSemAbalo;
            if (Head != null) Head.localRotation = cabecaSemAbalo;
        }

        internal void ReagirAoImpacto(Vector3 empurrao, float fase, float intensidade)
        {
            RetirarAbalo();
            float impulso = CostaRespostaFisica.Abalo(fase, intensidade);
            if (Mathf.Abs(impulso) < .001f || !CostaCitizenNavigation.Finite(empurrao)) return;
            empurrao.y = 0f;
            Vector3 direcao = empurrao.sqrMagnitude < .0001f ? -Root.forward : empurrao.normalized;
            Vector3 eixo = Vector3.Cross(Vector3.up, direcao);
            float lado = Vector3.Dot(direcao, Root.right);
            toraxSemAbalo = Chest.localRotation;
            cabecaSemAbalo = Head.localRotation;
            abaloAplicado = true;
            Chest.rotation = Quaternion.AngleAxis(impulso, eixo) *
                Quaternion.AngleAxis(-lado * impulso * .34f, Root.up) * Chest.rotation;
            // A cabeça retém o olhar por um instante e acompanha o tronco depois.
            float atraso = CostaRespostaFisica.Abalo((fase - .08f) / .92f, intensidade);
            Head.rotation = Quaternion.AngleAxis(atraso * .45f - impulso * .56f, eixo) * Head.rotation;
        }
    }
}
