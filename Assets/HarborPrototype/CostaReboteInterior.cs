using UnityEngine;

namespace CostaLivre
{
    // Uma única aproximação do preenchimento refletido no piso para quem
    // está na sala. A fonte ilumina também personagens com o shader Lit
    // normal, respeita o interruptor e não muda o ambiente global.
    internal sealed class CostaReboteInterior
    {
        private Light fonte;
        private Vector3 pos, alvoPos;
        private Color cor = Color.white, alvoCor = Color.white;
        private float brilho, alvoBrilho;

        internal void Amostrar(CostaInteriorPlan p, int nivel, Light[] teto, Vector3 espectador)
        {
            if (p == null || teto == null || !p.Contains(espectador) ||
                Mathf.Abs(p.Y(nivel) - espectador.y) > 1.45f)
            {
                alvoBrilho = 0f;
                return;
            }
            float borda = Mathf.Min(Mathf.Min(espectador.x - p.Left, p.Right - espectador.x),
                Mathf.Min(espectador.z - p.Front, p.Back - espectador.z));
            Light a = teto[0], b = teto[1];
            Light l = !a.enabled || b.enabled && (espectador - b.transform.position).sqrMagnitude <
                (espectador - a.transform.position).sqrMagnitude ? b : a;
            Vector3 foco = l.transform.position;
            alvoPos = new Vector3(foco.x, p.Y(nivel) + .28f, foco.z);
            alvoBrilho = l.enabled ? CostaLuzDetalhe.ReboteDoPiso(borda, l.intensity) : 0f;
            Color pigmento = p.Purpose is CostaInteriorPlan.Use.Hotel or CostaInteriorPlan.Use.Apartment
                or CostaInteriorPlan.Use.Restaurant ? new Color(.92f, .72f, .54f) : new Color(.80f, .85f, .88f);
            alvoCor = Color.Lerp(l.color, pigmento, .41f);
        }

        internal void Atualizar(Transform pai, bool habilitado, float dt)
        {
            if (!habilitado) alvoBrilho = 0f;
            float rapidez = 1f - Mathf.Exp(-8f * Mathf.Clamp(dt, 0f, .12f));
            if ((alvoPos - pos).sqrMagnitude > 36f) { brilho = 0f; pos = alvoPos; cor = alvoCor; }
            brilho = Mathf.Lerp(brilho, alvoBrilho, rapidez);
            if (brilho <= .013f)
            {
                if (fonte != null) fonte.enabled = false;
                return;
            }
            pos = Vector3.Lerp(pos, alvoPos, rapidez);
            cor = Color.Lerp(cor, alvoCor, rapidez);
            if (fonte == null)
            {
                var go = new GameObject("Rebote local do piso");
                go.transform.SetParent(pai, false);
                fonte = go.AddComponent<Light>();
                fonte.type = LightType.Point;
                fonte.range = 3.65f;
                fonte.shadows = LightShadows.None;
            }
            fonte.transform.position = pos;
            fonte.intensity = brilho;
            fonte.color = cor;
            fonte.enabled = true;
        }

        internal void Liberar()
        {
            if (fonte != null) Object.Destroy(fonte.gameObject);
        }
    }
}
