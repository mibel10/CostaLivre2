"""Execute: python3 Tools/HudSmokeTests/validar_ptt.py (Python 3, SDK .NET 8).

Compila trechos reais de entrada, PTT, perda de canal e mute com relógio, botões,
ciclo do menu e serviço de voz locais. Não carrega a Unity, microfone nem rede.
Defina DOTNET para usar um executável fora do PATH. As âncoras são intencionais:
ao mover os métodos, revise também a superfície coberta por esta verificação.
"""
from pathlib import Path
import json
import os
import shutil
import subprocess
import tempfile


raiz = Path(__file__).resolve().parents[2]
p = raiz / "Assets/HarborPrototype"
temporario = tempfile.TemporaryDirectory(prefix="costa-ptt-")
q = Path(temporario.name)
shutil.copyfile(p / "CostaControlesHud.cs", q / "CostaControlesHud.cs")
h=(p/'HarborRun.cs').read_text(encoding="utf-8")
v=(p/'CostaVivoxVoice.cs').read_text(encoding="utf-8")
ch=(p/'HarborRunChat.cs').read_text(encoding="utf-8")
def between(s,a,b):
 pos=s.index(a); return s[pos:s.index(b,pos)]
def check(ok,name):
 if not ok: raise RuntimeError(name)
 print('OK',name)
mapa = raiz / "Assets/InputSystem_Actions.inputactions"
actions = json.loads(mapa.read_bytes() if mapa.is_file() else subprocess.check_output(
    ["git", "-C", str(raiz), "show", "HEAD:Assets/InputSystem_Actions.inputactions"]))
player=next(m for m in actions['maps'] if m['name']=='Player')
check(any(b['action']=='Sprint' and b['path']=='<Gamepad>/leftStickPress' for b in player['bindings']),'Sprint on LS')
check('pushToTalkKey = AddButton(map, "Push to talk", "<Keyboard>/b");' in h and 'bindings.Add(pushToTalkKey, "PushToTalk"' in h,'PTT stays rebindable on keyboard/mouse')
check('openMenu = AddButton(map, "Open menu", "<Keyboard>/escape", "<Gamepad>/select");' in h,'pause on View, not Menu')
check('restart = AddButton(map, "Restart run", "<Keyboard>/f5", "<Gamepad>/start");' in h,'Start confirms menu/resets solo')
check('path != "<Gamepad>/start"' in (p/'CostaPadBindings.cs').read_text(encoding="utf-8") and 'button == pad.startButton' in (p/'CostaPadBindings.cs').read_text(encoding="utf-8"),'Start reserved in gamepad rebindings')
for fn in ['OnApplicationPause(bool paused)','OnApplicationFocus(bool focused)','OnDisable()','OpenOverlay(FieldOverlay screen)','ShowMenu(bool pause = false)','HandleHudDeviceChange(InputDevice device, InputDeviceChange change)']:
 check('InterromperPtt();' in h[h.index('private void '+fn):][:355],fn+' immediate privacy')
q.joinpath('ptt.csproj').write_text("""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings><NoWarn>0649;0414</NoWarn></PropertyGroup></Project>""", encoding="utf-8")
q.joinpath('Program.cs').write_text('''using CostaLivre;
class Device { public int deviceId=1; }
class Keyboard : Device { public static Keyboard current; public Button enterKey=new(); }
class Mouse : Device {}
class Pad : Device { public Button startButton=new(); }
class Button {
    public bool isPressed,wasPressedThisFrame;
    public bool IsPressed()=>isPressed;
    public bool WasPressedThisFrame()=>wasPressedThisFrame;
    public Device device; public Button activeControl=>this;
    public void Read(bool pressed){wasPressedThisFrame=pressed&&!isPressed;isPressed=pressed;}
}
class Touch {
    public Button press=new(); public Value touchId=new(){v=3},position=new(),startPosition=new();
}
class Value {public int v=1; public int ReadValue()=>v;}
struct Rect {public bool Contains(int x)=>x==1;}
class Touchscreen {public static Touchscreen current=new();public bool added=true, enabled=true;public Touch[] touches={new()};}
class CostaTouch {public static bool Available=true; public bool occupied; public bool DedoOcupado(int id)=>occupied;}
class CostaUi {public static Pad MenuPad=new(); public static bool ConfirmacaoDeTeclado;}
class Application {public static bool isFocused=true, isMobilePlatform;}
class Time {public static double unscaledTimeAsDouble; public static int frameCount; public static float timeScale=1;}
class PlayerPrefs {public static void SetInt(string s,int i){} public static void Save(){}}
class Debug {public static void LogWarning(string s){}}
class VivoxService {
 public static VivoxService Instance=new();
 public bool muted=true, failNextMute; public int calls;
 public void MuteInputDevice(){if(failNextMute){failNextMute=false;throw new Exception("mute");}muted=true;calls++;}
 public void UnmuteInputDevice(){muted=false;calls++;}
 public void MuteOutputDevice(){} public void UnmuteOutputDevice(){}
}
class Voice {
    public bool IsInChannel=true,Available=true;
    public int consultasAtivas;
    bool ativo=true;
    public bool isActiveAndEnabled { get { consultasAtivas++; return ativo; } }
    public void Disable(){ativo=false;OnDisable();}
    public void Enable(){ativo=true;}
    bool destroyed,inputMuted,outputMuted,pushToTalk=true,pttHeld;
    bool? appliedInputMuted=true,appliedOutputMuted=false;
    public void Channel(bool status){IsInChannel=status;ApplyMuteState();}
''' +between(v,'        private const string PttPrefKey','        private readonly Dictionary')+between(v,'        internal bool InputMuted','        internal bool ProximityMode')+between(v,'        internal void SetPushToTalk(bool enabled)','        private void ScheduleRetry')+'''
}
class Data {
    public bool Ativo,Active,BlocksGameplay,BlocksWorld,Online=true,DeployPage=true;
    public void ShowJobs(){} public void ShowDeploy(){} public void Begin(string name,float a,float b){}
}
class Program {
    Voice vivoxVoice=new();
    bool worldReady=true,TransicaoDaSala,aplicativoSuspenso,pausedForFocus,inMenu,chatOpen,ControlesInterrompidos,
        blockingWorldLoad,worldLoadFailed,trocandoSlot,photoActive,FalhaDaCampanhaAtiva,EmCenaDoCais,harborJob;
    enum FieldOverlay{None,Map} enum TouchControl{Menu,Retry}
    FieldOverlay overlay;
    Data session=new(), deathScreen=new(),cinematics=new(),desafioDeRitmo=new(), minigames=new(), menu=new(),transitions=new();
    CostaTouch touch=new();
    Button restart=CostaUi.MenuPad.startButton,openMenu=new(),jobsBoard=new(),pushToTalkKey=new(){device=new Keyboard()};
    int resets;
    bool Pressed(Button b,TouchControl c)=>b.WasPressedThisFrame();
    bool RestaurarUltimoFrete()=>false; bool RestoreCheckpoint()=>false;
    bool replayAtivo;
    bool ReiniciarReplayEmCurso()=>replayAtivo;
    void ResetRun()=>resets++;
    string L(string a,string b)=>a;
    void ShowMenu(bool pause) {InterromperPtt(); inMenu=true;}
    void TestInput(){
      if(inMenu){
        '''+between(h,'if (!CostaUi.ConfirmacaoDeTeclado && menu.DeployPage','\n                {')+'''
            inMenu=false;
        return;
      }
''' + between(h,'            if (Pressed(openMenu, TouchControl.Menu) || (!session.Online && jobsBoard.WasPressedThisFrame()))','            if (state == RunState.Delivered || state == RunState.Caught)')+'''
    }
''' + ch[ch.index('        private CostaControlesHud.GestoPtt '):ch.rindex('\n    }')]+'''
    void Frame(double t, bool start=false,bool view=false,bool b=false,bool dedo=false,bool visivel=true){
        Time.frameCount++;Time.unscaledTimeAsDouble=t;
        restart.Read(start);openMenu.Read(view);pushToTalkKey.Read(b);
        Touchscreen.current.touches[0].press.Read(dedo);
        if(visivel) quadroDoBotaoPtt=Time.frameCount-1;
        TestInput(); AtualizarPtt();
    }
    int n;
    void Verify(string scenario,bool hot,bool menuShown=false,int solo=0){
        n++;
        if(inMenu!=menuShown||VivoxService.Instance.muted==hot||vivoxVoice.IsTransmitting!=hot||resets!=solo)
            throw new Exception(scenario+" output: menu="+inMenu+" muted="+VivoxService.Instance.muted+" resets="+resets);
    }
    void Run(){
        Frame(0);Frame(.05,true); Frame(.65,true);Verify("pad disabled by default",false);
        Frame(.7);vivoxVoice.AlternarPttNoControle();Frame(.8);
        Frame(1,true);Frame(1.15);Verify("short Start",false);
        Frame(2,true);Frame(2.349,true);Verify("still closed before .35",false);
        Frame(2.35,true);Verify("open at .35",true);
        Frame(2.51);Verify("release",false);
        Frame(3,view:true); Verify("View online opens pause",false,true);
        Frame(3.2,view:true); Verify("holding View in pause",false,true);
        Frame(4);Frame(4.2,true);Frame(5,true);Verify("Start resumes but never talks",false);
        Frame(5.1);Frame(6,true);Frame(6.5,true);Verify("fresh hold",true);
        Frame(7,true,true);Verify("pause during PTT",false,true);
        Frame(7.1); Frame(7.2,true); Frame(7.5);
        Frame(8,b:true);Verify("keyboard",true);
        Application.isFocused=false;Frame(8.1,b:true);Verify("focus lost",false);
        Application.isFocused=true;Frame(8.3,b:true);Frame(9,b:true);Verify("focus returns still held",false);
        Frame(9.2);pushToTalkKey.device=new Mouse();Frame(9.3,b:true);Verify("custom mouse binding",true);
        aplicativoSuspenso=true;Frame(9.4,b:true);Verify("background",false);
        aplicativoSuspenso=false; Frame(9.5); Frame(10,dedo:true);Verify("touch begins",true);
        chatOpen=true;Frame(10.1,dedo:true);Verify("chat interrupts touch",false);chatOpen=false;
        Frame(10.2,dedo:true);Frame(10.3,dedo:true);Verify("touch remains blocked",false);
        Frame(10.4);Frame(10.5,dedo:true);Verify("new touch",true);
        Frame(10.6,dedo:true,visivel:false);Verify("button hidden",false);
        Frame(10.7,dedo:true);Verify("button redisplayed",false);
        Frame(10.8);touch.occupied=true;Frame(10.9,dedo:true);Verify("joystick owns finger",false);touch.occupied=false;
        Frame(11);var finger=Touchscreen.current.touches[0];finger.startPosition.v=0;
        Frame(11.1,dedo:true);Verify("drag into button",false);finger.startPosition.v=1;
        Frame(11.3);Frame(11.4,dedo:true);finger.position.v=0; Frame(11.7,dedo:true);Verify("drag away",false);finger.position.v=1;
        Frame(11.9,dedo:true);Verify("same finger returning",false);
        Frame(12); Frame(12.1,true);Frame(12.7,true);Verify("voice before reconnect",true);
        vivoxVoice.Channel(false);vivoxVoice.Channel(true);Frame(12.71,true);Frame(13.2,true);Verify("fresh channel",false);
        Frame(13.3);Frame(13.4,b:true);Verify("mic before mute",true);
        vivoxVoice.ToggleMicMute();Frame(13.5,b:true);Verify("mic toggle",false);
        vivoxVoice.ToggleMicMute();Frame(13.6,b:true);Frame(13.7,b:true);Verify("unmute held",false);
        Frame(13.8);Frame(13.9,b:true);Verify("fresh mic",true);
        vivoxVoice.Disable();Verify("voice disabled immediately",false);
        vivoxVoice.Enable();
        Frame(13.91,b:true);Frame(13.92,b:true);Verify("reenable in same frame never recaptures held press",false);
        Frame(13.93);Frame(13.94,b:true);Verify("new press after reenable",true);
        InterromperPtt();Verify("disable immediate",false);
        Frame(14);vivoxVoice.SetPushToTalk(false);Frame(14.1,view:true);Verify("open mic unchanged",true,true);
        vivoxVoice.Disable();vivoxVoice.Enable();Verify("open mic unchanged by PTT disable",true,true);
        vivoxVoice.SetPushToTalk(true);Frame(14.3,true);Frame(14.5);Verify("restore PTT",false);
        Frame(14.6,true,view:true); Verify("View e Start simultâneos",false,true);
        Frame(14.7); Frame(14.8,true); Frame(14.9); Verify("retorno sem captura",false);
        session.Online=false;Frame(15,true);Frame(16,true);Verify("solo Start restart once",false,false,1);
        Frame(16.1);Frame(17,view:true);Verify("solo View pauses",false,true,1);
        Frame(17.1);Frame(17.2,true);Frame(17.3);session.Online=true;Frame(17.4);Frame(17.5,true);
        int iniciais=VivoxService.Instance.calls;
        for(int i=0;i<1500;i++) Frame(18+i*.01,true);
        Verify("segurar não alterna transmissão",true,false,1);
        if(VivoxService.Instance.calls!=iniciais+1) throw new Exception("called SDK per frame");
        overlay=FieldOverlay.Map;Frame(34,true);Verify("mapa interrompe",false,false,1);
        overlay=FieldOverlay.None;Frame(34.1,true);Frame(35,true);Verify("segurar ao sair do mapa",false,false,1);
        Frame(36);Frame(36.1,b:true);deathScreen.BlocksGameplay=true;Frame(36.2,b:true);
        Verify("tela de falha",false,false,1);deathScreen.BlocksGameplay=false;
        Frame(37);Frame(37.2,b:true);session.Online=false;Frame(37.3,b:true);
        Verify("offline interrompe",false,false,1);
        Frame(38);replayAtivo=true;Frame(38.3,true);Frame(38.8,true);
        Verify("Start em replay solo não reinicia a partida nem fala",false,false,1);
        // Ler o mesmo estado não precisa atravessar a API da Unity de novo.
        foreach (bool pressionado in new[]{true,false}) {
            vivoxVoice.SetPushToTalkHeld(pressionado);
            int leituras=vivoxVoice.consultasAtivas;
            for (int i=0;i<1500;i++) vivoxVoice.SetPushToTalkHeld(pressionado);
            if(vivoxVoice.consultasAtivas!=leituras) throw new Exception("isActiveAndEnabled em PTT estável");
            Verify("estado estável",pressionado,false,1);
        }
        vivoxVoice.SetPushToTalkHeld(true);
        VivoxService.Instance.failNextMute=true;
        vivoxVoice.SetPushToTalkHeld(false);
        if(VivoxService.Instance.muted) throw new Exception("falha de mute não simulada");
        vivoxVoice.SetPushToTalkHeld(false);
        Verify("mute repetido após falha",false,false,1);
        Console.WriteLine($"{n} cenários PTT de ramos reais com Input, tempo e serviço Vivox de teste; {VivoxService.Instance.calls} atualizações simuladas do microfone.");
    }
    public static void Main()=>new Program().Run();
}
''', encoding="utf-8")
try:
    subprocess.run([
        os.environ.get("DOTNET", "dotnet"), "run", "-p:NuGetAudit=false", "--configuration", "Release",
        "--disable-build-servers", "--project", str(q / "ptt.csproj")
    ], check=True, env={**os.environ, "DOTNET_CLI_TELEMETRY_OPTOUT":"1"})
finally:
    temporario.cleanup()
