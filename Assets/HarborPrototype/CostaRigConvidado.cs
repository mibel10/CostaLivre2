using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // O FBX fornece os pivôs rígidos. O relógio do desafio anima os ossos mesmo com o mundo congelado.
    internal sealed class CostaRigConvidado
    {
        private sealed class Lado
        {
            internal Transform Braco, Antebraco, Mao, Coxa, Canela, Pe;

            internal Lado(Dictionary<string, Transform> joints, string sufixo)
            {
                Braco = joints["Braco_" + sufixo];
                Antebraco = joints["Antebraco_" + sufixo];
                Mao = joints["Mao_" + sufixo];
                Coxa = joints["Coxa_" + sufixo];
                Canela = joints["Canela_" + sufixo];
                Pe = joints["Pe_" + sufixo];
            }
        }

        private static readonly string[] Juntas =
        {
            "Quadril", "Torso", "Cabeca",
            "Braco_E", "Antebraco_E", "Mao_E", "Coxa_E", "Canela_E", "Pe_E",
            "Braco_D", "Antebraco_D", "Mao_D", "Coxa_D", "Canela_D", "Pe_D"
        };

        private readonly Transform quadril, torso, cabeca;
        private readonly Lado esquerdo, direito;
        private readonly float alturaQuadril;
        private float intensidade;
        internal Transform Raiz { get; }

        private CostaRigConvidado(Transform raiz, Dictionary<string, Transform> joints)
        {
            Raiz = raiz;
            quadril = joints["Quadril"];
            torso = joints["Torso"];
            cabeca = joints["Cabeca"];
            alturaQuadril = quadril.localPosition.y;
            esquerdo = new Lado(joints, "E");
            direito = new Lado(joints, "D");
        }

        internal static CostaRigConvidado Montar(GameObject modelo, Transform pai, Vector3 posicao, float yaw, HarborBlockout arte)
        {
            if (modelo == null)
                return null;
            var instancia = Object.Instantiate(modelo, pai);
            instancia.transform.SetLocalPositionAndRotation(posicao, Quaternion.Euler(0, yaw, 0));
            var juntas = new Dictionary<string, Transform>();
            foreach (Transform osso in instancia.GetComponentsInChildren<Transform>(true))
                juntas.TryAdd(osso.name, osso);
            foreach (string nome in Juntas)
            {
                if (juntas.ContainsKey(nome))
                    continue;
                Debug.LogError($"O modelo {modelo.name} não tem a junta {nome}.", instancia);
                instancia.SetActive(false);
                Object.Destroy(instancia);
                return null;
            }

            foreach (var render in instancia.GetComponentsInChildren<MeshRenderer>(true))
            {
                render.shadowCastingMode = ShadowCastingMode.Off;
                render.receiveShadows = true;
                var materiais = render.sharedMaterials;
                for (int i = 0; i < materiais.Length; i++)
                {
                    if (materiais[i] != null && materiais[i].HasProperty("_Color"))
                        materiais[i] = arte.MaterialDoConvidado(materiais[i].color);
                    else if (materiais[i] != null && materiais[i].HasProperty("_BaseColor"))
                        materiais[i] = arte.MaterialDoConvidado(materiais[i].GetColor("_BaseColor"));
                }
                render.sharedMaterials = materiais;
            }
            return new CostaRigConvidado(instancia.transform, juntas);
        }

        internal void PoseDoDesafio(int pose, float pulso, bool resultado, bool vitoria, float dt)
        {
            AtualizarTransicao(dt);
            float acento = Mathf.Sin(pulso * Mathf.PI);
            if (resultado)
                pose = vitoria ? 0 : -1;
            Vector3 alvoE, alvoD;
            switch (pose)
            {
                case 0:
                    Tronco(new(-10, -17, -7), new(6, 10, 9));
                    alvoE = new(-.40f, .60f, .05f);
                    alvoD = new(.09f, .57f, .28f);
                    Pernas(13, -12, 22, 8);
                    break;
                case 1:
                    Tronco(new(16, 13, 6), new(-14, -8, -3));
                    alvoE = new(-.05f, .09f, .38f);
                    alvoD = new(.43f, .15f, .19f);
                    Pernas(42, 29, 65, 52);
                    break;
                case 2:
                    Tronco(new(-3, -29, 16), new(4, 18, -16));
                    alvoE = new(-.63f, .32f, .04f);
                    alvoD = new(.21f, .11f, .27f);
                    Pernas(4, 18, 12, 34);
                    break;
                default:
                    Tronco(new(0, 0, acento * 2), new(0, acento * 4, 0));
                    alvoE = new(-.29f, -.12f, .08f);
                    alvoD = new(.29f, -.12f, .08f);
                    Pernas(8, 8, 14, 14);
                    break;
            }
            Braco(esquerdo, alvoE, -1f);
            Braco(direito, alvoD, 1f);
            ApoiarNoPiso();
        }

        internal void Dancar(int gesto, float pulso, bool manon, bool resposta, bool vitoria, bool final, float dt)
        {
            AtualizarTransicao(dt);
            float impulso = Mathf.Sin(pulso * Mathf.PI);
            if (gesto < 0)
                impulso *= .20f;
            float direcao = gesto == 1 ? -1f : 1f;
            Tronco(new(-3, pulso * direcao * 6f, direcao * impulso * 8f),
                new(-impulso * 5f, manon ? -8f : 8f, -impulso * direcao * 4f));

            Vector3 alvoE = new(-.30f, .05f, .10f), alvoD = new(.30f, .05f, .10f);
            if (final && vitoria)
            {
                alvoE = new(-.43f, .65f, .13f);
                alvoD = new(.43f, .65f, .13f);
            }
            else if (gesto >= 0 && (manon || gesto == 0))
            {
                // As mãos de Manon se encontram no começo de cada batida de demonstração ou resposta.
                float palma = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(pulso / .63f));
                float abertura = Mathf.Lerp(.34f, .065f, palma);
                alvoE = new(-abertura, .29f, .33f);
                alvoD = new(abertura, .29f, .33f);
            }
            else if (gesto == 1)
            {
                alvoE = new(-.47f, .32f, .12f);
                alvoD = new(.13f, .19f, .28f);
            }
            else if (gesto == 2)
            {
                alvoE = new(-.25f, .22f, .22f);
                alvoD = new(.32f, resposta ? .43f : .61f, .25f);
            }

            if (gesto == 1)
                Pernas(12 + 31 * impulso, 8, 12 + 26 * impulso, 13);
            else
                Pernas(9 + 7 * impulso, 9, 17 + 8 * impulso, 15);
            Braco(esquerdo, alvoE, -1f);
            Braco(direito, alvoD, 1f);
            ApoiarNoPiso();
        }

        private void AtualizarTransicao(float dt) => intensidade = 1f - Mathf.Exp(-19f * Mathf.Min(.1f, dt));

        private void Tronco(Vector3 corpo, Vector3 olhar)
        {
            Girar(torso, Quaternion.Euler(corpo));
            Girar(cabeca, Quaternion.Euler(olhar));
        }

        private void Pernas(float coxaE, float coxaD, float joelhoE, float joelhoD)
        {
            Perna(esquerdo, coxaE, joelhoE, -6f);
            Perna(direito, coxaD, joelhoD, 6f);
        }

        private void Perna(Lado lado, float coxa, float joelho, float abertura)
        {
            Girar(lado.Coxa, Quaternion.Euler(-coxa, 0f, abertura));
            Girar(lado.Canela, Quaternion.Euler(joelho, 0f, 0f));
            Girar(lado.Pe, Quaternion.Euler(coxa - joelho, 0f, -abertura));
        }

        private void Braco(Lado lado, Vector3 alvoLocal, float sinal)
        {
            // Resolve o cotovelo com dois segmentos e um plano que mantém o braço voltado para fora.
            Vector3 ombro = lado.Braco.position;
            Vector3 alvo = torso.TransformPoint(alvoLocal);
            Vector3 direcao = (alvo - ombro).normalized;
            float escala = lado.Braco.lossyScale.y;
            float a = lado.Antebraco.localPosition.magnitude * escala;
            float b = lado.Mao.localPosition.magnitude * escala;
            float d = Mathf.Clamp(Vector3.Distance(alvo, ombro), Mathf.Abs(a - b) + .001f, a + b - .001f);
            Vector3 polo = Vector3.ProjectOnPlane(torso.TransformDirection(new Vector3(sinal, -.65f, .10f)), direcao).normalized;
            float proj = (a * a - b * b + d * d) / (2f * d);
            Vector3 cotovelo = ombro + direcao * proj + polo * Mathf.Sqrt(Mathf.Max(0f, a * a - proj * proj));
            Girar(lado.Braco, Apontar(lado.Braco.parent, cotovelo - ombro));
            Girar(lado.Antebraco, Apontar(lado.Antebraco.parent, ombro + direcao * d - cotovelo));
        }

        private static Quaternion Apontar(Transform pai, Vector3 direcao)
            => Quaternion.FromToRotation(Vector3.down, pai.InverseTransformDirection(direcao));

        private void Girar(Transform junta, Quaternion rotacao)
            => junta.localRotation = Quaternion.Slerp(junta.localRotation, rotacao, intensidade);

        private void ApoiarNoPiso()
        {
            float menor = Mathf.Min(esquerdo.Pe.position.y, direito.Pe.position.y);
            float solado = .118f * quadril.lossyScale.y;
            float novaAltura = quadril.localPosition.y + (Raiz.position.y + solado - menor) / quadril.lossyScale.y;
            Vector3 ponto = quadril.localPosition;
            ponto.y = Mathf.Lerp(ponto.y, Mathf.Clamp(novaAltura, alturaQuadril - .25f, alturaQuadril + .06f), intensidade);
            quadril.localPosition = ponto;
        }
    }
}
