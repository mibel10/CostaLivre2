namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaVehicle esculturaAtivaP1, esculturaAtivaP2;
        private bool geometriaHdVista;

        private void AtualizarGeometriaVeicularHd()
        {
            bool hd = harbor.PacoteHdAtivo;
            if (!hd && !geometriaHdVista) return;
            geometriaHdVista = hd;
            var atualP1 = hd ? car : null;
            var atualP2 = hd ? carroP2 : null;
            if (esculturaAtivaP1 == atualP1 && esculturaAtivaP2 == atualP2)
            {
                // As prévias alternam pelo estado do pacote sem interferir no
                // objeto da câmera, manobras, condução ou câmera em primeira pessoa.
                if (!hd || workshopModel != null) workshopModel?.DefinirEsculturaHd(harbor,hd);
                if (!hd || vitrineDaCapa != null) vitrineDaCapa?.DefinirEsculturaHd(harbor,hd);
                return;
            }

            if (esculturaAtivaP1 != atualP1 && esculturaAtivaP1 != atualP2)
                esculturaAtivaP1?.DefinirEsculturaHd(harbor,false);
            if (esculturaAtivaP2 != esculturaAtivaP1 && esculturaAtivaP2 != atualP1 && esculturaAtivaP2 != atualP2)
                esculturaAtivaP2?.DefinirEsculturaHd(harbor,false);
            esculturaAtivaP1 = atualP1;
            esculturaAtivaP2 = atualP2;
            atualP1?.DefinirEsculturaHd(harbor,true);
            if (atualP2 != atualP1) atualP2?.DefinirEsculturaHd(harbor,true);
            workshopModel?.DefinirEsculturaHd(harbor,hd);
            vitrineDaCapa?.DefinirEsculturaHd(harbor,hd);
        }
    }
}
