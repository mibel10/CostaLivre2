using UnityEngine;
using static CostaLivre.CostaText;
using Fase = CostaLivre.CostaCargas21.Fase;
using Falha = CostaLivre.CostaCargas21.Falha;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaCargas21.Contrato carga21Solo = new();
        private readonly CostaCargas21.Vista quadroCarga21 = new() { id = -1 };
        private CostaLedger.Account contaCarga21;
        private CostaLedger livroCarga21;
        private float proximoDepositoCarga21;
        private CostaVehicle rebocado21;
        private Transform caixasCarga21, dolly21;
        private CostaWorldBeacon balizaCarga21;
        private int faseDaCarga21, tipoDaCarga21 = -1, ultimoDepositoCarga21;
        private float inicioDoAcoplamento21;
        private Vector3 origemDoReboque21;
        private string ultimaLinhaCarga21 = "";
        private (int, int, int, int, int, bool) chaveCarga21;

        private CostaCargas21.Vista VistaCarga21 => session?.Online == true ? session.Carga21Recebida :
            contaCarga21 == jobs?.Account && quadroCarga21.id >= 0 ? quadroCarga21 : null;
        private bool Carga21Ativa => VistaCarga21?.Ativa == true;
        private Vector3? ObjetivoCarga21 => CostaCargas21.Objetivo(VistaCarga21);
        private static Vector3 PontoEntradaCarga21(int contrato) =>
            CostaCargas21.Valida(contrato) ? CostaCargas21.Rotas[contrato].Base : default;

        private bool AmbienteDeCarga21 => session != null && (session.Online ? session.Carga21Disponivel &&
            !session.UsesChaosRounds : CampanhaPrincipalPausada && !AberturaAtiva && !FreteAtivo &&
            !harborJob && !tutorialDaBalsaAtivo && !UsandoPlanoSolo) && !deathScreen.BlocksGameplay;
        private bool PilotoCarga21(out int id)
        {
            id = -1;
            if (!AmbienteDeCarga21 || !CanUseDrivingControls || IsPolice || vehicleMotion.Active ||
                car.Wrecked || car.FuelBurning || car.AcrobaciaPendente || RachaEmCurso ||
                CheckpointDaTemporada != null || CheckpointDaProva != null || sideJobs?.Active == true || chamado.Ativo)
                return false;
            id = session.Online ? session.Local?.vehicle ?? -1 :
                car == cars[CostaVehicle.DunaIndex] ? CostaVehicle.DunaIndex :
                car == cars[CostaVehicle.SerraIndex] ? CostaVehicle.SerraIndex :
                System.Array.IndexOf(cars, car);
            return CostaCargas21.VeiculoDeCarga(id, session.Online);
        }

        // Também usada pelo catálogo profissional: se não estiver no guichê,
        // somente orientar pelo mapa, sem iniciar ou teleportar o jogador.
        private bool OfertaCarga21(int contrato) => CostaCargas21.Valida(contrato) && !Carga21Ativa &&
            VistaCarga21?.p != 1 && !Servico21Ativo && PilotoCarga21(out int id) &&
            CostaCargas21.VeiculoDoContrato(contrato, id, session.Online) && Mathf.Abs(car.SignedSpeed) <= .85f &&
            CostaCargas21.Perto(car.Root.position, PontoEntradaCarga21(contrato), CostaCargas21.RaioDaBase);

        private bool InicioCarga21(int contrato)
        {
            if (!OfertaCarga21(contrato) || !PilotoCarga21(out int id)) return false;
            if (session.Online)
                session.Request("c21_entrar", contrato);
            else
            {
                if (!carga21Solo.Iniciar(contrato, id, car.Root.position, car.SignedSpeed, Time.time)) return false;
                contaCarga21 = jobs.Account;
                livroCarga21 = jobs.Ledger;
                carga21Solo.Preencher(quadroCarga21, Time.time);
            }
            cityMap.ClearWaypoint();
            return true;
        }

        private void CancelarCarga21()
        {
            if (session?.Online == true) session.Request("c21_sair");
            else
            {
                carga21Solo.Cancelar();
                carga21Solo.Preencher(quadroCarga21, Time.time);
            }
        }

        private int BaseDeCarga21(Vector3 pos)
        {
            for (int i = 0; i < CostaCargas21.Rotas.Length; i++)
                if (CostaCargas21.Perto(pos, PontoEntradaCarga21(i), CostaCargas21.RaioDaBase)) return i;
            return -1;
        }

        private bool UsarCarga21()
        {
            if (!AmbienteDeCarga21 || !CanUseDrivingControls) return false;
            var vista = VistaCarga21;
            if (vista?.Ativa == true && CostaCargas21.Valida(vista.id))
            {
                int naBase = BaseDeCarga21(car.Root.position);
                if (naBase == vista.id)
                {
                    CancelarCarga21();
                    return true;
                }
                if (!PilotoCarga21(out int id) || !PertoDaParadaDeCarga21(vista)) return false;
                var rota = CostaCargas21.Rotas[vista.id];
                var alvo = vista.f == (int)Fase.Coleta ? rota.Coleta : rota.Destino;
                if (!CostaCargas21.Parada(car.Root.position, car.Root.eulerAngles.y, car.SignedSpeed, alvo, rota.Rumo))
                {
                    ShowWorldNotice(L("Stop on the shoulder facing traffic flow.", "Pare no acostamento no sentido do trânsito."));
                    return true;
                }
                if (session.Online) session.InteragirCarga21(vista.id, vista.f);
                else carga21Solo.Usar(id, car.Root.position, car.Root.eulerAngles.y, car.SignedSpeed, Time.time);
                return true;
            }
            int perto = BaseDeCarga21(car.Root.position);
            if (perto < 0 || VistaCarga21?.p == 1) return false;
            if (!InicioCarga21(perto))
                ShowWorldNotice(L("Stop in a work vehicle or utility SUV, without another active job.",
                    "Pare no veículo de serviço ou num utilitário, sem outro serviço ativo."));
            return true;
        }

        private bool PertoDaParadaDeCarga21(CostaCargas21.Vista vista)
        {
            if (vista.f is not ((int)Fase.Coleta or (int)Fase.Entrega)) return false;
            var rota = CostaCargas21.Rotas[vista.id];
            return CostaCargas21.Perto(car.Root.position, vista.f == (int)Fase.Coleta ? rota.Coleta : rota.Destino, 4.55f);
        }

        private string PromptCarga21(string use)
        {
            if (!AmbienteDeCarga21 || !CanUseDrivingControls) return "";
            var vista = VistaCarga21;
            int perto = BaseDeCarga21(car.Root.position);
            if (vista?.Ativa == true && CostaCargas21.Valida(vista.id))
            {
                if (perto == vista.id)
                    return textoConducao.Acao(use, L("Cancel contract", "Cancelar contrato"));
                if (!PertoDaParadaDeCarga21(vista)) return "";
                string acao = vista.f == (int)Fase.Entrega ? L("Deliver", "Entregar") :
                    vista.id == CostaCargas21.Guincho ? L("Attach vehicle", "Acoplar veículo") : L("Load cargo", "Carregar volume");
                return textoConducao.Acao(use, acao);
            }
            return perto >= 0 && vista?.p != 1 ? textoConducao.Acao(use, CostaCargas21.Nome(perto)) : "";
        }

        private string StatusCarga21()
        {
            var vista = VistaCarga21;
            if (vista?.Ativa != true || !CostaCargas21.Valida(vista.id)) return "";
            var chave = (vista.id, vista.f, vista.g, vista.s, vista.q, Portuguese);
            if (chaveCarga21 == chave) return ultimaLinhaCarga21;
            chaveCarga21 = chave;
            bool tow = vista.id == CostaCargas21.Guincho;
            var rota = CostaCargas21.Rotas[vista.id];
            int segundos = Mathf.Max(0, vista.s);
            string tempo = segundos <= 15 ? $"! {segundos}s" :
                segundos < 60 ? $"{segundos}s" : $"{segundos / 60}:{segundos % 60:00}";
            int marcos = rota.Marcos.Length;
            int marco = marcos > 0 ? Mathf.Clamp(vista.g, 0, marcos - 1) + 1 : 0;
            string instrucao = (Fase)vista.f switch
            {
                Fase.Coleta => tow ? L("Reach the disabled car", "Vá ao carro avariado") : L("Reach the pickup bay", "Vá ao ponto de carga"),
                Fase.Preparar => tow ? L("Stop for coupling", "Pare para acoplar") : L("Stop for loading", "Pare para carregar"),
                Fase.Transporte => marcos > 0 ? L($"Gate {marco}/{marcos}", $"Ponto {marco}/{marcos}") :
                    L("Follow the route", "Siga a rota"),
                Fase.Entrega => L("Stop in the delivery bay", "Pare na baia de entrega"),
                _ => L("Stay stopped: inspecting", "Fique parado: conferindo")
            };
            if (vista.f != (int)Fase.Transporte)
                return ultimaLinhaCarga21 = $"{tempo} · {instrucao}";

            int limite = Mathf.RoundToInt(rota.LimiteVelocidade * 3.6f);
            int integridade = Mathf.Clamp(vista.q, 0, 100);
            return ultimaLinhaCarga21 = L($"{tempo} · {instrucao} · Cargo {integridade}% · Limit {limite} km/h",
                $"{tempo} · {instrucao} · Carga {integridade}% · Lim. {limite} km/h");
        }

        private void AtualizarCarga21()
        {
            if (session?.Online != true && contaCarga21 != null)
            {
                if (carga21Solo.Ativo)
                {
                    int id = -1;
                    bool valido = contaCarga21 == jobs.Account && PilotoCarga21(out id);
                    var dano = valido ? car.Damage : default;
                    carga21Solo.Amostrar(id, valido, valido ? car.Root.position : default,
                        valido ? car.Root.eulerAngles.y : 0f, valido ? car.SignedSpeed : 0f, dano.x + dano.y, Time.time);
                }
                if (carga21Solo.Pendente && Time.unscaledTime >= proximoDepositoCarga21)
                {
                    proximoDepositoCarga21 = Time.unscaledTime + 2.5f;
                    carga21Solo.Depositar(livroCarga21, contaCarga21);
                }
                carga21Solo.Preencher(quadroCarga21, Time.time);
            }
            else if (session?.Online == true) carga21Solo.Cancelar();

            var vista = VistaCarga21;
            AtualizarAcessoriosCarga21(vista);
            if (vista == null) { tipoDaCarga21 = -1; return; }
            if (faseDaCarga21 == vista.f && tipoDaCarga21 == vista.id && ultimoDepositoCarga21 == vista.pay) return;
            faseDaCarga21 = vista.f; tipoDaCarga21 = vista.id; ultimoDepositoCarga21 = vista.pay;
            if (vista.f == (int)Fase.Concluido)
            {
                ShowWorldNotice(vista.p != 0 ? L("Contract complete · Saving payroll…", "Contrato concluído · Gravando o pagamento…") :
                    L($"Contract complete · +${vista.pay} in bank", $"Contrato concluído · +${vista.pay} no banco"));
                if (vista.pay > 0) effects.Play(CostaEffects.Cue.Reward);
            }
            else if (vista.f == (int)Fase.Falhou)
                ShowWorldNotice((Falha)vista.m switch
                {
                    Falha.Tempo => L("Contract time expired", "Tempo do contrato esgotado"),
                    Falha.Veiculo => L("Contract ended · Vehicle or driver lost", "Contrato encerrado · Veículo ou motorista perdido"),
                    Falha.Carga => L("Cargo integrity lost", "Carga danificada demais"),
                    Falha.Percurso => L("Contract ended · route interrupted", "Contrato encerrado · trajeto interrompido"),
                    _ => L("Contract cancelled", "Contrato cancelado")
                });
        }

        private void MontarPostosCarga21()
        {
            for (int i = 0; i < CostaCargas21.Rotas.Length; ++i)
            {
                var r = CostaCargas21.Rotas[i];
                var tom = i == CostaCargas21.Guincho ? HarborBlockout.Mint : HarborBlockout.Amber;
                float lado = i == CostaCargas21.Guincho ? -1f : 1f;
                foreach (var ponto in new[] {r.Base, r.Coleta, r.Destino})
                {
                    // Pintura e sinal sem colisores nem luzes dinâmicas.
                    for (int ladoPintura = -1; ladoPintura <= 1; ladoPintura += 2)
                        harbor.Part(transform, PrimitiveType.Cube, "Faixa da baia de serviço",
                            ponto + new Vector3(ladoPintura * 1.20f, .017f, 0),
                            new(.09f,.015f,5.8f), tom);
                    var suporte = ponto + new Vector3(3.44f * lado, 1.08f, 0);
                    harbor.Part(transform, PrimitiveType.Cube, "Posto de contrato", suporte, new(.13f,2.16f,.14f), tom);
                    var placa = suporte + Vector3.up * 1.14f;
                    harbor.Part(transform, PrimitiveType.Cube, "Placa do contrato", placa, new(1.57f,.52f,.14f), new Color(.072f,.13f,.16f));
                    string nome = ponto == r.Base ? i == CostaCargas21.Guincho ? "GUINCHO" : "FRETES" :
                        ponto == r.Coleta ? "COLETA" : "ENTREGA";
                    harbor.Sign(nome, placa + new Vector3(0,0,-.079f), .128f, tom);
                    harbor.Sign(nome, placa + new Vector3(0,0,.079f), .128f, tom, 180f);
                }
            }
        }

        private void AtualizarAcessoriosCarga21(CostaCargas21.Vista vista)
        {
            bool exibir = vista?.Ativa == true && CostaCargas21.Valida(vista.id);
            var ponto = exibir ? CostaCargas21.Objetivo(vista) : null;
            if (exibir && balizaCarga21 == null) balizaCarga21 = new CostaWorldBeacon(transform, HarborBlockout.Mint);
            balizaCarga21?.Set(ponto, 3.1f);
            balizaCarga21?.Update(Time.time);

            bool emTransporte = exibir && vista.f is >= (int)Fase.Transporte and <= (int)Fase.Conferir && car != null;
            bool carga = emTransporte && vista.id == CostaCargas21.Frete;
            if (carga)
            {
                if (caixasCarga21 == null)
                {
                    caixasCarga21 = new GameObject("Carga leve da Rodovia Costeira").transform;
                    for (int i = 0; i < 2; ++i)
                    {
                        harbor.Part(caixasCarga21, PrimitiveType.Cube, "Caixote profissional", new((i * 2 - 1) * .34f,.25f,0),
                            new(.61f,.49f,1.05f), new Color(.52f,.35f,.17f));
                        harbor.Part(caixasCarga21, PrimitiveType.Cube, "Cinta de retenção", new((i * 2 - 1) * .34f,.516f,0),
                            new(.60f,.038f,.12f), HarborBlockout.Amber);
                    }
                }
                if (caixasCarga21.parent != car.Root)
                {
                    caixasCarga21.SetParent(car.Root, false);
                    caixasCarga21.SetLocalPositionAndRotation(new(0, 1.70f, -.63f), Quaternion.identity);
                }
            }
            if (caixasCarga21 != null && caixasCarga21.gameObject.activeSelf != carga) caixasCarga21.gameObject.SetActive(carga);

            bool guincho = exibir && vista.id == CostaCargas21.Guincho;
            if (!guincho)
            {
                if (rebocado21 != null) rebocado21.Root.gameObject.SetActive(false);
                if (dolly21 != null) dolly21.gameObject.SetActive(false);
                return;
            }
            var r = CostaCargas21.Rotas[vista.id];
            var estacionado = r.Coleta + Vector3.forward * 5.75f;
            if (rebocado21 == null)
            {
                rebocado21 = new CostaVehicle(harbor, transform, estacionado, r.Rumo,
                    new Color(.44f,.58f,.67f), style: CostaVehicle.Style.Compact, traffic: true, preview: true);
                rebocado21.Root.name = "Rebocado · contrato rodoviário";
                dolly21 = new GameObject("Carretinha de guincho").transform;
                dolly21.SetParent(transform, false);
                harbor.Part(dolly21, PrimitiveType.Cube, "Base do eixo", Vector3.up * .29f, new(1.86f,.18f,.56f),
                    new Color(.20f,.24f,.26f), finish: HarborBlockout.Finish.Metal);
                for (int i = -1; i <= 1; i += 2)
                {
                    var roda = harbor.Part(dolly21, PrimitiveType.Cylinder, "Roda de reboque", new(i*.98f,.29f,0),
                        new(.62f,.16f,.62f), new Color(.08f,.09f,.11f)).transform;
                    roda.localRotation = Quaternion.Euler(0,0,90f);
                    var haste = harbor.Part(dolly21, PrimitiveType.Cube, "Barra do triângulo", new(i*.30f,.35f,1.32f),
                        new(.085f,.11f,2.7f), HarborBlockout.Amber).transform;
                    haste.localRotation = Quaternion.Euler(0,-i*13f,0);
                }
            }
            if (!rebocado21.Root.gameObject.activeSelf)
            {
                rebocado21.Root.SetPositionAndRotation(estacionado, Quaternion.Euler(0,r.Rumo,0));
                rebocado21.Root.gameObject.SetActive(true);
            }
            bool acoplando = vista.f == (int)Fase.Preparar && car != null;
            if (!emTransporte && !acoplando && (tipoDaCarga21 != vista.id || faseDaCarga21 != vista.f))
                rebocado21.Root.SetPositionAndRotation(estacionado, Quaternion.Euler(0,r.Rumo,0));
            if (acoplando && (tipoDaCarga21 != vista.id || faseDaCarga21 != vista.f))
            {
                inicioDoAcoplamento21 = Time.time;
                origemDoReboque21 = rebocado21.Root.position;
            }
            if (dolly21.gameObject.activeSelf != (emTransporte || acoplando))
                dolly21.gameObject.SetActive(emTransporte || acoplando);
            if (!emTransporte && !acoplando) return;

            Transform piloto = car.Root;
            Vector3 reboque = piloto.position - piloto.forward * 5.6f + Vector3.up * .13f;
            float suavizar = acoplando ? Mathf.SmoothStep(0f, 1f, (Time.time - inicioDoAcoplamento21) / 3.15f) : 1f;
            if (acoplando) reboque = Vector3.Lerp(origemDoReboque21, reboque, suavizar);
            rebocado21.ApplyNetwork(reboque, piloto.eulerAngles.y, acoplando ? 0f : car.SignedSpeed, snap: false);
            dolly21.SetPositionAndRotation(rebocado21.Root.position + rebocado21.Root.forward * 1.62f,
                rebocado21.Root.rotation);
        }

        private void LiberarCarga21() => balizaCarga21?.Dispose();
    }
}
