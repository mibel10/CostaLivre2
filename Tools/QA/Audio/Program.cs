using System;
using CostaLivre;
using UnityEngine;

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

    void Testar(string nome, Action caso)
    {
        AudioClip.Modo = modo;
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
