using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly Light[] luzesDaOrla = new Light[2];
        private readonly Renderer[] fachadasDaOrla = new Renderer[12];
        private MaterialPropertyBlock brilhoDaOrla;
        private static readonly Color[] CoresDaOrla =
        {
            new(.08f, .76f, .65f), new(.24f, .56f, 1f),
            new(1f, .49f, .18f), new(.94f, .22f, .53f)
        };

        private void MontarOrlaNoturna()
        {
            brilhoDaOrla = new MaterialPropertyBlock();
            for (int i = 0; i < HarborBlockout.WarehouseCenters.Length; i++)
            {
                Vector2 centro = HarborBlockout.WarehouseCenters[i];
                float frente = centro.y - 4.48f;
                Color cor = CoresDaOrla[i];
                for (int janela = 0; janela < 3; janela++)
                {
                    Vector3 ponto = new(centro.x - 3.65f + janela * 1.38f, 1.64f, frente);
                    var vidro = harbor.Box("Vidro iluminado da orla", ponto, new(1.16f, 1.1f, .05f), cor,
                        bake: false, finish: HarborBlockout.Finish.Glass).GetComponent<Renderer>();
                    vidro.sharedMaterial = harbor.RunningLightMaterial(vidro.sharedMaterial);
                    fachadasDaOrla[i * 3 + janela] = vidro;
                }
                harbor.NeonTrim(new Vector3(centro.x - 1.85f, 2.94f, frente), new(4.22f, .055f, .06f), cor);
                harbor.NeonTrim(new Vector3(centro.x - 1.85f, 2.28f, frente), new(4.22f, .055f, .06f), cor);
                if (i >= luzesDaOrla.Length)
                    continue;
                var luz = new GameObject("Luz de fachada da orla").AddComponent<Light>();
                luz.transform.SetParent(transform, false);
                luz.transform.position = new Vector3(centro.x, 4.7f, frente - 5.3f);
                luz.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -.5f, 1f));
                luz.type = LightType.Spot;
                luz.range = 15f;
                luz.spotAngle = 96f;
                luz.color = Color.Lerp(cor, Color.white, .48f);
                luz.enabled = false;
                luzesDaOrla[i] = luz;
            }
        }

        private void IluminarOrla(float noite, Vector3 vista, int preset)
        {
            for (int i = 0; i < fachadasDaOrla.Length; i++)
            {
                Renderer vidro = fachadasDaOrla[i];
                if (vidro == null)
                    continue;
                brilhoDaOrla.SetColor("_EmissionColor", CoresDaOrla[i / 3] * (noite * 1.65f));
                vidro.SetPropertyBlock(brilhoDaOrla);
            }
            int sombra = -1;
            float alcance = 30f * 30f;
            for (int i = 0; i < luzesDaOrla.Length; i++)
            {
                Light luz = luzesDaOrla[i];
                if (luz == null)
                    continue;
                float distancia = (luz.transform.position - vista).sqrMagnitude;
                luz.enabled = noite > .12f && preset > 0 && distancia < 53f * 53f;
                luz.intensity = noite * 2.4f;
                if (luz.enabled && preset >= 2 && distancia < alcance)
                {
                    alcance = distancia;
                    sombra = i;
                }
            }
            for (int i = 0; i < luzesDaOrla.Length; i++)
                if (luzesDaOrla[i] != null)
                    luzesDaOrla[i].shadows = i == sombra ? LightShadows.Hard : LightShadows.None;
        }
    }
}
