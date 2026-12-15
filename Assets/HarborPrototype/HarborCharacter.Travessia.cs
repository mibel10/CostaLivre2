using UnityEngine;
using UnityEngine.Playables;

namespace CostaLivre
{
    internal sealed partial class HarborCharacter
    {
        internal void PoseSalto(float fase, float velocidade, bool snap = false)
        {
            Animate(Motion.Jump, progress: CostaTravessia.Clipe(fase), snap: snap);
            if (fase >= CostaTravessia.Contato) return;
            float dobra = CostaTravessia.Recolher(fase) * mixer.GetInputWeight((int)Motion.Jump);
            if (dobra < .001f) return;
            float corrida = Mathf.InverseLerp(.5f, 6.5f, velocidade);
            // Perna de ataque e perna de arrasto distintas. Rotações no
            // referencial do jogador: os eixos locais de Walker são espelhados.
            Vector3 eixo = Root.right;
            float ataque = dobra * (12f + 12f * corrida);
            leftThigh.rotation = Quaternion.AngleAxis(-ataque, eixo) * leftThigh.rotation;
            leftCalf.rotation = Quaternion.AngleAxis(ataque * 1.43f, eixo) * leftCalf.rotation;
            leftFoot.rotation = Quaternion.AngleAxis(-ataque * .43f, eixo) * leftFoot.rotation;
            rightCalf.rotation = Quaternion.AngleAxis(dobra * (5f + 11f * corrida), eixo) * rightCalf.rotation;
            Chest.rotation = Quaternion.AngleAxis(-dobra * corrida * 9f, Root.up) *
                Quaternion.AngleAxis(dobra * 4f, eixo) * Chest.rotation;
            Head.rotation = Quaternion.AngleAxis(dobra * corrida * 6f, Root.up) *
                Quaternion.AngleAxis(-dobra * 5f, eixo) * Head.rotation;
            rightShoulder.rotation = Quaternion.AngleAxis(-ataque * .55f, eixo) * rightShoulder.rotation;
            leftShoulder.rotation = Quaternion.AngleAxis(ataque * .45f, eixo) * leftShoulder.rotation;
        }
    }
}
