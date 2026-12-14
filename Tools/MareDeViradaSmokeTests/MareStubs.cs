using System;
namespace CostaLivre
{
    using UnityEngine;
    internal static class CostaComercio { internal static Vector3[] Pontos = {new(-28,0,44)}; }
    internal static class HarborRun
    {
        internal static Vector3 PracaDoDesafio = new(12,0,CostaCity.Districts[0].Center - 18f), PalcoDoDesafio = new(38,0,102);
    }
    internal static class CostaVehicle { internal const int VentoIndex = 17; }
}
