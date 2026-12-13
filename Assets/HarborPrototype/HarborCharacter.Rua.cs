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

    }
}
