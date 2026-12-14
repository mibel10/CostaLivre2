#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using static CostaLivre.CostaOrlaPorto;
using Teste02 = CostaLivre.CostaPercursoOrlaQA;

namespace CostaLivre
{
    // Menu de contexto do componente HarborRun, apenas no Editor em Play Mode.
    // Não inicia partida, troca clima, teleporta, grava save nem mexe no benchmark.
    public sealed partial class HarborRun
    {
        private Teste02 capturaDaOrla;

        private bool ProntoParaTeste02()
        {
            if (Application.isPlaying && worldReady && enteredRun && IsSinglePlayer && secondPlayer == null &&
                navMeshInstance.valid && player != null) return true;
            Debug.LogWarning("Linha 02: entre no mundo solo e aguarde o NavMesh antes de testar.");
            return false;
        }

        [ContextMenu("Linha 02/1 - Conferir vãos, malha e pistas")]
        private void ConferirPercurso02()
        {
            if (!ProntoParaTeste02()) return;
            if (capturaDaOrla != null)
            {
                Debug.LogWarning("Linha 02: encerre a captura de quadros antes das sondas.");
                return;
            }
            Physics.SyncTransforms();
            var caminho = new NavMeshPath();
            var hits = new RaycastHit[64];
            var corpo = new Collider[64];
            int total = 0, falhas = 0, desvios = 0;
            float raio = player.radius;
            Vector3 basePe = Vector3.up * (.14f + raio);
            Vector3 cabeca = Vector3.up * (CostaEscalaHumana.Altura + .10f - raio);
            Vector3 meiaCaixa = new(1.04f,.65f,2.40f);

            static Vector3 Plano(Ponto p) => new(p.X,0,p.Z);
            bool Ignorar(Collider c) => c == null || c == player || c.transform.IsChildOf(player.transform) ||
                car != null && car.OwnsCollider(c);

            string Obstrucao(Vector3 a, Vector3 b, bool via)
            {
                Vector3 delta = b-a;
                Quaternion rot = Quaternion.LookRotation(delta);
                Vector3 centro = a + Vector3.up*.82f;
                int dentro = via ? Physics.OverlapBoxNonAlloc(centro,meiaCaixa,corpo,rot,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) :
                    Physics.OverlapCapsuleNonAlloc(a + basePe,a + cabeca,raio,corpo,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if (dentro == corpo.Length) return "sobreposição inconclusiva: limite de contatos";
                for (int k = 0; k < dentro; k++)
                    if (!Ignorar(corpo[k])) return "origem ocupada: " + corpo[k].name;
                int n = via ? Physics.BoxCastNonAlloc(centro,meiaCaixa,delta.normalized,hits,rot,delta.magnitude,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) :
                    Physics.CapsuleCastNonAlloc(a + basePe,a + cabeca,raio,delta.normalized,hits,delta.magnitude,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if (n == hits.Length) return "varredura inconclusiva: limite de contatos";
                for (int k = 0; k < n; k++)
                    if (!Ignorar(hits[k].collider)) return $"obstáculo: {hits[k].collider.name}, a {hits[k].distance:0.00} m";
                return null;
            }

            void Trechos(string nome, Ponto[] pontos, bool via = false)
            {
                for (int i = 1; i < pontos.Length; i++)
                {
                    total++;
                    var a = Plano(pontos[i-1]);
                    var b = Plano(pontos[i]);
                    string problema = Obstrucao(a,b,via);
                    if (!via)
                    {
                        if (!NavMesh.SamplePosition(a,out var inicio,.48f,NavMesh.AllAreas) ||
                            !NavMesh.SamplePosition(b,out var fim,.48f,NavMesh.AllAreas) ||
                            !NavMesh.CalculatePath(inicio.position,fim.position,NavMesh.AllAreas,caminho) ||
                            caminho.status != NavMeshPathStatus.PathComplete)
                            problema = (problema == null ? "" : problema + " · ") + "sem caminho completo";
                        else if (NavMesh.Raycast(inicio.position,fim.position,out _,NavMesh.AllAreas))
                        {
                            desvios++;
                            Debug.LogWarning($"Linha 02: {nome} {i}, a malha exige desvio: {a} → {b}.");
                        }
                    }
                    int amostras = Mathf.CeilToInt(Vector3.Distance(a,b)/.5f);
                    for (int k = 0; k <= amostras && problema == null; k++)
                    {
                        Vector3 p = Vector3.Lerp(a,b,(float)k/amostras);
                        if (!Physics.Raycast(p + Vector3.up*.40f,Vector3.down,.61f,
                            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) problema = $"sem piso em {p}";
                    }
                    if (problema == null) continue;
                    falhas++;
                    Debug.LogWarning($"Linha 02: {nome} {i}, {a} → {b}, {problema}.");
                }
            }
            Trechos("mural/feira",Teste02.Caminhada);
            Trechos("hospital",Teste02.SaidaClube);
            Trechos("cais",Teste02.EntradaPorto);
            Trechos("pistas",Teste02.Volta,true);
            foreach (var sala in new[] { Camara, Clube })
            foreach (var porta in new[] { sala.Sul,sala.Norte })
            {
                var antes = new Ponto(porta.X,porta.Z-1f);
                var depois = new Ponto(porta.X,porta.Z+1f);
                Trechos("vão",new[] { antes,depois,antes });
            }
            Debug.Log($"Linha 02 · {total} trechos: {falhas} obstruídos ou inconclusivos, {desvios} desvios do NavMesh. " +
                "Repita sem ocupantes no caminho. A caixa testa retas, não substitui fazer as curvas ao volante.");
        }

        [ContextMenu("Linha 02/2 - Medir caminhada do mural à feira")]
        private void MedirCaminhada02() => PrepararMedicao02(false);

        [ContextMenu("Linha 02/3 - Medir volta de carro")]
        private void MedirCarro02() => PrepararMedicao02(true);

        [ContextMenu("Linha 02/4 - Cancelar captura")]
        private void CancelarMedicao02() => capturaDaOrla?.Parar("cancelada no Inspector");

        private void PrepararMedicao02(bool dirigir)
        {
            if (!ProntoParaTeste02() || capturaDaOrla != null) return;
            capturaDaOrla = new Teste02(dirigir);
            var alvo = capturaDaOrla.Pontos[0];
            Debug.Log($"Linha 02: aguardando {(dirigir ? "carro" : "pedestre")} em ({alvo.X:0.00}, {alvo.Z:0.00}). " +
                "Volte à aba Game. A sequência está nos gizmos do objeto selecionado.");
            StartCoroutine(MedirPercurso02(capturaDaOrla));
        }

        private IEnumerator MedirPercurso02(Teste02 leitura)
        {
            double inicio = Time.realtimeSinceStartupAsDouble;
            while (leitura.Fase is Teste02.Estado.Aguardando or Teste02.Estado.Medindo)
            {
                yield return null;
                if (!worldReady || !enteredRun || !IsSinglePlayer || secondPlayer != null || trocandoSlot ||
                    deathScreen.BlocksGameplay || football != null || Mergulhando || EstouNaLancha)
                {
                    leitura.Parar("mudança de sessão, transporte ou estado");
                    break;
                }
                if (leitura.Fase == Teste02.Estado.Aguardando && Time.realtimeSinceStartupAsDouble - inicio > 180d)
                {
                    leitura.Parar("largada não alcançada");
                    break;
                }
                if (!Application.isFocused || inMenu || pausedForFocus || overlay != FieldOverlay.None ||
                    photoActive || Time.timeScale <= 0 || cinematics?.Active == true || vehicleMotion.Active)
                {
                    if (leitura.Fase == Teste02.Estado.Medindo) leitura.Parar("captura interrompida por pausa ou transição");
                    continue;
                }
                if (car != null && (car.IsBike || car.Wrecked))
                {
                    if (leitura.Fase == Teste02.Estado.Medindo) leitura.Parar("moto ou avaria");
                    continue;
                }
                Vector3 p = car == null ? player.transform.position : car.Root.position;
                int id = car == null ? -1 : System.Array.IndexOf(cars,car);
                if (car != null && id < 0)
                {
                    if (leitura.Fase == Teste02.Estado.Medindo) leitura.Parar("veículo alheio à frota solo");
                    continue;
                }
                leitura.Amostrar(Time.unscaledDeltaTime,new(p.x,p.z),p.y,id,cityNight,worldWeather.Rain);
            }
            capturaDaOrla = null;
            if (leitura.Fase != Teste02.Estado.Concluido)
            {
                Debug.LogWarning($"Linha 02 · incompleto ({leitura.Proximo}/{leitura.Pontos.Length}): {leitura.Motivo}. Sem resultado de FPS.");
                yield break;
            }
            Debug.Log($"Linha 02 · Editor · {(leitura.DeCarro ? "carro" : "a pé")} · {leitura.Clima} · " +
                $"{Screen.width}x{Screen.height} · preset {menu.GraphicsPreset} · {leitura.Quadros} quadros em {leitura.Segundos:0.00} s · " +
                $"{leitura.Quadros / leitura.Segundos:0.0} FPS médios · tempos p50/p95/p99 " +
                $"{leitura.Percentil(.50f):0.00}/{leitura.Percentil(.95f):0.00}/{leitura.Percentil(.99f):0.00} ms · " +
                $">{1000f/60f:0.00} ms: {leitura.AcimaDe16} · >{1000f/30f:0.00} ms: {leitura.AcimaDe33}. Não é medição no aparelho.");
        }

        private void OnDrawGizmosSelected()
        {
            if (capturaDaOrla == null || capturaDaOrla.Proximo >= capturaDaOrla.Pontos.Length) return;
            Color cor = Gizmos.color;
            var pontos = capturaDaOrla.Pontos;
            Gizmos.color = Color.cyan;
            for (int i = 1; i < pontos.Length; i++)
                Gizmos.DrawLine(new(pontos[i-1].X,.24f,pontos[i-1].Z),new(pontos[i].X,.24f,pontos[i].Z));
            Gizmos.color = Color.yellow;
            var p = pontos[capturaDaOrla.Proximo];
            Gizmos.DrawWireSphere(new(p.X,.24f,p.Z),capturaDaOrla.Raio);
            Gizmos.color = cor;
        }
    }
}
#endif
