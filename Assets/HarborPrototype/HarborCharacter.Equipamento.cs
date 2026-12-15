using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        private uint ultimoContato;

        internal void PlayGesture(Gesture gesture, float progress, Vector3 target = default, float intensity = .5f)
        {
            if (gesture == Gesture.None || !(progress >= 0f && progress <= 1f)) return;
            if (gesture == Gesture.Impact)
            {
                ReagirAoImpacto(target == default ? -Root.forward : Root.position - target, progress, intensity);
                return;
            }
            if (activeMotion == Motion.Roll || ultimoContato == AmostraVisual ||
                gesture is not (Gesture.Reach or Gesture.OpenDoor or Gesture.PickUp) ||
                !CostaCitizenNavigation.Finite(target)) return;
            ultimoContato = AmostraVisual;
            bool coleta = gesture == Gesture.PickUp;
            bool porta = gesture == Gesture.OpenDoor;
            var pose = new CostaGestoDeContato(progress, coleta, porta, intensity);
            if (pose.Alcance == 0f && pose.Flexao == 0f) return;

            // Reservar a mão que ancora o adereço. Usar a outra para o
            // contato em vez de atravessar o objeto com o item equipado.
            bool direita = !acao.Equipado;
            float lado = direita ? 1f : -1f;
            float altura = mesh.transform.localPosition.y;
            float inclinacao = pose.Flexao * (1f - .8f * posturaBaixa.Peso);
            Transform baseDoGesto = coleta && coluna != null ? coluna : Chest;
            baseDoGesto.rotation = Quaternion.AngleAxis(inclinacao, Root.right) * baseDoGesto.rotation;
            Chest.rotation = Quaternion.AngleAxis(pose.Giro * lado, Root.up) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-inclinacao * .56f, Root.right) *
                Quaternion.AngleAxis(-pose.Giro * lado * .65f, Root.up) * Head.rotation;

            Vector3 local = target == default
                ? new Vector3(lado * .225f, (coleta ? .79f : 1.16f) + altura, .47f)
                : Root.InverseTransformPoint(target);
            // Há marcadores no centro de prédios, nos pés de NPCs e fora da
            // cena. Apontar sem torcer o braço para trás nem atravessar o peito.
            local.x = lado * Mathf.Clamp(lado * local.x, -.13f, .75f);
            local.y = Mathf.Clamp(local.y, (coleta ? .51f : .82f) + altura, 1.68f + altura);
            local.z = Mathf.Clamp(local.z, .19f, .84f);
            if (coleta)
                local = Vector3.Lerp(local, new Vector3(lado * .165f, 1.09f + altura, .32f), pose.Recolher);
            Vector3 dedos = Root.forward;
            if (coleta) dedos -= Root.up * (.69f - .51f * pose.Recolher);
            if (porta) dedos += Root.up * (.25f - .50f * pose.Pressao);
            PalmaNoObjeto(direita, Root.TransformPoint(local), pose.Alcance, dedos, -lado * Root.right, pose.Pressao);

            if (direita && pose.Apoio > 0f)
            {
                Vector3 segurar = Root.TransformPoint(new Vector3(-.17f, .94f + altura + .1f * pose.Recolher, .34f));
                PalmaNoObjeto(false, segurar, pose.Apoio, Root.forward, Root.right, .28f);
            }
        }

        // O alvo é o centro da palma. Interpolar também o polo do cotovelo
        // na entrada e na soltura evita a troca de dobra no primeiro quadro.
        private void PalmaNoObjeto(bool direita, Vector3 alvoPalma, float peso, Vector3 dedos,
            Vector3 polegar, float pressao)
        {
            if (peso < .001f) return;
            Transform mao = direita ? rightHand : leftHand;
            Transform braco = direita ? rightShoulder : leftShoulder;
            Transform cotovelo = direita ? rightElbow : leftElbow;
            Quaternion inicial = mao.rotation;
            Quaternion superior = braco.localRotation, inferior = cotovelo.localRotation;
            Agarrar(direita, alvoPalma, dedos, polegar, pressao * peso);
            if (peso >= 1f) return;
            Quaternion punho = mao.rotation;
            braco.localRotation = Quaternion.Slerp(superior, braco.localRotation, peso);
            cotovelo.localRotation = Quaternion.Slerp(inferior, cotovelo.localRotation, peso);
            mao.rotation = Quaternion.Slerp(inicial, punho, peso);
        }

        internal Vector3 ReloadGrip(float amount)
        {
            if (!(amount > 0f && amount <= 1f)) return rightHand.position;
            float arco = amount * (1f - amount);
            Vector3 hold = Root.TransformPoint(new Vector3(.24f + .13f * arco,
                1.13f + mesh.transform.localPosition.y, .25f + .22f * arco));
            Chest.rotation = Quaternion.AngleAxis(-8f * amount, Root.up) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(6f * amount, Root.right) * Head.rotation;
            AlignArm(rightShoulder, rightElbow, rightHand, Vector3.Lerp(rightHand.position, hold, amount), Root.right);
            return rightHand.position;
        }

        internal void ReloadSupport(Vector3 target, float weight)
        {
            if (!(weight > 0f && weight <= 1f) || !CostaCitizenNavigation.Finite(target)) return;
            PalmaNoObjeto(false, target, weight, Root.forward, Root.right, .51f);
        }
    }
}
