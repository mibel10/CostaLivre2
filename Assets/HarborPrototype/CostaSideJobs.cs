using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    /// <summary>
    /// Repeatable side jobs: Taxi / App Driver and Fast Deliveries with timers, combo streaks, and multiplayer-safe payouts.
    /// </summary>
    internal sealed class CostaSideJobs
    {
        internal enum JobType { None, Taxi, Delivery }

        private static readonly Vector3[] CityStops =
        {
            new(-30f, 0f, 38f),
            new(-42f, 0f, 92f),
            new(18f, 0f, 108f),
            new(-79f, 0f, 76f),
            new(-30f, 0f, 152f),
            new(-30f, 0f, CostaCity.Districts[0].Center),
            new(-30f, 0f, CostaCity.Districts[1].Center),
            new(-30f, 0f, CostaCity.Districts[2].Center),
            new(24f, 0f, 22f),
            new(-110f, 0f, 64f)
        };

        internal static readonly Vector3 TaxiStand = new(-24f, 0f, 44f);
        internal static readonly Vector3 DeliveryHub = new(-48f, 0f, 56f);

        private readonly GameObject beacon;
        private readonly GameObject passengerObj;
        private JobType activeJob;
        private bool passengerBoarded;
        private Vector3 targetPoint;
        private float timeRemaining;
        private float totalTime;
        private int streak;
        private int basePay;

        internal bool Active => activeJob != JobType.None;
        internal JobType CurrentType => activeJob;
        internal Vector3? Destination => Active ? targetPoint : null;
        internal float Timer => Active && (activeJob == JobType.Delivery || passengerBoarded) ? Mathf.Max(0f, timeRemaining) : -1f;

        internal string HudStatus
        {
            get
            {
                if (!Active)
                    return "";
                if (activeJob == JobType.Taxi)
                    return passengerBoarded
                        ? L($"Taxi · Drop off passenger (x{streak + 1})", $"Táxi · Leve o passageiro (x{streak + 1})")
                        : L("Taxi · Pick up passenger", "Táxi · Busque o passageiro");
                return L($"Delivery · Drop package (x{streak + 1})", $"Entrega · Entregue a encomenda (x{streak + 1})");
            }
        }

        internal CostaSideJobs(HarborBlockout art, Transform parent)
        {
            beacon = art.Part(parent, PrimitiveType.Cylinder, "SideJobBeacon", Vector3.zero,
                new Vector3(0.75f, 1.4f, 0.75f), new Color(0.20f, 0.88f, 0.56f));
            Collider col = beacon.GetComponent<Collider>();
            if (col != null)
                UnityEngine.Object.Destroy(col);
            beacon.SetActive(false);

            passengerObj = art.Part(parent, PrimitiveType.Capsule, "TaxiPassenger", Vector3.zero,
                new Vector3(0.45f, 0.9f, 0.45f), new Color(0.95f, 0.78f, 0.22f));
            Collider pCol = passengerObj.GetComponent<Collider>();
            if (pCol != null)
                UnityEngine.Object.Destroy(pCol);
            passengerObj.SetActive(false);
        }

        internal string Prompt(Vector3 playerPos, bool inCar, bool isBike, string useKey)
        {
            if (Active)
                return "";
            if ((playerPos - TaxiStand).sqrMagnitude < 4.5f * 4.5f)
                return inCar && !isBike
                    ? L($"{useKey} Start Taxi / App ride", $"{useKey} Iniciar Corrida de Táxi")
                    : L("Enter a car to drive Taxi / App", "Entre em um carro para fazer Táxi / App");
            if ((playerPos - DeliveryHub).sqrMagnitude < 4.5f * 4.5f)
                return L($"{useKey} Start Fast Delivery", $"{useKey} Iniciar Entrega Rápida");
            return "";
        }

        internal bool TryInteract(Vector3 playerPos, bool inCar, bool isBike, Action<string> onNotice)
        {
            if (Active)
                return false;
            if ((playerPos - TaxiStand).sqrMagnitude < 4.5f * 4.5f)
                return StartTaxi(playerPos, inCar, isBike, onNotice);
            if ((playerPos - DeliveryHub).sqrMagnitude < 4.5f * 4.5f)
                return StartDelivery(playerPos, onNotice);
            return false;
        }

        internal bool StartTaxi(Vector3 playerPos, bool inCar, bool isBike, Action<string> onNotice)
        {
            if (!inCar || isBike)
            {
                onNotice?.Invoke(L("You need a 4-wheel car for Taxi / App!", "Você precisa de um carro para fazer Táxi / App!"));
                return false;
            }
            activeJob = JobType.Taxi;
            passengerBoarded = false;
            targetPoint = PickStop(playerPos, 28f, 80f);
            passengerObj.transform.position = targetPoint + Vector3.up * 0.9f;
            passengerObj.SetActive(true);
            beacon.transform.position = targetPoint + Vector3.up * 1.4f;
            beacon.SetActive(true);
            onNotice?.Invoke(L("Taxi ride started! Pick up the passenger.", "Corrida iniciada! Busque o passageiro."));
            return true;
        }

        internal bool StartDelivery(Vector3 playerPos, Action<string> onNotice)
        {
            activeJob = JobType.Delivery;
            passengerBoarded = false;
            targetPoint = PickStop(playerPos, 70f, 220f);
            float dist = Vector3.Distance(playerPos, targetPoint);
            totalTime = Mathf.Clamp(dist * 0.42f + 18f, 30f, 85f);
            timeRemaining = totalTime;
            basePay = Mathf.RoundToInt(Mathf.Clamp(350f + dist * 2.2f, 350f, 750f));
            passengerObj.SetActive(false);
            beacon.transform.position = targetPoint + Vector3.up * 1.4f;
            beacon.SetActive(true);
            onNotice?.Invoke(L("Fast Delivery! Reach the marker before time runs out.", "Entrega Rápida! Chegue ao ponto antes do tempo acabar."));
            return true;
        }

        internal void Cancel()
        {
            activeJob = JobType.None;
            passengerBoarded = false;
            streak = 0;
            beacon.SetActive(false);
            passengerObj.SetActive(false);
        }

        internal void Update(float dt, Vector3 playerPos, bool inCar, bool isBike, float speed,
            Action<int> onPay, Action<string> onNotice)
        {
            if (!Active)
                return;

            if (beacon.activeSelf)
                beacon.transform.Rotate(Vector3.up, 90f * dt);

            if (activeJob == JobType.Taxi)
            {
                if (!inCar || isBike)
                {
                    onNotice?.Invoke(L("Left the car — Taxi ride cancelled.", "Saiu do carro — corrida de táxi cancelada."));
                    Cancel();
                    return;
                }
                if (!passengerBoarded)
                {
                    if ((playerPos - targetPoint).sqrMagnitude <= 4.2f * 4.2f && speed < 2.2f)
                    {
                        passengerBoarded = true;
                        passengerObj.SetActive(false);
                        targetPoint = PickStop(playerPos, 85f, 260f);
                        float dist = Vector3.Distance(playerPos, targetPoint);
                        totalTime = Mathf.Clamp(dist * 0.40f + 20f, 32f, 95f);
                        timeRemaining = totalTime;
                        basePay = Mathf.RoundToInt(Mathf.Clamp(450f + dist * 2.4f, 450f, 980f));
                        beacon.transform.position = targetPoint + Vector3.up * 1.4f;
                        onNotice?.Invoke(L("Passenger aboard! Drive to the destination.", "Passageiro embarcou! Siga para o destino."));
                    }
                    return;
                }
            }

            timeRemaining -= dt;
            if (timeRemaining <= 0f)
            {
                onNotice?.Invoke(L("Time's up! Job failed.", "Tempo esgotado! Serviço cancelado."));
                Cancel();
                return;
            }

            if ((playerPos - targetPoint).sqrMagnitude <= 4.5f * 4.5f && (!inCar || speed < 4.5f))
            {
                int speedBonus = Mathf.RoundToInt(Mathf.Clamp01(timeRemaining / Mathf.Max(1f, totalTime)) * 220f);
                int streakBonus = Mathf.Min(streak, 5) * 90;
                int totalPay = basePay + speedBonus + streakBonus;
                streak++;
                onPay?.Invoke(totalPay);
                onNotice?.Invoke(L($"Completed! +${totalPay} (combo x{streak})", $"Concluído! +${totalPay} (combo x{streak})"));
                if (activeJob == JobType.Taxi)
                {
                    passengerBoarded = false;
                    targetPoint = PickStop(playerPos, 35f, 95f);
                    passengerObj.transform.position = targetPoint + Vector3.up * 0.9f;
                    passengerObj.SetActive(true);
                    beacon.transform.position = targetPoint + Vector3.up * 1.4f;
                }
                else
                {
                    StartDelivery(playerPos, null);
                }
            }
        }

        private static Vector3 PickStop(Vector3 origin, float minDist, float maxDist)
        {
            Vector3 best = CityStops[UnityEngine.Random.Range(0, CityStops.Length)];
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector3 candidate = CityStops[UnityEngine.Random.Range(0, CityStops.Length)];
                float d = Vector3.Distance(origin, candidate);
                if (d >= minDist && d <= maxDist)
                    return candidate;
                if (d > 20f)
                    best = candidate;
            }
            return best;
        }
    }
}
