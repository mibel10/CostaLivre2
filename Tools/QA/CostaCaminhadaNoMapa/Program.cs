using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool v) { n++; if (!v) throw new Exception("Check " + n); }
    static void Main()
    {
        for (int i = 0; i <= 100; i++)
        for (int j = 0; j <= 100; j++)
        for (int k = 0; k <= 30; k++)
        {
            double x = i / 10d, z = j / 10d, y = k / 10d;
            Eq(CostaCaminhadaNoMapa.PontasValidas(3,96,x,z,y,-y) == (i <= 40 && j <= 90 && k <= 12));
        }
        for (int m = 1; m < 30000; m += 7)
        for (int x = 10; x <= 80; x++)
        {
            double speed = x / 10d;
            Eq(CostaCaminhadaNoMapa.Medir(m, m - .5, speed, out int meters, out int sec) &&
                meters == m && sec == Math.Ceiling(m / speed));
            Eq(!CostaCaminhadaNoMapa.Medir(m, m + 1, speed, out _, out _));
        }
        Eq(!CostaCaminhadaNoMapa.PontasValidas(96,96,0,0,0,0));
        Eq(!CostaCaminhadaNoMapa.PontasValidas(1,96,0,0,0,0));
        Eq(!CostaCaminhadaNoMapa.Medir(double.NaN,0,4,out _,out _));
        Eq(!CostaCaminhadaNoMapa.Medir(1,0,double.PositiveInfinity,out _,out _));
        var rng=new Random(86);
        for(int i=0;i<160000;i++)
        {
            float x=(float)rng.NextDouble()*400f-200f,z=(float)rng.NextDouble()*1200f-120f;
            float tx=(float)rng.NextDouble()*400f-200f,tz=(float)rng.NextDouble()*1200f-120f;
            float px=Math.Clamp(x,-151f,160f),pz=Math.Clamp(z,-64f,800f);
            float dx=Math.Clamp(tx,-151f,160f),dz=Math.Clamp(tz,-64f,800f);
            bool distante=(dx-px)*(dx-px)+(dz-pz)*(dz-pz)>4f;
            Eq(CostaRadar.FocarDestino(px,pz,x,z,tx,tz,-151f,160f,-64f,800f)==distante);
            if(distante) Eq(!CostaRadar.FocarDestino(dx,dz,x,z,tx,tz,-151f,160f,-64f,800f));
            Eq(!CostaRadar.FocarDestino(px,pz,x,z,null,null,-151f,160f,-64f,800f));
            Eq(!CostaRadar.FocarDestino(px,pz,x,z,float.NaN,tz,-151f,160f,-64f,800f));
        }
        for(int i=0;i<16384;i++)
        {
            var c=new CostaControlesHud.ConfirmacaoEncerrarLazer();
            int alvo=1<<(i%15),slot=i%4;
            double t=i*.125;
            Eq(!c.Pressionar(alvo,slot,t) && c.Pendente(alvo,slot,t));
            Eq(!c.Pendente(alvo,slot,t-1) && !c.Pendente(alvo,slot,t+4.001));
            Eq(!c.Pendente(alvo,slot+1,t+1) && !c.Pendente(alvo^1,slot,t+1));
            Eq(c.Pressionar(alvo,slot,t+4) && !c.Pendente(alvo,slot,t+4));
            Eq(!c.Pressionar(alvo|1<<((i+1)%15),slot,t+5));
            Eq(!c.Pressionar(alvo,slot,double.NaN));
            Eq(!c.Pressionar(alvo,slot,t+10));
            Eq(!c.Pressionar(alvo,slot+1,t+11) && c.Pendente(alvo,slot+1,t+11));
            c.Limpar();
            Eq(!c.Pendente(alvo,slot+1,t+11));
        }
        for(int i=50;i<=950;i++)
        {
            float x=i/1000f,y=CostaControlesHud.EspelharCentro(x);
            Eq(Math.Abs(x+y-1f)<1e-6 && Math.Abs(CostaControlesHud.EspelharCentro(y)-x)<1e-6);
        }
        var grade=CostaFotografia.Grade.Nenhuma;
        for(int i=0;i<8;i++) {
            grade=CostaFotografia.ProximaGrade(grade);
            Eq((int)grade==(i+1)%4);
        }
        foreach(float w in new[]{320,720,1080,1920,2560,3840})
        foreach(float h in new[]{180,320,720,1080,1920,2160})
        {
            var g=CostaFotografia.GuiaVertical(w,h);
            Eq(g.X>=0&&g.Y>=0&&g.W>0&&g.H>0&&g.W<=w&&g.H<=h);
            Eq(Math.Abs(g.W/g.H-.5625f)<.000001f);
            Eq(Math.Abs(2*g.X+g.W-w)<.001f&&Math.Abs(2*g.Y+g.H-h)<.001f);
        }
        Eq(CostaFotografia.GuiaVertical(float.NaN,1080)==default);
        Eq(CostaFotografia.GuiaVertical(1920,0)==default);
        for(int i=1;i<=8192;i++)
        {
            float lado=i+.37f;
            float a=CostaFotografia.PosicaoDaGrade(CostaFotografia.Grade.Aurea,lado,1);
            float b=CostaFotografia.PosicaoDaGrade(CostaFotografia.Grade.Aurea,lado,2);
            Eq(a>0 && b>a && b<lado && Math.Abs(a+b-lado)<lado*1e-6f);
            for(int linha=1;linha<=2;linha++)
                Eq(CostaFotografia.PosicaoDaGrade(CostaFotografia.Grade.Tercos,lado,linha)==lado*linha/3f);
        }
        foreach (float w in new[]{320,720,1080,2560,3840})
        foreach (float h in new[]{200,320,720,1080,2160})
        {
            for (int x=-200; x<=200; x+=5)
            for (int y=-200; y<=200; y+=5)
            {
                float dx=w*x*.01f, dy=h*y*.01f;
                var entrada=CostaControlesHud.DeltaDeToque(dx,dy,w,h);
                Eq(Math.Abs(dx)<=w*2f && Math.Abs(dy)<=h*2f ? entrada==(dx,dy):entrada==default);
            }
            Eq(CostaControlesHud.DeltaDeToque(w*3,0,w,h)==default);
            Eq(CostaControlesHud.DeltaDeToque(0,h*-3,w,h)==default);
            Eq(CostaControlesHud.DeltaDeToque(10,float.NaN,w,h)==default);
            Eq(CostaControlesHud.DeltaDeToque(float.PositiveInfinity,4,w,h)==default);
        }
        Eq(CostaControlesHud.EntradaFinita(-2,4)==(-2f,4f));
        Eq(CostaControlesHud.EntradaFinita(float.NaN,4)==default);
        Eq(CostaControlesHud.EntradaFinita(2,float.NegativeInfinity)==default);
        foreach(int w in new[]{320,480,720,1280,1920,3840})
        foreach(int h in new[]{200,320,480,720,1080,2160})
        foreach(float escala in new[]{.35f,.55f,1f,1.5f,2f})
        foreach(bool basket in new[]{false,true})
        {
            var painel=CostaControlesHud.PainelDeMinijogo(new CostaControlesHud.CaixaGuia(15,18,w,h),escala,basket,!basket);
            Eq(painel.X>=15&&painel.Y>=18&&painel.X+painel.W<=15+w+.001f&&painel.Y+painel.H<=18+h+.001f);
            var barra=CostaControlesHud.FaixaDeMinijogo(painel,.06f,.66f,.88f,.065f);
            var botao=CostaControlesHud.FaixaDeMinijogo(painel,.39f,.75f,.56f,.21f);
            var sair=CostaControlesHud.FaixaDeMinijogo(painel,.05f,.75f,.28f,.21f);
            Eq(barra.Y+barra.H<botao.Y&&sair.X+sair.W<botao.X&&botao.Y+botao.H<=painel.Y+painel.H+.001f);
        }
        for(int mask=0;mask<128;mask++)
        {
            bool v=(mask&1)!=0,driver=(mask&2)!=0,arma=(mask&4)!=0,
                carregando=(mask&8)!=0,vazio=(mask&16)!=0,recarga=(mask&32)!=0,p2=(mask&64)!=0;
            var (a,b,c)=CostaControlesHud.GuiaDeComandos(v,driver,arma,carregando,vazio,recarga,p2);
            var acoes=new[]{a,b,c};
            if(v) Eq(Array.IndexOf(acoes,CostaControlesHud.DicaDeGuia.Sair)>=0);
            if(v&&driver) Eq(a==CostaControlesHud.DicaDeGuia.Frear && c==CostaControlesHud.DicaDeGuia.Nenhuma);
            if(!v&&!p2&&(!arma||carregando||vazio||!recarga))
                Eq(Array.IndexOf(acoes,CostaControlesHud.DicaDeGuia.Agachar)>=0);
            if(vazio||!arma||carregando) Eq(Array.IndexOf(acoes,CostaControlesHud.DicaDeGuia.Atirar)<0);
        }
        CostaControlesHud.PausaDeAtividade pausa=default;
        Eq(!pausa.Tomar(0)&&!pausa.Tomar(float.NaN)&&!pausa.Ativa);
        foreach(float escala in new[]{.2f,.5f,1f,1.5f})
        {
            Eq(pausa.Tomar(escala)&&pausa.Ativa);
            Eq(!pausa.Tomar(0)&&!pausa.Tomar(1));
            Eq(pausa.Soltar(0)==escala&&!pausa.Ativa);
            Eq(pausa.Soltar(.7f)==.7f);
        }
        for (int mascara = 0; mascara <= 511; mascara++)
        for (int id = -1; id <= CostaFotografia.TotalPostais; id++)
        {
            int resultado = CostaFotografia.RegistrarPostal(mascara, id);
            int esperado = mascara & 255;
            if(id>=0&&id<8) esperado|=1<<id;
            Eq(resultado == esperado);
            Eq(CostaFotografia.RegistrarPostal(resultado, id) == resultado);
            Eq(CostaFotografia.ContarPostais(resultado) == System.Numerics.BitOperations.PopCount((uint)esperado));
        }
        Eq(CostaFotografia.TotalPostais==8 && CostaFotografia.PaginaDoAlbum(CostaFotografia.TotalPostais,4)==2);
        foreach(int mascara in new[]{-1,-128,-255,int.MinValue})
        {
            Eq(CostaFotografia.NormalizarPostais(mascara)==0);
            Eq(CostaFotografia.ContarPostais(mascara)==0);
            Eq(CostaFotografia.RegistrarPostal(mascara,7)==128);
        }
        Eq(CostaFotografia.NormalizarPostais(15)==15 && CostaFotografia.NormalizarPostais(511)==255);

        foreach (float x in new[]{-.1f,.12f,.5f,.88f,.89f,float.NaN})
        foreach (float y in new[]{0f,.12f,.5f,.88f,1f,float.PositiveInfinity})
        foreach (float z in new[]{-1f,0f,2f,float.NaN})
        foreach (float d2 in new[]{0f,16f,40f,65f*65f,5000f,float.PositiveInfinity})
        foreach (bool bloqueado in new[]{false,true})
            Eq(CostaFotografia.CartaoVisivel(x,y,z,d2,4,65,bloqueado) ==
                (!bloqueado && x>=.12f && x<=.88f && y>=.12f && y<=.88f && z>0 && d2>=16 && d2<=4225));
        foreach (var (minimo,maximo,padrao) in new[]{(0f,.05f,0f),(-1f,1f,0f),(.5f,36f,5f),
            (1f,40f,5f),(1f,16f,4f),(20f,100f,60f),(-64f,64f,0f)})
        {
            for (int i=-20000; i<=20000; i++)
            {
                float valor = i*.01f;
                Eq(CostaFotografia.EscalarSeguro(valor,minimo,maximo,padrao)==Math.Clamp(valor,minimo,maximo));
            }
            foreach(float invalido in new[]{float.NaN,float.NegativeInfinity,float.PositiveInfinity})
                Eq(CostaFotografia.EscalarSeguro(invalido,minimo,maximo,padrao)==padrao);
        }
        object[] identidades = {null,new object(),new object()};
        foreach (object conta in identidades)
        foreach (object atual in identidades)
        foreach (object ponto in identidades)
        foreach (object outro in identidades)
        for(int slot=0;slot<3;slot++)
        for(int slotAtual=0;slotAtual<3;slotAtual++)
        foreach(bool trocando in new[]{true,false})
            Eq(CostaFotografia.MesmoContextoDeImagem(conta,slot,ponto,atual,slotAtual,outro,trocando) ==
                (!trocando && conta!=null && ponto!=null && conta==atual && ponto==outro && slot==slotAtual));
        foreach(int w in new[]{int.MinValue,-1,0,1,320,1280,1920,3840,4096,8192,int.MaxValue})
        foreach(int h in new[]{int.MinValue,-1,0,1,240,720,1080,2160,4096,int.MaxValue})
            Eq(CostaFotografia.AreaDeCapturaValida(w,h)==(w>0&&h>0&&(decimal)w*h<=9000000));
        var foto = new CostaFotografia.CapturaPendente();
        for(int i=0;i<1000;i++)
        {
            Eq(!foto.Ocupada && foto.Iniciar() && foto.Ocupada && !foto.Iniciar());
            if(i%4==0)
            {
                Eq(foto.CancelarAntesDoQuadro() && !foto.Ocupada && !foto.Concluir(out _));
                continue;
            }
            if(i%4==1)
            {
                foto.EntregarQuadro(null);
                Eq(!foto.Ocupada && !foto.Concluir(out _));
                continue;
            }
            var tarefa=new System.Threading.Tasks.TaskCompletionSource<bool>();
            foto.EntregarQuadro(tarefa.Task);
            Eq(foto.Ocupada && !foto.CancelarAntesDoQuadro() && !foto.Iniciar() && !foto.Concluir(out _));
            if(i%4==2) tarefa.SetResult(true); else tarefa.SetException(new InvalidOperationException());
            Eq(foto.Concluir(out bool salvo) && salvo==(i%4==2));
            Eq(!foto.Ocupada && !foto.Concluir(out _));
        }
        Eq(foto.Iniciar());
        foto.EntregarQuadro(System.Threading.Tasks.Task.FromCanceled<bool>(new System.Threading.CancellationToken(true)));
        Eq(foto.Concluir(out bool cancelada)&&!cancelada&&!foto.Ocupada);
        Eq(foto.Iniciar());
        foto.Abandonar();
        Eq(!foto.Ocupada&&!foto.Concluir(out _));
        for(int achados=0;achados<1000;achados++)
        for(int porPagina=1;porPagina<=20;porPagina++)
        {
            int album=CostaFotografia.PaginaDoAlbum(achados,porPagina);
            Eq(album*porPagina>=achados && (album==0 || (album-1)*porPagina<achados));
        }
        foreach(object dono in identidades)
        foreach(object atual in identidades)
        for(int slot=0;slot<3;slot++)
        for(int corrente=0;corrente<3;corrente++)
        for(int mascara=0;mascara<512;mascara++)
            Eq(CostaFotografia.MascaraDoAlbum(mascara,dono,slot,atual,corrente) ==
                (dono!=null&&dono==atual&&slot==corrente ? mascara&255 : 0));
        for(int x=0;x<=1000;x++)
        for(int y=0;y<=100;y++)
        foreach(bool canhoto in new[]{false,true})
        {
            float u=x/1000f,v=y/100f;
            Eq(!CostaControlesHud.BloqueioDaColunaSocial(u,v,canhoto,false));
            Eq(CostaControlesHud.BloqueioDaColunaSocial(u,v,canhoto,true)==
                (v>=.60f&&v<=.93f&&Math.Abs(u-(canhoto?.714f:.286f))<=.045f));
        }
        Eq(!CostaControlesHud.BloqueioDaColunaSocial(float.NaN,.8f,false,true));
        CostaControlesHud.PreviaCamera previa=default;
        for(int i=0;i<300;i++)
        {
            Eq((int)previa==i%3);
            previa=CostaControlesHud.ProximaPreviaCamera(previa);
        }
        Eq(CostaControlesHud.ProximaPreviaCamera((CostaControlesHud.PreviaCamera)99)==CostaControlesHud.PreviaCamera.Oculta);
        for(int x=-30;x<=30;x++)
        for(int z=-30;z<=30;z++)
        for(int y=-10;y<=10;y+=2)
        foreach(bool visto in new[]{false,true})
        foreach(bool margem in new[]{false,true})
        {
            float d=x*x+y*y+z*z;
            float resultado=CostaRadar.DistanciaNovoMarco(x,y,z,visto,margem);
            Eq(visto||!margem||d<=196?float.IsPositiveInfinity(resultado):resultado==d);
        }
        Eq(float.IsPositiveInfinity(CostaRadar.DistanciaNovoMarco(float.NaN,0,15,false,true)));
        Eq(float.IsPositiveInfinity(CostaRadar.DistanciaNovoMarco(float.MaxValue,0,15,false,true)));
        foreach(float x in new[]{float.NaN,float.NegativeInfinity,-1e20f,-1e6f,0,1e6f,1e20f,float.PositiveInfinity})
        foreach(float y in new[]{float.NaN,-1e7f,0,8,1e6f,float.PositiveInfinity})
        foreach(float z in new[]{float.NaN,-2e6f,-80,0,1200,1e6f,float.PositiveInfinity})
            Eq(CostaRadar.DestinoRepresentavel(x,y,z)==(Math.Abs(x)<=1e6f&&Math.Abs(y)<=1e6f&&Math.Abs(z)<=1e6f));

        for(int total=0;total<=32;total++)
        for(int vistos=0;vistos<=total;vistos++)
        for(int faltam=0;faltam<=total-vistos;faltam++)
            Eq(CostaRadar.StatusSemNovoMarco(vistos,total,faltam)==(vistos==total?
                CostaRadar.FimDaExploracao.Completa:faltam==0?CostaRadar.FimDaExploracao.OutraMargem:CostaRadar.FimDaExploracao.Perto));
        var rngVisitas = new Random(208);
        int antigosVisitas=0,novosVisitas=0;
        for(int ensaio=0;ensaio<40;ensaio++)
        {
            var pontos=new (float x,float y,float z)[64];
            for(int k=0;k<pontos.Length;k++) pontos[k]=((float)rngVisitas.NextDouble()*180f,
                (float)rngVisitas.NextDouble()*15f,(float)rngVisitas.NextDouble()*160f);
            var antigo=new bool[64];var novo=new bool[64];
            var ancora=(x:0f,y:0f,z:0f);
            var pos=ancora;float seguro=0;
            float D((float x,float y,float z) a,(float x,float y,float z) b)
            {float dx=a.x-b.x,dy=a.y-b.y,dz=a.z-b.z;return dx*dx+dy*dy+dz*dz;}
            for(int q=0;q<2000;q++)
            {
                if(q%217==0)pos=((float)rngVisitas.NextDouble()*180f,(float)rngVisitas.NextDouble()*15f,(float)rngVisitas.NextDouble()*160f);
                else pos=(pos.x+.34f*MathF.Sin(q*.021f),pos.y+.03f*MathF.Cos(q*.12f),pos.z+.25f*MathF.Cos(q*.013f));
                for(int k=0;k<pontos.Length;k++) if(!antigo[k]){antigosVisitas++;if(D(pontos[k],pos)<=196f)antigo[k]=true;}
                if(D(pos,ancora)>=seguro)
                {
                    float menor=float.PositiveInfinity;
                    for(int k=0;k<pontos.Length;k++)
                    {
                        if(novo[k])continue;
                        novosVisitas++;
                        float d=D(pontos[k],pos);
                        if(d<=196f)novo[k]=true;else if(d<menor)menor=d;
                    }
                    ancora=pos;seguro=CostaRadar.RaioSeguroDeVisita2(menor);
                }
                for(int k=0;k<pontos.Length;k++) Eq(antigo[k]==novo[k]);
            }
        }
        Eq(novosVisitas<antigosVisitas/2);
        Console.WriteLine($"Visitas: {antigosVisitas} -> {novosVisitas} distâncias na bancada.");
        for(int id=-1;id<=8;id++)
        for(int mascara=0;mascara<256;mascara++)
        foreach(bool contexto in new[]{false,true})
        foreach(bool gps in new[]{false,true})
        foreach(bool objetivo in new[]{false,true})
        foreach(bool margem in new[]{false,true})
            Eq(CostaFotografia.PrepararRotaPostal(id,mascara,contexto,gps,objetivo,margem)==
                (!contexto || gps || objetivo || id<0 || id>=8 || (mascara&(1<<id))!=0 ?
                CostaFotografia.RotaPostal.Bloqueada : margem?CostaFotografia.RotaPostal.Local:CostaFotografia.RotaPostal.Travessia));
        foreach(CostaFotografia.BloqueioPostal motivo in Enum.GetValues<CostaFotografia.BloqueioPostal>())
        foreach(bool pt in new[]{false,true})
            Eq(string.IsNullOrEmpty(CostaFotografia.MensagemGpsPostal(motivo,pt))==(motivo==CostaFotografia.BloqueioPostal.Nenhum));
        var rngPostal=new Random(249);
        var candidatosPostal=new CostaFotografia.CandidatoPostal[CostaFotografia.TotalPostais];
        for(int caso=0;caso<2000;caso++)
        {
            for(int i=0;i<candidatosPostal.Length;i++)
                candidatosPostal[i]=new(rngPostal.Next(8),rngPostal.Next(2)==0,rngPostal.Next(5)!=0);
            for(int mascara=0;mascara<=CostaFotografia.MascaraPostais;mascara++)
            {
                int esperado=-1;float dist=float.PositiveInfinity;bool local=false;
                for(int margem=0;margem<2&&esperado<0;margem++)
                for(int i=0;i<candidatosPostal.Length;i++)
                {
                    var p=candidatosPostal[i];
                    if(!p.Valido||p.MesmaMargem!=(margem==0)||(mascara&(1<<i))!=0||p.Distancia2>=dist)continue;
                    esperado=i;dist=p.Distancia2;local=p.MesmaMargem;
                }
                int escolhido=CostaFotografia.ProximoPostal(mascara,candidatosPostal);
                Eq(escolhido==esperado);
                if(escolhido>=0)Eq(candidatosPostal[escolhido].MesmaMargem==local);
            }
        }
        Eq(CostaFotografia.ProximoPostal(0,new[]{new CostaFotografia.CandidatoPostal(float.NaN,true,true)})==-1);
        Eq(CostaFotografia.ProximoPostal(0,new[]{new CostaFotografia.CandidatoPostal(1,false,true),
            new CostaFotografia.CandidatoPostal(2,true,true)})==1);
        foreach(bool pt in new[]{false,true})
        {
            Eq(CostaFotografia.MensagemGpsPostal(CostaFotografia.BloqueioPostal.MapaIndisponivel,pt).Length>0);
            Eq(CostaFotografia.MensagemGpsPostal(CostaFotografia.BloqueioPostal.DestinoInvalido,pt).Length>0);
            Eq(CostaFotografia.MensagemGpsPostal(CostaFotografia.BloqueioPostal.DestinoInvalido,pt)!=
                CostaFotografia.MensagemGpsPostal(CostaFotografia.BloqueioPostal.Marcador,pt));
        }
        Eq(CostaFotografia.ContaDosPostaisValida("solo"));
        Eq(!CostaFotografia.ContaDosPostaisValida(null)&&!CostaFotografia.ContaDosPostaisValida("SOLO")&&
            !CostaFotografia.ContaDosPostaisValida("rede"));
        foreach(int fps in new[]{15,30,60,120,240})
        {
            CostaFotografia.DicaDeEnquadramentoPostal dica=default;
            int consultas=0;
            for(int i=0;i<fps*10;i++)
            {
                float t=i/(float)fps;
                if(dica.Amostrar(t,true)){dica.Registrar(3);consultas++;}
                Eq(dica.Ler(t,0,true)==3&&dica.Ler(t,8,true)==-1&&dica.Ler(t,0,false)==-1);
            }
            Eq(consultas>=35&&consultas<=41);
            Eq(dica.Ler(11f,0,true)==-1);
            Eq(!dica.Amostrar(11f,false)&&dica.Ler(11f,0,true)==-1);
            Eq(dica.Amostrar(12f,true));
            dica.Registrar(999);
            Eq(dica.Ler(12f,0,true)==-1);
        }
        for(int h=0;h<1440;h++)
        for(int r=0;r<=100;r++)
        {
            float hora=h/60f,chuva=r/100f;
            int tema=CostaFotografia.TemaDaCaptura(hora,chuva);
            Eq(tema>=0&&tema<4);
            Eq(chuva>=.48f?tema==3:hora>=5f&&hora<7.5f||hora>=16.5f&&hora<19f?tema==1:
                hora<5f||hora>=19f?tema==2:tema==0);
        }
        for(int mask=0;mask<64;mask++)for(int tema=-2;tema<6;tema++)
        {
            int novo=CostaFotografia.RegistrarTema(mask,tema);
            Eq(novo==((mask&15)|((uint)tema<4u?1<<tema:0)));
            Eq(CostaFotografia.TemasVisitados(novo)>=CostaFotografia.TemasVisitados(mask));
        }
        Eq(CostaFotografia.TemaDaCaptura(float.NaN,0)==-1&&CostaFotografia.TemaDaCaptura(24f,0)==-1);
        int projecoesAntes=0,projecoesDepois=0;
        for(int i=0;i<100000;i++)
        {
            float d=(i%701)/10f,dist2=d*d,min=3f+i%3,max=25f+i%41;
            float x=(i%91)/90f,y=(i%113)/112f,z=i%7==0?-1f:1f;
            bool antes=CostaFotografia.CartaoVisivel(x,y,z,dist2,min,max,false);
            bool alcance=CostaFotografia.DistanciaPostalValida(dist2,min,max);
            Eq(antes==(alcance&&CostaFotografia.CartaoVisivel(x,y,z,dist2,min,max,false)));
            projecoesAntes++;if(alcance)projecoesDepois++;
        }
        Eq(projecoesDepois<projecoesAntes);
        Console.WriteLine($"Postais: {projecoesAntes} -> {projecoesDepois} projeções modeladas.");
        Eq(CostaFotografia.MotivoGpsPostal(3,0,true,true,true)==CostaFotografia.BloqueioPostal.Marcador);
        Eq(CostaFotografia.MotivoGpsPostal(3,8,true,false,false)==CostaFotografia.BloqueioPostal.ColetadoOuInvalido);
        for(int m=0;m<=400;m++)
        for(int y=-30;y<=30;y++)
        {
            float d=m*.1f,dy=y*.1f;
            Eq(CostaCaminhadaNoMapa.BalizaPerto(d*d,dy)==(d>=3f&&d<=36f&&Math.Abs(dy)<=2f));
        }
        Eq(!CostaCaminhadaNoMapa.BalizaPerto(float.NaN,0));
        Eq(!CostaCaminhadaNoMapa.BalizaPerto(16,float.PositiveInfinity));
        Eq(!CostaCaminhadaNoMapa.BalizaPerto(-1,0));
        for(int m=0;m<=200;m++)
        for(int y=-100;y<=100;y++)
        {
            float d=m*.01f,dy=y*.01f;
            Eq(CostaCaminhadaNoMapa.BalizaPisoValido(d*d,dy)==(d*d<=1.44f&&Math.Abs(dy)<=.8f));
        }
        Eq(!CostaCaminhadaNoMapa.BalizaPisoValido(float.NaN,0));
        for(int f=0;f<32;f++)
        {
            bool canal=(f&1)!=0,mudo=(f&2)!=0,ptt=(f&4)!=0,held=(f&8)!=0,suspenso=(f&16)!=0;
            Eq(CostaControlesHud.DeveMutarMicrofone(canal,mudo,ptt,held,suspenso)==
                !(canal&&!mudo&&!suspenso&&(!ptt||held)));
        }
        Eq(CostaControlesHud.DeveMutarMicrofone(true,false,false,false,true));
        Eq(!CostaControlesHud.DeveMutarMicrofone(true,false,false,false,false));
        foreach(float v in new[]{float.NaN,float.PositiveInfinity,float.NegativeInfinity,-10f,0f,.35f,1f,2.1f,100f})
        foreach(float reserva in new[]{float.NaN,float.NegativeInfinity,-1f,.5f,1.7f,3f})
        {
            float esperado=Math.Clamp(float.IsFinite(v)?v:float.IsFinite(reserva)?reserva:1f,.35f,2.1f);
            Eq(CostaControlesHud.GanhoDeCameraValido(v,reserva)==esperado);
        }
        for(int modo=-1;modo<=4;modo++)
        for(int v=1;v<=1000;v++)
        for(int u=-20;u<=20;u++)
        {
            float top=v*.1f, pedal=u*.05f;
            int kmh=CostaControlesHud.LimiteDePasseioKmh(modo);
            float real=CostaControlesHud.PedalDePasseio(pedal,top,modo,false);
            Eq(real<=pedal&&CostaControlesHud.PedalDePasseio(pedal,top,modo,true)==pedal);
            if(pedal<=0||kmh==0)Eq(real==pedal);
            else Eq(real>=0f&&real*top<=kmh/3.6f+.0001f);
        }
        foreach(int hz in new[]{12,20,30,60,120,144,240})
        {
            var c=new CostaCronometroDoMorro();
            c.Iniciar();
            for(int i=0;i<20*hz;i++)c.Avancar(1d/hz,true);
            for(int i=0;i<30*hz;i++)c.Avancar(1d/hz,false);
            Eq(c.NovoRecorde&&Math.Abs(c.Tempo-20d)<.00001&&c.Confirmar()&&Math.Abs(c.Melhor-20d)<.00001);
            c.Iniciar();c.Avancar(2d,true);c.Avancar(double.NaN,true);
            Eq(!c.Registravel&&!c.Confirmar()&&Math.Abs(c.Melhor-20d)<.00001);
            c.Iniciar();for(int i=0;i<25*hz;i++)c.Avancar(1d/hz,true);
            Eq(!c.NovoRecorde&&!c.Confirmar()&&Math.Abs(c.Melhor-20d)<.00001);
            c.Iniciar();for(int i=0;i<18*hz;i++)c.Avancar(1d/hz,true);
            Eq(c.Confirmar()&&Math.Abs(c.Melhor-18d)<.00001);
            c.Iniciar();c.Avancar(1.5d,true);c.Cancelar();Eq(!c.Ativo&&!c.Registravel&&Math.Abs(c.Melhor-18d)<.00001);
        }
        for(int i=-102;i<=102;i++)
        foreach(CostaFotografia.Estilo estilo in Enum.GetValues<CostaFotografia.Estilo>())
        {
            var cor=CostaFotografia.CorDoEstilo(estilo,i,i,i,i);
            if(estilo==CostaFotografia.Estilo.Natural)Eq(cor==((float)i,(float)i,(float)i,(float)i));
            else
            {
                Eq(cor.Contraste is >=-100f and <=100f&&cor.Saturacao is >=-100f and <=100f&&
                    cor.Temperatura is >=-100f and <=100f&&cor.Matiz is >=-100f and <=100f);
                if(estilo==CostaFotografia.Estilo.Monocromatico)Eq(cor.Saturacao==-100f);
            }
        }
        var estiloAtivo=CostaFotografia.Estilo.Natural;
        for(int i=0;i<4;i++)estiloAtivo=CostaFotografia.ProximoEstilo(estiloAtivo);
        Eq(estiloAtivo==CostaFotografia.Estilo.Natural);
        {
            var auto=new CostaRadar.Lente();var perto=new CostaRadar.Lente();var amplo=new CostaRadar.Lente();
            for(int i=0;i<4000;i++)
            {
                float x=(float)Math.Sin(i*.027)*120,z=i*.35f;
                bool carro=i%400>200,estavel=i%311<30;
                var a=auto.Amostrar(x,z,i/60d,carro,estavel,160,100);
                var p=perto.Amostrar(x,z,i/60d,carro,estavel,160,100,1);
                var q=amplo.Amostrar(x,z,i/60d,carro,estavel,160,100,2);
                Eq(Math.Abs(a.Escala-p.Escala*.76f)<.00001f);
                Eq(Math.Abs(a.Escala-q.Escala*1.35f)<.00001f);
                foreach(var planta in new[]{a,p,q})
                {
                    var t=planta.Tela(x,z);
                    Eq(t.X>=0&&t.X<=160&&t.Y>=0&&t.Y<=100);
                    var volta=planta.Mundo(t.X,t.Y);
                    Eq(Math.Abs(volta.X-x)<.0002f&&Math.Abs(volta.Z-z)<.0002f);
                }
            }
            Eq(CostaRadar.FatorDeAbertura(-1)==1f&&CostaRadar.FatorDeAbertura(99)==1f);
        }
        {
            // Antes da guarda, um quadro NaN propagava vx/vz/escala pelo
            // filtro e todos os quadros seguintes até um corte de tempo.
            var l=new CostaRadar.Lente();
            l.Amostrar(3,7,1,false,false,160,100);
            var invalida=l.Amostrar(float.NaN,7,1.016,false,false,float.NaN,0);
            Eq(float.IsFinite(invalida.X)&&float.IsFinite(invalida.Z)&&
                float.IsFinite(invalida.Escala)&&invalida.Escala>0);
            var boa=l.Amostrar(4,8,1.032,false,false,160,100);
            Eq(boa.X==4f&&boa.Z==8f&&boa.Escala==100f/72f);
            foreach(double t in new[]{double.NaN,double.PositiveInfinity,double.NegativeInfinity})
            {
                l.Amostrar(2,3,t,true,false,0,0,2);
                boa=l.Amostrar(4,8,2,true,false,160,100,2);
                Eq(boa.X==4f&&boa.Z==8f&&boa.Escala==100f/(108f*1.35f));
            }
        }
        {
            int antes=0,depois=0;
            foreach(var tamanho in new[]{(320,180),(1280,720),(1920,1080),(3840,2160)})
            for(int x=-160;x<=tamanho.Item1+160;x+=11)
            for(int y=-160;y<=tamanho.Item2+160;y+=13)
            {
                antes++;
                bool perto=CostaControlesHud.RotuloPodeTocarTela(x,y,tamanho.Item1,tamanho.Item2,48,24);
                if(perto)depois++;
                for(int bob=-3;bob<=3;bob++)
                {
                    // Rect original: x-40..x+40, y invertido-12+bob..+4+bob.
                    bool visivel=x+40>=0&&x-40<=tamanho.Item1&&
                        tamanho.Item2-y-12+bob<=tamanho.Item2&&tamanho.Item2-y+4+bob>=0;
                    Eq(!visivel||perto);
                }
            }
            Eq(!CostaControlesHud.RotuloPodeTocarTela(float.NaN,0,1280,720,48,24));
            Console.WriteLine($"Ícones: {antes} -> {depois} candidatos a raycast modelados (tela e borda).");
        }
        {
            for(int a=-1;a<=10;a++)
            for(int b=-1;b<=10;b++)
            for(int flags=0;flags<8;flags++)
            {
                bool livre=(flags&1)!=0,visita=(flags&2)!=0,objetivo=(flags&4)!=0;
                Eq(CostaLinhaDosAbrigos.PodeOferecer(livre,a,b,visita,objetivo)==
                    (livre&&visita&&!objetivo&&a>=0&&a<9&&(a&1)==0&&b>=0&&b<9&&(b&1)==0&&a!=b));
            }
            var p=new CostaLinhaDosAbrigos.Pedido();
            for(int a=0;a<9;a+=2)
            for(int b=0;b<9;b+=2)
            {
                if(a==b)continue;
                p.Limpar();
                Eq(!p.Pressionar(a,b,2,10,100)&&p.Confirmando(a,b,2,10.1));
                Eq(!p.Pressionar(a,b,2,10.1,100)); // mesmo evento
                Eq(!p.Confirmando(a,b,3,10.2)&&!p.Confirmando(a,b,2,15));
                Eq(p.Pressionar(a,b,2,10.5,101)&&!p.Confirmando(a,b,2,10.5));
                Eq(!p.Pressionar(a,b,2,10,100)&&!p.Pressionar(a,b,3,10.1,101));
                Eq(!p.Pressionar(a,b,3,15.1,102)&&p.Confirmando(a,b,3,15.2));
            }
            p.Limpar();Eq(!p.Pressionar(0,2,0,2,3)&&p.Armado);
            p.Limpar();Eq(!p.Armado&&!p.Pressionar(0,2,0,2.1,4));
            Eq(!CostaLinhaDosAbrigos.Perto(0,0,0,-2)&&!CostaLinhaDosAbrigos.Perto(0,0,0,float.PositiveInfinity));
            Eq(!CostaLinhaDosAbrigos.Perto(0,float.NaN,0,2));
            Eq(!CostaLinhaDosAbrigos.Perto(0,1.1f,0,2));
            Eq(CostaLinhaDosAbrigos.Perto(1.5f,0,0,2));
        }
        {
            int linhas=0,fora=0;
            for(int v=0;v<=128;v++)
            for(int u=0;u<=256;u++)
            {
                float a=CostaCopaDaMareRegras.CosturaDaBola(u/256f,v/128f);
                Eq(a>=0f&&a<=1f&&float.IsFinite(a));
                Eq(Math.Abs(a-CostaCopaDaMareRegras.CosturaDaBola(u/256f+1f,v/128f))<.00001f);
                if(a>.6f)linhas++;else if(a==0f)fora++;
            }
            Eq(linhas>1000&&fora>10000);
            Eq(CostaCopaDaMareRegras.CosturaDaBola(float.NaN,0)==0);
        }
        for(int flags=0;flags<8;flags++)
            Eq(CostaCopaDaMareRegras.PausaPorControle((flags&1)!=0,(flags&2)!=0,(flags&4)!=0)==
                ((flags&1)!=0&&(flags&6)!=0));
        {
            for(int i=1;i<50;i++)
            {
                var g=new CostaControlesHud.DuploToqueCamera();
                double t=i*2d;
                g.Comecar(1,t,.65f,.3f);Eq(!g.Terminar(1,t+.08,.65f,.3f));
                g.Comecar(2,t+.20,.67f,.31f);Eq(g.Terminar(2,t+.27,.67f,.31f));
                g.Comecar(2,t+.35,.67f,.31f);Eq(!g.Terminar(2,t+.39,.67f,.31f));
                g.Cancelar();g.Comecar(1,t,.65f,.3f);g.Mover(1,.72f,.3f);
                Eq(!g.Terminar(1,t+.15,.65f,.3f));
                g.Comecar(2,t+.20,.65f,.3f);Eq(!g.Terminar(2,t+.27,.65f,.3f));
                g.Cancelar();g.Comecar(1,t,.65f,.3f);Eq(!g.Terminar(1,t+.26,.65f,.3f));
                g.Comecar(2,t+.30,.65f,.3f);Eq(!g.Terminar(2,t+.34,.65f,.3f));
            }
        }
        {
            var g=new CostaControlesHud.DuploToqueCamera();
            g.Comecar(1,10,.65f,.3f);Eq(!g.Terminar(1,10.08,.65f,.3f));
            g.Cancelar(); // perda de foco, gesto cancelado ou rotação
            g.Comecar(2,10.2,.65f,.3f);Eq(!g.Terminar(2,10.25,.65f,.3f));
            g.Cancelar();g.Comecar(1,10,.65f,.3f);Eq(!g.Terminar(1,10,.65f,.3f));
            g.Comecar(2,10,.65f,.3f);Eq(!g.Terminar(2,10,.65f,.3f));
            g.Cancelar();g.Comecar(1,-1,.65f,.3f);Eq(!g.Terminar(1,0,.65f,.3f));
            g.Comecar(1,10,.65f,.3f);Eq(!g.Terminar(9,10.1,.65f,.3f));
            Eq(!g.Terminar(1,10.1,float.NaN,.3f));
            g.Comecar(2,10.2,.65f,.3f);Eq(!g.Terminar(2,10.25,.65f,.3f));
        }
        {
            for(int i=1;i<500;i++)
            {
                var t=new CostaFotografia.Temporizador();
                double agora=i*4d;
                Eq(t.Iniciar(agora,true));Eq(!t.Iniciar(agora,true));Eq(t.Restante(agora)==3);
                for(int k=1;k<30;k++)Eq(!t.Avancar(agora+k*.1,true));
                Eq(t.Avancar(agora+3,true));Eq(!t.Ativo);Eq(!t.Avancar(agora+3.1,true));
                Eq(t.Iniciar(agora,true));Eq(!t.Avancar(agora+3.1,true)&&!t.Ativo);
                Eq(t.Iniciar(agora,true));Eq(!t.Avancar(agora+.1,false)&&!t.Ativo);
                Eq(t.Iniciar(agora,true));t.Cancelar();Eq(!t.Avancar(agora+3,true));
            }
        }
        Console.WriteLine($"{n} walking estimate checks passed");
    }
}
