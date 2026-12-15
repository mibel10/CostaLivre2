using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Action restaurarPerfilCinematico;
        private bool FotoCinematica => restaurarPerfilCinematico != null;

        private void AlternarQualidadeDaFoto()
        {
            if (FotoCinematica)
            {
                RestaurarQualidadeDaFoto();
                AvisarCaptura(L("Gameplay preset restored.", "Perfil de jogo restaurado."));
                return;
            }

            if (menu?.PerfilCinematicoDisponivel != true)
            {
                AvisarCaptura(L("Cinematic photo unavailable. Use a supported PC at up to 2.3 MP.",
                    "Foto cinematográfica indisponível. Use um PC compatível em até 2,3 MP."));
                return;
            }

            try
            {
                restaurarPerfilCinematico = menu.PerfilCinematicoDaFoto();
                if (!FotoCinematica)
                    return;
                AtualizarMateriaisDaFoto();
                AvisarCaptura(L("Cinematic photo only. Gameplay settings are unchanged.",
                    "Cinema só na foto. As opções de jogo não mudaram."));
            }
            catch (Exception e) when (e is InvalidOperationException or UnityException)
            {
                RestaurarQualidadeDaFoto();
                AvisarCaptura(L("Could not enable the cinematic photo profile.",
                    "Não deu pra ativar o perfil cinematográfico da foto."));
            }
        }

        private void RestaurarQualidadeDaFoto()
        {
            var restaurar = restaurarPerfilCinematico;
            restaurarPerfilCinematico = null;
            if (restaurar == null)
                return;
            try
            {
                restaurar();
                AtualizarMateriaisDaFoto();
            }
            catch (Exception e) when (e is InvalidOperationException or UnityException)
            {
                Debug.LogWarning("Não foi possível reaplicar a apresentação do mundo na saída do modo foto: "
                    + e.GetType().Name);
            }
        }

        private void AtualizarMateriaisDaFoto()
        {
            if (harbor == null || menu == null) return;
            harbor.SetUltraVisuals(menu.Ultra, menu.FullTextures);
        }
    }
}
