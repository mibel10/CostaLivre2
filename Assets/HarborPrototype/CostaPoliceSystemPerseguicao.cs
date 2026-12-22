using UnityEngine;

namespace CostaLivre
{
    internal enum EstadoViatura
    {
        Apoio,
        Perseguir,
        Recuperar
    }

    // Leitura imutável por quadro. Online a malha interpolada pode estar
    // atrasada ou fora da zona de interesse do anfitrião: só vale a simulação.
    internal readonly struct AlvoViatura
    {
        internal readonly bool Ativo;
        internal readonly Vector3 Posicao, Frente, Direita;
        internal readonly float Speed;
        internal readonly CostaVehicle Local;

        internal AlvoViatura(Vector3 posicao, Vector3 frente, Vector3 direita, float velocidade,
            CostaVehicle local = null)
        {
            Ativo = true;
            Posicao = posicao;
            Frente = frente;
            Direita = direita;
            Speed = Mathf.Abs(velocidade);
            Local = local;
        }
    }

    internal readonly struct PitEvento
    {
        internal readonly Vector3 Ponto;
        internal readonly float Intensidade;
        internal readonly bool Blindado;
        internal readonly bool Primeiro;

        internal PitEvento(Vector3 ponto, float intensidade, bool blindado, bool primeiro)
        {
            Ponto = ponto;
            Intensidade = intensidade;
            Blindado = blindado;
            Primeiro = primeiro;
        }
    }

    internal sealed partial class CostaPoliceSystem
    {
        private readonly CostaCooldownPit pitCooldown = new CostaCooldownPit();
        private bool primeiroPitUsado;
        private bool temPitPendente;
        private PitEvento pitPendente;
        private Vector3 ultimoPitDir;
        private PitImpulso ultimoPitImpulso;

        internal bool TryConsumirPit(out PitEvento evento)
        {
            if (!temPitPendente)
            {
                evento = default;
                return false;
            }

            evento = pitPendente;
            temPitPendente = false;
            return true;
        }

        private void ResetPerseguicao()
        {
            pitCooldown.Limpar();
            primeiroPitUsado = false;
            temPitPendente = false;
            pitPendente = default;
            ultimoPitDir = default;
            ultimoPitImpulso = default;
        }

        private bool AtualizarPerseguicao(PatrolCar carro, int indice, in AlvoViatura alvo, int nivel, FaseProcura fase,
            float dt, bool tick, float agora, int alvoId)
        {
            // Em busca só vale a última marca da simulação. Nem o destino
            // nem os eventos de contato podem consultar a pose atual.
            if (fase != FaseProcura.Contato || !alvo.Ativo)
            {
                if (carro.Estado != EstadoViatura.Apoio)
                    LimparTrajeto(carro);
                return false;
            }

            carro.Lado = (indice % 2 == 0) ? 1 : -1;

            if (carro.Estado == EstadoViatura.Recuperar)
            {
                if (agora >= carro.RecuperarAte)
                {
                    carro.Estado = EstadoViatura.Perseguir;
                }
                else
                {
                    Vector3 pontoRecuo = alvo.Posicao - alvo.Frente * 4f;
                    float velRecuo = CostaPerseguicaoRegras.VelocidadePerseguicao(nivel, alvo.Speed) * 0.5f;
                    MoverEmPerseguicao(carro, indice, pontoRecuo, velRecuo, dt);
                    return true;
                }
            }

            if (carro.Estado == EstadoViatura.Apoio)
            {
                carro.Estado = EstadoViatura.Perseguir;
                carro.TemDestino = false;
                carro.Manobra = default;
            }

            Vector3 destino = alvo.Posicao - alvo.Frente * 1.5f + alvo.Direita * (carro.Lado * 2.0f);
            float velAlvo = CostaPerseguicaoRegras.VelocidadePerseguicao(nivel, alvo.Speed);
            MoverEmPerseguicao(carro, indice, destino, velAlvo, dt);

            if (tick && carro.Manobra.Acao == AcaoDeManobra.Livre && carro.Speed > 0f)
            {
                Vector3 frenteCarro = carro.Root.position + carro.Root.forward * 2.2f;
                Vector3 rel = frenteCarro - alvo.Posicao;
                float lateral = Vector3.Dot(rel, alvo.Direita);
                float avanco = Vector3.Dot(rel, alvo.Frente);
                float angulo = Vector3.Angle(carro.Root.forward, alvo.Frente);

                if (CostaPerseguicaoRegras.JanelaDePit(lateral, avanco, angulo, alvo.Speed)
                    && pitCooldown.Pode(indice, alvoId, agora))
                {
                    int ladoImpulso = Mathf.Abs(lateral) > .15f ? (lateral > 0f ? -1 : 1) : -carro.Lado;
                    PitImpulso imp = CostaPerseguicaoRegras.CalcularPit(alvo.Speed, carro.Speed, ladoImpulso, carro.Blindado);
                    Vector3 dirLateral = alvo.Direita * ladoImpulso;
                    alvo.Local?.ReceberPit(dirLateral, imp);

                    pitCooldown.Registrar(indice, alvoId, agora);
                    bool primeiro = !primeiroPitUsado;
                    primeiroPitUsado = true;
                    pitPendente = new PitEvento(alvo.Posicao, Mathf.Clamp01(Mathf.Abs(imp.Giro) / 320f),
                        carro.Blindado, primeiro);
                    ultimoPitDir = dirLateral;
                    ultimoPitImpulso = imp;
                    temPitPendente = true;
                    carro.Estado = EstadoViatura.Recuperar;
                    carro.RecuperarAte = agora + 1.2f;
                }
            }

            return true;
        }

        private void SeguirRotaDeApoio(PatrolCar carro, int indice, FaseProcura fase,
            float dt, bool tick, float agora)
        {
            Vector3 centro = LastKnownPosition;
            bool mudou = carro.FaseDaRota != fase;
            if (mudou)
            {
                carro.FaseDaRota = fase;
                carro.PassoBusca = 0;
                carro.Manobra = default;
            }
            if (mudou || tick && (agora >= carro.PlanejarEm ||
                (centro - carro.CentroDaRota).sqrMagnitude >= 16f))
            {
                bool busca = fase is FaseProcura.Busca or FaseProcura.Refugio;
                if (busca && !mudou && (!carro.TemDestino ||
                    (carro.Destino - carro.Root.position).sqrMagnitude < 3f * 3f))
                    carro.PassoBusca = (carro.PassoBusca + 1) % voltasDaBusca.Length;
                var referencia = busca ? centro + voltasDaBusca[(indice + carro.PassoBusca) % voltasDaBusca.Length] * 1.6f : centro;
                carro.CentroDaRota = centro;
                carro.PlanejarEm = agora + .81f + .047f * indice;
                carro.TemDestino = CostaTraffic.PontoDeApoioPolicial(referencia, 6f + indice * 2f,
                    indice + carro.PassoBusca, out carro.Destino);
            }
            if (!carro.TemDestino)
            {
                carro.Speed = 0f;
                return;
            }
            MoverEmPerseguicao(carro, indice, carro.Destino,
                fase == FaseProcura.Contato ? 10.5f : 8f, dt, 2.25f);
        }

        private void MoverEmPerseguicao(PatrolCar carro, int indice, Vector3 destino, float velocidadeAlvo,
            float dt, float folga = .5f)
        {
            if (!(dt > 0f) || !float.IsFinite(dt)) return;
            dt = Mathf.Min(dt, .15f);
            Vector3 posicao = carro.Root.position;
            Vector3 rumo = destino - posicao;
            rumo.y = 0f;
            float distancia = rumo.magnitude;
            bool longe = distancia > folga + 1.6f;
            if (!longe) carro.Manobra = default;
            float alinhamento = 1f;
            if (distancia > folga && carro.Manobra.Acao is AcaoDeManobra.Livre or AcaoDeManobra.Desviar)
            {
                Vector3 direcao = rumo / distancia;
                if (carro.Manobra.Acao == AcaoDeManobra.Desviar)
                    direcao = Quaternion.Euler(0f, carro.Manobra.Lado * 62f, 0f) * direcao;
                VirarViatura(carro.Root, direcao, dt * 110f);
                alinhamento = Vector3.Dot(carro.Root.forward, direcao);
            }
            float percurso = carro.Manobra.Passo(ref carro.Speed, dt, distancia, velocidadeAlvo, alinhamento, folga);
            bool colidiu = false;
            float andou = 0f;
            if (Mathf.Abs(percurso) > .00001f)
            {
                Vector3 direcao = percurso < 0f ? -carro.Root.forward : carro.Root.forward;
                andou = CalcularPercursoSemObstaculo(posicao, direcao, carro.Root.rotation, Mathf.Abs(percurso),
                    carro.Root, out colidiu);
                if (colidiu) carro.Speed = 0f;
                carro.Root.position += direcao * andou;
            }
            carro.Manobra.Confirmar(dt, andou, colidiu, longe, indice);
        }
    }
}
