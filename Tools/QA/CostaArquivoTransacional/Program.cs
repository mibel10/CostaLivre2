using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using CostaLivre;
using G = CostaLivre.CostaArquivoTransacional.Gravacao;
int n=0;
void Ok(bool v,string why){n++;if(!v)throw new Exception(why);}
foreach(G item in Enum.GetValues<G>())
    Ok(CostaArquivoTransacional.ExigeReleitura(item)==(item is G.ConflitoDeBase or G.LeituraAnteriorInsegura or
        G.PublicacaoIndeterminada or G.LimiteDeRevisao or G.DadosInvalidos),"classificação de regravação");
var dir=Directory.CreateTempSubdirectory("cl2-preferencia-");
try
{
    for(int i=0;i<64;i++)
    {
        string path=Path.Combine(dir.FullName,"save"+i);
        byte[] a={1,(byte)i},b={2,(byte)i},c={3,(byte)i},d={4,(byte)i};
        var primeiro=new CostaArquivoTransacional(path);
        Ok(primeiro.Ler(x=>x)==null && !primeiro.EncontrouGeracao,"save novo");
        Ok(primeiro.Gravar(a),"primeira geração");
        var antigo=new CostaArquivoTransacional(path);
        Ok(antigo.Ler(x=>x).SequenceEqual(a),"segundo leitor");
        Ok(primeiro.Gravar(b),"nova geração confirmada");
        Ok(antigo.GravarComDiagnostico(c)==G.ConflitoDeBase,"escritor obsoleto impedido");
        Ok(new CostaArquivoTransacional(path).Ler(x=>x).SequenceEqual(b),"conflito não alterou save");
        // A mesma instância só volta a escrever depois de reler a base.
        Ok(antigo.Ler(x=>x).SequenceEqual(b)&&antigo.Gravar(c),"releitura libera nova base");
        var falhaAntes=new CostaArquivoTransacional(path,(_,_)=>throw new IOException("teste"));
        Ok(falhaAntes.Ler(x=>x).SequenceEqual(c),"leitura antes de falha");
        Ok(falhaAntes.GravarComDiagnostico(d)==G.PublicacaoIndeterminada,"publicação incerta");
        Ok(new CostaArquivoTransacional(path).Ler(x=>x).SequenceEqual(c),"backup anterior recuperável");
        var falhaDepois=new CostaArquivoTransacional(path,(orig,dst)=>{File.Move(orig,dst);throw new IOException("teste");});
        Ok(falhaDepois.Ler(x=>x).SequenceEqual(c),"leitura antes da publicação");
        Ok(falhaDepois.GravarComDiagnostico(d)==G.PublicacaoIndeterminada,"publicação possivelmente concluída");
        Ok(new CostaArquivoTransacional(path).Ler(x=>x).SequenceEqual(d),"geração nova não apagada");
        Ok(falhaDepois.GravarComDiagnostico(a)==G.ConflitoDeBase,"não repetir escrita incerta");
    }
    var campo = typeof(CostaPreferencias).GetField("instancia",BindingFlags.Static|BindingFlags.NonPublic)!;
    void NovaInstancia(string nome)
    {
        campo.SetValue(null,null);
        UnityEngine.Application.persistentDataPath=Path.Combine(dir.FullName,nome);
        Directory.CreateDirectory(UnityEngine.Application.persistentDataPath);
        UnityEngine.Time.realtimeSinceStartup=0f;
    }
    string Salvo()
    {
        string path=Path.Combine(UnityEngine.Application.persistentDataPath,"CostaPreferencias-v1");
        return Encoding.UTF8.GetString(new CostaArquivoTransacional(path).Ler(x=>x));
    }
    void Esperar()
    {
        var obj=campo.GetValue(null)!;
        var t=typeof(CostaPreferencias).GetField("gravacao",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(obj) as Task;
        if(t!=null)try{t.Wait(4000);}catch(AggregateException){}
        CostaPreferencias.Atualizar();
    }

    NovaInstancia("prefs");
    CostaPreferencias.SetInt("estacao",1);
    CostaPreferencias.Encerrar();Esperar();
    Ok(Salvo().Contains("\"inteiro\":1"),"preferência inicial em disco");
    var externo=new CostaArquivoTransacional(Path.Combine(UnityEngine.Application.persistentDataPath,"CostaPreferencias-v1"));
    byte[] dados=externo.Ler(x=>x);
    Ok(externo.Gravar(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(dados).Replace("\"inteiro\":1","\"inteiro\":7"))),"outra instância altera preferência");
    CostaPreferencias.SetInt("estacao",2);
    CostaPreferencias.Encerrar();Esperar();
    Ok(CostaPreferencias.SomenteNestaSessao&&CostaPreferencias.GetInt("estacao")==2,"conflito vira preferência local, não trava");
    Ok(Salvo().Contains("\"inteiro\":7"),"cópia do outro escritor preservada");
    campo.SetValue(null,null);
    Ok(CostaPreferencias.GetInt("estacao")==7&&!CostaPreferencias.SomenteNestaSessao,"nova leitura recupera preferência publicada");

    NovaInstancia("falha");
    CostaPreferencias.SetInt("estacao",5);
    object instancia=campo.GetValue(null)!;
    var tarefa=typeof(CostaPreferencias).GetField("gravacao",BindingFlags.Instance|BindingFlags.NonPublic)!;
    tarefa.SetValue(instancia,Task.FromException<G>(new IOException("injeção de tarefa")));
    CostaPreferencias.Encerrar();
    Ok(CostaPreferencias.SomenteNestaSessao,"exceção de tarefa não escapa do encerramento");

    NovaInstancia("incerta");
    CostaPreferencias.SetInt("estacao",9);
    instancia=campo.GetValue(null)!;
    var pendente=new TaskCompletionSource<G>(TaskCreationOptions.RunContinuationsAsynchronously);
    tarefa.SetValue(instancia,pendente.Task);
    CostaPreferencias.Atualizar(true); // o snapshot novo aguarda o diagnóstico anterior
    pendente.SetResult(G.PublicacaoIndeterminada);
    Esperar();
    Ok(CostaPreferencias.SomenteNestaSessao,"fila respeita publicação anterior indeterminada");
    Ok(!Directory.GetFiles(UnityEngine.Application.persistentDataPath).Any(),"nenhuma gravação nova depois de resultado incerto");
}
finally {dir.Delete(true);}
Console.WriteLine($"{n} transactional preference diagnostics checks passed.");
