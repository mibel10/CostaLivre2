using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaTraffic
    {
        private sealed class Viagem
        {
            internal int[] Nos;
            internal int Final, Passo, N, RotaFinal;
            internal double TentarEm;
        }

        private Vector3[] cruzamentos;
        private CostaCaminhoViario rede;
        private Viagem[] viagens;
        private int[] consulta;
        private int[] terminais;
        private int noHospital;
        private float[] cruzamentosX, cruzamentosZ;
        private bool[] circuitosInterditados, saidasDoDesvio;
        private CostaCaminhoViario.Interdicao desvioVivo;
        private double proximoDesvioVivo;
        private double proximaViagem;
        private const int PontosPorLaco = 4;

        private void MontarRedeViaria()
        {
            var pt = new List<Vector3>();
            foreach (Vector3[] via in LocalRoutes)
                pt.AddRange(via);

            // A rodovia cruza o eixo das três cidades. Duas faixas dirigidas,
            // com conectores apenas na abertura real da avenida transversal.
            float[] cortes = { 120.75f, 168f, 200f, 262.75f, 267.25f, 330f, 430f, 492.75f,
                497.25f, 560f, 656f, 718.75f, 723.25f, 777f };
            foreach (float z in cortes)
            {
                pt.Add(new Vector3(CostaCity.HighwayX + 2.25f, 0f, z));
                pt.Add(new Vector3(CostaCity.HighwayX - 2.25f, 0f, z));
            }
            noHospital = pt.Count;
            pt.Add(new Vector3(15.75f, 0f, CostaInteriorPlan.Hospital.Entry.z));
            cruzamentos = pt.ToArray();
            cruzamentosX = new float[cruzamentos.Length];
            cruzamentosZ = new float[cruzamentos.Length];
            for (int i = 0; i < cruzamentos.Length; i++)
            {
                cruzamentosX[i] = cruzamentos[i].x;
                cruzamentosZ[i] = cruzamentos[i].z;
            }
            circuitosInterditados = new bool[LocalRoutes.Length];
            saidasDoDesvio = new bool[cruzamentos.Length];
            rede = new CostaCaminhoViario(cruzamentos.Length);
            int baseRodovia = LocalRoutes.Length * PontosPorLaco;
            for (int r = 0; r < LocalRoutes.Length; r++)
                for (int n = 0; n < PontosPorLaco; n++)
                    Liga(r * PontosPorLaco + n, r * PontosPorLaco + (n + 1) % PontosPorLaco);
            for (int i = 0; i < cortes.Length - 1; i++)
            {
                Liga(baseRodovia + i * 2, baseRodovia + (i + 1) * 2);
                Liga(baseRodovia + (i + 1) * 2 + 1, baseRodovia + i * 2 + 1);
            }
            // Retornos dentro das áreas urbanas, não no meio do trecho entre bairros.
            for (int i = 0; i < cortes.Length; i++)
                if (i is 0 or 3 or 4 or 7 or 8 or 11 or 12 or 13)
                {
                    Liga(baseRodovia + i * 2, baseRodovia + i * 2 + 1, 9f);
                    Liga(baseRodovia + i * 2 + 1, baseRodovia + i * 2, 9f);
                }
            // Conecta os circuitos que dividem o mesmo cruzamento de Santa Luz.
            int locais = (Routes.Length + 2) * PontosPorLaco;
            for (int a = 0; a < locais; a++)
                for (int b = 0; b < locais; b++)
                    if (a / PontosPorLaco != b / PontosPorLaco &&
                        (cruzamentos[a] - cruzamentos[b]).sqrMagnitude <= 6.5f * 6.5f)
                        Liga(a, b, 3f);
            int orla = RotaDaOrla * PontosPorLaco;
            for (int a = orla; a < orla + PontosPorLaco; a++)
                for (int b = 0; b < locais; b++)
                    if ((cruzamentos[a] - cruzamentos[b]).sqrMagnitude <= 6.5f * 6.5f)
                    {
                        Liga(a, b, 3f);
                        Liga(b, a, 3f);
                    }
            Liga(orla + 3, noHospital);
            Liga(noHospital, orla);
            int avenue = (Routes.Length + 1) * PontosPorLaco;
            Liga(avenue + 2, noHospital);
            Liga(noHospital, avenue + 3);
            // Santa Luz: cantos vizinhos ao eixo de -30 m.
            Liga(1 * PontosPorLaco + 1, baseRodovia, 3f);
            Liga(baseRodovia + 1, 1 * PontosPorLaco + 1, 4f);
            Liga(baseRodovia, 0 * PontosPorLaco + 2, 5f);
            Liga(0 * PontosPorLaco + 2, baseRodovia + 1, 5f);

            terminais = new int[1 + CostaCity.Districts.Length];
            terminais[0] = PontosPorLaco + 2;
            for (int bairro = 0; bairro < CostaCity.Districts.Length; bairro++)
            {
                int oeste = (Routes.Length + 2 + bairro * 2) * PontosPorLaco;
                int leste = oeste + PontosPorLaco;
                int sul = baseRodovia + (3 + bairro * 4) * 2;
                int norte = sul + 2;
                Liga(oeste + 3, sul + 1, 4f);
                Liga(sul + 1, oeste + 3, 5f);
                Liga(oeste + 2, norte + 1, 3f);
                Liga(norte + 1, oeste + 2, 4f);
                Liga(leste, sul, 4f);
                Liga(sul, leste, 5f);
                Liga(leste + 1, norte, 3f);
                Liga(norte, leste + 1, 4f);
                terminais[bairro + 1] = oeste + 2;
            }
            consulta = new int[rede.Total];
            viagens = new Viagem[cars.Length];
            for (int i = 0; i < viagens.Length; i++)
                viagens[i] = new Viagem { Nos = new int[rede.Total] };

            void Liga(int a, int b, float penalidade = 0f)
                => rede.Ligar(a, b, Vector3.Distance(cruzamentos[a], cruzamentos[b]) + penalidade);
        }

        private void AtualizarDesvioVivo(CostaCaminhoViario.Interdicao atual)
        {
            if (atual.Equals(desvioVivo)) return;
            desvioVivo = atual;
            rede.AtualizarInterdicao(atual, cruzamentosX, cruzamentosZ);
            for (int r = 0; r < LocalRoutes.Length; r++)
            {
                int comeco = r * PontosPorLaco;
                circuitosInterditados[r] = false;
                for (int n = 0; n < PontosPorLaco; n++)
                    circuitosInterditados[r] |= rede.Interditado(comeco + n, comeco + (n + 1) % PontosPorLaco);
            }
            proximoDesvioVivo = 0d;
        }

        private void LerDesvioVivo(Vector3 primeiro, Vector3? segundo)
        {
            bool tem = CostaSantaLuzEventos.TentarObterDesvio(primeiro, out Vector3 ponto, out float raio);
            if (!tem && segundo.HasValue)
                tem = CostaSantaLuzEventos.TentarObterDesvio(segundo.Value, out ponto, out raio);
            AtualizarDesvioVivo(tem ? new CostaCaminhoViario.Interdicao(ponto.x, ponto.z, raio) : default);
        }

        // Entra pelo nó real da malha e segue conexões existentes. Não
        // troca de posição, não fixa mídia e não afeta o veículo do jogador.
        private bool TentarDesvioVivo(int slot, Car carro, int inicio)
        {
            if (!desvioVivo.Ativa || simulationTime < proximoDesvioVivo ||
                (carro.position - cruzamentos[inicio]).sqrMagnitude > 1.60f * 1.60f)
                return false;
            proximoDesvioVivo = simulationTime + (constrained || framePressure > .5f ? .48d : .24d);
            Array.Clear(saidasDoDesvio, 0, saidasDoDesvio.Length);
            int atual = localRoute[slot];
            for (int r = 0; r < LocalRoutes.Length; r++)
            {
                // O desvio termina em um circuito íntegro da própria cidade.
                if (r == atual || circuitosInterditados[r] || (r >= Routes.Length + 2 && r != RotaDaOrla))
                    continue;
                for (int n = 0; n < PontosPorLaco; n++) saidasDoDesvio[r * PontosPorLaco + n] = true;
            }
            int nNos = rede.BuscarSaida(inicio, saidasDoDesvio, consulta);
            if (nNos < 2) return false;
            Viagem v = viagens[slot];
            Array.Copy(consulta, v.Nos, nNos);
            v.Final = v.Nos[nNos - 1];
            v.RotaFinal = v.Final / PontosPorLaco;
            v.Passo = 1;
            v.N = nNos;
            v.TentarEm = simulationTime + 6d;
            progress[slot] = default;
            if (carroDaParada == slot) LiberarParada();
            return true;
        }

        private int TrajetoAoHospital(Vector3 onde, float yaw, int[] rota, CostaVehicle veiculo)
        {
            // Limita o acesso por solo válido, sem teleporte ou entrada atravessando
            // parede. A parte longa segue as faixas do grafo e sondas por passo.
            Vector3 frente = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            int escolhido = -1;
            float menor = 32f * 32f;
            for (int i = 0; i < cruzamentos.Length; i++)
            {
                if (i == noHospital) continue;
                Vector3 delta = cruzamentos[i] - onde;
                delta.y = 0f;
                float d = delta.sqrMagnitude;
                if (d >= menor || d > 3f * 3f && Vector3.Dot(delta, frente) < -1f) continue;
                if (d > .6f * .6f && Blocked(veiculo, onde, delta.normalized, Mathf.Sqrt(d) + .4f))
                    continue;
                if (rede.Buscar(i, noHospital, consulta) < 2) continue;
                menor = d;
                escolhido = i;
            }
            return escolhido < 0 ? 0 : rede.Buscar(escolhido, noHospital, rota);
        }

        private void LimparViagem(int slot)
        {
            viagens[slot].N = 0;
            viagens[slot].Passo = 0;
            viagens[slot].TentarEm = simulationTime + 4d + slot % 3;
        }

        private bool TentarViagem(int slot, Car car, int rota, int vertice)
        {
            Viagem v = viagens[slot];
            if (simulationTime < proximaViagem || simulationTime < v.TentarEm ||
                framePressure > .73f || slot % (constrained ? 5 : 3) != 0)
                return false;
            proximaViagem = simulationTime + (constrained ? 4d : 2.2d);
            v.TentarEm = simulationTime + 19d;
            int inicio = rota * PontosPorLaco + vertice;
            if ((cruzamentos[inicio] - car.position).sqrMagnitude > 2f * 2f)
                return false;
            int bairro = rota < Routes.Length + 2 || rota == RotaDaOrla ? 0 : 1 + (rota - Routes.Length - 2) / 2;
            int longe = (bairro + 1 + random.Next(terminais.Length - 1)) % terminais.Length;
            int final = longe == 0 && (slot & 1) == 0 ? RotaDaOrla * PontosPorLaco + 3 : terminais[longe];
            if (desvioVivo.Ativa && circuitosInterditados[final / PontosPorLaco]) return false;
            int n = rede.Buscar(inicio, final, v.Nos, respeitarInterdicao: true);
            if (n < 2) return false;
            v.Final = final;
            v.RotaFinal = final / PontosPorLaco;
            v.Passo = 1;
            v.N = n;
            return true;
        }

        private bool Viajar(int slot, Car carro, float dt, float noite)
        {
            Viagem v = viagens[slot];
            CostaVehicle veiculo = cars[slot];
            float velocidadeAntes = carro.speed;
            int a = v.Nos[v.Passo - 1], b = v.Nos[v.Passo];
            if (desvioVivo.Ativa && simulationTime >= colisaoAte[slot] && rede.Interditado(a, b) &&
                TentarDesvioVivo(slot, carro, a))
            {
                a = v.Nos[v.Passo - 1];
                b = v.Nos[v.Passo];
            }
            Vector3 destino = cruzamentos[b], delta = destino - carro.position;
            delta.y = 0f;
            float restante = delta.magnitude;
            if (restante <= .7f)
            {
                if (++v.Passo >= v.N)
                {
                    ocupacaoDeRota[localRoute[slot]]--;
                    localRoute[slot] = v.RotaFinal;
                    ocupacaoDeRota[v.RotaFinal]++;
                    segment[slot] = v.Final % PontosPorLaco;
                    progress[slot] = default;
                    LimparViagem(slot);
                }
                return false;
            }

            Vector3 rumo = delta / restante;
            float yawIdeal = Yaw(rumo);
            float guinada = Mathf.Abs(Mathf.DeltaAngle(carro.yaw, yawIdeal));
            Vector3 saida = v.Passo + 1 < v.N ? cruzamentos[v.Nos[v.Passo + 1]] :
                LocalRoutes[v.RotaFinal][(v.Final + 1) % PontosPorLaco];
            Vector3 entrada = destino - cruzamentos[a];
            Vector3 eixo = entrada.sqrMagnitude > .01f ? entrada.normalized : rumo;
            float ateCanto = Vector3.Dot(delta, eixo);
            int sinal = SignalAt(destino, localPopulation ? CruzamentosComSinal.Length : EventSites.Length);
            bool vermelho = ReterNaEsquina(slot, destino, eixo, saida, ateCanto, sinal, out float reter);
            float velocidade = Mathf.Lerp(4f, 8.5f, Mathf.Clamp01(restante / 21f));
            velocidade = Mathf.Min(velocidade, CostaFluxoSantaLuz.Velocidade(
                CostaFluxoSantaLuz.Bairro(carro.position.x, carro.position.z), motorHour, chuvaLocal));
            velocidade = Mathf.Min(velocidade, CostaFluxoSantaLuz.LimiteDaInterdicao(desvioVivo,
                carro.position.x, carro.position.z, destino.x, destino.z));
            Vector3 trecho = saida - destino;
            if (trecho.sqrMagnitude > .01f && Vector3.Dot(eixo, trecho.normalized) < .9f)
                velocidade = Mathf.Min(velocidade, CostaFluxoViario.VelocidadeDaCurva(restante, chuvaLocal));
            if (vermelho)
                velocidade = Mathf.Min(velocidade, CostaFluxoViario.ParaReter(ateCanto - reter, chuvaLocal));
            velocidade = Mathf.Min(velocidade, guinada > 35f ? 2.5f : 8.5f);
            float sonda = CostaFluxoViario.DistanciaDaSonda(carro.speed, restante, chuvaLocal);
            float folga = DistanciaDoBloqueio(veiculo, carro.position, rumo, sonda,
                out bool completa, out carro.cedendoAosPedestres);
            float lider = VelocidadeDoLider(slot, rumo, folga, out bool aguardarFila);
            float alvo = completa ? CostaFluxoViario.Seguir(velocidade, folga, lider, chuvaLocal) : 0f;
            if (simulationTime < colisaoAte[slot]) carro.speed = alvo = 0f;
            carro.speed = CostaFluxoViario.Aproximar(carro.speed, alvo, dt, chuvaLocal);
            // O último vértice admite 70 cm de tolerância. Não desloque a
            // linha de retenção se o carro começou este trecho fora do eixo.
            float passo = CostaFluxoViario.Avanco(carro.speed * dt, restante, vermelho,
                reter + (restante - ateCanto));
            float novoRumo = Mathf.MoveTowardsAngle(carro.yaw, yawIdeal, dt * 112f);
            if (passo > .001f && completa && folga > passo + .52f &&
                veiculo.TrajetoLivre(carro.position, carro.position + rumo * passo, Quaternion.Euler(0, carro.yaw, 0),
                    Quaternion.Euler(0, novoRumo, 0)) &&
                Physics.Raycast(carro.position + rumo * passo + Vector3.up, Vector3.down, 1.5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                carro.position += rumo * passo;
                carro.yaw = novoRumo;
                if (vermelho && Vector3.Dot(destino - carro.position, eixo) <= reter + .001f)
                    carro.speed = 0f;
            }
            else carro.speed = 0f;
            bool mudou = veiculo.ApplyNetwork(carro.position, carro.yaw, carro.speed, true);
            veiculo.SetRunningLightsLevel(nivelDeLuzDaFrota);
            veiculo.IluminarFreio(CostaFluxoViario.LuzDeFreio(velocidadeAntes, carro.speed, dt,
                alvo < .35f || vermelho || aguardarFila || carro.cedendoAosPedestres));

            // Inclui rejeição de giro, ausência de piso e sobreposição inicial:
            // nesses casos a sonda pode estar livre mas o carro não avançou.
            bool parado = carro.speed < .4f && !(vermelho && ateCanto <= reter + 1f) &&
                !aguardarFila && simulationTime >= colisaoAte[slot] &&
                !carro.cedendoAosPedestres &&
                !observers.Blocks(carro.position, carro.position + rumo * (sonda + 2.6f), 1.05f, 1.8f);
            int travou = progress[slot].Tick(simulationTime, carro.position.x, carro.position.z, parado);
            if (travou >= 3 && simulationTime >= v.TentarEm &&
                (carro.position - cruzamentos[a]).sqrMagnitude >= 6f * 6f &&
                TryRecover(slot, carro, LocalRoutes[localRoute[slot]]))
            {
                LimparViagem(slot);
                progress[slot] = default;
                return veiculo.ApplyNetwork(carro.position, carro.yaw, carro.speed, true) || mudou;
            }
            if (travou >= 2 && simulationTime >= v.TentarEm &&
                (carro.position - cruzamentos[a]).sqrMagnitude < 6f * 6f)
            {
                v.TentarEm = simulationTime + 5d;
                int n = rede.Buscar(a, v.Final, consulta, a, b, respeitarInterdicao: true);
                if (n >= 2)
                {
                    Array.Copy(consulta, v.Nos, n);
                    v.N = n;
                    v.Passo = 1;
                    progress[slot] = default;
                }
            }
            return mudou;
        }
    }
}
