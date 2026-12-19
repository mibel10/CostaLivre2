using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Action restaurarPerfilCinematico;
        private int perfilAtivoDaFoto = -1;
        private bool FotoCinematica => restaurarPerfilCinematico != null;

        private void AlternarQualidadeDaFoto()
        {
            if (FotoCinematica)
            {
                RestaurarQualidadeDaFoto();
                AvisarCaptura(L("Gameplay preset restored.", "Perfil de jogo restaurado."));
                return;
            }

            int perfil = menu?.PerfilCinematico ?? -1;
            if (perfil < 3)
            {
                AvisarCaptura(L("Cinematic photo unavailable. Use a supported PC at up to 2.3 MP.",
                    "Foto cinematográfica indisponível. Use um PC compatível em até 2,3 MP."));
                return;
            }

            try
            {
                restaurarPerfilCinematico = menu.PerfilCinematicoDaFoto(perfil);
                if (!FotoCinematica)
                    return;
                perfilAtivoDaFoto = perfil;
                Application.focusChanged += RestaurarCinemaSemFoco;
                AtualizarMateriaisDaFoto();
                AvisarCaptura(perfil == 4 ?
                    L("Cinematic · Ultra. Gameplay settings unchanged.", "Cinemático · Ultra. Opções de jogo preservadas.") :
                    L("Cinematic · High. Gameplay settings unchanged.", "Cinemático · Alta. Opções de jogo preservadas."));
            }
            catch (Exception e) when (e is InvalidOperationException or UnityException)
            {
                RestaurarQualidadeDaFoto();
                AvisarCaptura(L("Could not enable the cinematic photo profile.",
                    "Não deu pra ativar o perfil cinematográfico da foto."));
            }
        }

        private void RestaurarCinemaSemFoco(bool focado)
        {
            if (!focado) RestaurarQualidadeDaFoto();
        }

        private void RestaurarQualidadeDaFoto()
        {
            var restaurar = restaurarPerfilCinematico;
            restaurarPerfilCinematico = null;
            perfilAtivoDaFoto = -1;
            if (restaurar == null)
                return;
            Application.focusChanged -= RestaurarCinemaSemFoco;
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
