using System;
using System.Linq;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarAvariaAposImpacto()
        {
            for(int i=1;i<=500;i++)
            {
                float restante=i*.01f;
                Verificar(CostaDanoVeicular.SegundosDeAviso(restante,true)==(int)Math.Ceiling(restante) &&
                    CostaDanoVeicular.SegundosDeAviso(restante,false)==0,"aviso só conta tempo da simulação local");
            }
            Verificar(CostaDanoVeicular.SegundosDeAviso(float.NaN,true)==0 &&
                CostaDanoVeicular.SegundosDeAviso(-1f,true)==0 &&
                CostaDanoVeicular.SegundosDeAviso(20f,true)==5,"aviso descarta prazo inválido");
            // A regra anterior segura avisos de erro por 1,8s: relógio
            // urgente deve trocar na hora e não ficar visível após evacuar.
            var avisos = new CostaFaixasHud.Avisos();
            Verificar(avisos.Apresentar("Outro erro",2,0)=="Outro erro","erro ordinário");
            Verificar(avisos.Apresentar("Incêndio 5s",2,.1,true)=="Incêndio 5s","perigo interrompe erro anterior");
            for(int i=4;i>=1;i--)
            {
                string texto=$"Incêndio {i}s";
                Verificar(avisos.Apresentar(texto,2,5-i+.1,true)==texto,"contagem urgente não enfileira");
            }
            Verificar(avisos.Apresentar("Veículo explodiu",2,4.2)=="Veículo explodiu","sair não conserva segundos antigos");
            Verificar(avisos.Apresentar("Novo erro",2,4.3)=="Veículo explodiu","retém aviso ordinário normalmente");
            Verificar(avisos.Apresentar("Incêndio",2,4.4,true)=="Incêndio" &&
                avisos.Apresentar("",0,4.5)=="","fim rápido do perigo limpa cartão");
            foreach(int fundo in new[]{100,200,360,720,1080,2160})
            for(int altura=100;altura<=fundo;altura++)
            foreach(int cartao in new[]{29,43,47})
            {
                float topo = CostaFaixasHud.TopoCartaoLocal(fundo,altura,cartao);
                Verificar(topo>=fundo-altura+6f && topo+cartao<=fundo-6f,
                    "cartão local integralmente dentro do viewport");
            }
            for(int estado=0;estado<16;estado++)
            {
                bool fogo=(estado&1)!=0,destroco=(estado&2)!=0,existe=(estado&4)!=0,ativo=(estado&8)!=0;
                Verificar(CostaDanoVeicular.ReporVisualDoIncendio(fogo,destroco,existe,ativo)==
                    ((fogo||destroco)&&(!existe||!ativo)),
                    "repõe efeito perdido sem repetir um efeito ativo nem criar fogo de carro intacto");
            }
            var chama=CostaDanoVeicular.VisualDoIncendio(false,false);
            var brasa=CostaDanoVeicular.VisualDoIncendio(true,false);
            var fuma=CostaDanoVeicular.VisualDoIncendio(false,true);
            var fuligem=CostaDanoVeicular.VisualDoIncendio(true,true);
            Verificar(chama.Limite==brasa.Limite && fuma.Limite==fuligem.Limite &&
                brasa.Taxa>0f && brasa.Taxa<chama.Taxa && fuligem.Taxa>fuma.Taxa &&
                fuligem.Maximo>fuma.Maximo&&brasa.Taxa+fuligem.Taxa<=chama.Taxa+fuma.Taxa,
                "aparência de destroço persistente, mesmo teto e menor emissão total");
            using var l = new Laboratorio(1, transito: true);
            var host = l.Host;
            var carro = host.hostCars[0];
            carro.yaw = 0f;
            carro.frontDamage = .75f;
            var antes = carro.frontDamage;
            var ponto = carro.pos + Vector3.forward * 2f;

            // Um modelo defasado ainda não vê a nova avaria. A decisão
            // deve acessar a avaria do host já atualizada pelo impacto.
            host.AvariarFrota(0, ponto, 27f, 100f, false);
            Verificar(carro.frontDamage > .82f && carro.fuelBurning && carro.rearDamage == 0f,
                "batida dianteira atualiza dano antes de avaliar incêndio");

            var protegido = host.hostCars[1];
            protegido.yaw = 0f;
            protegido.rearDamage = antes;
            protegido.extrasMask = CostaBuildExtras.SetArmor(0, 3);
            host.AvariarFrota(1, protegido.pos + Vector3.back * 2f, 27f, 100f, false);
            Verificar(protegido.frontDamage == 0f && protegido.rearDamage > antes &&
                protegido.rearDamage < carro.frontDamage && !protegido.fuelBurning,
                "blindagem do host reduz a avaria traseira e impede incêndio leve");
        }

        private static void TestarMotivoDeDanoOnline(RedeKcp rede=null)
        {
            using var l=new Laboratorio(2,rede:rede);
            var h=l.Host;var g=l.salas[1];var p=l.Par(1);
            l.Posicionar(1,new Vector3(-4,0,-20));
            p.Pose.health=23;
            l.Esperar(()=>g.Local.health==23,"vida real confirmada");
            int antes=p.Snapshot.harmSequence;
            h.ApplyFallDamage(p,0,l.Agora,FonteDanoSala.Campanha);
            Verificar(p.Snapshot.harmSequence==antes&&p.Pose.health==23,"zero dano não inventa evento");
            h.ApplyFallDamage(p,7,l.Agora,FonteDanoSala.Queda);
            l.Esperar(()=>g.Harm.Fonte==FonteDanoSala.Queda,"origem de queda chegou ao convidado");
            Verificar(g.Harm.VidaPerdida==7&&g.Local.health==16,"queda informa HP perdido e não impacto fictício");
            h.ApplyFallDamage(p,99,l.Agora,FonteDanoSala.Campanha);
            l.Esperar(()=>g.Harm.Fonte==FonteDanoSala.Campanha,"origem de falha chegou ao convidado");
            Verificar(g.Harm.VidaPerdida==16,"dano fatal informa apenas a vida que restava");
        }

        private static void TestarRaspadasECarroVirado(RedeKcp rede=null)
        {
            using var l=new Laboratorio(2,rede:rede);
            var h=l.Host;var g=l.salas[1];var c=h.hostCars[0];
            l.Posicionar(0,c.pos+Vector3.right*2f);
            l.Posicionar(1,c.pos+Vector3.left*2f);
            g.Request("enter",0);
            l.Esperar(()=>g.Local.vehicle==0&&g.Local.doorTime==0,"motorista embarcou");
            h.Request("enter",0);
            l.Esperar(()=>h.Local.vehicle==0&&h.Local.seatIndex==1&&h.Local.doorTime==0,"passageiro embarcou");
            var a=l.Par(0);var b=l.Par(1);
            a.Pose.health=7;b.Pose.health=1;
            l.Esperar(()=>h.Local.health==7&&g.Local.health==1,"vidas baixas confirmadas");
            float f=c.frontDamage,t=c.rearDamage;
            for(int i=0;i<40;i++)
            {
                h.AvariarFrota(0,c.pos+(i%2==0?Vector3.forward:Vector3.back),3f,l.Agora,false);
                l.Passo(.05f);
            }
            Verificar(c.frontDamage==f&&c.rearDamage==t&&!c.fuelBurning&&!c.wrecked,
                "40 raspadas pequenas não amassam nem iniciam incêndio");
            for(int i=0;i<40;i++)
            {
                h.AvariarFrota(0,c.pos+(i%2==0?Vector3.forward:Vector3.back),10f,l.Agora,false);
                l.Passo(.05f);
            }
            Verificar(c.frontDamage>f&&c.rearDamage>t&&!c.fuelBurning&&!c.wrecked,
                "batidas moderadas podem amassar sem inventar explosão");
            // O capotamento fica parado por mais de seis segundos, sem
            // inventar velocidade de impacto só por estar de cabeça para baixo.
            h.MarcarImpactoAcrobatico(0,Vector3.right,16f);
            l.Esperar(()=>Mathf.Abs(g.Cars[0].capotamento)>=179f,"veiculo capotado visível");
            for(int i=0;i<140;i++)l.Passo(.05f);
            Verificar(!c.fuelBurning&&!c.wrecked&&a.Pose.health==7&&b.Pose.health==1&&
                h.Local.health==7&&g.Local.health==1&&a.Pose.vehicle==0&&b.Pose.vehicle==0,
                "veículo parado de cabeça para baixo não incendeia nem tira vida");
        }

        private static void TestarIncendioNoHost(RedeKcp rede = null) => VerificarSaidaDoIncendio(rede, corredor: true);
        private static void TestarRetornoNoIncendio() => VerificarSaidaDoIncendio(null, corredor: false);

        private static void TestarIncendioVidaBaixa(RedeKcp rede=null)=>VerificarSaidaDoIncendio(rede,true,1,7);

        private static void VerificarSaidaDoIncendio(RedeKcp rede, bool corredor,int vidaPiloto=100,int vidaPassageiro=100)
        {
            using var l = new Laboratorio(2, rede: rede);
            var anfitriao = l.Host;
            var carro = anfitriao.hostCars[0];
            l.Posicionar(0, carro.pos + Vector3.left * 2f);
            l.Posicionar(1, carro.pos + Vector3.right * 2f);
            anfitriao.Request("enter", 0);
            l.Esperar(() => anfitriao.Local.vehicle == 0 && anfitriao.Local.doorTime == 0, "piloto embarcou");
            l.salas[1].Request("enter", 0);
            l.Esperar(() => l.salas[1].Local.vehicle == 0 && l.salas[1].Local.seatIndex == 1 &&
                l.salas[1].Local.doorTime == 0, "passageiro embarcou");
            carro.yaw = 90f;
            // Confirme a nova orientação antes do incêndio. Sem isso ainda pode
            // chegar uma pose do ângulo anterior que aumenta a revisão por outro motivo.
            for (int i = 0; i < l.salas.Length; i++)
            {
                l.Par(i).Pose.yaw = carro.yaw;
                l.Par(i).Pose.revision++;
            }
            l.Esperar(() => l.salas.Select((s, i) => s.Local.yaw == carro.yaw &&
                s.Local.revision == l.Par(i).Pose.revision).All(ok => ok), "curva confirmada pelos dois jogadores");
            var origem = carro.pos;
            var traseira = Quaternion.Euler(0f, carro.yaw, 0f) * Vector3.back;
            if(vidaPiloto!=100||vidaPassageiro!=100)
            {
                l.Par(0).Pose.health=vidaPiloto;l.Par(1).Pose.health=vidaPassageiro;
                l.Esperar(()=>l.salas[0].Local.health==vidaPiloto&&l.salas[1].Local.health==vidaPassageiro,
                    "ambos recebem vida baixa antes do incêndio");
            }
            var antes = l.salas.Select((_, i) => l.Par(i).Pose.health).ToArray();
            var sequenciasDeDano=l.salas.Select((_,i)=>l.Par(i).Snapshot.harmSequence).ToArray();
            var revisao = l.salas.Select((_, i) => l.Par(i).Pose.revision).ToArray();
            // Injeta somente as condições da cena e o disparo do evento.
            CostaParkour.EspacoDoEnsaio = p => (p - origem).sqrMagnitude > 24f ||
                corredor && Vector3.Dot(p - origem, traseira) >= 2f;
            try
            {
                anfitriao.sceneVehicles[0].IncendioInjetado = true;
                l.Passo();
                var a = l.Par(0).Pose;
                var b = l.Par(1).Pose;
                Verificar(a.vehicle < 0 && b.vehicle < 0 && carro.driver == 0 && carro.speed == 0,
                    "desembarque autoritativo no incêndio");
                Verificar((a.pos - b.pos).sqrMagnitude >= .8f * .8f &&
                    CostaParkour.EspacoDoEnsaio(a.pos) && CostaParkour.EspacoDoEnsaio(b.pos),
                    "saídas seguras e distintas");
                if (corredor)
                    Verificar((a.pos - origem).sqrMagnitude < 16f && (b.pos - origem).sqrMagnitude < 16f,
                        "o corredor traseiro livre deve evitar o retorno distante");
                else
                    Verificar((a.pos - origem).sqrMagnitude > 24f && (b.pos - origem).sqrMagnitude > 24f,
                        "sem corredor livre, usar a zona de retorno");
                l.Esperar(() => l.salas.All(s => s.Local.vehicle < 0), "convidado e anfitrião receberam a saída");
                for (int i = 0; i < l.salas.Length; i++)
                {
                    var local = l.salas[i].Local;
                    var host = l.Par(i).Pose;
                    var dano=l.Par(i).Snapshot;
                    int perda=CostaDanoVeicular.DanoAoEvacuar(antes[i]);
                    Verificar(perda==0?dano.harmSequence==sequenciasDeDano[i]:
                        dano.harmSequence==sequenciasDeDano[i]+1&&dano.harmKind==FonteDanoSala.Evacuacao&&
                        dano.harmLifeLost==perda&&l.salas[i].lastHarm==dano.harmSequence,
                        "saída com perda real informa a causa; 1 HP preservado não inventa dano");
                    Verificar(local.vehicle < 0 && local.doorTime == 0 && local.doorCar == -1 &&
                        local.revision == revisao[i] + 1 && local.revision == host.revision &&
                        local.health == (antes[i] - CostaDanoVeicular.DanoAoEvacuar(antes[i])) && local.health == host.health &&
                        local.health>=1&&
                        (local.pos - host.pos).sqrMagnitude < .001f,
                        $"perfil {i}: banco {local.vehicle}, porta {local.doorTime}/{local.doorCar}, " +
                        $"revisão {local.revision}/{host.revision} antes {revisao[i]}, vida {local.health}/{host.health} " +
                        $"antes {antes[i]}, diferença de posição {(local.pos-host.pos).magnitude:F3}m");
                }
            }
            finally { CostaParkour.EspacoDoEnsaio = null; }
        }
    }
}
