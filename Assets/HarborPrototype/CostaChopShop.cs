using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Desmanche Clandestino nas Docas de Santa Luz.
    // Gera 3 encomendas por ciclo diário (baseadas em dia UTC); entregar veículos
    // tomados do trânsito na baia paga em Dinheiro Sujo proporcional à integridade.
    internal sealed class CostaChopShop
    {
        internal static readonly Vector3 BayPosition = new(-18f, 0f, -14f);
        internal const float BayRadius = 5.2f;

        internal readonly struct Order
        {
            internal readonly CostaVehicle.Style Style;
            internal readonly int BasePayout;

            internal Order(CostaVehicle.Style style, int basePayout)
            {
                Style = style;
                BasePayout = basePayout;
            }
        }

        private static readonly Order[] Catalog =
        {
            new(CostaVehicle.Style.Sedan, 1400),
            new(CostaVehicle.Style.Compact, 1150),
            new(CostaVehicle.Style.Executive, 2100),
            new(CostaVehicle.Style.Super, 3200),
            new(CostaVehicle.Style.StreetBike, 1650),
            new(CostaVehicle.Style.Cruiser, 1850),
            new(CostaVehicle.Style.Kombi, 1500),
            new(CostaVehicle.Style.Brasa, 1100),
            new(CostaVehicle.Style.Vila, 1600),
            new(CostaVehicle.Style.Serra, 2600),
            new(CostaVehicle.Style.Falcao, 3400),
            new(CostaVehicle.Style.Lince, 3000),
            new(CostaVehicle.Style.Furia, 5200),
            new(CostaVehicle.Style.Corvo, 5900),
            new(CostaVehicle.Style.Flecha, 2450),
            new(CostaVehicle.Style.Scooter, 1300),
            new(CostaVehicle.Style.Cross, 2300),
            new(CostaVehicle.Style.Superbike, 4200),
            new(CostaVehicle.Style.Picape, 2900),
            new(CostaVehicle.Style.Conversivel, 3800),
            new(CostaVehicle.Style.Muscle, 4100)
        };

        internal static int CurrentDay() => (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400L);

        internal static void GetDailyOrders(int day, Order[] buffer)
        {
            if (buffer == null || buffer.Length < 3) return;
            int seed = Math.Abs(day * 7919 + 104729);
            int i0 = seed % Catalog.Length;
            int i1 = (seed / 7 + 2) % Catalog.Length;
            if (i1 == i0) i1 = (i1 + 1) % Catalog.Length;
            int i2 = (seed / 13 + 4) % Catalog.Length;
            while (i2 == i0 || i2 == i1) i2 = (i2 + 1) % Catalog.Length;
            buffer[0] = Catalog[i0];
            buffer[1] = Catalog[i1];
            buffer[2] = Catalog[i2];
        }

        internal static string StyleName(CostaVehicle.Style style) => style switch
        {
            CostaVehicle.Style.Compact => L("Compact", "Compacto"),
            CostaVehicle.Style.Executive => L("Executive Sedan", "Sedã Executivo"),
            CostaVehicle.Style.Super => L("Super Car", "Superesportivo"),
            CostaVehicle.Style.StreetBike => L("Street Bike", "Moto Esportiva"),
            CostaVehicle.Style.Cruiser => L("Cruiser Bike", "Moto Custom"),
            CostaVehicle.Style.Kombi => L("Coastal Van", "Van / Kombi"),
            CostaVehicle.Style.Brasa => L("Popular Hatch", "Hatch Popular"),
            CostaVehicle.Style.Vila => L("Popular Sedan", "Sedã Popular"),
            CostaVehicle.Style.Serra => L("Urban SUV", "SUV Urbano"),
            CostaVehicle.Style.Falcao => L("Sports Coupe", "Cupê Esportivo"),
            CostaVehicle.Style.Lince => L("Sport Hatch GT", "Hatch GT Esportivo"),
            CostaVehicle.Style.Furia => L("V10 Supercar", "Supercarro V10"),
            CostaVehicle.Style.Corvo => L("V12 Hypercar", "Hipercarro V12"),
            CostaVehicle.Style.Flecha => L("Sport Bike", "Moto Esportiva"),
            CostaVehicle.Style.Scooter => L("Coastal Scooter", "Scooter da Orla"),
            CostaVehicle.Style.Cross => L("Trail Bike", "Moto Trail"),
            CostaVehicle.Style.Superbike => L("Superbike RR", "Superbike RR"),
            CostaVehicle.Style.Picape => L("Coastal Pickup", "Picape Costeira"),
            CostaVehicle.Style.Conversivel => L("Convertible", "Conversível"),
            CostaVehicle.Style.Muscle => L("Muscle V8", "Muscle V8"),
            _ => L("Sedan", "Sedã")
        };

        internal static int FindOrderSlot(int day, int completedMask, CostaVehicle.Style style)
        {
            Order[] orders = new Order[3];
            GetDailyOrders(day, orders);
            for (int i = 0; i < 3; i++)
                if ((completedMask & (1 << i)) == 0 && orders[i].Style == style)
                    return i;
            return -1;
        }

        internal static int EvaluatePayout(int basePayout, Vector2 damage, bool hasChopEmpire)
        {
            float avaria = Mathf.Clamp01(Mathf.Max(damage.x, damage.y));
            float factor = avaria < 0.15f ? 1.20f : Mathf.Lerp(1.0f, 0.45f, avaria);
            if (hasChopEmpire) factor *= 1.25f;
            return Mathf.Max(250, Mathf.RoundToInt(basePayout * factor));
        }

        internal static bool IsAtBay(Vector3 position)
        {
            Vector3 d = position - BayPosition;
            d.y = 0f;
            return d.sqrMagnitude <= BayRadius * BayRadius;
        }
    }
}
