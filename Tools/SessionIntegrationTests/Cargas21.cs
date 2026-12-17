using System;
using System.IO;
using UnityEngine;
using FaseCarga = CostaLivre.CostaCargas21.Fase;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarCarga21Solo()
        {
            const int utilitario = global::CostaLivre.CostaVehicle.DunaIndex;
            var pasta = Directory.CreateTempSubdirectory("cl2-carga21-");
            try
            {
                var caminho = Path.Combine(pasta.FullName, "trabalho.json");
                var disco = new CostaArquivoTransacional(caminho);
                disco.Ler(b => b);
                bool bloqueado = true;
                var livro = new CostaLedger(caminho, bytes => !bloqueado && disco.Gravar(bytes));
                var conta = livro.Get("motorista21");
                int saldo = conta.personal, recebido = 0;
                foreach (int id in new[] {CostaCargas21.Frete, CostaCargas21.Guincho})
                {
                    var rota = CostaCargas21.Rotas[id];
                    var teste = new CostaCargas21.Contrato();
                    float agora = 0f;
                    Verificar(!teste.Iniciar(id,0,rota.Base,0,agora) &&
                        !teste.Iniciar(id,utilitario,rota.Base + Vector3.up*4f,0,agora) &&
                        !teste.Iniciar(id,utilitario,rota.Base,4,agora), "entrada com utilitário, térreo e parado");
                    Verificar(teste.Iniciar(id,utilitario,rota.Base,0,agora), "inicia profissão válida");
                    Verificar(!teste.Usar(utilitario,rota.Coleta,rota.Rumo,0,.05f) &&
                        !teste.Usar(utilitario,rota.Destino,rota.Rumo,0,.1f), "não pula trajeto ou etapa");
                    Vector3 pos = rota.Base;
                    void Ir(Vector3 novo, float velocidade = 10f)
                    {
                        Vector3 de = pos;
                        int n = Mathf.Max(1, Mathf.CeilToInt((novo - de).magnitude));
                        for (int i = 1; i <= n; ++i)
                        {
                            pos = Vector3.LerpUnclamped(de, novo, i/(float)n);
                            teste.Amostrar(utilitario,true,pos,rota.Rumo,velocidade,0f,agora+=.1f);
                        }
                    }
                    Ir(rota.Coleta);
                    Verificar(!teste.Usar(utilitario,pos,rota.Rumo,3f,agora) &&
                        !teste.Usar(utilitario,pos,rota.Rumo+60f,0,agora), "coleta exige pare e aponte corretamente");
                    Verificar(teste.Usar(utilitario,pos,rota.Rumo,0,agora), "aceita carga/reboque");
                    Ir(pos + Vector3.forward * 4f);
                    Verificar(teste.Estado == FaseCarga.Coleta, "sair da baia reinicia acoplamento");
                    Ir(rota.Coleta);
                    Verificar(teste.Usar(utilitario,pos,rota.Rumo,0,agora), "pode repetir acoplamento");
                    Ir(pos,0);
                    teste.Amostrar(utilitario,true,pos,rota.Rumo,0,0,agora+=4f);
                    Verificar(teste.Estado == FaseCarga.Transporte && !teste.Usar(utilitario,rota.Destino,rota.Rumo,0,agora),
                        "não entrega antes dos marcos");
                    foreach (Vector3 p in rota.Marcos) Ir(p, id == CostaCargas21.Guincho ? 16f : 10f);
                    Ir(rota.Destino, 10);
                    Verificar(teste.Estado == FaseCarga.Entrega && teste.Usar(utilitario,pos,rota.Rumo,0,agora),
                        "passa os dois marcos e confirma baia");
                    teste.Amostrar(utilitario,true,pos,rota.Rumo,0,0,agora+=3f);
                    bloqueado = true;
                    Verificar(teste.Pendente && !teste.Depositar(livro,conta) && conta.personal == saldo+recebido &&
                        !teste.Iniciar(id,utilitario,rota.Base,0,agora),"sem pagamento enquanto disco falha");
                    bloqueado = false;
                    Verificar(teste.Depositar(livro,conta) && !teste.Depositar(livro,conta), "pagamento único");
                    recebido += teste.Recompensa;
                    Verificar(id == CostaCargas21.Guincho ? teste.Recompensa < rota.Piso + rota.Bonus :
                        teste.Recompensa == rota.Piso + rota.Bonus, "carga intacta versus viagem acima do limite");
                }
                Verificar(new CostaLedger(caminho).Get(conta.key).personal == saldo+recebido, "salário persiste no banco");
                var rFrete = CostaCargas21.Rotas[CostaCargas21.Frete];
                var falha = new CostaCargas21.Contrato();
                Verificar(falha.Iniciar(0,utilitario,rFrete.Base,0,0), "reinicia serviço");
                falha.Amostrar(utilitario,true,rFrete.Destino,rFrete.Rumo,16,0,.1f);
                Verificar(falha.Motivo == CostaCargas21.Falha.Percurso && !falha.Pendente, "teleporte não paga");
                Verificar(falha.Iniciar(0,utilitario,rFrete.Base,0,1), "recomeça após perder carga");
                falha.Amostrar(utilitario,true,rFrete.Base,rFrete.Rumo,0,0,200f);
                Verificar(falha.Motivo == CostaCargas21.Falha.Tempo && !falha.Pendente, "prazo expirado não paga");
            }
            finally { pasta.Delete(true); }
        }

        private static void TestarCarga21NaSala(int id, RedeKcp rede = null)
        {
            using var l = new Laboratorio(2, transito: true, rede: rede);
            int utilitario = global::CostaLivre.CostaVehicle.SerraIndex;
            var cliente = l.salas[1];
            Peer piloto = l.Par(1);
            var rota = CostaCargas21.Rotas[id];
            var carro = l.Host.hostCars[utilitario];
            int saldo = piloto.Account.personal;
            l.Posicionar(1, rota.Base);
            cliente.Request("c21_entrar", id);
            for (int i=0;i<18;i++) l.Passo();
            Verificar(piloto.Carga21 == null && cliente.Carga21Disponivel, "pedestre não registra contrato");

            carro.pos = rota.Base;
            carro.yaw = rota.Rumo;
            l.Posicionar(1, rota.Base + Vector3.left * 2f);
            cliente.Request("enter", utilitario);
            l.Esperar(() => cliente.Local.vehicle == utilitario && cliente.Local.doorTime == 0, "entra no utilitário");
            cliente.Request("c21_entrar", id);
            l.Esperar(() => cliente.Carga21Recebida is { f: (int)FaseCarga.Coleta } vista && vista.id == id,
                "requisito e contrato replicados pelo anfitrião");
            Verificar(l.salas[0].Carga21Recebida == null, "retrato de trabalho privado");

            // As amostras representam o estado já aceito pela física. O
            // comando, a etapa, o pagamento e a reconexão passam pela rede.
            void ManterHost(int i, Avatar avatar) { if (i == 1) avatar.revision = -1; }
            void Amostra(Vector3 pos, float velocidade)
            {
                carro.pos = piloto.Pose.pos = pos;
                carro.yaw = piloto.Pose.yaw = rota.Rumo;
                carro.speed = velocidade;
                l.Passo(.1f, ManterHost);
            }
            void Ir(Vector3 alvo)
            {
                Vector3 de = carro.pos;
                int n = Mathf.Max(1,Mathf.CeilToInt((alvo-de).magnitude));
                for (int i=1; i<=n; ++i) Amostra(Vector3.LerpUnclamped(de,alvo,i/(float)n),10);
                Amostra(alvo,0);
            }
            cliente.InteragirCarga21(id, (int)FaseCarga.Coleta);
            l.Passo(.35f,ManterHost);
            Verificar(piloto.Carga21.Estado == FaseCarga.Coleta, "coleta fora do ponto rejeitada");
            Ir(rota.Coleta);
            cliente.InteragirCarga21(id, (int)FaseCarga.Coleta);
            l.Esperar(() => piloto.Carga21.Estado == FaseCarga.Transporte, "carregamento parado",
                prepararPose: ManterHost);
            foreach (var marco in rota.Marcos) Ir(marco);
            Ir(rota.Destino);
            Verificar(piloto.Carga21.Estado == FaseCarga.Entrega, "trajeto válido");
            l.gravacoesRestantes = 0;
            cliente.InteragirCarga21(id, (int)FaseCarga.Entrega);
            l.Esperar(() => cliente.Carga21Recebida is { p: 1 } && l.errosDeDisco > 0,
                "falha de disco mantém pagamento pendente", prepararPose: ManterHost);
            Verificar(piloto.Account.personal == saldo, "não deposita antes do save");
            l.gravacoesRestantes = int.MaxValue;
            l.Esperar(() => cliente.Carga21Recebida is {p: 0, pay: > 0},
                "depósito confirmado pelo anfitrião", prepararPose: ManterHost);
            int final = saldo + rota.Piso + rota.Bonus;
            Verificar(piloto.Account.personal == final, "pagamento máximo quando não há avaria nem excesso");
            cliente.InteragirCarga21(id, (int)FaseCarga.Entrega);
            cliente.Request("c21_sair");
            l.Cair(1);
            l.Voltar(1);
            for (int i=0;i<12;i++) l.Passo();
            Verificar(new CostaLedger(l.caminho).Get(piloto.Account.key).personal == final &&
                l.Par(1).Carga21.Pago, "repetição e reconexão não pagam novamente");
        }
    }
}
