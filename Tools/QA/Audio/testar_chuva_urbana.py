"""Exercita a síntese e o filtro reais da chuva; mixer nativo substituído por contadores."""
from pathlib import Path

from testar_voz_espacial import executar

jogo = Path(__file__).resolve().parents[3] / "Assets/HarborPrototype"
cidade = (jogo / "CostaUrbanAudio.cs").read_text(encoding="utf8")
sintese = (jogo / "CostaSinteseChuva.cs").read_text(encoding="utf8")
mistura = cidade[cidade.index("private static void MixBed("):cidade.index("internal void Silenciar(bool imediato")]
chuva = cidade[cidade.index("private void AtualizarChuva("):cidade.index("private float Between(")]

if __name__ == "__main__":
    executar("using CostaLivre;\n" + sintese + """
class CostaUrbanAudio
{
    readonly AudioSource chuvaNaRua = new();
    readonly Filtro filtroDaChuva = new();
    readonly Sala space = new();
""" + mistura + chuva + """
    static void Main()
    {
        var jogo = new CostaUrbanAudio();
        var s = jogo.chuvaNaRua;
        var f = jogo.filtroDaChuva;
        void Quadro(float intensidade, float abrigo = 0, bool cabine = false, float blend = .15f)
            => jogo.AtualizarChuva(intensidade, abrigo, cabine, 1f, blend);
        for (int i=0; i<60; ++i) Quadro(0f);
        if (s.Leituras != 60 || AudioClip.Tentativas != 0) throw new Exception("ociosidade");
        Quadro(1f); // falha de criação
        Time.unscaledTime = 4.99f;
        Quadro(1f);
        if (AudioClip.Tentativas != 1) throw new Exception("repetição antecipada");
        Time.unscaledTime = 5f;
        Quadro(1f); // falha de gravação
        Time.unscaledTime = 9.99f;
        Quadro(1f);
        if (AudioClip.Tentativas != 2 || Object.Liberados != 1) throw new Exception("recuperação");
        Time.unscaledTime = 10f;
        for (int i=0; i<12; ++i) Quadro(1f);
        if (s.Atual != null || s.isPlaying) throw new Exception("clipe parcial");
        Quadro(.02f);
        if (s.Atual != null || s.isPlaying) throw new Exception("chuvisco não pode disparar o loop");
        Quadro(1f);
        if (s.Inicios != 1 || s.Atual?.Blocos != 13 || !f.Ativo || f.Corte != 15200f)
            throw new Exception("ataque da chuva");
        s.Leituras = f.Leituras = f.Escritas = 0;
        for (int i=0; i<1200; ++i) Quadro(1f);
        if (s.Leituras != 1200 || f.Leituras != 1200 || f.Escritas != 0 || s.Inicios != 1)
            throw new Exception("trabalho redundante em estado estável");
        Quadro(1f, 1f, true, 1f);
        if (f.Corte != 1250f) throw new Exception("cabine");
        f.Corte = MathF.BitIncrement(1250f);
        Quadro(1f, 1f, true, 1f);
        if (f.Corte != 1250f) throw new Exception("mudança de 1 ULP perdida");
        Quadro(0f, blend:1f);
        Quadro(0f, blend:1f);
        if (s.isPlaying || f.Ativo) throw new Exception("chuva residual");
        s.Atual = null;
        for (int i=0; i<13; ++i) Quadro(1f);
        if (s.Inicios != 2 || AudioClip.Tentativas != 4) throw new Exception("não recarregou o clipe perdido");
        Console.WriteLine("Chuva: 2 falhas, 2 sínteses completas, cabine, 1200 passos estáveis e retomada.");
    }
}
static class Time { public static float unscaledTime; }
class Sala { public float Enclosure => 0f; }
enum AudioDataLoadState { Loaded }
class AudioClip
{
    public static int Tentativas;
    public int Blocos;
    public AudioDataLoadState loadState => AudioDataLoadState.Loaded;
    public static AudioClip Create(string nome, int tamanho, int canais, int hz, bool fluxo)
        => ++Tentativas == 1 ? null : new();
    public bool SetData(float[] bloco, int destino) => Tentativas != 2 && bloco != null && ++Blocos <= 13;
}
static class Object { public static int Liberados; public static void Destroy(AudioClip c) => Liberados++; }
class AudioSource
{
    public AudioClip Atual;
    public int Leituras, Inicios;
    public float volume;
    public bool isPlaying;
    public AudioClip clip { get { Leituras++; return Atual; } set => Atual = value; }
    public void Play() { isPlaying = true; Inicios++; }
    public void Stop() => isPlaying = false;
}
class Filtro
{
    public int Leituras, Escritas;
    public float Corte;
    public bool Ativo;
    public float cutoffFrequency { get => Corte; set { Escritas++; Corte = value; } }
    public bool enabled { get { Leituras++; return Ativo; } set => Ativo = value; }
}
static class Mathf
{
    public static float Abs(float x) => MathF.Abs(x);
    public static float Clamp01(float x) => Math.Clamp(x,0f,1f);
    public static float Lerp(float a,float b,float t) => a + (b-a)*Clamp01(t);
}
""")
