"""Exercita o acompanhamento real da conversa e as mudanças de vida do dono."""
import os
from pathlib import Path
import subprocess
import tempfile

jogo = Path(__file__).resolve().parents[3] / "Assets/HarborPrototype"
cidade = (jogo / "CostaUrbanAudio.cs").read_text(encoding="utf8")
npc = (jogo / "CostaNpcReactions.cs").read_text(encoding="utf8")


def trecho(fonte, de, ate):
    inicio = fonte.index(de)
    return fonte[inicio:fonte.index(ate, inicio)]


with tempfile.TemporaryDirectory(prefix="CostaDonoDaFala-") as temp:
    pasta = Path(temp)
    (pasta / "Voz.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NoWarn>0649;0414</NoWarn></PropertyGroup>
</Project>""", encoding="utf8")
    (pasta / "Prova.cs").write_text("""
using System;
using System.Collections.Generic;
class CostaUrbanAudio
{
    readonly CostaVenueLife venues = new();
    readonly CostaSpatialAudio space = new();
    readonly CostaSpatialAudio.Voice conversa = new();
    readonly Random random = new(11);
    readonly AudioClip[] clips = {null,null,null,null,null,new(),new(),new()};
    readonly Vector3 bairros;
    int lastConversation = -1;
    float conversationAt;
""" + trecho(cidade, "private float falaDaRua", "private Vector3 bairros, alvosDosBairros;") + """
    CostaUrbanAudio(CostaNpcReactions pessoa, bool comercio)
    {
        bairros = new Vector3(0, comercio ? 0f : .60f);
        venues.Dono = pessoa.transform;
    }
    static float Between(float a, float b) => a;
""" + trecho(cidade, "private void AtualizarConversa(", "internal static float CityDensity") + """
    static int Main()
    {
        int falhas = 0;
        foreach (bool comercio in new[] { false, true })
        foreach (string caso in new[] { "estavel", "reciclado", "reiniciado", "morto", "regiao", "dono destruido", "corpo destruido" })
        {
            CostaNpcReactions.Active.Clear();
            var ator = new CostaNpcReactions();
            var som = new CostaUrbanAudio(ator, comercio);
            var voz = som.conversa;
            som.AtualizarConversa(default, true, 0f, 1f, .35f);
            som.AtualizarConversa(default, true, 0f, 1.016f, .35f);
            if (!voz.Playing || voz.Inicio != 1 || voz.Gain <= .004f)
                throw new Exception("bancada não iniciou a voz dentro da janela");
            var transform = ator.transform;
            var jogador = caso == "reciclado" ? new Vector3(120f, 0f) : default;
            float destino = caso == "reciclado" ? 140f : 14f;
            int passos = voz.Moves;
            bool conservar = caso == "estavel";
            switch (caso)
            {
                case "reciclado": ator.Desativar(); ator.ResetState(); ator.Ativar(); break;
                case "reiniciado": ator.ResetState(); break;
                case "morto": ator.Health = 0f; break;
                case "regiao": ator.Desativar(); break;
                case "dono destruido": ator.Destruido = true; break;
                case "corpo destruido": transform.Destruido = true; break;
            }
            if (!ReferenceEquals(transform, ator.transform)) throw new Exception("mudou a referência na troca de dono");
            // A região antiga ficou além de 65 m; a vaga é reaproveitada
            // a 20 m da nova posição, dentro do alcance de audição (22 m).
            transform.position = new(destino, 0f);
            som.AtualizarConversa(jogador, true, 0f, 1.032f, .35f);
            if (voz.Playing != conservar || voz.Moves != passos + (conservar ? 1 : 0) ||
                voz.Inicio != 1 || transform.Buscas > 1 || (conservar && (voz.Point.x != destino || voz.Gain <= 0f)))
            {
                Console.Error.WriteLine($"FALHA {caso}/{(comercio ? "balcão" : "rua")}: antiga continua={voz.Playing}, x={voz.Point.x}");
                falhas++;
            }
            else Console.WriteLine($"OK {caso}/{(comercio ? "balcão" : "rua")}");
            if (conservar)
            {
                float ganho = voz.Gain;
                for (int f = 0; f < 120; f++) som.AtualizarConversa(default, true, 0f, 1.032f + f/60f, .35f);
                if (!voz.Playing || voz.Inicio != 1 || transform.Buscas > 1 || voz.Gain < ganho || voz.Gain > .31f)
                    throw new Exception("a fala legítima reiniciou ou pesquisou componente em todo quadro");
            }
        }
        return falhas;
    }
}
class CostaNpcReactions
{
    public bool Destruido, replica;
    bool dead => Health <= 0f;
    public float Health = 60f;
    public static readonly List<CostaNpcReactions> Active = new();
    public readonly Transform transform;
    public GameObject gameObject => transform.gameObject;
    public CostaNpcReactions() { transform = new(this); Ativar(); }
    public void Ativar() { gameObject.activeInHierarchy = true; Active.Add(this); }
    public void Desativar() { gameObject.activeInHierarchy = false; OnDisable(); }
    void LimparClarao() {}
    void RetirarResposta() {}
""" + trecho(npc, "internal bool Alive =>", "internal bool CanExecute") +
        trecho(npc, "private void OnDisable()", "// Somente personagens em reação") +
        trecho(npc, "public void ResetState(", "float maximum = MaxHealth;") + """
        Health = newHealth ?? 60f;
    }
    public static bool operator ==(CostaNpcReactions a, CostaNpcReactions b) =>
        ReferenceEquals(a,b) || (a is null || a.Destruido) && (b is null || b.Destruido);
    public static bool operator !=(CostaNpcReactions a, CostaNpcReactions b) => !(a == b);
    public override bool Equals(object b) => ReferenceEquals(this,b);
    public override int GetHashCode() => base.GetHashCode();
}
class Transform
{
    public bool Destruido;
    public int Buscas;
    public Vector3 position = new(8, 0);
    public readonly GameObject gameObject = new();
    readonly CostaNpcReactions dono;
    public Transform(CostaNpcReactions npc) => dono = npc;
    public T GetComponent<T>() where T : class { Buscas++; return dono as T; }
    public static bool operator ==(Transform a, Transform b) =>
        ReferenceEquals(a,b) || (a is null || a.Destruido) && (b is null || b.Destruido);
    public static bool operator !=(Transform a, Transform b) => !(a == b);
    public override bool Equals(object b) => ReferenceEquals(this,b);
    public override int GetHashCode() => base.GetHashCode();
}
class GameObject { public bool activeInHierarchy; }
class CostaVenueLife
{
    public Transform Dono;
    public Transform NearestSpeaker(Vector3 ouvinte) => Dono;
}
class AudioClip {}
class CostaSpatialAudio
{
    public class Voice
    {
        public bool Playing;
        public int Inicio, Moves;
        public float Gain;
        public Vector3 Point;
        public void Play(AudioClip clip, Vector3 p, float ganho, float near, float far, int prioridade,
            float tom, bool loop, CostaSpatialAudio a, CostaAudioMix.Canal c)
        {
            if (clip == null || near != 2.3f || far != 22f || prioridade != 147 || loop || c != CostaAudioMix.Canal.Ambiente)
                throw new Exception("curva do diálogo da rua mudou");
            Gain = ganho; Point = p; Playing = true; Inicio++;
        }
        public void Stop() => Playing = false;
        public void Move(Vector3 p, float g, float t) { Point = p; Gain = g; Moves++; }
        public void Update(CostaSpatialAudio a, float blend, float tick) {}
    }
}
static class CostaAudioMix
{
    public enum Canal { Ambiente }
    public static bool TentarConversa(int i, AudioClip clip, float tom) => true;
    public static float GanhoLocalDoAmbiente => 1f;
}
readonly struct Vector3
{
    public readonly float x, y;
    public Vector3(float horizontal, float vertical) => (x,y) = (horizontal,vertical);
    public float sqrMagnitude => x*x+y*y;
    public static Vector3 up => new(0,1);
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y);
    public static Vector3 operator *(Vector3 a, float v) => new(a.x*v,a.y*v);
}
static class Mathf { public static float Lerp(float a, float b, float p) => a+(b-a)*p; }
""", encoding="utf8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release", "--project", str(pasta / "Voz.csproj")], check=True)
