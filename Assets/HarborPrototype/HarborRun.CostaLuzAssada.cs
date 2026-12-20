using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaRebotesDaConcessionaria rebotesDaConcessionaria;
        private CostaReflexosEspeciais reflexosEspeciais;
        private bool? suporteLuzAssada;
        private bool PermiteLuzAssadaCosta =>
            menu != null && menu.GraphicsPreset >= 2 && !HarborGraphics.PerfilLeveDoLauncher &&
            (suporteLuzAssada ??= CostaPacoteHd.Plataforma && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null);

        private void AtualizarLuzAssadaCosta(bool mundo,Vector3 olho,Vector3? olho2,float noite,float nuvens)
        {
            bool perfil=PermiteLuzAssadaCosta;
            if(!perfil)
            {
                if(rebotesDaConcessionaria!=null || reflexosEspeciais!=null) LiberarLuzAssadaCosta();
                return;
            }
            if(mundo)
            {
                rebotesDaConcessionaria ??= new CostaRebotesDaConcessionaria();
                reflexosEspeciais ??= new CostaReflexosEspeciais();
            }
            rebotesDaConcessionaria?.Atualizar(transform,mundo,olho,olho2,noite,nuvens);
            reflexosEspeciais?.AtualizarMundo(transform,mundo,olho,olho2,noite,nuvens);
        }

        private void ReflexoDaVitrineCosta(bool apresentar)
        {
            if(apresentar && PermiteLuzAssadaCosta)
            {
                reflexosEspeciais ??=new CostaReflexosEspeciais();
                reflexosEspeciais.ConfigurarEstudio(transform,PreviewSite,true);
            }
            else reflexosEspeciais?.ConfigurarEstudio(transform,PreviewSite,false);
        }

        private void LiberarLuzAssadaCosta()
        {
            rebotesDaConcessionaria?.Liberar();
            reflexosEspeciais?.Liberar();
            rebotesDaConcessionaria=null;
            reflexosEspeciais=null;
        }
    }
}
