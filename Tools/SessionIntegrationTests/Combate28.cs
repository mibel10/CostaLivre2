using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarDisparoERecarga28(RedeKcp rede = null)
        {
            using var lab = new Laboratorio(2, rede: rede);
            var convidado = lab.salas[1];
            lab.Posicionar(1, new Vector3(-4f, 0f, -20f));
            var regras = HarborArsenal.ShotRules(0);
            lab.Esperar(() => convidado.Loaded?[0] == regras.magazine, "arma inicial e munição do anfitrião");

            void Disparar() => convidado.Fire(0, Vector3.forward, new Avatar
            {
                pos = convidado.Local.pos, yaw = convidado.Local.yaw, revision = convidado.Local.revision,
                playing = true, standing = true
            });

            var jogador = lab.Par(1);
            int disparo = jogador.Pose.shotNumber;
            Disparar();
            lab.Esperar(() => convidado.Loaded?[0] == regras.magazine - 1, "um disparo e uma unidade consumida");
            Verificar(jogador.Pose.shotNumber == disparo + 1, "disparo confirmado pelo anfitrião");
            convidado.Request("reload", 0);
            lab.Esperar(() => convidado.Reloading?[0] == true, "recarga confirmada pelo anfitrião");
            float ate = jogador.ReloadEnds[0];
            // O gatilho pressionado durante a recarga não consome outro
            // cartucho, nem posterga a conclusão da recarga já iniciada.
            Disparar();
            for (int i = 0; i < 8; i++) lab.Passo(.025f);
            Verificar(lab.Agora < ate && jogador.ReloadEnds[0] == ate &&
                jogador.Pose.shotNumber == disparo + 1 && jogador.UsedRounds[0] == 1,
                "disparo durante recarga não gera consumo, eco ou novo prazo");
            lab.Esperar(() => convidado.Reloading?[0] == false &&
                convidado.Loaded?[0] == regras.magazine, "fim da recarga e munição replicados");
            Disparar();
            lab.Esperar(() => convidado.Loaded?[0] == regras.magazine - 1, "retorno do disparo após recarregar");
            Verificar(jogador.Pose.shotNumber == disparo + 2, "um único eco ao voltar a disparar");
        }
    }
}
