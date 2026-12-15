using UnityEngine;

namespace CostaLivre
{
    internal enum FaseProcura { Nenhuma, Aviso, Contato, Busca, Refugio }

    internal readonly struct PerfilProcurado
    {
        private static readonly PerfilProcurado[] perfis =
        {
            new(4.2f, 9f, 1f, 2, 0),
            new(3.6f, 12f, .85f, 4, 0),
            new(3f, 15f, .72f, 6, 1),
            new(2.5f, 18f, .60f, 9, 1),
            new(2f, 22f, .55f, 12, 2),
            new(1.8f, 26f, .52f, 12, 2)
        };

        internal const int MaxSolo = 5, MaxSala = 6;
        internal readonly float Resposta, Busca, Reacao;
        internal readonly int Agentes, Viaturas;

        private PerfilProcurado(float resposta, float busca, float reacao, int agentes, int viaturas)
        {
            Resposta = resposta;
            Busca = busca;
            Reacao = reacao;
            Agentes = agentes;
            Viaturas = viaturas;
        }

        internal static PerfilProcurado Para(int nivel) => perfis[Mathf.Clamp(nivel, 1, MaxSala) - 1];
    }

    internal struct CostaRastroPolicial
    {
        private float contatoAte, chegada, decairEm, refugioDesde, proximoRefugio;
        private bool usandoRefugio;
        internal bool Ativo { get; private set; }
        internal Vector3 Ponto { get; private set; }

        internal void Registrar(Vector3 ponto, int nivel, float agora, float aviso)
        {
            if (!Ativo)
            {
                this = default;
                Ativo = true;
                chegada = agora + aviso;
            }
            Ponto = ponto;
            usandoRefugio = false;
            decairEm = Mathf.Max(decairEm, Mathf.Max(agora, chegada) + PerfilProcurado.Para(nivel).Busca);
        }

        internal void Observar(Vector3 ponto, int nivel, float agora)
        {
            if (!Ativo)
                return;
            Ponto = ponto;
            contatoAte = agora + .72f;
            decairEm = Mathf.Max(decairEm, agora + PerfilProcurado.Para(nivel).Busca);
            usandoRefugio = false;
        }

        internal bool ReceberRelato(Vector3 ponto, float agora)
        {
            if (Fase(agora) != FaseProcura.Busca || (Ponto - ponto).sqrMagnitude > 32f * 32f)
                return false;
            Ponto = ponto;
            return true; // Não confirma contato nem estende o prazo de fuga.
        }

        internal FaseProcura Fase(float agora) => !Ativo ? FaseProcura.Nenhuma :
            agora < chegada ? FaseProcura.Aviso : agora < contatoAte ? FaseProcura.Contato :
            usandoRefugio ? FaseProcura.Refugio : FaseProcura.Busca;

        internal int Segundos(float agora, int nivel, int piso)
        {
            FaseProcura fase = Fase(agora);
            if (fase == FaseProcura.Aviso)
                return Mathf.CeilToInt(chegada - agora);
            return (fase is FaseProcura.Busca or FaseProcura.Refugio) && nivel > piso
                ? Mathf.Max(1, Mathf.CeilToInt(decairEm - agora)) : 0;
        }

        internal bool Atualizar(ref int nivel, int piso, float agora, bool refugio)
        {
            if (nivel <= 0)
            {
                this = default;
                return false;
            }
            FaseProcura fase = Fase(agora);
            if (fase is not (FaseProcura.Busca or FaseProcura.Refugio))
                return false;
            if (refugio && nivel > piso && agora >= proximoRefugio)
            {
                if (!usandoRefugio)
                    refugioDesde = agora;
                usandoRefugio = true;
                if (agora >= refugioDesde + 2f)
                {
                    proximoRefugio = agora + 14f;
                    decairEm -= Mathf.Min(4f, Mathf.Max(0f, decairEm - agora - .5f));
                    usandoRefugio = false;
                }
            }
            else
                usandoRefugio = false;

            if (agora < decairEm || nivel <= piso)
                return false;
            nivel--;
            if (nivel == 0)
                this = default;
            else
                decairEm = agora + PerfilProcurado.Para(nivel).Busca;
            return true;
        }

        internal void DeslocarRelogio(float intervalo)
        {
            if (!Ativo)
                return;
            chegada += intervalo;
            decairEm += intervalo;
            if (contatoAte > 0f)
                contatoAte += intervalo;
            if (usandoRefugio)
                refugioDesde += intervalo;
            if (proximoRefugio > 0f)
                proximoRefugio += intervalo;
        }
    }

    internal static class CostaRefugios
    {
        private static readonly Vector3[] pontos = { HarborBlockout.Safehouse, CostaInteriorPlan.Garage.Entry + Vector3.back * 4f };
        internal static Vector3 MaisProximo(Vector3 position) =>
            (position - pontos[0]).sqrMagnitude < (position - pontos[1]).sqrMagnitude ? pontos[0] : pontos[1];

        internal static bool Dentro(Vector3 position) => (position - MaisProximo(position)).sqrMagnitude < 3.2f * 3.2f;
    }

    internal enum AcaoDeNavegacao { Nenhuma, Replanejar, Reposicionar }

    internal struct CostaVigiaDeslocamento
    {
        private float verificarEm;
        private Vector3 ultimo;
        private int tentativas;

        internal AcaoDeNavegacao Atualizar(Vector3 ponto, bool aMover, float agora)
        {
            if (!aMover || verificarEm == 0f)
            {
                verificarEm = agora + 1.8f;
                ultimo = ponto;
                tentativas = 0;
                return AcaoDeNavegacao.Nenhuma;
            }
            if (agora < verificarEm)
                return AcaoDeNavegacao.Nenhuma;
            verificarEm = agora + 1.8f;
            bool andou = (ponto - ultimo).sqrMagnitude >= .75f * .75f;
            ultimo = ponto;
            tentativas = andou ? 0 : Mathf.Min(2, tentativas + 1);
            return tentativas == 0 ? AcaoDeNavegacao.Nenhuma :
                tentativas == 1 ? AcaoDeNavegacao.Replanejar : AcaoDeNavegacao.Reposicionar;
        }
    }
}
