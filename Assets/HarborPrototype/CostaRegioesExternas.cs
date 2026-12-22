using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CostaLivre
{
    // Dados puros: o worker não retém a cena, Transform, Camera, Mesh ou referências a atores.
    // Uma região lógica pode ter vários setores; cada setor contém até 4 × 4 células de 24 m.
    internal sealed class CostaRegioesExternas
    {
        internal const float Celula = 24f, Lado = 4 * Celula, Retencao = 2.5f;
        internal const int MinimoAssincrono = 32;
        internal static int SetorDe(float eixo) => (int)Math.Floor(eixo / Lado);

        internal readonly struct Vista
        {
            internal readonly float X, Z, FuturoX, FuturoZ, Alcance;
            private readonly bool temPrevisao;

            internal Vista(float x, float z, float futuroX, float futuroZ, float alcance)
            {
                bool futuroFinito=float.IsFinite(futuroX)&&float.IsFinite(futuroZ);
                if (!futuroFinito) { futuroX=x; futuroZ=z; }
                (X, Z, FuturoX, FuturoZ, Alcance) = (x, z, futuroX, futuroZ, alcance);
                temPrevisao=futuroFinito && (futuroX!=x || futuroZ!=z);
            }

            internal bool Igual(Vista outra) => X == outra.X && Z == outra.Z &&
                FuturoX == outra.FuturoX && FuturoZ == outra.FuturoZ && Alcance == outra.Alcance;

            internal bool Quer(float x, float z, float raio, bool residente)
            {
                float limite = Alcance + raio + (residente ? 64f : 32f);
                float dx = x - X, dz = z - Z;
                float atual2 = dx * dx + dz * dz, limite2 = limite * limite;
                // Uma previsão inválida nunca descarta uma peça que a câmera
                // atual vê. Em repouso a segunda distância seria idêntica.
                if (atual2 <= limite2) return true;
                if (!temPrevisao || float.IsNaN(atual2)) return false;
                float fx = x - FuturoX, fz = z - FuturoZ;
                return fx * fx + fz * fz <= limite2;
            }

            internal float DistanciaAtual2(float x, float z)
            {
                float dx = x - X, dz = z - Z;
                return dx*dx + dz*dz;
            }

            internal bool Imediata(float x, float z, float raio)
                => DistanciaAtual2(x, z) <= (raio + 65f) * (raio + 65f);

            internal float Prioridade(float x, float z) =>
                CostaOrcamentoExterior.Prioridade(x - X, z - Z, FuturoX - X, FuturoZ - Z);
        }

        internal readonly struct Janela
        {
            private readonly Vista a, b;
            private readonly bool dupla;
            internal Janela(Vista a, Vista b, bool dupla) => (this.a, this.b, this.dupla) = (a, b, dupla);
            internal bool Igual(Janela outra) => dupla == outra.dupla && a.Igual(outra.a) &&
                (!dupla || b.Igual(outra.b));
            internal bool Quer(float x, float z, float raio, bool residente) =>
                a.Quer(x, z, raio, residente) || dupla && b.Quer(x, z, raio, residente);
            internal bool Imediata(float x, float z, float raio) =>
                a.Imediata(x, z, raio) || dupla && b.Imediata(x, z, raio);
            internal float DistanciaAtual2(float x, float z) =>
                dupla ? Math.Min(a.DistanciaAtual2(x, z), b.DistanciaAtual2(x, z)) : a.DistanciaAtual2(x, z);
            internal float Prioridade(float x, float z) =>
                dupla ? Math.Min(a.Prioridade(x, z), b.Prioridade(x, z)) : a.Prioridade(x, z);
        }

        private sealed class Setor
        {
            internal readonly float X, Z;
            internal float Raio;
            internal int Inicio, Fim;
            internal Setor(int x, int z) => (X, Z) = ((x + .5f) * Lado, (z + .5f) * Lado);
        }

        private Dictionary<(int Cidade, int X, int Z), int> enderecos = new();
        private readonly List<Setor> setores = new();
        private readonly (int Id, float X, float Z, float Raio, long Bytes)[] pecas;
        private readonly int[] local;
        private readonly List<int> ocupacao = new();
        private int total;
        private readonly float[] usos;
        private List<int> lotesEmRepouso;
        private float ultimoRepouso;
        private long revisao;
        internal int Quantidade => setores.Count;

        internal CostaRegioesExternas(int capacidade)
        {
            usos = new float[capacidade];
            pecas = new (int, float, float, float, long)[capacidade];
            local = new int[capacidade];
        }

        internal void Adicionar(int cidade, float x, float z, float raio, long bytes)
        {
            if (enderecos == null) throw new InvalidOperationException("Índice regional já está em uso.");
            int cx = SetorDe(x), cz = SetorDe(z);
            if (!enderecos.TryGetValue((cidade, cx, cz), out int i))
            {
                i = setores.Count;
                enderecos.Add((cidade, cx, cz), i);
                setores.Add(new Setor(cx, cz));
                ocupacao.Add(0);
            }
            Setor s = setores[i];
            float dx = s.X - x, dz = s.Z - z;
            s.Raio = Math.Max(s.Raio, MathF.Sqrt(dx*dx + dz*dz) + raio + .01f);
            s.Fim++; // Contagem até fechar o índice.
            pecas[total] = (total, x, z, raio, bytes);
            usos[total] = float.NegativeInfinity;
            local[total++] = i;
        }

        // O índice é montado uma vez. Conserve os IDs originais em vez de
        // reter um dicionário e uma lista que dobra de tamanho em cada setor.
        // Distribuição linear no próprio vetor: Fim é a próxima vaga do setor.
        private void Selar()
        {
            if (enderecos == null) return;
            enderecos = null;
            int inicio = 0;
            foreach (Setor s in setores)
            {
                s.Inicio = inicio;
                inicio += s.Fim;
                s.Fim = s.Inicio;
            }
            // Empreste a tabela de localização para preservar a ordem de cadastro
            // dentro de cada setor. Depois da permutação, restaure setor por ID.
            for (int id = 0; id < total; id++)
                local[id] = setores[local[id]].Fim++;
            for (int i = 0; i < total; i++)
            {
                int destino;
                while ((destino = local[pecas[i].Id]) != i)
                    (pecas[i], pecas[destino]) = (pecas[destino], pecas[i]);
            }
            for (int i = 0; i < setores.Count; i++)
            {
                Setor s = setores[i];
                for (int j = s.Inicio; j < s.Fim; j++) local[pecas[j].Id] = i;
            }
        }

        internal void Montou(int id, float agora)
        {
            AplicarRepouso();
            revisao++;
            if (float.IsNegativeInfinity(usos[id])) ocupacao[local[id]]++;
            usos[id] = agora;
        }

        internal void Soltou(int id)
        {
            AplicarRepouso();
            revisao++;
            if (!float.IsNegativeInfinity(usos[id])) ocupacao[local[id]]--;
            usos[id] = float.NegativeInfinity;
        }

        // Apenas a thread principal escreve a residência. Enquanto a janela é
        // idêntica basta guardar uma data para o conjunto, sem percorrer todos
        // os lotes a cada 160 ms. Aplique antes de mudar a residência, copiar
        // outra fotografia para o worker ou reutilizar a lista do plano.
        private void Tocar(List<int> lotes, float hora)
        {
            foreach (int id in lotes)
                if (!float.IsNegativeInfinity(usos[id]))
                    usos[id] = Math.Max(usos[id], hora);
        }

        private void AplicarRepouso()
        {
            if (lotesEmRepouso == null) return;
            Tocar(lotesEmRepouso, ultimoRepouso);
            lotesEmRepouso = null;
        }

        private void AdiarRepouso(List<int> lotes, float hora)
        {
            if (lotesEmRepouso != lotes) AplicarRepouso();
            lotesEmRepouso = lotes;
            ultimoRepouso = hora;
        }

        internal sealed class Plano
        {
            private static readonly Comparison<(int Id, float Chave)> Ordem =
                (p, q) => p.Chave != q.Chave ? p.Chave.CompareTo(q.Chave) : p.Id.CompareTo(q.Id);
            private readonly List<(int Id, float Chave)> entrada = new(), saida = new();
            private readonly List<int> manter = new();
            private float[] usos;
            private int[] ocupacao;
            private CostaRegioesExternas grade;
            private Janela janela;
            private float agora;
            private long saldo;
            private bool estrito;
            private volatile bool cancelado;
            private Task tarefa;
            private readonly Action calcular;
            private long revisao;
            private float retiradaPendente;
            private bool reutilizavel;
            internal Plano() => calcular = Calcular;
            internal Exception Falha { get; private set; }
            internal bool Pronto => tarefa == null || tarefa.IsCompleted;
            internal int Entradas => entrada.Count;
            internal int Saidas => saida.Count;
            internal int SetoresVisitados { get; private set; }
            internal int EspiarEntrada() => entrada[0].Id;
            internal int ProximaEntrada() => CostaOrcamentoExterior.Retirar(entrada, Ordem).Id;
            internal int ProximaSaida() => CostaOrcamentoExterior.Retirar(saida, Ordem).Id;
            internal void Cancelar() => cancelado = true;

            internal void Iniciar(CostaRegioesExternas indice, Janela visao, float hora, long disponivel,
                bool limiteEstrito = false)
            {
                if (!Pronto) throw new InvalidOperationException("Plano regional ainda em processamento.");
                reutilizavel = false;
                if (grade != indice) grade?.AplicarRepouso();
                indice.AplicarRepouso();
                grade = indice;
                revisao = grade.revisao;
                grade.Selar();
                janela = visao;
                agora = hora;
                saldo = disponivel;
                estrito = limiteEstrito;
                cancelado = false;
                Falha = null;
                entrada.Clear();
                saida.Clear();
                manter.Clear();
                // Dois buffers reutilizados. O índice é imutável; residência é uma fotografia privada.
                int n = grade.total;
                if (usos == null || usos.Length < n) usos = new float[n];
                if (ocupacao == null || ocupacao.Length < grade.Quantidade) ocupacao = new int[grade.Quantidade];
                Array.Copy(grade.usos, usos, n);
                grade.ocupacao.CopyTo(ocupacao);
                tarefa = null;
                if (n < MinimoAssincrono) Calcular();
                else
                {
                    try { tarefa = Task.Run(calcular); }
                    catch (NotSupportedException) { Calcular(); }
                }
            }

            // Só após IsCompleted. Descarte silencioso de resultados antigos ao trocar de cena.
            internal bool Confirmar(CostaRegioesExternas atual, Plano seguinte = null)
            {
                if (!Pronto || cancelado || grade == null || grade != atual || Falha != null) return false;
                reutilizavel = entrada.Count == 0 && saida.Count == 0;
                grade.Tocar(manter, agora);
                // A fila visível continua neste plano, mas a fotografia já não
                // é lida após o término do worker. Transfira os dois vetores ao
                // plano livre; Iniciar sempre os preenche antes de usá-los.
                if (seguinte != null && seguinte.Pronto && seguinte.usos == null)
                {
                    seguinte.usos = usos;
                    seguinte.ocupacao = ocupacao;
                    usos = null;
                    ocupacao = null;
                }
                return true;
            }

            // Câmeras em repouso: não copie toda a cidade nem crie uma Task para uma
            // janela idêntica e já resolvida. Atualize o último uso inclusive quando
            // o jogador fica parado por minutos; não suprima despejos por carência.
            internal bool Reaproveitar(CostaRegioesExternas indice, Janela visao, float hora,
                long disponivel, bool limiteEstrito)
            {
                if (!reutilizavel || cancelado || grade != indice || revisao != indice.revisao ||
                    saldo != disponivel || estrito != limiteEstrito || !janela.Igual(visao) ||
                    !float.IsFinite(hora) || hora < agora || hora - retiradaPendente >= Retencao)
                    return false;
                agora = hora;
                grade.AdiarRepouso(manter, hora);
                return true;
            }

            private void Calcular()
            {
                try
                {
                    SetoresVisitados = 0;
                    retiradaPendente = float.PositiveInfinity;
                    bool recuperar = estrito && saldo < 0;
                    var pecas = grade.pecas;
                    var setores = grade.setores;
                    for (int i = 0; i < setores.Count; i++)
                    {
                        if (cancelado) return;
                        Setor s = setores[i];
                        bool emAlcance = janela.Quer(s.X, s.Z, s.Raio, true);
                        if (!emAlcance && ocupacao[i] == 0) continue;
                        SetoresVisitados++;
                        // A esfera do setor engloba todos os lotes, inclusive
                        // em tela dividida. Fora das duas margens resta só a
                        // carência; na emergência ainda ordene pela distância.
                        if (!emAlcance && !recuperar && float.IsFinite(s.Raio) && !janela.Imediata(s.X, s.Z, s.Raio))
                        {
                            for (int k = s.Inicio; k < s.Fim; k++)
                            {
                                int id = pecas[k].Id;
                                float uso = usos[id];
                                if (float.IsNegativeInfinity(uso)) continue;
                                if (agora - uso >= Retencao) saida.Add((id, uso));
                                else retiradaPendente = Math.Min(retiradaPendente, uso);
                            }
                            continue;
                        }
                        for (int k = s.Inicio; k < s.Fim; k++)
                        {
                            var p = pecas[k];
                            float uso = usos[p.Id];
                            if (!float.IsNegativeInfinity(uso))
                            {
                                // Emergência: só os detalhes visuais entram na fila, os mais distantes
                                // de ambas as câmeras primeiro, sem a carência normal de 2,5 s.
                                if (recuperar) saida.Add((p.Id, -janela.DistanciaAtual2(p.X, p.Z)));
                                else if (janela.Imediata(p.X, p.Z, p.Raio) ||
                                    saldo >= 0 && janela.Quer(p.X, p.Z, p.Raio, true)) manter.Add(p.Id);
                                else if (agora - uso >= Retencao) saida.Add((p.Id, uso));
                                else retiradaPendente = Math.Min(retiradaPendente, uso);
                            }
                            else if ((!estrito || p.Bytes <= saldo) && janela.Quer(p.X, p.Z, p.Raio, false))
                            {
                                bool perto = janela.Imediata(p.X, p.Z, p.Raio);
                                if (CostaOrcamentoExterior.PodeMontar(p.Bytes, saldo, perto, estrito))
                                    entrada.Add((p.Id, janela.Prioridade(p.X, p.Z) - (perto ? 1_000_000f : 0f)));
                            }
                        }
                    }
                    CostaOrcamentoExterior.Preparar(entrada, Ordem);
                    CostaOrcamentoExterior.Preparar(saida, Ordem);
                }
                catch (Exception erro) { Falha = erro; }
            }
        }
    }
}
