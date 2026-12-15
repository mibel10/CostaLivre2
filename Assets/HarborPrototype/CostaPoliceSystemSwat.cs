using UnityEngine;
using UnityEngine.AI;

namespace CostaLivre
{
    internal sealed partial class CostaPoliceSystem
    {
        private readonly CostaSwatRelogio swatRelogio = new CostaSwatRelogio();

        internal bool SwatAtiva => swatRelogio.Chegou;

        private void ResetSwat()
        {
            swatRelogio.Reset();
            PatrolCar blindado = patrolCars[CostaPerseguicaoRegras.MaxViaturas];
            blindado.Active = false;
            blindado.Speed = 0f;
            blindado.EmApoio = false;
            blindado.Direcao = Vector3.zero;
            blindado.Root.gameObject.SetActive(false);
        }

        private void AtualizarSwat(int nivel, FaseProcura fase, Vector3 jogador, CostaVehicle veiculo,
            Camera camera, float dt, float agora)
        {
            bool chegouAgora = swatRelogio.Atualizar(nivel, fase == FaseProcura.Contato || fase == FaseProcura.Busca, dt);
            PatrolCar blindado = patrolCars[CostaPerseguicaoRegras.MaxViaturas];

            if (!swatRelogio.Chegou)
            {
                if (!blindado.Active)
                    return;

                if (nivel <= 0 || ForaDaVista(blindado.Root.position, jogador, camera, 14f, blindado.Root))
                {
                    blindado.Active = false;
                    blindado.Speed = 0f;
                    blindado.EmApoio = false;
                    blindado.Direcao = Vector3.zero;
                    blindado.Root.gameObject.SetActive(false);
                }
                else
                {
                    Vector3 afastamento = blindado.Root.position - jogador;
                    afastamento.y = 0f;
                    Vector3 dir = afastamento.sqrMagnitude > 0.01f ? afastamento.normalized : blindado.Root.forward;
                    VirarViatura(blindado.Root, dir, dt * 90f);
                    blindado.Speed = Mathf.MoveTowards(blindado.Speed, 11f, dt * 9f);
                    float percurso = CalcularPercursoSemObstaculo(
                        blindado.Root.position, blindado.Root.forward, blindado.Root.rotation,
                        blindado.Speed * dt, blindado.Root, out bool colidiu);
                    if (colidiu)
                        blindado.Speed = 0f;
                    blindado.Root.position += blindado.Root.forward * percurso;
                }
                return;
            }

            if (chegouAgora || !blindado.Active)
            {
                if (!BuscarEntrada(jogador, jogador, camera, out Vector3 ponto))
                {
                    Vector3 frente = camera != null
                        ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up)
                        : Vector3.forward;
                    if (frente.sqrMagnitude < 0.01f)
                        frente = Vector3.forward;
                    ponto = jogador - frente.normalized * 34f;
                    ponto.y = jogador.y;
                }

                Vector3 paraJogador = jogador - ponto;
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

            if (veiculo == null && blindado.Active)
            {
                if ((blindado.Root.position - jogador).sqrMagnitude <= 14f * 14f)
                {
                    blindado.Speed = Mathf.MoveTowards(blindado.Speed, 0f, dt * 12f);
                    blindado.Destino = blindado.Root.position;
                    blindado.Direcao = Vector3.zero;
                    blindado.EmApoio = false;
                    DesembarcarElite(blindado.Root, agora);
                }
                else
                {
                    blindado.EmApoio = true;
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
