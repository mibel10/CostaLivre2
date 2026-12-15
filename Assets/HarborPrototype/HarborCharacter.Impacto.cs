using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        // O grafo é manual e pode pular quadros por distância. Desfazer o passe
        // anterior antes de uma nova amostra impede a soma de rotações no LOD.
        private bool abaloAplicado;
        private Quaternion toraxSemAbalo, cabecaSemAbalo;

        private bool quedaAplicada;
        private Quaternion alinhamento;
        private Vector3 origemVisual;

        internal void RetirarQueda()
        {
            if (!quedaAplicada) return;
            quedaAplicada = false;
            if (mesh == null) return;
            mesh.transform.SetLocalPositionAndRotation(origemVisual, alinhamento);
        }

        // Girar apenas a malha: Root continua vertical, sem alterar o rumo
        // de controle, a posição do pé da cápsula ou a autoridade da rede.
        internal void AplicarQueda(Vector3 eixo, float graus, bool replica = false)
        {
            RetirarQueda();
            RetirarAbalo();
            if (!(graus > .01f && graus <= 90f) || mesh == null) return;
            Transform visual = mesh.transform;
            alinhamento = visual.localRotation;
            origemVisual = visual.localPosition;
            quedaAplicada = true;
            if (!replica) visual.rotation = Quaternion.AngleAxis(graus, eixo) * visual.rotation;
            // Em réplica a inclinação já chegou na orientação do Root.
            Vector3 rumo = replica ? Root.up : Quaternion.AngleAxis(graus, eixo) * Vector3.up;
            visual.position -= new Vector3(rumo.x, 0f, rumo.z) * .63f;
            ApoiarCorpo(visual, graus);
        }

        private void ApoiarCorpo(Transform visual, float graus)
        {
            // Limites do corpo em vez de Bounds do renderer (roupas, mochilas).
            // Mantém o chão do controlador como referência, mesmo no voo.
            float inferior = Mathf.Min(Head.position.y - .138f, Chest.position.y - .14f);
            inferior = Mathf.Min(inferior, Mathf.Min(leftFoot.position.y, rightFoot.position.y) - .054f);
            inferior = Mathf.Min(inferior, Mathf.Min(leftHand.position.y, rightHand.position.y) - .064f);
            inferior = Mathf.Min(inferior, Mathf.Min(leftCalf.position.y, rightCalf.position.y) - .086f);
            inferior = Mathf.Min(inferior, Mathf.Min(leftShoulder.position.y, rightShoulder.position.y) - .087f);
            inferior = Mathf.Min(inferior, Mathf.Min(leftElbow.position.y, rightElbow.position.y) - .064f);
            inferior = Mathf.Min(inferior, Mathf.Min(leftThigh.position.y, rightThigh.position.y) - .127f);
            float apoio = CostaRespostaFisica.Suave(graus / 34f);
            visual.position += Vector3.up * (Mathf.Clamp(Root.position.y - inferior, -.25f, .84f) * apoio);
        }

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
