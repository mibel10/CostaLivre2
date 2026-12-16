using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        private static Vector3 DescansoDaMao(bool moto, int lado) =>
            moto ? new Vector3(lado * .235f,.91f,.27f) : new Vector3(lado * .22f,.55f,.27f);

        private static Vector3 ApoioDoPe(bool moto, int lado, float pedal)
        {
            if (moto) return new Vector3(lado * .267f,.451f,.129f);
            if (lado < 0) return new Vector3(-.16f,.13f,.48f);
            return new Vector3(.16f - .067f * Mathf.Max(0f, pedal),
                .13f - .018f * Mathf.Abs(pedal), .48f + .033f * Mathf.Abs(pedal));
        }

        private void ApoiarPesNaCabine(bool moto, float pedal)
        {
            AlignLimb(rightThigh, rightCalf, rightFoot, Root.TransformPoint(ApoioDoPe(moto, 1, pedal)), Root.forward);
            AlignLimb(leftThigh, leftCalf, leftFoot, Root.TransformPoint(ApoioDoPe(moto, -1, 0f)), Root.forward);
            leftFoot.rotation = Root.rotation * baseDoPeEsquerdo;
            rightFoot.rotation = Quaternion.AngleAxis(11f * pedal, Root.right) * Root.rotation * baseDoPeDireito;
        }

        private void AcompanharDirecao(in CostaPoseDoPiloto piloto, bool moto, float peso)
        {
            Transform eixo = moto && coluna != null ? coluna : Chest;
            eixo.rotation = Quaternion.AngleAxis(piloto.Giro * peso, Root.up) *
                Quaternion.AngleAxis(piloto.Flexao * peso, Root.right) *
                Quaternion.AngleAxis(piloto.Ombros * peso, Root.forward) * eixo.rotation;
            Head.rotation = Quaternion.AngleAxis(piloto.Olhar * peso, Root.up) *
                Quaternion.AngleAxis(piloto.Horizonte * peso, Root.forward) *
                Quaternion.AngleAxis(-(piloto.Flexao * .85f + (moto ? 8f : 0f)) * peso, Root.right) * Head.rotation;
        }

        // Não use a posição do controller: no multiplayer ele já está no destino.
        // Pés em coordenadas do passeio e da cabine evitam que o apoio acompanhe a
        // rotação da raiz. O banco de trás termina de pé como no posto de observação.
        internal void CruzarPorta(bool entrar, float progresso, int lado, int banco, CostaVehicle carro,
            in CostaCoreografiaVeicular pose, Vector3 passeio, Quaternion rumoNoPiso,
            in CostaVehicleMotion.BancoVisual destinoBanco, float percurso)
        {
            // A mão começa a alcançar antes de a raiz chegar ao ponto junto à porta.
            // Mantenha a passada até o fim do mesmo segmento amostrado por
            // CostaVehicleMotion; o IK da porta pode iniciar em paralelo.
            const float fimDaAproximacao = .35f;
            bool antesDaPorta = entrar && progresso < .29f;
            float aproximacao = entrar && progresso < fimDaAproximacao && percurso >= .08f
                ? Ease(progresso / fimDaAproximacao) : 1f;
            if (aproximacao < 1f)
            {
                bool correr = percurso >= 1.45f;
                // Não conservar a marcha lateral do controle durante o embarque.
                travelBlend = Vector2.up * (correr ? 1f : .48f);
                float velocidade = percurso / (fimDaAproximacao * CostaVehicleMotion.EnterTime);
                float passo = CostaPassada.MetrosPorCiclo(velocidade, correr, false);
                float ciclo = Mathf.Repeat(percurso * aproximacao / passo, 1f);
                Marchar(correr ? Motion.Run : Motion.Walk, 1f, ciclo, false);
            }
            else
                Animate(Motion.Idle, progress: antesDaPorta || activeMotion == Motion.Idle ? -1f : 0f);
            if (antesDaPorta) return;
            bool moto = carro.IsBike;
            bool aberto = !moto && banco >= 2;
            float apoio = CostaPassada.AjusteDaPorta(entrar, progresso);
            Vector3 assento = destinoBanco.Centro;
            Quaternion rumoSentado = destinoBanco.Rumo;
            float peso = aberto ? pose.Quadril * (1f - pose.Banco) : pose.Quadril;
            float alcancar = entrar ? pose.Macaneta * (1f - peso) : 0f;
            mesh.transform.localPosition = Vector3.down * (.53f * peso + .18f * alcancar +
                (moto ? .04f : .12f) * pose.Flexao * (1f - peso));
            if (coluna != null && alcancar > 0f)
                coluna.rotation = Quaternion.AngleAxis(22f * alcancar, Root.right) * coluna.rotation;
            if (!moto && peso > 0f) AjustarEncosto(carro.CabineBaixa, peso);

            Vector3 eixo = Root.right;
            float inclinar = (moto ? 19f : carro.CabineBaixa ? 23f : 16f) * pose.Flexao;
            float girar = -lado * (pose.Macaneta * 13f + pose.Flexao * 8f);
            Chest.rotation = Quaternion.AngleAxis(inclinar, eixo) * Quaternion.AngleAxis(girar, Root.up) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(-inclinar * .42f, eixo) *
                Quaternion.AngleAxis(lado * pose.Flexao * 12f, Root.up) * Head.rotation;
            if (aberto) apoio *= 1f - pose.Banco;
            if (apoio <= 0f)
            {
                if (dobras != null) AtualizarDobras();
                return;
            }

            bool volante = destinoBanco.TemVolante;
            if (volante) AcompanharDirecao(destinoBanco.Piloto, moto, pose.ApoioExterno);
            Vector3? macaneta = pose.Macaneta > 0f ? carro.DoorHandle(lado) : null;
            // A mão nunca segue a porta de um carro que já partiu.
            if (!entrar && macaneta.HasValue && (macaneta.Value - Root.position).sqrMagnitude > 3.24f)
                macaneta = null;
            Vector3 aro = volante ? (destinoBanco.Direita - destinoBanco.Esquerda).normalized : default;
            Vector3 dedos = moto ? (Root.forward - Root.up * .34f).normalized : Root.forward;
            Vector3 polegar = moto ? aro : Vector3.Cross(Root.forward, aro).normalized;
            for (int s = -1; s <= 1; s += 2)
            {
                bool externo = s == lado;
                bool direito = s > 0;
                float apoiar = externo ? pose.ApoioExterno : pose.ApoioInterno;
                Vector3 livre = Root.TransformPoint(new Vector3(s * .27f,
                    1.01f - peso * .30f, .18f + .13f * pose.Flexao));
                if (externo && macaneta.HasValue)
                    livre = Vector3.Lerp(livre, macaneta.Value, pose.Macaneta);
                Vector3 descanso = DescansoDaMao(moto, s);
                Vector3 destino = volante ? (direito ? destinoBanco.Direita : destinoBanco.Esquerda)
                    : assento + rumoSentado * descanso;
                Transform mao = direito ? rightHand : leftHand;
                Vector3 origem = Vector3.Lerp(mao.position, livre, apoio);
                if (volante && apoiar > 0f)
                {
                    Quaternion anterior = mao.rotation;
                    // Agarrar mede o contato da palma; a interpolação parte do pulso.
                    Agarrar(direito, Vector3.Lerp(origem + dedos * .078f, destino, apoiar),
                        dedos, moto && direito ? -polegar : polegar, destinoBanco.Piloto.Pressao * apoiar);
                    mao.rotation = Quaternion.Slerp(anterior, mao.rotation, apoiar);
                }
                else
                    AlignArm(direito ? rightShoulder : leftShoulder, direito ? rightElbow : leftElbow, mao,
                        Vector3.Lerp(origem, destino, apoiar * apoio), eixo * s);

                Transform pe = direito ? rightFoot : leftFoot;
                float curso = externo ? pose.PeExterno : pose.PeInterno;
                Vector3 solo = passeio + rumoNoPiso * new Vector3(s * .15f, .077f, externo ? -.055f : .055f);
                float carga = direito ? destinoBanco.Piloto.Pedal : 0f;
                Vector3 pedal = ApoioDoPe(moto, s, carga);
                Vector3 alvo = Vector3.Lerp(solo, assento + rumoSentado * pedal, curso)
                    + Vector3.up * pose.LevantarPe(externo, moto)
                    - rumoSentado * Vector3.forward * pose.RecuarPe(externo, moto);
                AlignLimb(direito ? rightThigh : leftThigh, direito ? rightCalf : leftCalf, pe,
                    Vector3.Lerp(pe.position, alvo, apoio), Root.forward);
                Quaternion repouso = direito ? baseDoPeDireito : baseDoPeEsquerdo;
                Quaternion orientacao = Quaternion.Slerp(rumoNoPiso, rumoSentado, curso);
                pe.rotation = Quaternion.Slerp(pe.rotation, orientacao *
                    Quaternion.AngleAxis(11f * carga * curso, Vector3.right) * repouso, apoio);
            }
            if (dobras != null) AtualizarDobras();
        }
    }
}
