using System;
using System.Collections.Generic;
using CostaLivre;
int n=0;
void Eq(bool b){n++;if(!b)throw new Exception($"Scene check {n}");}
for(int i=0;i<1000;i++)
{
    using var c=new CostaCicloDeCena();
    Eq(!c.PodeAnteciparNoTitulo(true,true,100f)&&c.PodeAnteciparNoTitulo(false,true,2f));
    Eq(!c.PodeAnteciparNoTitulo(false,false,100f)&&!c.PodeAnteciparNoTitulo(false,true,1f));
    int criadas=0,entrou=0,segunda=0;
    IEnumerable<object> Tex(){yield return null;yield return new object();}
    IEnumerable<float> Mapa(){foreach(float v in new[]{.82f,.95f,.9902f,.9906f,.991f,.992f,.993f,.994f,.995f,.996f,.997f,.998f,1f})yield return v;}
    CostaPreparacaoDaCidade Criar(){criadas++;return new(Tex().GetEnumerator(),Mapa().GetEnumerator());}
    c.Solicitar(()=>entrou++,Criar);
    c.Solicitar(()=>segunda++,Criar);
    Eq(c.Bloqueando&&c.Carregando&&!c.Pronta&&criadas==1);
    float anterior=0;int passos=0;
    Action destino;
    while(!c.Avancar(out destino)){Eq(c.Progresso>=anterior&&c.Progresso<=1);anterior=c.Progresso;passos++;Eq(passos<30);}
    Eq(c.Pronta&&!c.Carregando&&passos==15&&entrou==0&&segunda==0&&destino!=null);
    // Callback é único, só a tela pode executá-lo. Nenhum callback novo por tick.
    destino();Eq(entrou==1&&segunda==0);
    Eq(!c.Avancar(out var nao)&&nao==null);
    using var falha=new CostaCicloDeCena();
    falha.Solicitar(()=>entrou++,()=>throw new InvalidOperationException());
    Eq(falha.Falhou&&!falha.Carregando&&!falha.Pronta);
    Eq(falha.Recarregar(()=>true)&&falha.Saindo);
    CostaPrazoDaCidade prazo=default;
    object op=new();
    Eq(!prazo.Excedeu(op,0,0,45)&&!prazo.Excedeu(op,.1f,44,45));
    Eq(!prazo.Excedeu(op,.1f,88,45)&&prazo.Excedeu(op,.1f,89,45));
    prazo.Reiniciar();
    Eq(!prazo.Excedeu(op,.1f,1000,45)&&!prazo.Excedeu(new object(),.1f,1100,45));
}
{
    string pasta=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"cl2-boot-"+Guid.NewGuid().ToString("N"));
    try
    {
        var rastro=new CostaRastroDeCarga(pasta);
        if(!rastro.Disponivel||!rastro.Registrar("Fase 1",.2)||!rastro.Registrar("Fase 2\n",1.5))
            throw new Exception("registro local indisponível");
        for(int i=0;i<100;i++)rastro.Registrar("Etapa "+i,2+i);
        string atual=System.IO.Path.Combine(pasta,CostaRastroDeCarga.Arquivo);
        string antes=System.IO.File.ReadAllText(atual);
        if(antes.Length>12288||System.IO.File.ReadAllLines(atual).Length!=41||
            !antes.Contains("[1.500s] Fase 2"))throw new Exception("limite e etapa");
        var segundo=new CostaRastroDeCarga(pasta);
        if(!segundo.UltimaEtapaAnterior.Contains("Etapa 37")||segundo.UltimaEtapaAnterior.Contains("Etapa 38")||
            System.IO.File.ReadAllText(System.IO.Path.Combine(pasta,CostaRastroDeCarga.Anterior))!=antes)
            throw new Exception("última etapa e cópia anterior");
        if(segundo.Registrar("x",double.NaN)||segundo.Registrar("x",-1))throw new Exception("tempo inválido");
        var impossivel=new CostaRastroDeCarga(atual);
        if(impossivel.Disponivel||impossivel.Registrar("x",1))throw new Exception("falha de E/S não deve travar");
        Console.WriteLine("Arranque Xbox: limite de 40 etapas, recuperação do arquivo anterior, E/S inválida e conteúdo único.");
    }
    finally{if(System.IO.Directory.Exists(pasta))System.IO.Directory.Delete(pasta,true);}
}
for(int modo=0;modo<5;modo++)
{
    int preparou=0,limpou=0,fechou=0,erros=0;
    try
    {
        CostaCicloDeCena.EncerrarComSessao(
            ()=>{preparou++;if(modo==2)throw new InvalidOperationException();},
            fechar=>
            {
                limpou++;Eq(preparou==1);
                if(modo==1)return; // cena teve saída antecipada
                if(modo==3)throw new InvalidOperationException();
                fechar();fechar(); // caminho normal, idempotente
            },
            ()=>{fechou++;if(modo==4)throw new InvalidOperationException();});
    }
    catch(InvalidOperationException){erros++;}
    Eq(preparou==1&&fechou==1);
    Eq(limpou==1);
    Eq(erros==(modo>=2?1:0));
}
Console.WriteLine($"{n} scene and loading-stage checks passed");
