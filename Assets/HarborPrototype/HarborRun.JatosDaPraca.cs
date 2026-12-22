using UnityEngine;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;
using Fonte = CostaLivre.CostaJatosDaPraca;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Transform cenaDosJatos;
        private Transform[] jatosDaPraca;
        private CostaLedger.Account contaDosJatos;
        private int slotDosJatos;
        private float inicioDosJatos;
        private bool espelhoDosJatos;

        private bool JatosDaPracaAtivos => cenaDosJatos != null && cenaDosJatos.gameObject.activeSelf;
        private bool ContextoJatosDaPraca => Lazer22Livre && car == null && !photoActive && !usandoJet &&
            !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot && !worldLoadFailed &&
            !pursuit && wantedLevel == 0 && jobs?.Account != null;

        private bool PodeUsarJatos(Vector3 p) => Fonte.PertoDoBotao(p.x, p.y, p.z) &&
            ContextoJatosDaPraca && grounded && !Sliding && rollClock <= 0f;

        private string DicaJatosDaPraca(Vector3 p, string usar) => !PodeUsarJatos(p) ? "" :
            textoConducao.Acao(usar, JatosDaPracaAtivos
                ? L("Stop fountain", "Parar jatos da fonte")
                : crouching ? L("Mirror fountain show", "Espetáculo espelhado da fonte")
                : L("Start fountain · Crouch for mirror", "Acionar jatos · Agache para espelhar"));

        private bool UsarJatosDaPraca()
        {
            if (!PodeUsarJatos(player.transform.position)) return false;
            if (JatosDaPracaAtivos)
            {
                EncerrarJatosDaPraca();
                return true;
            }

            if (cenaDosJatos == null) MontarJatosDaPraca();
            contaDosJatos = jobs.Account;
            slotDosJatos = CostaSlots.Atual;
            inicioDosJatos = Time.unscaledTime;
            espelhoDosJatos = crouching;
            cenaDosJatos.gameObject.SetActive(true);
            DesenharJatosDaPraca(0f);
            return true;
        }

        private void MontarJatosDaPraca()
        {
            cenaDosJatos = new GameObject("Jatos da Praça das Marés").transform;
            cenaDosJatos.SetParent(transform, false);
            jatosDaPraca = new Transform[Fonte.Total];
            for (int i = 0; i < jatosDaPraca.Length; ++i)
            {
                var p = Fonte.Jato(i);
                var k = harbor.Part(cenaDosJatos, PrimitiveType.Cylinder, "Jato da fonte",
                    new(p.x, Fonte.AguaY, p.z), new(.084f, .001f, .084f), new Color(.61f, .89f, .98f),
                    finish: HarborBlockout.Finish.Glass);
                jatosDaPraca[i] = k.transform;
                if (k.TryGetComponent<Renderer>(out var r))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
        }

        private void DesenharJatosDaPraca(float t)
        {
            float envelope = Fonte.Envelope(t);
            for (int i = 0; i < Fonte.Total; ++i)
            {
                Transform jato = jatosDaPraca[i];
                float h = Fonte.AlturaComEnvelope(t, i, envelope, espelhoDosJatos);
                float metade = Mathf.Max(.001f, h * .5f);
                Vector3 pos = jato.localPosition;
                pos.y = Fonte.AguaY + metade;
                jato.localPosition = pos;
                jato.localScale = new Vector3(.084f, metade, .084f);
            }
        }

        private void AtualizarJatosDaPraca()
        {
            if (!JatosDaPracaAtivos) return;
            float t = Time.unscaledTime - inicioDosJatos;
            if (player == null || !ContextoJatosDaPraca || !ReferenceEquals(contaDosJatos, jobs.Account) ||
                slotDosJatos != CostaSlots.Atual || !Fonte.Correndo(t))
            {
                EncerrarJatosDaPraca();
                return;
            }
            Vector3 p = player.transform.position;
            if (!Fonte.NaPraca(p.x, p.y, p.z)) { EncerrarJatosDaPraca(); return; }
            DesenharJatosDaPraca(t);
        }

        private void EncerrarJatosDaPraca()
        {
            if (JatosDaPracaAtivos) cenaDosJatos.gameObject.SetActive(false);
            contaDosJatos = null;
            espelhoDosJatos = false;
        }
    }
}
