using UnityEngine;
using UnityEngine.AI;

namespace CostaLivre
{
    internal sealed partial class CostaPoliceSystem
    {
        private readonly CostaSwatRelogio swatRelogio = new CostaSwatRelogio();

        internal bool SwatAtiva => modoRede == ModoPoliciaRede.Replica
            ? swatAtivaReplica
            : swatRelogio.Chegou && patrolCars[CostaPerseguicaoRegras.MaxViaturas].Active;

        private void AtualizarSwat(int nivel, FaseProcura fase, Vector3 jogador, bool emVeiculo,
            Camera camera, float dt, float agora)
        {
            if (!(dt > 0f) || !float.IsFinite(dt)) return;
            dt = Mathf.Min(dt, .15f);
            bool chegouAgora = swatRelogio.Atualizar(nivel, fase == FaseProcura.Contato || fase == FaseProcura.Busca, dt);
            PatrolCar blindado = patrolCars[CostaPerseguicaoRegras.MaxViaturas];

            if (!swatRelogio.Chegou)
            {
                if (!blindado.Active)
                    return;

                blindado.EmApoio = blindado.Desembarcando = false;
                if (ForaDaVista(blindado.Root.position, jogador, camera, 14f, blindado.Root))
                {
                    Recolher(blindado);
                }
                else
                {
                    Vector3 afastamento = blindado.Root.position - jogador;
                    afastamento.y = 0f;
                    Vector3 dir = afastamento.sqrMagnitude > 0.01f ? afastamento.normalized : blindado.Root.forward;
                    VirarViatura(blindado.Root, dir, dt * 90f);
                    blindado.Speed = Mathf.MoveTowards(Mathf.Max(0f, blindado.Speed), 11f, dt * 9f);
                    float percurso = CalcularPercursoSemObstaculo(
                        blindado.Root.position, blindado.Root.forward, blindado.Root.rotation,
                        blindado.Speed * dt, blindado.Root, out bool colidiu);
                    if (colidiu)
                        blindado.Speed = 0f;
                    blindado.Root.position += blindado.Root.forward * percurso;
                }
                return;
            }

            Vector3 centro = LastKnownPosition;
            if (!blindado.Active)
            {
                // Falta de piso ou de espaço não autoriza criar dentro de
                // um edifício ou avaliar várias alternativas em todo frame.
                if (!chegouAgora && agora < blindado.TentarEm) return;
                blindado.TentarEm = agora + .8f;
                if (!BuscarEntrada(centro, jogador, camera, out Vector3 ponto) &&
                    (!CostaTraffic.PontoDeApoioPolicial(centro, 34f, 2, out ponto) ||
                        !ForaDaVista(ponto, jogador, camera, 21f)))
                    return;
                Vector3 paraJogador = centro - ponto;
                paraJogador.y = 0f;
                Quaternion orientacao = Quaternion.LookRotation(
                    paraJogador.sqrMagnitude > 1f ? paraJogador.normalized : Vector3.forward);
                if (!VagaDaViatura(blindado.Root, ponto, orientacao)) return;
                blindado.Root.SetPositionAndRotation(ponto, orientacao);
                blindado.Speed = 12f;
                blindado.Active = true;
                blindado.EmApoio = true;
                blindado.Estado = EstadoViatura.Perseguir;
                blindado.Root.gameObject.SetActive(true);
            }

            blindado.EmApoio = true;
            blindado.Desembarcando = false;
            if (fase == FaseProcura.Contato && !emVeiculo && blindado.Active)
            {
                if ((blindado.Root.position - centro).sqrMagnitude <= 14f * 14f)
                {
                    blindado.Speed = Mathf.MoveTowards(blindado.Speed, 0f, dt * 12f);
                    if (blindado.Speed > .05f)
                    {
                        float percurso = CalcularPercursoSemObstaculo(
                            blindado.Root.position, blindado.Root.forward, blindado.Root.rotation,
                            blindado.Speed * dt, blindado.Root, out bool colidiu);
                        if (colidiu) blindado.Speed = 0f;
                        blindado.Root.position += blindado.Root.forward * percurso;
                    }
                    blindado.Destino = blindado.Root.position;
                    blindado.Desembarcando = true;
                    if (agora >= blindado.TentarEm)
                    {
                        blindado.TentarEm = agora + .8f;
                        DesembarcarElite(blindado.Root, agora);
                    }
                }
            }
        }

        private void DesembarcarElite(Transform blindadoRoot, float agora)
        {
            int desembarcados = 0;
            for (int i = 0; i < officers.Length && desembarcados < 4; i++)
            {
                Officer o = officers[i];
                if (!o.Elite || o.EmServico || !o.Vivo)
                    continue;
                if (o.Reaction != null && o.Reaction.IsLaunched)
                    continue;

                Vector3 offsetLocal = new Vector3((desembarcados % 2 == 0) ? -2.0f : 2.0f, 0f, -2.6f - (desembarcados / 2) * 1.4f);
                Vector3 alvo = blindadoRoot.position + blindadoRoot.rotation * offsetLocal;
                if (NavMesh.SamplePosition(alvo, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                {
                    o.Agent.gameObject.SetActive(true);
                    if (o.Agent.Warp(hit.position))
                    {
                        Acionar(o, agora);
                        desembarcados++;
                    }
                    else
                    {
                        o.Agent.gameObject.SetActive(false);
                    }
                }
            }
        }
    }
}
