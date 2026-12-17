#if UNITY_EDITOR
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace CostaLivre
{
    internal sealed partial class CostaInteriors
    {
        internal static void TestarReservaDeSala(HarborBlockout arte, Transform pai, Action<bool, string> exigir)
        {
            var teste = new CostaInteriors(arte, pai);
            try
            {
                var predio = teste.buildings[0];
                var sala = predio.Rooms[0];
                teste.LimitarReserva(true, false);
                teste.loading = sala;
                teste.stream = teste.Dress(predio, 0, true);
                exigir(teste.stream.MoveNext(), "Primeiro lote fracionado da sala");
                var luz = sala.Lights[0];
                var anterior = sala.Mobilia[sala.Mobilia.Count - 1];
                anterior.Desenho.enabled = false;
                anterior.Desenho.transform.localRotation = Quaternion.Euler(0,30,0);
                teste.EncerrarConstrucao(true);
                exigir(teste.lampadas.Quantidade == 1 && teste.mobilia.Quantidade == 2 &&
                    sala.Visuals == null && sala.Lights[0] == null && !luz.gameObject.activeSelf &&
                    anterior.Filtro.sharedMesh == null && anterior.Desenho.sharedMaterial == null,
                    "Cancelar um lote parcial solta material e malha sem perder a luminária");
                teste.loading = sala;
                teste.stream = teste.Dress(predio, 0, true);
                exigir(teste.stream.MoveNext() && sala.Lights[0] == luz && !luz.enabled &&
                    luz.transform.parent == sala.Visuals && luz.gameObject.activeSelf &&
                    teste.lampadas.Quantidade == 0 && teste.mobilia.Quantidade == 0,
                    "A luminária retorna desligada no novo andar");
                exigir(sala.Mobilia[0].Desenho == anterior.Desenho && anterior.Desenho.enabled &&
                    anterior.Desenho.name == "Light switch" && anterior.Filtro.sharedMesh != null &&
                    anterior.Desenho.sharedMaterial != null && anterior.Desenho.transform.parent == sala.Visuals &&
                    anterior.Desenho.transform.localRotation == Quaternion.identity,
                    "Peça reaproveitada recebe nome, malha, material, transform e visibilidade");
                teste.EncerrarConstrucao(true);
                teste.LimitarReserva(true, true);
                exigir(teste.lampadas.Quantidade == 0 && teste.mobilia.Quantidade == 0, "Pouca memória encerra as reservas");
            }
            finally
            {
                teste.Release();
                UnityEngine.Object.Destroy(teste.root.gameObject);
            }
        }
    }

    public sealed partial class HarborRun
    {
        public void ValidatePolish(Action<int> finish) => StartCoroutine(RunPolishChecks(finish));

        private IEnumerator RunPolishChecks(Action<int> finish)
        {
            IEnumerator checks = PolishChecks();
            while (true)
            {
                bool more;
                try
                {
                    more = checks.MoveNext();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    finish(1);
                    yield break;
                }
                if (!more)
                    break;
                yield return checks.Current;
            }
            finish(0);
        }

        private void TestarRigReborn()
        {
            var corpo = harbor.Person("Prova do rig", transform, new Vector3(255, 2, 900), Color.white);
            try
            {
                var rig = corpo.Rig;
                var animador = corpo.Root.GetComponentInChildren<Animator>(true);
                Require(animador != null && !animador.applyRootMotion, "a simulação controla a raiz");
                foreach (var arquivo in new[] { CostaProtagonista.Recurso, CostaProtagonista.RecursoDio })
                {
                    var modelo = Resources.Load<GameObject>(arquivo);
                    var pele = modelo.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    var origem = pele.bones;
                    Require(rig.Retarget(modelo.transform, pele.rootBone, origem, out var topo, out var alvos)
                        && topo.IsChildOf(corpo.Root) && alvos.Length == pele.sharedMesh.bindposeCount,
                        $"pele vinculada ao próprio rig: {arquivo}");
                    for (int i = 0; i < origem.Length; i++)
                        Require(alvos[i].name == origem[i].name && alvos[i].IsChildOf(corpo.Root),
                            $"osso {i} da pele: {arquivo}");
                }
                var inicio = corpo.Root.position;
                var peito = corpo.Chest.rotation;
                var inicioPe = corpo.LeftFoot.position;
                var giro = Quaternion.Euler(23f, 0f, -9f);
                rig.Inclinar(giro);
                Require(Quaternion.Angle(corpo.Chest.rotation, giro * peito) < .1f &&
                    Vector3.Distance(inicioPe, corpo.LeftFoot.position) < .0005f, "inclinação sem arrastar o pé");
                var acessorio = new GameObject("Prova de encaixe").transform;
                Vector3 ponto = new(0f, 1.70f, -.018f);
                rig.Fixar(acessorio, corpo.Head, ponto);
                var reacao = CostaNpcReactions.Attach(corpo.Root.gameObject, corpo, ensureCollider: false);
                Require(Quaternion.Angle(corpo.Chest.rotation, giro * peito) < .1f,
                    "a criação de um NPC conserva a pose já dirigida");
                corpo.Root.gameObject.SetActive(false);
                reacao.ResetForSpawn(55f);
                Require(Quaternion.Angle(corpo.Chest.rotation, peito) < .1f, "nova vida limpa o rig inativo");
                Require(Vector3.Distance(acessorio.position, corpo.Root.TransformPoint(ponto)) < .001f &&
                    corpo.Root.position == inicio, "encaixe tardio em repouso e raiz preservada");
                TestarRostoReborn(corpo, reacao);
            }
            finally
            {
                corpo.Release();
                UnityEngine.Object.Destroy(corpo.Root.gameObject);
            }
        }

        private void TestarContatoDosPes()
        {
            var corpo = harbor.Person("Teste de apoio", transform, new Vector3(0, 320, 0), Color.white);
            var baseMovel = new GameObject("Piso do teste de IK");
            try
            {
                var piso = baseMovel.AddComponent<BoxCollider>();
                piso.size = new Vector3(3f, .1f, 3f);
                Transform t = piso.transform;
                Vector3 raiz = corpo.Root.position;
                corpo.Animate(HarborCharacter.Motion.Idle, progress: .25f, snap: true);
                Vector3 origem = corpo.LeftFoot.position;
                t.position = origem + new Vector3(.22f, -.09f, 0f);
                Physics.SyncTransforms();
                corpo.PlantFeet();
                Vector3 contato = corpo.LeftFoot.position;
                Require(Mathf.Abs(contato.y - origem.y - .037f) < .006f, "sola no piso elevado");
                Vector3 local = t.InverseTransformPoint(contato);
                t.position += Vector3.right * .035f;
                t.rotation = Quaternion.Euler(0f, 12f, 0f);
                Physics.SyncTransforms();
                corpo.PlantFeet();
                Require(corpo.LeftFoot.position == contato, "segunda vista não acumula IK");
                corpo.Animate(HarborCharacter.Motion.Idle, progress: .25f);
                corpo.PlantFeet();
                Require(Vector3.Distance(corpo.LeftFoot.position, t.TransformPoint(local)) < .006f,
                    "pé acompanha o referencial da plataforma");
                corpo.Animate(HarborCharacter.Motion.Idle, progress: .25f, snap: true);
                corpo.PlantFeet();
                Require(Vector3.Distance(corpo.LeftFoot.position, contato) < .006f, "teleporte libera a âncora");
                t.position = origem - Vector3.up * .09f;
                t.rotation = Quaternion.Euler(0f, 0f, 56f);
                Physics.SyncTransforms();
                corpo.Animate(HarborCharacter.Motion.Idle, progress: .25f);
                corpo.PlantFeet();
                Require(Vector3.Distance(corpo.LeftFoot.position, origem) < .003f && corpo.Root.position == raiz,
                    "parede inclinada não prende o pé nem move o jogador");
            }
            finally
            {
                corpo.Release();
                UnityEngine.Object.Destroy(corpo.Root.gameObject);
                UnityEngine.Object.Destroy(baseMovel);
            }
        }

        private void TestarGestosDoElenco()
        {
            Vector3 raiz = new(106f, 3f, 259f);
            var corpo = harbor.Person("Prova de gestos", transform, raiz, Color.white);
            try
            {
                Quaternion rumo = Quaternion.Euler(0f, 43f, 0f);
                corpo.Root.rotation = rumo;
                foreach (int indice in new[] { -1, 0, 2, HarborArsenal.Knife })
                {
                    if (indice == 0 || indice == 2)
                    {
                        corpo.Animate(HarborCharacter.Motion.Idle, progress: .33f, snap: true);
                        corpo.PoseDeAcao(indice, false, 0f, false, -1f);
                        Vector3 apoio = corpo.LeftHand.position, centro = corpo.WeaponHand;
                        Vector3 alvo = corpo.Root.TransformPoint(new Vector3(.11f, 1.18f, .31f));
                        corpo.ReloadGrip(0f);
                        corpo.ReloadSupport(alvo, 0f);
                        Require(Vector3.Distance(corpo.LeftHand.position, apoio) < .0001f &&
                            Vector3.Distance(corpo.WeaponHand, centro) < .0001f, "transição neutra sem deslocar pulsos");
                        corpo.ReloadGrip(1f);
                        corpo.ReloadSupport(alvo, 1f);
                        Require(CostaCitizenNavigation.Finite(corpo.LeftHand.position) &&
                            Vector3.Distance(corpo.LeftHand.position, alvo) < .16f, "contato de suporte");
                    }
                    foreach (var gesto in new[] { HarborCharacter.Gesture.PickUp,
                        HarborCharacter.Gesture.OpenDoor, HarborCharacter.Gesture.Reach })
                    {
                        float deslocamento = 0f;
                        for (int i = 0; i <= 30; i++)
                        {
                            float fase = i / 30f;
                            corpo.Animate(HarborCharacter.Motion.Idle, progress: .33f, snap: i == 0, tempoAmostrado: 1f / 60f);
                            corpo.PoseDeAcao(indice, false, 12f, false, -1f);
                            Vector3 antes = indice < 0 ? corpo.WeaponHand : corpo.LeftHand.position;
                            Vector3 alvo = corpo.Root.TransformPoint(new Vector3(indice < 0 ? .27f : -.27f, 1.15f, .47f));
                            corpo.PlayGesture(gesto, fase, alvo);
                            Vector3 mao = indice < 0 ? corpo.WeaponHand : corpo.LeftHand.position;
                            float delta = Vector3.Distance(antes, mao);
                            deslocamento = Mathf.Max(deslocamento, delta);
                            Require(CostaCitizenNavigation.Finite(mao) && ((i != 0 && i != 30) || delta < .0001f),
                                "mão finita e transição termina no clipe");
                            corpo.PlayGesture(gesto, fase, alvo);
                            Require(Vector3.Distance(mao, indice < 0 ? corpo.WeaponHand : corpo.LeftHand.position) < .0001f,
                                "um único contato por base de animação");
                            Require(Vector3.Distance(corpo.Root.position, raiz) < .0001f &&
                                Quaternion.Angle(corpo.Root.rotation, rumo) < .1f, "gesto não desloca a raiz");
                        }
                        Require(deslocamento > .04f, "mão livre alcança objeto com e sem equipamento");
                    }
                }
            }
            finally
            {
                corpo.Release();
                UnityEngine.Object.Destroy(corpo.Root.gameObject);
            }
        }

        private static void TestarStreamingExterior()
        {
            var exterior = new CostaExteriorStreaming();
            var raiz = new GameObject("Validação exterior");
            var a = new GameObject("Vista A").AddComponent<Camera>();
            var b = new GameObject("Vista B").AddComponent<Camera>();
            var malha = new Mesh {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
            };
            malha.RecalculateBounds();
            try
            {
                var fontes = new[] { new CombineInstance { mesh = malha, transform = Matrix4x4.identity } };
                a.farClipPlane = b.farClipPlane = 80f;
                var longe = new Vector3(0f, 0f, 400f);
                b.transform.position = longe;
                exterior.Registrar(raiz.transform, Vector3.zero, null, false,
                    ReflectionProbeUsage.Off, LightProbeUsage.Off, fontes, 0f);
                exterior.Registrar(raiz.transform, longe, null, false,
                    ReflectionProbeUsage.Off, LightProbeUsage.Off, fontes, 0f);
                Require(Contar() == 0, "streaming não monta a região distante na inicialização");
                exterior.Atualizar(a, null, 1f);
                Require(Contar() == 1, "região vista pela câmera principal é montada");
                exterior.Atualizar(a, b, 1.2f);
                Require(Contar() == 2, "segunda câmera carrega sua região sem remover a primeira");
                a.transform.position = longe;
                exterior.Atualizar(a, b, 1.4f);
                Require(Contar() == 2, "passagem rápida mantém reserva temporária");
                exterior.Atualizar(a, b, 4.1f);
                Require(Contar() == 1, "streaming libera a região fora do alcance após retenção");
                Require(exterior.VisuaisEmReserva == 1 && exterior.MalhasRetidas == 1,
                    "despejo guarda um visual vazio e a última malha em reserva limitada");
                a.transform.position = Vector3.zero;
                exterior.Atualizar(a, b, 4.4f);
                Require(Contar() == 2 && exterior.VisuaisCriados == 2 && exterior.VisuaisReutilizados == 1,
                    "retorno à região usa o mesmo renderer");
                Require(exterior.MalhasReutilizadas == 1 && exterior.MalhasRetidas == 0,
                    "retorno reutiliza a malha da própria região sem combinar de novo");
                a.transform.position = longe;
                exterior.Atualizar(a, b, 4.6f);
                exterior.Atualizar(a, b, 7.2f, 3, true);
                Require(Contar() == 1 && exterior.VisuaisEmReserva == 0 && exterior.MalhasRetidas == 0,
                    "pressão de memória esvazia reserva sem apagar visual perto das câmeras");
                // Retorne, despeje sem pressão e suspenda a câmera antes do próximo aviso.
                a.transform.position = Vector3.zero;
                exterior.Atualizar(a, b, 7.4f);
                Require(Contar() == 2, "a região volta quando a pressão de memória acaba");
                a.transform.position = longe;
                exterior.Atualizar(a, b, 7.6f);
                exterior.Atualizar(a, b, 10.2f);
                Require(Contar() == 1 && exterior.VisuaisEmReserva == 1 && exterior.MalhasRetidas == 1,
                    "o despejo normal preenche as duas reservas");
                exterior.Atualizar(null, null, 10.3f, 3, true);
                Require(Contar() == 1 && exterior.VisuaisEmReserva == 0 && exterior.MalhasRetidas == 0,
                    "sem câmera, o aviso de pouca RAM também libera visuais e malhas ociosos");
                exterior.Liberar();
                Require(Contar() == 0, "reset de cena desativa e libera as malhas");
                var temporaria = new GameObject("Raiz temporária de validação");
                temporaria.transform.SetParent(raiz.transform, false);
                exterior.Registrar(temporaria.transform, longe, null, false,
                    ReflectionProbeUsage.Off, LightProbeUsage.Off, fontes, 0f);
                exterior.Atualizar(a, null, 11f);
                Require(exterior.BytesResidentesEstimados > 0, "a malha de validação está residente");
                UnityEngine.Object.DestroyImmediate(temporaria);
                exterior.Atualizar(a, null, 11.4f);
                Require(exterior.BytesResidentesEstimados == 0, "a região removida não conserva malha órfã");

                // P1 está em Z=400; só P2 alcança estes lotes. Pressão 2
                // monta um por quadro e deixa uma fila entre as revisões.
                exterior.Liberar();
                b.transform.position = Vector3.zero;
                for (int i = 0; i < 3; i++)
                    exterior.Registrar(raiz.transform, new Vector3(0f, 0f, 80f + 10f * i), null, false,
                        ReflectionProbeUsage.Off, LightProbeUsage.Off, fontes, 0f);
                exterior.Atualizar(a, b, 12f, 2);
                Require(Contar() == 1, "apenas o primeiro lote de P2 entra na revisão");
                exterior.Atualizar(a, b, 12.02f, 2);
                Require(Contar() == 2, "fila sem saídas continua montando antes da próxima revisão");
                b.farClipPlane = 32f;
                exterior.Atualizar(a, b, 12.04f, 2);
                Require(Contar() == 2, "novo alcance de P2 rejeita o último lote da fila antiga");
                b.farClipPlane = 80f;
                exterior.Atualizar(a, b, 12.08f, 2);
                Require(Contar() == 2, "fila vazia aguarda a revisão");
                exterior.Atualizar(a, b, 12.2f, 2);
                Require(Contar() == 3, "novo plano considera o alcance restaurado de P2");
            }
            finally
            {
                exterior.Liberar();
                UnityEngine.Object.Destroy(malha);
                UnityEngine.Object.Destroy(raiz);
                UnityEngine.Object.Destroy(a.gameObject);
                UnityEngine.Object.Destroy(b.gameObject);
            }

            int Contar()
            {
                int count = 0;
                foreach (Transform filho in raiz.transform)
                    if (filho.gameObject.activeSelf && filho.GetComponent<MeshFilter>().sharedMesh != null)
                        count++;
                return count;
            }
        }

        private static System.Collections.Generic.IEnumerable<object> TestarSetoresConcorrentes()
        {
            var exterior = new CostaExteriorStreaming();
            var raiz = new GameObject("Validação de setores");
            var vista = new GameObject("Câmera de viagem").AddComponent<Camera>();
            var malha = new Mesh {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 }
            };
            malha.RecalculateBounds();
            try
            {
                vista.farClipPlane = 80f;
                var fontes = new[] { new CombineInstance { mesh = malha, transform = Matrix4x4.identity } };
                for (int i = 0; i < CostaRegioesExternas.MinimoAssincrono * 2; i++)
                    exterior.Registrar(raiz.transform, new Vector3(i % 8, 0, i % 2 * 400f), null, false,
                        ReflectionProbeUsage.Off, LightProbeUsage.Off, fontes, 0f);

                exterior.Atualizar(vista, null, 0f);
                // Corte de câmera enquanto o primeiro plano ainda pode estar em voo.
                vista.transform.position = new Vector3(0, 0, 400);
                for (int i = 1; i < 160; ++i)
                {
                    exterior.Atualizar(vista, null, i * .04f);
                    yield return null;
                }
                int carregados = 0;
                foreach (Transform filho in raiz.transform)
                    if (filho.gameObject.activeSelf)
                    {
                        Require(filho.position.z >= 390f, "Teleporte não aplica lote antigo.");
                        carregados++;
                    }
                Require(carregados == CostaRegioesExternas.MinimoAssincrono, "Setor completo sem duplicação.");
                exterior.Atualizar(vista, null, 7f);
                exterior.Liberar();
                yield return null;
                Require(exterior.BytesResidentesEstimados == 0 && raiz.transform.childCount == 0,
                    "Fechamento durante pesquisa não mantém lotes na cena.");
            }
            finally
            {
                exterior.Liberar();
                UnityEngine.Object.Destroy(malha);
                UnityEngine.Object.Destroy(raiz);
                UnityEngine.Object.Destroy(vista.gameObject);
            }
        }

        private void TestarRecuperacaoFisica()
        {
            Vector3 origem = new(91f, 54f, 80f);
            var piso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var ator = harbor.Person("Validação de postura", transform, origem, Color.white);
            try
            {
                piso.transform.position = origem - Vector3.up * .5f;
                piso.transform.localScale = new Vector3(32f, 1f, 32f);
                ator.Animate(HarborCharacter.Motion.Idle, snap: true);
                var npc = CostaNpcReactions.Attach(ator.Root.gameObject, ator, 55f);
                npc.SetExternalTick(true);
                int mortes = 0;
                npc.Died += () => mortes++;
                Physics.SyncTransforms();
                npc.LaunchFromVehicle(new Vector3(3f, 4f, 0), 1f);
                npc.LaunchFromVehicle(Vector3.up * 9f, 40f);
                Require(npc.Health == 54f, "rejeita lançamento duplicado");
                for (int i = 1; i <= 240; i++)
                {
                    npc.TickAuthority(1f / 60f, i / 60d);
                    CostaNpcReactions.ApresentarRespostas();
                    Require(Vector3.Dot(ator.Root.up, Vector3.up) > .999f, "a cápsula não gira com a malha");
                }
                Require(npc.Alive && !npc.IsLaunched && !npc.IsRecovering && mortes == 0 &&
                    Mathf.Abs(ator.Root.position.y - origem.y) < .025f, "pouso e retomada na plataforma");
                Vector3 apoio = ator.Root.position;
                npc.LaunchFromVehicle(new Vector3(2f, 3f, 0f), 1f);
                npc.TickAuthority(.06f, 4.06);
                Require(npc.Kill(Vector3.left) && !npc.Kill(Vector3.left), "uma única morte no ar");
                for (int i = 1; i <= 180; i++)
                {
                    npc.TickAuthority(1f / 60f, 4.06 + i / 60d);
                    CostaNpcReactions.ApresentarRespostas();
                }
                Require(mortes == 1 && !npc.IsLaunched && !npc.Hitbox.enabled &&
                    Mathf.Abs(ator.Root.position.y - apoio.y) < .025f && ator.Head.position.y > origem.y &&
                    ator.Head.position.y < origem.y + .85f, "queda fatal assenta sem novo callback");
                ator.Root.gameObject.SetActive(false);
                npc.ResetForSpawn(55f);
                ator.Root.gameObject.SetActive(true);
                Require(npc.Alive && npc.Hitbox.enabled && ator.Head.position.y > origem.y + 1.15f,
                    "reuso sem pose de morte");
                var faixa = ator.Root.GetComponentInChildren<Renderer>(true);
                var cores = new MaterialPropertyBlock();
                int tom = Shader.PropertyToID("_BaseColor"), luz = Shader.PropertyToID("_EmissionColor");
                cores.SetColor(tom, Color.red);
                cores.SetColor(luz, Color.blue);
                faixa.SetPropertyBlock(cores);
                Require(npc.TakeHit(1, apoio, Vector3.up, Vector3.left), "impacto visual válido");
                npc.TickAuthority(.01f, 8);
                faixa.GetPropertyBlock(cores);
                Require(cores.GetColor(tom) == Color.red && (CostaTvSettings.ReduzirClaroes ||
                    cores.GetColor(luz) == Color.white * CostaFeelConfig.HitFlashIntensidade),
                    "efeito respeita a cor do figurino e acessibilidade");
                npc.SetReplica(true);
                faixa.GetPropertyBlock(cores);
                Require(cores.GetColor(tom) == Color.red && cores.GetColor(luz) == Color.blue,
                    "trocar autoridade desfaz o clarão sem remover a luz anterior");
                npc.ApplyReplica(0, CostaCitizenVital.Dead, 0);
                Require(!npc.Kill(Vector3.left) && mortes == 1 && !npc.Hitbox.enabled,
                    "réplica não aplica física de gameplay nem dispara Died");
            }
            finally
            {
                ator.Root.gameObject.SetActive(false);
                ator.Release();
                UnityEngine.Object.Destroy(ator.Root.gameObject);
                UnityEngine.Object.Destroy(piso);
            }
        }

        private void TestarCabecaDaRodovia()
        {
            // Sondas no trecho real depois de criar a cidade, não em uma cena artificial.
            // Não conte capacidade de manter 30 FPS: isto verifica apenas o piso em PhysX.
            Physics.SyncTransforms();
            var impactos = new RaycastHit[24];
            foreach (float lateral in new[] { -2.25f, 0f, 2.25f })
            {
                for (int amostra = -8; amostra <= 8; amostra++)
                {
                    float z = CostaCity.HighwayStart + amostra * .25f;
                    var origem = new Vector3(CostaCity.HighwayX + lateral, .4f, z);
                    int total = Physics.RaycastNonAlloc(origem, Vector3.down, impactos, .55f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    bool piso = false;
                    for (int i = 0; i < total; i++)
                    {
                        var impacto = impactos[i];
                        if (Mathf.Abs(impacto.point.y) <= .08f && impacto.normal.y >= .85f)
                        {
                            piso = true;
                            break;
                        }
                    }
                    Require(piso, $"Piso contínuo na cabeceira: x={origem.x:F2}, z={z:F2}.");
                }
            }
            Debug.Log("COSTA CHECK cabeceira da rodovia: 51 sondas reais de piso ao redor da junção.");
        }

        private IEnumerator PolishChecks()
        {
            TestarRecuperacaoFisica();
            TestarStreamingExterior();
            CostaInteriors.TestarReservaDeSala(harbor, transform, Require);
            foreach (object espera in TestarSetoresConcorrentes()) yield return espera;
            var poste = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                poste.transform.position = new Vector3(111, 54, 81);
                int camada = poste.layer;
                var corpo = poste.GetComponent<Collider>();
                CostaKnockdownProp.Attach(poste, corpo);
                var queda = poste.GetComponent<CostaKnockdownProp>();
                Require(!queda.enabled && corpo.enabled, "poste em pé preserva colisão sem Update");
                queda.KnockDown(Vector3.right * 9f, poste.transform.position);
                Require(queda.IsKnocked && queda.enabled && poste.layer == 2, "queda ativa só o poste atingido");
                CostaKnockdownProp.RestoreAll();
                Require(!queda.IsKnocked && !queda.enabled && corpo.enabled && poste.layer == camada,
                    "reinício devolve colisão e aposenta a simulação de queda");
            }
            finally { UnityEngine.Object.Destroy(poste); }
            TestarSaidasDaSala();
            yield return null;
            CostaHudValidacao.Executar(Require);
            Require(CostaVehicle.RollingYaw(120f, 0f, 23f) == 0f &&
                CostaVehicle.SettledYaw(6f, .25f, 0f) == 0f,
                "chassi não gira parado nem com movimento bloqueado");
            Require(Mathf.Approximately(CostaVehicle.RollingYaw(120f, .20f, 23f), 4.6f) &&
                Mathf.Approximately(CostaVehicle.RollingYaw(-120f, .20f, 23f), -4.6f) &&
                Mathf.Approximately(CostaVehicle.SettledYaw(4.6f, .20f, .10f), 2.3f) &&
                CostaVehicle.SettledYaw(4.6f, .20f, .30f) == 4.6f,
                "avanço lento e ré mantêm arco progressivo compatível com o deslocamento");
            Require(Mathf.Approximately(CostaVehicle.TravelYawLimit(.1f, Vector3.up, .12f, 155f, 23f), .1f) &&
                CostaVehicle.TravelYawLimit(4.6f, Vector3.forward * .20f, .12f, 155f, 23f) >= 4.6f,
                "anfitrião limita o esterço ao avanço no plano, sem punir a manobra válida");
            Require(isActiveAndEnabled && bootReady && inMenu && !worldReady && session == null,
                "menu inicial ativo antes de criar o mundo e a sessão");
            CostaCampaign campaign = CostaCampaign.Load();
            var startNode = campaign?.Current(null);
            Require(campaign != null && startNode != null && startNode.id == CostaCampaignDefinition.InicioLiberdade, "authored campaign startup");
            string diretorio = Path.Combine(Path.GetTempPath(), $"costa-polish-{Guid.NewGuid():N}");
            Directory.CreateDirectory(diretorio);
            string ledgerFile = Path.Combine(diretorio, "save.json");
            try
            {
                File.WriteAllText(ledgerFile, "{\"version\":1,\"accounts\":[{\"key\":\"test\",\"cash\":4500,\"mods\":[0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0],\"history\":[]}]}");
                // O clique de saída não pode apagar nem multiplicar um crédito já adquirido.
                bool aceitaServico = false;
                var testeServico = new CostaLedger(Path.Combine(diretorio, "servico.json"), _ => aceitaServico);
                var contaServico = testeServico.Get("teste-servico", 100);
                var entregas = new CostaSideJobs();
                Require(entregas.TryStart(CostaSideJobs.DeliveryHub, false) == CostaSideJobs.Notice.DeliveryStarted,
                    "inicia entrega isolada");
                var retornoServico = entregas.Update(1f / 60f, entregas.Current.target, false, false, 0f, testeServico, contaServico);
                Require(retornoServico.notice == CostaSideJobs.Notice.SaveFailed && contaServico.cash == 100 &&
                    testeServico.TemPagamentoServico(contaServico), "reverte saldo quando não grava o prêmio");
                entregas.Cancel();
                aceitaServico = true;
                testeServico.ProcessarServicos(Time.unscaledTime + 3f);
                int creditado = contaServico.cash;
                testeServico.ProcessarServicos(Time.unscaledTime + 6f);
                Require(creditado > 100 && contaServico.cash == creditado && !entregas.Active &&
                    !testeServico.TemPagamentoServico(contaServico), "saída preserva o pagamento uma única vez");

                var ledger = new CostaLedger(ledgerFile);
                var account = ledger.Get("test");
                Require(account.cash == 4500 && account.checkpoint == null, "version 1 save without checkpoint");
                CostaCampaign.TryPoint("beco", out Vector3 cais);
                CostaCampaign.TryPoint("oficina", out Vector3 oficina);
                // A validação também precisa passar pela prova da etapa. Sem ela
                // TryAdvance recusa o avanço antes mesmo de avaliar a localização.
                CostaCampaign.CompletionProof ProvaDoCais(CostaLedger.Account conta)
                {
                    if (string.IsNullOrEmpty(conta.campaign?.node))
                        conta.campaign = new CostaCampaign.Progress { node = startNode.id };
                    var execucao = new CostaCampaignExecution(startNode);
                    for (int i = 0; i < startNode.stages.Length; i++)
                        execucao.FinishStage();
                    execucao.Saved();
                    return execucao.Proof(conta.campaign);
                }
                var prova = ProvaDoCais(account);
                Require(prova != null && !campaign.TryAdvance(ledger, account, 0, startNode.id, 1,
                    oficina, false, null, proof: prova), "branch position validation");
                var checkpoint = new CostaCheckpoint { node = CostaCampaignDefinition.InicioLiberdade, health = 81, position = cais, stamina = 3, atObjective = true };
                Require(!campaign.TryAdvance(ledger, account, 0, startNode.id, 1, cais, false, null, snapshot: checkpoint)
                    && account.cash == 4500 && account.checkpoint == null, "entrada sem prova não paga nem grava");
                Require(campaign.TryAdvance(ledger, account, 0, startNode.id, 1, cais, false, null, snapshot: checkpoint, proof: prova)
                    && account.campaign.node == "cl2_02" && account.checkpoint.node == "cl2_02" && !account.checkpoint.atObjective,
                    "atomic branch and checkpoint");
                int cash = account.cash;
                Require(ledger.Apply(account, CostaLedger.Operation.Reward, 500, relic: 1)
                    && !ledger.Apply(account, CostaLedger.Operation.Reward, 500, relic: 1) && account.cash == cash + 500,
                    "relic reward once");
                var partner = ledger.Get("partner");
                int partnerCash = partner.cash;
                Require(!ledger.RewardGroup(new[] { account, account }, 3000), "duplicate group payout rejected");
                Require(ledger.RewardGroup(new[] { account, partner }, 3000)
                    && account.cash == cash + 2000 && partner.cash == partnerCash + 1500
                    && account.history[^1].id == partner.history[^1].id, "group payout written as one transfer");
                var reloaded = new CostaLedger(ledgerFile).Get("test");
                Require(reloaded.checkpoint?.health == 81 && reloaded.campaign.decisions.Length == 1 && reloaded.relics == 2,
                    "checkpoint, decisions and relic survive reload");

                var livre = new CostaCheckpoint { node = CostaCheckpoint.Livre, health = 100, position = cais, stamina = 2 };
                Require(ledger.IniciarAutosave(account, livre) && account.retomadaLivre == null, "autosave waits for disk acknowledgment");
                ledger.FinishBank(wait: true);
                var autosaved = new CostaLedger(ledgerFile).Get("test");
                Require(autosaved.retomadaLivre?.position == cais && autosaved.cash == account.cash &&
                    autosaved.checkpoint?.node == account.checkpoint.node, "free roam persisted with balance and mission checkpoint");

                // As quatro escritas bem sucedidas acima deixam a revisão mais nova no slot 1.
                File.WriteAllText(ledgerFile + ".1", "incompleto");
                var backup = new CostaLedger(ledgerFile);
                var recovered = backup.Get("test");
                Require(recovered.cash == account.cash && recovered.retomadaLivre == null, "fallback to previous complete slot");
                Directory.CreateDirectory(ledgerFile + ".1.new");
                Require(!backup.Apply(recovered, CostaLedger.Operation.Reward, 123) && recovered.cash == account.cash &&
                    new CostaLedger(ledgerFile).Get("test").cash == account.cash, "failed write preserves the last valid balance");

                string progressoPath = Path.Combine(diretorio, "progresso.json");
                File.Copy(ledgerFile, progressoPath);
                var progresso = new CostaLedger(progressoPath);
                var jogador = progresso.Get("test");
                const int veiculo = 4;
                const long preparacao = -1L; // Todas as opções de oficina no máximo, inclusive o pingente.
                var inicio = new CostaCheckpoint { node = CostaCampaignDefinition.InicioLiberdade, health = 81, position = cais, stamina = 3, atObjective = true };
                Require(progresso.BuyVehicle(jogador, veiculo, 900) &&
                    progresso.Apply(jogador, CostaLedger.Operation.Workshop, 200, vehicle: veiculo, build: preparacao) &&
                    !progresso.Apply(jogador, CostaLedger.Operation.Workshop, 200, vehicle: CostaVehicle.GarageSize, build: preparacao) &&
                    jogador.cash == 3400 &&
                    progresso.SalvarUltimoFrete(jogador, 1) &&
                    campaign.TryAdvance(progresso, jogador, 0, startNode.id, 1, cais, false, null, snapshot: inicio,
                        proof: ProvaDoCais(jogador)),
                    "compra, preparação válida, frete e missão gravados no mesmo livro");
                int saldo = jogador.cash;
                Require(progresso.IniciarAutosave(jogador, livre), "autosave junto ao progresso");
                progresso.FinishBank(wait: true);
                var salvo = new CostaLedger(progressoPath).Get("test");
                Require(ProgressoCompleto(salvo) && salvo.retomadaLivre?.position == cais, "progresso completo após recarregar");
                // Same wall-clock timestamp, distinct durable write order.
                salvo.retomadaLivre.gravadoEmUtc = salvo.checkpoint.gravadoEmUtc = salvo.ultimoFreteGravadoEmUtc;
                Require(CostaSlots.Continuacao(salvo).Modo == CostaSlots.Retomada.Livre,
                    "free roam saved last wins a same-second tie against campaign and delivery");
                salvo.ultimoFreteOrdemGravacao = salvo.retomadaLivre.ordemGravacao + 1;
                Require(CostaSlots.Continuacao(salvo).Modo == CostaSlots.Retomada.Frete,
                    "delivery committed last wins regardless of wall-clock tie");
                File.WriteAllText(progressoPath + ".0", "incompleto");
                var restaurado = new CostaLedger(progressoPath).Get("test");
                Require(ProgressoCompleto(restaurado) && restaurado.retomadaLivre == null, "progresso completo recuperado do slot anterior");

                bool ProgressoCompleto(CostaLedger.Account conta) =>
                    conta.cash == saldo && conta.ownedVehicles == (1 << veiculo) && conta.activeGarageVehicle == veiculo &&
                    conta.mods[veiculo] == preparacao && conta.ultimoFrete == 1 && conta.campaign?.node == "cl2_02" &&
                    conta.checkpoint?.node == conta.campaign.node;
            }
            finally
            {
                Directory.Delete(diretorio, recursive: true);
            }

            WithWorld(null);
            double began = Time.realtimeSinceStartupAsDouble;
            double expires = began + 300;
            double progressReport = began + 20;
            while (!worldReady && !worldLoadFailed && Time.realtimeSinceStartupAsDouble < expires)
            {
                if (Time.realtimeSinceStartupAsDouble >= progressReport)
                {
                    Debug.Log($"COSTA CHECK loading after {Time.realtimeSinceStartupAsDouble - began:F1} seconds. Phase: {loadingPhase}.");
                    progressReport = Time.realtimeSinceStartupAsDouble + 25;
                }
                yield return null;
            }
            Require(worldReady, $"world initialization and NavMesh. Phase: {loadingPhase} (after {Time.realtimeSinceStartupAsDouble - began:F1} seconds).");
            Debug.Log($"COSTA CHECK world ready in {Time.realtimeSinceStartupAsDouble - began:F1} seconds.");

            TestarCabecaDaRodovia();

            // Cobrir a ilha no mesmo bake sem gerar travessia a pé sobre o mar.
            var percurso = new NavMeshPath();
            Require(NavMesh.SamplePosition(CostaArquipelago.Vila, out var vila, .7f, NavMesh.AllAreas),
                "A Vila das Garças está no recorte do NavMesh.");
            Require(NavMesh.SamplePosition(CostaArquipelago.Atracadouro, out var caisDaVila, .7f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(caisDaVila.position, vila.position, NavMesh.AllAreas, percurso) &&
                percurso.status == NavMeshPathStatus.PathComplete, "O cais da ilha chega à vila.");
            Require(NavMesh.SamplePosition(CostaArquipelago.Porto, out var marina, .7f, NavMesh.AllAreas) &&
                (!NavMesh.CalculatePath(marina.position, vila.position, NavMesh.AllAreas, percurso) ||
                 percurso.status != NavMeshPathStatus.PathComplete), "O mar não vira atalho navegável.");
            var sondagem = new Vector3(44f, 4f, 101f); // 2 m a leste do pedestal da praça
            Require(Physics.Raycast(sondagem, Vector3.down, out var bacia, 4f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                bacia.collider.name == "Colisão da bacia" && Mathf.Abs(bacia.point.y - .57f) < .025f,
                "Colisão da fonte acompanha o bordo, sem cápsula alta.");

            yield return null; // Deixar o primeiro LateUpdate da cidade submeter os lotes.
            var postes = harbor.LotesDePostes;
            Require(postes != null && (postes.Suportado
                ? postes.Envios > 0 && postes.Instancias >= 3 * postes.Envios
                : postes.Envios == 0 && postes.Instancias == 0),
                "O conjunto real da cidade usa lotes ou conserva os postes individuais sem instancing.");

            TestarGestosDoElenco();
            TestarFinaisDaCampanha();
            TestarRigReborn();
            TestarContatoDosPes();
            var roda = transform.Find("Ferris wheel");
            var escora = harbor.MalhaDoAtelie("CidadePasseio", "Escora");
            Require(roda != null && roda.childCount == 10 && escora != null,
                "Parque: dois lotes de metal e oito gôndolas móveis.");
            foreach (string nome in new[] { "Aro do Mirante", "Raios do Mirante" })
            {
                var grupo = roda.Find(nome);
                var forma = grupo.GetComponent<MeshFilter>().sharedMesh;
                Require(forma.vertexCount == 16 * escora.vertexCount && forma.GetIndexCount(0) == 16 * escora.GetIndexCount(0) &&
                    grupo.GetComponent<MeshRenderer>().shadowCastingMode == ShadowCastingMode.On,
                    $"Escoras de {nome} preservam geometria e sombras.");
            }
            var testBackdrop = new CostaTitleBackdrop();
            testBackdrop.Begin(capitulo: 1, pontoVisitado: null);
            testBackdrop.Position(followCamera);
            Vector3 initial = followCamera.transform.position;
            float initialHour = testBackdrop.Hour;
            yield return null;
            testBackdrop.Position(followCamera);
            Require(initial != followCamera.transform.position || testBackdrop.Hour > initialHour, "title camera runs on unscaled time");
            Require(menu.HudMode is HarborHud.Mode.Full or HarborHud.Mode.Contextual or HarborHud.Mode.Minimal, "saved HUD mode");
            Require(CostaMirrors.MirrorResolution(0, 0) == 0 && CostaMirrors.MirrorResolution(2, 0) == 256
                && CostaMirrors.MirrorResolution(3, 4) == 512, "mirror presets");
            Vector3 origin = new(5, 2, 1);
            Vector3 point = new(8, 3, 2);
            Matrix4x4 reflection = CostaMirrors.ReflectionMatrix(origin, Vector3.right);
            Require((reflection.MultiplyPoint(point) - new Vector3(2, 3, 2)).sqrMagnitude < .001f &&
                (reflection.MultiplyPoint(reflection.MultiplyPoint(point)) - point).sqrMagnitude < .001f, "planar reflection matrix");
            Matrix4x4 quadro = Matrix4x4.TRS(new Vector3(3, 1.18f, 4),
                Quaternion.Euler(8, 23, 2), new Vector3(.173f, .067f, 1));
            Matrix4x4 lente = Matrix4x4.Perspective(81, 16f / 9f, .07f, 42);
            Matrix4x4 captura = CostaMirrors.ProjecaoDoQuadro(lente, reflection, quadro);
            var borda = new Vector4(-.49f, .48f, 0, 1);
            Require((captura * borda - lente * reflection * quadro * borda).sqrMagnitude < .00001f,
                "retrovisor: coordenadas UV preservam o recorte da captura");

            var controller = Resources.Load<RuntimeAnimatorController>("Harbor/PassadaReborn");
            var repouso = Resources.Load<AnimationClip>("Harbor/RebornRepouso");
            Require(controller != null && controller.animationClips.Length == 7 &&
                controller.animationClips.All(c => c != null && c.length > 0 && !c.empty && !c.legacy && !c.hasRootCurves) &&
                controller.animationClips.Select(c => c.name).Distinct().Count() == 7 &&
                repouso != null && !repouso.empty && !repouso.hasRootCurves, "Reborn: idle and seven in-place motions");
            playerBody.Animate(HarborCharacter.Motion.Walk, snap: true);
            var movement = Stopwatch.StartNew();
            for (int i = 0; i < 240; i++)
            {
                playerBody.Animate(HarborCharacter.Motion.Walk);
                playerBody.DirectionalGait(playerModel.right * 2.8f - playerModel.forward, 6, i == 0 ? 174 : 0, .75f);
                playerBody.PlantFeet(player);
            }
            movement.Stop();
            Debug.Log($"COSTA CHECK movement 240 updates CPU {movement.Elapsed.TotalMilliseconds / 240:F3} ms/update.");
            Require(float.IsFinite(playerBody.Head.rotation.w), "directional pivot, braking and foot placement");
            playerBody.Animate(HarborCharacter.Motion.Idle, snap: true);

            TestarTravessiaReborn();
            CostaCinematic arrival = Resources.Load<CostaCinematic>("Harbor/Cinematics/SantaLuzArrival");
            Require(arrival != null && arrival.shots.Length >= 2 &&
                arrival.lines.All(line => line.voice != null && line.voice.length > .2f && !string.IsNullOrEmpty(line.portuguese)
                    && !string.IsNullOrEmpty(line.english)), "cinematic assets, voiced lines and subtitles");
            Vector3 cameraStart = followCamera.transform.position;
            int completed = 0;
            var cenaInvalida = ScriptableObject.CreateInstance<CostaCinematic>();
            cenaInvalida.shots = arrival.shots;
            cenaInvalida.lines = new[] { new CostaCinematic.Line { seconds = 1f, expression = float.NaN } };
            Require(!cinematics.Play(cenaInvalida, playerBody, player, () => completed++) &&
                completed == 0 && !cinematics.Active && followCamera.transform.position == cameraStart,
                "invalid cinematic rejected before camera ownership");
            UnityEngine.Object.Destroy(cenaInvalida);
            int pulou = 0;
            float fovAntes = followCamera.fieldOfView;
            Quaternion rotacaoAntes = followCamera.transform.rotation;
            Require(cinematics.Play(arrival, playerBody, player, () => pulou++, cartaoInicial: true) &&
                cinematics.CartaoInicialVisivel, "cartão de abertura ativo");
            cinematics.Skip();
            cinematics.Skip();
            cinematics.Finish();
            Require(pulou == 1 && !cinematics.Active && followCamera.transform.position == cameraStart &&
                Quaternion.Angle(followCamera.transform.rotation, rotacaoAntes) < .05f &&
                Mathf.Abs(followCamera.fieldOfView - fovAntes) < .001f,
                "pular o cartão inicial restaura câmera e campo de visão, com um único retorno");
            Require(cinematics.Play(arrival, playerBody, player, () => completed++), "Cinemachine Timeline started");
            expires = Time.realtimeSinceStartupAsDouble + 6;
            while (Vector3.Distance(followCamera.transform.position, cameraStart) < .1f &&
                cinematics.Active && Time.realtimeSinceStartupAsDouble < expires)
                yield return null;
            Require(Vector3.Distance(followCamera.transform.position, cameraStart) >= .1f, "Cinemachine drives the output camera");
            cinematics.Finish();
            cinematics.Finish();
            Require(completed == 1 && !cinematics.Active && Vector3.Distance(followCamera.transform.position, cameraStart) < .001f,
                "cinematic skip restores gameplay only once");
            var cenaInterrompida = UnityEngine.Object.Instantiate(arrival);
            Require(cinematics.Play(cenaInterrompida, playerBody, player, () => completed++),
                "interrupted cinematic started");
            UnityEngine.Object.Destroy(cenaInterrompida);
            yield return null;
            cinematics.Tick();
            cinematics.Finish();
            Require(completed == 2 && !cinematics.Active &&
                Vector3.Distance(followCamera.transform.position, cameraStart) < .001f,
                "lost cutscene asset still returns the camera and callback once");

            // Instanciar, nunca alterar o WAV ou o asset no projeto. O segundo
            // ator em outra marca verifica que o foco deixa de mirar no vazio.
            var conversa = UnityEngine.Object.Instantiate(Resources.Load<CostaCinematic>("Harbor/Cinematics/cl2_04"));
            var pessoaDaCena = harbor.Person("Teste de enquadramento", transform,
                playerBody.Root.position - Vector3.forward * 2.7f, Color.white);
            try
            {
                pessoaDaCena.Root.rotation = Quaternion.identity;
                conversa.dialogoSemGravacao = true;
                int votos = 0, retornos = 0;
                Require(cinematics.Play(conversa, pessoaDaCena, player, () => retornos++, resposta: playerBody),
                    "conversa entre dois atores com legendas sem dublagem");
                var pergunta = cinematics.ExaminarPlano(2.6f);
                Require(!pergunta.voz && pergunta.legenda.StartsWith("Duda: ") &&
                    Vector3.Distance(cinematics.FocoDoPlano, pessoaDaCena.Root.position + Vector3.up * 1.48f) < .3f,
                    "Duda em foco e WAV anterior silenciado");
                var resposta = cinematics.ExaminarPlano(6.1f);
                Require(!resposta.voz && resposta.legenda.StartsWith("Rafa: ") &&
                    Vector3.Distance(cinematics.FocoDoPlano, playerBody.Root.position + Vector3.up * 1.43f) < .3f,
                    "contracampo segue a marca de Rafa, não os 1,95 m do asset");
                cinematics.VotarParaPular = () => votos++;
                cinematics.Skip();
                cinematics.VotoEnviado = true;
                cinematics.Skip();
                Require(votos == 1 && retornos == 0 && cinematics.Active, "pular em rede aguarda o anfitrião");
                cinematics.VotarParaPular = null;
                cinematics.Skip();
                cinematics.Finish();
                Require(retornos == 1 && !cinematics.Active && followCamera.transform.position == cameraStart,
                    "saída após consenso sem dupla conclusão");
            }
            finally
            {
                cinematics.Release();
                pessoaDaCena.Release();
                UnityEngine.Object.Destroy(pessoaDaCena.Root.gameObject);
                UnityEngine.Object.Destroy(conversa);
            }

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Debug.Log("COSTA CHECK no graphics device for mirror capture.");
            else
            {
                var mirrorRoot = new GameObject("Validation mirror");
                mirrorRoot.transform.position = new Vector3(0, 15, -210);
                var mirrors = new CostaMirrors(followCamera);
                try
                {
                    Renderer painel = mirrors.Install(mirrorRoot.transform, Vector3.zero, Vector3.back, new Vector2(2, 1.4f));
                    Require(painel != null, "painel criado com o shader de espelho");
                    yield return null;
                    float mirrorBegin = Time.unscaledTime;
                    double time = 0;
                    while (Time.unscaledTime < mirrorBegin + 1.25f)
                    {
                        followCamera.transform.SetPositionAndRotation(mirrorRoot.transform.position + Vector3.back * 3, Quaternion.identity);
                        var capture = Stopwatch.StartNew();
                        mirrors.Tick(2, 3, true, null);
                        time += capture.Elapsed.TotalMilliseconds;
                        yield return null;
                    }
                    Require(mirrors.Captures >= 2 && mirrors.Captures <= 16, "URP mirror capture budget");
                    Require(mirrors.Uninstall(painel) && !mirrors.Uninstall(painel) && !painel.HasPropertyBlock(),
                        "libera a referência e a captura da sala exatamente uma vez");
                    Renderer outro = mirrors.Install(mirrorRoot.transform, Vector3.zero, Vector3.back, new Vector2(2, 1.4f));
                    mirrors.Tick(0, 1, false, null);
                    Destroy(outro.gameObject);
                    yield return null;
                    Require(mirrors.Uninstall(outro) && !mirrors.Uninstall(outro),
                        "espelho já destruído sai do cadastro mesmo sem capturas");
                    Debug.Log($"COSTA CHECK mirrors {mirrors.Captures} captures at 256 px. CPU including scans {time / mirrors.Captures:F2} ms per capture.");
                }
                finally
                {
                    mirrors.Release();
                    Destroy(mirrorRoot);
                }
            }

            using var guest = new CostaSession(cars) { Campaign = campaign };
            try
            {
                const string identityKey = "CostaResumeIdentity";
                bool hadIdentity = PlayerPrefs.HasKey(identityKey);
                string identity = PlayerPrefs.GetString(identityKey, "");
                int port = 0;
                for (int tentativa = 0; tentativa < 3; tentativa++)
                {
                    // A porta reservada é liberada antes do Start: tenta de novo se for tomada no intervalo.
                    var reserve = new TcpListener(IPAddress.Loopback, 0);
                    reserve.Start();
                    port = ((IPEndPoint)reserve.LocalEndpoint).Port;
                    reserve.Stop();
                    session.Start("PolishHost", "127.0.0.1", port, true);
                    if (session.Hosting)
                        break;
                }
                Require(session.Hosting, "host listener opened on a reserved loopback port");
                using (var guestIdentity = new RSACryptoServiceProvider(2048))
                    PlayerPrefs.SetString(identityKey, guestIdentity.ToXmlString(true));
                try
                {
                    guest.Start("PolishGuest", "127.0.0.1", port, false);
                }
                finally
                {
                    if (hadIdentity)
                        PlayerPrefs.SetString(identityKey, identity);
                    else
                        PlayerPrefs.DeleteKey(identityKey);
                }
                expires = Time.realtimeSinceStartupAsDouble + 20;
                while ((!session.Online || !guest.Online) && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(null);
                    yield return null;
                }
                Require(session.Online && guest.Online && guest.Local.id != session.Local.id, "host and client both online");
                Require(session.Players.Any(player => player.id == guest.Local.id), "guest present on host");
                var pose = new CostaSession.Avatar { playing = true, revision = guest.Local.revision, pos = guest.Local.pos, yaw = guest.Local.yaw };
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (!guest.Local.playing && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.Local.playing, "host accepted guest deployment");
                guest.CampaignRequest(CostaCampaignDefinition.InicioLiberdade, 0);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.CurrentNotice.Length == 0 && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.CurrentNotice.Length > 0 && guest.Narrative?.node == null, "host rejects campaign from outside checkpoint");
                int squad = session.Local.id;
                session.RequestSquad(squad);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (session.Local.squad != squad && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(session.Local.squad == squad, "host creates squad from lobby");
                guest.RequestSquad(squad);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.Local.squad != squad && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.Local.squad == squad, "guest joins squad through host");

                Require(session.AtividadesDisponiveis && guest.AtividadesDisponiveis, "room activities advertised to current clients");
                int beforeHeist = guest.Cash;
                session.PedirGolpe(0);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.GolpeAtual == null && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.GolpeAtual is { participante: true, equipe: 2, fase: 0 } && guest.Cash == beforeHeist,
                    "heist lobby start is replicated without paying before the escape");
                var planoRecebido = guest.GolpeAtual.plano;
                Require(planoRecebido.VistaValida(guest.GolpeAtual.membro, guest.GolpeAtual.equipe) &&
                    planoRecebido.membros[0].chave == "p0" && planoRecebido.membros[1].chave == "p1",
                    "replicated heist keeps the participant index without broadcasting persistent identities");

                var nextProject = typeof(CostaSession).GetField("proximoProjeto",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Require(nextProject != null, "host session exposes proximoProjeto for validation");
                nextProject.SetValue(session, Time.realtimeSinceStartup);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.ProjetoAtual == null && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.ProjetoAtual is { festa: false, entregas: 0 }, "the host opens and replicates the waterfront project");

                var nextCargo = typeof(CostaSession).GetField("nextCargo",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Require(nextCargo != null, "host session exposes nextCargo for validation");
                nextCargo.SetValue(session, Time.realtimeSinceStartup);
                expires = Time.realtimeSinceStartupAsDouble + 5;
                while (guest.CargoEvent == null && Time.realtimeSinceStartupAsDouble < expires)
                {
                    guest.Tick(pose);
                    yield return null;
                }
                Require(guest.CargoEvent?.seconds > 0 && guest.CargoEvent.point == CostaRobberies.PickupTarget(0),
                    "host starts and replicates cargo event");
                session.Dispose();
                yield return null;
                yield return null;
                Require(!session.Online && !wasOnline, "return to solo after hosting");
                Debug.Log("COSTA CHECK finished.");
            }
            finally
            {
                session?.Dispose();
            }
        }

        private void TestarTravessiaReborn()
        {
            Transform corpo = playerBody.Root;
            Vector3 inicio = corpo.position;
            Quaternion rumo = corpo.rotation;
            Animator animador = corpo.GetComponentInChildren<Animator>(true);
            var modo = animador.cullingMode;
            bool valido = true;
            try
            {
                // A câmera desta etapa do teste olha o cenário do menu.
                animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                playerBody.PoseSalto(CostaTravessia.Voo(0f), 6f, snap: true);
                Vector3 apice = playerBody.LeftFoot.position;
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f;
                    Vector3 normal = i < 20 ? corpo.right : -corpo.right;
                    playerBody.PoseSalto(CostaTravessia.Voo(5.8f - 12f * t), 6f, snap: true);
                    Conferir();
                    playerBody.PoseSalto(CostaTravessia.Pouso(t), 0f, snap: true);
                    float carga = CostaTravessia.Compressao(t, 1f);
                    playerBody.BodyMotion(Vector3.zero, Vector3.zero, true, false, carga, 0f);
                    playerBody.BraceLanding(carga, true);
                    Conferir();
                    float sobe = Mathf.SmoothStep(0f, 1f, t / .62f);
                    float avanca = Mathf.SmoothStep(0f, 1f, (t - .62f) / .38f);
                    Vector3 topo = inicio + Vector3.up * ((1f - sobe) * 1.6f) + corpo.forward * (1f - avanca);
                    playerBody.PoseParkour(CostaParkour.Move.Mantle, topo, t, snap: true);
                    Conferir();
                    playerBody.PoseParkour(CostaParkour.Move.WallRun, normal, t, snap: true);
                    Conferir();
                    playerBody.PoseSalto(CostaTravessia.Voo(5.25f - t * 4.75f), 6f, snap: true);
                    playerBody.ImpulsoDaParede(normal, t);
                    Conferir();
                }
                playerBody.PoseSalto(CostaTravessia.Pouso(1f), 0f, snap: true);
                valido &= (apice - playerBody.LeftFoot.position).sqrMagnitude > .005f;
            }
            finally
            {
                animador.cullingMode = modo;
                playerBody.Animate(HarborCharacter.Motion.Idle, snap: true);
            }
            Require(valido, "Travessia: 205 amostras de grafo, sem movimento da raiz nem membros inválidos");

            void Conferir()
            {
                valido &= (inicio - corpo.position).sqrMagnitude < .000001f &&
                    Quaternion.Angle(rumo, corpo.rotation) < .1f &&
                    (playerBody.Head.position - inicio).sqrMagnitude < 9f &&
                    (playerBody.LeftFoot.position - inicio).sqrMagnitude < 4f &&
                    (playerBody.RightFoot.position - inicio).sqrMagnitude < 4f &&
                    (playerBody.LeftHand.position - inicio).sqrMagnitude < 9f &&
                    (playerBody.WeaponHand - inicio).sqrMagnitude < 9f;
            }
        }

        private static void TestarSaidasDaSala()
        {
            var sala = new CostaSaidasDaSala(4);
            sala.Begin();
            Require(sala.Add(1, "Local") && sala.Add(2, "Lia"), "roster baseline");
            sala.Commit(1, 2);
            Require(!sala.TryNext(out _), "joining the room does not show a departure");

            sala.Begin();
            Require(sala.Add(1, "Local"), "local player in incomplete roster");
            sala.Commit(1, 2);
            Require(!sala.TryNext(out _), "incomplete roster cannot prove departure");

            sala.Begin();
            Require(sala.Add(1, "Local"), "local player remaining");
            sala.Commit(1, 1);
            Require(sala.TryNext(out string nome) && nome == "Lia" && !sala.TryNext(out _),
                "complete roster reports exactly one departure by name");

            sala.Reset();
            sala.Begin();
            Require(sala.Add(3, "Rui"), "next session baseline");
            sala.Commit(3, 1);
            Require(!sala.TryNext(out _), "switching rooms does not leak old notifications");
        }

        private void TestarFinaisDaCampanha()
        {
            var campanha = CostaCampaign.Load();
            void ConferirDublagem(string id)
            {
                var cena = Resources.Load<CostaCinematic>("Harbor/Cinematics/" + id);
                int planos = id == CostaCampaignDefinition.InicioLiberdade ? 6 : 3;
                Require(cena != null && cena.shots.Length == planos && cena.lines.Length == 2 &&
                    System.Array.TrueForAll(cena.lines, linha => linha.voice != null &&
                        Mathf.Abs(linha.seconds - linha.voice.length) < .05f &&
                        !string.IsNullOrWhiteSpace(linha.portuguese) && !string.IsNullOrWhiteSpace(linha.english)), id);
            }
            for (int i = 1; i <= 16; i++) ConferirDublagem($"cl2_{i:00}");
            ConferirDublagem("cl2_liberdade");
            ConferirDublagem("cl2_imperio");
            ConferirDublagem("cl2_queda");
            var auditoria = campanha.AuditarEscolhas();
            Require(auditoria.bloqueio == null && auditoria.finais >= 3, "Todas as rotas chegam a um final");
            int finais = 0;
            for (int rota = 0; rota < 32; rota++)
            {
                var progresso = new CostaCampaign.Progress();
                int decisao = 0;
                for (int i = 1; i <= 16; i++)
                {
                    var no = campanha.Current(progresso);
                    Require(no.id == $"cl2_{i:00}" && no.act == (i - 1) / 4 + 1, no.id);
                    foreach (var etapa in no.stages)
                        Require(CostaCampaign.StagePoint(no, etapa, out _), etapa.pt);
                    if (i == 16)
                    {
                        foreach (var final in no.choices)
                            if (CostaCampaign.Available(final, progresso))
                                finais |= 1 << campanha.Current(new CostaCampaign.Progress { node = final.next }).ending;
                        break;
                    }
                    int indice = i is 2 or 6 || no.choices.Length == 1 ? 0 : (rota >> decisao++) & 1;
                    var escolha = no.choices[indice];
                    progresso.journalist += escolha.journalist;
                    progresso.mechanic += escolha.mechanic;
                    progresso.flags |= escolha.earns;
                    progresso.node = escolha.next;
                }
            }
            Require(finais == 14, "Liberdade, Império e Queda acessíveis");
        }

        private static void Require(bool result, string label)
        {
            if (!result)
                throw new InvalidOperationException("COSTA CHECK FAILED " + label);
            Debug.Log("COSTA CHECK passed " + label);
        }
    }
}
#endif
