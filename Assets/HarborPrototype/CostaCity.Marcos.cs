using UnityEngine;
using Perfil = CostaLivre.HarborBlockout.PerfilLitoral;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // Pontos de visita no chão, do lado observável dos monumentos,
        // nunca dentro da torre, pedestal ou placa.
        internal static readonly Vector3 VisitaFarol = new(174.6f,0,68f);
        internal static Vector3 VisitaDaAlameda(int indice) => new(40.8f,0,ParqueRegional(indice).yMin+25);

        private void FarolDoCobre()
        {
            var eixo = new Vector3(174.6f,0,71.5f);
            art.Box("Farol do Cobre",eixo+Vector3.up*1.06f,new(2.54f,2.12f,2.54f),Argila,true);
            art.Box("Núcleo do farol",eixo+Vector3.up*5.7f,new(.96f,7.2f,.96f),Stone,true);
            art.BatchDecoration(eixo+new Vector3(0,.84f,-1.29f),new(.89f,1.68f,.07f),Marinho);
            art.Sign("FAROL DO COBRE",eixo+new Vector3(0,1.91f,-1.306f),.10f,LinenSign);
            art.FusteLitoral(eixo+Vector3.up*2.1f,1.52f,.2f,Marinho);
            art.FusteLitoral(eixo+Vector3.up*2.3f,1.26f,6.92f,LinenSign,Perfil.Afunilado);
            for (int i=0;i<3;i++)
                art.FusteLitoral(eixo+Vector3.up*(3.1f+i*2f),1.25f-i*.123f,.69f,Terracotta);
            art.FusteLitoral(eixo+Vector3.up*9.2f,1.62f,.31f,Brisa);
            art.FusteLitoral(eixo+Vector3.up*9.51f,.91f,1.92f,Marinho);
            // Lente emissiva partilhada, sem refletor ou Update individual.
            art.NeonTrim(eixo+Vector3.up*10.5f,new(1.76f,1.25f,1.76f),NeonGold);
            int n = RuaLeve ? 4 : 8;
            for(int i=0;i<n;i++)
            {
                float a = 2*Mathf.PI*i/n;
                art.BatchDecoration(eixo+new Vector3(1.39f*Mathf.Cos(a),9.93f,1.39f*Mathf.Sin(a)),
                    new(.067f,.84f,.067f),Zinco);
            }
            art.FusteLitoral(eixo+Vector3.up*11.42f,1.33f,1.02f,Brisa,Perfil.Tenda);
            art.FusteLitoral(eixo+Vector3.up*12.44f,.09f,.92f,Brass);
        }

        private void MarcoDoParque(Rect area, bool bosque)
        {
            Vector3 baseDaObra = new(area.center.x-4.38f,0,area.yMin+25);
            art.Box("Base do monumento",baseDaObra+Vector3.up*.42f,new(1.91f,.84f,2.43f),Marinho,true);
            art.BatchDecoration(baseDaObra+Vector3.up*.902f,new(2.04f,.13f,2.55f),Brass);
            art.Sign(bosque ? "ASTROLÁBIO DO SAL" : "VELAS DO POENTE",
                baseDaObra+new Vector3(.973f,.55f,0),.107f,LinenSign,-90);
            if (bosque) AstrolabioDoSal(baseDaObra);
            else VelasDoPoente(baseDaObra);
        }

        private void AstrolabioDoSal(Vector3 p)
        {
            Vector3 centro = p+Vector3.up*3.22f;
            art.Box("Eixo do astrolábio",p+Vector3.up*2.12f,new(.27f,2.38f,.27f),Brisa,true);
            art.FusteLitoral(centro-Vector3.up*.38f,.57f,.76f,Brass);
            int n = RuaLeve ? 12 : 24;
            for (int i=0;i<n;i++)
            {
                float a = i*2f*Mathf.PI/n, b = (i+1)*2f*Mathf.PI/n;
                art.TravessaLitoral(Meridiano(a),Meridiano(b),.14f,.14f,Brass);
                art.TravessaLitoral(Equador(a),Equador(b),.093f,.093f,Brisa);
                if (i%(n/12)==0)
                    art.TravessaLitoral(Meridiano(a),Vector3.Lerp(centro,Meridiano(a),.87f),.065f,.073f,LinenSign);
            }
            Vector3 Meridiano(float a) => centro+new Vector3(.54f*Mathf.Cos(a),2.25f*Mathf.Cos(a),2.24f*Mathf.Sin(a));
            Vector3 Equador(float a) => centro+new Vector3(1.22f*Mathf.Cos(a),.61f*Mathf.Sin(a),1.58f*Mathf.Sin(a));
        }

        private void VelasDoPoente(Vector3 p)
        {
            art.Box("Mastro das velas",p+Vector3.up*3.93f,new(.21f,6.06f,.21f),LinenSign,true);
            for (int lado=-1; lado<=1; lado+=2)
            {
                Vector3 pe = p+new Vector3(0,.96f,lado*.88f);
                Vector3 topo = p+Vector3.up*(lado<0?5.14f:6.88f);
                Vector3 punho = p+new Vector3(.21f,2.48f,lado*2.05f);
                int n = RuaLeve ? 6 : 10;
                art.TravessaLitoral(pe,punho,.11f,.16f,Brass);
                for (int i=0;i<=n;i++)
                {
                    float t=(float)i/n;
                    var nervura = Vector3.Lerp(pe,punho,t) + new Vector3(.55f*Mathf.Sin(t*Mathf.PI),0,0);
                    art.TravessaLitoral(nervura,topo,.098f,.087f,
                        i==n ? LinenSign : lado<0 ? Terracotta : Turquoise);
                }
            }
        }
    }
}
