using System;

namespace CostaLivre
{
    internal struct CostaAncoraDaMarina
    {
        internal bool Baixada { get; private set; }
        private bool neutro;
        private float neutroPor;

        internal static bool PodeBaixar(float x,float z,float velocidade) =>
            x >= 94f && x <= 127f && z >= 44f && z <= 75f &&
            float.IsFinite(velocidade) && Math.Abs(velocidade) <= .62f;

        internal static bool PodeManter(float x,float z,float velocidade) =>
            x >= 93.5f && x <= 127.5f && z >= 43.5f && z <= 75.5f &&
            float.IsFinite(velocidade) && Math.Abs(velocidade) <= .67f;

        internal void Baixar()
        {
            this = default;
            Baixada = true;
        }
        internal void Recolher() => this = default;

        internal bool Segurar(float manete,float leme,float delta)
        {
            if (!Baixada) return false;
            if (!float.IsFinite(manete) || !float.IsFinite(leme) || !float.IsFinite(delta) || delta <= 0f)
                return true;
            float forca = Math.Max(Math.Abs(manete),Math.Abs(leme));
            if (!neutro)
            {
                neutroPor = forca <= .15f ? neutroPor + Math.Min(delta,.1f) : 0f;
                neutro = neutroPor >= .14f;
            }
            else if (forca >= .43f)
                Recolher();
            return Baixada;
        }
    }
    // Travessia de precisão nas três duplas de boias já existentes.
    // Apenas cronômetro e leitura do barco; nenhuma força, recompensa ou reserva.
    internal struct CostaTreinoDoCanal
    {
        internal enum Resultado { Nada, Boia, Completo, Fora, Expirou }
        internal const int Total=3;
        internal bool Ativo {get;private set;}
        internal int Portao {get;private set;}
        internal int Sentido {get;private set;}
        internal double Tempo {get;private set;}
        internal int Medalha=>Tempo<=10d?3:Tempo<=16d?2:1;

        internal static (float X,float Z) Ponto(int portao,int sentido)
        {
            float t=(Math.Clamp(portao,0,Total-1)+1)*.25f;
            if(sentido<0)t=1f-t;
            return (89.6f+42.5f*t,58f+4f*t);
        }

        internal void Iniciar(bool ilha)
        {
            this=default;Ativo=true;Sentido=ilha?-1:1;
        }
        internal Resultado Avancar(float x0,float z0,float x1,float z1,float velocidade,float dt)
        {
            if(!Ativo)return Resultado.Nada;
            if(!float.IsFinite(x0)||!float.IsFinite(z0)||!float.IsFinite(x1)||!float.IsFinite(z1)||
                !float.IsFinite(velocidade)||!float.IsFinite(dt)||dt<0f||dt>.101f||
                x0<89f||x0>133f||x1<89f||x1>133f||z0<42f||z0>77f||z1<42f||z1>77f||
                (x1-x0)*(x1-x0)+(z1-z0)*(z1-z0)>.85f*.85f)
            {Ativo=false;return Resultado.Fora;}
            if(dt==0f)return Resultado.Nada;
            Tempo+=dt;
            if(Tempo>30d){Ativo=false;return Resultado.Expirou;}
            Resultado r=Resultado.Nada;
            if(Portao<Total)
            {
                var p=Ponto(Portao,Sentido);
                if(Sentido*(x0-p.X)<=0f&&Sentido*(x1-p.X)>0f)
                {
                    float t=(p.X-x0)/(x1-x0);
                    float z=z0+(z1-z0)*t;
                    if(Math.Abs(z-p.Z)>2.65f){Ativo=false;return Resultado.Fora;}
                    Portao++;r=Resultado.Boia;
                }
            }
            if(Portao==Total&&Math.Abs(velocidade)<=1.15f)
            {
                float dx=x1-(Sentido>0?132.1f:89.6f),dz=z1-(Sentido>0?62f:58f);
                if(dx*dx+dz*dz<=2.2f*2.2f){Ativo=false;return Resultado.Completo;}
            }
            return r;
        }
    }
    // Duas direções, dois recordes. Tempo menor só substitui o anterior;
    // nada é gravado no perfil nem altera o prêmio de atividades existentes.
    internal struct CostaRecordeDoCanal
    {
        private double ida,volta;
        internal double Melhor(int sentido)=>sentido==1?ida:sentido==-1?volta:0d;
        internal bool Confirmar(int sentido,double tempo)
        {
            if((sentido!=1&&sentido!=-1)||!double.IsFinite(tempo)||tempo<=0d||tempo>30d)return false;
            ref double anterior=ref(sentido==1?ref ida:ref volta);
            if(anterior>0d&&tempo>=anterior)return false;
            anterior=tempo;return true;
        }
    }
    // Política visual: espuma curta, sempre dentro do canal. O orçamento
    // é fixo e não cria forças, colisores, objetos ou tráfego de rede.
    internal static class CostaEspumaDaLancha
    {
        internal const int Amostras=16;
        internal const float Intervalo=.09f,Duracao=1.35f;
        internal static bool PrecisaAtualizar(float agora,float proximo,float ultimo,bool temUltimo)=>
            !float.IsFinite(agora)||agora>=proximo||agora<proximo-Intervalo*2f||temUltimo&&agora<ultimo;
        internal static bool Amostrar(float d2,float velocidade)=>float.IsFinite(d2)&&float.IsFinite(velocidade)&&
            d2>=.035f&&d2<=6.25f&&Math.Abs(velocidade)>=.9f;
        internal static float Intensidade(float velocidade,bool jet)
        {
            float t=float.IsFinite(velocidade)?Math.Clamp(Math.Abs(velocidade)/(jet?9.5f:8f),0f,1f):0f;
            return .38f+.62f*t;
        }
        internal static float Opacidade(float idade)
        {
            if(!float.IsFinite(idade)||idade<0f||idade>=Duracao)return 0f;
            float t=1f-idade/Duracao;return .46f*t*t;
        }
        internal static (float Dentro,float Fora) Largura(float idade,bool jet)
        {
            float t=float.IsFinite(idade)?Math.Clamp(idade/Duracao,0f,1f):1f;
            float centro=(jet ? .28f:.48f)+.83f*t;
            float meia=.10f+.21f*t;
            return (centro-meia,centro+meia);
        }
    }
    // Motor marítimo sintetizado, periódico e sem arquivo/voz adicional.
    internal static class CostaSomDaLancha
    {
        internal static (float Tom,float Ganho) Parametros(float velocidade,bool jet)
        {
            float v=float.IsFinite(velocidade)?Math.Clamp(Math.Abs(velocidade)/(jet?9.5f:8f),0f,1f):0f;
            return (jet ? .91f+.72f*v:.71f+.58f*v,.12f+.22f*v);
        }
        internal static float Amostra(float tempo)
        {
            if(!float.IsFinite(tempo))return 0f;
            float t=tempo-MathF.Floor(tempo);
            float Onda(float hz)=>MathF.Sin(t*hz*(2f*MathF.PI));
            // Fundamental baixo, batimento de hélice e harmônicos inteiros:
            // continuidade de fase na borda do segundo gravado.
            return .21f*Onda(29f)+.13f*Onda(58f)+.07f*Onda(87f)+
                (.09f+.035f*Onda(11f))*Onda(116f)+.028f*Onda(174f);
        }
    }
    // Cache dos valores exatos entregues ao Transform (não quantiza o movimento).
    internal struct CostaPoseDeEmbarcacao
    {
        private bool conhecida;
        private int x,y,z,rumo;
        internal void Invalidar()=>conhecida=false;
        internal (bool Pos,bool Rot) Receber(float px,float py,float pz,float yaw,bool forcar=false)
        {
            int a=BitConverter.SingleToInt32Bits(px),b=BitConverter.SingleToInt32Bits(py),
                c=BitConverter.SingleToInt32Bits(pz),d=BitConverter.SingleToInt32Bits(yaw);
            bool pos=forcar||!conhecida||a!=x||b!=y||c!=z;
            bool rot=forcar||!conhecida||d!=rumo;
            x=a;y=b;z=c;rumo=d;conhecida=true;
            return (pos,rot);
        }
    }
    // Vista opcional local do canal, sem tocar navegação ou o FOV.
    internal struct CostaVistaDaMarina
    {
        internal bool Alta {get;private set;}
        internal float Giro{get;private set;}
        internal float AlturaExtra{get;private set;}
        private double voltarEm;
        private double ultimoQuadro;
        private object barco;
        private int assento;
        internal void Vincular(object atual,int id)
        {
            if(!ReferenceEquals(barco,atual)||assento!=id)
            {Limpar();barco=atual;assento=id;}
        }
        internal void Alternar(){Alta=!Alta;Centralizar();}
        private void Centralizar(){Giro=AlturaExtra=0f;voltarEm=ultimoQuadro=0d;}
        internal void Limpar(){Alta=false;barco=null;assento=0;Centralizar();}

        private static float Aproximar(float atual,float passo)=>Math.Abs(atual)<=passo?0f:atual-Math.Sign(atual)*passo;
        internal bool Olhar(float horizontal,float vertical,double agora,float dt,float retorno)
        {
            if(!double.IsFinite(agora)||!float.IsFinite(dt)||dt<0f||!float.IsFinite(horizontal)||!float.IsFinite(vertical))
                return false;
            if(agora<ultimoQuadro)Centralizar();
            ultimoQuadro=agora;
            if(Math.Abs(horizontal)>.003f||Math.Abs(vertical)>.003f)
            {
                Giro=Math.Clamp(Giro+Math.Clamp(horizontal,-90f,90f),-95f,95f);
                AlturaExtra=Math.Clamp(AlturaExtra-Math.Clamp(vertical,-90f,90f)*.03f,-.8f,1.5f);
                voltarEm=float.IsPositiveInfinity(retorno)?double.PositiveInfinity:
                    agora+(float.IsFinite(retorno)?Math.Clamp(retorno,.35f,3f):.85f);
                return true;
            }
            if(agora>=voltarEm)
            {
                float passo=Math.Min(dt,.1f);
                Giro=Aproximar(Giro,100f*passo);
                AlturaExtra=Aproximar(AlturaExtra,1.8f*passo);
            }
            return false;
        }
        internal float Distancia=>Alta?8.1f:6.8f;
        internal float Elevacao=>Alta?5.4f:2.5f;
    }
}
