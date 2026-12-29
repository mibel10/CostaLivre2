using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Projeção pessoal, derivada do histórico. Não altera a sala nem repete pagamentos ao carregar.
    internal static class CostaCampaignConsequences
    {
        internal const int Version = 1;
        [Serializable] internal sealed class Receipt
        {
            public int version = Version;
            public string id, node, choice, next;
            public string scope = "personal";
            public int reward;
        }

        internal static bool Decided(CostaCampaign.Progress progress, string id) =>
            Array.IndexOf(progress?.decisions ?? Array.Empty<string>(), id) >= 0;

        internal static void Record(CostaCampaign.Progress progress, string node, CostaCampaign.Choice choice, int reward)
        {
            var old = progress.consequences ?? Array.Empty<Receipt>();
            string id = "campaign:v1:" + choice.id;
            if (Array.Exists(old, receipt => receipt?.id == id))
                return;
            var next = new Receipt[old.Length + 1];
            Array.Copy(old, next, old.Length);
            next[old.Length] = new Receipt { id = id, node = node, choice = choice.id, next = choice.next, reward = reward };
            progress.consequences = next;
            progress.consequenceVersion = Version;
        }

        // Só a campanha cl2_ usa estas dez marcas. O histórico, não o saldo nem um
        // campo de confiança editável, é a fonte na reabertura. A auditoria do grafo
        // também distingue rotas com a mesma quantidade de escolhas de cada lado.
        // Reservar os bits 0–9: serviços legados ainda consultam por exemplo o bit 7.
        internal const int Nando = 1 << 10, Tripulacao = 1 << 12, Escuta = 1 << 14, Lia = 1 << 16, Rui = 1 << 17,
            Testemunhas = 1 << 18, Chefes = 1 << 19;

        internal static int MarcaDaEscolha(int capitulo, bool equipe) =>
            (capitulo switch { 3 => Nando, 7 => Tripulacao, 9 => Escuta, 12 => Lia, 14 => Testemunhas, _ => 0 }) *
                (equipe ? 1 : 2);

        internal static string FinalConfirmado(CostaCampaign.Progress p, int? legado = null)
        {
            string atual = p?.node;
            if (atual is "cl2_liberdade" or "cl2_imperio" or "cl2_queda") return atual;
            if (atual == null || (!atual.StartsWith("calado_epilogo_", StringComparison.Ordinal) &&
                !atual.StartsWith("porto_", StringComparison.Ordinal))) return null;
            string final = null;
            // Histórico antigo ainda basta. Flags de aliança em capítulos ativos
            // não são resultado, e escolhas contraditórias não liberam outro final.
            foreach (string id in p.decisions ?? Array.Empty<string>())
            {
                string destino = id switch
                {
                    "cl2_publicar" => "cl2_liberdade",
                    "cl2_assumir" => "cl2_imperio",
                    "cl2_perder" => "cl2_queda",
                    _ => null
                };
                if (destino == null) continue;
                if (final != null && final != destino) return null;
                final = destino;
            }
            if (final != null || !atual.StartsWith("calado_epilogo_", StringComparison.Ordinal)) return final;
            // Marco antigo gravado ao iniciar o epílogo sem a lista de escolhas.
            int marca = (legado ?? p.flags) & (CostaCampaign.EpilogoRei | CostaCampaign.EpilogoCostaLimpa | CostaCampaign.EpilogoFantasma);
            return marca switch
            {
                CostaCampaign.EpilogoRei => "cl2_imperio",
                CostaCampaign.EpilogoCostaLimpa => "cl2_liberdade",
                CostaCampaign.EpilogoFantasma => "cl2_queda",
                _ => null
            };
        }

        internal static bool LiaDisponivel(CostaCampaign.Progress p) =>
            FinalConfirmado(p) != "cl2_queda" && Decided(p, "cl2_12_equipe") && Decided(p, "cl2_09_equipe");

        internal static bool RuiDisponivel(CostaCampaign.Progress p) =>
            FinalConfirmado(p) != "cl2_queda" && Decided(p, "cl2_12_negocio");

        internal static bool? Desfecho(string id, CostaCampaign.Progress p)
        {
            if (id is not ("cl2_publicar" or "cl2_assumir" or "cl2_perder")) return null;
            int marcas = p?.flags ?? 0;
            bool prova = (marcas & (Escuta | Testemunhas)) != 0;
            bool depoente = (marcas & (Nando | Tripulacao)) != 0 || (marcas & (Escuta | Lia)) == (Escuta | Lia);
            bool publicar = p?.journalist >= 3 && prova && depoente;
            bool assumir = p?.mechanic is 2 or 3 && (marcas & (Rui | Chefes)) != 0;
            return id == "cl2_publicar" ? publicar : id == "cl2_assumir" ? assumir : !publicar && !assumir;
        }

        internal static string Equipe(CostaCampaign.Progress p)
        {
            if (FinalConfirmado(p) == "cl2_queda") return L("Crew disbanded", "Equipe dissolvida");
            string nomes = "Duda";
            if (Decided(p, "cl2_03_equipe")) nomes += " · Nando";
            if (Decided(p, "cl2_07_equipe")) nomes += " · Célia";
            if (LiaDisponivel(p)) nomes += " · Lia";
            if (RuiDisponivel(p)) nomes += " · Rui";
            if (Decided(p, "cl2_14_negocio")) nomes += L(" · Dock bosses", " · Chefes do porto");
            return nomes;
        }

        internal static string ConsequenciaFinal(CostaCampaign.Progress p) => FinalConfirmado(p) switch
        {
            "cl2_liberdade" => L("Witnesses reopen the docks. Local prices fall.", "As testemunhas reabrem o cais. Os preços locais caem."),
            "cl2_imperio" => L("The docks are yours. Outlying districts charge more.", "O cais é seu. Os outros bairros cobram mais."),
            "cl2_queda" => L("The crew is gone. Suppliers charge more across town.", "A equipe se desfez. Os fornecedores cobram mais na cidade."),
            _ => ""
        };

        internal const int MiranteNando = 1 << 0, MiranteCelia = 1 << 1, MiranteLia = 1 << 2, MiranteRui = 1 << 3;

        internal static int AliadosNoMirante(CostaCampaign.Progress p) =>
            (Decided(p, "cl2_03_equipe") ? MiranteNando : 0) |
            (Decided(p, "cl2_07_equipe") ? MiranteCelia : 0) |
            (LiaDisponivel(p) ? MiranteLia : 0) |
            (RuiDisponivel(p) ? MiranteRui : 0);

        internal static string ResumoDoMirante(CostaCampaign.Progress p)
        {
            int presentes = AliadosNoMirante(p);
            if (presentes == (MiranteNando | MiranteCelia | MiranteLia | MiranteRui))
                return L("Duda: Everyone answered the call at the lookout — Nando, Célia, Lia and Rui are with us.",
                    "Duda: Todos responderam ao chamado no mirante — Nando, Célia, Lia e Rui estão com a gente.");
            string listaPresentes = "Duda";
            string listaAusentes = "";
            void Marcar(int bit, string nome)
            {
                if ((presentes & bit) != 0) listaPresentes += " · " + nome;
                else listaAusentes = listaAusentes.Length == 0 ? nome : listaAusentes + " · " + nome;
            }
            Marcar(MiranteNando, "Nando");
            Marcar(MiranteCelia, "Célia");
            Marcar(MiranteLia, "Lia");
            Marcar(MiranteRui, "Rui");
            if (presentes == 0)
                return L($"Duda: Only us left at the lookout. Missing: {listaAusentes}.",
                    $"Duda: Só sobramos nós no mirante. Ausentes: {listaAusentes}.");
            return L($"Duda: At the lookout: {listaPresentes}. Missing: {listaAusentes}.",
                $"Duda: Presentes no mirante: {listaPresentes}. Ausentes: {listaAusentes}.");
        }

        internal static float FatorCadenciaGuardas(CostaCampaign.Node node, CostaCampaign.Progress progress) =>
            node?.id == "cl2_15" && Decided(progress, "cl2_03_equipe") ? 1.25f : 1f;

        internal static string ResumoApoioDoGolpe(CostaCampaign.Progress p)
        {
            string apoios = "";
            void Somar(string en, string pt)
            {
                string item = L(en, pt);
                apoios = apoios.Length == 0 ? item : apoios + " · " + item;
            }
            if (Decided(p, "cl2_07_equipe")) Somar("Célia (-1 guard)", "Célia (-1 guarda)");
            if (LiaDisponivel(p)) Somar("Lia (-1 guard)", "Lia (-1 guarda)");
            if (Decided(p, "cl2_14_equipe")) Somar("Witnesses (-1 guard)", "Testemunhas (-1 guarda)");
            if (Decided(p, "cl2_03_equipe")) Somar("Nando (slower fire)", "Nando (tiros mais lentos)");
            if (RuiDisponivel(p)) Somar("Rui (-1 star)", "Rui (-1 estrela)");
            if (Decided(p, "cl2_14_negocio")) Somar("Dock bosses (-1 gate star)", "Chefes do porto (-1 estrela no portão)");
            return apoios.Length == 0
                ? L("Duda: No backup left — we're taking the pier on our own!",
                    "Duda: Sem reforços externos — vamos segurar o píer por conta própria!")
                : L($"Duda: Crew support active — {apoios}.",
                    $"Duda: Apoio da equipe ativo — {apoios}.");
        }

        internal static int GuardCount(CostaCampaign.Node node, CostaCampaign.Stage stage, CostaCampaign.Progress progress)
        {
            int count = Mathf.Clamp(stage?.targetCount ?? 1, 1, 8);
            // Lia entrega a escala da milícia; os moradores abrem uma passagem na ponte.
            if (node?.id == "m6_cerco_favela" && Decided(progress, "c5_expor") ||
                node?.id == "m7_ponte_chamas" && Decided(progress, "c6_proteger"))
                count = Math.Max(1, count - 1);
            if (node?.id == "cl2_15" && Decided(progress, "cl2_07_equipe")) count--;
            if (node?.id == "cl2_15" && LiaDisponivel(progress)) count--;
            if (node?.id == "cl2_15" && Decided(progress, "cl2_14_equipe")) count--;
            if (node?.id == "cl2_16" && Decided(progress, "cl2_14_equipe")) count--;
            return node?.id == "cl2_15" ? Math.Max(2, count) : Math.Max(1, count);
        }

        internal static int Wanted(CostaCampaign.Node node, CostaCampaign.Stage stage, CostaCampaign.Progress progress)
        {
            int stars = Math.Max(1, stage?.wantedStars ?? 1);
            if (node?.id == "cl2_15" && RuiDisponivel(progress)) stars--;
            if (node?.id == "cl2_15" && stage?.anchor == "curva_pier" && Decided(progress, "cl2_14_negocio")) stars--;
            if (node?.id == "m11_livro_varela" && Decided(progress, "c10_guerra"))
                stars++;
            if (node?.id == "m13_sangue_marina" && Decided(progress, "c12_capturar"))
                stars--;
            if (node?.id == "cl2_04" && Decided(progress, "cl2_03_equipe") ||
                node?.id == "cl2_10" && Decided(progress, "cl2_09_equipe") ||
                node?.id == "cl2_13" && Decided(progress, "cl2_12_negocio")) stars--;
            int piso = node?.id == "cl2_15" && stage?.type == CostaCampaign.StageType.EscapePolice ? 2 : 1;
            return Mathf.Clamp(stars, piso, 5);
        }

        // Reputação projetada a partir de escolhas já gravadas. Saves antigos recuperam
        // o mesmo valor do histórico, sem criar uma segunda fonte que possa duplicar bônus.
        internal static int ReputacaoRegional(CostaCampaign.Progress progress, int regiao) => FinalConfirmado(progress) switch
        {
            "cl2_liberdade" => regiao == 0 ? 3 : 2,
            "cl2_imperio" => regiao == 0 ? 2 : -1,
            "cl2_queda" => -2,
            _ => ReputacaoLocal(progress, regiao)
        };

        private static int ReputacaoLocal(CostaCampaign.Progress progress, int regiao) => regiao switch
        {
            0 => (Decided(progress, "cl2_tinta_sigilo") ? 1 : 0) +
                (Decided(progress, "c2_reconstruir_oficina") ? 2 : 0) -
                (Decided(progress, "c2_tomar_divida") ? 1 : 0) + (Decided(progress, "c5_expor") ? 1 : 0),
            1 => (Decided(progress, "c6_proteger") ? 2 : 0) -
                (Decided(progress, "c10_guerra") ? 1 : 0),
            2 => (Decided(progress, "c12_capturar") ? 2 : 0),
            _ => 0
        };

        internal static int ReputacaoComApoio(CostaCampaign.Progress progress, int regiao, int apoio)
        {
            int narrativa = ReputacaoRegional(progress, regiao);
            // Ajuda comunitária repara a penalidade, sem recontar recompensa ou empilhar desconto positivo.
            return narrativa < 0 ? narrativa + Math.Clamp(apoio / 100, 0, -narrativa) : narrativa;
        }

        internal static float FatorDeReputacao(CostaCampaign.Progress progress, int regiao, int apoio = 0) =>
            Math.Clamp(1f - ReputacaoComApoio(progress, regiao, apoio) * .015f, .95f, 1.04f);

        internal static bool WorkshopSupport(CostaCampaign.Progress progress) => Decided(progress, "c2_reconstruir_oficina");

        internal static string Preview(CostaCampaign.Choice choice, CostaCampaign.Progress progress)
        {
            if (choice == null) return "";
            int bonus = choice.bonusFlags != 0 && ((progress?.flags ?? 0) & choice.bonusFlags) == choice.bonusFlags
                ? Math.Max(0, choice.bonusPay) : 0;
            string effect = choice.id switch
            {
                "cl2_02_tinta" => L("Side story before the rescue", "História extra antes do resgate"),
                "cl2_tinta_sigilo" => L("Protect the source · +1 in Calado City", "Proteja a fonte · +1 em Calado City"),
                "cl2_tinta_assinar" => L("The paper names your witness", "O jornal identifica a testemunha"),
                "cl2_03_equipe" => L("Nando testifies; less pressure on the road", "Nando depõe; menos pressão na estrada"),
                "cl2_03_negocio" => L("Nando will not testify", "Nando não vai depor"),
                "cl2_07_equipe" => L("Célia supports the crew at the pier", "Célia ajuda a equipe no píer"),
                "cl2_07_negocio" => L("No rescue crew at the pier", "Sem tripulação no píer"),
                "cl2_09_equipe" => L("Lia keeps a copy of the recording", "Lia guarda uma cópia da escuta"),
                "cl2_09_negocio" => L("Lia will not back you", "Lia não vai te apoiar"),
                "cl2_12_equipe" => L("Lia survives, Rui is lost", "Lia sobrevive; Rui fica para trás"),
                "cl2_12_negocio" => L("Rui drives; Lia is lost", "Rui pilota; Lia fica para trás"),
                "cl2_14_equipe" => L("Witnesses help in the final confrontation", "Testemunhas ajudam no confronto final"),
                "cl2_14_negocio" => L("The bosses can help take over the docks", "Os chefes podem viabilizar a tomada do porto"),
                "cl2_publicar" => L("3 allies, evidence and a witness", "3 apoios, prova e testemunha"),
                "cl2_assumir" => L("2–3 deals and Rui or the dock bosses", "2–3 negócios e Rui ou os chefes do porto"),
                "cl2_perder" => L("Only if both alliances fall through", "Somente se as duas alianças falharem"),
                "c2_reconstruir_oficina" => L("Workshop: +25 health every 95s", "Oficina: +25 vida a cada 95s"),
                "c5_expor" => L("Hill: one fewer guard per wave", "Morro: menos um guarda por onda"),
                "c6_proteger" => L("Bridge: one fewer guard", "Ponte: menos um guarda"),
                "c10_guerra" => L("Press escape: +1 wanted star", "Fuga da imprensa: +1 estrela"),
                "c12_capturar" => L("Marina escape: -1 wanted star", "Fuga da marina: -1 estrela"),
                "calado_escolha_festa" => L("Convoy reward: +$350", "Prêmio do comboio: +$350"),
                "calado_escolha_amizade" => L("Duda meets you before the convoy", "Duda te recebe antes do comboio"),
                "porto_escolha_coop" => L("Final pier support: first aid", "Apoio final no píer: primeiros socorros"),
                "porto_escolha_oficina" => L("Final pier support: ammunition", "Apoio final no píer: munição"),
                _ => ""
            };
            string trust = choice.id?.StartsWith("cl2_", StringComparison.Ordinal) == true ? "" :
                choice.journalist != 0 ? $"Lia {choice.journalist:+0;-0}" :
                choice.mechanic != 0 ? $"Duda/Rui {choice.mechanic:+0;-0}" :
                choice.inspector != 0 ? $"Célia {choice.inspector:+0;-0}" : "";
            return $"{L("Personal", "Pessoal")} · +${Math.Max(0, choice.pay) + bonus}" +
                (trust.Length > 0 ? " · " + trust : "") + (effect.Length > 0 ? " · " + effect : "");
        }
    }
}

namespace CostaLivre
{
    // Fichas são uma projeção do save/host. Nenhuma flag, payout ou DTO adicional.
    internal static class CostaElencoDaCampanha
    {
        internal enum Pessoa { Rafa, Duda, Rui, Nando, Varela, Lia, Celia, Bento, Nelio, Iris, Tome, Gaspar }
        internal const int Total = 12;
        internal const string LigacaoEn = "Lia: The number is Bento's, the dispatcher. He's the one who called Varela.";
        internal const string LigacaoPt = "Lia: O número é do Bento, o despachante. Foi ele quem ligou pro Varela.";

        internal static int Conhecidos(CostaCampaign.Node no, CostaCampaign.Progress progresso, int etapa)
        {
            string id = no?.id;
            int capitulo = CapituloPrincipal(id);
            // No pós-jogo, só herdar o elenco quando existe um final da rota
            // principal no histórico. Uma campanha anterior também visita o cais.
            if (capitulo == 0 && id != null &&
                (id.StartsWith("calado_epilogo_", StringComparison.Ordinal) || id.StartsWith("porto_", StringComparison.Ordinal)) &&
                (CostaCampaignConsequences.Decided(progresso, "cl2_publicar") ||
                 CostaCampaignConsequences.Decided(progresso, "cl2_assumir") ||
                 CostaCampaignConsequences.Decided(progresso, "cl2_perder")))
                capitulo = 17;
            if (capitulo == 0) return 0;
            int mascara = Bit(Pessoa.Rafa) | Bit(Pessoa.Duda);
            if (capitulo >= 2 || FezContato(no, etapa, CostaCampaign.StageType.KeyChoice, "Rui")) mascara |= Bit(Pessoa.Rui);
            if (capitulo >= 3) mascara |= Bit(Pessoa.Nando);
            if (capitulo >= 4) mascara |= Bit(Pessoa.Varela);
            if (capitulo >= 5) mascara |= Bit(Pessoa.Lia);
            if (capitulo >= 8 || FezContato(no, etapa, CostaCampaign.StageType.CombatEliminate, "Célia")) mascara |= Bit(Pessoa.Celia);
            if (capitulo >= 10 || LigacaoConfirmada(no, etapa)) mascara |= Bit(Pessoa.Bento);
            if (id == CostaCampaignDefinition.MareDeTinta ||
                CostaCampaignConsequences.Decided(progresso, "cl2_tinta_sigilo") ||
                CostaCampaignConsequences.Decided(progresso, "cl2_tinta_assinar"))
            {
                mascara |= Bit(Pessoa.Nelio);
                if (id != CostaCampaignDefinition.MareDeTinta ||
                    FezContato(no, etapa, CostaCampaign.StageType.WorldContact, "Íris")) mascara |= Bit(Pessoa.Iris);
            }
            if (id == CostaCampaignDefinition.OndaCurta || CostaCampaignConsequences.Decided(progresso, "cl2_onda_curta_fim"))
            {
                mascara |= Bit(Pessoa.Tome);
                if (id != CostaCampaignDefinition.OndaCurta ||
                    FezContato(no, etapa, CostaCampaign.StageType.WorldContact, "Gaspar")) mascara |= Bit(Pessoa.Gaspar);
            }
            return mascara;
        }

        internal static bool LigacaoConfirmada(CostaCampaign.Node no, int etapa) =>
            no?.id == "cl2_09" && FezContato(no, etapa, CostaCampaign.StageType.WorldContact, "Lia");

        private static bool FezContato(CostaCampaign.Node no, int etapa, CostaCampaign.StageType tipo, string nome)
        {
            if (no?.stages == null || etapa <= 0 || etapa > no.stages.Length) return false;
            for (int i = 0; i < etapa; i++)
            {
                var alvo = no.stages[i];
                if (alvo != null && alvo.type == tipo && (alvo.speaker == nome || alvo.protegido == nome)) return true;
            }
            return false;
        }

        private static int CapituloPrincipal(string id)
        {
            if (id == CostaCampaignDefinition.MareDeTinta) return 2;
            if (id == CostaCampaignDefinition.OndaCurta) return 6;
            if (id is "cl2_liberdade" or "cl2_imperio" or "cl2_queda") return 17;
            if (id?.Length != 6 || !id.StartsWith("cl2_", StringComparison.Ordinal) ||
                id[4] is < '0' or > '9' || id[5] is < '0' or > '9') return 0;
            int capitulo = (id[4] - '0') * 10 + id[5] - '0';
            return capitulo is >= 1 and <= 16 ? capitulo : 0;
        }

        internal static int Bit(Pessoa pessoa) => 1 << (int)pessoa;
        internal static string Nome(Pessoa pessoa) => pessoa switch
        {
            Pessoa.Celia => "Célia", Pessoa.Nelio => "Nélio", Pessoa.Iris => "Íris", Pessoa.Tome => "Tomé",
            _ => pessoa.ToString()
        };

        internal static string Papel(Pessoa pessoa) => pessoa switch
        {
            Pessoa.Rafa => L("Protagonist · Driver", "Protagonista · Motorista"),
            Pessoa.Duda => L("Lookout", "Olheira"),
            Pessoa.Rui => L("Mechanic", "Mecânico"),
            Pessoa.Nando => L("Witness", "Testemunha"),
            Pessoa.Varela => L("Antagonist · Linked to the receipts", "Antagonista · Ligado aos recibos"),
            Pessoa.Lia => L("Investigative contact", "Contato da investigação"),
            Pessoa.Celia => L("Crew member", "Parte da tripulação"),
            Pessoa.Bento => L("Dispatcher", "Despachante"),
            Pessoa.Iris => L("Museum restorer", "Restauradora do museu"),
            _ => L("Port contact", "Contato do cais")
        };

        internal static string Ficha(Pessoa pessoa, CostaCampaign.Progress progresso) => pessoa switch
        {
            Pessoa.Rafa => L("Took one last fare as cover. A port pass and the sedan behind it turn a shift into an investigation.",
                "Pegou uma última corrida de disfarce. Um crachá do porto e o sedã na cola transformam o turno em investigação."),
            Pessoa.Duda => L("She watches the sedan while Rafa drives, reads the street and plans the crew's next move.",
                "Enquanto Rafa dirige, ela vigia o sedã, lê a rua e prepara o próximo passo da equipe."),
            Pessoa.Rui when CostaCampaignConsequences.Decided(progresso, "cl2_12_negocio") =>
                L("You got Rui out and secured a driver for the crew.", "Você tirou Rui do bloqueio e garantiu um piloto para a equipe."),
            Pessoa.Rui when CostaCampaignConsequences.Decided(progresso, "cl2_12_equipe") =>
                L("You picked Lia at the blockade; Rui isn't on hand to drive.", "Você escolheu Lia no bloqueio; Rui não está disponível para pilotar."),
            Pessoa.Rui => L("He recognized the port seal. The pass and the cargo are clues he can read.",
                "Reconheceu o lacre do porto. O crachá e a carga são pistas que ele sabe ler."),
            Pessoa.Nando when CostaCampaignConsequences.Decided(progresso, "cl2_03_equipe") =>
                L("You hid Nando. He can testify about the receipts he signed.", "Você escondeu Nando. Ele pode depor sobre os recibos que assinou."),
            Pessoa.Nando when CostaCampaignConsequences.Decided(progresso, "cl2_03_negocio") =>
                L("You sold Nando's route instead of hiding him.", "Você vendeu a rota de Nando em vez de escondê-lo."),
            Pessoa.Nando => L("He signed the receipts and wants somewhere to disappear.", "Assinou os recibos e quer um lugar pra sumir."),
            Pessoa.Varela => L("Toll receipts link Varela to Calado. The route turns the cash into evidence.",
                "Os recibos de pedágio ligam Varela a Calado. O trajeto transforma o malote em prova."),
            Pessoa.Lia when CostaCampaignConsequences.Decided(progresso, "cl2_12_equipe") &&
                CostaCampaignConsequences.Decided(progresso, "cl2_09_equipe") =>
                L("You shared the wiretap and got Lia out. That gave her the evidence to take on the case.",
                  "Você mostrou a escuta e tirou Lia do bloqueio. Foi assim que ela conseguiu provas para tocar o caso."),
            Pessoa.Lia when CostaCampaignConsequences.Decided(progresso, "cl2_12_equipe") =>
                L("You got Lia out, but didn't share the wiretap. She isn't available for the final crew.",
                  "Você tirou Lia do bloqueio, mas não mostrou a escuta. Ela não está disponível para a equipe final."),
            Pessoa.Lia when CostaCampaignConsequences.Decided(progresso, "cl2_12_negocio") =>
                L("You chose Rui at the blockade; Lia isn't available to handle the files.",
                  "Você escolheu Rui no bloqueio; Lia não está disponível para cuidar dos arquivos."),
            Pessoa.Lia => L("She tracks the courier under cover of the parade and follows evidence back to the newsroom.",
                "Ela rastreia o mensageiro sob a fachada do desfile e leva a investigação até a redação."),
            Pessoa.Celia when CostaCampaignConsequences.Decided(progresso, "cl2_07_equipe") =>
                L("You evacuated the crew. They can answer the next call.",
                  "Você evacuou a tripulação. Ela pode atender ao próximo chamado."),
            Pessoa.Celia when CostaCampaignConsequences.Decided(progresso, "cl2_07_negocio") =>
                L("You kept the cargo instead of securing the crew's support.",
                  "Você ficou com a carga em vez de garantir o apoio da tripulação."),
            Pessoa.Celia => L("Stranded on the pier. The crew has one boat left.",
                "Ficou presa no píer. Sobrou um barco para a tripulação."),
            Pessoa.Bento => L("Lia matched the call log with the recording: Bento called Varela after the detour.",
                "Lia cruzou o registro de chamadas com a gravação: Bento ligou pro Varela após o desvio."),
            Pessoa.Nelio => L("Two crates washed ashore with the same seal. Nélio says he loaded only one.",
                "Duas caixas deram na praia com o mesmo lacre. Nélio diz que só embarcou uma."),
            Pessoa.Iris => L("She prints the seals and knows where to find the carbon copy.",
                "Ela imprime os lacres e sabe onde achar a cópia em carbono."),
            Pessoa.Tome => L("He heard a distress call underneath the recording's engine noise.",
                "Ele ouviu um pedido de socorro por baixo do barulho do motor na gravação."),
            Pessoa.Gaspar => L("He provides the receiver for the same car that captured the recording.",
                "Ele fornece o receptor para o mesmo carro que captou a gravação."),
            _ => ""
        };
    }
}
