// Instrumenta apenas as chamadas e estados. Não simula renderização, física
// ou montagens nativas de Transform, nem mede FPS.
using UnityEngine;
using CostaLivre;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace UnityEngine
{
    internal record struct Vector3(float x, float y, float z)
    {
        internal static Vector3 up => new(0, 1, 0);
        internal static Vector3 down => new(0, -1, 0);
        internal static Vector3 back => new(0, 0, -1);
        internal static Vector3 forward => new(0, 0, 1);
        internal static Vector3 right => new(1, 0, 0);
        internal float sqrMagnitude => x*x + y*y + z*z;
        internal float magnitude => MathF.Sqrt(sqrMagnitude);
        internal Vector3 normalized => magnitude > 1e-5f ? this / magnitude : default;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x*b,a.y*b,a.z*b);
        public static Vector3 operator /(Vector3 a, float b) => new(a.x/b,a.y/b,a.z/b);
        internal static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a+(b-a)*Mathf.Clamp01(t);
        internal static Vector3 ClampMagnitude(Vector3 a,float limite) =>
            a.sqrMagnitude > limite*limite ? a / a.magnitude * limite : a;
    }
    internal record struct Color(float r, float g, float b, float a = 1f)
    {
        internal static Color white => new(1,1,1);
        internal static Color Lerp(Color a,Color b,float t) => new(Mathf.Lerp(a.r,b.r,t),Mathf.Lerp(a.g,b.g,t),Mathf.Lerp(a.b,b.b,t));
    }
    internal record struct Quaternion(float Y)
    {
        internal static Quaternion Euler(float x, float y, float z)
        {
            Medidas.Contar(ref Medidas.Euler);
            return new(y);
        }
        internal static Quaternion RotateTowards(Quaternion a, Quaternion b, float delta)
        {
            float d = Mathf.Repeat(b.Y-a.Y+180f, 360f)-180f;
            return new(MathF.Abs(d) <= delta || d == 0 ? b.Y : a.Y+MathF.CopySign(delta,d));
        }
    }
    internal static class Mathf
    {
        internal static float Abs(float v) => MathF.Abs(v);
        internal static float Max(float a,float b) => MathF.Max(a,b);
        internal static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        internal static float Lerp(float a,float b,float t) => a+(b-a)*Clamp01(t);
        internal static float InverseLerp(float a,float b,float t) => a != b ? Clamp01((t-a)/(b-a)) : 0;
        internal static float Repeat(float v,float max) => Math.Clamp(v-MathF.Floor(v/max)*max,0,max);
        internal static float SmoothStep(float a,float b,float t) => Lerp(a,b,t*t*(3-2*t));
        internal static float PingPong(float t,float max) => max-MathF.Abs(Repeat(t,2*max)-max);
    }
    internal enum PrimitiveType { Cube, Capsule, Sphere, Cylinder }
    internal enum LightType { Spot }
    internal enum LightShadows { None }
    internal enum QueryTriggerInteraction { Ignore }
    internal sealed class Texture2D { }
    internal sealed class Camera { internal static Camera main = new(); }
    internal static class Resources { internal static T Load<T>(string _) where T:new() => new T(); }
    internal static class Time { internal static float time, unscaledTime, deltaTime, unscaledDeltaTime; }
    internal sealed class Transform
    {
        internal Transform(GameObject dono) => gameObject = dono;
        internal readonly GameObject gameObject;
        internal Transform pai;
        internal Vector3 Pos;
        internal Quaternion Rot;
        internal Vector3 position
        {
            [MethodImpl(MethodImplOptions.NoInlining)] get { Medidas.Contar(ref Medidas.PosLeituras); return Pos; }
            [MethodImpl(MethodImplOptions.NoInlining)] set { Medidas.Contar(ref Medidas.PosEscritas); Pos=value; }
        }
        internal Quaternion rotation
        {
            [MethodImpl(MethodImplOptions.NoInlining)] get { Medidas.Contar(ref Medidas.RotLeituras); return Rot; }
            [MethodImpl(MethodImplOptions.NoInlining)] set { Medidas.Contar(ref Medidas.RotEscritas); Rot=value; }
        }
        internal void SetParent(Transform p, bool _) => pai=p;
    }
    internal sealed class GameObject
    {
        internal static readonly List<Light> Luzes = new();
        internal readonly Transform transform;
        internal bool activeSelf = true;
        internal bool activeInHierarchy => activeSelf && (transform.pai?.gameObject.activeInHierarchy ?? true);
        internal GameObject(string nome) => transform=new(this);
        internal void SetActive(bool ativo)
        {
            Medidas.Contar(ref Medidas.Ativacoes);
            activeSelf=ativo;
        }
        internal T AddComponent<T>() where T:new()
        {
            T componente = new();
            if (componente is Light luz) { luz.transform=transform; Luzes.Add(luz); }
            return componente;
        }
    }
    internal sealed class Light
    {
        internal Transform transform;
        internal LightType type;
        internal LightShadows shadows;
        internal Color color;
        internal float range, spotAngle, innerSpotAngle;
        internal bool Ligada = true;
        internal float Intensidade = 1f;
        internal bool enabled
        {
            get => Ligada;
            [MethodImpl(MethodImplOptions.NoInlining)] set { Medidas.Contar(ref Medidas.Luzes); Ligada=value; }
        }
        internal float intensity
        {
            get => Intensidade;
            [MethodImpl(MethodImplOptions.NoInlining)] set { Medidas.Contar(ref Medidas.Luzes); Intensidade=value; }
        }
    }
    internal static class Physics
    {
        internal const int DefaultRaycastLayers = -5;
        internal record struct Raio(Vector3 De,Vector3 Para,float RaioEsfera,float Distancia,int Camadas,QueryTriggerInteraction Gatilhos);
        internal static readonly List<Raio> Chamadas = new();
        internal static bool Registrar, Bloquear;
        internal static bool Linecast(Vector3 a,Vector3 b,int camadas,QueryTriggerInteraction gatilhos)
        {
            if (Registrar) Chamadas.Add(new(a,b,-1f,0,camadas,gatilhos));
            Medidas.Contar(ref Medidas.Linhas);
            return Bloquear;
        }
        internal static bool SphereCast(Vector3 origem,float raio,Vector3 rumo,out int acerto,float alcance,int camadas,QueryTriggerInteraction gatilhos)
        {
            if (Registrar) Chamadas.Add(new(origem,rumo,raio,alcance,camadas,gatilhos));
            Medidas.Contar(ref Medidas.Esferas);
            acerto = 0;
            return Bloquear;
        }
    }
}

namespace CostaLivre
{
    internal static class CostaText { internal static string L(string en,string pt) => pt; }
    internal static class CostaAcousticScene { internal enum Floor { Carpet } }
    internal sealed class CostaCitizenVisibility
    {
        internal static bool Protegido;
        internal void Solo(Vector3 pos, Camera cam) { }
        internal bool CanChange(Vector3 ponto,Transform proprio,float distancia) => !Protegido;
    }
    internal sealed class CostaNpcReactions
    {
        internal enum SurrenderState { None, Refem }
        internal bool Alive = true, DespawnReady, IsLaunched, IsRecovering, IsIntimidated, OwnsDespawn, Replica;
        internal int Reinicios;
        internal SurrenderState Surrender;
        internal static CostaNpcReactions Attach(GameObject alvo,HarborCharacter pessoa,float vida,float coragem,bool canDropCash) =>
            pessoa.Reacao = new();
        internal void SetReplica(bool v) => Replica=v;
        internal void ResetForSpawn(float vida) { Alive=true; Reinicios++; }
    }
    internal sealed class HarborCharacter
    {
        internal enum Gesture { Reach }
        internal enum Motion { Walk, Idle }
        internal readonly Transform Root = new GameObject("pessoa").transform;
        internal CostaNpcReactions Reacao;
        internal (float,Vector3) Mao;
        internal (Motion,float,float) Corpo;
        internal int Gestos, Animacoes, Liberacoes;
        internal static bool MoverNaAnimacao;
        internal void WearTexture(Texture2D t) { }
        internal void PlayGesture(Gesture gesto,float ciclo,Vector3 alvo) { Mao=(ciclo,alvo); Gestos++; }
        internal void AnimateDistance(Motion m,float distancia,float ciclo=1f)
        {
            Corpo=(m,distancia,ciclo);
            Animacoes++;
            // Garante que a origem da física seja lida depois deste ponto.
            if (MoverNaAnimacao) Root.Pos += new Vector3(.0017f,0,0);
        }
        internal void Release() => Liberacoes++;
    }
    internal sealed class HarborBlockout
    {
        internal enum Finish { Glass, Metal }
        internal readonly List<HarborCharacter> Atendentes = new();
        internal readonly List<GameObject> Placas = new(), Caixas = new();
        internal GameObject Box(string nome,Vector3 p,Vector3 size,Color cor,bool solid=false,Finish finish=default) =>
            Part(null,PrimitiveType.Cube,nome,p,size,cor,solid,finish);
        internal GameObject Part(Transform pai,PrimitiveType forma,string nome,Vector3 p,Vector3 size,Color cor,bool solid=false,Finish finish=default)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(pai,false);
            go.transform.Pos=p;
            if (nome == "Street opening sign") Placas.Add(go);
            if (nome == "Morning stock") Caixas.Add(go);
            return go;
        }
        internal HarborCharacter Person(string nome,Transform pai,Vector3 p,Color cor)
        {
            var ator = new HarborCharacter();
            ator.Root.SetParent(pai,false);
            ator.Root.Pos = p;
            Atendentes.Add(ator);
            return ator;
        }
        internal void MarkFootFloor(GameObject obj,CostaAcousticScene.Floor piso) { }
    }
}

internal static class Medidas
{
    internal static bool Ativas;
    internal static int PosLeituras, PosEscritas, RotLeituras, RotEscritas, Euler, Luzes, Ativacoes, Esferas, Linhas;
    internal static void Contar(ref int contador) { if (Ativas) contador++; }
    internal static void Reiniciar() => PosLeituras=PosEscritas=RotLeituras=RotEscritas=Euler=Luzes=Ativacoes=Esferas=Linhas=0;
    internal static (int pos, int movimento, int rot, int giro, int euler, int luz, int props, int esfera, int linha) Ler() =>
        (PosLeituras,PosEscritas,RotLeituras,RotEscritas,Euler,Luzes,Ativacoes,Esferas,Linhas);
}

internal sealed class Cena
{
    internal readonly HarborBlockout Arte = new();
    internal readonly Transform Raiz = new GameObject("mundo").transform;
    internal readonly Light[] Luzes;
    internal readonly Vector3[] Inicio;
    internal readonly Action<bool> Replicar;
    internal readonly Action<float,Vector3> Atualizar;
    internal readonly Func<Vector3,Transform> Ouvir;
    internal readonly Func<Vector3,string> Dica;
    internal readonly Func<Vector3,bool> Usar;
    internal readonly Func<string> Aviso;
    internal readonly Action Liberar;
    internal Cena(bool nova)
    {
        GameObject.Luzes.Clear();
        if (nova)
        {
            var vida = new CostaVenueLife(Arte,Raiz);
            Replicar=vida.SetReplicated; Atualizar=vida.Update; Ouvir=vida.NearestSpeaker;
            Dica=vida.Prompt; Usar=vida.Use; Aviso=()=>vida.Notice; Liberar=vida.Release;
        }
        else
        {
            var vida = new CostaVenueLifeAntes(Arte,Raiz);
            Replicar=vida.SetReplicated; Atualizar=vida.Update; Ouvir=vida.NearestSpeaker;
            Dica=vida.Prompt; Usar=vida.Use; Aviso=()=>vida.Notice; Liberar=vida.Release;
        }
        Luzes=GameObject.Luzes.ToArray();
        Inicio=Arte.Atendentes.Select(p=>p.Root.Pos).ToArray();
    }
    internal int Local(Transform t) => Arte.Atendentes.FindIndex(a=>a.Root==t);
}

internal static class Programa
{
    private static void Exigir(bool v,string nome)
    {
        if (!v) throw new Exception(nome);
    }

    private static void Comparar()
    {
        var a = new Cena(false);
        var b = new Cena(true);
        Exigir(a.Inicio.SequenceEqual(b.Inicio) && a.Inicio.Length==6,"seis origens reais");
        float[] horas = { 0f,4.9f,5f,5.99f,6f,6.05f,6.2f,6.35f,6.72f,7f,7.2f,8.95f,9f,9.05f,9.35f,
            10f,12f,17.7f,18f,19.9f,20f,20.35f,21f,21.7f,21.95f,22f,23f,23.9f,24f };
        float[] passos={ 0,1f/15,1f/30,1f/60,1f/120,.005f };
        int esferas=0,linhas=0,usos=0,retornos=0,gestos=0;
        long comandos=0;
        const int quadros=36000;
        var rnd=new Random(17);
        var raios = new List<Physics.Raio>();
        Physics.Registrar=true;
        for(int k=0;k<quadros;k++)
        {
            int i=k<1800 ? 0 : (k/720)%6;
            float hora=k<1800 ? 0f : horas[(k/21)%horas.Length];
            Time.unscaledTime=k/60f;
            Time.time=k/60f;
            Time.deltaTime=passos[k%passos.Length];
            Time.unscaledDeltaTime=passos[(k+1)%passos.Length];
            bool rede=(k/633)%3==2;
            a.Replicar(rede);
            b.Replicar(rede);
            CostaCitizenVisibility.Protegido=(k/43)%4==1;
            Physics.Bloquear=k%29<7;
            HarborCharacter.MoverNaAnimacao=k%41==0;
            if(k>=1800 && (k%341==0 || k%941==0 || k%97==0))
            {
                var p0=a.Arte.Atendentes[i];
                var p1=b.Arte.Atendentes[i];
                if(k%341==0)
                {
                    p0.Reacao.Alive=p1.Reacao.Alive=false;
                    p0.Reacao.DespawnReady=p1.Reacao.DespawnReady=true;
                }
                if(k%941==0)
                    p0.Reacao.Alive=p1.Reacao.Alive=true;
                if(k%97==0)
                {
                    var deslocamento=new Vector3(rnd.Next(-3,4)*.05f,0,rnd.Next(-3,4)*.05f);
                    p0.Root.Pos=p1.Root.Pos=a.Inicio[i]+deslocamento;
                    p0.Reacao.IsLaunched=p1.Reacao.IsLaunched=k%3==1;
                    p0.Reacao.IsRecovering=p1.Reacao.IsRecovering=k%7==2;
                    p0.Reacao.IsIntimidated=p1.Reacao.IsIntimidated=k%11==3;
                    p0.Reacao.Surrender=p1.Reacao.Surrender=k%13==4
                        ? CostaNpcReactions.SurrenderState.Refem : CostaNpcReactions.SurrenderState.None;
                    // Um modificador externo não pode tornar o cache obsoleto.
                    a.Luzes[i].Intensidade=b.Luzes[i].Intensidade=.17f;
                    a.Luzes[i].Ligada=b.Luzes[i].Ligada=!a.Luzes[i].Ligada;
                    a.Arte.Caixas[i].activeSelf=b.Arte.Caixas[i].activeSelf=!a.Arte.Caixas[i].activeSelf;
                    a.Arte.Placas[i].activeSelf=b.Arte.Placas[i].activeSelf=!a.Arte.Placas[i].activeSelf;
                }
            }
            Vector3 visitante=a.Inicio[i]+new Vector3((k%121) switch {0=>42f,1=>MathF.BitIncrement(42f),2=>MathF.BitDecrement(42f),
                3=>18f,4=>-18f,5=>-42f,_=>0f},0,0);
            Vector3 jogador=a.Inicio[i]-new Vector3(-.46f,.03f,1.50f)+new Vector3((k%4) switch {0=>0f,1=>1.2f,2=>1.21f,_=>-.7f},0,0);
            Physics.Chamadas.Clear();
            a.Atualizar(hora,visitante);
            string dica=a.Dica(jogador);
            bool usou=a.Usar(jogador);
            string aviso=a.Aviso();
            int ouvindo=a.Local(a.Ouvir(visitante));
            raios.Clear(); raios.AddRange(Physics.Chamadas);
            Physics.Chamadas.Clear();
            b.Atualizar(hora,visitante);
            Exigir(dica==b.Dica(jogador) && usou==b.Usar(jogador) && aviso==b.Aviso() &&
                ouvindo==b.Local(b.Ouvir(visitante)),$"dica/terminal/áudio no quadro {k}");
            Exigir(raios.SequenceEqual(Physics.Chamadas),$"consulta de colisão mudou no quadro {k}");
            esferas+=raios.Count(r=>r.RaioEsfera>=0); linhas+=raios.Count(r=>r.RaioEsfera<0);
            if (usou) usos++;
            comandos+=raios.Count;
            for(int j=0;j<6;j++)
            {
                var p=a.Arte.Atendentes[j];
                var q=b.Arte.Atendentes[j];
                var l=a.Luzes[j];
                var m=b.Luzes[j];
                Exigir(p.Root.Pos==q.Root.Pos && p.Root.Rot==q.Root.Rot && p.Root.gameObject.activeSelf==q.Root.gameObject.activeSelf &&
                    p.Mao==q.Mao && p.Corpo==q.Corpo && p.Gestos==q.Gestos && p.Animacoes==q.Animacoes &&
                    p.Reacao.Alive==q.Reacao.Alive && p.Reacao.Replica==q.Reacao.Replica && p.Reacao.Reinicios==q.Reacao.Reinicios &&
                    l.Ligada==m.Ligada && l.Intensidade==m.Intensidade &&
                    a.Arte.Placas[j].activeSelf==b.Arte.Placas[j].activeSelf &&
                    a.Arte.Caixas[j].activeSelf==b.Arte.Caixas[j].activeSelf,$"estado divergente no quadro {k}, local {j}");
            }
        }
        foreach(var p in a.Arte.Atendentes) { retornos+=p.Reacao.Reinicios; gestos+=p.Gestos; }
        a.Liberar(); b.Liberar();
        Exigir(a.Arte.Atendentes.All(p=>p.Liberacoes==1) && b.Arte.Atendentes.All(p=>p.Liberacoes==1),"liberação");
        Exigir(esferas>0 && linhas>0 && usos>0 && retornos>0 && gestos>0,
            $"cobertura: {esferas} esferas, {linhas} raios, {usos} usos, {retornos} retornos e {gestos} gestos");
        Physics.Registrar=Physics.Bloquear=CostaCitizenVisibility.Protegido=HarborCharacter.MoverNaAnimacao=false;
        Console.WriteLine($"{quadros} quadros × 6 locais equivalentes; {comandos} raios/esferas com parâmetros idênticos ({linhas} raios, {esferas} esferas); {usos} usos, {gestos} gestos e {retornos} retornos.");
    }

    private static void Medir(string nome, bool rede, bool perto)
    {
        var a=new Cena(false);
        var b=new Cena(true);
        a.Replicar(rede);
        b.Replicar(rede);
        Vector3 onde = perto ? a.Inicio[0] : new Vector3(3000,0,3000);
        // Diurno, em repouso após a caminhada natural. A cadência de luz
        // segue avançando mesmo com a hora do mundo congelada.
        Time.deltaTime = Time.unscaledDeltaTime = 1f/60;
        const int n=200000;
        double Amostrar(Cena local,int quadros)
        {
            float t=Time.unscaledTime;
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            long agora=Stopwatch.GetTimestamp();
            for(int i=0;i<quadros;i++)
            {
                t+=1f/60;
                Time.unscaledTime=Time.time=t;
                local.Atualizar(12f,onde);
            }
            double ms=Stopwatch.GetElapsedTime(agora).TotalMilliseconds;
            if(quadros==n) Exigir(GC.GetAllocatedBytesForCurrentThread()==bytes,"alocação após aquecer");
            return ms;
        }
        Amostrar(a,10000); Amostrar(b,10000);
        Medidas.Ativas=true;
        Medidas.Reiniciar(); Amostrar(a,120); var antes=Medidas.Ler();
        Medidas.Reiniciar(); Amostrar(b,120); var depois=Medidas.Ler();
        Medidas.Ativas=false;
        Exigir(antes.movimento==depois.movimento && antes.esfera==depois.esfera && antes.linha==depois.linha,"simulação reduzida");
        Exigir(antes.luz>depois.luz && depois.luz==0 && antes.props>depois.props && depois.props==0,"luzes e props em repouso");
        if (perto && !rede)
            Exigir(antes.giro>0 && depois.giro==0 && antes.euler>0 && depois.euler==0 && antes.pos==depois.pos,"atendente em repouso");
        Console.WriteLine($"{nome}: 120 quadros, posição (ler/gravar) {antes.pos}/{antes.movimento}→{depois.pos}/{depois.movimento}, giro {antes.giro}→{depois.giro}, Euler {antes.euler}→{depois.euler}, luz {antes.luz}→{depois.luz}, SetActive {antes.props}→{depois.props}.");
        double[] ta=new double[7], tb=new double[7];
        for(int j=0;j<ta.Length;j++)
            if (j%2==0) { ta[j]=Amostrar(a,n); tb[j]=Amostrar(b,n); }
            else { tb[j]=Amostrar(b,n); ta[j]=Amostrar(a,n); }
        Array.Sort(ta); Array.Sort(tb);
        Console.WriteLine($"{nome}: mediana de 7 × {n} quadros em .NET {ta[3]:F2}→{tb[3]:F2} ms; 0 B alocados.");
    }

    public static void Main()
    {
        Comparar();
        Medir("Solo distante",false,false);
        Medir("Solo no terminal",false,true);
        Medir("Réplica",true,true);
    }
}
