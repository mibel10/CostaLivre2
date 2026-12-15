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

        internal void PoseParkour(CostaParkour.Move move, Vector3 point, float progress, bool snap = false,
            float distanciaParede = .35f)
        {
            if (move == CostaParkour.Move.Mantle)
            {
                PoseDaBorda(point, progress, snap);
                return;
            }
            if (move != CostaParkour.Move.WallRun) return;
            // A passada comum ignoraria a parede e o Blend Tree ainda
            // poderia estar em repouso. Amostre o mesmo voo dos dois lados.
            Animate(Motion.Jump, progress: .29f + .29f * Ease(progress), snap: snap);
            float apoio = CostaPassada.ApoioDeTravessia(progress, false);
            if (apoio <= .001f) return;
            float passo = CostaTravessia.PassoNaParede(progress);
            float lado = Vector3.Dot(point, Root.right) < 0 ? 1f : -1f;
            bool direita = lado > 0;
            float alcance = Mathf.Clamp(distanciaParede - .078f, .16f, .59f);
            float carga = .5f + .5f * passo;
            float angulo = lado * (13f + carga * 7f) * apoio;
            Chest.rotation = Quaternion.AngleAxis(angulo, Root.forward) *
                Quaternion.AngleAxis(-lado * passo * 10f * apoio, Root.up) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-angulo * .72f, Root.forward) * Head.rotation;
            Vector3 interno = Root.TransformPoint(new Vector3(lado * (alcance - .07f * carga),
                .32f + .195f * carga, .25f * passo));
            Vector3 externo = Root.TransformPoint(new Vector3(-lado * .13f, .38f - .205f * carga, -.24f * passo));
            PernaEmVoo(direita, interno, apoio, Root.forward - Root.right * lado * .12f);
            PernaEmVoo(!direita, externo, apoio, Root.forward - Root.right * lado * .28f);
            Transform pe = direita ? rightFoot : leftFoot;
            pe.rotation = Quaternion.AngleAxis(lado * (66f - 24f * carga) * apoio, Root.forward) * pe.rotation;
            Transform mao = direita ? rightHand : leftHand;
            Vector3 deslizar = Root.TransformPoint(new Vector3(lado * alcance, 1.18f - .10f * passo, .23f - .11f * passo));
            AlignArm(direita ? rightShoulder : leftShoulder, direita ? rightElbow : leftElbow, mao,
                Vector3.Lerp(mao.position, deslizar, apoio), -Root.forward);
            Transform livre = direita ? leftShoulder : rightShoulder;
            livre.rotation = Quaternion.AngleAxis(-passo * 24f * apoio, Root.right) * livre.rotation;
        }

        internal void ImpulsoDaParede(Vector3 normal, float fase)
        {
            float direcao = Vector3.Dot(normal, Root.right);
            float peso = Ease(Mathf.Abs(direcao) / .48f);
            if (peso <= .001f || fase >= 1f) return;
            bool direita = direcao < 0;
            float lado = direita ? 1f : -1f;
            float soltar = peso * CostaTravessia.SoltarParede(fase);
            float girar = peso * CostaTravessia.Contrapor(fase);
            Chest.rotation = Quaternion.AngleAxis(lado * (14f * soltar - 7f * girar), Root.forward) *
                Quaternion.AngleAxis(-lado * 14f * girar, Root.up) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-lado * 9f * soltar, Root.forward) * Head.rotation;
            Vector3 empurrar = Root.TransformPoint(new Vector3(lado * (.26f + .075f * girar),
                .35f - .18f * girar, -.15f * girar));
            PernaEmVoo(direita, empurrar, soltar, Root.forward);
            Transform pe = direita ? rightFoot : leftFoot;
            pe.rotation = Quaternion.AngleAxis(lado * 58f * soltar, Root.forward) * pe.rotation;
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
            Transform braco = direita ? rightShoulder : leftShoulder;
            Transform cotovelo = direita ? rightElbow : leftElbow;
            Quaternion superior = braco.localRotation, inferior = cotovelo.localRotation;
            Agarrar(direita, borda, Root.forward, direita ? -Root.right : Root.right, .12f * peso);
            // Interpole também o polo do cotovelo na entrada e na soltura:
            // aproximar apenas o alvo já trocava a dobra inteira no primeiro quadro.
            Quaternion punho = mao.rotation;
            braco.localRotation = Quaternion.Slerp(superior, braco.localRotation, peso);
            cotovelo.localRotation = Quaternion.Slerp(inferior, cotovelo.localRotation, peso);
            mao.rotation = Quaternion.Slerp(inicial, punho, peso);
        }

        private void PernaEmVoo(bool direita, Vector3 alvo, float peso, Vector3 dobra)
        {
            if (peso < .001f) return;
            Transform pe = direita ? rightFoot : leftFoot;
            Quaternion inicial = pe.rotation;
            Transform coxa = direita ? rightThigh : leftThigh;
            Transform joelho = direita ? rightCalf : leftCalf;
            Quaternion superior = coxa.localRotation, inferior = joelho.localRotation;
            AlignLimb(coxa, joelho, pe, alvo, dobra);
            coxa.localRotation = Quaternion.Slerp(superior, coxa.localRotation, peso);
            joelho.localRotation = Quaternion.Slerp(inferior, joelho.localRotation, peso);
            Quaternion plano = Root.rotation * (direita ? baseDoPeDireito : baseDoPeEsquerdo);
            pe.rotation = Quaternion.Slerp(inicial, plano, peso);
        }
    }
}
