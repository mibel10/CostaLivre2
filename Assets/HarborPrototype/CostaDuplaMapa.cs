using UnityEngine;
using static CostaLivre.CostaDupla;

namespace CostaLivre
{
    internal static class CostaDuplaMapa
    {
        internal static readonly Vector3 Central = new(71.25f, 0f, 54f);
        internal static readonly Vector3 Troca = new(73.1f, 0f, 58f);
        internal static readonly Vector3 Saida = new(73.5f, 0f, 62f);
        internal static readonly Vector3 RadioA = new(71.7f, 0f, 50.65f);
        internal static readonly Vector3 RadioB = new(75.6f, 0f, 51.4f);
        internal static readonly Vector3 Comando = new(79.2f, .08f, 56.5f);
        internal static readonly Vector3 Plataforma = new(85.3f, .08f, 58f);
        internal static readonly Vector3 Despedida = new(82.2f, .08f, 58f);
        internal static readonly Vector3 Estacionar = new(67f, 0f, 57.8f);
        internal static readonly Vector3 InicioVolta = new(43f, 0f, 82f);
        internal static readonly Vector3 InicioEntregas = new(62.8f, 0f, 46f);

        private static readonly Vector3[,] Desvios =
        {
            { new(67, 0, 123), new(18, 0, 76) },
            { new(-30, 0, 209), new(-79, 0, 123) },
            { new(-123, 0, 76), new(-79, 0, 29) },
            { new(18, 0, 29), new(18, 0, 123) }
        };

        private static readonly string[,] PlacasDosDesvios =
        {
            { "AV. 67 · NORTE", "AV. 18 · MERCADO" },
            { "RODOVIA · CALADO", "AV. 79 · ESTAÇÃO" },
            { "AV. 123 · MUSEU", "AV. 79 · ORLA" },
            { "AV. 18 · ORLA", "AV. 18 · PARQUE" }
        };

        internal static string PlacaDoDesvio(int trecho, int rota) =>
            trecho >= Trechos ? "CAIS · ESTACIONE" : (rota == 0 ? "A · " : "B · ") + PlacasDosDesvios[trecho, rota];

        private static readonly Vector3[] Volta =
        {
            new(46, 0, 93), new(54, 0, 102), new(48, 0, 119), new(40, 0, 104), InicioVolta
        };

        private static readonly Vector3[] Coletas = { new(70.8f, 0, 71f), new(57.7f, 0, 46.7f) };
        private static readonly Vector3[] Destinos = { new(58.6f, 0, 48.7f), new(69.9f, 0, 69.8f) };

        internal static Vector3 Inicio(Tipo tipo) => tipo switch
        {
            Tipo.Revezamento => InicioVolta,
            Tipo.Entregas => InicioEntregas,
            _ => Central
        };

        internal static Vector3 ObjetivoDaVolta(int trecho) => trecho >= MarcosDaVolta ? InicioVolta : Volta[trecho];
        internal static Vector3 ObjetivoDaCaixa(int jogador, int caixas) =>
            (caixas & (1 << jogador)) == 0 ? Coletas[jogador] : Destinos[jogador];

        internal static Vector3 Desvio(int trecho, int rota) =>
            trecho >= Trechos ? Estacionar : Desvios[trecho, Mathf.Clamp(rota, 0, 1)];

        internal static bool Perto(Vector3 pos, Vector3 ponto, float raio = 2.8f) =>
            Mathf.Abs(pos.y - ponto.y) <= 1.25f && CostaJobs.Near(pos, ponto, raio);

        private static Vector3 Espera(int passageiro) => (passageiro % 2 == 0
            ? new Vector3(63.2f, 0f, 47.5f + passageiro * .48f)
            : new Vector3(62.7f, 0f, 70.2f - passageiro * .40f));

        private static Vector3 Esquina(int passageiro) => passageiro % 2 == 0
            ? new(70.4f, 0f, 49.9f) : new(70.4f, 0f, 66.9f);

        internal static float Metros(int passageiro)
        {
            Vector3 a = Espera(passageiro), b = Esquina(passageiro);
            return Vector3.Distance(a, b) + Vector3.Distance(b, Troca) + Vector3.Distance(Troca, Plataforma);
        }

        internal static Vector3 Passageiro(int passageiro, float progresso)
        {
            Vector3 a = Espera(passageiro), b = Esquina(passageiro);
            float ab = Vector3.Distance(a, b), bc = Vector3.Distance(b, Troca), cd = Vector3.Distance(Troca, Plataforma);
            float d = Mathf.Clamp01(progresso) * (ab + bc + cd);
            if (d < ab) return Vector3.Lerp(a, b, d / ab);
            if (d < ab + bc) return Vector3.Lerp(b, Troca, (d - ab) / bc);
            return Vector3.Lerp(Troca, Plataforma, (d - ab - bc) / cd);
        }

        internal static Amostra Observar(Vista vista, Vector3 pos, bool presente, bool aPe, bool dirige, float velocidade)
        {
            bool noAlvo = vista.fase == Fase.Volta
                ? Perto(pos, ObjetivoDaVolta(vista.trecho), 4f)
                : vista.fase == Fase.Estrada && Perto(pos, Desvio(vista.trecho, vista.rota), vista.trecho < Trechos ? 9f : 6f)
                    && (vista.trecho < Trechos || velocidade <= 1.8f);
            bool noAlternativo = vista.fase == Fase.Estrada && vista.trecho < Trechos && vista.rota >= 0 &&
                Perto(pos, Desvio(vista.trecho, 1 - vista.rota), 7f);
            bool naTroca = aPe && Perto(pos, vista.tipo == Tipo.Revezamento ? InicioVolta : Troca, 4.5f);
            return new Amostra(presente, aPe, dirige, noAlvo, noAlternativo, Perto(pos, Comando, 3f),
                vista.fase == Fase.Cais && vista.passageiros < Passageiros &&
                    Perto(pos, Passageiro(vista.passageiros, vista.embarque), 5.4f), Perto(pos, Despedida, 4f), naTroca);
        }

        internal static bool AcaoLocal(Vista vista, int jogador, Vector3 pos, out Acao acao)
        {
            acao = Acao.Usar;
            if (vista.fase is Fase.Convite or Fase.Concluida or Fase.Encerrada or Fase.Pagamento)
                return false;
            if (Perto(pos, Saida, 1.15f) && vista.tipo == Tipo.Balsa)
            {
                acao = Acao.Sair;
                return true;
            }
            if (vista.fase == Fase.Falhou)
            {
                acao = Acao.Retomar;
                return vista.retomavel && (Perto(pos, Troca) || Perto(pos, Central) ||
                    Perto(pos, Desvio(vista.trecho, vista.rota), 9f));
            }
            if (vista.tipo == Tipo.Balsa && vista.fase is Fase.Estrada or Fase.Cais && Perto(pos, Troca, 1.55f))
            {
                acao = Acao.Trocar;
                return true;
            }
            if (vista.fase == Fase.Estrada && vista.papel == 1 && vista.trecho < Trechos)
            {
                if (Perto(pos, RadioA, 1.85f)) { acao = Acao.RotaA; return true; }
                if (Perto(pos, RadioB, 1.85f)) { acao = Acao.RotaB; return true; }
            }
            if (vista.fase == Fase.Cais)
                return vista.papel == 0
                    ? Perto(pos, Comando, 2.4f) && PodeAcionarPlataforma(vista.plataforma, vista.embarque, vista.operadorAcionou)
                    : !vista.seguindo &&
                    Perto(pos, Passageiro(vista.passageiros, 0f), 2.8f);
            return vista.fase == Fase.Caixas && (vista.entregas & (1 << jogador)) == 0 &&
                Perto(pos, ObjetivoDaCaixa(jogador, vista.caixas), 2.5f);
        }
    }
}
