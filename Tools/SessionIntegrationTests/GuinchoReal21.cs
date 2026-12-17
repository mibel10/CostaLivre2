using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarGuinchoReal21()
        {
            var fonte = new Vector3(-30, 0, 380);
            Verificar(!CostaGuinchoReal.Alinhar(fonte,0,6,fonte+Vector3.forward*6f,0,4,out _) &&
                !CostaGuinchoReal.Alinhar(fonte,0,6,fonte-Vector3.forward*5.65f+Vector3.right,0,4,out _) &&
                !CostaGuinchoReal.Alinhar(fonte,0,6,fonte-Vector3.forward*5.65f,180,4,out _), "somente atrás, centrado e no mesmo sentido");
            var inicio = fonte - Vector3.forward * 5.65f;
            Verificar(CostaGuinchoReal.Alinhar(fonte,0,6,inicio,0,4,out Vector3 encaixe) &&
                CostaGuinchoReal.Posicao(fonte,0,encaixe,inicio,out var projeto) &&
                (projeto-inicio).sqrMagnitude < .0001f, "acoplar preserva o centro real");
            Verificar(!CostaGuinchoReal.Posicao(fonte+Vector3.forward*18f,0,encaixe,inicio,out _) &&
                !CostaGuinchoReal.Posicao(fonte+Vector3.up*2f,0,encaixe,inicio,out _),
                "corrige por desengate, não teleporta alvo");
        }

        private static void TestarGuinchoRealNaSala(RedeKcp rede)
        {
            using var l = new Laboratorio(3, transito: true, rede: rede, profissoes: true);
            var operador = l.salas[1];
            var dono = l.salas[2];
            var intruso = l.salas[0];
            const int alvo = 0;
            int guincho = CostaGuinchoReal.SlotGuincho(true);
            var trator = l.Host.hostCars[guincho];
            var rebocado = l.Host.hostCars[alvo];
            var origem = new Vector3(-30, 0, 380);
            var antes = origem - Vector3.forward * 4.65f;
            trator.pos = origem;
            trator.yaw = 0;
            rebocado.pos = antes;
            rebocado.yaw = 0;
            var pDono = l.Par(2);
            var pOperador = l.Par(1);
            pDono.Account.ownedVehicles |= 1 << alvo;
            // Zero é comprado por padrão em algumas bancadas; neste ensaio o
            // direito precisa ser inequívoco antes de poder oferecer o engate.
            l.Par(0).Account.ownedVehicles &= ~(1 << alvo);
            pOperador.Account.ownedVehicles &= ~(1 << alvo);
            l.Posicionar(1,origem+Vector3.left*1.75f);
            operador.Request("enter",guincho);
            l.Esperar(() => operador.Local.vehicle == guincho && operador.Local.doorTime == 0, "entra no guincho real");
            l.Posicionar(2,antes+Vector3.right*2.9f);
            l.Posicionar(0,antes+Vector3.left*2.9f);
            Verificar(operador.GuinchoRealDisponivel, "anuncia oficina de guincho na frota estendida");

            void SegurarAutoridade(int i, Avatar a) { if (i == 1) a.revision = -1; }
            void Passos(int n) { for(int i=0;i<n;i++) l.Passo(.05f, SegurarAutoridade); }

            operador.PedirGuinchoReal(alvo);
            l.Esperar(() => dono.GuinchoRealRecebido is { f: 1, a: 1 },
                "aguarda autorização exclusiva", prepararPose: SegurarAutoridade);
            int token = dono.GuinchoRealRecebido.id;
            operador.ResponderGuinchoReal(token, true);
            intruso.ResponderGuinchoReal(token,true);
            Passos(28);
            Verificar(operador.GuinchoRealRecebido is {f: 1} && intruso.GuinchoRealRecebido == null &&
                rebocado.pos == antes, "não expõe convite e não aceita assinatura de terceiro ou do motorista");
            dono.ResponderGuinchoReal(token+1,true);
            Passos(18);
            Verificar(operador.GuinchoRealRecebido.f == 1, "token incorreto não autoriza");
            dono.ResponderGuinchoReal(token,true);
            l.Esperar(() => operador.GuinchoRealRecebido is {f: 2}, "dono assinou",
                prepararPose: SegurarAutoridade);
            intruso.Request("enter",alvo);
            Passos(14);
            Verificar(intruso.Local.vehicle == -1 && rebocado.driver == 0, "não há entrada em carro sendo rebocado");

            for(int i=1;i<=8;i++)
            {
                trator.pos = origem + Vector3.forward * (.5f*i);
                pOperador.Pose.pos = trator.pos;
                trator.speed = 8f;
                Passos(1);
            }
            var depois = antes + Vector3.forward * 4f;
            l.Esperar(() => intruso.CarRelevant(alvo) && (intruso.Cars[alvo].pos-depois).sqrMagnitude < .01f,
                "até outros clientes veem o veículo real movido", prepararPose: SegurarAutoridade);
            Verificar((rebocado.pos-depois).sqrMagnitude < .01f && rebocado.driver == 0,
                "mantém mesmo ID e carro vazio durante todo o reboque");

            // Colisão e deslocamentos fora de alcance interrompem sem teleportar.
            sceneVehiclesDoEnsaio(l)[alvo].TravarTrajetoGuincho = true;
            trator.pos += Vector3.forward * .5f;
            pOperador.Pose.pos = trator.pos;
            l.Esperar(() => operador.GuinchoRealRecebido == null, "engate solto ao ter obstáculo",
                prepararPose: SegurarAutoridade);
            Verificar(rebocado.pos == depois && rebocado.speed == 0f, "permanece no último ponto seguro");
            sceneVehiclesDoEnsaio(l)[alvo].TravarTrajetoGuincho = false;

            trator.pos = depois + Vector3.forward * 4.65f;
            trator.speed = 0;
            pOperador.Pose.pos = trator.pos;
            l.Posicionar(2,depois+Vector3.right*2.9f);
            // Requisição antes de revogar outro comprador: não seleciona arbitrariamente o título.
            l.Par(0).Account.ownedVehicles |= 1 << alvo;
            operador.PedirGuinchoReal(alvo);
            Passos(20);
            Verificar(dono.GuinchoRealRecebido == null && operador.GuinchoRealRecebido == null,
                "dupla titularidade do mesmo slot recusa reboque");
            l.Par(0).Account.ownedVehicles &= ~(1 << alvo);
            operador.PedirGuinchoReal(alvo);
            l.Esperar(() => dono.GuinchoRealRecebido is {f:1}, "novo pedido depois de resolver titularidade",
                prepararPose: SegurarAutoridade);
            dono.ResponderGuinchoReal(dono.GuinchoRealRecebido.id,false);
            l.Esperar(() => operador.GuinchoRealRecebido == null, "dono pode recusar explicitamente",
                prepararPose: SegurarAutoridade);
            Verificar(rebocado.pos == depois, "recusa não muda posição");
        }

        private static CostaVehicle[] sceneVehiclesDoEnsaio(Laboratorio l) => l.Host.sceneVehicles;
    }
}
