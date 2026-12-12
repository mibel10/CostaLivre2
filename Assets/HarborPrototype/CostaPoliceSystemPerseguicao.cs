using UnityEngine;

namespace CostaLivre
{
    internal enum EstadoViatura
    {
        Apoio,
        Perseguir,
        Recuperar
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
            for (int i = 0; i < patrolCars.Length; i++)
            {
                patrolCars[i].Estado = EstadoViatura.Apoio;
                patrolCars[i].Lado = 0;
                patrolCars[i].RecuperarAte = 0f;
            }
        }

        private bool AtualizarPerseguicao(PatrolCar carro, int indice, CostaVehicle alvo, int nivel, FaseProcura fase,
            float dt, bool tick, float agora, int alvoId = 0, bool aplicarLocalmente = true)
        {
            if (alvo == null || alvo.Wrecked || (fase != FaseProcura.Contato && fase != FaseProcura.Busca))
            {
                carro.Estado = EstadoViatura.Apoio;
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
                    Vector3 pontoRecuo = alvo.Root.position - alvo.Root.forward * 4f;
                    float velRecuo = CostaPerseguicaoRegras.VelocidadePerseguicao(nivel, alvo.Speed) * 0.5f;
                    MoverEmPerseguicao(carro, pontoRecuo, velRecuo, null, dt);
                    return true;
                }
            }

            if (carro.Estado == EstadoViatura.Apoio)
                carro.Estado = EstadoViatura.Perseguir;

            Vector3 destino = alvo.Root.position - alvo.Root.forward * 1.5f + alvo.Root.right * (carro.Lado * 2.0f);
            float velAlvo = CostaPerseguicaoRegras.VelocidadePerseguicao(nivel, alvo.Speed);
            MoverEmPerseguicao(carro, destino, velAlvo, alvo, dt);

            if (tick)
            {
                Vector3 frenteCarro = carro.Root.position + carro.Root.forward * 2.2f;
                Vector3 rel = alvo.Root.InverseTransformPoint(frenteCarro);
                float lateral = rel.x;
                float avanco = rel.z;
                float angulo = Vector3.Angle(carro.Root.forward, alvo.Root.forward);

                if (CostaPerseguicaoRegras.JanelaDePit(lateral, avanco, angulo, alvo.Speed)
                    && pitCooldown.Pode(indice, alvoId, agora))
                {
                    PitImpulso imp = CostaPerseguicaoRegras.CalcularPit(alvo.Speed, carro.Speed, -carro.Lado, carro.Blindado);
                    Vector3 dirLateral = alvo.Root.right * -carro.Lado;
                    if (aplicarLocalmente)
                        alvo.ReceberPit(dirLateral, imp);

                    pitCooldown.Registrar(indice, alvoId, agora);
                    bool primeiro = !primeiroPitUsado;
                    primeiroPitUsado = true;
                    pitPendente = new PitEvento(alvo.Root.position, Mathf.Clamp01(Mathf.Abs(imp.Giro) / 320f),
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

        private void MoverEmPerseguicao(PatrolCar carro, Vector3 destino, float velocidadeAlvo,
            CostaVehicle alvoIgnorar, float dt)
        {
            Vector3 posicao = carro.Root.position;
            Vector3 rumo = destino - posicao;
            rumo.y = 0f;
            if (rumo.sqrMagnitude > .01f)
                carro.Root.rotation = Quaternion.RotateTowards(carro.Root.rotation, Quaternion.LookRotation(rumo), dt * 110f);

            Vector3 direcao = carro.Root.forward;
            carro.Speed = Mathf.MoveTowards(carro.Speed, rumo.sqrMagnitude > .25f ? velocidadeAlvo : 0f, dt * 14f);
            float percurso = carro.Speed * dt;
            if (percurso <= .0001f)
                return;

            percurso = CalcularPercursoSemObstaculo(posicao, direcao, carro.Root.rotation, percurso, alvoIgnorar, out bool colidiu);
            if (colidiu)
                carro.Speed = 0f;
            carro.Root.position += direcao * percurso;
        }
    }
}
