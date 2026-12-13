using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        private Transform telefoneDaRua, pastaDaRua;
        private bool detalheProximo;
        private enum Interacao { Rotina, Conversa, Alerta }

        internal void LimparMorador()
        {
            GuardarObjetos();
            ClearExpression();
            ClearFootContacts();
            detalheProximo = false;
            if (palmasFechadas != 0) AbrirPalmas();
        }

        internal void GuardarObjetos()
        {
            if (telefoneDaRua != null && telefoneDaRua.gameObject.activeSelf) telefoneDaRua.gameObject.SetActive(false);
            if (pastaDaRua != null && pastaDaRua.gameObject.activeSelf) pastaDaRua.gameObject.SetActive(false);
        }

        internal void Morador(HarborBlockout art, int id, CostaCitizenActivity tarefa,
            float velocidade, float distancia2, float relogio, bool leve,
            Vector3? ponto = null, bool conversando = false)
        {
            if (!AmostrarMorador(velocidade, distancia2)) return;
            if (tarefa is CostaCitizenActivity.Dead or CostaCitizenActivity.Injured or CostaCitizenActivity.Surrendered)
            {
                GuardarObjetos();
                if (tarefa == CostaCitizenActivity.Surrendered) CrouchPose();
                return;
            }

            float limite = (leve ? 16f : 27f) + (detalheProximo ? 3f : 0f);
            if (distancia2 > limite * limite)
            {
                if (detalheProximo)
                {
                    GuardarObjetos();
                    ClearExpression();
                }
                detalheProximo = false;
                return;
            }
            detalheProximo = true;

            var contexto = ponto.HasValue ? conversando ? Interacao.Conversa : Interacao.Alerta : Interacao.Rotina;
            float t = relogio * (.94f + id % 7 * .037f) + (id * 1.71f);
            float fase = Mathf.Repeat(t, 6.8f);
            int perfil = HarborBlockout.SilhuetaPorPerfil(id);
            bool doca = id > 16 && (id - 1) % 16 < 8;
            bool noturno = CostaDailyRoutines.Profiles[id - 1].NightShift;
            bool andando = velocidade > .08f;
            bool chamada = tarefa == CostaCitizenActivity.CallingPolice;
            bool leitura = !andando && (tarefa is CostaCitizenActivity.Leisure or CostaCitizenActivity.Home) &&
                (perfil % 3 == 1 || id % 5 == 4);
            bool telefone = contexto == Interacao.Rotina && (chamada || leitura);
            bool emEspera = tarefa is CostaCitizenActivity.WaitingTraffic or CostaCitizenActivity.Yielding or CostaCitizenActivity.WaitingPath;
            bool bolsa = contexto == Interacao.Rotina && !telefone && !doca && id % 3 != 0 &&
                ((tarefa is CostaCitizenActivity.GoingToWork or CostaCitizenActivity.ReturningHome) ||
                (emEspera && pastaDaRua != null && pastaDaRua.gameObject.activeSelf));

            // Invariantes do perfil, não do objeto reutilizado: os turnos noturnos
            // têm ombros baixos, os estivadores base mais aberta, os atendentes
            // uma postura alinhada. Nenhuma parte deste gesto controla a navegação.
            float balanco = Mathf.Sin(t * 1.34f);
            float inclinar = noturno ? 5f : doca ? 3.2f : perfil < 4 ? -2.2f : .5f;
            float folga = doca ? 7f : noturno ? 3f : 1.5f;
            Chest.rotation = Quaternion.AngleAxis(inclinar, Root.right) *
                Quaternion.AngleAxis((andando ? .9f : 2.8f) * balanco, Root.forward) * Chest.rotation;
            rightShoulder.rotation = Quaternion.AngleAxis(folga, Root.forward) * rightShoulder.rotation;
            leftShoulder.rotation = Quaternion.AngleAxis(-folga, Root.forward) * leftShoulder.rotation;
        }
    }
}
