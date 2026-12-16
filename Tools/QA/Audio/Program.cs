using System;
using CostaLivre;
using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;

// Executar as classes do jogo com falhas controladas, sem Player nem saída de som.
int falhas = 0;
foreach (var modo in Enum.GetValues<AudioClip.Falha>())
{
    bool sucesso = modo == AudioClip.Falha.Nenhuma;
    Testar("clique " + modo, () =>
    {
        var menu = new CostaUiClickAudio(new Transform());
        for (int i = 0; i < 20; i++) menu.Play();
        Conferir(AudioSource.Toques == (sucesso ? 3 : 0), "limite do pool ou clique inválido");
        Conferir(AudioClip.Tentativas == 1, "repetiu a síntese a cada clique");
        Time.unscaledTime += 5f;
        AudioClip.Modo = AudioClip.Falha.Nenhuma;
        for (int i = 0; i < 20; i++) menu.Play();
        Conferir(AudioSource.Toques == 3, "não recuperou o pool");
        menu.Release();
        Conferir(AudioClip.Criados == AudioClip.Liberados, "clipe de menu retido");
    });
    Testar("rádio " + modo, () =>
    {
        var central = new CostaAudioDirector();
        Time.unscaledTime = 0f;
        central.Tick(1, FaseProcura.Contato);
        Time.unscaledTime = .9f;
        central.Tick(1, FaseProcura.Contato);
        Conferir(AudioClip.Tentativas == 0, "aviso adiantado");
        Time.unscaledTime = 1f;
        for (int i = 0; i < 60; i++) central.Tick(1, FaseProcura.Contato);
        Conferir(AudioSource.Toques == (sucesso ? 1 : 0), "aviso inválido");
        Conferir(AudioClip.Tentativas == 1 && AudioClip.Liberados == (sucesso ? 0 : AudioClip.Criados), "tentativas ou vazamento");
        AudioClip.Modo = AudioClip.Falha.Nenhuma;
        Time.unscaledTime = 14f;
        central.Tick(1, FaseProcura.Contato);
        Conferir(AudioClip.Tentativas == (sucesso ? 1 : 2) && AudioSource.Toques == (sucesso ? 2 : 1), "reuso ou recuperação");
    });
    Testar("clique gravado " + modo, () =>
    {
        Resources.Clipe = new AudioClip();
        var menu = new CostaUiClickAudio(new Transform());
        menu.Play();
        menu.Release();
        Conferir(AudioSource.Toques == 1 && AudioClip.Tentativas == 0 && AudioClip.Liberados == 0, "alterou o recurso importado");
    });

    Testar("preparação de passos " + modo, () =>
    {
        Resources.Clipe = new AudioClip();
        var banco = new CostaFootstepBank();
        for (int p = 0; p < CostaFootstepBank.Floors; p++) banco.Warm(p);
        int anterior = -1;
        for (int i = 0; i < 120; i++)
        {
            Conferir((banco.Pick(Piso.Metal, ref anterior) != null) == sucesso, "PCM inválido no banco");
            Conferir(banco.Pick(Piso.Water, ref anterior) == Resources.Clipe, "perdeu áudio de outro piso");
        }
        Conferir(AudioClip.Tentativas == 20, "repetiu a síntese durante a falha");
        Time.unscaledTime = 5f;
        AudioClip.Modo = AudioClip.Falha.Nenhuma;
        banco.Warm((int)Piso.Metal);
        Conferir(AudioClip.Tentativas == (sucesso ? 20 : 24), "recarregou clipes válidos ou ignorou os que faltavam");
        for (int i = 0; i < 120; i++)
        {
            int ultimo = anterior;
            Conferir(banco.Pick(Piso.Metal, ref anterior) != null && ultimo != anterior, "repetição ou silêncio após recuperação");
        }
        banco.Release();
        Conferir(AudioClip.Criados == AudioClip.Liberados, "posse ou descarte incorreto dos passos");
    });
    Testar("uma variante indisponível " + modo, () =>
    {
        AudioClip.FalharEm = 2;
        var banco = new CostaFootstepBank();
        banco.Warm((int)Piso.Grass);
        int anterior = -1;
        for (int i = 0; i < 120; i++)
        {
            int ultimo = anterior;
            Conferir(banco.Pick(Piso.Grass, ref anterior) != null && anterior != ultimo &&
                (sucesso || anterior != 1), "variante inválida ou repetição em vez de alternativa pronta");
        }
        Conferir(AudioClip.Tentativas == 4, "nova síntese indevida em falha parcial");
        banco.Release();
        Conferir(AudioClip.Criados == AudioClip.Liberados, "descarte incorreto na falha parcial");
    });

    Testar("apenas uma opção pronta " + modo, () =>
    {
        AudioClip.FalharEm = 2;
        var banco = new CostaFootstepBank();
        banco.Warm((int)Piso.Asphalt);
        int anterior = 0; // Só há duas opções: força o sorteio da segunda.
        Conferir(banco.Pick(Piso.Asphalt, ref anterior) != null && anterior == (sucesso ? 1 : 0), "não usou a única opção pronta");
        Time.unscaledTime = 5f;
        Conferir(banco.Pick(Piso.Asphalt, ref anterior) != null && anterior == (sucesso ? 0 : 1), "não recuperou a variante");
        banco.Release();
        Conferir(AudioClip.Criados == AudioClip.Liberados, "descarte duplicado da única opção");
    });

    void Testar(string nome, Action caso)
    {
        AudioClip.Modo = modo;
        AudioClip.FalharEm = 0;
        Time.unscaledTime = 0f;
        Resources.Clipe = null;
        AudioSource.Toques = AudioClip.Tentativas = AudioClip.Criados = AudioClip.Liberados = 0;
        try { caso(); Console.WriteLine("OK " + nome); }
        catch (Exception e) { Console.Error.WriteLine($"FALHOU {nome}: {e.GetType().Name}: {e.Message}"); falhas++; }
    }
}
return falhas == 0 ? 0 : 1;

static void Conferir(bool ok, string contexto)
{
    if (!ok) throw new InvalidOperationException(contexto);
}
