using UnityEngine;

namespace CostaLivre
{
    // Metadados complementares de tunagem e calor de placa por veículo da garagem.
    // CostaBuildTuning já ocupa todos os 64 bits do campo long; esta estrutura
    // empacota blindagem, pneus à prova de balas, calor policial e semente da placa.
    internal static class CostaBuildExtras
    {
        private const int ArmorMask = 3;          // bits 0..1 (0..3)
        private const int BulletproofBit = 1 << 2; // bit 2
        private const int HeatShift = 3;
        private const int HeatMask = 7 << HeatShift; // bits 3..5 (0..5)
        private const int SeedShift = 6;
        private const int SeedMask = 0x3ff << SeedShift; // bits 6..15 (0..1023)
        private const int SetupShift = 16;
        private const int SetupMask = 3 << SetupShift; // bits 16..17 (0..2)

        internal enum SetupProfile { Rua = 0, Drift = 1, Arrancada = 2 }

        internal readonly struct SetupTuning
        {
            internal readonly float TopSpeed, Accel, Brake, Grip, Corner, SteerResp, Recovery, LowEndLaunch;

            internal SetupTuning(float topSpeed, float accel, float brake, float grip,
                float corner, float steerResp, float recovery, float lowEndLaunch)
            {
                TopSpeed = topSpeed;
                Accel = accel;
                Brake = brake;
                Grip = grip;
                Corner = corner;
                SteerResp = steerResp;
                Recovery = recovery;
                LowEndLaunch = lowEndLaunch;
            }
        }

        internal const int MaxArmor = 3;
        internal const int MaxPlateHeat = 5;
        internal const int MaxSeed = 1023;
        internal const int BulletproofTiresPrice = 1650;
        internal const int SetupCalibrationPrice = 150;
        internal const int CleanRepairBasePrice = 140;

        internal static SetupProfile GetSetup(int extras)
        {
            int raw = (extras & SetupMask) >> SetupShift;
            return raw is >= (int)SetupProfile.Rua and <= (int)SetupProfile.Arrancada
                ? (SetupProfile)raw : SetupProfile.Rua;
        }

        internal static int SetSetup(int extras, SetupProfile profile)
        {
            int clamped = Mathf.Clamp((int)profile, (int)SetupProfile.Rua, (int)SetupProfile.Arrancada);
            return (extras & ~SetupMask) | (clamped << SetupShift);
        }

        internal static bool SetupAllowed(SetupProfile profile, bool isBike) =>
            profile is >= SetupProfile.Rua and <= SetupProfile.Arrancada &&
            !(isBike && profile == SetupProfile.Drift);

        internal static int PriceSetup(SetupProfile current, SetupProfile next) =>
            next == current || next == SetupProfile.Rua ? 0 : SetupCalibrationPrice;

        internal static int PriceCleanRepair(bool bodyDamaged, bool tiresBroken, bool glassBroken,
            bool hackerDiscount = false)
        {
            if (!bodyDamaged && !tiresBroken && !glassBroken) return 0;
            int baseCost = CleanRepairBasePrice
                + (bodyDamaged ? 60 : 0)
                + (tiresBroken ? 70 : 0)
                + (glassBroken ? 40 : 0);
            return hackerDiscount ? Mathf.RoundToInt(baseCost * 0.75f) : baseCost;
        }

        internal static SetupTuning SetupModifiers(SetupProfile profile, bool isBike)
        {
            if (!SetupAllowed(profile, isBike))
                profile = SetupProfile.Rua;
            return profile switch
            {
                SetupProfile.Drift => new(0.96f, 0.99f, 0.94f, 0.80f, 0.90f, 1.16f, 1.12f, 1f),
                SetupProfile.Arrancada => new(1.00f, 1.00f, 0.92f, 1.08f, 0.91f, 0.90f, 0.96f, 1.12f),
                _ => new(1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f)
            };
        }

        internal static int GetArmor(int extras) => Mathf.Clamp(extras & ArmorMask, 0, MaxArmor);

        internal static int SetArmor(int extras, int level)
        {
            int clamped = Mathf.Clamp(level, 0, MaxArmor);
            return (extras & ~ArmorMask) | clamped;
        }

        internal static bool HasBulletproofTires(int extras) => (extras & BulletproofBit) != 0;

        internal static int SetBulletproofTires(int extras, bool enabled) =>
            enabled ? (extras | BulletproofBit) : (extras & ~BulletproofBit);

        internal static int GetPlateHeat(int extras) =>
            Mathf.Clamp((extras & HeatMask) >> HeatShift, 0, MaxPlateHeat);

        internal static int SetPlateHeat(int extras, int heat)
        {
            int clamped = Mathf.Clamp(heat, 0, MaxPlateHeat);
            return (extras & ~HeatMask) | (clamped << HeatShift);
        }

        internal static int GetPlateSeed(int extras) => (extras & SeedMask) >> SeedShift;

        internal static int SetPlateSeed(int extras, int seed)
        {
            int masked = ((seed % (MaxSeed + 1)) + (MaxSeed + 1)) % (MaxSeed + 1);
            return (extras & ~SeedMask) | (masked << SeedShift);
        }

        internal static int ResprayAndSwapPlate(int extras, int newSeed)
        {
            int cleared = SetPlateHeat(extras, 0);
            int currentSeed = GetPlateSeed(cleared);
            if ((newSeed & MaxSeed) == currentSeed)
                newSeed = (currentSeed + 137) & MaxSeed;
            return SetPlateSeed(cleared, newSeed);
        }

        internal static string GetPlateCode(int extras, int vehicleIndex)
        {
            int seed = GetPlateSeed(extras);
            int number = 1000 + ((seed * 73 + Mathf.Max(0, vehicleIndex) * 41) % 9000);
            char a = (char)('A' + ((seed + vehicleIndex) % 26));
            char b = (char)('A' + ((seed / 7 + vehicleIndex * 3) % 26));
            return $"SL{a}-{number:0000}{b}";
        }

        internal static float DamageMultiplier(int extras) => GetArmor(extras) switch
        {
            1 => 0.75f,
            2 => 0.55f,
            3 => 0.35f,
            _ => 1f
        };

        internal static int PriceArmor(int level) => Mathf.Clamp(level, 1, MaxArmor) switch
        {
            1 => 1400,
            2 => 2600,
            3 => 4200,
            _ => 0
        };

        internal static int PricePayNSpray(int plateHeat, bool damaged, bool hackerDiscount = false)
        {
            int baseCost = 280 + Mathf.Clamp(plateHeat, 0, MaxPlateHeat) * 220 + (damaged ? 160 : 0);
            return hackerDiscount ? Mathf.RoundToInt(baseCost * 0.75f) : baseCost;
        }
    }
}
