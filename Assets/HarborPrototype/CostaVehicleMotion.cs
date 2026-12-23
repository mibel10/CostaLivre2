using UnityEngine;

namespace CostaLivre
{
    // The logical player and vehicle are already at the host-approved destinations.
    // Only the rendered body and the decorative door use this intermediate path.
    internal sealed class CostaVehicleMotion
    {
        internal const float Retirada = 1.7f, Quebra = .59f;
        private float retiradaAnterior;
        private bool retirando;
        internal const float EnterTime = 1.10f;
        internal const float ExitTime = 0.58f;
        private const float EntryGrip = CostaCoreografiaVeicular.Puxar;
        private const float ExitGrip = CostaCoreografiaVeicular.Empurrar;

        // A raiz, a suspensão e as pegas pertencem à mesma amostra. Na saída
        // congele-as no referencial aprovado mesmo se o carro já estiver em outro
        // ponto quando o primeiro pacote de desembarque chegar.
        internal readonly struct BancoVisual
        {
            internal readonly Vector3 Centro, Esquerda, Direita;
            internal readonly Quaternion Rumo;
            internal readonly bool TemVolante;
            internal readonly CostaPoseDoPiloto Piloto;

            internal BancoVisual(CostaVehicle carro, int banco, bool lerVolante)
            {
                if(carro.IsBike)
                    (Centro,Rumo)=carro.PoseOcupanteDaMoto(banco);
                else
                {
                    Centro=carro.RaizOcupante(banco);
                    Rumo=banco>=2?carro.Root.rotation:carro.RotacaoCabine;
                }
                Esquerda = Direita = default;
                TemVolante = banco == 0 && lerVolante && carro.TryGetSteeringHands(out Esquerda, out Direita);
                Piloto = TemVolante ? carro.PosturaDoPiloto : default;
            }

            internal BancoVisual(in BancoVisual pose, Vector3 origem, Quaternion giro, Vector3 centro)
            {
                Centro = centro + giro * (pose.Centro - origem);
                Rumo = giro * pose.Rumo;
                TemVolante = pose.TemVolante;
                Piloto = pose.Piloto;
                Esquerda = TemVolante ? centro + giro * (pose.Esquerda - origem) : default;
                Direita = TemVolante ? centro + giro * (pose.Direita - origem) : default;
            }
        }

        private CostaVehicle vehicle;
        private bool entering;
        private int side;
        private int seat, rememberedCar = -1, rememberedPlayer, rememberedSeat;
        private BancoVisual bancoDeSaida;
        private bool jaAberta;
        private Vector3 start;
        private Vector3 step;
        private Vector3 center;
        private Quaternion heading;
        private float endsAt;
        private float previousProgress;

        internal bool Active => vehicle != null;
        internal bool Entering => entering;
        internal CostaVehicle Vehicle => vehicle;
        internal float Progress => previousProgress;
        internal Vector3 Start => start;
        internal Vector3 CentroDaPorta => center;
        internal Quaternion RumoDaPorta => heading;
        internal int LadoDaPorta => side;

        internal void Begin(CostaVehicle target, bool enter, int doorSide, Vector3 transitionStart,
            Vector3 stand, Vector3 vehicleCenter, float yaw, float secondsLeft, int banco = 0, bool portaAberta = false)
        {
            // A representação pode desaparecer durante streaming/migração.
            // Não criar ou continuar uma animação contra uma raiz destruída.
            if(target?.Root==null){Clear();return;}
            vehicle = target;
            entering = enter;
            retirando = enter && target?.RetiradoDoFluxo == true && secondsLeft > EnterTime;
            retiradaAnterior = Mathf.Max(0f, Retirada + EnterTime - secondsLeft);
            side = doorSide;
            seat = target == null ? 0 : Mathf.Clamp(banco, 0, target.SeatCount - 1);
            jaAberta = portaAberta || retirando;
            start = transitionStart;
            step = stand;
            center = vehicleCenter;
            heading = Quaternion.Euler(0, yaw, 0);
            if (!enter && target != null)
            {
                var pose = new BancoVisual(target, seat, true);
                bancoDeSaida = new BancoVisual(pose, target.Root.position,
                    heading * Quaternion.Inverse(target.Root.rotation), center);
            }
            endsAt = Time.realtimeSinceStartup + secondsLeft;
            previousProgress = Mathf.Clamp01(1f - secondsLeft / (entering ? EnterTime : ExitTime));
        }

        // Quando chega a mensagem de saída, a sessão já liberou o lugar.
        // Guardamos apenas o último lugar confirmado, nunca inferimos pelo lado da porta.
        internal void RegistrarBanco(CostaSession.Avatar avatar)
        {
            if (avatar.vehicle < 0 && avatar.doorTime > 0f) return;
            rememberedPlayer = avatar.id;
            rememberedCar = avatar.vehicle;
            rememberedSeat = avatar.seatIndex;
        }

        internal void Begin(CostaSession.Avatar avatar, CostaVehicle[] cars)
        {
            Clear();
            RegistrarBanco(avatar);
            if (avatar.doorTime > 0 && avatar.doorCar >= 0 && avatar.doorCar < cars.Length
                && (avatar.doorSide == -1 || avatar.doorSide == 1))
            {
                int place = avatar.vehicle >= 0 ? avatar.seatIndex : rememberedPlayer == avatar.id &&
                    rememberedCar == avatar.doorCar ? rememberedSeat : 0;
                Begin(cars[avatar.doorCar], avatar.vehicle >= 0, avatar.doorSide, avatar.doorStart,
                    avatar.doorStep, avatar.doorCenter, avatar.doorYaw, avatar.doorTime, place);
            }
        }

        internal bool Sample(HarborCharacter body, CostaEffects effects = null, bool exibirCorpo = true, float? tempoRestante = null)
        {
            if (!Active)
                return false;
            if(vehicle.Root==null){vehicle=null;return false;}
            float remaining = tempoRestante ?? (endsAt - Time.realtimeSinceStartup);
            if (retirando)
            {
                float decorrido = Retirada + EnterTime - remaining;
                if (effects != null && retiradaAnterior < .9f && decorrido >= .9f)
                    effects.PlayAt(CostaEffects.Cue.DoorOpen, step, .55f);
                if (effects != null && retiradaAnterior < Retirada && decorrido >= Retirada)
                    effects.PlayAt(CostaEffects.Cue.Land, step, .4f);
                retiradaAnterior = decorrido;
            }
            if (retirando && remaining > EnterTime)
            {
                float t = Retirada + EnterTime - remaining;
                var raiz = vehicle.Root;
                if (exibirCorpo) body.Root.gameObject.SetActive(true);
                body.Root.SetPositionAndRotation(Vector3.Lerp(start, step, Mathf.Clamp01(t / .4f)),
                    Quaternion.LookRotation(raiz.right));
                body.Animate(t < .4f ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
                Vector3 janela = raiz.TransformPoint(-.93f, 1.13f, 0);
                if (t < .82f) body.PlayGesture(HarborCharacter.Gesture.Reach, Mathf.InverseLerp(.35f, .82f, t), janela);
                else body.PlayGesture(HarborCharacter.Gesture.OpenDoor, Mathf.InverseLerp(.82f, 1.65f, t),
                    vehicle.DoorHandle(side) ?? janela);
                vehicle.PoseDoor(side, Mathf.InverseLerp(.87f, 1.21f, t));
                return true;
            }
            float progress = Mathf.Max(previousProgress, Mathf.Clamp01(1f - remaining / (entering ? EnterTime : ExitTime)));
            if (effects != null)
                PlayCues(effects, progress);
            previousProgress = progress;
            if (remaining <= 0)
            {
                Clear();
                return false;
            }

            Vector3 right = heading * Vector3.right * side;
            var pose = entering ? CostaCoreografiaVeicular.Entrar(progress, vehicle.IsBike, jaAberta)
                                : CostaCoreografiaVeicular.Sair(progress, vehicle.IsBike);
            var banco = entering ? new BancoVisual(vehicle, seat, pose.ApoioInterno > 0f && progress < .95f)
                                 : bancoDeSaida;
            float approach = entering && !jaAberta ? Ease(progress / .35f) : 1f;
            // A aproximação permanece sobre o segmento que TryBoard já validou.
            Vector3 planted = Vector3.Lerp(start, step, approach);
            Vector3 bodyPosition = Percurso(planted, banco.Centro, center, right,
                pose.Banco, vehicle.IsBike, vehicle.CabineBaixa);
            Quaternion towardDoor = Quaternion.LookRotation(entering ? -right : right);
            if (!entering)
                towardDoor = Quaternion.Slerp(towardDoor, heading, CostaCoreografiaVeicular.VirarParaRua(progress));
            Quaternion rotation = Quaternion.Slerp(towardDoor, banco.Rumo, pose.Giro);
            if (!retirando && entering && approach < 1f && (step - start).sqrMagnitude > 0.03f)
            {
                Vector3 travel = step - start;
                travel.y = 0;
                if (travel.sqrMagnitude > 0.01f)
                    rotation = Quaternion.Slerp(Quaternion.LookRotation(travel), towardDoor, approach);
            }

            if (exibirCorpo) body.Root.gameObject.SetActive(true);
            body.Root.SetPositionAndRotation(bodyPosition, rotation);
            vehicle.PoseDoor(side, pose.Porta);
            if (!entering || progress < .95f)
                body.CruzarPorta(entering, progress, side, seat, vehicle, pose, step, towardDoor, banco,
                    !entering || jaAberta ? 0f : Vector3.Distance(start, step));
            else if (seat == 0) body.PosaAoVolante(vehicle);
            else if (vehicle.IsBike) body.Ride();
            else if (seat == 1) body.Passageiro(vehicle);
            else body.Animate(HarborCharacter.Motion.Idle);
            return true;
        }

        private static Vector3 Percurso(Vector3 planted, Vector3 target, Vector3 center,
            Vector3 right, float slip, bool moto, bool baixo)
        {
            Vector3 bodyPosition = planted;
            if (slip > 0f)
            {
                // O arco pelo vão da porta, em vez da diagonal até o banco, evita
                // atravessar a lateral da Kombi ou a coluna do banco oposto.
                Vector3 sill = center + right * .82f;
                sill.y = Mathf.Lerp(planted.y, target.y, .36f);
                float fold = CostaCoreografiaVeicular.Arco(slip);
                if (moto)
                    bodyPosition = Vector3.Lerp(planted, target, slip) + Vector3.up * (.22f * fold);
                else
                {
                    bodyPosition = Vector3.Lerp(Vector3.Lerp(planted, sill, slip),
                        Vector3.Lerp(sill, target, slip), slip);
                    bodyPosition.y -= fold * (baixo ? .09f : .055f);
                }
            }
            return bodyPosition;
        }

        private void PlayCues(CostaEffects effects, float progress)
        {
            if (vehicle.IsBike)
            {
                if (previousProgress < 0.32f && progress >= 0.32f)
                    effects.PlayAt(CostaEffects.Cue.Mount, center + Vector3.up * .65f, .33f);
                return;
            }

            Vector3 emitter = vehicle.DoorHandle(side) ?? step + Vector3.up * .95f;
            if (entering && !jaAberta && previousProgress < EntryGrip && progress >= EntryGrip)
                effects.PlayAt(CostaEffects.Cue.Lock, emitter, .59f);
            float open = (entering ? EntryGrip : ExitGrip) + .035f;
            if (!jaAberta && previousProgress < open && progress >= open)
                effects.PlayAt(CostaEffects.Cue.DoorOpen, emitter, .41f);
            if (previousProgress < 0.98f && progress >= 0.98f)
            {
                effects.PlayAt(CostaEffects.Cue.DoorShut, emitter, .53f);
                if (entering && seat == 0)
                    vehicle.IniciarIgnicao();
            }
        }

        internal void Clear()
        {
            if(vehicle?.Root!=null)vehicle.PoseDoor(side,0);
            vehicle = null;
        }

        private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));
    }
}
