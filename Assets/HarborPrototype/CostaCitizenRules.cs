using System;

namespace CostaLivre
{
    // Regras sem Unity: compartilhadas pela simulação e pelos testes isolados.
    internal enum CostaCitizenSimulationMode { Solo, Host, Replica, Disabled }
    internal enum CostaCitizenActivity
    {
        Home, GoingToWork, Working, GoingToLeisure, Leisure, ReturningHome,
        SeekingShelter, Sheltered, Fleeing, WaitingTraffic, Yielding,
        CallingPolice, Surrendered, Injured, Dead, WaitingPath
    }
    internal enum CostaCitizenVital { Alive, Injured, Launched, Dead }
    internal enum CostaCitizenGoal { Home, Work, Leisure, Shelter, Escape }

    // O compromisso pertence ao cidadão, não à vaga visual; não entra no protocolo.
    // O anfitrião publica o deslocamento e a atividade já existentes.
    internal enum CostaPeriodo { Casa, Ida, Expediente, Intervalo, Saida, Passeio, Praca }

    internal readonly struct CostaCompromisso
    {
        internal readonly CostaPeriodo Periodo;
        internal CostaCompromisso(CostaPeriodo periodo) => Periodo = periodo;
        internal CostaCitizenGoal Meta => Periodo switch
        {
            CostaPeriodo.Casa => CostaCitizenGoal.Home,
            CostaPeriodo.Ida or CostaPeriodo.Expediente => CostaCitizenGoal.Work,
            _ => CostaCitizenGoal.Leisure
        };

        internal float Ritmo => Periodo switch
        {
            CostaPeriodo.Ida => 1.13f, CostaPeriodo.Intervalo => 1.08f,
            CostaPeriodo.Passeio => .86f, CostaPeriodo.Praca => .93f, _ => 1f
        };

        internal double Permanencia(int id, int visita)
        {
            uint variacao = CostaCitizenRules.Hash(unchecked(id * 163 + visita)) % 8u;
            return (Periodo switch
            {
                CostaPeriodo.Praca => 23d, CostaPeriodo.Passeio => 7d,
                CostaPeriodo.Intervalo => 14d, CostaPeriodo.Saida => 18d, _ => 11d
            }) + variacao;
        }
    }

    // A chuva residual não faz o cidadão alternar de destino a cada
    // leitura. Se não houver teto alcançável, retomar o compromisso em
    // vez de consumir o orçamento de caminhos em um endereço inválido.
    internal struct CostaReacaoAoTempo
    {
        private double secoEm, tentarEm;
        private bool abrigo;

        internal CostaCitizenGoal Decidir(CostaCompromisso turno, double agora,
            float chuva, bool exposto, bool perigo, int falhasDeAbrigo, int bloqueiosDeAbrigo = 0)
        {
            if (!CostaCitizenRules.Finite(chuva)) chuva = 0f;
            if (chuva >= .42f && exposto) abrigo = true;
            if (abrigo && chuva >= .30f) secoEm = agora + 3d;
            if (agora >= secoEm)
            {
                abrigo = false;
                // Uma tentativa perdida na chuva anterior não vale para a
                // próxima pancada, depois que a margem seca realmente passou.
                if (chuva < .30f) tentarEm = 0;
            }
            // Um caminho calculável também pode ficar bloqueado por colisões.
            // Espera na faixa não entra nos bloqueios de percurso.
            if (abrigo && (falhasDeAbrigo >= 3 || bloqueiosDeAbrigo >= 3) && agora >= tentarEm)
                tentarEm = agora + 34d;
            if (perigo) return CostaCitizenGoal.Escape;
            return abrigo && agora >= tentarEm ? CostaCitizenGoal.Shelter : turno.Meta;
        }
    }

    [Serializable]
    internal struct CostaCitizenSnapshot
    {
        public int id, generation;
        public float x, y, z, yaw, pitch, roll, speed, health;
        public CostaCitizenVital vital;
        public CostaCitizenActivity activity;
        public int surrender;
    }

    [Serializable]
    internal sealed class CostaCitizenFrame
    {
        public int schema = 1;
        public int epoch, sequence;
        public double time;
        public CostaCitizenSnapshot[] citizens;

        // Só a captura do host reutiliza este objeto. O snapshot é
        // serializado sincronamente para bytes antes da próxima captura.
        internal static CostaCitizenFrame PrepararCaptura(CostaCitizenFrame anterior,
            int epoca,int sequencia,double agora,int quantidade)
        {
            if(quantidade<0||quantidade>CostaCitizenRules.MaxVisible)throw new ArgumentOutOfRangeException(nameof(quantidade));
            var f=anterior??new CostaCitizenFrame();
            f.schema=1;f.epoch=epoca;f.sequence=sequencia;f.time=agora;
            if(f.citizens?.Length!=quantidade)
                f.citizens=quantidade==0?Array.Empty<CostaCitizenSnapshot>():new CostaCitizenSnapshot[quantidade];
            return f;
        }
    }

    internal static class CostaCitizenRules
    {
        // Posições anteriores continuam disponíveis à colisão; só uma
        // amostra confirmada pode autorizar um corpo a desaparecer.
        internal struct ProvaDaVisibilidade
        {
            internal bool Atual { get; private set; }
            internal void Confirmar(int quantidade)=>Atual=quantidade>0;
            internal void Invalidar()=>Atual=false;
        }

        internal const int MaxVisible = 32, HostCapacity = 16, MaxIdentities = 64, MaxObservers = 16;

        internal static bool EventoAcessivel(bool solo, bool ativo, bool recebido, float distancia2) =>
            solo && ativo && !recebido && Finite(distancia2) && distancia2 >= 0f && distancia2 <= 2.8f * 2.8f;

        internal static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        internal static bool Finite(double n) => !double.IsNaN(n) && !double.IsInfinity(n);
        internal static float Hour(float hour) => Finite(hour) ? (hour % 24f + 24f) % 24f : 8f;
        internal static int GenerationAfter(int generation) => generation >= int.MaxValue ? 1 : Math.Max(1, generation + 1);
        internal static bool GenerationIsNewer(int candidate, int current)
        {
            if (candidate <= 0) return false;
            if (current <= 0) return true;
            if (candidate == current) return false;
            const int halfCycle = int.MaxValue / 2;
            long distance = candidate > current
                ? candidate - (long)current
                : candidate + (long)int.MaxValue - current;
            return distance <= halfCycle;
        }

        internal static uint Hash(int id)
        {
            uint x = unchecked((uint)id * 747796405u + 2891336453u);
            x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u;
            return (x >> 22) ^ x;
        }

        internal static bool InWindow(float hour, float start, float end)
        {
            hour = Hour(hour); start = Hour(start); end = Hour(end);
            return start == end || (start < end ? hour >= start && hour < end : hour >= start || hour < end);
        }

        internal static CostaCompromisso Compromisso(int id, float hour, bool nightShift, bool weekend)
        {
            uint perfil = Hash(id);
            float bias = (perfil % 5) * .16f;
            // Há plantonistas no sábado/domingo. Na folga, o turno noturno
            // dorme pela manhã e a praça só entra no roteiro após o almoço.
            if (weekend && (perfil / 5u) % 3u != 0u)
            {
                float sair = (nightShift ? 14f : 8.5f) + bias;
                float almoco = (nightShift ? 17f : 11.5f) + bias;
                float volta = (nightShift ? 20.5f : 17.8f) + bias;
                if (InWindow(hour, sair, almoco)) return new(CostaPeriodo.Passeio);
                if (InWindow(hour, almoco, almoco + 1.5f)) return new(CostaPeriodo.Intervalo);
                if (InWindow(hour, almoco + 1.5f, volta)) return new(CostaPeriodo.Praca);
                return new(CostaPeriodo.Casa);
            }

            float start = (nightShift ? 17.6f : 7.2f) + bias;
            float end = (nightShift ? 1.6f : 16.2f) + bias;
            float lunch = (nightShift ? 21f : 12f) + bias;
            if (InWindow(hour, lunch, lunch + .65f)) return new(CostaPeriodo.Intervalo);
            if (InWindow(hour, start - .8f, start)) return new(CostaPeriodo.Ida);
            if (InWindow(hour, start, end)) return new(CostaPeriodo.Expediente);
            if (InWindow(hour, end, end + 3.2f)) return new(CostaPeriodo.Saida);
            return new(CostaPeriodo.Casa);
        }

        internal static CostaCitizenGoal ScheduledGoal(int id, float hour, bool nightShift)
            => Compromisso(id, hour, nightShift, false).Meta;

        internal static CostaCitizenGoal Goal(int id, float hour, bool nightShift,
            float rain, bool exposed, bool danger)
        {
            return new CostaReacaoAoTempo().Decidir(Compromisso(id, hour, nightShift, false), 0,
                rain, exposed, danger, 0);
        }

        // Frente/lado no referencial horizontal do carro. A marcha a ré
        // inverte a área observada, não a calçada mais próxima. Afastar-se
        // lateralmente, em vez de correr à frente do veículo na mesma pista.
        internal static int LadoDeSaida(int id, float velocidade, float frente, float lado, float altura)
        {
            if (!Finite(velocidade) || !Finite(frente) || !Finite(lado) || !Finite(altura) ||
                Math.Abs(altura) > 1.7f || Math.Abs(lado) > 3.2f) return 0;
            if (velocidade < 0f) frente = -frente;
            if ((velocidade < 0f ? -velocidade < 4.8f : velocidade < 11f) ||
                frente < 1f || frente > Math.Min(18f, Math.Abs(velocidade) * .8f)) return 0;
            return Math.Abs(lado) < .05f ? ((id & 1) == 0 ? 1 : -1) : lado > 0f ? 1 : -1;
        }

        internal static bool Weekend(double clock, double dayLength)
        {
            if (!Finite(clock) || !Finite(dayLength) || clock < 0 || dayLength <= 0) return false;
            // A semana da sessão começa na sexta; todos os cidadãos usam o mesmo relógio.
            double day = Math.Floor(clock / dayLength) % 7;
            return day is 1 or 2;
        }

        internal static int PopulationBudget(int capacity, int baseline, float hour, float pressure, bool weekend, bool rain)
        {
            if (capacity < 1) return 0;
            baseline = Math.Max(1, Math.Min(capacity, baseline));
            float h = Hour(hour);
            int headroom = capacity - baseline;
            int extra = (int)Math.Round(headroom * Math.Max(0f, Math.Min(1f, 1f - pressure * 1.4f)));
            int target = baseline + extra + (weekend && !rain ? 2 : 0);
            if (rain) target -= Math.Max(1, baseline / 5);
            if (h < 6) target -= Math.Max(2, baseline / 4);
            return Math.Max(1, Math.Min(!rain && pressure < .65f ? capacity : baseline, target));
        }

        internal static int LimitarCidade(int target, int capacity, int region, float hour, float rain, bool busy)
        {
            if (capacity <= 0) return 0;
            int ajuste = region == 3 ? -3 : region == 2 ? 2 : region == 0 ? 1 : 0;
            if (InWindow(hour, 7f, 9f) || InWindow(hour, 16.5f, 19f)) ajuste += 2;
            if (Finite(rain) && rain >= .55f) ajuste -= 2;
            if (busy) ajuste += 1;
            return Math.Clamp(Math.Clamp(target, 1, capacity) + ajuste, 1, capacity);
        }

        internal static int LimiteDeEventos(int configurado, bool compacto, float pressao)
            => Math.Clamp(configurado, 0, compacto || pressao >= .65f ? 1 : 2);

        internal static float IntervaloDeTrafego(float squareDistance, float pressure, bool constrained)
        {
            if (!Finite(squareDistance) || squareDistance < 42f * 42f) return 0f;
            if (squareDistance < 70f * 70f) return pressure > .5f ? .14f : .10f;
            return constrained || pressure > .37f ? .20f : .16f;
        }

        // Mantém o passo integrado de cada carro, mas tira os primeiros
        // passos distantes do mesmo quadro quando todo o bairro muda de LOD.
        // O dono da entidade controla sua visibilidade. Atualizar o
        // GameObject só quando o valor realmente muda, inclusive no reset.
        // O alvo angular fica constante entre quadros da rede, enquanto a
        // interpolação continua em todos os frames de apresentação.
        // Comparação por componentes, não o operador aproximado de Quaternion.
        // Uma rotação nova nunca herda Euler do último cidadão da vaga.
        internal struct OrientacaoPublicada
        {
            private float x,y,z,w;
            private bool definida;
            internal bool Mudou(float qx,float qy,float qz,float qw)
            {
                if(definida&&x==qx&&y==qy&&z==qz&&w==qw)return false;
                x=qx;y=qy;z=qz;w=qw;definida=true;
                return true;
            }
        }

        internal struct AngulosReplica
        {
            private float pitch, yaw, roll;
            private bool valido;
            internal bool Mudou(float p, float y, float r)
            {
                if (valido && pitch == p && yaw == y && roll == r) return false;
                pitch = p; yaw = y; roll = r;
                valido = true;
                return true;
            }
        }

        // A identidade (carro/NPC) é estável. Um poste em pé, porém,
        // pode ganhar Rigidbody ao cair. O estado físico nunca é cacheado.
        internal readonly struct ClassificacaoDeCobertura
        {
            private readonly bool identidadeMovel;
            internal ClassificacaoDeCobertura(bool identidadeMovel) => this.identidadeMovel=identidadeMovel;
            internal bool MovelAgora(bool temCorpo) => temCorpo || identidadeMovel;
        }

        internal struct ExibicaoLocal
        {
            internal bool Ativa { get; private set; }
            internal void ObservarInicial(bool ativa) => Ativa = ativa;
            internal bool Mudar(bool ativa)
            {
                if (Ativa == ativa) return false;
                Ativa = ativa;
                return true;
            }
        }

        internal struct RitmoDoTrafego
        {
            private float credito;
            private bool distante, avancou;

            internal float Passo(int indice, float intervalo, float delta)
            {
                if (!(delta > 0f) || !Finite(delta)) return 0f;
                if (!(intervalo > 0f) || !Finite(intervalo))
                {
                    this = default;
                    return delta; // em primeiro plano, mesma frequência da simulação
                }
                if (!distante)
                {
                    distante = true;
                    avancou = false;
                    credito = 0f;
                }
                credito = Math.Min(.22f, credito + delta);
                int fase = (indice & 7) + 1;
                float limiar = avancou ? intervalo : intervalo * (.25f + .75f * fase / 8f);
                if (credito + .000001f < limiar) return 0f;
                float passo = credito;
                credito = 0f;
                avancou = true;
                return passo;
            }
        }

        internal static float FatorDePreco(int region, float hour, float rain, bool eventNearby, int category)
        {
            float fator = 1f + (region == 2 ? .04f : region == 1 ? -.03f : region == 0 ? .02f : 0f);
            if (InWindow(hour, 11.5f, 14.5f) || InWindow(hour, 17f, 20.5f))
                fator += category == 0 ? .07f : .03f;
            if (eventNearby) fator += category == 0 ? .04f : .025f;
            if (Finite(rain) && rain >= .55f) fator += category == 1 ? .07f : -.035f;
            return Math.Clamp(fator, .90f, 1.14f);
        }

        // 0 continua se estiver longe, 1 recua, 2 mantém distância e observa.
        internal static int WitnessResponse(int id, float distanceSquared)
            => distanceSquared <= 6f * 6f ? 1 : (int)(Hash(id) % 5u) switch { 0 => 0, 1 => 2, _ => 1 };

        // Após validar o domínio 1..64, o bit 0 representa o morador 1 e o 63 o 64.
        // A máscara pertence ao lote, não à sessão ou à geração do corpo.
        // O catálogo solo tem mais perfis que o protocolo de rede.
        // Validar o ID antes de indexar o histórico fixo da réplica.
        internal static bool GeracaoDaReplicaValida(int id,int geracao,ReadOnlySpan<int> anteriores)
        {
            if(id<1||id>MaxIdentities||id>=anteriores.Length||geracao<=0)return false;
            return geracao==anteriores[id]||GenerationIsNewer(geracao,anteriores[id]);
        }

        internal static bool RegistrarIdValidado(ref ulong vistos, int id)
        {
            ulong bit = 1UL << (id - 1);
            if ((vistos & bit) != 0) return false;
            vistos |= bit;
            return true;
        }

        internal static bool Valid(CostaCitizenFrame frame)
        {
            if (frame == null || frame.schema != 1 || frame.epoch <= 0 || frame.sequence < 0 ||
                !Finite(frame.time) || frame.time < 0 || frame.citizens == null || frame.citizens.Length > MaxVisible)
                return false;
            ulong vistos = 0;
            for (int i = 0; i < frame.citizens.Length; i++)
            {
                CostaCitizenSnapshot c = frame.citizens[i];
                if (c.id < 1 || c.id > MaxIdentities || c.generation <= 0 ||
                    !Finite(c.x) || !Finite(c.y) || !Finite(c.z) || !Finite(c.yaw) ||
                    !Finite(c.pitch) || !Finite(c.roll) || !Finite(c.speed) || !Finite(c.health) ||
                    c.x < -512 || c.x > 512 || c.z < -256 || c.z > 1200 || c.y < -256 || c.y > 100 ||
                    c.speed < 0 || c.speed > 40 || c.health < 0 || c.health > 55 ||
                    c.vital < CostaCitizenVital.Alive || c.vital > CostaCitizenVital.Dead ||
                    c.activity < CostaCitizenActivity.Home || c.activity > CostaCitizenActivity.WaitingPath ||
                    c.surrender < 0 || c.surrender > 4 ||
                    (c.vital == CostaCitizenVital.Dead && c.health != 0) ||
                    (c.health == 0 && c.vital != CostaCitizenVital.Dead && c.vital != CostaCitizenVital.Launched))
                    return false;
                if (!RegistrarIdValidado(ref vistos, c.id)) return false;
            }
            return true;
        }

        internal static float ProjecaoDeCarro(float velocidade, bool cedendoAoPedestre)
            => velocidade < .15f ? (cedendoAoPedestre ? 0f : 2.4f) : Math.Max(4f, velocidade * 1.4f);

        // Se um ponto entra no corredor, sua distância à origem não excede
        // comprimento + raio. A folga só amplia a triagem, nunca o teste final;
        // cobre arredondamento de rotação e soma nas coordenadas da cidade.
        internal static float LimiteDaSonda2(float comprimento, float raio)
        {
            float limite = comprimento + Math.Abs(raio) + .02f;
            return limite * limite;
        }

        internal static bool ForaDaSonda(float px, float pz, float ax, float az, float limite2)
        {
            float dx = px - ax, dz = pz - az;
            return dx * dx + dz * dz > limite2;
        }

        internal static float SegmentDistanceSquared(float px, float pz, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az;
            float length = dx * dx + dz * dz;
            return DistanciaAoTrecho2(px - ax, pz - az, dx, dz, length);
        }

        internal readonly struct FaixaDaSonda
        {
            private readonly float dx, dz, comprimento2, raio2, minX, minZ, maxX, maxZ;

            internal FaixaDaSonda(float dx, float dz, float raio)
            {
                this.dx = dx;
                this.dz = dz;
                comprimento2 = dx * dx + dz * dz;
                raio2 = raio * raio;
                // Margem conservadora na triagem; a distância exata e o limite
                // estrito continuam decidindo o contato na borda/cantos.
                float margem = raio * 1.01f;
                minX = Math.Min(0f, dx) - margem;
                minZ = Math.Min(0f, dz) - margem;
                maxX = Math.Max(0f, dx) + margem;
                maxZ = Math.Max(0f, dz) + margem;
            }

            internal bool PodeAlcancar(float x, float z) =>
                !(x < minX || x > maxX || z < minZ || z > maxZ);

            internal bool Dentro(float x, float z) =>
                PodeAlcancar(x, z) && DistanciaAoTrecho2(x, z, dx, dz, comprimento2) < raio2;
        }

        // Ponto relativo à origem. Em consultas de vários pedestres, reutilize
        // o mesmo trecho e seu comprimento ao quadrado, sem inverter o divisor.
        internal static float DistanciaAoTrecho2(float px, float pz, float dx, float dz, float comprimento2)
        {
            float t = comprimento2 > .000001f ? (px * dx + pz * dz) / comprimento2 : 0;
            t = Math.Max(0, Math.Min(1, t));
            dx = px - t * dx; dz = pz - t * dz;
            return dx * dx + dz * dz;
        }
    }

    internal sealed class CostaCitizenLife
    {
        internal float Maximum { get; private set; }
        internal float Health { get; private set; }
        internal bool Dead { get; private set; }
        internal bool Alive => !Dead && Health > 0;

        internal CostaCitizenLife(float maximum) => Reset(maximum);

        internal void Reset(float maximum)
        {
            Maximum = CostaCitizenRules.Finite(maximum) ? Math.Max(1, Math.Min(200, maximum)) : 60;
            Health = Maximum;
            Dead = false;
        }

        internal void SetMaximum(float maximum)
        {
            if (!CostaCitizenRules.Finite(maximum)) return;
            Maximum = Math.Max(1, Math.Min(200, maximum));
            Health = Math.Min(Health, Maximum);
        }

        internal void SetHealth(float health)
        {
            if (!Dead && CostaCitizenRules.Finite(health)) Health = Math.Max(0, Math.Min(Maximum, health));
        }

        internal bool Damage(float damage)
        {
            if (Dead || !CostaCitizenRules.Finite(damage) || damage <= 0) return false;
            Health = Math.Max(0, Health - damage);
            return true;
        }

        internal bool Kill()
        {
            if (Dead) return false;
            Health = 0;
            Dead = true;
            return true;
        }

        // Apenas o receptor de snapshot usa isto; nunca dispara recompensa/callback.
        internal void Read(float health, bool dead)
        {
            Health = health;
            Dead = dead;
        }
    }

    internal interface ICostaVizinhos
    {
        bool Disponivel(int vaga, double agora);
        bool AoAlcance(int a, int b, int outro);
        bool UltimaDupla(int a, int b);
        bool SemParede(int a, int b);
    }

    // Uma roda por rodada. A fila só guarda a disponibilidade desta consulta:
    // a memória do último par pertence ao morador, nunca ao corpo do pool.
    internal sealed class CostaRodaDeConversa
    {
        private readonly sbyte[] aptos;
        private int inicio;

        internal CostaRodaDeConversa(int vagas) => aptos = new sbyte[vagas];
        internal void Reiniciar() => inicio = 0;

        private int Vaga(int ordem)
        {
            int vaga = inicio + ordem;
            return vaga >= aptos.Length ? vaga - aptos.Length : vaga;
        }

        // Adiar as consultas de estado e distância ao jogador até que exista
        // um vizinho próximo. Não refazer a mesma consulta para cada dupla.
        private bool Disponivel(ICostaVizinhos mundo, int vaga, double agora)
        {
            if (aptos[vaga] == 0) aptos[vaga] = mundo.Disponivel(vaga, agora) ? (sbyte)1 : (sbyte)-1;
            return aptos[vaga] > 0;
        }

        internal bool Formar(ICostaVizinhos mundo, double agora, bool permitirTrio, out int a, out int b, out int c)
        {
            Array.Clear(aptos, 0, aptos.Length);
            for (int ordem = 0; ordem + 1 < aptos.Length; ordem++)
            {
                a = Vaga(ordem);
                if (!Disponivel(mundo, a, agora)) continue;
                b = Parceiro(mundo, agora, ordem, -1);
                if (b < 0) continue;
                c = permitirTrio ? Parceiro(mundo, agora, ordem, b) : -1;
                inicio = a + 1 == aptos.Length ? 0 : a + 1;
                return true;
            }
            a = b = c = -1;
            return false;
        }

        private int Parceiro(ICostaVizinhos mundo, double agora, int ordem, int outro)
        {
            int a = Vaga(ordem), reserva = -1;
            for (int i = ordem + 1; i < aptos.Length; i++)
            {
                int b = Vaga(i);
                if (b == outro || aptos[b] < 0 || !mundo.AoAlcance(a, b, outro) ||
                    !Disponivel(mundo, b, agora)) continue;
                bool repetido = mundo.UltimaDupla(a, b);
                if (repetido && reserva >= 0) continue;
                if (!mundo.SemParede(a, b)) continue;
                if (!repetido) return b;
                // Se não houver alternativa, não deixar a dupla isolada muda.
                reserva = b;
            }
            return reserva;
        }
    }

    internal static class CostaRetornoDePedestre
    {
        internal static bool Perto(float dx, float dy, float dz) =>
            Math.Abs(dy) <= .24f && dx * dx + dy * dy + dz * dz is > .12f * .12f and <= 1.3f * 1.3f;

        // Fora da malha, tentamos a projeção direta antes do anel. Em
        // bloqueio sobre a malha não oferecemos a mesma origem como solução.
        internal static int ProximaSonda(ref int cursor, bool foraDaMalha)
        {
            int total = foraDaMalha ? 5 : 4;
            int indice = cursor % total;
            cursor = (indice + 1) % total;
            return indice + (foraDaMalha ? 0 : 1);
        }
    }

    // O replanejamento interrompe o relógio de Progress, não a sequência
    // de bloqueios. Medir a saída do primeiro local, nunca o tamanho do passo
    // por quadro nem a soma de pequenas oscilações no mesmo lugar.
    internal struct CostaBloqueiosDePercurso
    {
        private float origemX, origemZ;
        private int falhas;
        internal int Falhas => falhas;

        internal int Atualizar(float x, float z, bool bloqueado)
        {
            if (falhas != 0)
            {
                float dx = x - origemX, dz = z - origemZ;
                if (dx * dx + dz * dz >= CostaCitizenProgress.AvancoMinimo2)
                    falhas = 0;
            }
            if (!bloqueado) return falhas;
            if (falhas == 0) { origemX = x; origemZ = z; }
            if (falhas < 3) falhas++;
            return falhas;
        }
    }

    internal struct CostaCitizenProgress
    {
        internal const float AvancoMinimo2 = .35f * .35f;
        private double at;
        private float x, z;
        private int attempts;
        internal int Attempts => attempts;

        internal int Tick(double now, float px, float pz, bool shouldMove)
        {
            if (!shouldMove || at == 0 || now < at - 2)
            {
                at = now + 2;
                x = px; z = pz; attempts = 0;
                return 0;
            }
            if (now < at) return 0;
            at = now + 2;
            float dx = px - x, dz = pz - z;
            x = px; z = pz;
            attempts = dx * dx + dz * dz >= AvancoMinimo2 ? 0 : Math.Min(3, attempts + 1);
            return attempts;
        }
    }
}
