using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaBanda
    {
        internal enum Fase { Livre, Inscricao, Tocando, Resultado }
        internal const int Instrumentos = 3, Batidas = 24;
        internal const float Intervalo = .68f;
        internal static readonly Vector3[] Locais = { CostaSede.Clube, new(19, 0, 51), new(38, 0, 102) };
        private static readonly int[] Melodia = { 0, 1, 2, 1, 0, 2, 1, 2 };

        [Serializable]
        internal sealed class Vista
        {
            public int id, local, lider, notasCertas;
            public Fase fase;
            public float tempo;
            public int[] musicos, pontos, sequencias, notas, batidas;
        }

        private readonly int[] musicos = new int[Instrumentos], pontos = new int[Instrumentos],
            sequencias = new int[Instrumentos], notas = new int[Instrumentos], batidas = { -1, -1, -1 };
        private float inicio, ate;
        private int lider, local, id;
        private Fase fase;
        internal uint RevisaoDaVista { get; private set; }
        internal int LocalAtivo => fase == Fase.Livre ? -1 : local;
        internal bool EnsaioPublicoSolo { get; private set; }
        internal void CancelarEnsaioPublico() { if (EnsaioPublicoSolo) Limpar(); }

        internal static string Instrumento(int i) => i switch
        {
            0 => L("Percussion", "Percussão"), 1 => L("Bass", "Baixo"), _ => L("Keys", "Teclas")
        };

        internal static string Local(int i) => i switch
        {
            1 => L("Waterfront square", "Praça da Orla"),
            2 => L("Lookout stage", "Palco do Mirante"),
            _ => L("Club rehearsal", "Ensaio na sede")
        };

        internal static int Perto(Vector3 jogador)
        {
            for (int i = 0; i < Locais.Length; i++)
                if (CostaSede.Perto(jogador, Locais[i]))
                    return i;
            return -1;
        }

        internal static int NotaDaBatida(int instrumento, int batida) => (Melodia[batida % Melodia.Length] + instrumento) % 3;

        internal bool Inscrever(int jogador, int onde, int instrumento, float agora)
        {
            if (jogador <= 0 || onde is < 0 or >= 3 || instrumento is < 0 or >= Instrumentos ||
                (fase != Fase.Livre && (fase != Fase.Inscricao || onde != local || agora >= ate)) ||
                (musicos[instrumento] != 0 && musicos[instrumento] != jogador))
                return false;
            if (fase == Fase.Livre)
            {
                id++;
                local = onde;
                lider = jogador;
                fase = Fase.Inscricao;
                ate = agora + 40f;
            }
            int anterior = Array.IndexOf(musicos, jogador);
            if (anterior >= 0)
                musicos[anterior] = 0;
            musicos[instrumento] = jogador;
            RevisaoDaVista++;
            return true;
        }

        internal bool Iniciar(int jogador, int sessao, float agora, bool permitirEnsaioPublico = false)
        {
            if (fase != Fase.Inscricao || sessao != id || lider != jogador || !float.IsFinite(agora) || agora >= ate)
                return false;
            int presentes = 0;
            foreach (int musico in musicos) if (musico > 0) presentes++;
            bool solo = local != 0 && permitirEnsaioPublico && presentes == 1;
            if (local != 0 && presentes < 2 && !solo) return false;
            EnsaioPublicoSolo = solo;
            inicio = agora + 3f;
            ate = inicio + Batidas * Intervalo;
            fase = Fase.Tocando;
            RevisaoDaVista++;
            return true;
        }

        internal bool Tocar(int jogador, int sessao, int nota, float agora)
        {
            int instrumento = Array.IndexOf(musicos, jogador);
            if (jogador <= 0 || fase != Fase.Tocando || instrumento < 0 || sessao != id || nota is < 0 or > 2 ||
                agora < inicio - .28f || agora >= ate)
                return false;
            float relogio = agora - inicio;
            int batida = Mathf.RoundToInt(relogio / Intervalo);
            if (batida is < 0 or >= Batidas || batida <= batidas[instrumento] ||
                Mathf.Abs(relogio - batida * Intervalo) > .28f)
                return false;
            batidas[instrumento] = batida;
            notas[instrumento] = nota;
            sequencias[instrumento]++;
            if (nota == NotaDaBatida(instrumento, batida))
                pontos[instrumento]++;
            RevisaoDaVista++;
            return true;
        }

        internal void Sair(int jogador)
        {
            int indice = Array.IndexOf(musicos, jogador);
            if (jogador <= 0 || indice < 0)
                return;
            musicos[indice] = 0;
            if (jogador == lider)
                lider = Array.Find(musicos, id => id > 0);
            if (lider == 0 && fase != Fase.Resultado)
                Limpar();
            else
                RevisaoDaVista++;
        }

        internal bool Atualizar(float agora)
        {
            if (fase == Fase.Livre || agora < ate)
                return false;
            if (fase == Fase.Tocando)
            {
                fase = Fase.Resultado;
                ate = agora + 15f;
                RevisaoDaVista++;
                return !EnsaioPublicoSolo && local != 0 && pontos[0] + pontos[1] + pontos[2] > 0;
            }
            Limpar();
            return false;
        }

        private void Limpar()
        {
            fase = Fase.Livre;
            EnsaioPublicoSolo = false;
            lider = 0;
            Array.Clear(musicos, 0, Instrumentos);
            Array.Clear(pontos, 0, Instrumentos);
            Array.Clear(sequencias, 0, Instrumentos);
            Array.Clear(notas, 0, Instrumentos);
            Array.Fill(batidas, -1);
            RevisaoDaVista++;
        }

        internal Vista Para(float agora) => fase == Fase.Livre ? null : new Vista
        {
            id = id, local = local, lider = lider, fase = fase,
            tempo = fase == Fase.Tocando ? agora - inicio : Mathf.Max(0, ate - agora),
            musicos = musicos, pontos = pontos, sequencias = sequencias, notas = notas, batidas = batidas,
            notasCertas = pontos[0] + pontos[1] + pontos[2]
        };

        internal static bool Valida(Vista vista) => vista != null && vista.id > 0 && vista.local is >= 0 and < 3 &&
            vista.fase is >= Fase.Inscricao and <= Fase.Resultado && vista.musicos?.Length == Instrumentos &&
            vista.pontos?.Length == Instrumentos && vista.notas?.Length == Instrumentos &&
            vista.sequencias?.Length == Instrumentos && vista.batidas?.Length == Instrumentos;
    }
}
