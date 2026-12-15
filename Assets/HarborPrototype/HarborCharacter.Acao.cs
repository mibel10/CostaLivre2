using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        private CostaGestoDeAcao acao;
        private Vector3 ultimaDireita, ultimaEsquerda, origemDireita, origemEsquerda;

        internal void BatidaDaAcao(int indice) => acao.Marcar(indice, Time.timeAsDouble);

        internal void AnimarOponente(Transform adereco, bool movendo, bool alerta, float distancia2)
        {
            // AnimateDistance considera a segunda câmera quando a partida é local.
            uint antes = AmostraVisual;
            AnimateDistance(movendo ? Motion.Run : Motion.Idle, distancia2);
            if (antes == AmostraVisual) return;
            HoldWeapon(alerta, 0f, true);
            if (adereco != null) adereco.position = WeaponHand;
        }

        internal void PoseDeAcao(int indice, bool foco, float angulo, bool correndo, float fase)
        {
            if (indice == HarborArsenal.Knife) HoldKnife(correndo, fase);
            else if (indice >= 0) HoldWeapon(foco, angulo, HarborArsenal.IsHeavy(indice), indice);
            else if (PrepararAcao(-1, false) && acao.Troca < 1f)
                AplicarBracos(rightHand.position, leftHand.position, false);
        }

        private bool PrepararAcao(int indice, bool foco)
        {
            if (activeMotion == Motion.Roll || !acao.Preparar(AmostraVisual, indice, foco)) return false;
            if (acao.Trocou)
            {
                // Não trazer os pulsos do mundo antigo após virar, entrar num
                // carro ou reaparecer do pool. Uma segunda troca pode interromper a primeira.
                origemDireita = acao.PartiuLivre ? Root.InverseTransformPoint(rightHand.position) : ultimaDireita;
                origemEsquerda = acao.PartiuLivre ? Root.InverseTransformPoint(leftHand.position) : ultimaEsquerda;
            }
            return true;
        }

        private void ContrapesoDaAcao(float giro, float inclinacao)
        {
            float ganho = acao.Troca * (1f - posturaBaixa.Peso * .55f);
            giro *= ganho;
            inclinacao *= ganho;
            Chest.rotation = Quaternion.AngleAxis(giro, Root.up) *
                Quaternion.AngleAxis(inclinacao, Root.right) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-inclinacao * .8f, Root.right) *
                Quaternion.AngleAxis(-giro * .72f, Root.up) * Head.rotation;
        }

        private void AplicarBracos(Vector3 direita, Vector3 esquerda, bool apoiar)
        {
            float t = acao.Troca;
            if (t < 1f)
            {
                float arco = 4f * t * (1f - t);
                direita = Vector3.Lerp(Root.TransformPoint(origemDireita), direita, t)
                    + (Root.right * .049f - Root.up * .09f) * arco;
                esquerda = Vector3.Lerp(Root.TransformPoint(origemEsquerda), esquerda, t)
                    - (Root.right * .036f + Root.up * .062f) * arco;
            }
            AlignArm(rightShoulder, rightElbow, rightHand, direita, Root.right);
            if (apoiar || t < 1f) AlignArm(leftShoulder, leftElbow, leftHand, esquerda, -Root.right);
            ultimaDireita = Root.InverseTransformPoint(rightHand.position);
            ultimaEsquerda = Root.InverseTransformPoint(leftHand.position);
        }

        internal void HoldWeapon(bool aiming, float pitch, bool support, int indice = 0)
        {
            if (!PrepararAcao(indice, aiming)) return;
            float peso = Ease(aimBlend);
            float acento = acao.Acento(Time.timeAsDouble);
            float fase = Clock * 2f * Mathf.PI;
            float oscilacao = Mathf.Sin(fase);
            float amplitude = Mathf.Lerp(activeMotion == Motion.Run ? .042f : .021f, .006f, peso);
            float lado = support ? -5f : 3f;
            ContrapesoDaAcao(lado * (.45f + peso * .55f) + oscilacao * amplitude * 38f,
                3f * peso - (support ? 4f : 6f) * acento);

            Vector3 centro = new(.25f + oscilacao * amplitude * .35f,
                Mathf.Lerp(1.15f, 1.36f, peso) + mesh.transform.localPosition.y +
                    (1f - 2f * oscilacao * oscilacao) * amplitude + acento * .026f,
                Mathf.Lerp(.28f, .34f, peso) + oscilacao * amplitude * .4f - acento * .029f);
            Quaternion angulo = Quaternion.Euler(float.IsNaN(pitch) ? 0f : Mathf.Clamp(pitch, -45f, 55f), 0f, 0f);
            centro += (angulo * Vector3.forward - Vector3.forward) * (.17f * peso);
            Vector3 apoio = support ? new Vector3(-.074f, -.07f, .29f) : new Vector3(-.065f, -.04f, .055f);
            float carga = support ? Mathf.Lerp(.66f, 1f, peso) : peso;
            Vector3 esquerda = Vector3.Lerp(leftHand.position, Root.TransformPoint(centro + angulo * apoio), carga);
            AplicarBracos(Root.TransformPoint(centro), esquerda, carga > .001f);
        }

        internal void HoldKnife(bool sprinting, float swing)
        {
            if (!PrepararAcao(HarborArsenal.Knife, false)) return;
            var arco = new CostaGestoDeAcao.Arco(swing);
            float passo = sprinting ? Mathf.Sin(cicloDeApoio * 2f * Mathf.PI) : 0f;
            ContrapesoDaAcao(arco.Giro, 5f * arco.Cruzar - 3f * arco.Preparar);
            float y = mesh.transform.localPosition.y;
            Vector3 direita = new(.31f, (sprinting ? 1.03f : 1.17f) + y, .19f + passo * .16f);
            direita += new Vector3(.1f, .075f, -.08f) * arco.Preparar
                + new Vector3(-.16f, .14f, .35f) * arco.Cruzar
                + new Vector3(-.24f, -.012f, .16f) * arco.Retorno;
            Vector3 esquerda = Root.TransformPoint(new Vector3(-.28f - .09f * arco.Cruzar,
                1.18f + y + passo * .09f, .13f - passo * .27f));
            float carga = sprinting ? 1f : arco.Apoio;
            AplicarBracos(Root.TransformPoint(direita),
                Vector3.Lerp(leftHand.position, esquerda, carga), carga > .001f);
        }
    }
}
