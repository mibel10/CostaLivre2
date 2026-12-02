using UnityEngine;
using TouchControl = CostaLivre.CostaTouch.Control;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool miraAlternada;
        private int quadroMira = -1;

        private bool EntradaDeMira()
        {
            if (!CostaTvSettings.AlternarMira)
                return Held(aim, TouchControl.Aim);
            if (quadroMira != Time.frameCount)
            {
                quadroMira = Time.frameCount;
                if (Pressed(aim, TouchControl.Aim) && (touch.Pressed(TouchControl.Aim) ||
                    Cursor.lockState == CursorLockMode.Locked ||
                    aim.activeControl?.device is UnityEngine.InputSystem.Gamepad))
                    miraAlternada = !miraAlternada;
            }
            return miraAlternada;
        }
    }
}
