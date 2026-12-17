using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        private CostaPassada passadaDoAtor;
        private float cicloDeApoio;
        private bool temOrigem, escalaNoCarro;
        private int palmasFechadas;
        private readonly Quaternion baseDoPeEsquerdo, baseDoPeDireito;
        private bool marchando;
        private Vector3 ultimaAmostra;
        private Vector2 balancoDeApoio, anguloDoOlhar;
        private readonly Transform coluna;
        private readonly Vector3 escalaOriginal;
        private readonly Palma maoEsquerda, maoDireita;

        // O pé, a árvore direcional e o som compartilham o mesmo ciclo, inclusive
        // ao passar de caminhada para corrida. Não reprocesse o delta de tempo.
        private void Marchar(Motion motion, float ritmo, float ciclo, bool snap, float tempoAmostrado = -1f)
        {
            cicloDeApoio = ciclo;
            marchando = IsGait(motion);
            Animate(motion, motion == Motion.Idle ? 1f : ritmo,
                marchando ? CostaPassada.NoClipe(ciclo, motion == Motion.Run) : -1f, snap, tempoAmostrado);
            marchando = false;
        }

        internal void PassoRemoto(bool andando, bool correndo, bool agachado,
            float metros, float velocidade, float ritmo, bool snap, float cicloDoSom = -1f, float tempoAmostrado = -1f)
        {
            if (cicloDoSom < 0f)
            {
                if (snap || !andando) passadaDoAtor = default;
                else passadaDoAtor.Avancar(metros, velocidade, correndo, agachado);
                cicloDoSom = passadaDoAtor.Ciclo;
            }
            Marchar(!andando ? Motion.Idle : correndo ? Motion.Run : Motion.Walk, ritmo, cicloDoSom, snap, tempoAmostrado);
        }

        // O deslocamento já inclui os passos de simulação sem amostra visual.
        // Só sobreponha gestos quando o grafo realmente fornecer uma nova pose.
        internal bool AmostrarMorador(float velocidade, float distancia2, bool agachado = false)
        {
            Motion motion = velocidade > 2.5f ? Motion.Run : velocidade > .08f ? Motion.Walk : Motion.Idle;
            if (!DeveAmostrar(motion, distancia2, out float tempo, agachado || posturaBaixa.Ativa))
            {
                if (ritmoDaPose.Oculta && temOrigem) LimparMorador();
                return false;
            }
            Vector3 posicao = Root.position;
            Vector3 delta = posicao - ultimaAmostra;
            delta.y = 0f;
            float metros = delta.magnitude;
            uint anterior = AmostraVisual;
            PassoRemoto(motion != Motion.Idle, motion == Motion.Run, false, metros,
                velocidade, motion == Motion.Run ? 1.1f : .72f, !temOrigem || metros > 1.5f,
                tempoAmostrado: tempo);
            if (anterior == AmostraVisual) return false;
            AgacharMorador(agachado, tempo);
            ultimaAmostra = posicao;
            temOrigem = true;
            return true;
        }

        private void TransferirPeso(Vector3 aceleracao, float dt, bool apoiado)
        {
            Vector2 forca = apoiado ? Vector2.ClampMagnitude(new Vector2(aceleracao.x, aceleracao.z) / 26f, 1f) : Vector2.zero;
            float lado = Mathf.Cos(cicloDeApoio * 2f * Mathf.PI);
            Vector2 alvo = new(forca.x - Mathf.Abs(forca.y) * lado * .48f, forca.y);
            balancoDeApoio = Vector2.Lerp(balancoDeApoio, alvo, 1f - Mathf.Exp(-dt * 18f));
            if (balancoDeApoio.sqrMagnitude < .0001f) return;
            // O centro de massa cede alguns centímetros antes de a perna de
            // apoio estender. Root, colisão e a direção do input não se movem.
            mesh.transform.localPosition -= new Vector3(balancoDeApoio.x * .029f, 0f, balancoDeApoio.y * .032f);
            Quaternion retorno = Quaternion.AngleAxis(-balancoDeApoio.y * 3.9f, Root.right) *
                Quaternion.AngleAxis(balancoDeApoio.x * 3.2f, Root.forward);
            Head.rotation = retorno * Head.rotation;
        }

        private void OlharPara(Vector3 alvo, float peso, float foco = 1f)
        {
            Vector3 local = Root.InverseTransformDirection(alvo - Head.position);
            float plano = Mathf.Sqrt(local.x * local.x + local.z * local.z);
            // Se o alvo passar atrás do ombro, deixe o corpo fazer a curva.
            // Sem esta atenuação a cabeça trocava de lado em um único quadro.
            float alcance = peso * Mathf.InverseLerp(-.52f, .16f, local.z / Mathf.Max(.001f, plano));
            Vector2 angulo = local.sqrMagnitude < .004f || alcance <= 0f ? Vector2.zero :
                new Vector2(Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -54f, 54f),
                    Mathf.Clamp(-Mathf.Atan2(local.y, plano) * Mathf.Rad2Deg, -22f, 37f)) * alcance;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            anguloDoOlhar = Vector2.Lerp(anguloDoOlhar, angulo, 1f - Mathf.Exp(-12f * dt));
            // Amortecer a saída também depois da filtragem. Antes o último
            // ângulo persistia até o corte de fala, causando um salto na cabeça.
            Quaternion raiz = Root.rotation;
            Vector3 cima = raiz * Vector3.up, direita = raiz * Vector3.right;
            Head.rotation = Quaternion.AngleAxis(anguloDoOlhar.x * .78f * foco, cima) *
                Quaternion.AngleAxis(anguloDoOlhar.y * .76f * foco, direita) * Head.rotation;
            float yaw = Mathf.Clamp(angulo.x - anguloDoOlhar.x * .78f, -13f, 13f) * foco;
            float pitch = Mathf.Clamp(angulo.y - anguloDoOlhar.y * .76f, -9f, 9f) * foco;
            Quaternion olhos = Quaternion.AngleAxis(yaw, cima) * Quaternion.AngleAxis(pitch, direita);
            OrientarOlho(leftEye, olhos, leftEyeRest);
            OrientarOlho(rightEye, olhos, rightEyeRest);
        }

        private static void OrientarOlho(Transform olho, Quaternion giro, Quaternion repouso)
        {
            if (olho == null) return;
            Transform pai = olho.parent;
            if (pai != null) olho.rotation = giro * pai.rotation * repouso;
        }

        // Não presuma a orientação dos eixos locais do FBX: medimos o eixo da
        // palma e o lado do indicador na bind pose, para as duas mãos.
        private readonly struct Palma
        {
            private readonly Transform pulso;
            private readonly Quaternion referencia;
            private readonly Transform[] falanges;
            private readonly Quaternion[] repouso;
            private readonly bool esquerda, calibrada;
            private static readonly string[] nomesE =
                { "index_01_L", "middle_01_L", "ring_01_L", "pinky_01_L",
                  "index_02_L", "middle_02_L", "ring_02_L", "pinky_02_L" };
            private static readonly string[] nomesD =
                { "index_01_R", "middle_01_R", "ring_01_R", "pinky_01_R",
                  "index_02_R", "middle_02_R", "ring_02_R", "pinky_02_R" };

            internal Palma(CostaRigReborn rig, Transform mao, bool ladoEsquerdo)
            {
                pulso = mao;
                esquerda = ladoEsquerdo;
                string[] nomes = esquerda ? nomesE : nomesD;
                falanges = new Transform[nomes.Length];
                repouso = new Quaternion[nomes.Length];
                for (int i = 0; i < nomes.Length; i++)
                {
                    Transform falange = falanges[i] = rig[nomes[i]];
                    if (falange != null) repouso[i] = falange.localRotation;
                }
                referencia = Quaternion.identity;
                calibrada = false;
                if (falanges[0] == null || falanges[1] == null || falanges[3] == null) return;
                Vector3 dedos = falanges[1].position - pulso.position;
                Vector3 polegar = falanges[0].position - falanges[3].position;
                if (Vector3.Cross(dedos, polegar).sqrMagnitude > 1e-9f)
                {
                    referencia = Quaternion.Inverse(Quaternion.LookRotation(dedos, polegar)) * pulso.rotation;
                    calibrada = true;
                }
            }

            internal void Fechar(Vector3 direcao, Vector3 polegar, float pressao)
            {
                if (!calibrada || Vector3.Cross(direcao, polegar).sqrMagnitude < .0001f) return;
                Quaternion baseMao = Quaternion.LookRotation(direcao, polegar);
                pulso.rotation = baseMao * referencia;
                Vector3 eixo = baseMao * Vector3.up;
                float angulo = pressao * (esquerda ? 1f : -1f);
                Quaternion curva = Quaternion.AngleAxis(angulo * 42f, eixo);
                for (int i = 0; i < falanges.Length; i++)
                {
                    if (i == 4) curva = Quaternion.AngleAxis(angulo * 57f, eixo);
                    Transform falange = falanges[i];
                    if (falange == null) continue;
                    Transform pai = falange.parent;
                    if (pai != null) falange.rotation = curva * pai.rotation * repouso[i];
                }
            }

            internal void Soltar()
            {
                for (int i = 0; i < falanges.Length; i++)
                    if (falanges[i] != null) falanges[i].localRotation = repouso[i];
            }
        }

        // O alvo é o contato da palma, não a origem do osso do pulso.
        private Vector3 Agarrar(bool direita, Vector3 contato, Vector3 direcao, Vector3 polegar, float pressao)
        {
            const float comprimento = .078f;
            Transform mao = direita ? rightHand : leftHand;
            if (mao == null) return Vector3.zero;
            if (!CostaPoloDaMao.Finito(contato) || !CostaPoloDaMao.Finito(direcao) ||
                !CostaPoloDaMao.Finito(polegar) || !CostaPoloDaMao.Finito(mao.position) ||
                !(direcao.sqrMagnitude >= 1e-5f && direcao.sqrMagnitude < 1e8f) ||
                float.IsNaN(pressao) || float.IsInfinity(pressao))
                return mao.position;
            pressao = Mathf.Clamp01(pressao);
            Vector3 dedos = direcao.normalized;
            Vector3 alvo = contato - dedos * comprimento;
            AlignArm(direita ? rightShoulder : leftShoulder, direita ? rightElbow : leftElbow,
                mao, alvo, direita ? Root.right : -Root.right);
            (direita ? maoDireita : maoEsquerda).Fechar(dedos, polegar, pressao);
            palmasFechadas |= direita ? 2 : 1;
            return mao.position + dedos * comprimento;
        }

        private void AbrirPalmas()
        {
            if ((palmasFechadas & 1) != 0) maoEsquerda.Soltar();
            if ((palmasFechadas & 2) != 0) maoDireita.Soltar();
            palmasFechadas = 0;
        }

        private void BancoDianteiro(CostaVehicle veiculo, float pedal = 0f)
        {
            Sentar();
            AjustarEncosto(veiculo.CabineBaixa, 1f);
            ApoiarPesNaCabine(false, pedal);
        }

        internal void Passageiro(CostaVehicle veiculo)
        {
            BancoDianteiro(veiculo);
            AlignArm(rightShoulder, rightElbow, rightHand, Root.TransformPoint(new(.22f,.55f,.27f)), Root.right);
            AlignArm(leftShoulder, leftElbow, leftHand, Root.TransformPoint(new(-.22f,.55f,.27f)), -Root.right);
            if (dobras != null) AtualizarDobras();
        }

        private void AjustarEncosto(bool baixo, float peso)
        {
            // Um banco concha mais adiantado e inclinado acomoda o cabelo sem
            // achatar o modelo num único eixo. O próximo Animate restaura a escala.
            float fator = Mathf.Lerp(1f, baixo ? .895f : .968f, peso);
            mesh.transform.localScale = escalaOriginal * fator;
            escalaNoCarro = true;
            mesh.transform.localPosition += peso * new Vector3(0f, baixo ? .024f : .005f, baixo ? .268f : .105f);
            if (coluna != null)
            {
                // Ombros dentro do alcance das duas pegas mesmo com o aro
                // esterçado. Não esticar os braços nem alterar a posição física.
                float angulo = (baixo ? -17f : 6f) * peso;
                coluna.rotation = Quaternion.AngleAxis(angulo, Root.right) * coluna.rotation;
                Head.rotation = Quaternion.AngleAxis(-angulo * .80f, Root.right) * Head.rotation;
            }
            // Limite de altura do banco em relação à raiz visual. A tampa do
            // crânio com o penteado mais alto fica até .27 m acima de head.
            float topo = Vector3.Dot(Head.position - Root.position, Root.up) + .27f * fator;
            float folga = Mathf.Max(0f, topo - (baixo ? 1.055f : 1.255f));
            mesh.transform.localPosition -= Vector3.up * (folga * peso);
        }
    }
}
