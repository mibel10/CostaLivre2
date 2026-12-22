using UnityEngine;
using static CostaLivre.CostaText;
using Etapa = CostaLivre.CostaNaufragio.Etapa;
using Toque = CostaLivre.CostaTouch.Control;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private HarborCharacter donaLuzia;
        private Etapa? conversaDaIlha;
        private float prazoDaConversa;
        private bool ConfirmarConversaDaIlha()
        {
            if (!conversaDaIlha.HasValue) return false;
            var antes = conversaDaIlha.Value;
            if (session.Online && Time.unscaledTime <= prazoDaConversa &&
                CostaNaufragio.Perto(player.transform.position, CostaNaufragio.Morador, 3f))
            {
                if (antes == MissaoDaIlha) return false;
                conversaDaIlha = null;
                if (antes == Etapa.Pedido && MissaoDaIlha == Etapa.Busca ||
                    antes == Etapa.Entrega && MissaoDaIlha == Etapa.Concluida)
                    return ApresentarConversaDoNaufragio(antes);
            }
            conversaDaIlha = null;
            return false;
        }

        private bool ApresentarConversaDoNaufragio(Etapa antes)
        {
            bool pedido = antes == Etapa.Pedido;
            if (ConversarComMorador(pedido ? "ilha_pedido" : "ilha_entrega", donaLuzia)) return true;
            ShowWorldNotice(pedido
                ? L("Dona Luzia: Dive from the island dock and bring me my keepsake box.",
                    "Dona Luzia: Mergulhe do cais da ilha e traga minha caixa de lembranças.")
                : L("Dona Luzia: You found my keepsakes! Thank you.", "Dona Luzia: Você achou minhas lembranças! Obrigada."));
            return false;
        }

        private Etapa naufragioSolo;
        private bool mergulhoSolo;
        private GameObject caixaDoNaufragio;
        private float arSolo, proximoNado;
        private bool Mergulhando => session?.Online == true ? session.Local.mergulhando : mergulhoSolo;
        private Etapa MissaoDaIlha => session?.Online == true ? session.NaufragioRecebido : naufragioSolo;
        private bool MergulhoLivreSolo => mergulhoSolo && IsSinglePlayer && naufragioSolo == Etapa.Concluida;
        private bool PodeIniciarMergulhoLivre => Lazer22Livre && grounded && !Sliding && rollClock <= 0f &&
            !photoActive && !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot && !worldLoadFailed &&
            !pursuit && wantedLevel == 0 && session?.Online != true && naufragioSolo == Etapa.Concluida;

        private string DicaDeFolegoLivre()
        {
            if (!MergulhoLivreSolo) return "";
            if (CostaFolegoLivre.NaSuperficie(player.transform.position.y))
                return arSolo < CostaNaufragio.Folego ? L("At the surface · Recovering breath", "Na superfície · Recuperando o fôlego") :
                    L("Free dive · Full breath", "Mergulho livre · Fôlego cheio");
            string subir = NomeDoAtalho(1, "Ascend", "Subir");
            return L($"{subir} · Ascend to breathe", $"{subir} · Suba para respirar");
        }
        private Vector3? ObjetivoDoNaufragio => MissaoDaIlha switch
        {
            Etapa.Busca => Mergulhando ? CostaNaufragio.Caixa : CostaNaufragio.Cais,
            Etapa.Entrega => Mergulhando ? CostaNaufragio.Entrada : CostaNaufragio.Morador,
            Etapa.Concluida when MergulhoLivreSolo => CostaNaufragio.Entrada,
            _ => null
        };

        private string AlvoNaufragio(string usar)
        {
            if (EstouNaLancha || car != null || secondPlayer != null || session.UsesChaosRounds)
                return "";
            Vector3 pe = player.transform.position;
            if (Mergulhando)
            {
                if (MissaoDaIlha == Etapa.Busca && CostaNaufragio.Perto(pe, CostaNaufragio.Caixa, 1.4f))
                    return L($"{usar} Recover the keepsake box", $"{usar} Recolher a caixa de lembranças");
                if (CostaNaufragio.Perto(pe, CostaNaufragio.Entrada, 2f))
                    return L($"{usar} Surface at the dock", $"{usar} Subir para o cais");
                return "";
            }
            if (CostaNaufragio.Perto(pe, CostaNaufragio.Morador, 2.5f))
                return MissaoDaIlha switch
                {
                    Etapa.Pedido => L($"{usar} Talk to Dona Luzia about the wreck", $"{usar} Falar com Dona Luzia sobre o naufrágio"),
                    Etapa.Entrega => L($"{usar} Return the box to Dona Luzia", $"{usar} Devolver a caixa a Dona Luzia"),
                    _ => ""
                };
            if (PodeIniciarMergulhoLivre && CostaNaufragio.Perto(pe, CostaNaufragio.Cais, 1.8f))
                return L($"{usar} Free dive", $"{usar} Mergulho livre");
            return (MissaoDaIlha is Etapa.Busca or Etapa.Entrega) && CostaNaufragio.Perto(pe, CostaNaufragio.Cais, 1.8f)
                ? L($"{usar} Dive by the dock", $"{usar} Mergulhar junto ao cais") : "";
        }

        private bool UsarNaufragio()
        {
            if (AlvoNaufragio(" ").Length == 0)
                return false;
            if (session.Online)
            {
                if (!Mergulhando && CostaNaufragio.Perto(player.transform.position, CostaNaufragio.Morador, 2.5f))
                {
                    conversaDaIlha = MissaoDaIlha;
                    prazoDaConversa = Time.unscaledTime + 5f;
                }
                session.Request("ilha_usar");
                return true;
            }
            Vector3 pe = player.transform.position;
            if (mergulhoSolo)
            {
                if (naufragioSolo == Etapa.Busca && CostaNaufragio.Perto(pe, CostaNaufragio.Caixa, 1.4f))
                    naufragioSolo = Etapa.Entrega;
                else
                    VoltarDoMergulhoSolo();
            }
            else if (CostaNaufragio.Perto(pe, CostaNaufragio.Morador, 2.5f))
            {
                var antes = naufragioSolo;
                naufragioSolo = antes == Etapa.Pedido ? Etapa.Busca : Etapa.Concluida;
                if (naufragioSolo == Etapa.Concluida)
                {
                    PlayerPrefs.SetInt(CostaSlots.ChaveProgresso("CostaNaufragioConcluido"), 1);
                    PlayerPrefs.Save();
                }
                ApresentarConversaDoNaufragio(antes);
            }
            else
            {
                arSolo = CostaNaufragio.Folego;
                mergulhoSolo = true;
                player.enabled = false;
                player.transform.position = CostaNaufragio.Entrada;
                if (MergulhoLivreSolo) ShowWorldNotice(L("Free dive · Surface to recover breath.",
                    "Mergulho livre · Suba até a superfície para recuperar o fôlego."));
            }
            return true;
        }

        private void VoltarDoMergulhoSolo()
        {
            mergulhoSolo = false;
            MoverAoCais(CostaNaufragio.Cais);
        }

        private void AtualizarNado()
        {
            Vector2 eixo = MovementInput();
            float altura = (Held(jump, Toque.Jump) ? 1f : 0f) - (Held(roll, Toque.Roll) ? 1f : 0f);
            Vector3 comando = Vector3.ClampMagnitude(new Vector3(eixo.x, altura, eixo.y), 1f);
            if (session.Online)
            {
                if (Time.unscaledTime >= proximoNado)
                {
                    proximoNado = Time.unscaledTime + .075f;
                    session.NadarNaSessao(comando);
                }
                player.transform.position = session.Local.pos;
                yaw = session.Local.yaw;
            }
            else if (MergulhoLivreSolo)
            {
                float dt = Mathf.Clamp(Time.deltaTime, 0f, .10f);
                Vector3 antes = player.transform.position;
                Vector3 destino = CostaNaufragio.Nadar(antes, comando, dt);
                arSolo = CostaFolegoLivre.Atualizar(arSolo,CostaNaufragio.Folego,antes.y,destino.y,dt);
                if (arSolo <= 0f)
                {
                    VoltarDoMergulhoSolo();
                    ShowWorldNotice(L("Out of breath. Surface earlier next dive.", "Sem fôlego. No próximo mergulho, suba antes."));
                    return;
                }
                player.transform.position = destino;
                if (eixo.sqrMagnitude > .04f) yaw = Mathf.Atan2(eixo.x,eixo.y) * Mathf.Rad2Deg;
            }
            else
            {
                arSolo -= Time.deltaTime;
                if (arSolo <= 0)
                {
                    VoltarDoMergulhoSolo();
                    ShowWorldNotice(L("Out of breath. Take a shorter route to the wreck.",
                        "Sem fôlego. Faça um caminho mais curto até o naufrágio."));
                    return;
                }
                player.transform.position = CostaNaufragio.Nadar(player.transform.position, comando, Time.deltaTime);
                if (eixo.sqrMagnitude > .04f)
                    yaw = Mathf.Atan2(eixo.x, eixo.y) * Mathf.Rad2Deg;
            }
            playerModel.rotation = Quaternion.Euler(0, yaw, 0);
            playerBody.Animate(HarborCharacter.Motion.Idle);
            arsenal.SetVisible(false);
            Vector3 foco = player.transform.position + Vector3.up * .55f;
            Vector3 vista = foco + new Vector3(0, 1.9f, -4.2f);
            followCamera.transform.SetPositionAndRotation(vista, Quaternion.LookRotation(foco - vista));
        }

        private void PintarAguaDoNaufragio()
        {
            if (!Mergulhando || Event.current.type != EventType.Repaint)
                return;
            Color anterior = GUI.color;
            GUI.color = new Color(.05f, .39f, .49f, .27f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = anterior;
        }
    }
}
