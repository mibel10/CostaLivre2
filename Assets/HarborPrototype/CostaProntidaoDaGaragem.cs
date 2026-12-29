using System;

namespace CostaLivre
{
    internal static class CostaProntidaoDaGaragem
    {
        internal static int ProximaVista(int vista)=>vista switch
        {0=>1,1=>2,2=>3,3=>5,_=>0};
        internal static float FovDaVitrine(int vista)=>vista==5?34f:42f;

        internal static bool GiroManual(float inicial,float dx,float dy,out float giro)
        {
            giro=inicial;
            if(!float.IsFinite(inicial)||!float.IsFinite(dx)||!float.IsFinite(dy)||
                Math.Abs(dx)<8f||Math.Abs(dx)<Math.Abs(dy))return false;
            double angulo=((double)inicial-Math.Clamp(dx,-1600f,1600f)*.82d)%360d;
            giro=(float)(angulo<0d?angulo+360d:angulo);
            if(giro>=360f)giro=0f;
            return true;
        }

        internal struct TextoDaFicha
        {
            private string estado,velocidade,resultado;
            internal string Ler(string atual,string kmh)
            {
                if(resultado==null||!string.Equals(estado,atual,StringComparison.Ordinal)||
                    !string.Equals(velocidade,kmh,StringComparison.Ordinal))
                {
                    estado=atual;velocidade=kmh;resultado=(atual??"")+(kmh??"");
                }
                return resultado;
            }
        }

        internal struct TextoDeVelocidade
        {
            private int bits;
            private System.Globalization.CultureInfo cultura;
            private string texto;
            internal string Ler(float kmh)
            {
                if(!float.IsFinite(kmh)||kmh<0f)return "";
                int chave=BitConverter.SingleToInt32Bits(kmh);
                var atual=System.Globalization.CultureInfo.CurrentCulture;
                if(texto==null||bits!=chave||!Equals(cultura,atual))
                {
                    bits=chave;cultura=atual;
                    texto=$"  ·  {kmh:0} km/h";
                }
                return texto;
            }
        }

        internal static (float R,float G,float B) FundoDaVitrine(float r,float g,float b,bool moto)
        {
            float C(float v)=>float.IsFinite(v)?Math.Clamp(v,0f,1f):.5f;
            float luz=.2126f*C(r)+.7152f*C(g)+.0722f*C(b);
            float contraste=Math.Clamp((.25f-luz)/.25f,0f,1f);
            // Fundo fosco mais claro apenas para pintura escura. Sem outra
            // luz, pós-processamento, textura ou custo de sombra.
            return ((moto ? .065f:.075f)+.115f*contraste,
                (moto ? .085f:.095f)+.125f*contraste,(moto ? .105f:.115f)+.135f*contraste);
        }

        internal static bool ReusarModeloDaVitrine(bool vitrine,bool modelo,bool mesmoIndice,
            bool mesmoBuild,bool mesmoEstilo,bool mesmaPintura,bool mesmaOrla)=>
            vitrine&&modelo&&mesmoIndice&&mesmoBuild&&mesmoEstilo&&mesmaPintura&&mesmaOrla;

        internal static int OrdemDaSelecao(int[] indices,int total,int escolhido)
        {
            if(indices==null||total<0||total>indices.Length)return -1;
            for(int i=0;i<total;i++)if(indices[i]==escolhido)return i;
            return -1;
        }

        internal static bool NoFiltroDoCatalogo(int possuidos,int veiculo,int filtro)=>
            NoFiltroDoCatalogo((long)(uint)possuidos,veiculo,filtro);

        internal static bool NoFiltroDoCatalogo(long possuidos,int veiculo,int filtro)
        {
            if((uint)veiculo>=64u||filtro<0||filtro>2)return false;
            bool proprio=(possuidos&(1L<<veiculo))!=0;
            return filtro==0||filtro==1&&!proprio||filtro==2&&proprio;
        }

        // Retirada de perda total só no balcão, depois de uma vaga real
        // e posse confirmadas. Não restaura carro em chamas nem afinado
        // apenas parcialmente avariado, nem muda saldo/preparo/odômetro.
        internal static int GuicheMaisProximo(float x,float z,ReadOnlySpan<(float X,float Z)> guiches)
        {
            if(!float.IsFinite(x)||!float.IsFinite(z))return -1;
            double melhor=double.PositiveInfinity;int escolhido=-1;
            for(int i=0;i<guiches.Length;i++)
            {
                var p=guiches[i];
                if(!float.IsFinite(p.X)||!float.IsFinite(p.Z))continue;
                double dx=(double)p.X-x,dz=(double)p.Z-z,d2=dx*dx+dz*dz;
                if(d2<melhor){melhor=d2;escolhido=i;}
            }
            return escolhido;
        }

        internal static bool RecuperarPerdaTotal(bool destroco,bool emChamas,bool noGuiche,bool oficina)=>
            destroco&&!emChamas&&noGuiche&&!oficina;

        internal static bool FavoritoValido(int possuidos, int indice, int total) =>
            FavoritoValido((long)(uint)possuidos, indice, total);

        internal static bool FavoritoValido(long possuidos, int indice, int total) =>
            indice >= 0 && indice < total && indice < 64 && (possuidos & (1L << indice)) != 0;

        // Nunca leia a preparação instalada por outra pessoa na rua. O modo
        // de oficina compara somente o registro do carro próprio do slot solo.
        internal static long PreparoComparado(bool usarMeusAjustes,int possuidos,int indice,long[] mods)=>
            PreparoComparado(usarMeusAjustes,(long)(uint)possuidos,indice,mods);

        internal static long PreparoComparado(bool usarMeusAjustes,long possuidos,int indice,long[] mods)=>
            usarMeusAjustes&&mods!=null&&FavoritoValido(possuidos,indice,mods.Length)?mods[indice]:0L;

        // No online a réplica do carro físico pode pertencer a outro piloto.
        // A confirmação explícita da oficina continua sendo a fonte confiável.
        internal static long PreparoDaPrevia(bool online,int possuidos,int indice,long[] mods,long? confirmado)=>
            confirmado??PreparoComparado(!online,(long)(uint)possuidos,indice,mods);

        internal static long PreparoDaPrevia(bool online,long possuidos,int indice,long[] mods,long? confirmado)=>
            confirmado??PreparoComparado(!online,possuidos,indice,mods);

        internal const float ComparacaoTopo = 171f, ComparacaoLinha = 18f, ComparacaoRodape = 247f;
        internal static float ComparacaoY(int linha) => ComparacaoTopo + linha * ComparacaoLinha;

        internal static bool ComparacaoValida(int referencia, int selecionado, int total) =>
            referencia >= 0 && selecionado >= 0 && referencia < total && selecionado < total &&
            referencia != selecionado;

        internal enum Oficina { EsperarHost, EsperarVeiculo, Abrir, Recusada, SemSala, SemConfirmacao, SemSincronia }

        internal static Oficina EstadoDaOficina(bool online, bool indiceValido, int resposta,
            bool veiculoPronto, bool expirou)
        {
            if (!online || !indiceValido) return Oficina.SemSala;
            if (resposta < 0) return Oficina.Recusada;
            if (resposta == 1)
                return veiculoPronto ? Oficina.Abrir : expirou ? Oficina.SemSincronia : Oficina.EsperarVeiculo;
            return expirou ? Oficina.SemConfirmacao : Oficina.EsperarHost;
        }

        // Uma prévia estática só precisa de novo quadro após mudança de
        // carro/build, alternância de movimento ou perda da textura.
        internal struct QuadroDeVitrine
        {
            private bool pronto;
            private int carro;
            private long build;
            internal bool Precisa(bool fixo, bool textura, int veiculo, long ajuste) =>
                !fixo || !pronto || !textura || carro!=veiculo || build!=ajuste;
            internal void Publicar(bool fixo,bool textura,int veiculo,long ajuste)
            {
                pronto=fixo && textura;
                carro=veiculo;build=ajuste;
            }
            internal void Invalidar() => pronto=false;
        }

        internal struct QuadroDeAvatares
        {
            private bool pronto;
            private int pagina,foco;
            internal bool Precisa(bool imovel,bool textura,int novaPagina,int novoFoco,bool mudou) =>
                !imovel||!pronto||!textura||mudou||pagina!=novaPagina||foco!=novoFoco;
            internal void Publicar(bool imovel,bool textura,int novaPagina,int novoFoco)
            {
                pronto=imovel&&textura;
                pagina=novaPagina;foco=novoFoco;
            }
            internal void Invalidar()=>pronto=false;
        }

        internal static bool Marcavel(float x, float y, float z, float velocidade, float alturaDoCarro)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z) || !float.IsFinite(velocidade) ||
                !float.IsFinite(alturaDoCarro) || alturaDoCarro < -.6f || Math.Abs(velocidade) > .30f) return false;
            float d2 = x*x+y*y+z*z;
            return float.IsFinite(d2) && d2 > 2.5f * 2.5f;
        }

        // Nenhum ponto: veículo não apropriado para a sugestão. Só filtra,
        // não bloqueia a retirada manual (a garagem continua aceitando todos).
        internal static int Nota(float combustivel,float desgaste,float avaria,float velocidade,
            float distancia2,bool pneusLivres)
        {
            if (!pneusLivres || !float.IsFinite(combustivel) || !float.IsFinite(desgaste) ||
                !float.IsFinite(avaria) || !float.IsFinite(velocidade) || !float.IsFinite(distancia2) ||
                combustivel < .22f || combustivel > 1f || desgaste is < 0f or > .65f ||
                avaria is < 0f or > .60f || Math.Abs(velocidade) > .30f || distancia2 < 0f)
                return -1;
            int estado = (int)(combustivel * 500f + (1f-desgaste)*300f + (1f-avaria)*200f);
            int proximidade = (int)Math.Max(0f, 100f-distancia2*.025f);
            return estado + proximidade + (distancia2 <= 25f*25f ? 2000 : 0);
        }
    }
}
