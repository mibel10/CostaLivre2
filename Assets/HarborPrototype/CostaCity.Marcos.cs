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

        // Um sol quadrado interrompe a linha da maré. Mesma assinatura de
        // orientação na ilha (face -Z) e nos parques (face +X), sem novo atlas.
        private void PlacaDaMare(string legenda, Vector3 face, bool ilha)
        {
            Vector3 frente = ilha ? Vector3.forward * -1 : Vector3.right;
            Vector3 lado = ilha ? Vector3.right : Vector3.forward;
            Vector3 Tamanho(float largura, float altura, float fundo) =>
                ilha ? new(largura, altura, fundo) : new(fundo, altura, largura);

            art.BatchDecoration(face, Tamanho(2.18f,.39f,.05f), Marinho);
            art.Sign(legenda, face + frente*.035f + Vector3.up*.05f,.107f,LinenSign,ilha ? 0 : -90);
            var linha = face + frente*.033f - Vector3.up*.115f;
            for (int s = -1; s <= 1; s += 2)
                art.BatchDecoration(linha + lado*(s*.526f),Tamanho(.89f,.025f,.019f),Brass);
            art.BatchDecoration(linha,Tamanho(.09f,.09f,.021f),AreiaQuente);
        }

        private void FarolDoCobre()
        {
            var eixo = new Vector3(174.6f,0,71.5f);
            bool leve = RuaLeve;
            art.Box("Farol do Cobre",eixo+Vector3.up*1.06f,new(2.54f,2.12f,2.54f),AreiaQuente,true);
            art.Box("Núcleo do farol",eixo+Vector3.up*5.7f,new(.96f,7.2f,.96f),Stone,true);
            art.BatchDecoration(eixo+new Vector3(0,.84f,-1.29f),new(.89f,1.68f,.07f),Brisa);
            PlacaDaMare("FAROL DO COBRE",eixo+new Vector3(0,1.9f,-1.29f),true);
            if (!leve)
            {
                for (int s = -1; s <= 1; s += 2)
                    art.BatchDecoration(eixo+new Vector3(s*.47f,.84f,-1.3f),new(.073f,1.68f,.087f),Marinho);
                art.BatchDecoration(eixo+new Vector3(0,1.31f,-1.33f),new(.56f,.28f,.04f),Marinho);
                art.BatchDecoration(eixo+new Vector3(.32f,.81f,-1.335f),new(.084f,.15f,.048f),Brass);
            }
            art.FusteLitoral(eixo+Vector3.up*2.1f,1.52f,.2f,Marinho);
            art.FusteLitoral(eixo+Vector3.up*2.3f,1.26f,6.92f,LinenSign,Perfil.Afunilado);
            // Duas faixas largas e uma cinta fina. Mesmo ritmo em telas pequenas.
            art.FusteLitoral(eixo+Vector3.up*3.1f,1.25f,1.01f,Brisa);
            art.FusteLitoral(eixo+Vector3.up*5.26f,1.11f,1.01f,Marinho);
            art.FusteLitoral(eixo+Vector3.up*8.89f,.94f,.32f,Brass);
            art.FusteLitoral(eixo+Vector3.up*9.2f,1.62f,.31f,Marinho);
            // O antigo núcleo de raio .91 atravessava as faces da lente (meia
            // largura .88). Agora fica por dentro e a emissão forma uma faixa.
            art.FusteLitoral(eixo+Vector3.up*9.51f,.72f,1.92f,Marinho);
            art.NeonTrim(eixo+Vector3.up*10.5f,new(1.76f,1.25f,1.76f),NeonGold);
            // Duas soleiras de cobre e quatro caixilhos ligam a lanterna
            // à cobertura. A faixa emissiva e o feixe existente não mudam.
            art.BatchDecoration(eixo+Vector3.up*9.86f,new(1.84f,.10f,1.84f),Brass);
            art.BatchDecoration(eixo+Vector3.up*11.14f,new(1.84f,.10f,1.84f),Brass);
            int n = leve ? 4 : 8;
            Vector3 Guarda(int i)
            {
                float a = 2*Mathf.PI*(i%n)/n + (leve ? Mathf.PI*.25f : 0);
                return eixo+new Vector3(1.305f*Mathf.Cos(a),10.34f,1.305f*Mathf.Sin(a));
            }
            for(int i=0;i<n;i++)
            {
                var topo = Guarda(i);
                // Nos dois perfis os quatro cantos sustentam a cobertura.
                // Na versão leve, o corrimão quadrado fica fora da lente.
                bool canto = leve || i%2==1;
                float altura = canto ? 1.94f : .86f;
                float largura = canto ? .125f : .075f;
                art.BatchDecoration(topo+Vector3.up*(altura*.5f-.84f),new(largura,altura,largura),Marinho);
                art.TravessaLitoral(topo,Guarda(i+1),.065f,.063f,Brass);
            }
            art.FusteLitoral(eixo+Vector3.up*11.42f,1.43f,1.02f,Brisa,Perfil.Tenda);
            art.FusteLitoral(eixo+Vector3.up*12.44f,.09f,.92f,Brass);
            if (!leve)
            {
                Vector3 cataVento = eixo+Vector3.up*13.19f;
                var bico = cataVento + new Vector3(.83f,0,.13f);
                art.TravessaLitoral(cataVento-Vector3.right*.49f,bico,.082f,.083f,Marinho);
                for(int s=-1;s<=1;s+=2)
                    art.TravessaLitoral(cataVento+new Vector3(.39f,s*.22f,.06f),bico,.078f,.086f,Marinho);
            }
        }

        private static Vector3 BaseDoMarco(Rect area) => new(area.center.x-4.38f,0,area.yMin+25);
        internal static Vector3 MarcoParaPostal(int indice) => BaseDoMarco(ParqueRegional(indice)) +
            Vector3.up*(indice==1?3.22f:3.93f);

        private void MarcoDoParque(Rect area, bool bosque)
        {
            Vector3 baseDaObra = BaseDoMarco(area);
            art.Box("Base do monumento",baseDaObra+Vector3.up*.42f,new(1.91f,.84f,2.43f),AreiaQuente,true);
            art.BatchDecoration(baseDaObra+Vector3.up*.902f,new(2.04f,.13f,2.55f),Marinho);
            PlacaDaMare(bosque ? "ASTROLÁBIO DO SAL" : "VELAS DO POENTE",
                baseDaObra+new Vector3(.972f,.448f,0),false);
            if (bosque) AstrolabioDoSal(baseDaObra);
            else VelasDoPoente(baseDaObra);
        }

        private void AstrolabioDoSal(Vector3 p)
        {
            Vector3 centro = p+Vector3.up*3.22f;
            art.Box("Eixo do astrolábio",p+Vector3.up*2.12f,new(.27f,2.38f,.27f),Marinho,true);
            art.FusteLitoral(centro-Vector3.up*.31f,.396f,.62f,Brass);
            art.TravessaLitoral(Equador(0),Equador(Mathf.PI),.115f,.122f,Marinho);
            int n = RuaLeve ? 12 : 24;
            Vector3 meridiano = Meridiano(0f), equador = Equador(0f);
            for (int i=0;i<n;i++)
            {
                float b = (i+1)*2f*Mathf.PI/n;
                Vector3 proximoMeridiano = Meridiano(b), proximoEquador = Equador(b);
                bool cardinal = i%(n/4)==0;
                // As juntas cardeais ganham latão natural, usando a mesma
                // paleta e sem novos vértices ou efeitos de luz.
                art.TravessaLitoral(meridiano,proximoMeridiano,.163f,.163f,Marinho);
                art.TravessaLitoral(equador,proximoEquador,.106f,.106f,cardinal ? Brass : Brisa);
                if (cardinal || (n==24 && i%2==0))
                    art.TravessaLitoral(meridiano,Vector3.Lerp(centro,meridiano,cardinal ? .77f : .89f),
                        cardinal ? .116f : .071f,.089f,Brass);
                meridiano = proximoMeridiano;
                equador = proximoEquador;
            }
            // Agulha em diagonal: o mostrador continua legível sem depender
            // da cor; o equador oval não vira um risco visto da alameda.
            var ponta = centro+new Vector3(.48f,2f,1.69f);
            var raiz = centro+new Vector3(.35f,1.45f,1.23f);
            art.TravessaLitoral(centro-new Vector3(.39f,1.62f,1.37f),ponta,.142f,.162f,Brass);
            for(int s=-1;s<=1;s+=2)
                art.TravessaLitoral(raiz+new Vector3(s*.052f,s*.223f,-s*.26f),ponta,.118f,.133f,Brass);
            Vector3 Meridiano(float a) => centro+new Vector3(.54f*Mathf.Cos(a),2.25f*Mathf.Cos(a),2.24f*Mathf.Sin(a));
            Vector3 Equador(float a) => centro+new Vector3(1.22f*Mathf.Cos(a),.79f*Mathf.Cos(a)-.48f*Mathf.Sin(a),1.58f*Mathf.Sin(a));
        }

        private void VelasDoPoente(Vector3 p)
        {
            art.Box("Mastro das velas",p+Vector3.up*3.93f,new(.21f,6.06f,.21f),Marinho,true);
            bool leve = RuaLeve;
            for (int lado=-1; lado<=1; lado+=2)
            {
                Vector3 pe = p+new Vector3(0,.96f,lado*.88f);
                Vector3 topo = p+Vector3.up*(lado<0?5.14f:6.88f);
                Vector3 punho = p+new Vector3(.21f,2.48f,lado*2.05f);
                int n = leve ? 6 : 10;
                // A dobra central dá volume ao pano. Todas as nervuras tocam
                // as duas travessas mesmo de perfil, sem pontas flutuantes.
                var dobra = Vector3.Lerp(pe,punho,.5f)+new Vector3(.46f,-.1f,0);
                Vector3 avancada = topo+new Vector3(0,-.87f,lado*.78f);
                art.TravessaLitoral(pe,dobra,.11f,.16f,Brass);
                art.TravessaLitoral(dobra,punho,.11f,.16f,Brass);
                art.TravessaLitoral(pe,p+Vector3.up*.96f,.108f,.12f,Marinho);
                for (int i=0;i<=n;i++)
                {
                    float t=(float)i/n;
                    var nervura = t<=.5f ? Vector3.Lerp(pe,dobra,t*2) : Vector3.Lerp(dobra,punho,t*2-1);
                    var cabeca = Vector3.Lerp(topo,avancada,t);
                    bool borda = i==0 || i==n;
                    art.TravessaLitoral(nervura,cabeca,borda ? .135f : .098f,borda ? .132f : leve ? .115f : .081f,
                        borda ? Marinho : i==n/2 ? Brass : lado<0 ? Terracotta : Brisa);
                }
                art.TravessaLitoral(topo,avancada,.129f,.122f,Brass);
            }
        }
    }
}
