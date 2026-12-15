using UnityEngine;
using UnityEngine.Playables;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        internal void PoseSalto(float fase, float velocidade, bool snap = false)
        {
            Animate(Motion.Jump, progress: CostaTravessia.Clipe(fase), snap: snap);
            if (fase >= CostaTravessia.Contato) return;
            float dobra = CostaTravessia.Recolher(fase) * mixer.GetInputWeight((int)Motion.Jump);
            if (dobra < .001f) return;
            float corrida = Mathf.InverseLerp(.5f, 6.5f, velocidade);
            // Perna de ataque e perna de arrasto distintas. Rotações no
            // referencial do jogador: os eixos locais de Walker são espelhados.
            Vector3 eixo = Root.right;
            float ataque = dobra * (12f + 12f * corrida);
            leftThigh.rotation = Quaternion.AngleAxis(-ataque, eixo) * leftThigh.rotation;
            leftCalf.rotation = Quaternion.AngleAxis(ataque * 1.43f, eixo) * leftCalf.rotation;
            leftFoot.rotation = Quaternion.AngleAxis(-ataque * .43f, eixo) * leftFoot.rotation;
            rightCalf.rotation = Quaternion.AngleAxis(dobra * (5f + 11f * corrida), eixo) * rightCalf.rotation;
            Chest.rotation = Quaternion.AngleAxis(-dobra * corrida * 9f, Root.up) *
                Quaternion.AngleAxis(dobra * 4f, eixo) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(dobra * corrida * 6f, Root.up) *
                Quaternion.AngleAxis(-dobra * 5f, eixo) * Head.rotation;
            rightShoulder.rotation = Quaternion.AngleAxis(-ataque * .55f, eixo) * rightShoulder.rotation;
            leftShoulder.rotation = Quaternion.AngleAxis(ataque * .45f, eixo) * leftShoulder.rotation;
        }

        internal void BraceLanding(float compressao, bool maosLivres)
        {
            if (compressao <= .001f) return;
            // O olhar estabiliza mesmo quando as mãos ainda têm uma tarefa.
            Head.rotation = Quaternion.AngleAxis(-compressao * 12f, Root.right) * Head.rotation;
            if (!maosLivres) return;
            float direita = Ease(compressao / .82f);
            float esquerda = Ease((compressao - .09f) / .80f);
            float altura = 1.04f - compressao * .27f;
            float abertura = .29f + compressao * .11f;
            Vector3 alvoD = Root.TransformPoint(new Vector3(abertura, altura, .47f));
            Vector3 alvoE = Root.TransformPoint(new Vector3(-abertura, altura + .05f, .34f));
            AlignArm(rightShoulder, rightElbow, rightHand, Vector3.Lerp(rightHand.position, alvoD, direita), Root.right);
            if (esquerda > .001f)
                AlignArm(leftShoulder, leftElbow, leftHand, Vector3.Lerp(leftHand.position, alvoE, esquerda), -Root.right);
        }

        internal void PoseParkour(CostaParkour.Move move, Vector3 point, float progress, bool snap = false)
        {
            if (move == CostaParkour.Move.Mantle)
            {
                PoseDaBorda(point, progress, snap);
                return;
            }
            if (move != CostaParkour.Move.WallRun) return;
            float apoio = CostaPassada.ApoioDeTravessia(progress, false);
            Animate(Motion.Run, snap: snap);
            if (apoio <= .001f) return;
            float side = Vector3.Dot(point, Root.right) < 0 ? -1 : 1;
            Chest.rotation = Quaternion.AngleAxis(side * -14f * apoio, Root.forward) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(side * 8f * apoio, Root.forward) * Head.rotation;
        }

        private void PoseDaBorda(Vector3 destino, float fase, bool snap)
        {
            Animate(Motion.Jump, progress: CostaTravessia.ClipeDaBorda(fase), snap: snap);
            float apoio = CostaPassada.ApoioDeTravessia(fase, true);
            if (apoio <= .001f) return;
            float altura = destino.y - Root.position.y;
            float puxar = apoio * Ease((.7f - fase) / .35f);
            float avancar = Ease((fase - .48f) / .29f);
            float baixo = 1f - Ease((altura - .45f) / .63f);
            float ceder = apoio * (.06f + .105f * baixo);
            mesh.transform.localPosition += new Vector3(0f, -ceder, .064f * puxar);
            float inclinacao = .7f * puxar + .3f * apoio;
            Chest.rotation = Quaternion.AngleAxis((15f + 13f * baixo) * inclinacao, Root.right) *
                Quaternion.AngleAxis(-9f * apoio, Root.up) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-15f * inclinacao, Root.right) * Head.rotation;

            // O ponto recebido é o destino dos pés, .56 m além da face.
            // Fixe as palmas 8 cm para dentro dela e nunca no destino final.
            Vector3 borda = destino - Root.forward * .48f;
            PalmaNaBorda(true, borda + Root.right * .21f, CostaTravessia.ApoioNaBorda(fase, altura, true));
            PalmaNaBorda(false, borda - Root.right * .21f, CostaTravessia.ApoioNaBorda(fase, altura, false));

            // Primeiro encolhe a perna de ataque, depois passa o calcanhar
            // sobre o topo. A segunda perna sai mais tarde e não cruza a face.
            float frente = CostaTravessia.PernaNaBorda(fase, true);
            float tras = CostaTravessia.PernaNaBorda(fase, false);
            Vector3 peE = Root.TransformPoint(new Vector3(-.17f, .42f - .24f * avancar, .04f + .26f * avancar));
            Vector3 peD = Root.TransformPoint(new Vector3(.16f, .27f, -.26f + .20f * avancar));
            PernaEmVoo(false, peE, frente, Root.forward - Root.right * .58f);
            PernaEmVoo(true, peD, tras, Root.forward + Root.right * .33f);
        }

        private void PalmaNaBorda(bool direita, Vector3 borda, float peso)
        {
            if (peso < .001f) return;
            Transform mao = direita ? rightHand : leftHand;
            Quaternion inicial = mao.rotation;
            Vector3 alvo = Vector3.Lerp(mao.position + Root.forward * .078f, borda, peso);
            Agarrar(direita, alvo, Root.forward, direita ? -Root.right : Root.right, .12f * peso);
            mao.rotation = Quaternion.Slerp(inicial, mao.rotation, peso);
        }

        private void PernaEmVoo(bool direita, Vector3 alvo, float peso, Vector3 dobra)
        {
            if (peso < .001f) return;
            Transform pe = direita ? rightFoot : leftFoot;
            Quaternion inicial = pe.rotation;
            AlignLimb(direita ? rightThigh : leftThigh, direita ? rightCalf : leftCalf,
                pe, Vector3.Lerp(pe.position, alvo, peso), dobra);
            Quaternion plano = Root.rotation * (direita ? baseDoPeDireito : baseDoPeEsquerdo);
            pe.rotation = Quaternion.Slerp(inicial, plano, peso);
        }
    }
}
