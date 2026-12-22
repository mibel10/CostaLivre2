// Adaptadores das dependências externas à campanha. Os nós, o runner, o frete,
// a escolta de passageiros, o ledger, o checkpoint e o arquivo vêm direto de Assets.
using UnityEngine;
namespace CostaLivre
{
    internal static class CostaParkour
    {
        internal static bool Fits(Vector3 p) => !Physics.Bloqueado;
        internal static bool Sweep(Vector3 de, Vector3 ate) => !Physics.Bloqueado;
    }

    internal static class CostaEncounter { internal const int VidaPadrao = 75, VidaComVitalidade = 95; }
    internal static class CostaText
    {
        internal static bool Portuguese=true;
        internal static string L(string en,string pt) => Portuguese ? pt : en;
    }
    internal sealed class HarborBlockout
    {
        public static readonly Vector3 Cargo=new(17,0,12),Safehouse=new(-20,0,-11);
        public static readonly Color Mint=default,Amber=default;
        public readonly GameObject PortaoDoPier=new("portão");
        public GameObject Box(string nome,Vector3 ponto,Vector3 tamanho,Color cor,bool solid=false,string surface=null,bool bake=true)
        { var g=new GameObject(nome); g.transform.position=ponto; g.transform.localScale=tamanho; return g; }
        public enum Finish { Standard, Metal }
        public GameObject Part(Transform parent,PrimitiveType type,string nome,Vector3 p,Vector3 size,Color cor,
            Finish finish=Finish.Standard) => Box(nome,p,size,cor);
        public void Sign(string nome,Vector3 p,float size,Color c,float yaw=0) { }
        public void NeonTrim(Vector3 p,Vector3 size,Color c) { }
        public object MaterialNeon(Color c) => null;
        public HarborCharacter Person(string nome,Transform parent,Vector3 pos,Color c)
        {
            var corpo=new HarborCharacter();
            corpo.Root.position=pos;
            corpo.Root.SetParent(parent,false);
            corpo.Root.gameObject.name=nome;
            return corpo;
        }
        internal void VestirCena(HarborCharacter corpo, string molde, Color tinta)
        {
            if (corpo.Figurino != null || molde is not ("Estafeta" or "Marujo" or "Faroleiro" or "Diretoria" or "Arquivo" or "Passeio"))
                throw new InvalidOperationException("Traje repetido ou desconhecido: " + molde);
            corpo.Figurino = molde;
        }
        public Transform WeaponFlash(Transform origem) => origem;
    }
    internal class HarborCharacter
    {
        internal string Figurino;
        internal enum Motion { Idle,Run,Walk }
        internal readonly Transform Root=new GameObject("pessoa").transform;
        internal void Release() => Root.gameObject.SetActive(false);
        internal void Passageiro(CostaVehicle taxi) { }
        internal void Animate(Motion m,bool snap=false) { }
        internal void HoldWeapon(bool a,int b,bool c) { }
        internal void AnimarOponente(Transform adereco, bool movendo, bool alerta, float distancia2)
        {
            if (adereco == null || !adereco.IsChildOf(Root) || !(distancia2 >= 0f))
                throw new InvalidOperationException("Adereço do oponente sem vínculo");
            adereco.position = WeaponHand;
        }
        internal void BatidaDaAcao(int indice)
        {
            if (indice != 0) throw new InvalidOperationException("Ação incompatível com o elenco");
        }
        internal Vector3 WeaponHand => Root.position;
    }
    internal static class HarborArsenal
    {
        internal static void ReleaseShot(AudioClip c) { }
        internal static AudioClip MakeShot(string n,int i) => null;
        internal static Transform BuildModel(HarborBlockout h,Transform t,int i) => t;
    }
    internal class CostaAssistenciaMira { internal void Considerar(Collider c) { } }
    internal static class CostaTvSettings { internal const bool ReduzirClaroes=true; }
    internal class CostaEffects
    {
        internal enum Cue { PanelOpen,MetalHit }
        internal void Play(Cue c,float volume) { }
        internal void PlayAt(Cue c,Vector3 p,float volume) { }
        internal void PlayShot(AudioClip c,Vector3 p,float volume) { }
    }
    internal static class CostaBuildTuning { internal static Vector3 CityWorkshop=new(-40,0,51); }
    internal static class CostaCity
    {
        internal readonly record struct District(string Name,float Center)
        {
            internal Rect Area => new(-104f, Center - 65f, 154f, 130f);
        }
        internal static District[] Districts={new("Calado",265),new("Vértice",495),new("Costa Rosa",721)};
        internal const float HighwayX=-30;
        // Retângulos de recuperação usados pelo checkpoint; sem o mundo Unity.
        internal static Rect AreaMorroDaMare => new(-141f, -60f, 89f, 67f);
        internal static Rect AreaResortVice => new(-13.8f, Districts[2].Center + 48.35f, 48.1f, 14.05f);
        internal static int RegionAt(Vector3 p)
        {
            for (int i = 0; i < Districts.Length; i++)
                if (Districts[i].Area.Contains(new Vector2(p.x, p.z))) return i;
            return p.z >= 168f ? Districts.Length : Districts.Length + 1;
        }
        internal static Vector3 Electronics=new(-10,0,98), GunShop=new(7,0,57), Jeweler=new(-8,0,56);
        internal static Vector3 Museum=new(-99,0,98), Hotel=new(-55,0,56), Station=new(-54,0,99);
        internal static Vector3[] Vendors={new(-23,0,45),new(-83,0,132)};
        internal static Vector3[] Estate={new(-102,0,53),new(-102,0,141),new(-54,0,141)};
        internal static string RegionName(Vector3 p) => "Santa Luz";
    }
    internal class CostaBag
    {
        internal static readonly int[] Catalog=new int[16];
        internal const int LegacyCatalogSize=10, Capacity=10;
        internal int[] Amounts=Array.Empty<int>();
        internal int Count => Amounts.Sum();
    }
    internal static class CostaSede { internal static bool Perto(Vector3 p,Vector3 m) => (p-m).sqrMagnitude<=9f; }
    internal static class CostaBanda { internal const float Intervalo=.68f; }
    internal class CostaJobs
    {
        internal CostaLedger Ledger;
        internal CostaLedger.Account Account;
        internal bool InProgress;
        internal static bool Near(Vector3 p,Vector3 m,float r)
        { float x=p.x-m.x,z=p.z-m.z; return x*x+z*z<=r*r; }
    }
    internal sealed partial class CostaVehicle
    {
        internal enum Style { Kombi, Compact, Sedan, Caminhao, Guincho, Ambulancia }
        internal static bool ViaBloqueada;
        internal static Vector3? VagaOcupada;
        internal static CostaVehicle CompactoEmCena;
        internal void SetRunningLights(float night) { }
        internal float SimulatedTravel(Vector3 p,Quaternion r,Vector3 d,float metros) => ViaBloqueada ? 0 : metros;
        internal readonly Transform Root=new GameObject("veículo").transform;
        internal Vector3 Home;
        internal bool Wrecked,IsBike,FuelBurning,RetiradoDoFluxo;
        internal Quaternion RotacaoDeColisao => Root.rotation;
        internal Quaternion RotacaoCabine => Root.rotation;
        internal Vector3 RaizOcupante(int indice) => Root.position;
        internal static int LadoBloqueado;
        internal bool TryExit(Vector3 centro,Quaternion q,int lado,out Vector3 destino)
        {
            destino=centro+q*Vector3.right*(lado*1.5f);
            return !Physics.Bloqueado && lado!=LadoBloqueado;
        }
        internal bool TryBestExit(int lado,out int escolhido,out Vector3 destino)
        {
            escolhido=lado;
            if (TryExit(Root.position,Root.rotation,lado,out destino)) return true;
            escolhido=-lado;
            return TryExit(Root.position,Root.rotation,-lado,out destino);
        }
        internal float Speed;
        internal Vector2 Damage;
        internal CostaVehicle(HarborBlockout art,Transform local,Vector3 pos,float yaw,Color cor,Style style=default,
            bool traffic=false,bool preview=false)
        {
            Home=Root.position=pos;
            Root.rotation=Quaternion.Euler(0,yaw,0);
            Root.SetParent(local,false);
            if (style==Style.Compact && traffic && preview) CompactoEmCena=this;
        }
        internal void StopForBoarding() => Speed=0;
        internal void Reset() { Root.position=Home; Speed=0; Wrecked=false; }
        internal void ApplyNetwork(Vector3 pos,float yaw,float speed,bool snap)
        { Root.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0)); Speed=speed; }
        internal void SetDamage(Vector2 d) => Damage=d;
        internal void FollowPresentation() { }
        internal bool PodeRestaurarEm(Vector3 p,Quaternion q,Collider c) => !Physics.Bloqueado &&
            !(VagaOcupada is Vector3 ocupada && CostaJobs.Near(p,ocupada,1f));
        internal CostaVagaDeRetomada VagaEm(Vector3 p,float angulo) => new(p.x,p.y,p.z,2,1.7f,4.4f,angulo);
        internal CostaVagaDeRetomada VagaInicial => VagaEm(Home,0);
    }
    internal class CostaHeistRun { }
    internal class CostaHeistReceipt { }
    internal static class CostaHeistConsequences { internal struct Estado { } }
    internal sealed partial class CostaLedger
    {
        private static bool ValidarJournalDeAssaltos(Book b) => b.heists.Length==0 && b.heistReceipts.Length==0;
    }
    internal class CostaWorldBeacon
    {
        internal static Vector3? OutroPortao;
        internal CostaWorldBeacon(Transform t) { }
        internal void Set(Vector3? p) { OutroPortao=p; }
        internal void Dispose() { OutroPortao=null; }
        internal void Update(float t) { }
    }
    internal class CostaTraffic
    {
        internal static CostaTraffic Current;
        internal class Evento { internal Vector3 escolta; internal bool interceptado; }
        internal Evento Incident;
        internal void AcompanharComboio(bool a) { }
    }
    internal static class CostaAudioMix
    {
        internal enum Canal { Musica,Radio,Dialogo }
        internal static float Nivel(Canal c) => 1;
        internal static void Roteiar(AudioSource som,Canal c) { }
        internal const float GanhoLocalDaMusica = 1f;
    }
    internal static class CostaProgression { internal enum Perk { Vitality } }
    internal static class HarborDaylight
    {
        internal const float StartHour=8;
        internal static double CycleSecondsFromHour(float hour) => hour*3600;
    }
    internal class Botao
    {
        internal bool ativo;
        internal bool WasPressedThisFrame() => ativo;
        internal bool wasPressedThisFrame => ativo;
    }
    internal class Controle
    {
        internal readonly Botao buttonEast=new(),buttonSouth=new();
    }
    internal static class CostaUi
    {
        internal static bool DicasDeControle;
        internal static Controle MenuPad;
        internal static bool Button(Rect r,string txt,GUIStyle style) => false;
        internal static void DrawPointer() { }
        internal static void Update(bool agir,bool confirmTouchOnRelease,int scope) { }
    }
    internal static class SafeAreaFitter { internal static Rect AreaDaTela => new(0,0,1280,720); }

    public sealed partial class HarborRun
    {
        private readonly Componente prisao = new(), boliche22 = new(), ceu22 = new();
        // As atividades paralelas não entram no percurso de campanha isolado.
        private bool MissaoCriada23Ativa => false;
        private bool CorridaCriada23Ativa => false;

        // Representação mínima do restante do HarborRun.
        private enum FieldOverlay { None,Frete }
        private enum RunState { FindCargo }
        private sealed class Componente
        {
            internal int MaximumHealth => CostaEncounter.VidaPadrao;
            internal bool Ativa => false;
            internal CostaVehicle Carro => null;

            public bool Online,Hosting,Connecting,BlocksWorld,BlocksGameplay,Active,Ativo,ReduzirMovimento;
            public CostaCampaign Campaign;
            public CostaVehicle[] VehiclesForAudio;
            public int Health=100;
            public void RestoreHealth(int delta) => Health+=delta;
            public void SetMaximumHealth(int n) { }
            public void ResetInput() { }
            public void ClearWaypoint() { }
            public void Clear() => Active=false;
            public void Stop() { }
            public void Begin(string text,float t,float fade,string info=null) { }
            public void Draw() { }
        }
        private readonly Componente session=new(),vehicleMotion=new(),encounter=new(),deathScreen=new(),sideJobs=new(),
            touch=new(),haptics=new(),cityMap=new(),transitions=new(),minigames=new(),cinematics=new(),chamado=new(),
            traffic=new(),menu=new();
        private readonly Botao interact=new(),openMenu=new();
        private readonly Transform transform=new GameObject("mundo").transform,playerModel=new GameObject("avatar").transform;
        private readonly Camera followCamera=new GameObject("câmera").AddComponent<Camera>();
        private readonly CapsuleCollider player=new GameObject("jogador").AddComponent<CapsuleCollider>();
        private readonly HarborCharacter playerBody=new();
        private readonly CostaEffects effects=new();
        private readonly HarborBlockout harbor=new();
        private readonly GameObject cargo=new("carga");
        private readonly CostaJobs jobs=new();
        private readonly CostaVehicle[] cars=new CostaVehicle[CostaVehicle.GarageSize];
        private CostaVehicle car;
        private Vector3 groundVelocity;
        private int CurrentSeat=-1,CurrentLift=-1,soloLift=-1,soloSeat=-1,wantedLevel;
        private float yaw,pitch,stamina=5,airbornePeak;
        private double soloDaySeconds;
        private bool cursorCapturado,worldReady=true,enteredRun=true,inMenu,pausedForFocus,harborJob,EstouNaLancha,
            Mergulhando,grounded=true,pursuit,segundaFrentePorto,UsandoPlanoSolo,Sliding,CampaignShowcaseActive,
            photoActive,walking,runningPose,aimingPose;
        private const float MaxStamina=5,RaioDaCamera=.2f;
        private float ganhoDeFundo=1;
        private object secondPlayer,football;
        private string replayRecord;
        private FieldOverlay overlay;
        private RunState state;
        private GUIStyle serviceButton;
        private CostaCampaignRunner campaignRunner,suspendedCampaign;
        private CostaCampaign.Progress CampaignProgress => jobs.Account.campaign;
        private bool IsSinglePlayer => !session.Online && !session.Hosting;
        // Estado das partes de HarborRun não vinculadas à bancada (Slots e TutorialDaBalsa).
        private bool CampanhaPrincipalPausada => modoLivreEscolhido && !session.Online && suspendedCampaign == null;
        private bool tutorialDaBalsaAtivo;
        private bool FalhaDaCampanhaAtiva => campaignRunner?.Failed==true;
        private bool CanOpenCampaign() => suspendedCampaign==null && campaignRunner?.ReadyForChoice==true &&
            CampanhaAtual.Checkpoint(CampaignProgress,player.transform.position,car!=null,null,car?.Speed??0);
        private readonly List<string> avisos=new();
        private GameObject gameObject => transform.gameObject;
        private bool aplicativoSuspenso, pauseMenu, TransicaoDaSala;
        private string interiorNotice;
        private float interiorNoticeUntil;
        private void ShowWorldNotice(string texto)
        {
            avisos.Add(texto);
            interiorNotice = texto;
            interiorNoticeUntil = Time.unscaledTime + 4.2f;
        }
        private static bool HasSoloPerk(CostaProgression.Perk tipo) => false;
        private static bool AcertouVeiculoDaRetomada(Collider c,CostaVehicle[] lista) => false;
        private void OpenOverlay(FieldOverlay tipo) => overlay=tipo;
        private void CloseOverlay() => overlay=FieldOverlay.None;
        private void ResetRun(bool capturarCursor=true) { car=null; foreach (var v in cars) v?.Reset(); }
        private void MoverFrentePorto(Vector3 p,float rumo) { player.transform.position=p; yaw=rumo; }
        private void RestaurarFrentes(CostaCheckpoint salvo) => campaignRunner.RetomarOperacao(salvo);
        private void EnterVehicle(CostaVehicle v) => car=v;
        private bool BeginSoloBoarding(CostaVehicle v) { car=v; return true; }
        private void SetCursor(bool b) => cursorCapturado=b;
        private void StopPursuit() => pursuit=false;
        private void PositionCamera(bool a,bool b) { }
        private void ApplyWorldHour() { }
        private void ApplyVehiclePresentation() { }
        private void MostrarAberturaDaCosta() { }
        private void ClearFootInput() { }
        private float CameraClearance(Vector3 a,Vector3 b,float distancia,object c,float raio) => distancia;
        private void DrawServiceFrame(string title,int h) { }
        private void EndServiceFrame() { }
        internal static Vector3 PracaDoDesafio => new(12f,0,CostaCity.Districts[0].Center-18f);
        internal static Vector3 PalcoDoDesafio => new(38,0,102);
    }
}

namespace CostaLivre
{
    // Apenas o relógio da porta interessa à simulação. Sem animação no teste.
    internal sealed class CostaVehicleMotion
    {
        internal const float EnterTime=1.10f, ExitTime=.58f;
        internal bool Active => false;
        internal bool Entering => false;
        internal CostaVehicle Vehicle => null;
        internal void Sample(HarborCharacter ator,CostaEffects efeitos,bool exibir=true,float tempoRestante=0) { }
        internal void Begin(CostaVehicle taxi,bool entrar,int lado,Vector3 de,Vector3 ate,Vector3 pos,float yaw,float tempo,int banco) { }
        internal void Clear() { }
    }
}

namespace UnityEngine
{
    public enum PrimitiveType { Cylinder, Cube }
    public static class Random
    {
        static readonly System.Random rng=new(173);
        public static int Range(int de,int ate) => rng.Next(de,ate);
    }
}
