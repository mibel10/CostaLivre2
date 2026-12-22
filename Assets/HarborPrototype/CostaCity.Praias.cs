using System.Collections.Generic;
using UnityEngine;
using Floor = CostaLivre.CostaAcousticScene.Floor;
using Perfil = CostaLivre.HarborBlockout.PerfilLitoral;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // O antigo destino "praia" (42,18) caía no mar atrás da muralha.
        // Cada trecho encontra a cidade em z=22. A barca termina em x=38,7.
        internal static readonly Rect[] Areais =
        {
            new(40,12,8,10), new(48,6,20,16), new(68,9,8,13)
        };

        internal static bool NaPraia(Vector3 ponto)
        {
            var pos = new Vector2(ponto.x, ponto.z);
            foreach (var faixa in Areais)
                if (faixa.Contains(pos)) return true;
            return false;
        }

        private static readonly Color AreiaQuente = new(.87f,.75f,.53f);
        private static readonly Color AreiaUmida = new(.66f,.53f,.36f);

        private IEnumerable<float> MontarPraias(CostaWorldBuildSlice fatia)
        {
            Edge(25, Areais[0].xMin, 22);
            Edge(Areais[Areais.Length-1].xMax, 78, 22);
            float limite = 22f;
            for (int i = 0; i < Areais.Length; i++)
            {
                Rect r = Areais[i];
                var piso = art.Box("Praia das Velas", new(r.center.x,-.25f,r.center.y),
                    new(r.width,.5f,r.height), AreiaQuente, true, "AreiaExposta");
                art.MarkFootFloor(piso, Floor.Sand);
                art.LeitoDeAreia(new(r.xMin, 0, r.yMin), new(r.xMax, 0, r.yMin), Vector3.back, AreiaUmida);
                BordaDaPraia(new(r.xMin,0,limite), new(r.xMin,0,r.yMin));
                BordaDaPraia(new(r.xMin,0,r.yMin), new(r.xMax,0,r.yMin));
                limite = r.yMin;
                art.PisoLiso(r.center.x,r.yMin+1.02f,r.width,2.04f,AreiaUmida);
                // Relevo que mergulha no mar, externo ao espaço caminhável.
                for (float x = r.xMin + 1; x < r.xMax; x += 2f)
                {
                    float raio = 1.1f + .16f * ((int)x % 5);
                    art.FusteLitoral(new(x,-.94f,r.yMin-.42f),raio,.84f,AreiaUmida,Perfil.Afunilado);
                }
                if (fatia.Exhausted) { yield return .18f * (i + 1); fatia.BeginFrame(); }
            }
            float leste = Areais[Areais.Length-1].xMax;
            BordaDaPraia(new(leste,0,limite),new(leste,0,22));

            // A passarela alinhada com a avenida 67 deixa a área da missão a oeste livre.
            Passadeira(new(67f,0,16f),2.1f,12f);
            Passadeira(new(60f,0,11.1f),11.9f,1.8f);
            Sombrinha(51,15.3f,Terracotta);
            Sombrinha(57,17.5f,Turquoise);
            Sombrinha(62,14.7f,Brass);
            Sombrinha(72.3f,17.2f,Brisa);
            if (fatia.Exhausted) { yield return .68f; fatia.BeginFrame(); }
            RecuperarRestinga(ilha:false);
            if (fatia.Exhausted) { yield return .78f; fatia.BeginFrame(); }

            // A praia oriental da Ilha das Garças usa o próprio solo de areia
            // da vila; não duplicar o collider, a rampa do barco ou a poça.
            Vector3 inicioDaIlha = new(178.6f, 0, 48f), fimDaIlha = new(178.6f, 0, 81f);
            art.RegistrarLinhaDoMar(inicioDaIlha, fimDaIlha);
            art.LeitoDeAreia(inicioDaIlha, fimDaIlha, Vector3.right, AreiaUmida);
            Passadeira(new(169f,0,62f),13f,1.65f);
            Passadeira(new(174.6f,0,66f),1.8f,6.35f);
            Sombrinha(170.7f,55.3f,Brisa);
            Sombrinha(173f,74.7f,Terracotta);
            if (fatia.Exhausted) { yield return .90f; fatia.BeginFrame(); }
            RecuperarRestinga(ilha:true);
            FarolDoCobre();
            for (int i=0;i<2;i++)
                art.PisoLiso(177.9f,56.875f+15.25f*i,1.68f,15.25f,AreiaUmida);
            for (int i = 0; i < 12; i++)
                art.FusteLitoral(new(179.55f,-1f,50.4f+2.55f*i),1.65f+.23f*(i%3),
                    .86f-.075f*(i%4),i%3==0 ? PedraDaSerra : AreiaUmida,Perfil.Afunilado);
        }

        private void Passadeira(Vector3 centro, float largura, float fundo)
        {
            art.MarkFootFloor(art.Box("Estrado do litoral",centro + Vector3.up*.027f,
                new(largura,.054f,fundo), LinenSign, surface:"CaisMadeiraExposta",
                tiling:new Vector2(largura*.52f,fundo*.52f)), Floor.Wood);
        }

        private void BordaDaPraia(Vector3 inicio, Vector3 fim)
        {
            // Mesmos pontos da borda visível em ambos os perfis. Só uma
            // descrição para o shader; os colisores abaixo continuam iguais.
            art.RegistrarLinhaDoMar(inicio, fim);
            // Mesma altura de contenção do restante da marina, sem estender
            // o avental de terra do guarda-corpo rodoviário sobre a baía.
            Vector3 meio = (inicio+fim)*.5f, d = fim-inicio;
            Vector3 tamanho = new(Mathf.Abs(d.x)+.17f,2.3f,Mathf.Abs(d.z)+.17f);
            var baliza = new GameObject("Limite de banho");
            baliza.transform.SetParent(root,false);
            baliza.transform.localPosition = meio+Vector3.up*1.15f;
            baliza.AddComponent<BoxCollider>().size = tamanho;
            art.AddNavigationBox(baliza.transform.position,Quaternion.identity,tamanho);
            int n = Mathf.CeilToInt(d.magnitude/2.7f);
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = inicio + d * ((float)i/n);
                art.BatchDecoration(p+Vector3.up*.51f, new(.16f,1.02f,.16f),Argila);
                art.BatchDecoration(p+Vector3.up*1.064f, new(.18f,.092f,.18f),LinenSign);
                if (i == n) continue;
                Vector3 a = p+Vector3.up*.91f, b = a+d/n, c = (a+b)*.5f-Vector3.up*.15f;
                art.TravessaLitoral(a,c,.046f,.046f,Pavement);
                art.TravessaLitoral(c,b,.046f,.046f,Pavement);
            }
        }

        private void Sombrinha(float x,float z,Color lona)
        {
            var p = new Vector3(x,0,z);
            art.Box("Haste do guarda-sol",p+Vector3.up*1.14f,new(.11f,2.28f,.11f),Argila,true);
            art.FusteLitoral(p+Vector3.up*2.24f,1.42f,.40f,lona,Perfil.Tenda);
            art.FusteLitoral(p+Vector3.up*2.09f,1.42f,.15f,LinenSign,Perfil.SaiaTenda);
            art.PisoLiso(x+.74f,z,.76f,1.9f,lona,9f);
            if (RuaLeve) return;
            for (int i=0;i<5;i++)
            {
                float t = i * (Mathf.PI * .4f);
                // A costura acompanha um vinco do tecido em vez de flutuar acima do topo.
                Vector3 eixo = new(Mathf.Cos(t), 0, Mathf.Sin(t));
                art.TravessaLitoral(p + eixo * .174f + Vector3.up * 2.648f,
                    p + eixo * 1.404f + Vector3.up * 2.248f, .06f, .032f, LinenSign);
            }
        }
    }
}
