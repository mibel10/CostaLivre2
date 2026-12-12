using System;
using UnityEngine;

namespace CostaLivre
{
    internal enum ModoPoliciaRede
    {
        Solo,
        Host,
        Replica
    }

    internal sealed partial class CostaPoliceSystem
    {
        private ModoPoliciaRede modoRede = ModoPoliciaRede.Solo;
        private bool swatAtivaReplica;

        private bool SwatAtivaNaRede => modoRede == ModoPoliciaRede.Replica ? swatAtivaReplica : SwatAtiva;

        internal bool TickOnlineHost(float dt, float now, Vector3 targetPos, CostaVehicle targetCar, int targetId,
            int wantedLevel, FaseProcura fase, Camera cam, out PitEvento pitEvento, out Vector3 pitDir, out PitImpulso pitImpulso)
        {
            modoRede = ModoPoliciaRede.Host;
            pitEvento = default;
            pitDir = default;
            pitImpulso = default;

            if (wantedLevel <= 0)
            {
                for (int i = 0; i < patrolCars.Length; i++)
                {
                    if (patrolCars[i].Active)
                    {
                        ResetAll();
                        break;
                    }
                }
                return false;
            }

            if (!rastro.Ativo)
                RegistrarOcorrencia(targetPos, wantedLevel, 0f, targetCar);
            else if (fase == FaseProcura.Contato)
                rastro.Observar(targetPos, wantedLevel, now);

            bool tick = now >= nextAiTick;
            if (tick)
            {
                nextAiTick = now + .18f;
                if (cam != null)
                    GeometryUtility.CalculateFrustumPlanes(cam, enquadramento);
                nivelDoApoio = wantedLevel;
                nivelPedido = wantedLevel;
                DimensionarResposta(targetPos, targetCar, wantedLevel, fase, now, cam);
            }

            AtualizarSwat(wantedLevel, fase, targetPos, targetCar, cam, dt, now);

            int flash = Mathf.Repeat(now * 3f, 1f) < .5f ? 1 : 0;
            bool trocar = flash != lastPatrolFlash;
            lastPatrolFlash = flash;
            bool pitDisparado = false;

            for (int i = 0; i < patrolCars.Length; i++)
            {
                PatrolCar carro = patrolCars[i];
                if (!carro.Active)
                    continue;
                if (trocar && carro.Beacons != null && carro.Beacons.Length >= 2)
                {
                    carro.Beacons[0].SetActive(flash == 1);
                    carro.Beacons[1].SetActive(flash == 0);
                }
                if (carro.Blindado && !SwatAtiva)
                    continue;

                AtualizarPerseguicao(carro, i, targetCar, wantedLevel, fase, dt, tick, now,
                    alvoId: targetId, aplicarLocalmente: false);
                if (!pitDisparado && TryConsumirPit(out PitEvento ev))
                {
                    pitEvento = ev;
                    pitDir = ultimoPitDir;
                    pitImpulso = ultimoPitImpulso;
                    pitDisparado = true;
                }
            }

            AtualizarSirenes(wantedLevel, fase, dt);
            return pitDisparado;
        }

        internal CostaPoliceFrame CaptureOnlineSnapshot(int sequence)
        {
            CostaPoliceCarNet[] carsNet = new CostaPoliceCarNet[patrolCars.Length];
            for (int i = 0; i < patrolCars.Length; i++)
            {
                PatrolCar carro = patrolCars[i];
                Vector3 pos = carro.Root.position;
                carsNet[i] = new CostaPoliceCarNet
                {
                    active = carro.Active,
                    blindado = carro.Blindado,
                    siren = carro.Active,
                    x = pos.x,
                    y = pos.y,
                    z = pos.z,
                    yaw = carro.Root.eulerAngles.y,
                    speed = carro.Speed
                };
            }

            return new CostaPoliceFrame
            {
                sequence = sequence,
                swatActive = SwatAtiva,
                cars = carsNet
            };
        }

        internal void ApplyOnlineSnapshot(CostaPoliceFrame frame, float dt, Vector3 observerPos)
        {
            modoRede = ModoPoliciaRede.Replica;
            if (!CostaPerseguicaoRegras.ValidarQuadroPolicial(frame))
                return;

            swatAtivaReplica = frame.swatActive;
            int flash = Mathf.Repeat(Time.time * 3f, 1f) < .5f ? 1 : 0;
            bool trocar = flash != lastPatrolFlash;
            lastPatrolFlash = flash;
            bool anyActive = false;

            int count = Math.Min(patrolCars.Length, frame.cars.Length);
            float tPos = 1f - Mathf.Exp(-12f * Mathf.Min(.1f, dt));
            for (int i = 0; i < count; i++)
            {
                PatrolCar carro = patrolCars[i];
                CostaPoliceCarNet net = frame.cars[i];
                bool justActivated = !carro.Active && net.active;
                if (carro.Active != net.active)
                {
                    carro.Active = net.active;
                    carro.Root.gameObject.SetActive(net.active);
                }
                if (!net.active)
                    continue;

                anyActive = true;
                carro.Blindado = net.blindado;
                Vector3 targetPos = new Vector3(net.x, net.y, net.z);
                Quaternion targetRot = Quaternion.Euler(0f, net.yaw, 0f);
                if (justActivated || (carro.Root.position - targetPos).sqrMagnitude >= 18f * 18f)
                {
                    carro.Root.position = targetPos;
                    carro.Root.rotation = targetRot;
                }
                else
                {
                    carro.Root.position = Vector3.Lerp(carro.Root.position, targetPos, tPos);
                    carro.Root.rotation = Quaternion.Slerp(carro.Root.rotation, targetRot, tPos);
                }

                carro.Speed = net.speed;
                if (trocar && carro.Beacons != null && carro.Beacons.Length >= 2)
                {
                    carro.Beacons[0].SetActive(net.siren && flash == 1);
                    carro.Beacons[1].SetActive(net.siren && flash == 0);
                }
            }

            AtualizarSirenes(anyActive ? 1 : 0, anyActive ? FaseProcura.Contato : FaseProcura.Nenhuma, dt);
        }
    }
}
