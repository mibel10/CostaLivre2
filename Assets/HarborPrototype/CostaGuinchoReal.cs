using System;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaGuinchoReal
    {
        internal const float VelocidadeMaxima = 12.5f;
        internal const float EsperaDeAutorizacao = 15f;
        internal const float AlcanceDeAutorizacao = 7.5f;

        // Slots de serviço ficam depois da frota local ou dos dez lugares de tráfego.
        internal static int SlotGuincho(bool online) => online
            ? CostaVehicle.NetworkGarageSize + CostaTraffic.SharedCars + 1 : CostaVehicle.GarageSize + 2;
        internal static int SlotCaminhao(bool online) => SlotGuincho(online) - 1;
        internal static bool EhGuincho(int id, bool online) => id == SlotGuincho(online);

        internal static bool Civil(int id) => id is >= 0 and < CostaVehicle.GarageSize && id != 3 &&
            CostaDealership.FindListing(id, out _);

        internal static bool Alinhar(Vector3 guincho, float rumo, float tamanhoGuincho,
            Vector3 alvo, float rumoAlvo, float tamanhoAlvo, out Vector3 encaixe)
        {
            encaixe = default;
            if (!float.IsFinite(guincho.sqrMagnitude) || !float.IsFinite(alvo.sqrMagnitude) ||
                !float.IsFinite(rumo) || !float.IsFinite(rumoAlvo) || !(tamanhoGuincho > 0f && tamanhoAlvo > 0f) ||
                Mathf.Abs(Mathf.DeltaAngle(rumo, rumoAlvo)) > 16f)
                return false;
            var giro = Quaternion.Euler(0f, rumo, 0f);
            var delta = alvo - guincho;
            float recuo = -Vector3.Dot(delta, giro * Vector3.forward);
            float lateral = Vector3.Dot(delta, giro * Vector3.right);
            float minimo = (tamanhoGuincho + tamanhoAlvo) * .5f + .43f;
            if (recuo < minimo || recuo > minimo + 1.10f || Mathf.Abs(lateral) > .58f || Mathf.Abs(delta.y) > .25f)
                return false;
            encaixe = new(lateral, 0f, -recuo);
            return true;
        }

        internal static bool Posicao(Vector3 guincho, float rumo, Vector3 encaixe, Vector3 anterior,
            out Vector3 proximo)
        {
            proximo = guincho + Quaternion.Euler(0f, rumo, 0f) * encaixe;
            // Um salto do cavalo ou correção abrupta desengata. Não teleporta
            // o segundo carro a partir do pacote de movimento do primeiro.
            return float.IsFinite(proximo.sqrMagnitude) && Mathf.Abs(proximo.y - anterior.y) < .37f &&
                (proximo - anterior).sqrMagnitude <= 2.75f * 2.75f;
        }

        [Serializable]
        internal sealed class Vista
        {
            public int id, f, a, t, g, s;
            // f: 1 = aguarda o dono; 2 = engatado. a: 1 dono, 2 motorista.
        }
    }
}
