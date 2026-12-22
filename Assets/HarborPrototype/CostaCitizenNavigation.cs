using System;
using UnityEngine;
using UnityEngine.AI;

namespace CostaLivre
{
    internal readonly struct CostaCitizenObserver
    {
        internal readonly Vector3 Feet, Eye;
        internal readonly float Radius, Height;
        internal readonly bool OnFoot, EmPerseguicao;
        internal readonly Camera Camera;

        internal CostaCitizenObserver(Vector3 feet, Camera camera = null, bool onFoot = true,
            float radius = .36f, float height = 1.8f, bool emPerseguicao = false)
        {
            Feet = feet;
            Camera = camera;
            Eye = camera != null ? camera.transform.position : feet + Vector3.up * 1.6f;
            OnFoot = onFoot;
            EmPerseguicao = emPerseguicao;
            Radius = Mathf.Clamp(radius, .2f, .8f);
            Height = Mathf.Clamp(height, .8f, 2.4f);
        }

        internal bool Valid => CostaCitizenNavigation.Finite(Feet) && CostaCitizenNavigation.Finite(Eye) &&
            CostaCitizenRules.Finite(Radius) && CostaCitizenRules.Finite(Height) && Radius >= .2f && Height >= .8f;
    }

    internal readonly struct CostaCitizenWeather
    {
        internal readonly float Rain, Mist;
        // Opcional: a intensidade deve ser calculada na posição do cidadão, não na câmera do host.
        private readonly Func<Vector3, float> regionalRain;
        private readonly float temporalDaOrla;
        internal CostaCitizenWeather(float rain, float mist = 0, Func<Vector3, float> regionalRain = null,
            float temporalDaOrla = 0f)
        {
            Rain = CostaCitizenRules.Finite(rain) ? Mathf.Clamp01(rain) : 0;
            Mist = CostaCitizenRules.Finite(mist) ? Mathf.Clamp01(mist) : 0;
            this.regionalRain = regionalRain;
            this.temporalDaOrla = CostaClimaVisual.Unidade(temporalDaOrla);
        }
        internal float RainAt(Vector3 point)
        {
            float value = regionalRain != null ? regionalRain(point) : Rain;
            float local = CostaCitizenRules.Finite(value) ? Mathf.Clamp01(value) : Rain;
            return temporalDaOrla > 0f ? CostaClimaVisual.ChuvaNaRua(local, temporalDaOrla, point.x, point.z) : local;
        }
    }

    internal interface ICostaCitizenObstacles
    {
        bool BlocksTraffic(Vector3 from, Vector3 bearing, float length, float halfWidth);
    }

    // Cópia limitada dos observadores: o chamador pode reutilizar seu array após o tick.
    internal sealed class CostaCitizenVisibility
    {
        private readonly CostaCitizenObserver[] views = new CostaCitizenObserver[CostaCitizenRules.MaxObservers];
        private readonly int[] perseguidores = new int[CostaCitizenRules.MaxObservers];
        private int totalPerseguidores;
        // Classificação recente de colisores: .name e GetComponentInParent custam por canto.
        private readonly Collider[] coberturaCache = new Collider[CostaCitizenRules.MaxObservers];
        private readonly CostaCitizenRules.ClassificacaoDeCobertura[] coberturaMovel =
            new CostaCitizenRules.ClassificacaoDeCobertura[CostaCitizenRules.MaxObservers];
        private readonly Plane[][] planes = new Plane[CostaCitizenRules.MaxObservers][];
        private readonly bool[] calculados = new bool[CostaCitizenRules.MaxObservers];
        private readonly bool[] alcanceCalculado = new bool[CostaCitizenRules.MaxObservers];
        private readonly float[] alcanceQuadrado = new float[CostaCitizenRules.MaxObservers];
        private CostaCitizenRules.ProvaDaVisibilidade prova;
        internal int Count { get; private set; }
        internal void Invalidar() => prova.Invalidar();
        internal CostaCitizenObserver this[int index] => views[index];

        internal CostaCitizenVisibility()
        {
            for (int i = 0; i < planes.Length; i++) planes[i] = new Plane[6];
        }

        internal bool Set(CostaCitizenObserver[] observers, int count)
        {
            if (count < 0 || count > views.Length || (count > 0 && (observers == null || count > observers.Length)))
            { prova.Invalidar(); return false; }
            for (int i=0;i<count;i++)
                if(!observers[i].Valid) { prova.Invalidar();return false; }
            Count=count;
            totalPerseguidores=0;
            prova.Confirmar(count);
            for (int i = 0; i < count; i++) Set(i, observers[i]);
            return true;
        }

        internal void Solo(Vector3 position, Camera camera)
        {
            var observador=new CostaCitizenObserver(position,camera);
            if (!observador.Valid) { prova.Invalidar();return; }
            Count=1;
            totalPerseguidores=0;
            prova.Confirmar(1);
            Set(0,observador);
        }

        private void Set(int index, CostaCitizenObserver observer)
        {
            views[index] = observer;
            if(observer.EmPerseguicao)perseguidores[totalPerseguidores++]=index;
            calculados[index] = alcanceCalculado[index] = false;
        }

        internal float DistanceSquared(Vector3 point)
        {
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < Count; i++) nearest = Mathf.Min(nearest, (views[i].Feet - point).sqrMagnitude);
            return nearest;
        }

        // A procura de um jogador não deve expulsar os moradores ao
        // redor dos outros observadores. Escolher a origem local mais próxima.
        internal bool PerseguicaoProxima(Vector3 ponto, out Vector3 origem)
        {
            float melhor = 24f * 24f;
            bool encontrou = false;
            origem = default;
            // O conjunto é montado uma vez por snapshot, na mesma ordem.
            // Em sala cheia normalmente apenas poucos jogadores são perseguidos.
            for (int i = 0; i < totalPerseguidores; i++)
            {
                var observador=views[perseguidores[i]];
                Vector3 delta = observador.Feet - ponto;
                if (Mathf.Abs(delta.y) > 4f) continue;
                float distancia=delta.sqrMagnitude;
                if(distancia>=melhor)continue;
                melhor=distancia;
                origem=observador.Feet;
                encontrou = true;
            }
            return encontrou;
        }

        internal bool CanChange(Vector3 point, Transform own = null, float minimumDistance = 18f, Vector3? size = null)
        {
            if (!prova.Atual || Count==0 || !CostaCitizenNavigation.Finite(point)) return false;
            Vector3 extent=size??new Vector3(1f,2f,1f);
            if (!CostaCitizenNavigation.Finite(extent) || !CostaCitizenRules.Finite(minimumDistance)) return false;
            // Em dupla/sala, um jogador próximo basta para impedir a troca.
            // Teste todos antes de calcular frustum e fazer oito raycasts de outro observador.
            Span<float> distancias=stackalloc float[CostaCitizenRules.MaxObservers];
            float minimo2=minimumDistance*minimumDistance;
            for(int i=0;i<Count;i++)
            {
                float d=distancias[i]=(views[i].Feet-point).sqrMagnitude;
                if(float.IsNaN(d) || d<minimo2) return false;
            }
            var bounds=new Bounds(point+Vector3.up*extent.y*.5f,extent);
            for (int i=0;i<Count;i++)
            {
                CostaCitizenObserver observer=views[i];
                float distance=distancias[i];
                if (!alcanceCalculado[i])
                {
                    float far = observer.Camera != null ? Mathf.Max(180f, observer.Camera.farClipPlane) : float.PositiveInfinity;
                    alcanceQuadrado[i] = far * far;
                    alcanceCalculado[i] = true;
                }
                if (distance > alcanceQuadrado[i]) continue;
                if (observer.Camera != null)
                {
                    // Gameplay usa a distância com frequência. Só consulte a
                    // câmera se um spawn/despawn realmente chegou a este teste.
                    if (!calculados[i])
                    {
                        GeometryUtility.CalculateFrustumPlanes(observer.Camera, planes[i]);
                        calculados[i] = true;
                    }
                    if (!GeometryUtility.TestPlanesAABB(planes[i], bounds)) continue;
                }
                // Sem câmera remota assume 360 graus e não presume distância de corte.
                bool covered = true;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 target = point + new Vector3((corner & 1) == 0 ? -extent.x * .5f : extent.x * .5f,
                        (corner & 2) == 0 ? .2f : extent.y, (corner & 4) == 0 ? -extent.z * .5f : extent.z * .5f);
                    if (!Physics.Linecast(observer.Eye, target, out RaycastHit hit,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        covered = false;
                        break;
                    }
                    // O próprio ator e objetos móveis não são cobertura segura para um spawn.
                    Collider colisor = hit.collider;
                    if (colisor==null || (own != null && colisor.transform.IsChildOf(own)) || CoberturaMovel(colisor))
                    {
                        covered = false;
                        break;
                    }
                }
                if (!covered) return false;
            }
            return true;
        }

        private bool CoberturaMovel(Collider colisor)
        {
            int faixa = (int)((uint)colisor.GetInstanceID() % (uint)coberturaCache.Length);
            bool temCorpo=colisor.attachedRigidbody!=null;
            if (coberturaCache[faixa] == colisor) return coberturaMovel[faixa].MovelAgora(temCorpo);
            // Não grava um corpo transitório como parte da identidade.
            if(temCorpo)return true;
            bool identidadeMovel=colisor.name=="Vehicle collision"||
                colisor.GetComponentInParent<CostaNpcReactions>()!=null;
            coberturaCache[faixa]=colisor;
            coberturaMovel[faixa]=new CostaCitizenRules.ClassificacaoDeCobertura(identidadeMovel);
            return coberturaMovel[faixa].MovelAgora(temCorpo);
        }

        internal bool Blocks(Vector3 from, Vector3 to, float radius, float height)
        {
            if (Count == 0) return false;
            float dx = to.x - from.x, dz = to.z - from.z;
            float minX = Mathf.Min(0f, dx), maxX = Mathf.Max(0f, dx), minZ = Mathf.Min(0f, dz), maxZ = Mathf.Max(0f, dz);
            float comprimento2 = dx * dx + dz * dz;
            bool trechoFinito = float.IsFinite(comprimento2);
            for (int i = 0; i < Count; i++)
            {
                CostaCitizenObserver observer = views[i];
                if (!observer.OnFoot || observer.Feet.y + observer.Height < from.y || observer.Feet.y > from.y + height)
                    continue;
                float combined = radius + observer.Radius;
                float x = observer.Feet.x - from.x, z = observer.Feet.z - from.z;
                // Se um eixo já está além do raio, o trecho inteiro não pode bloquear.
                if (trechoFinito && combined > 0f &&
                    (x - maxX >= combined || minX - x >= combined || z - maxZ >= combined || minZ - z >= combined))
                    continue;
                if (CostaCitizenRules.DistanciaAoTrecho2(x, z, dx, dz, comprimento2) < combined * combined)
                    return true;
            }
            return false;
        }
    }

    internal sealed class CostaCitizenNavigation
    {
        private const float Radius = .36f;
        // Uma área por mundo, só no tick sequencial da thread Unity. Cada consulta
        // é síncrona, consumida antes da próxima e sem callbacks do jogo. Nenhuma
        // rota, cursor ou posição pertence a esta área de trabalho.
        internal sealed class Consultas
        {
            internal readonly NavMeshPath caminho = new();
            internal readonly RaycastHit[] impactos = new RaycastHit[16];
            internal readonly Collider[] contatos = new Collider[16];
        }

        private readonly Consultas consultas;
        internal CostaCitizenNavigation(Consultas consultas) => this.consultas = consultas;
        private Vector3[] corners = new Vector3[48];
        private const int MaxCorners = 384;
        private int preferencia = 1;
        private double reverFluxo;
        private Vector3 eixo, inicio;
        private float horizonte, obstaculo, anguloDePassagem, ritmo;
        internal bool Cedendo => anguloDePassagem != 0f;
        private int count, corner;
        internal bool HasPath => count > 0 && corner < count;
        internal Vector3 Destination { get; private set; }

        internal static bool Finite(Vector3 p) => CostaCitizenRules.Finite(p.x) &&
            CostaCitizenRules.Finite(p.y) && CostaCitizenRules.Finite(p.z);

        internal void Clear()
        {
            count = corner = 0;
            preferencia = 1;
            reverFluxo = anguloDePassagem = 0;
        }

        // Antecipar o encontro antes que as cápsulas se toquem. Não corta
        // quinas: o horizonte termina no próximo canto efetivo do caminho.
        // A preferência vale por poucos passos e não altera o NavMeshPath.
        internal bool LerFluxo(Vector3 posicao, double agora, float velocidade,
            CostaCitizenVisibility observadores, bool permitir, bool leve)
        {
            if (!permitir || !HasPath)
            {
                reverFluxo = anguloDePassagem = 0;
                return false;
            }
            if (agora < reverFluxo) return false;
            reverFluxo = agora + (leve ? .16 : .10);
            anguloDePassagem = 0;
            int i = corner;
            while (i < count && (corners[i] - posicao).sqrMagnitude < .01f) i++;
            if (i == count) return false;
            Vector3 delta = corners[i] - posicao;
            float trecho = new Vector3(delta.x, 0f, delta.z).magnitude;
            if (trecho < .24f) return false;
            eixo = new Vector3(delta.x / trecho, 0, delta.z / trecho);
            horizonte = Mathf.Min(trecho, Mathf.Clamp(velocidade * 1.25f, 1.80f, 2.75f));
            inicio = posicao;
            ritmo = velocidade;
            obstaculo = float.PositiveInfinity;
            for (int j = 0; j < observadores.Count; j++)
            {
                CostaCitizenObserver o = observadores[j];
                if (o.OnFoot) ConsiderarPassagem(o.Feet, default, o.Radius + .65f);
            }
            return true;
        }

        internal void ConsiderarPassagem(Vector3 vizinho, Vector3 movimento, float margem = .95f)
        {
            Vector3 v = vizinho - inicio;
            if (Mathf.Abs(v.y) > 1.35f || v.sqrMagnitude > 20.25f) return;
            float frente = v.x * eixo.x + v.z * eixo.z;
            if (!(frente > .02f)) return;
            float lado = v.x * eixo.z - v.z * eixo.x;
            // Prever cruzamentos breves sem ignorar quem já está parado no caminho.
            float previsto = lado + (movimento.x * eixo.z - movimento.z * eixo.x) * .32f;
            float paralelo = movimento.x * eixo.x + movimento.z * eixo.z;
            // Não ultrapassar uma fila que já anda no mesmo ritmo.
            if (paralelo >= ritmo - .05f && frente > margem) return;
            float alcance = frente + paralelo * .32f;
            if (frente > horizonte && alcance > horizonte) return;
            if (Mathf.Abs(lado) >= margem && (Mathf.Abs(previsto) >= margem || alcance <= 0f)) return;
            float peso = frente + Mathf.Abs(lado) * .35f;
            if (peso >= obstaculo) return;
            obstaculo = peso;
            // Dois pedestres frente a frente adotam a própria direita. Se
            // já há deslocamento lateral, continuar pelo lado com maior folga.
            float sinal = lado > .08f ? -1f : 1f;
            float margemLivre = Mathf.Max(0f, margem - Mathf.Abs(lado));
            anguloDePassagem = sinal * Mathf.Clamp(18f + 62f * margemLivre / Mathf.Max(.55f, frente), 20f, 83f);
        }

        // A ocupação entre cidadãos é decidida pelo mundo depois do passo. Ao
        // recusar um avanço, o cursor também tem de voltar, não apenas o corpo.
        internal int Cursor => corner;
        internal void RecusarPasso(int anterior)
        {
            corner = Math.Max(0, Math.Min(anterior, corner));
            preferencia = -preferencia;
            reverFluxo = anguloDePassagem = 0;
        }

        // Se um alvo livre está numa ilha de navegação desconectada, a próxima
        // consulta experimenta outro anel primeiro, sem multiplicar CalculatePath.
        internal static int OrdemDaAmostra(int tentativa, int falhas) =>
            (tentativa + Math.Max(0, falhas) % 13) % 13;

        internal bool Plan(Vector3 from, Vector3 target, Transform own = null)
        {
            Clear();
            NavMeshPath query = consultas.caminho;
            if (!Finite(from) || !Finite(target) || !NaMalhaDePartida(from, out NavMeshHit start) ||
                !NavMesh.SamplePosition(target, out NavMeshHit end, 1.6f, NavMesh.AllAreas) ||
                !Finite(end.position) ||
                Mathf.Abs(end.position.y - target.y) > .55f ||
                !Free(end.position, own) ||
                !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, query) ||
                query.status != NavMeshPathStatus.PathComplete)
                return false;
            count = query.GetCornersNonAlloc(corners);
            // O teto antigo rejeitava até caminhos completos com exatamente 48
            // pontos. Crescer só para quem precisa. Em rotas excepcionais seguir
            // um prefixo e recalcular do ponto alcançado, nunca pular ao destino.
            while (count >= corners.Length && corners.Length < MaxCorners)
            {
                corners = new Vector3[corners.Length * 2];
                count = query.GetCornersNonAlloc(corners);
            }
            if (count <= 0) { Clear(); return false; }
            if (count >= MaxCorners) count = MaxCorners - 1;
            for (int i = 0; i < count; i++)
                if (!Finite(corners[i])) { Clear(); return false; }
            Destination = end.position;
            corner = 0;
            return true;
        }

        internal static bool NaMalhaDePartida(Vector3 origem) => NaMalhaDePartida(origem, out _);

        private static bool NaMalhaDePartida(Vector3 origem, out NavMeshHit piso) =>
            NavMesh.SamplePosition(origem, out piso, .8f, NavMesh.AllAreas) &&
            Finite(piso.position) && (piso.position - origem).sqrMagnitude <= .12f * .12f;

        internal bool CorredorDeRetornoLivre(Vector3 origem, Vector3 destino, Transform own,
            CostaCitizenVisibility observadores, CostaTraffic transito)
        {
            // O destino veio de Sample, mas isso não prova que o trajeto é
            // livre. Sweep não deve ser usado para escapar de uma sobreposição.
            if (NavMesh.Raycast(origem, destino, out _, NavMesh.AllAreas) ||
                observadores.Blocks(origem, destino, Radius + .12f, 1.8f) ||
                transito?.ShouldWaitForTraffic(origem, destino, Radius) == true || !Free(origem, own))
                return false;
            Vector3 delta = destino - origem;
            float comprimento = delta.magnitude;
            return Sweep(origem, delta / comprimento, comprimento, own);
        }

        internal bool Sample(Vector3 target, Transform own, out Vector3 point)
        {
            point = default;
            if (!Finite(target) || !NavMesh.SamplePosition(target, out NavMeshHit sample, 1.3f, NavMesh.AllAreas) ||
                !Finite(sample.position) || Mathf.Abs(sample.position.y - target.y) > .6f || !Free(sample.position, own)) return false;
            point = sample.position;
            return true;
        }

        internal bool Free(Vector3 point, Transform own)
        {
            Collider[] overlaps = consultas.contatos;
            int found = Physics.OverlapCapsuleNonAlloc(point + Vector3.up * .41f,
                point + Vector3.up * 1.43f, Radius, overlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (found == 0) return true;
            bool livre = found < overlaps.Length;
            for (int i = 0; livre && i < found; i++)
                if (overlaps[i] != null && (own == null || !overlaps[i].transform.IsChildOf(own))) livre = false;
            // Não prolongue a vida das referências de uma região já descarregada.
            Array.Clear(overlaps, 0, Math.Min(found, overlaps.Length));
            return livre;
        }

        internal bool Step(ref Vector3 position, float travel, Transform own, bool physical,
            CostaCitizenVisibility observers, CostaTraffic traffic, out bool waitingTraffic)
        {
            waitingTraffic = false;
            if (!HasPath || !Finite(position) || !(travel > 0f) || !float.IsFinite(travel)) return false;
            Vector3 before = position;
            // O orçamento é por tick, inclusive para o cidadão distante que acumulou tempo.
            int desvios = 0;
            for (int step = 0; step < 16 && travel > .001f && corner < count; step++)
            {
                Vector3 delta = corners[corner] - position;
                if (delta.sqrMagnitude < .10f * .10f) { corner++; continue; }
                float length = delta.magnitude;
                Vector3 direction = delta / length;
                float distance = Mathf.Min(.18f, Mathf.Min(travel, length));
                // Mesmo filtro de chão, semáforo, fluxo, jogadores e cápsula
                // abaixo. Não conservar desvio que já perdeu o sentido numa curva.
                if (physical && Cedendo && direction.x * eixo.x + direction.z * eixo.z > .72f)
                {
                    if (traffic?.ShouldWaitForTraffic(position, position + direction * distance, Radius) == true)
                    {
                        waitingTraffic = true;
                        break;
                    }
                    direction = Quaternion.Euler(0f, anguloDePassagem, 0f) * direction;
                }
                if (!TentarPasso(position, direction, distance, own, physical, observers, traffic,
                        out Vector3 next, out waitingTraffic, out float percorrido))
                {
                    // Um sinal ou pessoa na faixa não autoriza contornar pela pista.
                    if (waitingTraffic || !physical || desvios >= 4) break;
                    bool livre = false;
                    int ladoPreferido = preferencia;
                    for (int turn = 0; turn < 4 && desvios < 4; ++turn)
                    {
                        desvios++;
                        int lado = (turn & 1) == 0 ? ladoPreferido : -ladoPreferido;
                        // Manter o lado escolhido enquanto a passagem estiver fechada.
                        float angle = (turn < 2 ? 38f : 88f) * lado;
                        Vector3 lateral = Quaternion.Euler(0f, angle, 0f) * direction;
                        if (!TentarPasso(position, lateral, distance, own, true, observers, traffic,
                            out next, out _, out percorrido)) continue;
                        preferencia = lado;
                        livre = true;
                        break;
                    }
                    if (!livre) break;
                }
                // TentarPasso já mediu o segmento aceito para a cápsula.
                travel -= Mathf.Max(distance, percorrido);
                position = next;
            }
            return (position - before).sqrMagnitude > .000001f;
        }

        private bool TentarPasso(Vector3 origem, Vector3 direcao, float distancia, Transform corpo,
            bool fisico, CostaCitizenVisibility observadores, CostaTraffic transito,
            out Vector3 destino, out bool esperar, out float percorrido)
        {
            destino = origem;
            esperar = false;
            percorrido = 0f;
            Vector3 alvo = origem + direcao * distancia;
            if (NavMesh.Raycast(origem, alvo, out _, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(alvo, out NavMeshHit amostra, .24f, NavMesh.AllAreas) ||
                !Finite(amostra.position)) return false;
            Vector3 correcao = amostra.position - alvo;
            if (Mathf.Abs(correcao.y) > .20f || correcao.x*correcao.x + correcao.z*correcao.z > .035f*.035f)
                return false;
            destino = amostra.position;
            if (!fisico)
            {
                percorrido = (destino - origem).magnitude;
                return true;
            }
            // A cápsula e a visão do trânsito seguem o segmento efetivamente
            // amostrado no piso, inclusive nas rampas e em desvios laterais.
            if (transito?.ShouldWaitForTraffic(origem, destino, Radius) == true ||
                observadores.Blocks(origem, destino, Radius + .12f, 1.8f))
            {
                esperar = true;
                return false;
            }
            Vector3 trecho = destino - origem;
            percorrido = trecho.magnitude;
            return percorrido > .0001f && Sweep(origem, trecho / percorrido, percorrido, corpo) && Free(destino, corpo);
        }

        private bool Sweep(Vector3 position, Vector3 direction, float distance, Transform own)
        {
            RaycastHit[] hits = consultas.impactos;
            int found = Physics.CapsuleCastNonAlloc(position + Vector3.up * .41f,
                position + Vector3.up * 1.43f, Radius, direction, hits, distance + .035f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (found >= hits.Length) return false;
            for (int i = 0; i < found; i++)
            {
                Collider colisor = hits[i].collider;
                if (colisor != null && (own == null || !colisor.transform.IsChildOf(own))) return false;
            }
            return true;
        }

        internal static bool Covered(Vector3 point) => Physics.Raycast(point + Vector3.up * 1.7f,
            Vector3.up, 5.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }
}
