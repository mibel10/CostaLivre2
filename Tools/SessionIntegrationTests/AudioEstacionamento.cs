namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarFolhaDoSomEstacionamento()
        {
            foreach(float largura in new[]{640f,720f,960f,1280f,1920f,3840f})
            foreach(float altura in new[]{360f,480f,540f,720f,1080f,2160f})
            foreach(bool compacto in new[]{false,true})
            foreach(bool android in new[]{false,true})
            foreach(bool xbox in new[]{false,true})
            foreach(bool pausa in new[]{false,true})
            {
                var normal=new FolhaDaOrla(largura,altura,compacto,android,xbox,pausa);
                var audio=new FolhaDaOrla(largura,altura,compacto,android,xbox,pausa,40f);
                Verificar(audio.BodyY==normal.BodyY&&audio.Width==normal.Width&&audio.Height==normal.Height+40f,
                    "só a folha de áudio recebe a linha extra");
                Verificar(audio.Scale>0f&&audio.X>=-.001f&&audio.Y>=-.001f&&
                    audio.X+audio.Width*audio.Scale<=largura+.001f&&audio.Y+audio.Height*audio.Scale<=altura+.001f,
                    "folha de áudio dentro da tela");
                Verificar(audio.BodyY+375f+36f<=audio.Height-24f,"botão antes do rodapé de preferência");
            }
        }
    }
}
