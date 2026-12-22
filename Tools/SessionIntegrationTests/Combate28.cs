using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarMarcadorDaBaixa(RedeKcp rede=null)
        {
            using var l=new Laboratorio(2,rede:rede);
            var host=l.Host;var g=l.salas[1];
            l.Posicionar(1,new Vector3(-4f,0f,-20f));
            l.Posicionar(0,new Vector3(-4f,0f,-17f));
            var vitima=l.Par(0);var jogador=l.Par(1);
            int dano=HarborArsenal.ShotRules(0).damage;
            Verificar(HarborArsenal.ShotRules(0).pellets==1,"ensaio usa um único acerto");
            vitima.Pose.armor=0;vitima.Pose.health=dano+1;
            vitima.RespawnProtection=0;
            l.Esperar(()=>host.Local.health==dano+1,"vida de teste confirmada");
            int antes=jogador.Snapshot.hitMarkerSequence;
            // Decisão real do anfitrião, depois snapshot pelo transporte.
            host.Fire(jogador,0,Vector3.forward,l.Agora,0);
            Verificar(jogador.Snapshot.hitMarkerSequence>antes&&vitima.Pose.health==1&&
                jogador.Snapshot.hitMarkerOutcome==ResultadoDisparo.Acerto,
                "acerto não fatal confirmado no host");
            l.Esperar(()=>g.LastHitMarker==jogador.Snapshot.hitMarkerSequence,"marcador replicado");
            Verificar(!jogador.Snapshot.hitMarkerKill&&!g.HitMarkerKill,
                "acerto não fatal não pode contar uma baixa nem premiar XP");
            for(int i=0;i<40;i++)l.Passo(.05f);
            antes=jogador.Snapshot.hitMarkerSequence;
            host.Fire(jogador,0,Vector3.forward,l.Agora,0);
            Verificar(jogador.Snapshot.hitMarkerSequence>antes&&jogador.Snapshot.hitMarkerOutcome==ResultadoDisparo.Baixa&&
                jogador.Snapshot.hitMarkerKill,"baixa real confirma marcador legado e atual");
            l.Esperar(()=>g.LastHitMarker==jogador.Snapshot.hitMarkerSequence,"baixa replicada");
            Verificar(g.HitMarkerKill,"baixa real confirmada pelo convidado");
        }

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
