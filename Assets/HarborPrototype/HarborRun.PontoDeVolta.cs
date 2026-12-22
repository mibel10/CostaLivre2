using System;
using UnityEngine;
using UnityEngine.AI;
using static CostaLivre.CostaText;
using Volta = CostaLivre.CostaPontoDeVolta;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaLinhaDosAbrigos.Pedido pedidoDosAbrigos;
        private CostaLedger.Account contaDoPedidoDosAbrigos;
        private System.Action acaoDosAbrigos,acaoSugerirAbrigo;
        private string avisoDosAbrigos;
        private float avisoDosAbrigosAte;

        private bool ContextoDosAbrigosBase=>ContextoPontoDeVoltaBase&&Lazer22ContextoValido&&
            LazerExclusivoDisponivel()&&!crouching&&knockbackTimer<=0f&&suspendedCampaign==null&&
            cinematics?.Active!=true&&!worldLoadFailed;
        private bool ContextoDosAbrigos=>overlay==FieldOverlay.Map&&ContextoDosAbrigosBase;

        private string DicaLinhaDosAbrigos(Vector3 ponto)
        {
            if(overlay!=FieldOverlay.None||!ContextoDosAbrigosBase||IndiceDoAbrigo(ponto,2.1f)<0)return "";
            return textoConducao.Acao(NomeDoAtalho(10,"Map","Mapa"),
                L("Coastal shuttle · Between visited shelters","Linha da Costa · Entre abrigos visitados"));
        }
        private int IndiceDoAbrigo(Vector3 ponto,float raio)
        {
            var abrigos=CostaCity.MarcosRemakeLigacoes;
            for(int i=0;i<abrigos.Length;i++)
            {
                if(!CostaLinhaDosAbrigos.TerminalValido(i))continue;
                Vector3 d=ponto-abrigos[i].Ponto;
                if(CostaLinhaDosAbrigos.Perto(d.x,d.y,d.z,raio))return i;
            }
            return -1;
        }

        private bool EscolhaDosAbrigos(bool temObjetivo,out int origem,out int destino)
        {
            origem=destino=-1;
            if(!ContextoDosAbrigos||cityMap==null||temObjetivo||cityMap.Waypoint is not Vector3 alvo)return false;
            origem=IndiceDoAbrigo(player.transform.position,2.1f);
            if(origem<0)return false;
            destino=IndiceDoAbrigo(alvo,.25f);
            return CostaLinhaDosAbrigos.PodeOferecer(true,origem,destino,
                destino>=0&&cityMap.MarcoVisitado(CostaCity.MarcosRemakeLigacoes[destino].Ponto),temObjetivo);
        }

        private int SugerirTerminalDosAbrigos()
        {
            if(!ContextoDosAbrigos||cityMap==null||cityMap.Waypoint.HasValue)return -1;
            int origem=IndiceDoAbrigo(player.transform.position,2.1f);
            if(origem<0)return -1;
            var terminais=CostaCity.MarcosRemakeLigacoes;
            float minimo=float.PositiveInfinity;
            int melhor=-1;
            for(int i=0;i<terminais.Length;i++)
            {
                if(i==origem||!CostaLinhaDosAbrigos.TerminalValido(i)||!cityMap.MarcoVisitado(terminais[i].Ponto))continue;
                float d=(terminais[i].Ponto-terminais[origem].Ponto).sqrMagnitude;
                if(d<minimo){minimo=d;melhor=i;}
            }
            return melhor;
        }

        private void MarcarTerminalSugerido()
        {
            var rota=RotaVisualDaPartida(null);
            if(rota.Obrigatorio.HasValue||rota.Missao.HasValue)return;
            int escolhido=SugerirTerminalDosAbrigos();
            if(escolhido<0)return;
            var destino=CostaCity.MarcosRemakeLigacoes[escolhido];
            if(cityMap.Marcar(destino.Ponto,L(destino.Ingles,destino.Nome)))
            {
                avisoDosAbrigos=L("Shelter selected. Confirm shuttle to travel.","Abrigo marcado. Confirme o transporte para ir.");
                avisoDosAbrigosAte=Time.unscaledTime+3f;
            }
        }

        private (Action acao,bool confirmar,string aviso,bool sugerir) ControlesDosAbrigos(bool objetivo)
        {
            if(!EscolhaDosAbrigos(objetivo,out int origem,out int destino))
            {
                LimparPedidoDosAbrigos();
                if(!objetivo&&SugerirTerminalDosAbrigos()>=0)
                    return (acaoSugerirAbrigo??=MarcarTerminalSugerido,false,
                        L("Choose another visited shelter.","Escolha outro abrigo visitado."),true);
                return default;
            }
            bool confirma=ReferenceEquals(contaDoPedidoDosAbrigos,jobs.Account)&&
                pedidoDosAbrigos.Confirmando(origem,destino,CostaSlots.Atual,Time.unscaledTimeAsDouble);
            if(pedidoDosAbrigos.Armado&&!confirma)LimparPedidoDosAbrigos();
            return (acaoDosAbrigos??=UsarLinhaDosAbrigos,confirma,
                Time.unscaledTime<avisoDosAbrigosAte?avisoDosAbrigos:confirma?
                L("Confirm the free shuttle to the marked shelter.","Confirme o transporte grátis ao abrigo."):null,false);
        }

        private void LimparPedidoDosAbrigos()
        {
            pedidoDosAbrigos.Limpar();
            contaDoPedidoDosAbrigos=null;
            avisoDosAbrigos=null;
            avisoDosAbrigosAte=0f;
        }

        private void UsarLinhaDosAbrigos()
        {
            var rota=RotaVisualDaPartida(null);
            if(!EscolhaDosAbrigos(rota.Obrigatorio.HasValue||rota.Missao.HasValue,out int origem,out int destino))
            {LimparPedidoDosAbrigos();return;}
            if(!ReferenceEquals(contaDoPedidoDosAbrigos,jobs.Account))pedidoDosAbrigos.Limpar();
            contaDoPedidoDosAbrigos=jobs.Account;
            if(!pedidoDosAbrigos.Pressionar(origem,destino,CostaSlots.Atual,Time.unscaledTimeAsDouble,Time.frameCount))return;
            if(!EscolhaDosAbrigos(false,out int origemConfirmada,out int destinoConfirmado)||
                origemConfirmada!=origem||destinoConfirmado!=destino)
            {LimparPedidoDosAbrigos();return;}
            Vector3 partida=player.transform.position;
            if(!AmostrarPisoDaVolta(partida,out _)||!TemPisoDeRetomada(partida,out var pisoDePartida)||
                pisoDePartida.collider.attachedRigidbody!=null)
            {
                avisoDosAbrigos=L("Use the shelter walkway.","Use a calçada do abrigo.");
                avisoDosAbrigosAte=Time.unscaledTime+3f;
                return;
            }
            Vector3 alvo=CostaCity.MarcosRemakeLigacoes[destino].Ponto;
            Vector3 chao=default;
            bool chegou=false;
            // Três pontos no passeio, nunca na faixa de carros. O destino
            // tem de ter piso estático, navmesh e espaço livre de pessoas/veículos.
            for(int i=0;i<5;i++)
            {
                Vector3 pos=alvo+Vector3.forward*(i==0?0f:i%2==0?i*.45f:-((i+1)/2)*.9f);
                if(!NavMesh.SamplePosition(pos,out var navegavel,.65f,NavMesh.AllAreas)||
                    !CostaLinhaDosAbrigos.Perto(navegavel.position.x-pos.x,navegavel.position.y-pos.y,
                        navegavel.position.z-pos.z,.65f)||
                    !TemPisoDeRetomada(navegavel.position+Vector3.up*.25f,out var piso)||
                    piso.collider.attachedRigidbody!=null||Mathf.Abs(piso.point.y-alvo.y)>.65f||
                    !TemEspacoDeRetomada(piso.point+Vector3.up*.05f))continue;
                chao=piso.point+Vector3.up*.05f;
                chegou=true;break;
            }
            if(!chegou)
            {
                avisoDosAbrigos=L("Shelter busy. Try again.","Abrigo ocupado. Tente novamente.");
                avisoDosAbrigosAte=Time.unscaledTime+3f;
                return;
            }
            player.enabled=false;
            player.transform.position=chao;
            player.enabled=true;
            Physics.SyncTransforms();
            ResetFootMotion();ClearFootInput();grounded=true;verticalSpeed=-2.3f;
            airbornePeak=chao.y;
            playerBody.Animate(HarborCharacter.Motion.Idle,snap:true);
            cityMap.ClearWaypoint();
            LimparPedidoDosAbrigos();
            CloseOverlay();PositionCamera(false,true);
            var marco=CostaCity.MarcosRemakeLigacoes[destino];
            transitions.Begin(L("Coastal line · "+marco.Ingles,"Linha da Costa · "+marco.Nome),1.45f,.8f);
        }

        private Vector3? pontoDeVolta;
        private CostaLedger.Account contaDoPontoDeVolta;
        private int slotDoPontoDeVolta;
        private float verAvisoDeVoltaAte;
        private string avisoDoPontoDeVolta;
        private NavMeshPath caminhoDoPontoDeVolta;
        private Action guardarPontoDeVolta, usarPontoDeVolta, apagarPontoDeVolta;

        private bool DonoDoPontoDeVolta => IsSinglePlayer && CampanhaPrincipalPausada && secondPlayer == null &&
            !trocandoSlot && contaDoPontoDeVolta != null && ReferenceEquals(contaDoPontoDeVolta,jobs?.Account) &&
            slotDoPontoDeVolta == CostaSlots.Atual;

        private bool ContextoPontoDeVolta=>overlay==FieldOverlay.Map&&ContextoPontoDeVoltaBase;
        private bool ContextoPontoDeVoltaBase => worldReady && enteredRun && IsSinglePlayer && CampanhaPrincipalPausada &&
            secondPlayer == null && !inMenu && !photoActive && !worldLoading &&
            !worldLoadFailed && !trocandoSlot && !aplicativoSuspenso && !pausedForFocus && !CenaLocalIsolada &&
            !pursuit && wantedLevel == 0 && !AberturaAtiva && !UsandoPlanoSolo && !deathScreen.BlocksGameplay &&
            jobs?.Account != null && !jobs.InProgress && !encounter.Active && !harborJob && !linha02.Ativa && !FreteAtivo && !chamado.Ativo &&
            !RachaEmCurso && !TemProfissaoAtiva && CurrentBag.Count == 0 && !EventoSantaLuzAtivo && !BecoAtivo &&
            !CheckpointDaProva.HasValue && !CheckpointDaTemporada.HasValue && !MissaoCriada23Ativa &&
            !CorridaCriada23Ativa && car == null && grounded && !Sliding && rollClock <= 0f && !ParkourActive &&
            CurrentSeat < 0 && CurrentLift < 0 && !vehicleMotion.Active && !EstouNaLancha && !Mergulhando &&
            !sentadoNoLargo && !petecaDosOficios.Ativa && jobs?.Account != null;

        private (Action guardar,Action voltar,Action apagar,Vector3? salvo,string aviso) ControlesPontoDeVolta(bool temObjetivo)
        {
            if (!ContextoPontoDeVolta || temObjetivo) return default;
            bool proprio = pontoDeVolta.HasValue && DonoDoPontoDeVolta;
            return (guardarPontoDeVolta ??= SalvarPontoDaVolta,
                proprio ? usarPontoDeVolta ??= MarcarPontoDaVolta : null,
                proprio ? apagarPontoDeVolta ??= ApagarPontoDaVolta : null,
                proprio ? pontoDeVolta : null,
                Time.unscaledTime < verAvisoDeVoltaAte ? avisoDoPontoDeVolta : null);
        }

        private void ApagarPontoDaVolta()
        {
            if (!ContextoPontoDeVolta || !DonoDoPontoDeVolta || !pontoDeVolta.HasValue) return;
            LimparPontoDeVolta();
            AvisoDoPonto(L("Saved spot removed.", "Ponto salvo apagado."));
        }

        private static bool AmostrarPisoDaVolta(Vector3 p,out Vector3 q)
        {
            q = default;
            if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z) ||
                !NavMesh.SamplePosition(p,out var hit,.80f,NavMesh.AllAreas)) return false;
            Vector3 d = hit.position - p;
            if (!Volta.MesmoPiso(d.x,d.y,d.z)) return false;
            q = hit.position;
            return true;
        }

        private void AvisoDoPonto(string message)
        {
            avisoDoPontoDeVolta = message;
            verAvisoDeVoltaAte = Time.unscaledTime + 4.2f;
        }

        private void SalvarPontoDaVolta()
        {
            if (!ContextoPontoDeVolta) return;
            if (!AmostrarPisoDaVolta(player.transform.position,out Vector3 ponto))
            {
                AvisoDoPonto(L("Stand on a walkable path to save a return point.",
                    "Fique num caminho a pé para guardar o ponto de volta."));
                return;
            }
            cityMap?.LimparGpsDoPontoDeVolta();
            pontoDeVolta = ponto;
            contaDoPontoDeVolta = jobs.Account;
            slotDoPontoDeVolta = CostaSlots.Atual;
            AvisoDoPonto(L("Return point saved for this session.","Ponto de volta guardado nesta sessão."));
        }

        private void MarcarPontoDaVolta()
        {
            if (!ContextoPontoDeVolta || !DonoDoPontoDeVolta || cityMap == null || pontoDeVolta is not Vector3 destino) return;
            bool outroGps = cityMap.Waypoint.HasValue && !cityMap.GpsDoPontoDeVolta;
            if (!Volta.PodeTrazerGps(true, outroGps, RotaVisualDaPartida(null).Obrigatorio.HasValue))
            {
                AvisoDoPonto(L("Clear your current marker first.","Limpe o marcador atual primeiro."));
                return;
            }
            Vector3 d = destino - player.transform.position;
            if (Volta.JaChegou(d.x,d.y,d.z))
            {
                AvisoDoPonto(L("You're already at your return point.","Você já está no ponto de volta."));
                return;
            }
            caminhoDoPontoDeVolta ??= new NavMeshPath();
            if (!AmostrarPisoDaVolta(player.transform.position,out Vector3 origem) ||
                !AmostrarPisoDaVolta(destino,out Vector3 fim) ||
                !NavMesh.CalculatePath(origem,fim,NavMesh.AllAreas,caminhoDoPontoDeVolta) ||
                caminhoDoPontoDeVolta.status != NavMeshPathStatus.PathComplete)
            {
                AvisoDoPonto(L("No walking route from here.","Não há caminho a pé daqui."));
                return;
            }
            cityMap.MarcarPontoDeVolta(fim);
            AvisoDoPonto(L("Walking route to your return point.","Caminho a pé até o seu ponto de volta."));
        }

        private void LimparPontoDeVolta()
        {
            if (pontoDeVolta.HasValue) cityMap?.LimparGpsDoPontoDeVolta();
            pontoDeVolta = null;
            contaDoPontoDeVolta = null;
            avisoDoPontoDeVolta = null;
        }
    }
}
