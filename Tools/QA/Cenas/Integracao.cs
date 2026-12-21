// O projeto .NET inclui o adaptador de produção HarborRunCenas.cs. Apenas a
// superfície da Unity, o mundo físico e as telas são substituídos nesta bancada.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    internal sealed class AsyncOperation { internal bool isDone; internal float progress; }
    internal static class Time { internal static double realtimeSinceStartupAsDouble; }
    internal class UnityException : Exception { }
    internal static class Application
    {
        internal static bool CanStreamedLevelBeLoaded(int indice) => indice == 7;
    }
    internal static class Debug
    {
        internal static int falhas;
        internal static void LogException(Exception e) { if (e != null) falhas++; }
        internal static void Log(string _) { }
    }
}

namespace UnityEngine.SceneManagement
{
    internal enum LoadSceneMode { Single }
    internal sealed class Scene
    {
        internal bool IsValid() => true;
        internal bool isLoaded = true;
        internal int buildIndex = 7;
    }
    internal static class SceneManager
    {
        internal static int chamadas;
        internal static AsyncOperation LoadSceneAsync(int indice, LoadSceneMode modo)
        {
            chamadas++;
            if (indice != 7 || modo != LoadSceneMode.Single) throw new Exception("Cena inesperada");
            if (chamadas == 1) throw new ArgumentException();
            return chamadas == 2 ? null : new AsyncOperation();
        }
    }
}

namespace CostaLivre
{
    internal static class CostaText { internal static string L(string en, string pt) => pt; }
    internal static class CostaUi { internal static void DrawPointer() { } }
    internal static class CostaTvSettings { internal static bool ReduzirClaroes => false; }
    internal static class HarborGraphics { internal static bool PerfilLeveDoLauncher => true; }
    internal sealed class CostaSlots
    {
        internal static int Atual => 0;
        internal static CostaSlots Continuacao(object conta) => new();
        internal object Ponto => null;
    }
    internal sealed class HarborLoadingScreen
    {
        internal string aviso;
        internal bool falha;
        internal HarborLoadingScreen(bool comArte = true) { }
        internal void Begin(int slot = -1, object ponto = null) { }
        internal void Release() { }
        internal void Draw(string fase, bool erro, Action retry, float progresso, bool leve, string mensagem)
        {
            falha = erro;
            aviso = mensagem;
        }
    }

    public sealed partial class HarborRun
    {
        private sealed class Ambiente
        {
            internal readonly AsyncOperation textura = new();
            internal bool ReduzirMovimento => true;
            internal object Account => null;
            internal Scene scene = new();
            internal void ResetInput() { }
            internal IEnumerator<object> PreloadWorldTextures() { yield return textura; }
        }

        private readonly Ambiente gameObject = new(), harbor = new(), jobs = new(), menu = new(), touch = new();
        private bool PodeVerPreviaDeCarregamento => true;
        private int menus, montagens;
        private bool falhar;
        private bool XboxDevMode;
        private void SetCursor(bool valor) { }
        private void ShowMenu() => menus++;
        private IEnumerable<float> BuildWorld()
        {
            montagens++;
            if (falhar) throw new InvalidOperationException("Mundo inválido");
            yield return 1f;
        }

        internal static void TestarAdaptador(Action<bool, string> exigir)
        {
            var jogo = new HarborRun();
            int entradas = 0;
            jogo.WithWorld(null);
            exigir(!jogo.DesenharTransicaoDaCena() && !jogo.AvancarCidade(), "Pré-carga sem bloquear menu");
            jogo.WithWorld(() => entradas++);
            jogo.WithWorld(() => entradas += 10);
            exigir(jogo.DesenharTransicaoDaCena() && jogo.blockingWorldLoad, "Tela durante transição");
            for (int i = 0; i < 12; i++)
                exigir(!jogo.AvancarCidade() && jogo.montagens == 0, "Não acessar texturas ainda em carga");
            jogo.harbor.textura.isDone = true;
            exigir(!jogo.AvancarCidade() && jogo.montagens == 1, "Uma montagem");
            exigir(jogo.AvancarCidade() && jogo.worldReady && jogo.menus == 1 &&
                entradas == 1 && !jogo.DesenharTransicaoDaCena(), "Entrada única depois do menu");
            jogo.WithWorld(() => entradas++);
            exigir(entradas == 2 && jogo.montagens == 1, "Nova ação no mundo pronto");

            var preso = new HarborRun { XboxDevMode = true };
            preso.WithWorld(() => throw new Exception("Não pode entrar em mapa incompleto"));
            Time.realtimeSinceStartupAsDouble = 1d;
            preso.AvancarCidade();
            exigir(!preso.AvancarCidade() && !preso.worldLoadFailed, "Xbox aguarda textura assíncrona");
            preso.harbor.textura.progress = .3f;
            Time.realtimeSinceStartupAsDouble = 40d;
            exigir(!preso.AvancarCidade(), "Avanço da textura estende o prazo");
            Time.realtimeSinceStartupAsDouble = 85.25d;
            exigir(preso.AvancarCidade() && preso.worldLoadFailed && preso.montagens == 0 &&
                preso.avisoDaRecarga.StartsWith("A leitura"), "Xbox oferece recarga quando a leitura trava");
            Debug.falhas = 0;
            Time.realtimeSinceStartupAsDouble = 0d;

            var interrompido = new HarborRun { falhar = true };
            interrompido.WithWorld(null);
            interrompido.AvancarCidade();
            interrompido.harbor.textura.isDone = true;
            exigir(interrompido.AvancarCidade() && interrompido.worldLoadFailed &&
                interrompido.DesenharTransicaoDaCena() && interrompido.loadingScreen.falha,
                "Falha de pré-carga permite voltar");
            interrompido.gameObject.scene.buildIndex = -1;
            interrompido.ReloadScene();
            exigir(interrompido.DesenharTransicaoDaCena() && interrompido.loadingScreen.aviso != null &&
                SceneManager.chamadas == 0, "Cena inválida não chama motor e informa falha");
            interrompido.gameObject.scene.buildIndex = 7;
            interrompido.ReloadScene();
            interrompido.ReloadScene();
            exigir(!interrompido.trocandoSlot && Debug.falhas == 2 && interrompido.worldLoadFailed,
                "Exceção e operação nula permitem tentar novamente");
            interrompido.ReloadScene();
            interrompido.ReloadScene();
            exigir(interrompido.DesenharTransicaoDaCena() && !interrompido.loadingScreen.falha &&
                interrompido.loadingScreen.aviso == null && SceneManager.chamadas == 3,
                "Recarga única e tela de retorno sem erro antigo");
        }
    }
}
