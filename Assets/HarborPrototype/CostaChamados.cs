using System;

namespace CostaLivre
{
    internal sealed class CostaChamados
    {
        internal enum Tipo { Entrega, Resgate, Perseguicao, Investigacao, Corrida, Protecao, Estacionamento, TrilhaDaMare }
        internal enum Resposta { Nenhuma, ConsumiuAcao, MudouEtapa, Pagamento, Falhou }
        internal enum Vaga { Aproximar, Alinhar, Frear, Ocupada, Manter }
        internal enum Visada { Aproximar, Enquadrar, Desobstruir, Manter }
        internal const double TempoDeVisada = 1.60;
        internal Visada PosicaoDaVisada { get; private set; }
        internal const float VelocidadeNaVaga = .38f;
        internal const double TempoNaVaga = 1.25;
        internal Vaga PosicaoNaVaga { get; private set; }
        private double estabilidade;
        internal Tipo Trabalho { get; private set; }
        internal int Etapa { get; private set; }
        internal bool Ativo { get; private set; }
        internal bool Pagar { get; private set; }
        internal float Segundos { get; private set; }
        internal float RotaMovel { get; private set; }
        internal float Protegido { get; private set; }
        internal bool Perigo => Trabalho == Tipo.Protecao && Ativo && !Pagar && RotaMovel is > .34f and < .43f;
        internal bool Volante => Trabalho is Tipo.Resgate or Tipo.Perseguicao or Tipo.Corrida or Tipo.Estacionamento;
        internal bool Movel => Trabalho is Tipo.Perseguicao or Tipo.Protecao;
        internal int TotalDePontos => Trabalho is Tipo.Corrida or Tipo.Investigacao ? 3 : 2;
        internal bool Negativo { get; private set; }
        private float manter;

        internal bool IniciarNegativo()
        {
            if (Ativo) return false;
            Iniciar(Tipo.Perseguicao, CostaUltimoNegativo.Metros);
            Negativo = true;
            Segundos = 20f;
            return true;
        }

        internal Resposta SeguirNegativo(float dt, bool piloto, bool naCola, bool viaLivre, bool outraProva = false)
        {
            if (!Ativo || !Negativo) return Resposta.Nenhuma;
            if (Pagar) return Resposta.Pagamento;
            if (outraProva || !piloto || !float.IsFinite(dt))
            {
                Cancelar();
                return Resposta.Falhou;
            }
            if (dt <= 0f) return Resposta.Nenhuma;
            Segundos = Math.Max(0, Segundos - dt);
            if (Segundos <= 0f)
            {
                Cancelar();
                return Resposta.Falhou;
            }
            dt = Math.Clamp(dt,0,.25f);
            if (!viaLivre) { manter = 0; return Resposta.Nenhuma; }
            RotaMovel = Math.Min(1f, RotaMovel + dt/12f);
            if (RotaMovel >= 1f) { Cancelar(); return Resposta.Falhou; }
            manter = naCola ? manter + dt : 0f;
            if (Etapa == 0 && manter >= .85f)
            {
                Etapa = 1;
                manter = 0;
                return Resposta.MudouEtapa;
            }
            // A segunda captura é na avenida de volta, não na reta inicial.
            if (Etapa == 1 && RotaMovel < .44f) manter = 0;
            return Etapa == 1 && manter >= 2f ? Concluir() : Resposta.Nenhuma;
        }

        internal static int Proximo(int anterior, uint semente, int deslocamento) =>
            (Math.Max(0, anterior + 1) + (int)(semente % 5) + deslocamento) % 6;

        internal void Iniciar(Tipo tipo, float metros)
        {
            Negativo = false;
            Trabalho = tipo;
            Ativo = true;
            Pagar = false;
            Etapa = 0;
            manter = RotaMovel = 0;
            estabilidade = 0;
            PosicaoNaVaga = Vaga.Aproximar;
            PosicaoDaVisada = Visada.Aproximar;
            Protegido = 1;
            Segundos = tipo switch
            {
                Tipo.Perseguicao => Math.Clamp(32f + metros * .12f, 40f, 65f),
                Tipo.Corrida => Math.Clamp(20f + metros * .32f, 33f, 72f),
                Tipo.Estacionamento => 50f,
                Tipo.TrilhaDaMare => 55f,
                _ => Math.Clamp(54f + metros * .50f, 70f, 135f)
            };
        }

        internal Resposta Passar(float dt, float distancia, bool mesmoMotorista, float velocidade, bool usar,
            bool alinhadoNaVaga = false, bool vagaOcupada = false)
        {
            if (!Ativo || Negativo || Trabalho == Tipo.TrilhaDaMare || !float.IsFinite(dt) ||
                !float.IsFinite(distancia) || !float.IsFinite(velocidade))
                return Resposta.Nenhuma;
            if (Pagar) return Resposta.Pagamento;
            float tempoDoQuadro = Trabalho == Tipo.Estacionamento ? Math.Max(0, dt) : Math.Clamp(dt, 0, .25f);
            dt = Math.Clamp(dt, 0, .25f);
            Segundos = Math.Max(0, Segundos - tempoDoQuadro);
            if (Segundos == 0) { Cancelar(); return Resposta.Falhou; }
            if (Trabalho == Tipo.Estacionamento)
            {
                if (!mesmoMotorista) { Cancelar(); return Resposta.Falhou; }
                if (dt == 0f) return Resposta.Nenhuma;
                PosicaoNaVaga = distancia > 4.2f ? Vaga.Aproximar : !alinhadoNaVaga ? Vaga.Alinhar :
                    Math.Abs(velocidade) > VelocidadeNaVaga ? Vaga.Frear :
                    vagaOcupada ? Vaga.Ocupada : Vaga.Manter;
                if (PosicaoNaVaga != Vaga.Manter)
                {
                    estabilidade = 0;
                    return Resposta.Nenhuma;
                }
                estabilidade += dt;
                if (estabilidade + .00001 < TempoNaVaga) return Resposta.Nenhuma;
                estabilidade = 0;
                if (++Etapa == TotalDePontos) return Concluir();
                PosicaoNaVaga = Vaga.Aproximar;
                return Resposta.MudouEtapa;
            }
            if (Trabalho == Tipo.Perseguicao)
            {
                RotaMovel = Math.Clamp(RotaMovel + dt / 24f, 0, 1);
                manter = mesmoMotorista && distancia <= 9 && velocidade <= 15 ? manter + dt : Math.Max(0, manter - dt * 1.5f);
                if (manter >= 2.1f) return Concluir();
                if (RotaMovel >= 1) { Cancelar(); return Resposta.Falhou; }
                return Resposta.Nenhuma;
            }
            if (Trabalho == Tipo.Protecao)
            {
                if (Perigo)
                {
                    if (distancia <= 4.2f && usar) { RotaMovel = .44f; return Resposta.ConsumiuAcao; }
                    Protegido -= dt / (distancia < 7f ? 17f : 7f);
                }
                else if (distancia <= 6.5f) RotaMovel = Math.Clamp(RotaMovel + dt / 32f, 0, 1);
                else if (distancia > 15f) Protegido -= dt / 21f;
                if (Protegido <= 0) { Cancelar(); return Resposta.Falhou; }
                return RotaMovel >= 1 ? Concluir() : Resposta.Nenhuma;
            }
            if (distancia > (Trabalho == Tipo.Corrida ? 6f : 3.5f)) return Resposta.Nenhuma;
            if (Volante && (!mesmoMotorista || Trabalho != Tipo.Corrida && velocidade > 1.8f))
                return Resposta.Nenhuma;
            if (Trabalho != Tipo.Corrida && !usar) return Resposta.Nenhuma;
            if (++Etapa == TotalDePontos) return Concluir();
            return Resposta.MudouEtapa;
        }

        internal static bool Enquadrado(float x, float y, float profundidade) => float.IsFinite(profundidade) &&
            profundidade > .12f && x is >= .36f and <= .64f && y is >= .33f and <= .67f;

        internal bool VaiValidarVisada(float dt) =>
            estabilidade + Math.Clamp(dt, 0f, .25f) + .00001 >= TempoDeVisada;

        internal Resposta Observar(float dt, bool aPe, bool naEstacao, bool enquadrado, bool visivel)
        {
            if (!Ativo || Trabalho != Tipo.TrilhaDaMare || !float.IsFinite(dt) || dt <= 0f)
                return Resposta.Nenhuma;
            if (Pagar) return Resposta.Pagamento;
            Segundos = Math.Max(0f, Segundos-dt);
            if (Segundos == 0f || !aPe) { Cancelar(); return Resposta.Falhou; }
            PosicaoDaVisada = !naEstacao ? Visada.Aproximar : !enquadrado ? Visada.Enquadrar :
                !visivel ? Visada.Desobstruir : Visada.Manter;
            if (PosicaoDaVisada != Visada.Manter)
            {
                estabilidade = 0;
                return Resposta.Nenhuma;
            }
            // Um quadro longo pode consumir o prazo, mas não concluir uma observação.
            estabilidade += Math.Clamp(dt, 0f, .25f);
            if (estabilidade + .00001 < TempoDeVisada)
                return Resposta.Nenhuma;
            estabilidade = 0;
            if (++Etapa == TotalDePontos) return Concluir();
            PosicaoDaVisada = Visada.Aproximar;
            return Resposta.MudouEtapa;
        }

        internal bool VaiValidarVaga(float dt) => estabilidade + Math.Clamp(dt, 0f, .25f) + .00001 >= TempoNaVaga;

        // Faixas externas autoradas no eixo X. Projeta as quatro quinas da
        // carroceria no retângulo e aceita a mesma manobra de frente ou de ré.
        internal static bool CabeNaVaga(float x, float altura, float z, float rumoX, float rumoZ,
            float meiaLargura, float meioComprimento)
        {
            if (!float.IsFinite(x) || !float.IsFinite(altura) || !float.IsFinite(z) ||
                !float.IsFinite(rumoX) || !float.IsFinite(rumoZ) || !float.IsFinite(meiaLargura) ||
                !float.IsFinite(meioComprimento) || meiaLargura <= 0f || meioComprimento <= 0f ||
                Math.Abs(altura) > .24f) return false;
            float cos = Math.Abs(rumoX), sen = Math.Abs(rumoZ);
            if (sen > .208f || cos * cos + sen * sen is < .98f or > 1.02f) return false;
            const float faixa = .075f;
            return Math.Abs(x) + cos * meioComprimento + sen * meiaLargura <=
                    CostaLugares.Posto.ComprimentoVagaExterna * .5f - faixa &&
                Math.Abs(z) + sen * meioComprimento + cos * meiaLargura <=
                    CostaLugares.Posto.LarguraVagaExterna * .5f - faixa;
        }

        private Resposta Concluir()
        {
            Pagar = true;
            return Resposta.Pagamento;
        }

        internal int Premio(int distancia) => Math.Clamp(160 + distancia * 2 + (int)Trabalho * 18 + (int)Segundos, 180, 800);
        internal bool ConfirmarPagamento<T>(int premio, T conta, Func<T, int, bool> gravar)
        {
            if (!Ativo || !Pagar || premio <= 0 || gravar == null || !gravar(conta, premio)) return false;
            Cancelar();
            return true;
        }

        internal void Cancelar() { Ativo = Pagar = Negativo = false; }
    }

    // Uma única ambulância e uma fila curta por simulação local. Não reter
    // objetos Unity aqui: uma troca de cena/autoridade descarta a fila inteira.
    internal sealed class CostaCentralResgate
    {
        internal const int Capacidade = 4;
        internal struct Pedido
        {
            internal float X, Y, Z;
            internal bool Ferido;
            internal double Aberto, Expira, Rever;
            internal int Tentativas, Reenvios;

            internal bool MesmoLocal(float x, float y, float z)
            {
                float dx = x - X, dz = z - Z;
                return Math.Abs(y - Y) <= 1.8f && dx * dx + dz * dz <= 64f;
            }
        }

        private readonly Pedido[] fila = new Pedido[Capacidade];
        internal int Total { get; private set; }

        internal void Limpar() => Total = 0;

        private void Tirar(int i)
        {
            for (int j = i + 1; j < Total; j++) fila[j - 1] = fila[j];
            Total--;
        }

        private void Expirar(double agora)
        {
            for (int i = Total - 1; i >= 0; i--)
                if (agora >= fila[i].Expira) Tirar(i);
        }

        internal bool Solicitar(double agora, float x, float y, float z, bool ferido)
        {
            if (!double.IsFinite(agora) || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z))
                return false;
            Expirar(agora);
            int dispensavel = -1;
            for (int i = 0; i < Total; i++)
            {
                ref Pedido p = ref fila[i];
                if (!p.Ferido) dispensavel = i;
                if (!p.MesmoLocal(x, y, z)) continue;
                // Um relato mais grave atualiza o ponto, mas cópias não
                // prorrogam o prazo nem furam o intervalo entre tentativas.
                if (ferido && !p.Ferido)
                {
                    p.Ferido = true;
                    p.X = x; p.Y = y; p.Z = z;
                    p.Expira = agora + 105d;
                    p.Rever = agora;
                }
                return true;
            }
            if (Total == Capacidade)
            {
                if (!ferido || dispensavel < 0) return false;
                Tirar(dispensavel);
            }
            fila[Total++] = new Pedido { X = x, Y = y, Z = z, Ferido = ferido,
                Aberto = agora, Expira = agora + (ferido ? 105d : 35d), Rever = agora };
            return true;
        }

        internal int Selecionar(double agora, out Pedido pedido)
        {
            pedido = default;
            if (!double.IsFinite(agora)) return -1;
            Expirar(agora);
            int melhor = -1;
            for (int i = 0; i < Total; i++)
            {
                Pedido p = fila[i];
                if (p.Rever > agora || melhor >= 0 && (!p.Ferido || pedido.Ferido)) continue;
                melhor = i;
                pedido = p;
                if (p.Ferido) break;
            }
            return melhor;
        }

        internal void Resultado(int i, bool enviado, double agora)
        {
            if ((uint)i >= (uint)Total) return;
            if (enviado) Tirar(i);
            else
            {
                ref Pedido p = ref fila[i];
                p.Rever = agora + Math.Min(6, 2 + p.Tentativas++);
            }
        }

        internal bool Recolocar(double agora, Pedido pedido)
        {
            if (!pedido.Ferido || !double.IsFinite(agora) || agora >= pedido.Expira || pedido.Reenvios >= 1)
                return false;
            Expirar(agora);
            for (int i = 0; i < Total; i++)
                if (fila[i].MesmoLocal(pedido.X, pedido.Y, pedido.Z)) return false;
            if (!Solicitar(agora, pedido.X, pedido.Y, pedido.Z, true)) return false;
            // Uma segunda saída não renova o prazo original do pedido.
            pedido.Tentativas++;
            pedido.Reenvios++;
            pedido.Rever = agora + 2d;
            fila[Total - 1] = pedido;
            return true;
        }

        // Se a viatura parou junto ao último nó, tente outra saída dirigida,
        // sem perder o percurso atual enquanto não existir um substituto.
        internal static int Desviar(CostaCaminhoViario rede, int[] nos, int quantidade,
            int passo, int destino, int[] reserva)
        {
            if (rede == null || nos == null || reserva == null || ReferenceEquals(nos, reserva) ||
                quantidade > nos.Length || passo < 1 || passo >= quantidade ||
                reserva.Length < rede.Total || nos.Length < rede.Total) return 0;
            int a = nos[passo - 1], b = nos[passo];
            int n = rede.Buscar(a, destino, reserva, a, b);
            if (n < 2 || reserva[1] == b || reserva[n - 1] != destino) return 0;
            Array.Copy(reserva, nos, n);
            return n;
        }
    }

    // Relógio do serviço, não do render. Ocupar a rua por poucos instantes
    // não dispara buscas. Incidentes longos não repetem consultas por quadro.
    internal struct CostaRelogioResgate
    {
        private double desde, rever;
        private bool parado;
        internal bool Tentar(double agora, bool restrito)
        {
            if (!parado)
            {
                desde = agora;
                parado = true;
            }
            if (agora < rever || agora - desde < 2.25d) return false;
            rever = agora + (restrito ? 5d : 3d);
            return true;
        }
        internal void Avancou() => parado = false;
    }
}
