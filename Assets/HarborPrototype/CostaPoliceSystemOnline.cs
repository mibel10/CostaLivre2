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
        private int alvoDaSala;
        private bool comAlvoNaSala;

        internal bool TickOnlineHost(float dt, float now, Vector3 targetPos, in AlvoViatura targetCar,
            int targetId, int wantedLevel, CostaRastroPolicial rastroDaSala, out PitEvento pitEvento,
            out Vector3 pitDir, out PitImpulso pitImpulso)
        {
            modoRede = ModoPoliciaRede.Host;
            pitEvento = default;
            pitDir = default;
            pitImpulso = default;

            if (wantedLevel <= 0 || !rastroDaSala.Ativo)
            {
                // Inclusive quando o alerta terminou antes da primeira viatura.
                if (comAlvoNaSala || rastro.Ativo) ResetAll();
                return false;
            }

            bool mudou = !comAlvoNaSala || alvoDaSala != targetId;
            if (mudou)
            {
                alvoDaSala = targetId;
                comAlvoNaSala = true;
                foreach (PatrolCar carro in patrolCars) LimparTrajeto(carro);
                swatRelogio.Reset();
            }

            // A sessão já mantém a marca de cada jogador no relógio do host.
            // Nunca reconstruí-la a partir da posição ao vivo durante a busca.
            rastro = rastroDaSala;
            FaseProcura fase = rastro.Fase(now);
            bool tick = mudou || now >= nextAiTick;
            if (tick)
            {
                nextAiTick = now + .18f;
                DimensionarResposta(targetPos, wantedLevel, fase, now, null);
            }

            AtualizarSwat(wantedLevel, fase, targetPos, targetCar.Ativo, null, dt, now);
            UpdatePatrolCars(targetCar, wantedLevel, fase, dt, tick, now, targetId);
            if (!TryConsumirPit(out pitEvento)) return false;
            pitDir = ultimoPitDir;
            pitImpulso = ultimoPitImpulso;
            return true;
        }

        internal void PreencherQuadroDaPatrulha(CostaPoliceFrame quadro, int sequence)
        {
            quadro.sequence = sequence;
            quadro.swatActive = SwatAtiva;
            if (quadro.cars == null || quadro.cars.Length != patrolCars.Length)
                quadro.cars = new CostaPoliceCarNet[patrolCars.Length];
            for (int i = 0; i < patrolCars.Length; i++)
            {
                PatrolCar carro = patrolCars[i];
                if (!carro.Active)
                {
                    quadro.cars[i] = new CostaPoliceCarNet { blindado = carro.Blindado };
                    continue;
                }
                Vector3 pos = carro.Root.position;
                quadro.cars[i] = new CostaPoliceCarNet
                {
                    active = true,
                    blindado = carro.Blindado,
                    siren = carro.Sirene,
                    x = pos.x,
                    y = pos.y,
                    z = pos.z,
                    yaw = carro.Root.eulerAngles.y,
                    speed = carro.Speed
                };
            }

        }

        internal void ApplyOnlineSnapshot(CostaPoliceFrame frame, float dt, Vector3 observerPos)
        {
            modoRede = ModoPoliciaRede.Replica;
            if (!CostaPerseguicaoRegras.ValidarQuadroPolicial(frame))
                return;

            int especial = CostaPerseguicaoRegras.MaxViaturas;
            swatAtivaReplica = frame.swatActive && frame.cars.Length > especial && frame.cars[especial].active;
            int flash = Mathf.Repeat(Time.time * 3f, 1f) < .5f ? 1 : 2;
            bool anyActive = false;

            int count = Math.Min(patrolCars.Length, frame.cars.Length);
            float tPos = 1f - Mathf.Exp(-12f * Mathf.Clamp(dt, 0f, .1f));
            for (int i = 0; i < patrolCars.Length; i++)
            {
                PatrolCar carro = patrolCars[i];
                // Um quadro curto é uma foto completa com os últimos
                // slots ausentes, não uma atualização diferencial.
                if (i >= count || !frame.cars[i].active)
                {
                    if (carro.Active) Recolher(carro);
                    continue;
                }
                CostaPoliceCarNet net = frame.cars[i];
                bool justActivated = !carro.Active;
                carro.Active = true;
                anyActive |= net.siren;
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
                AtualizarSinal(carro, net.siren, flash);
                if (justActivated) carro.Root.gameObject.SetActive(true);
            }

            AtualizarSirenes(anyActive ? 1 : 0, anyActive ? FaseProcura.Contato : FaseProcura.Nenhuma, dt);
        }
    }
}
