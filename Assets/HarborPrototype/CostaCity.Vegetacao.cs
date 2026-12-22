using UnityEngine;
using Perfil = CostaLivre.HarborBlockout.PerfilLitoral;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        private static readonly Color FolhaDeAmendoeira = new(.20f,.44f,.29f);
        private static readonly Color BrotoClaro = new(.46f,.62f,.27f);

        // Copa horizontal de amendoeira-da-praia em três estratos. A versão
        // leve só dispensa galhos finos; tronco e altura livre não mudam.
        private void Amendoeira(Vector3 p, int variedade)
        {
            float h = 2.78f+.22f*(variedade%3);
            art.Box("Tronco de amendoeira",p+Vector3.up*(h*.5f),new(.28f,h,.28f),Argila,true);
            var alto = p+Vector3.up*h;
            // Os extremos afilados das copas se interpenetram. O centro de
            // cada lote, os limites externos e a altura do topo continuam
            // dentro do volume antigo, sem colisor extra ou transparências.
            Estrato(alto-Vector3.up*.17f,1.78f,.72f,FolhaDeAmendoeira,false);
            Estrato(alto+Vector3.up*.26f,1.79f,.73f,Musgo,true);
            Estrato(alto+new Vector3(.19f,.73f,.08f),1.12f,.65f,variedade%3==1?Musgo:BrotoClaro,false);
            if (RuaLeve) return;
            for (int i=0;i<4;i++)
            {
                float t = i*(.5f*Mathf.PI)+variedade;
                var ramo = alto+new Vector3(1.3f*Mathf.Cos(t),.24f,1.3f*Mathf.Sin(t));
                art.TravessaLitoral(alto-Vector3.up*.67f,ramo,.134f,.122f,Argila);
                Estrato(ramo,.64f,.39f,i%2==0?FolhaDeAmendoeira:BrotoClaro,i%2==0);
            }

            void Estrato(Vector3 baseDaCopa, float raio, float altura, Color cor, bool inverter)
            {
                if (!art.MontarNaRua("CidadeFlora", "Amendoeira", baseDaCopa, cor, inverter,
                    new Vector3(raio,altura,raio)))
                    art.FusteLitoral(baseDaCopa,raio/1.44f,altura,cor,Perfil.Copa);
            }
        }

        private void CanteiroDeRestinga(Vector3 p, int semente)
        {
            int n = RuaLeve ? 1 : 3;
            for(int i=0;i<n;i++)
            {
                float lado = (i+semente)%2 == 0 ? -1 : 1;
                // No perfil leve há um só pé; o pendão nasce nessa mesma roseta.
                Vector3 muda = i==0 ? p : p+new Vector3(.36f*lado,0,.46f*(i-1));
                art.Restinga(muda, semente+i);
                // Um pendão central mais alto e os brotos baixos abertos em leque.
                float altura = i == 0 ? .74f + .020f * (semente % 3) : .515f + .09f * ((i + semente) % 3);
                float desvioZ = i == 0 ? .055f * lado : i == 1 ? -.105f : .125f;
                var pendao = muda + new Vector3((i == 0 ? .075f : .18f) * lado, altura, desvioZ);
                art.TravessaLitoral(muda,pendao,.034f,.034f,Musgo);
                art.FusteLitoral(pendao,.062f,.16f,i%2==0?Brass:Terracotta,Perfil.Afunilado);
            }
        }

        private void RecuperarRestinga(bool ilha)
        {
            if (ilha)
            {
                Palm(new(176.1f,0,52.2f),litoral:true);
                Amendoeira(new(169.2f,0,58.3f),4);
                CanteiroDeRestinga(new(169,0,52f),2);
                CanteiroDeRestinga(new(176.45f,0,77.4f),6);
                CanteiroDeRestinga(new(176.7f,0,65.8f),3);
                return;
            }
            Palm(new(45.3f,0,14.7f),litoral:true);
            Palm(new(74.2f,0,19.6f),litoral:true);
            Amendoeira(new(63.9f,0,19.1f),2);
            for(int i=0;i<5;i++)
            {
                CanteiroDeRestinga(new(49.1f+i*1.45f,.012f,8.78f+.26f*(i%3)),i);
                CanteiroDeRestinga(new(69.5f+i*1.24f,.012f,11.67f+.36f*(i%2)),i+4);
            }
        }

        private void ArborizarParque(Rect area, bool bosque)
        {
            // Preservar os eixos livres em x=42,50 e x=47,14 e a travessa
            // para o marco central. As copas não usam Collider.
            float z = area.yMin, x = area.center.x;
            for(int i=0;i<5;i++)
            {
                float linha = z+5.6f+i*9.5f+(i>=2 ? 4f : 0f);
                Vector3 pe = new(x-4.94f,.02f,linha);
                if (bosque) Amendoeira(pe,i);
                else if (i%2==0) Palm(pe,litoral:true);
                else Tree(pe);
                CanteiroDeRestinga(pe+Vector3.forward*.93f,i);
            }
            for(int i=0;i<5;i++)
            {
                var p = new Vector3(x+2.61f,.02f,z+8.8f+i*6.8f);
                CanteiroDeRestinga(p,i+3);
                if(i==0 || i==3)
                    Tree(p+Vector3.forward*1.12f);
            }
        }
    }
}
