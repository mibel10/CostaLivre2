using UnityEngine;
using static CostaLivre.CostaText;
using Aceno = CostaLivre.CostaAcenoDaRua;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaNpcReactions pessoaSelecionadaParaAceno;
        private int idAcenoCandidato, geracaoAcenoCandidato, idAcenoAtivo, geracaoAcenoAtivo;
        private uint corpoAcenoAtivo, corpoAcenoCandidato;
        private float procurarAcenoDepoisDe, inicioDoAceno, proximoAceno;
        private int slotDoAceno, vidaAntesDoAceno;
        private CostaLedger.Account contaDoAceno;

        private bool ContextoAcenoDaRua => Lazer22Livre && grounded && !Sliding && !crouching &&
            rollClock <= 0f && knockbackTimer <= 0f && !inMenu && car == null && !photoActive &&
            !usandoJet && !pursuit && wantedLevel == 0 && !AberturaAtiva && !UsandoPlanoSolo &&
            !trocandoSlot && !worldLoadFailed && !sentadoNoLargo && !petecaDosOficios.Ativa &&
            arsenal?.Armed == false && jobs?.Account != null && groundVelocity.sqrMagnitude < .56f;

        private bool LinhaParaAceno(Vector3 pe,CostaNpcReactions pessoa)
        {
            if (pessoa == null || !pessoa.isActiveAndEnabled || !pessoa.Alive) return false;
            Vector3 destino = pessoa.transform.position;
            return !Physics.Linecast(pe + Vector3.up * 1.32f,destino + Vector3.up * 1.30f,out var hit,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                hit.collider == pessoa.Hitbox || hit.transform == pessoa.transform ||
                hit.transform.IsChildOf(pessoa.transform);
        }

        private CostaNpcReactions EscolherPessoaParaAceno(Vector3 p,bool confirmando)
        {
            if (livingWorld == null || !ContextoAcenoDaRua || idAcenoAtivo != 0 || Time.unscaledTime < proximoAceno)
                return null;
            Vector3 frente = playerModel.forward;
            if (!confirmando && Time.unscaledTime < procurarAcenoDepoisDe)
            {
                CostaNpcReactions anterior = pessoaSelecionadaParaAceno;
                if (anterior == null || !anterior.isActiveAndEnabled || !anterior.Alive ||
                    anterior.RevisaoDoCorpo != corpoAcenoCandidato) return null;
                Vector3 d = anterior.transform.position-p;
                return float.IsFinite(Aceno.DistanciaElegivel(d.x,d.y,d.z,frente.x,frente.z)) ? anterior : null;
            }
            procurarAcenoDepoisDe = Time.unscaledTime + .22f;
            pessoaSelecionadaParaAceno = livingWorld.AlvoCalmoParaAceno(p, frente, out idAcenoCandidato, out geracaoAcenoCandidato);
            if (!LinhaParaAceno(p,pessoaSelecionadaParaAceno)) pessoaSelecionadaParaAceno = null;
            corpoAcenoCandidato = pessoaSelecionadaParaAceno != null ? pessoaSelecionadaParaAceno.RevisaoDoCorpo : 0;
            return pessoaSelecionadaParaAceno;
        }

        private string DicaAcenoDaRua(Vector3 p,string usar)
        {
            if (PodePedirDicaAoMorador(p,false))
            {
                string mensagem;
                if(dicaParaMarcarNaRua is DicaDeMorador dica)
                {
                    if(cityMap==null)mensagem=L("Map unavailable","Mapa indisponível");
                    else if(!dica.Aberta(InteriorHour))
                        mensagem=L("Shop closed","Local fechado");
                    else
                    {
                        var rota=RotaVisualDaPartida(null);
                        bool pode=CostaConversaDaRua.PodeMarcarDica(true,cityMap.Waypoint.HasValue,
                            rota.Obrigatorio.HasValue,rota.Missao.HasValue);
                        mensagem=!pode?L("Keep current route","Manter rota atual"):
                            dica.Cuidado?L("Mark recovery spot","Marcar local de recuperação"):
                                L("Mark this tip on map","Marcar dica no mapa");
                    }
                }
                else mensagem=encounter!=null&&CostaConversaDaRua.PrecisaDeCuidados(encounter.Health,encounter.MaximumHealth)?
                    L("Ask where to recover health","Perguntar onde recuperar vida"):
                    L("Ask for a local tip","Pedir uma dica do bairro");
                return textoConducao.Acao(usar,mensagem);
            }
            return EscolherPessoaParaAceno(p,false) == null ? "" :
                textoConducao.Acao(usar,L("Wave hello","Cumprimentar"));
        }

        private bool UsarAcenoDaRua()
        {
            if (PedirDicaAoMorador(player.transform.position)) return true;
            if (EscolherPessoaParaAceno(player.transform.position,true) is not CostaNpcReactions pessoa) return false;
            idAcenoAtivo = idAcenoCandidato;
            geracaoAcenoAtivo = geracaoAcenoCandidato;
            corpoAcenoAtivo = pessoa.RevisaoDoCorpo;
            contaDoAceno = jobs.Account;
            slotDoAceno = CostaSlots.Atual;
            vidaAntesDoAceno = encounter.Health;
            inicioDoAceno = Time.unscaledTime;
            proximoAceno = inicioDoAceno + Aceno.Espera;
            return true;
        }

        private void ApresentarAcenoDaRua()
        {
            if (idAcenoAtivo == 0) return;
            float tempo = Time.unscaledTime - inicioDoAceno;
            if (!ContextoAcenoDaRua || encounter.Health < vidaAntesDoAceno ||
                !ReferenceEquals(contaDoAceno,jobs.Account) || CostaSlots.Atual != slotDoAceno ||
                livingWorld == null || !livingWorld.MoradorRespondeAceno(idAcenoAtivo,geracaoAcenoAtivo,out var pessoa) ||
                pessoa.RevisaoDoCorpo != corpoAcenoAtivo ||
                (pessoa.transform.position - player.transform.position).sqrMagnitude > 3f*3f)
            {
                EncerrarAcenoDaRua();
                return;
            }
            if (tempo >= Aceno.Duracao + Aceno.Atraso)
            {
                int id = idAcenoAtivo, geracao = geracaoAcenoAtivo;
                uint corpo = corpoAcenoAtivo;
                EncerrarAcenoDaRua();
                HabilitarConversaDaRua(id,geracao,corpo);
                return;
            }
            playerBody.AcenoDaRua(tempo / Aceno.Duracao);
            pessoa.Character.AcenoDaRua((tempo-Aceno.Atraso) / Aceno.Duracao);
        }

        private void EncerrarAcenoDaRua()
        {
            LimparConversaDaRua();
            idAcenoAtivo = 0;
            pessoaSelecionadaParaAceno = null;
            contaDoAceno = null;
        }
    }
}
