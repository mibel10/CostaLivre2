using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using CostaLivre;
using Tecido = CostaLivre.CostaEsculturaVeicularHd.Tecido;

int testes = 0;
int maior = 0;
void Checar(bool condicao,string motivo) { testes++; if (!condicao) throw new Exception(motivo); }
var perfis = new[] { "Brasa","Vila","Serra","Furia","Corvo","Falcao" };
HashSet<int> aros = new(), farois = new(), paineis = new(), frentes = new();
foreach (string nome in perfis)
{
    Checar(CostaEsculturaVeicularHd.Obter(nome,out var m),nome);
    Tecido suporte=new(), acabamento=new(), carroceria=new();
    CostaEsculturaVeicularHd.Frente(m,suporte,acabamento,carroceria);
    Checar(frentes.Add(Assinatura(suporte,acabamento,carroceria)),"frentes iguais");
    Validar(suporte,acabamento,carroceria);
    var total=suporte.Pontos.Count+acabamento.Pontos.Count+carroceria.Pontos.Count;
    Tecido saia=new(), frisos=new();
    CostaEsculturaVeicularHd.SaiaETraseira(m,saia,frisos);
    Validar(saia,frisos);
    total+=saia.Pontos.Count+frisos.Pontos.Count;
    foreach(bool traseira in new[] {false,true})
    foreach(int lado in new[] {-1,1})
    {
        Tecido moldura=new(), refletor=new(), emissor=new();
        CostaEsculturaVeicularHd.Optica(m,lado,traseira,moldura,refletor,emissor);
        Validar(moldura,refletor,emissor);
        total+=moldura.Pontos.Count+refletor.Pontos.Count+emissor.Pontos.Count;
        if (!traseira && lado==1) Checar(farois.Add(Assinatura(moldura,refletor,emissor)),"ópticas iguais");
        var z = emissor.Pontos.Select(v=> v.Z*(traseira?-1:1));
        Checar(z.Min()>.015f && z.Max()>.07f && z.Max()<.104f,"óptica sem profundidade real");
        Checar(moldura.Pontos.Any(v=>Math.Abs(v.Z)<.008f),"moldura não volta ao encaixe");
    }
    foreach (int lado in new[] {-1,1})
    {
        Tecido liga=new(), polido=new(), disco=new();
        CostaEsculturaVeicularHd.Roda(m,lado,.127f,m.Layout == 2?.185f:m.Layout>=3?.242f:.206f,liga,polido,disco);
        Validar(liga,polido,disco);
        total+=2*(liga.Pontos.Count+polido.Pontos.Count+disco.Pontos.Count);
        if(lado==1) Checar(aros.Add(Assinatura(liga,polido,disco)),"desenho de rodas repetido");
        foreach(var v in liga.Pontos.Concat(polido.Pontos).Concat(disco.Pontos))
            Checar(v.X*lado>.05f && v.X*lado<.18f && v.Y*v.Y+v.Z*v.Z<.071f, "roda invade o pneu ou eixo");
    }
    {
        Tecido painel=new(), metal=new(), leds=new(), apoio=new();
        CostaEsculturaVeicularHd.Cabine(m,painel,metal,leds,apoio);
        Validar(painel,metal,leds,apoio);
        total+=painel.Pontos.Count+metal.Pontos.Count+leds.Pontos.Count+apoio.Pontos.Count;
        Checar(paineis.Add(Assinatura(painel,metal,leds,apoio)),"paineis repetidos");
        float olhosY=m.Layout>=3 ? .19f:.23f, olhosZ=m.Layout>=3 ? -.39f:-.48f;
        // PivoDoVolante + deslocamento real de OlhoDaCabine, origem local do painel deslocada -0.06/+0.20.
        Vector3 camera=new(-.48f+(m.Layout>=3?.12f:.10f),olhosY+.06f,olhosZ-.20f);
        float tan=MathF.Tan(40.5f*MathF.PI/180f);
        int dentro=0;
        foreach(var p in leds.Pontos)
        {
            var d=p-camera;
            float y=d.Y*MathF.Cos(.10472f)+d.Z*MathF.Sin(.10472f);
            float z=-d.Y*MathF.Sin(.10472f)+d.Z*MathF.Cos(.10472f);
            if (z>.08f && Math.Abs(y/z)<tan && Math.Abs(d.X/z)<tan*16/9) dentro++;
        }
        Checar(dentro==leds.Pontos.Count,"indicadores fora do quadro da cabine");
    }
    Checar(total<55000,$"orçamento de geometria excedido: {nome} tem {total}");
    maior=Math.Max(maior,total);
}
foreach(string nome in new[]{"Compact","StreetBike","Sedan","Executive","__","Ambulancia","Kombi"})
    Checar(!CostaEsculturaVeicularHd.Obter(nome,out _),"modelo base convertido indevidamente: "+nome);
Console.WriteLine($"Seis carros distintos; {testes} verificações de geometria; máximo {maior} vértices antes dos bancos.");

string root = args.Length > 0 ? args[0] : ".";
string src(string n) => File.ReadAllText(Path.Combine(root,"Assets/HarborPrototype",n+".cs"));
string runtime=src("CostaVehicle.EsculturaHd"), update=src("HarborRun.GeometriaVeicularHd"), owned=src("CostaMalhasVeiculoHd");
Checar(src("CostaVehicle").Contains("!traffic && !service && customizable"),"validação de criação");
Checar(src("CostaVehicle").Contains("if (preview && art.PacoteHdAtivo) DefinirEsculturaHd"),"entrada da oficina/concessionária");
Checar(src("CostaVehicleBuild").Contains("SincronizarEsculturaHd();"),"troca de tuning");
Checar(update.Contains("harbor.PacoteHdAtivo") && update.Contains("carroP2"),"roteamento P1/P2");
Checar(runtime.Contains("Grupo(roda,") && runtime.Contains("BuildPart.Wheels"),"roda segue bracos existentes sem esconder tuning");
Checar(runtime.Contains("AplicarLuzNaLente(lampProperties,ancoragem") && runtime.Contains("RestaurarOriginais(atual.LentesOriginais)"),"farol/remoção");
Checar(owned.Split("parent.gameObject.layer").Length==3 && !owned.Contains("AddComponent<Light>"),"máscara e orçamento");
Checar(owned.Contains("OnDestroy() => Limpar()") && owned.Contains("Destroy(malha)") && runtime.Contains("esculturaHd.Limpar()"),"remoção dos meshes");
Console.WriteLine($"{testes} verificações aprovadas (inclui shape dos seis perfis, projeção da cabine e contratos de integração).");

void Validar(params Tecido[] lotes)
{
    foreach(var t in lotes)
    {
        Checar(t.Pontos.Count>=4 && t.Pontos.Count==t.Uv.Count && t.Triangulos.Count%3==0,"malha malformada");
        foreach (var v in t.Pontos)
            Checar(float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z) && v.LengthSquared()<12, "vértice inválido");
        for(int i=0;i<t.Triangulos.Count;i+=3)
        {
            int a=t.Triangulos[i],b=t.Triangulos[i+1],c=t.Triangulos[i+2];
            Checar((uint)a<t.Pontos.Count && (uint)b<t.Pontos.Count && (uint)c<t.Pontos.Count,"índice");
            var norm=Vector3.Cross(t.Pontos[b]-t.Pontos[a],t.Pontos[c]-t.Pontos[a]);
            Checar(norm.LengthSquared()>=1e-16 && float.IsFinite(norm.LengthSquared()),"triângulo degenerado");
        }
    }
}
static int Assinatura(params Tecido[] lotes)
{
    HashCode h = new();
    foreach(var t in lotes)
    {
        foreach(var v in t.Pontos) h.Add(v);
        foreach(var i in t.Triangulos) h.Add(i);
    }
    return h.ToHashCode();
}
