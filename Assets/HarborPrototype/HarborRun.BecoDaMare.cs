using System;
using UnityEngine;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;
using Feira = CostaLivre.CostaFeiraDoBeco;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Feira feiraDoBeco;
        private CostaLedger.Account contaDaFeira;
        private int slotDaFeira = -1;
        private CostaCenaDoBeco feiraCena;
        private Func<bool> salvarFeira;
        private bool cumprimentouFeira;
        private readonly CostaAcolhidaDaFeira[] acolhidasDoBeco = new CostaAcolhidaDaFeira[CostaSlots.Quantidade];
        private static readonly Vector3 FrenteDaBancaDaBia = new(-116.72f, 0f, -19.0f);
        private static readonly Vector3 CentroDoBeco = PosicaoDaFeira(Feira.Etapa.Conversa);
        private static Vector3 PosicaoDaFeira(Feira.Etapa e)
        {
            var p = Feira.Ponto(e);
            return new(p.x, p.y, p.z);
        }

        private bool BecoAceso => jobs?.Account?.becoDaMareAceso == true;
        private bool BecoAtivo => feiraDoBeco.Ativa && MundoDosEventosSantaLuz && slotDaFeira == CostaSlots.Atual &&
            ReferenceEquals(contaDaFeira, jobs?.Account) && !BecoAceso;
        private bool NoiteDoBeco => Feira.Abre(InteriorHour);
        private bool PodeUsarFeiraDoBeco => feiraCena != null && NoiteDoBeco && PodeEventoSantaLuz &&
            !EventoSantaLuzAtivo && APeSantaLuz;
        private Vector3? AlvoDoBeco => BecoAtivo ? PosicaoDaFeira(feiraDoBeco.Proximo) : null;

        private void AtualizarFeiraDoBeco()
        {
            if (!MundoDosEventosSantaLuz || jobs?.Account == null)
            {
                if (feiraDoBeco.Ativa || feiraCena != null) ReiniciarFeiraDoBeco();
                return;
            }
            if (slotDaFeira != CostaSlots.Atual || !ReferenceEquals(contaDaFeira, jobs.Account))
            {
                ReiniciarFeiraDoBeco();
                slotDaFeira = CostaSlots.Atual;
                contaDaFeira = jobs.Account;
            }
            Vector3 jogadorNoBeco = player.transform.position;
            float distancia2 = (jogadorNoBeco - CentroDoBeco).sqrMagnitude;
            bool noite = NoiteDoBeco;
            bool perto = distancia2 <= 42f * 42f;
            bool emCena = perto && noite;
            if (!noite || distancia2 > 65f * 65f || OutroTrabalhoSantaLuzAtivo || EventoSantaLuzAtivo ||
                wantedLevel > 0 || pursuit)
                feiraDoBeco.Cancelar();

            // Só monta quando o jogador entra pela primeira vez na área à noite.
            if (emCena && feiraCena == null && !inMenu && overlay == FieldOverlay.None)
                feiraCena = new CostaCenaDoBeco(transform, harbor);

            bool acesa = BecoAceso;
            bool pode = PodeUsarFeiraDoBeco;
            feiraCena?.Apresentar(emCena, acesa, feiraDoBeco.Proximo,
                pode ? AlvoDoBeco : null);
            if (!emCena || distancia2 > 7f * 7f)
                cumprimentouFeira = false;
            if (acesa && pode && !cumprimentouFeira && distancia2 <= 4.3f * 4.3f &&
                Mathf.Abs(jogadorNoBeco.y - CentroDoBeco.y) <= .8f)
            {
                cumprimentouFeira = true;
                ShowWorldNotice(L("Bia: Good to see you! The market lights are still shining.",
                    "Bia: Que bom te ver! A feira continua iluminada."));
            }
        }

        private bool UsarFeiraDoBeco()
        {
            if (!PodeUsarFeiraDoBeco) return false;
            Vector3 pos = player.transform.position;
            if (BecoAceso && PertoDaBia(pos))
                return UsarAcolhidaDaBia();
            string aviso;
            switch (feiraDoBeco.Usar(pos.x, pos.y, pos.z, BecoAceso,
                salvarFeira ??= GuardarFeiraDoBeco))
            {
                case Feira.Resultado.Comecou:
                    aviso = L("Nara: The alley lights went out. Can you bring the lanterns from the bar?",
                        "Nara: A luz do beco apagou. Busca as lanternas no bar pra gente?");
                    break;
                case Feira.Resultado.Pegou:
                    aviso = L("Lanterns picked up. Light the two posts in the alley.",
                        "Lanternas coletadas. Acenda os dois postes do beco.");
                    break;
                case Feira.Resultado.PrimeiroAceso:
                    aviso = L("Bia: That helped! One more to go.", "Bia: Aí sim! Falta só a outra.");
                    break;
                case Feira.Resultado.Concluiu:
                    effects?.Play(CostaEffects.Cue.Reward, .50f);
                    aviso = L("Nara: You saved the market! The lights will be on every night.",
                        "Nara: Você salvou a feira! As luzes vão ficar acesas toda noite.");
                    cumprimentouFeira = true;
                    break;
                case Feira.Resultado.FalhaAoGuardar:
                    aviso = L("Couldn't save the lights yet. Try this post again.",
                        "Ainda não deu pra salvar as luzes. Tenta usar este poste de novo.");
                    break;
                case Feira.Resultado.Cumprimento:
                    aviso = L("Nara: Welcome back! Take a look around the market.",
                        "Nara: Olha quem voltou! Dá uma volta pela feira.");
                    cumprimentouFeira = true;
                    break;
                default:
                    return false;
            }
            ShowWorldNotice(aviso);
            return true;
        }

        private static bool PertoDaBia(Vector3 p)
        {
            Vector3 d = p - FrenteDaBancaDaBia;
            return Mathf.Abs(d.y) <= .80f && d.x*d.x + d.z*d.z <= 1.25f*1.25f;
        }

        private bool UsarAcolhidaDaBia()
        {
            int slot = CostaSlots.Atual;
            if ((uint)slot >= (uint)acolhidasDoBeco.Length || encounter == null) return false;
            long noite = CostaAcolhidaDaFeira.Noite(soloDaySeconds, HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour),
                HarborDaylight.CycleSeconds, HarborDaylight.DaySeconds);
            var resultado = acolhidasDoBeco[slot].Tentar(noite,encounter.Health,encounter.MaximumHealth,stamina,
                MaxStamina,out int cura,out float descanso);
            if (resultado == CostaAcolhidaDaFeira.Resultado.Recuperou)
            {
                encounter.RestoreHealth(cura);
                stamina = descanso;
            }
            ShowWorldNotice(resultado switch
            {
                CostaAcolhidaDaFeira.Resultado.Recuperou => cura > 0
                    ? L($"Bia: Take a breather. Thanks for helping! (+{cura} HP)",
                        $"Bia: Toma um fôlego. Valeu pela ajuda! (+{cura} Vida)")
                    : L("Bia: Take a breather. Stamina restored.", "Bia: Toma um fôlego. Fôlego recuperado."),
                CostaAcolhidaDaFeira.Resultado.Cheio => L("Bia: You're doing fine. Come back if you need a rest.",
                    "Bia: Você tá bem. Se precisar de uma pausa, volta aqui."),
                CostaAcolhidaDaFeira.Resultado.Usado => L("Bia: One break a night. See you tomorrow!",
                    "Bia: É uma pausa por noite. Até amanhã!"),
                _ => L("Bia: Come back in a bit.", "Bia: Volta daqui a pouquinho.")
            });
            return true;
        }

        private bool GuardarFeiraDoBeco() => jobs.Ledger.AcenderBecoDaMare(jobs.Account);

        private string DicaDaFeiraDoBeco(Vector3 pos, string usar)
        {
            if (!PodeUsarFeiraDoBeco) return "";
            if (BecoAceso && PertoDaBia(pos))
                return textoConducao.Acao(usar,L("Rest with Bia","Fazer uma pausa com a Bia"));
            var e = BecoAceso ? Feira.Etapa.Conversa : feiraDoBeco.Proximo;
            if (!Feira.Perto(e, pos.x, pos.y, pos.z)) return "";
            return textoConducao.Acao(usar, e switch
            {
                Feira.Etapa.Bar => L("Collect the lanterns", "Pegar as lanternas"),
                Feira.Etapa.PrimeiroPoste or Feira.Etapa.SegundoPoste => L("Light lantern", "Acender lanterna"),
                _ => L("Talk to Nara · Maré Alley", "Falar com Nara · Beco da Maré")
            });
        }

        private string StatusDoBeco => feiraDoBeco.Proximo switch
        {
            Feira.Etapa.Bar => L("Maré Alley · Collect lanterns at the bar", "Beco da Maré · Busque as lanternas no bar"),
            Feira.Etapa.PrimeiroPoste => L("Maré Alley · Light the first post", "Beco da Maré · Acenda o primeiro poste"),
            _ => L("Maré Alley · Light the second post", "Beco da Maré · Acenda o segundo poste")
        };

        private void ReiniciarFeiraDoBeco()
        {
            feiraDoBeco.Cancelar();
            cumprimentouFeira = false;
            feiraCena?.Apresentar(false, false, Feira.Etapa.Conversa, null);
        }
    }

    // Sem colisores novos, física extra, tráfego, fontes de luz em tempo real
    // ou atualização de animação para dois NPCs parados nas bancas.
    internal sealed class CostaCenaDoBeco
    {
        private static readonly Color Creme = new(.95f, .85f, .65f);
        private static readonly Color Madeira = new(.43f, .28f, .16f);
        private static readonly Color Ferroso = new(.18f, .24f, .24f);
        private static readonly Color Goiaba = new(.71f, .24f, .23f);
        private static readonly Color Verde = new(.19f, .43f, .37f);
        private static readonly Color Luz = new(1f, .63f, .24f);
        private readonly GameObject grupo, caixaDeLanternas;
        private readonly GameObject[] lampadas = new GameObject[2];
        private readonly HarborCharacter nara, bia;
        private readonly HarborBlockout arte;
        private readonly CostaWorldBeacon farol;
        private Vector3? alvoAtual;
        private int luzes = -1;
        private bool caixaVisivel = true;

        internal CostaCenaDoBeco(Transform pai, HarborBlockout arte)
        {
            this.arte = arte;
            grupo = new GameObject("Beco da Maré · Feira noturna");
            grupo.SetActive(false);
            grupo.transform.SetParent(pai, false);
            farol = new CostaWorldBeacon(grupo.transform, Luz);
            Banca(new(-115.95f, 0f, -13.15f), Goiaba, "NARA · FRUTAS");
            Banca(new(-115.95f, 0f, -19.0f), Verde, "BIA · ARTESANATO");
            nara = Moradora("Nara · Beco da Maré", new(-115.29f, 0f, -13.15f), Goiaba, "Arquivo");
            bia = Moradora("Bia · Beco da Maré", new(-115.29f, 0f, -19.0f), Verde, "Faroleiro");
            Caixa("Balcão do Bar da Maré", new(-122.43f, .55f, -9.23f), new(.88f, 1.1f, 2.5f), Madeira);
            Caixa("Toldo do Bar da Maré", new(-122.45f, 2.23f, -9.23f), new(1.42f, .15f, 3.03f), Verde);
            Caixa("Suporte do bar", new(-122.73f, 1.12f, -10.51f), new(.09f, 2.25f, .09f), Madeira);
            Caixa("Suporte do bar", new(-122.73f, 1.12f, -7.95f), new(.09f, 2.25f, .09f), Madeira);
            Letreiro("BAR DA MARÉ", new(-121.72f, 2.45f, -9.23f), .15f, 270f);
            caixaDeLanternas = Caixa("Caixa de lanternas", new(-122.19f, 1.23f, -9.23f), new(.36f, .24f, .62f), Luz);
            Letreiro("BECO DA MARÉ", new(-115.87f, 2.95f, -12.77f), .18f, 90f);
            for (int i = 0; i < lampadas.Length; i++)
            {
                var p = Feira.Ponto(i == 0 ? Feira.Etapa.PrimeiroPoste : Feira.Etapa.SegundoPoste);
                Posto(new(-116.26f, p.y, p.z), i);
            }
        }

        private HarborCharacter Moradora(string nome, Vector3 posicao, Color cor, string molde)
        {
            var pessoa = arte.Person(nome, grupo.transform, posicao, cor);
            pessoa.Root.rotation = Quaternion.Euler(0, 270f, 0);
            arte.VestirCena(pessoa, molde, cor);
            return pessoa;
        }

        private void Banca(Vector3 p, Color cor, string nome)
        {
            Caixa("Balcão", p + new Vector3(0, .52f, 0), new(.72f, 1.04f, 2.13f), Madeira);
            Caixa("Tampo", p + new Vector3(0, 1.06f, 0), new(.88f, .11f, 2.25f), Creme);
            for (int j = -1; j <= 1; j++)
            {
                Caixa("Faixa do toldo", p + new Vector3(.09f, 2.13f, j * .82f), new(1.44f, .13f, .81f),
                    j == 0 ? Creme : cor);
                Caixa("Mercadoria da feira", p + new Vector3(-.15f, 1.21f, j * .52f), new(.30f, .16f, .36f),
                    j == 0 ? Luz : cor);
            }
            Caixa("Pé do toldo", p + new Vector3(.46f, 1.05f, -1.05f), new(.07f, 2.1f, .07f), Madeira);
            Caixa("Pé do toldo", p + new Vector3(.46f, 1.05f, 1.05f), new(.07f, 2.1f, .07f), Madeira);
            Letreiro(nome, p + new Vector3(-.52f, 1.83f, 0), .11f, 90f);
        }

        private void Posto(Vector3 p, int indice)
        {
            Caixa("Poste da feira", p + Vector3.up, new(.10f, 2f, .10f), Ferroso);
            Caixa("Travessa da lanterna", p + new Vector3(-.32f, 1.95f, 0), new(.72f, .075f, .075f), Ferroso);
            Caixa("Cobertura da lanterna", p + new Vector3(-.62f, 1.88f, 0), new(.34f, .09f, .29f), Ferroso);
            Caixa("Vidro da lanterna apagada", p + new Vector3(-.62f, 1.73f, 0), new(.25f, .25f, .22f), Madeira);
            var acesa = Caixa("Lanterna instalada · luz quente", p + new Vector3(-.62f, 1.73f, 0),
                new(.262f, .26f, .233f), Luz);
            acesa.GetComponent<Renderer>().sharedMaterial = arte.MaterialNeon(Luz);
            lampadas[indice] = acesa;
        }

        private GameObject Caixa(string nome, Vector3 p, Vector3 tamanho, Color cor)
        {
            var objeto = arte.Part(grupo.transform, PrimitiveType.Cube, nome, p, tamanho, cor);
            var renderer = objeto.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return objeto;
        }

        private void Letreiro(string texto, Vector3 p, float escala, float giro)
        {
            var placa = arte.Sign(texto, p, escala, Creme, giro);
            if (placa != null) placa.transform.SetParent(grupo.transform, true);
        }

        internal void Apresentar(bool aberta, bool concluida, Feira.Etapa proximo, Vector3? alvo)
        {
            if (grupo.activeSelf != aberta) grupo.SetActive(aberta);
            if (!aberta)
            {
                if (alvoAtual.HasValue) { farol.Set(null); alvoAtual = null; }
                return;
            }
            int quantas = concluida ? 2 : proximo == Feira.Etapa.SegundoPoste ? 1 : 0;
            if (luzes != quantas)
            {
                luzes = quantas;
                for (int i = 0; i < lampadas.Length; i++) lampadas[i].SetActive(i < luzes);
            }
            bool mostrarCaixa = !concluida && proximo is Feira.Etapa.Conversa or Feira.Etapa.Bar;
            if (caixaVisivel != mostrarCaixa)
            {
                caixaVisivel = mostrarCaixa;
                caixaDeLanternas.SetActive(mostrarCaixa);
            }
            if (alvoAtual != alvo)
            {
                alvoAtual = alvo;
                farol.Set(alvo, Feira.Raio);
            }
            if (alvo.HasValue) farol.Update(Time.unscaledTime);
        }

        internal void Liberar()
        {
            nara.Release();
            bia.Release();
            farol.Dispose();
            if (grupo != null) UnityEngine.Object.Destroy(grupo);
        }
    }
}
