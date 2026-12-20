using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Playables;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private Mesh capaDoTelefone, telaDoTelefone;
        internal Transform TelefoneDeRua(Transform pai)
        {
            if (capaDoTelefone == null)
            {
                capaDoTelefone = CostaMesh.Loft("Celular · perfil",
                    new(-.007f,.035f,-.072f,.072f), new(-.004f,.038f,-.075f,.075f),
                    new(.004f,.038f,-.075f,.075f), new(.007f,.035f,-.072f,.072f));
                telaDoTelefone = CostaMesh.Loft("Celular · tela",
                    new(-.008f,.032f,-.066f,.063f), new(-.006f,.033f,-.067f,.064f));
                models.Add(capaDoTelefone);
                models.Add(telaDoTelefone);
            }
            var aparelho = FinishedModel(pai, capaDoTelefone, new(.052f,.065f,.085f), Finish.Rubber, true);
            var tela = FinishedModel(aparelho, telaDoTelefone, new(.12f,.51f,.57f), Finish.Glass, true);
            aparelho.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            tela.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return aparelho;
        }

        internal Transform VaraDoCais(Transform pai)
        {
            // Eixo local +Z aponta da mão para a ponta. Peças visuais
            // reutilizadas pela vaga, sem colisão nem interação própria.
            var vara = new GameObject("Pesca · caniço").transform;
            vara.SetParent(pai, false);
            Haste("Empunhadura", -.105f, .36f, .045f, new(.38f,.224f,.11f));
            const float fibra = CostaVidaDaOrla.ComprimentoDaVara - .19f;
            Haste("Fibra", .05f + fibra * .5f, fibra, .026f, new(.055f,.14f,.18f));
            Haste("Ponteira", CostaVidaDaOrla.ComprimentoDaVara - .07f, .14f, .031f, new(.97f,.46f,.15f));
            return vara;

            void Haste(string nome, float z, float l, float d, Color cor)
            {
                var item = Part(vara, PrimitiveType.Cube, nome, new(0f,0f,z), new(d,d,l), cor);
                item.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        internal Transform PastaDeRua(Transform pai)
        {
            // Reuso da maleta do cenário, sem a entidade interativa da investigação.
            var pasta = new GameObject("Pasta de trabalho").transform;
            pasta.SetParent(pai, false);
            Transform caixa = Part(pasta, PrimitiveType.Cube, "Maleta de evidências",
                new(0f,-.142f,0f), new(.397f,.30f,.13f), new(.20f,.115f,.075f), finish: Finish.Couro).transform;
            caixa.name = "Pasta de couro";
            caixa.localRotation = Quaternion.Euler(0f, 90f, 0f);
            caixa.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return pasta;
        }
    }

    internal sealed partial class HarborCharacter
    {
        private Transform telefoneDaRua, pastaDaRua, varaDoCais;
        private bool detalheProximo;
        private enum Interacao { Rotina, Conversa, Alerta }

        internal void LimparMorador()
        {
            GuardarObjetos();
            ClearExpression();
            ClearFootContacts();
            detalheProximo = false;
            if (palmasFechadas != 0) AbrirPalmas();
        }

        // Ao trocar o dono da vaga, o Animator ainda pode estar inativo ou
        // fora do frustum. Não esperar o primeiro Evaluate para retirar a pose
        // anterior. Não tocar em Root, no NavMeshAgent ou no estado da sessão.
        internal void ReporRigDoOcupante()
        {
            if (Root == null || !mixer.IsValid()) return;
            Rig.Repor();
            palmasFechadas = 0;
            escalaNoCarro = false;
            ClearExpression();
            ClearFootContacts();
            ritmoDaPose = default;
            hasHeading = marchando = misturandoPassadasLivres = false;
            pesoDaPassadaNova = caladoBob = cicloDeApoio = turnLean = 0f;
            acao = default;
            pitchLean = lateralLean = crouchDrop = 0f;
            accessoryPitch = accessoryRoll = accessPitchVelocity = accessRollVelocity = 0f;
            for (int i = 0; i < attachments.Count; i++)
            {
                var item = attachments[i];
                if (item.Anchor != null) item.Anchor.localRotation = item.Neutral;
            }
            directionalBlend = gaitStride = 0f;
            activeMotion = Motion.Idle;
            blend = gaitSpeed = 1f;
            for (int i = 0; i < phases.Length; i++)
            {
                phases[i] = 0f;
                blendFrom[i] = i == (int)Motion.Idle ? 1f : 0f;
                mixer.SetInputWeight(i, blendFrom[i]);
            }
        }

        internal void GuardarObjetos()
        {
            if (varaDoCais != null && varaDoCais.gameObject.activeSelf) varaDoCais.gameObject.SetActive(false);
            if (telefoneDaRua != null && telefoneDaRua.gameObject.activeSelf) telefoneDaRua.gameObject.SetActive(false);
            if (pastaDaRua != null && pastaDaRua.gameObject.activeSelf) pastaDaRua.gameObject.SetActive(false);
        }

        internal void Morador(HarborBlockout art, int id, CostaCitizenActivity tarefa,
            float velocidade, float distancia2, float relogio, bool leve,
            Vector3? ponto = null, bool conversando = false, bool pescando = false)
        {
            // A troca de estado não pode aguardar a amostra distante do rig.
            pescando &= tarefa == CostaCitizenActivity.Leisure && velocidade <= .08f &&
                !ponto.HasValue && distancia2 <= (leve ? 256f : 729f);
            if (!pescando && varaDoCais != null && varaDoCais.gameObject.activeSelf)
                varaDoCais.gameObject.SetActive(false);
            if (!AmostrarMorador(velocidade, distancia2, tarefa == CostaCitizenActivity.Surrendered)) return;
            if (tarefa is CostaCitizenActivity.Dead or CostaCitizenActivity.Injured or CostaCitizenActivity.Surrendered)
            {
                GuardarObjetos();
                return;
            }

            float limite = (leve ? 16f : 27f) + (detalheProximo ? 3f : 0f);
            if (distancia2 > limite * limite)
            {
                if (detalheProximo)
                {
                    GuardarObjetos();
                    ClearExpression();
                }
                detalheProximo = false;
                return;
            }
            detalheProximo = true;

            var contexto = ponto.HasValue ? conversando ? Interacao.Conversa : Interacao.Alerta : Interacao.Rotina;
            float t = relogio * (.94f + id % 7 * .037f) + (id * 1.71f);
            float fase = Mathf.Repeat(t, 6.8f);
            int perfil = HarborBlockout.SilhuetaPorPerfil(id);
            bool doca = id > 16 && (id - 1) % 16 < 8;
            bool noturno = CostaDailyRoutines.Profiles[id - 1].NightShift;
            bool andando = velocidade > .08f;
            bool chamada = tarefa == CostaCitizenActivity.CallingPolice;
            var gestoDaRua = contexto == Interacao.Rotina && !chamada && !pescando && fase <= 2.25f
                ? CostaPessoasDaRua.Possivel(id, tarefa, velocidade) : CostaPessoasDaRua.Gesto.Nenhum;
            if (gestoDaRua != CostaPessoasDaRua.Gesto.Nenhum)
            {
                var lugar = Root.position;
                gestoDaRua = CostaPessoasDaRua.Contexto(gestoDaRua, lugar.x, lugar.y, lugar.z);
            }
            bool leitura = !andando && (tarefa is CostaCitizenActivity.Leisure or CostaCitizenActivity.Home) &&
                (perfil % 3 == 1 || id % 5 == 4);
            bool telefone = gestoDaRua == CostaPessoasDaRua.Gesto.Nenhum && !pescando && contexto == Interacao.Rotina && (chamada || leitura);
            bool emEspera = tarefa is CostaCitizenActivity.WaitingTraffic or CostaCitizenActivity.Yielding or CostaCitizenActivity.WaitingPath;
            bool bolsa = gestoDaRua == CostaPessoasDaRua.Gesto.Nenhum && contexto == Interacao.Rotina && !telefone && !doca && id % 3 != 0 &&
                ((tarefa is CostaCitizenActivity.GoingToWork or CostaCitizenActivity.ReturningHome) ||
                (emEspera && pastaDaRua != null && pastaDaRua.gameObject.activeSelf));
            if (telefone && telefoneDaRua == null) telefoneDaRua = art.TelefoneDeRua(Root);
            if (bolsa && pastaDaRua == null) pastaDaRua = art.PastaDeRua(Root);
            if (telefoneDaRua != null && telefoneDaRua.gameObject.activeSelf != telefone)
                telefoneDaRua.gameObject.SetActive(telefone);
            if (pastaDaRua != null && pastaDaRua.gameObject.activeSelf != bolsa)
                pastaDaRua.gameObject.SetActive(bolsa);

            // Invariantes do perfil, não do objeto reutilizado: os turnos noturnos
            // têm ombros baixos, os estivadores base mais aberta, os atendentes
            // uma postura alinhada. Nenhuma parte deste gesto controla a navegação.
            float balanco = Mathf.Sin(t * 1.34f);
            float inclinar = noturno ? 5f : doca ? 3.2f : perfil < 4 ? -2.2f : .5f;
            float folga = doca ? 7f : noturno ? 3f : 1.5f;
            // Só os filhos da raiz giram durante a pose. Reaproveite os eixos
            // deste gesto, sem guardar a orientação para a próxima amostra.
            Quaternion rumo = Root.rotation;
            Vector3 direita = rumo * Vector3.right, frente = rumo * Vector3.forward;
            Chest.rotation = Quaternion.AngleAxis(inclinar, direita) *
                Quaternion.AngleAxis((andando ? .9f : 2.8f) * balanco, frente) * Chest.rotation;
            rightShoulder.rotation = Quaternion.AngleAxis(folga, frente) * rightShoulder.rotation;
            leftShoulder.rotation = Quaternion.AngleAxis(-folga, frente) * leftShoulder.rotation;

            if (contexto != Interacao.Rotina)
            {
                OlharPara(ponto.Value, 1f);
                if (conversando)
                {
                    float vez = Mathf.Repeat(relogio + (id % 2) * 1.55f, 3.1f);
                    float resposta = Mathf.Sin(Mathf.Min(1f, vez / 1.28f) * Mathf.PI);
                    Head.rotation = Quaternion.AngleAxis(resposta * 5f, direita) * Head.rotation;
                    if (vez < 1.28f)
                        PlayGesture(Gesture.Reach, vez / 1.28f, ponto.Value, .19f + .06f * (perfil % 3));
                }
                else Chest.rotation = Quaternion.AngleAxis(-5f, direita) * Chest.rotation;
                return;
            }

            if (pescando)
            {
                if (varaDoCais == null) varaDoCais = art.VaraDoCais(Root);
                if (!varaDoCais.gameObject.activeSelf) varaDoCais.gameObject.SetActive(true);
                // Recolher com um toque curto de pulso, não recortar o parapeito de 1,36 m.
                float toque = Mathf.Max(0f, 1f - Mathf.Abs(fase - 4.6f) * 2f);
                Vector3 pega = Root.TransformPoint(new(.18f,1.35f + toque * .06f,.36f));
                Vector3 palma = Agarrar(true, pega, Root.forward, -Root.right, .73f);
                varaDoCais.SetPositionAndRotation(palma, Root.rotation *
                    Quaternion.Euler(-28f - toque * 9f + balanco * 2.8f, 0, 0));
                OlharPara(palma + Root.forward * 2.3f - Root.up * (.32f - toque * .48f), .93f);
                return;
            }

            if (telefone)
            {
                Vector3 alvo = chamada ? Head.position + direita * .124f + frente * .033f :
                    Root.TransformPoint(new Vector3(.14f, 1.282f + balanco * .024f, .374f));
                Vector3 cima = rumo * Vector3.up;
                Vector3 dedos = chamada ? cima : cima * .76f + frente * .64f;
                Vector3 palma = Agarrar(true, alvo, dedos, chamada ? frente : -direita, .42f);
                Quaternion giro = rumo * (chamada ? Quaternion.Euler(-7f, 90f, 12f) :
                    Quaternion.Euler(40f, 13f, -6f + balanco * 3f));
                telefoneDaRua.SetPositionAndRotation(palma - giro * Vector3.forward * .013f, giro);
                if (!chamada && !leve)
                {
                    float toque = Mathf.Repeat(t, 1.85f);
                    if (toque < .78f)
                    {
                        Vector3 dedo = palma + giro * new Vector3(-.019f,.008f,-.042f);
                        float toquePeso = Mathf.Sin(toque * Mathf.PI / .78f);
                        Vector3 origem = leftHand.position;
                        AlignArm(leftShoulder, leftElbow, leftHand,
                            Vector3.Lerp(origem, dedo - direita * .11f, toquePeso), -direita);
                    }
                }
                OlharPara(chamada ? Head.position + frente + cima * (-.16f + balanco * .09f) : palma, 1f);
                return;
            }

            if (gestoDaRua != CostaPessoasDaRua.Gesto.Nenhum &&
                DarGestoDaRua(gestoDaRua, fase, leve, direita, frente)) return;

            if (bolsa)
            {
                float pendulo = Mathf.Sin(cicloDeApoio * 2f * Mathf.PI);
                Chest.rotation = Quaternion.AngleAxis(-2.4f, frente) * Chest.rotation;
                Vector3 pega = Root.TransformPoint(new Vector3(-.333f, .844f + .014f * Mathf.Abs(pendulo), .052f + pendulo * .091f));
                Vector3 contato = Agarrar(false, pega, -(rumo * Vector3.up), frente, .93f);
                pastaDaRua.SetPositionAndRotation(contato, rumo * Quaternion.Euler(pendulo * 7f, 0f, -3f));
            }

            if (tarefa is CostaCitizenActivity.WaitingTraffic or CostaCitizenActivity.Yielding)
            {
                // Olha os dois sentidos da rua e recua o ombro.
                float sentido = Mathf.Sin(t * 2.14f);
                OlharPara(Head.position + frente * .72f + direita * sentido, .96f);
                Chest.rotation = Quaternion.AngleAxis(-3f, direita) * Chest.rotation;
            }
            else if (tarefa is CostaCitizenActivity.SeekingShelter or CostaCitizenActivity.Sheltered)
            {
                Vector3 cima = rumo * Vector3.up;
                Chest.rotation = Quaternion.AngleAxis(8f, direita) * Chest.rotation;
                AlignArm(rightShoulder, rightElbow, rightHand, Head.position + cima * .105f +
                    direita * .102f + frente * .172f, direita);
                OlharPara(Head.position + frente + cima * .21f, .76f);
            }
            else if (andando)
            {
                OlharPara(Head.position + frente + direita * (balanco * .46f), tarefa == CostaCitizenActivity.Fleeing ? .12f : .53f);
            }
            else if (tarefa == CostaCitizenActivity.Working)
            {
                Vector3 alvo = Root.TransformPoint(new Vector3(doca ? .22f : -.08f, doca ? .92f : 1.15f, .57f));
                OlharPara(alvo, .51f);
                if (fase < 2f)
                    PlayGesture(doca ? Gesture.PickUp : Gesture.Reach, fase * .5f, alvo, doca ? .68f : .4f);
            }
            else
            {
                float peso = fase < 2.1f ? Mathf.Sin(fase * Mathf.PI / 2.1f) : 0f;
                int gesto = (perfil + Mathf.FloorToInt(t / 6.8f)) % 4;
                // Arrumar o cabelo, descansar a mão na cintura, tirar o sol dos
                // olhos ou conferir a hora. Entradas e saídas com curva contínua.
                Vector3 local = gesto switch
                {
                    0 => new(.14f, 1.73f, .05f),
                    1 => new(.208f, 1.01f, .055f),
                    2 => new(.084f, 1.684f, .182f),
                    _ => new(.035f, 1.24f, .31f)
                };
                Vector3 pontoMao = peso > .001f || gesto == 3 ? Root.TransformPoint(local) : default;
                if (peso > .001f) AlignArm(rightShoulder, rightElbow, rightHand,
                    Vector3.Lerp(rightHand.position, pontoMao, peso), direita);
                OlharPara(gesto == 3 ? pontoMao : Head.position + frente + direita * balanco,
                    gesto == 3 ? peso : .57f);
            }
        }

        private bool DarGestoDaRua(CostaPessoasDaRua.Gesto gesto, float fase,
            bool leve, Vector3 direita, Vector3 frente)
        {
            // O gesto entra e sai com peso zero, sem interromper a passada.
            // No leve é só um olhar depois da pose já orçada; sem IK extra.
            if (fase > 2.25f) return false;
            float t = fase / 2.25f;
            float peso = Mathf.Sin(t * Mathf.PI);
            Vector3 alvo = gesto switch
            {
                CostaPessoasDaRua.Gesto.LembrancaDaOrla => Head.position + frente * .80f + direita * .72f + Vector3.up * .20f,
                CostaPessoasDaRua.Gesto.ConferirBancada => Head.position + frente * .58f - Vector3.up * .52f,
                _ => Head.position + direita * .85f - frente * .16f
            };
            OlharPara(alvo, peso * .81f);
            if (!leve)
            {
                Vector3 mao = gesto switch
                {
                    CostaPessoasDaRua.Gesto.LembrancaDaOrla => new(.14f, 1.62f, .24f),
                    CostaPessoasDaRua.Gesto.ConferirBancada => new(.30f, 1.02f, .33f),
                    _ => new(.44f, 1.43f, .09f)
                };
                Vector3 ponto = Root.TransformPoint(mao);
                if (gesto == CostaPessoasDaRua.Gesto.DespedidaDaQuadra)
                    ponto += Vector3.up * (.04f * Mathf.Sin(t * 16f));
                AlignArm(rightShoulder, rightElbow, rightHand,
                    Vector3.Lerp(rightHand.position, ponto, peso * .65f), direita);
            }
            return true;
        }
    }
}
