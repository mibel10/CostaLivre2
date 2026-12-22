using System;
using System.Linq;
namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarVistaSoloDoBoteco()
        {
            var arcade=new CostaJogosDeBairro(23,CostaJogosDeBairro.Jogo.Fliperama,0);
            arcade.Iniciar(0);
            int acertos=0,anterior=-1;
            for(int i=0;i<35;i++)
            {
                float t=i*.86f;
                arcade.Tick(t,.1f);
                var tela=arcade.ParaSolo(t,"Treino");
                int id=tela.alvoId,alvo=tela.alvo;
                Verificar(alvo!=anterior,"novo alvo tem posição visual distinta");
                anterior=alvo;
                Verificar(!arcade.TocarArcadeSolo(alvo,id-1,t,out _),"id antigo não joga");
                int toque=i%2==0?alvo:(alvo+1)%9;
                Verificar(arcade.TocarArcadeSolo(toque,id,t,out bool acertou)&&acertou==(toque==alvo),"toque real válido");
                if(acertou)acertos++;
                Verificar(!arcade.TocarArcadeSolo(alvo,id,t,out _)&&arcade.ParaSolo(t,"Treino").a==acertos,
                    "um toque/por alvo, sem ponto duplicado");
            }
            arcade.Tick(30,.1f);
            Verificar(arcade.Fase==CostaJogosDeBairro.Estado.Resultado&&!arcade.TocarArcadeSolo(0,arcade.AlvoArcadeAtual,30,out _),
                "tempo encerrado trava toques, preserva pontos");
            foreach(var tipo in new[]{CostaJogosDeBairro.Jogo.Domino,CostaJogosDeBairro.Jogo.Sinuca})
            {
                var mesa=new CostaJogosDeBairro(22,tipo,0);
                mesa.Iniciar(0);
                var inicial=mesa.ParaSolo(0,"Treino");
                var maoInicial=inicial.mao;
                for(int i=0;i<1000;i++)
                {
                    float t=i*.1f;
                    var referencia=mesa.Para(0,t,"Practice");
                    var solo=mesa.ParaSolo(t,"Practice");
                    Verificar(ReferenceEquals(inicial,solo)&&!ReferenceEquals(solo,referencia),"vista solo reutilizada sem compartilhar objeto da rede");
                    Verificar(solo.id==referencia.id&&solo.jogo==referencia.jogo&&solo.estado==referencia.estado&&
                        solo.vez==referencia.vez&&solo.tempo==referencia.tempo&&solo.a==referencia.a&&solo.b==referencia.b&&
                        solo.esquerda==referencia.esquerda&&solo.direita==referencia.direita&&solo.monte==referencia.monte&&
                        solo.rival==referencia.rival&&solo.ultimaPeca==referencia.ultimaPeca&&solo.adversario==referencia.adversario,
                        "campos da vista idênticos");
                    if(tipo==CostaJogosDeBairro.Jogo.Domino)
                        Verificar(ReferenceEquals(maoInicial,solo.mao)&&!ReferenceEquals(solo.mao,referencia.mao)&&
                            solo.mao.SequenceEqual(referencia.mao),"mão imutável enquanto não muda");
                }
                long antes=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<10000;i++)mesa.ParaSolo(1,"Practice");
                long local=GC.GetAllocatedBytesForCurrentThread()-antes;
                antes=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<10000;i++)GC.KeepAlive(mesa.Para(0,1,"Practice"));
                long rede=GC.GetAllocatedBytesForCurrentThread()-antes;
                Verificar(local<=256 && rede>100000,"sem alocação por visão de treino estável");
                Console.WriteLine($"{tipo}: {rede} -> {local} bytes para 10 mil vistas estáveis.");
                if(tipo==CostaJogosDeBairro.Jogo.Domino)
                {
                    int peca=maoInicial[0];
                    var capturaRede=mesa.Para(0,1,"Treino");
                    mesa.Jogar(0,peca,0,1);
                    var depois=mesa.ParaSolo(1.1f,"Treino");
                    Verificar(!ReferenceEquals(maoInicial,depois.mao)&&depois.mao.Length==6&&
                        maoInicial.Length==7&&capturaRede.mao.Length==7&&depois.ultimaPeca==peca,
                        "peça removida atualiza só a nova vista, captura anterior permanece");
                    Verificar(!mesa.CasaPodeTacar,"domino não usa o bot de sinuca");
                }
            }
        }
    }
}
