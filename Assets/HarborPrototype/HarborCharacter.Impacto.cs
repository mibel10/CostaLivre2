using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        // O grafo é manual e pode pular quadros por distância. Desfazer o passe
        // anterior antes de uma nova amostra impede a soma de rotações no LOD.
        private bool abaloAplicado;
        private Quaternion toraxSemAbalo, cabecaSemAbalo;
        private CostaRecuperacaoFisica recuperacaoFisica;

        internal bool EmRolamentoFisico => recuperacaoFisica.RolamentoAtivo;
        internal float FatorAmortecimentoQueda => recuperacaoFisica.FatorAmortecimentoQueda > 0f
            ? recuperacaoFisica.FatorAmortecimentoQueda : 1f;

        internal void IniciarRecuperacao(float intensidade = 1f) => recuperacaoFisica.IniciarImpacto(intensidade);

        internal bool AvaliarRolamentoQueda(float alturaQueda) => recuperacaoFisica.AvaliarQueda(alturaQueda);

        internal void AvancarRecuperacao(float dt) => recuperacaoFisica.Avancar(dt);

        private bool quedaAplicada, poseDeReplica, quedaDetalhada;
        private Quaternion giroDaReplica;
        private Quaternion alinhamento;
        private Vector3 origemVisual;
        private bool articulado;
        private Quaternion peitoBase, nucaBase, ombroEBase, ombroDBase, cotoveloEBase, cotoveloDBase;
        private Quaternion coxaEBase, coxaDBase, joelhoEBase, joelhoDBase;

        internal void RetirarQueda()
        {
            if (!quedaAplicada) return;
            quedaAplicada = false;
            if (meshVisual == null) return;
            meshVisual.SetLocalPositionAndRotation(origemVisual, alinhamento);
            if (!articulado) return;
            articulado = false;
            Chest.localRotation = peitoBase;
            Head.localRotation = nucaBase;
            leftShoulder.localRotation = ombroEBase;
            rightShoulder.localRotation = ombroDBase;
            leftElbow.localRotation = cotoveloEBase;
            rightElbow.localRotation = cotoveloDBase;
            leftThigh.localRotation = coxaEBase;
            rightThigh.localRotation = coxaDBase;
            leftCalf.localRotation = joelhoEBase;
            rightCalf.localRotation = joelhoDBase;
        }

        // Girar apenas a malha: Root continua vertical, sem alterar o rumo
        // de controle, a posição do pé da cápsula ou a autoridade da rede.
        internal void AplicarQueda(Vector3 eixo, in CostaQueda queda, bool detalhar = true) =>
            PosarQueda(eixo, queda.Inclinacao, queda.Juntas, queda.Peso, false, detalhar);

        internal void ApresentarQuedaLocal(Vector3 eixo, in CostaQueda queda, float distancia2, bool leve) =>
            AplicarQueda(eixo, queda, CostaRespostaFisica.DetalharQueda(
                distancia2, leve, quedaAplicada && !poseDeReplica, quedaDetalhada));

        internal void ApresentarQuedaRemota(float distancia2, bool leve)
        {
            bool detalhar = CostaRespostaFisica.DetalharQueda(
                distancia2, leve, quedaAplicada && poseDeReplica, quedaDetalhada);
            // A posição é local: se apenas a origem se deslocar, os mesmos
            // offsets continuam válidos. Animate/reciclagem invalidam o passe.
            if (quedaAplicada && poseDeReplica && quedaDetalhada == detalhar &&
                Mathf.Abs(Quaternion.Dot(giroDaReplica, Root.rotation)) > .999999f) return;
            Vector3 eixo = Vector3.Cross(Vector3.up, Root.up);
            float graus = Vector3.Angle(Vector3.up, Root.up);
            PosarQueda(eixo, graus, CostaJuntas.Replicar(graus), 1f, true, detalhar);
            giroDaReplica = Root.rotation;
        }

        private void PosarQueda(Vector3 eixo, float graus, in CostaJuntas juntas, float peso,
            bool replica, bool detalhar)
        {
            RetirarQueda();
            RetirarAbalo();
            if (!(graus > .01f && graus <= 90f) || meshVisual == null) return;
            Transform visual = meshVisual;
            alinhamento = visual.localRotation;
            origemVisual = visual.localPosition;
            quedaAplicada = true;
            poseDeReplica = replica;
            quedaDetalhada = detalhar;
            Quaternion giro = replica ? Quaternion.identity : Quaternion.AngleAxis(graus, eixo);
            if (!replica) visual.rotation = giro * visual.rotation;
            if (detalhar || graus > 46f) Articular(eixo, giro, juntas, peso, graus, detalhar);
            // Em réplica a inclinação já chegou na orientação do Root.
            Vector3 rumo = replica ? Root.up : giro * Vector3.up;
            visual.position -= new Vector3(rumo.x, 0f, rumo.z) * .63f;
            ApoiarCorpo(visual, graus);
        }

        private void Articular(Vector3 eixo, Quaternion giro, in CostaJuntas juntas, float peso, float graus, bool detalhar)
        {
            articulado = true;
            peitoBase = Chest.localRotation;
            nucaBase = Head.localRotation;
            ombroEBase = leftShoulder.localRotation;
            ombroDBase = rightShoulder.localRotation;
            cotoveloEBase = leftElbow.localRotation;
            cotoveloDBase = rightElbow.localRotation;
            coxaEBase = leftThigh.localRotation;
            coxaDBase = rightThigh.localRotation;
            joelhoEBase = leftCalf.localRotation;
            joelhoDBase = rightCalf.localRotation;

            // Referenciais anatômicos da pose inclinada, independentes dos
            // eixos locais importados nos três esqueletos Walker.
            Vector3 frente = giro * Root.forward, lado = giro * Root.right;
            if (detalhar)
            {
                Chest.rotation = Quaternion.AngleAxis(juntas.Torax * peso, eixo) * Chest.rotation;
                Head.rotation = Quaternion.AngleAxis(juntas.Nuca * peso, eixo) * Head.rotation;
                Membro(leftShoulder, leftElbow, juntas.OmbroE * peso, -1f);
                Membro(rightShoulder, rightElbow, juntas.OmbroD * peso, 1f);
                Perna(leftThigh, leftCalf, juntas.CoxaE * peso, -1f);
                Perna(rightThigh, rightCalf, juntas.CoxaD * peso, 1f);
            }

            void Membro(Transform ombro, Transform cotovelo, float abertura, float sentido)
            {
                ombro.rotation = Quaternion.AngleAxis(sentido * abertura, frente) * ombro.rotation;
                cotovelo.rotation = Quaternion.AngleAxis(-abertura * .84f, lado) * cotovelo.rotation;
            }

            void Perna(Transform coxa, Transform joelho, float dobra, float sentido)
            {
                coxa.rotation = Quaternion.AngleAxis(-dobra, lado) *
                    Quaternion.AngleAxis(sentido * dobra * .42f, frente) * coxa.rotation;
                joelho.rotation = Quaternion.AngleAxis(dobra * 1.74f, lado) * joelho.rotation;
            }

            if (graus <= 46f) return;
            // Evite erguer o corpo inteiro por uma mão ou pé sob o tronco.
            // Projete cada extremidade contra o plano de apoio da bacia,
            // preservando comprimento e limitando correções de articulação.
            float piso = Mathf.Min(Chest.position.y - .14f, Mathf.Min(leftThigh.position.y, rightThigh.position.y) - .127f);
            float limite = 63f * CostaRespostaFisica.Suave((graus - 46f) / 37f);
            Desimpedir(leftShoulder, leftElbow, piso + .07f, limite);
            Desimpedir(rightShoulder, rightElbow, piso + .07f, limite);
            Desimpedir(leftShoulder, leftHand, piso + .064f, limite * .55f);
            Desimpedir(rightShoulder, rightHand, piso + .064f, limite * .55f);
            Desimpedir(leftElbow, leftHand, piso + .064f, limite);
            Desimpedir(rightElbow, rightHand, piso + .064f, limite);
            Desimpedir(leftThigh, leftCalf, piso + .08f, limite);
            Desimpedir(rightThigh, rightCalf, piso + .08f, limite);
            Desimpedir(leftThigh, leftFoot, piso + .054f, limite * .55f);
            Desimpedir(rightThigh, rightFoot, piso + .054f, limite * .55f);
            Desimpedir(leftCalf, leftFoot, piso + .054f, limite);
            Desimpedir(rightCalf, rightFoot, piso + .054f, limite);
        }

        private static void Desimpedir(Transform junta, Transform ponta, float minimo, float limite)
        {
            Vector3 fim = ponta.position;
            if (fim.y >= minimo) return;
            Vector3 origem = junta.position;
            Vector3 atual = fim - origem;
            float plano2 = atual.x * atual.x + atual.z * atual.z;
            if (plano2 < .000001f) return;
            float altura = Mathf.Clamp(minimo - origem.y, -atual.magnitude, atual.magnitude);
            float ajuste = Mathf.Sqrt(Mathf.Max(0f, (atual.sqrMagnitude - altura * altura) / plano2));
            Vector3 alvo = new(atual.x * ajuste, altura, atual.z * ajuste);
            Quaternion gesto = Quaternion.FromToRotation(atual, alvo);
            junta.rotation = Quaternion.RotateTowards(Quaternion.identity, gesto, limite) * junta.rotation;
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
            // Novo abalo substitui a queda; não grave juntas já inclinadas
            // como pose de repouso quando a recuperação termina entre amostras.
            RetirarQueda();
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
