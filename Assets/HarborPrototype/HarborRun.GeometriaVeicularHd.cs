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

        private CostaVehicle tintaP1, tintaP2, tintaVitrine, tintaOficina;
        private bool mostrouTintaDePerto;

        private void AtualizarAcabamentoVeicular()
        {
            if (!CostaPacoteHd.Plataforma || menu == null) return;
            bool ativo = CostaNivelDeAcabamento.Ativo(menu.GraphicsPreset,menu.PressaoGrafica,
                menu.MemoriaPressionada,HarborGraphics.PerfilLeveDoLauncher);
            if (!ativo && !mostrouTintaDePerto) return;
            mostrouTintaDePerto = ativo;
            var p1 = ativo ? car : null;
            var p2 = ativo ? carroP2 : null;
            var vitrine = ativo ? vitrineDaCapa : null;
            var oficina = ativo ? workshopModel : null;
            Devolver(tintaP1);
            if (tintaP2 != tintaP1) Devolver(tintaP2);
            Devolver(tintaVitrine);
            Devolver(tintaOficina);
            tintaP1 = p1;
            tintaP2 = p2;
            tintaVitrine = vitrine;
            tintaOficina = oficina;
            p1?.DefinirAcabamentoDePerto(harbor,true);
            if (p2 != p1) p2?.DefinirAcabamentoDePerto(harbor,true);
            vitrine?.DefinirAcabamentoDePerto(harbor,true);
            oficina?.DefinirAcabamentoDePerto(harbor,true);

            void Devolver(CostaVehicle anterior)
            {
                if (anterior != p1 && anterior != p2 && anterior != vitrine && anterior != oficina)
                    anterior?.DefinirAcabamentoDePerto(harbor,false);
            }
        }
    }
}
