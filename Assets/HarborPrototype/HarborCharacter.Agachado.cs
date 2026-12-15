using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        private CostaPosturaBaixa posturaBaixa;

        // Retomar uma pose que já estava baixa (ex.: rolagem interrompida
        // sob teto baixo). Não passar por um quadro artificial em pé.
        internal void CrouchPose()
        {
            posturaBaixa.Avancar(true, 0f, imediato: true);
            crouchDrop = posturaBaixa.Queda;
            mesh.transform.localPosition = Vector3.down * crouchDrop;
            AplicarPosturaBaixa(true);
        }

        // O LOD de animação pode omitir uma amostra. Nunca acumular a
        // inclinação do tronco ou mover o quadril duas vezes na mesma pose.
        internal void AmostrarRepousoDeNpc(Motion movimento, float distancia2, bool agachado)
        {
            if (skinRenderers.Length == 1 && !skinRenderers[0].isVisible) return;
            if (!DeveAmostrar(movimento, distancia2, out float dt)) return;
            Animate(movimento, tempoAmostrado: dt);
            AgacharMorador(agachado, dt);
        }

        private void AgacharMorador(bool agachado, float dt)
        {
            if (!agachado && !posturaBaixa.Ativa) return;
            posturaBaixa.Avancar(agachado, dt);
            crouchDrop = posturaBaixa.Queda;
            mesh.transform.localPosition += Vector3.down * crouchDrop;
            AplicarPosturaBaixa(true);
        }

        // Depois do grafo e das inclinações de movimento, antes do contato
        // com o piso e dos gestos. A malha se desloca, o Root nunca.
        internal void AplicarPosturaBaixa(bool apoiado)
        {
            if (!posturaBaixa.Ativa) return;
            float peso = posturaBaixa.Peso;
            Vector3 deslocamento = Vector3.back * posturaBaixa.Recuo;
            mesh.transform.localPosition += deslocamento;
            Vector3 eixo = Root.right;
            if (coluna != null)
                coluna.rotation = Quaternion.AngleAxis(30f * peso, eixo) * coluna.rotation;
            Chest.rotation = Quaternion.AngleAxis((coluna == null ? 37f : 9f) * peso, eixo) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-29f * peso, eixo) * Head.rotation;

            // Dobrar os cotovelos e afastá-los dos joelhos. As camadas de
            // interação, aplicadas em seguida, mantêm a prioridade nas mãos.
            Quaternion cotovelo = Quaternion.AngleAxis(-36f * peso, eixo);
            Vector3 frente = Root.forward;
            Quaternion ombro = Quaternion.AngleAxis(-24f * peso, eixo);
            leftShoulder.rotation = Quaternion.AngleAxis(-11f * peso, frente) * ombro * leftShoulder.rotation;
            rightShoulder.rotation = Quaternion.AngleAxis(11f * peso, frente) * ombro * rightShoulder.rotation;
            leftElbow.rotation = cotovelo * leftElbow.rotation;
            rightElbow.rotation = cotovelo * rightElbow.rotation;

            if (!apoiado || activeMotion == Motion.Roll) return;
            Vector3 compensar = Root.TransformVector(deslocamento + Vector3.down * crouchDrop);
            PernaAgachada(leftThigh, leftCalf, leftFoot, baseDoPeEsquerdo,
                new Vector3(-.159f, .081f, .047f), compensar, peso);
            PernaAgachada(rightThigh, rightCalf, rightFoot, baseDoPeDireito,
                new Vector3(.159f, .081f, -.061f), compensar, peso);
        }

        private void PernaAgachada(Transform coxa, Transform canela, Transform pe, Quaternion basePe,
            Vector3 destino, Vector3 compensar, float peso)
        {
            // Reconstituir a posição do pé antes do abaixamento evita
            // enterrá-lo no meio da transição de entrada ou saída.
            Vector3 alvo = Vector3.Lerp(pe.position - compensar, Root.TransformPoint(destino), peso);
            Quaternion sola = Quaternion.Slerp(pe.rotation, Root.rotation * basePe, peso);
            Vector3 joelho = Root.forward + Root.right * (Mathf.Sign(destino.x) * .24f * peso);
            AlignLimb(coxa, canela, pe, alvo, joelho);
            pe.rotation = sola;
        }
    }
}
