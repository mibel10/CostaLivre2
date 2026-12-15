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
            if (activeMotion != Motion.Idle || blend < 1f)
                Animate(Motion.Idle, snap: true);
            posturaBaixa.Avancar(true, 0f, imediato: true);
            crouchDrop = posturaBaixa.Queda;
            mesh.transform.localPosition = Vector3.down * crouchDrop;
            AplicarPosturaBaixa(true);
        }

        // O LOD de animação pode omitir uma amostra. Nunca acumular a
        // inclinação do tronco ou mover o quadril duas vezes na mesma pose.
        internal bool AmostrarRepousoDeNpc(Motion movimento, float distancia2, bool agachado,
            bool essencial = false)
        {
            bool troca = agachado ? posturaBaixa.Peso < 1f : posturaBaixa.Ativa;
            if (!DeveAmostrar(movimento, distancia2, out float dt, essencial || troca)) return false;
            uint anterior = AmostraVisual;
            Animate(movimento, tempoAmostrado: dt);
            if (anterior == AmostraVisual) return false;
            AgacharMorador(agachado, dt);
            return true;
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
        internal void AplicarPosturaBaixa(bool apoiado, float mistura = 1f)
        {
            if (!posturaBaixa.Ativa) return;
            float peso = posturaBaixa.Peso * mistura;
            Vector3 deslocamento = new(posturaBaixa.Balanco * peso,
                posturaBaixa.Elevacao * peso, -posturaBaixa.Recuo * mistura);
            mesh.transform.localPosition += deslocamento;
            Vector3 eixo = Root.right;
            float peito = CostaPosturaBaixa.Peito;
            if (coluna != null)
            {
                coluna.rotation = Quaternion.AngleAxis(CostaPosturaBaixa.Lombar * peso, eixo) * coluna.rotation;
                Transform dorsal = Chest.parent;
                if (dorsal != null && dorsal.parent == coluna)
                    dorsal.rotation = Quaternion.AngleAxis(CostaPosturaBaixa.Dorsal * peso, eixo) * dorsal.rotation;
                else peito += CostaPosturaBaixa.Dorsal;
            }
            else peito = 44f;
            Chest.rotation = Quaternion.AngleAxis(peito * peso, eixo) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis((coluna == null ? -33f : CostaPosturaBaixa.Cabeca) * peso, eixo) * Head.rotation;
            float giro = posturaBaixa.Torcao * peso * (1f - aimBlend);
            if (Mathf.Abs(giro) > .01f)
            {
                Chest.rotation = Quaternion.AngleAxis(giro, Root.up) * Chest.rotation;
                Head.rotation = Quaternion.AngleAxis(-giro * .75f, Root.up) * Head.rotation;
            }

            // Dobrar os cotovelos e afastá-los dos joelhos. As camadas de
            // interação, aplicadas em seguida, mantêm a prioridade nas mãos.
            Quaternion cotovelo = Quaternion.AngleAxis(CostaPosturaBaixa.Cotovelo * peso, eixo);
            Vector3 frente = Root.forward;
            leftShoulder.rotation = Quaternion.AngleAxis(-CostaPosturaBaixa.AbrirBracos * peso, frente) *
                Quaternion.AngleAxis(CostaPosturaBaixa.Ombro * peso + giro, eixo) * leftShoulder.rotation;
            rightShoulder.rotation = Quaternion.AngleAxis(CostaPosturaBaixa.AbrirBracos * peso, frente) *
                Quaternion.AngleAxis(CostaPosturaBaixa.Ombro * peso - giro, eixo) * rightShoulder.rotation;
            leftElbow.rotation = cotovelo * leftElbow.rotation;
            rightElbow.rotation = cotovelo * rightElbow.rotation;

            if (!apoiado || activeMotion == Motion.Roll) return;
            Vector3 compensar = Root.TransformVector(deslocamento + Vector3.down * crouchDrop);
            PernaAgachada(leftThigh, leftCalf, leftFoot, baseDoPeEsquerdo,
                posturaBaixa.Pe(true), compensar, peso);
            PernaAgachada(rightThigh, rightCalf, rightFoot, baseDoPeDireito,
                posturaBaixa.Pe(false), compensar, peso);
        }

        private void PernaAgachada(Transform coxa, Transform canela, Transform pe, Quaternion basePe,
            CostaPosturaBaixa.Alvo passo, Vector3 compensar, float peso)
        {
            // Reconstituir a posição do pé antes do abaixamento evita
            // enterrá-lo no meio da transição de entrada ou saída.
            Vector3 destino = new(passo.X, passo.Y, passo.Z);
            Vector3 alvo = Vector3.Lerp(pe.position - compensar, Root.TransformPoint(destino), peso);
            Quaternion sola = Root.rotation * basePe;
            if (Mathf.Abs(passo.Ponta) > .01f)
                sola = Quaternion.AngleAxis(passo.Ponta, Root.right) * sola;
            sola = Quaternion.Slerp(pe.rotation, sola, peso);
            AlignLimb(coxa, canela, pe, alvo, PoloDoJoelho(destino.x < 0f));
            pe.rotation = sola;
        }

        // Chegar aos mesmos alvos e polos da pose baixa no último quadro:
        // trocar a animação sem uma rotação brusca do tronco ou das solas.
        private void RecolherPernaDoDeslize(bool esquerdo, Transform coxa, Transform canela, Transform pe, float t)
        {
            Vector3 estendida = esquerdo ? new(-.21f, .085f, .29f) : new(.19f, .085f, .59f);
            var passo = posturaBaixa.Pe(esquerdo);
            Vector3 alvo = Vector3.Lerp(estendida, new(passo.X, passo.Y, passo.Z), t);
            AlignLimb(coxa, canela, pe, Root.TransformPoint(alvo), Vector3.Lerp(Root.forward, PoloDoJoelho(esquerdo), t));
            if (t > 0f)
                pe.rotation = Quaternion.Slerp(pe.rotation, Root.rotation * (esquerdo ? baseDoPeEsquerdo : baseDoPeDireito), t);
        }

        private void SoltarMaoDoDeslize(Transform ombro, Transform cotovelo, Transform mao,
            Vector3 alvo, Vector3 lado, float t)
        {
            if (t >= 1f) return;
            Quaternion braco = ombro.localRotation, antebraco = cotovelo.localRotation;
            AlignArm(ombro, cotovelo, mao, Root.TransformPoint(alvo), lado);
            if (t <= 0f) return;
            ombro.localRotation = Quaternion.Slerp(ombro.localRotation, braco, t);
            cotovelo.localRotation = Quaternion.Slerp(cotovelo.localRotation, antebraco, t);
        }

        private Vector3 PoloDoJoelho(bool esquerdo) => !posturaBaixa.Ativa ? Root.forward :
            Root.forward + Root.right * ((esquerdo ? -1f : 1f) * CostaPosturaBaixa.AberturaDoJoelho * posturaBaixa.Peso);
    }
}
