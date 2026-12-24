using System;

namespace CostaLivre
{
    // Perfil de deformação do acabamento CLV1. Coordenadas em metros no pivô
    // original; cada automóvel escolhe uma malha, nunca edita a dos vizinhos.
    internal static class CostaAvariaVisual
    {
        internal const int Variantes = 6;

        internal static int Lado(float x, float largura)
        {
            if (!float.IsFinite(x) || !(largura > 0f) || Math.Abs(x) <= .145f * largura) return 0;
            return x > 0f ? 1 : -1;
        }

        internal static int Perfil(float dano, int lado)
        {
            if (!(dano >= .10f)) return 0;
            return (dano < .50f ? 2 : 5) + Math.Clamp(lado, -1, 1);
        }

        internal static (float y, float z) Vinco(int perfil, bool frente, float x)
        {
            if (perfil < 1 || perfil > Variantes || !float.IsFinite(x)) return default;
            int lado = (perfil - 1) % 3 - 1;
            float grau = perfil <= 3 ? .48f : 1f;
            float distancia = (x - lado * .55f) / (lado == 0 ? .64f : .57f);
            float peso = Math.Max(0f, 1f - distancia * distancia);
            peso *= peso;
            // Dobra para dentro na batida; uma crista curta na borda pega a luz.
            // X permanece fixo: nenhuma inversão do eixo nem separação nas emendas.
            float vinco = grau * peso;
            return (-.068f * vinco, (frente ? -1f : 1f) * vinco * (.17f * peso - .062f));
        }

        internal static float Emissao(float dano, int lado, float x)
        {
            if (!float.IsFinite(dano) || !(dano > .18f)) return 1f;
            // Alguns modelos usam uma única peça central para a dupla de lanternas.
            // Preserve a luz oposta se o modelo possui duas peças.
            if (lado != 0 && x * lado < -.08f) return 1f;
            float t = Math.Clamp((dano - .18f) / .72f, 0f, 1f);
            return 1f - t * t * (3f - 2f * t) * (Math.Abs(x) < .08f && lado != 0 ? .50f : .90f);
        }

        internal static int EstagioDeFumaca(float saude01)
        {
            if (!float.IsFinite(saude01)) return 0;
            float s = Math.Clamp(saude01, 0f, 1f);
            return s <= .12f ? 4 : s <= .28f ? 3 : s <= .50f ? 2 : s <= .72f ? 1 : 0;
        }
    }
}
