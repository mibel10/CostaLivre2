using UnityEngine;
using static CostaLivre.CostaText;
using Circuito = CostaLivre.CostaCircuitoDoMorro31;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Circuito circuitoDoMorro31;
        private CostaCronometroDoMorro cronometroDoMorro31;
        private CostaLedger.Account contaDoCronometro31;
        private int slotDoCronometro31=-1;

        private bool DonoDoCronometro31=>ReferenceEquals(contaDoCronometro31,jobs?.Account)&&
            contaDoCronometro31!=null&&slotDoCronometro31==CostaSlots.Atual;
        private void PrepararCronometro31()
        {
            if(DonoDoCronometro31)return;
            cronometroDoMorro31=default;
            contaDoCronometro31=jobs?.Account;slotDoCronometro31=CostaSlots.Atual;
        }


        private Vector3? AlvoDoCircuito31 => circuitoDoMorro31.Ativo ? MarcoDoCircuito31(circuitoDoMorro31.Proximo) : null;

        private static Vector3 MarcoDoCircuito31(int indice)
        {
            var p = Circuito.Ponto(indice);
            return new Vector3(p.x, p.y, p.z);
        }

        private static string NomeMarcoCircuito31(int indice) => indice switch
        {
            1 => L("Square", "Praça"),
            2 => L("Maré Court", "Quadra da Maré"),
            _ => L("Upper terrace", "Patamar do Morro")
        };

        private static bool PertoMarcoCircuito31(int indice, Vector3 pos) =>
            Circuito.Perto(indice, pos.x, pos.y, pos.z);

        private bool PodeUsarCircuito31 => Lazer22Livre && LazerExclusivoDisponivel(LazerAtividade.Circuito) && !BecoAtivo && !EventoSantaLuzAtivo && !ceu22.Ativo && !boliche22.Ativo &&
            !AberturaAtiva && !pursuit && wantedLevel == 0 && car == null && grounded &&
            rollClock <= 0f && !Sliding;

        private void AtualizarCircuito31()
        {
            if (!circuitoDoMorro31.Ativo) return;
            // Abrir mapa ou pausa não perde carimbos; troca de contexto, sim.
            if (!DonoDoCronometro31 || !IsSinglePlayer || !CampanhaPrincipalPausada || CenaLocalIsolada ||
                !enteredRun || secondPlayer != null || deathScreen.BlocksGameplay ||
                trocandoSlot || worldLoadFailed || pursuit || wantedLevel > 0 ||
                car != null || TemProfissaoAtiva || RachaEmCurso || FreteAtivo ||
                harborJob || jobs.InProgress || encounter.Active || chamado.Ativo ||
                MissaoCriada23Ativa || CorridaCriada23Ativa || football != null ||
                ceu22.Ativo || boliche22.Ativo || minigames?.BlocksWorld == true ||
                CheckpointDaTemporada.HasValue || CheckpointDaProva.HasValue ||
                (player.transform.position - MarcoDoCircuito31(0)).sqrMagnitude > 105f * 105f)
            {
                circuitoDoMorro31.Cancelar();cronometroDoMorro31.Cancelar();
                ShowWorldNotice(L("Hill walk ended.", "Circuito do Morro encerrado."));
                return;
            }
            cronometroDoMorro31.Avancar(Time.unscaledDeltaTime,Lazer22Livre&&!photoActive&&Application.isFocused&&Time.timeScale>0f);
        }

        private bool UsarCircuito31()
        {
            if (!PodeUsarCircuito31) return false;
            if(circuitoDoMorro31.Ativo&&!DonoDoCronometro31){circuitoDoMorro31.Cancelar();cronometroDoMorro31.Cancelar();}
            PrepararCronometro31();
            Vector3 pos = player.transform.position;
            if (!PertoMarcoCircuito31(0, pos) &&
                (!circuitoDoMorro31.Ativo || !PertoMarcoCircuito31(circuitoDoMorro31.Proximo, pos)))
                return false;
            switch (circuitoDoMorro31.Usar(pos.x, pos.y, pos.z, GuardarCircuito31))
            {
                case Circuito.Resultado.Iniciou:
                    cronometroDoMorro31.Iniciar();
                    ShowWorldNotice(L("Hill walk started · Visit the square", "Circuito do Morro iniciado · Vá até a praça"));
                    return true;
                case Circuito.Resultado.Carimbou:
                {
                    int proxima = circuitoDoMorro31.Proximo;
                    string local = NomeMarcoCircuito31(proxima);
                    ShowWorldNotice(L($"Stamped {proxima - 1}/{Circuito.Total} · Next: {local}",
                        $"Carimbos {proxima - 1}/{Circuito.Total} · Próxima parada: {local}"));
                    return true;
                }
                case Circuito.Resultado.Cancelou:
                    cronometroDoMorro31.Cancelar();
                    ShowWorldNotice(L("Hill walk cancelled.", "Circuito do Morro cancelado."));
                    return true;
                case Circuito.Resultado.Concluiu:
                case Circuito.Resultado.FalhaAoSalvar:
                    // A confirmação já informa sucesso/falha e mantém o último carimbo ao falhar.
                    return true;
                default:
                    return false;
            }
        }

        private bool GuardarCircuito31()
        {
            if(circuitoDoMorro31.Ativo&&!DonoDoCronometro31)return false;
            bool registrar=DonoDoCronometro31&&cronometroDoMorro31.Registravel;
            string mensagem=L($"Hill walk completed · +${Circuito.Recompensa}", $"Circuito do Morro concluído · +${Circuito.Recompensa}");
            if(registrar)
            {
                string tempo=$"{cronometroDoMorro31.Tempo:0.0}s";
                mensagem+=cronometroDoMorro31.NovoRecorde?L($" · Best {tempo}",$" · Recorde {tempo}"):" · "+tempo;
            }
            if(!TryRewardWorldActivity(Circuito.Recompensa,mensagem))return false;
            if(registrar)cronometroDoMorro31.Confirmar();else cronometroDoMorro31.Cancelar();
            return true;
        }

        private string DicaCircuito31(Vector3 pos, string usar)
        {
            bool naSaida = PertoMarcoCircuito31(0, pos);
            if ((!naSaida && (!circuitoDoMorro31.Ativo || !PertoMarcoCircuito31(circuitoDoMorro31.Proximo, pos))) ||
                !PodeUsarCircuito31) return "";
            return textoConducao.Acao(usar, naSaida
                ? circuitoDoMorro31.Ativo ? L("Cancel hill walk", "Cancelar Circuito do Morro") : L("Start hill walk", "Iniciar Circuito do Morro")
                : L("Stamp stop", "Carimbar parada"));
        }

#if UNITY_STANDALONE_LINUX
        private void ValidarCircuito31NoPlayer()
        {
            var passeio = new Circuito();
            int saldo = jobs.Account.cash;
            for (int i = 0; i <= Circuito.Total; i++)
            {
                Vector3 marco = MarcoDoCircuito31(i);
                Verificar21(TemPisoDeRetomada(marco + Vector3.up * .36f, out var piso) &&
                    PertoMarcoCircuito31(i, piso.point), "Dia31: parada sem piso de interação: " + i);
                var resp = passeio.Usar(piso.point.x, piso.point.y, piso.point.z, GuardarCircuito31);
                Verificar21(resp == (i == 0 ? Circuito.Resultado.Iniciou :
                    i == Circuito.Total ? Circuito.Resultado.Concluiu : Circuito.Resultado.Carimbou),
                    "Dia31: parada fora de sequência ou não gravada: " + i);
            }

            Verificar21(!passeio.Ativo && jobs.Account.cash - saldo == Circuito.Recompensa,
                "Dia31: percurso não creditou exatamente uma recompensa");
            Debug.Log("COSTA_DIA31_RUNTIME_OK: piso das quatro paradas e crédito do Circuito do Morro.");
        }
#endif

        private string textoDoCircuito31;
        private int etapaDoCircuitoHud,segundoDoCircuitoHud;
        private bool idiomaDoCircuitoHud;
        private string StatusCircuito31()
        {
            int etapa=circuitoDoMorro31.Proximo;
            int segundo=DonoDoCronometro31&&cronometroDoMorro31.Marcando?(int)cronometroDoMorro31.Tempo:-1;
            if(textoDoCircuito31==null||etapaDoCircuitoHud!=etapa||segundoDoCircuitoHud!=segundo||idiomaDoCircuitoHud!=Portuguese)
            {
                etapaDoCircuitoHud=etapa;segundoDoCircuitoHud=segundo;idiomaDoCircuitoHud=Portuguese;
                string ponto=NomeMarcoCircuito31(etapa);
                textoDoCircuito31=L($"Hill walk · {etapa}/{Circuito.Total} · {ponto}",
                    $"Circuito do Morro · {etapa}/{Circuito.Total} · {ponto}");
                if(segundo>=0)textoDoCircuito31+=$" · {segundo/60}:{segundo%60:00}";
            }
            return textoDoCircuito31;
        }
    }
}
