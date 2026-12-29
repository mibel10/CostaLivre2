using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int paginaDosAchados24;
        private readonly GameObject[] visuaisDosAchados24 = new GameObject[CostaLedger.TotalSegredos24];
        private float revisarAchadosApos24;
        private bool mostravaAchados24;

        private bool PodeConsultarAchados24 => ContextoCriativo23 &&
            !MissaoCriada23Ativa && !CorridaCriada23Ativa && jobs?.Account != null;
        private bool PodeColetarAchados24 => PodeConsultarAchados24 &&
            !inMenu && overlay == FieldOverlay.None && !pausedForFocus && !aplicativoSuspenso &&
            !photoActive && !vehicleMotion.Active && CurrentLift < 0 && CurrentSeat < 0 &&
            car == null && grounded && !ParkourActive;

        private void AtualizarVisuaisDosAchados24()
        {
            bool mostrar = PodeConsultarAchados24;
            if (!mostrar && !mostravaAchados24) return;
            float agora = Time.unscaledTime;
            if (mostrar == mostravaAchados24 && agora < revisarAchadosApos24) return;
            mostravaAchados24 = mostrar;
            revisarAchadosApos24 = agora + .35f;
            int mascara = mostrar ? jobs.Account.segredos24 : 0;
            var catalogo = CostaSegredos24.Todos;
            for (int i = 0; i < catalogo.Length; i++)
            {
                bool perto = mostrar && (mascara & (1 << i)) == 0 &&
                    (catalogo[i].Posicao - player.transform.position).sqrMagnitude <= 65f * 65f;
                var visual = visuaisDosAchados24[i];
                if (perto && visual == null)
                {
                    // Encaixe curto no piso real, sem reordenar pontos nem sorte.
                    if (!AssentarAchado24(catalogo[i].Posicao, out var chao)) continue;
                    visual = visuaisDosAchados24[i] = CostaSegredos24.CriarVisual(harbor, transform, i);
                    visual.transform.position = chao;
                }
                if (visual != null && visual.activeSelf != perto) visual.SetActive(perto);
            }
        }

        private bool AssentarAchado24(Vector3 origem, out Vector3 chao)
        {
            for (int i = 0; i < 17; i++)
            {
                float angulo = ((i - 1) % 8) * (Mathf.PI * .25f);
                float raio = i == 0 ? 0f : i <= 8 ? 1.25f : 2.5f;
                Vector3 p = origem + new Vector3(Mathf.Cos(angulo) * raio, .30f, Mathf.Sin(angulo) * raio);
                if (!TemPisoDeRetomada(p, out var piso) || piso.collider.attachedRigidbody != null ||
                    Mathf.Abs(piso.point.y - origem.y) > .65f ||
                    !TemEspacoDeRetomada(piso.point + Vector3.up * .025f))
                    continue;
                chao = piso.point;
                return true;
            }
            chao = default;
            return false;
        }

        private int AchadoAoAlcance24(Vector3 pessoa)
        {
            if (!PodeColetarAchados24) return -1;
            var lugares = CostaSegredos24.Todos;
            int jaVistos = jobs.Account.segredos24;
            float limite = 2.05f * 2.05f;
            int melhor = -1;
            for (int i = 0; i < lugares.Length; i++)
            {
                if ((jaVistos & (1 << i)) != 0) continue;
                var visual = visuaisDosAchados24[i];
                if (visual == null || !visual.activeInHierarchy) continue;
                var local = visual.transform.position;
                float dist = (local - pessoa).sqrMagnitude;
                if (dist > limite || Mathf.Abs(local.y - pessoa.y) > .85f) continue;
                // Uma caixa que estiver atrás de parede não captura a ação do jogador.
                if (Physics.Linecast(pessoa + Vector3.up * .85f, local + Vector3.up * .43f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                melhor = i;
                limite = dist;
            }
            return melhor;
        }

        private bool TentarColetarAchado24()
        {
            int i = AchadoAoAlcance24(player.transform.position);
            if (i < 0) return false;
            var local = CostaSegredos24.Todos[i];
            bool novoCarro = local.Veiculo >= 0 && (jobs.Account.ownedVehicles & (1 << local.Veiculo)) == 0;
            if (!jobs.Ledger.ResgatarSegredo24(jobs.Account, i, local.Premio, local.Veiculo))
            {
                ShowWorldNotice(L("Could not confirm the save. The cache remains here.",
                    "Não deu pra confirmar o salvamento. O achado continua aqui."));
                return true;
            }

            visuaisDosAchados24[i]?.SetActive(false);
            effects.Play(CostaEffects.Cue.Loot);
            string nome = L(local.NomeEn, local.NomePt);
            ShowWorldNotice(novoCarro
                ? L($"Found: {nome} · +${local.Premio:N0} · Vehicle added to garage",
                    $"Achado: {nome} · +${local.Premio:N0} · Veículo na garagem")
                : L($"Found: {nome} · +${local.Premio:N0}", $"Achado: {nome} · +${local.Premio:N0}"));
            return true;
        }

        private string DicaDoAchado24(Vector3 pessoa, string usar) => AchadoAoAlcance24(pessoa) >= 0
            ? textoConducao.Acao(usar, L("Inspect hidden cache", "Investigar esconderijo")) : "";

        private void AbrirCadernoDosAchados24()
        {
            if (PodeConsultarAchados24)
            {
                avisoPostalGps=null;
                avisoPostalGpsAte=0f;
                temSugestaoPostal=false;
                OpenOverlay(FieldOverlay.Achados24);
            }
        }

        private GUIStyle pistaDosAchados24;
        private readonly GUIContent conteudoDaPista24 = new();
        private readonly (string Texto, int FonteBase, int FonteAjustada, float Largura, float Altura)[] medidasDasPistas24 = new (string, int, int, float, float)[5];

        private void MostrarPistaDosAchados24(int linha, Rect area, string pista)
        {
            if (Event.current.type != EventType.Repaint) return;
            pistaDosAchados24 ??= new GUIStyle(serviceButton)
            {
                alignment = TextAnchor.MiddleLeft, wordWrap = true, padding = new RectOffset(),
                fontStyle = FontStyle.Normal
            };
            pistaDosAchados24.normal.textColor = CostaTvSettings.ContrasteNaTv ? Color.white : HarborHud.Muted;
            conteudoDaPista24.text = pista;
            int fonteBase = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ? 16 : 15;
            ref var medida = ref medidasDasPistas24[linha];
            if (medida.Texto != pista || medida.FonteBase != fonteBase ||
                medida.Largura != area.width || medida.Altura != area.height)
            {
                int fonte = fonteBase;
                pistaDosAchados24.fontSize = fonte;
                while (fonte > 12 && pistaDosAchados24.CalcHeight(conteudoDaPista24, area.width) > area.height)
                    pistaDosAchados24.fontSize = --fonte;
                medida = (pista, fonteBase, fonte, area.width, area.height);
            }
            pistaDosAchados24.fontSize = medida.FonteAjustada;
            GUI.Label(area, conteudoDaPista24, pistaDosAchados24);
        }

        private int PostaisNoSave => session?.Online == false && jobs?.Account?.key == "solo" ? CostaFotografia.NormalizarPostais(jobs.Account.postaisFoto) : 0;
        private int MascaraDosPostaisDaConta => PostaisNoSave | CostaFotografia.MascaraDoAlbum(postaisDaSessao,
            contaDosPostais, slotDosPostais, jobs?.Account, CostaSlots.Atual);

        private static string PistaDoPostal(int id) => id switch
        {
            0 => L("Near the beach, frame the copper lighthouse.", "Perto da praia, enquadre o Farol do Cobre."),
            1 => L("Find the big wheel beside the park.", "Procure a roda-gigante junto ao parque."),
            2 => L("Follow the morro rooftops to the lookout sign.", "Suba o morro até a placa do Mirante das Lajes."),
            3 => L("In Calado, photograph the depot sign.", "Em Calado, fotografe a placa do entreposto."),
            4 => L("At the Breeze Grove, frame the bronze rings.", "No Bosque da Brisa, fotografe os anéis de latão."),
            5 => L("At Ribbon Park, look for the two giant sails.", "No Parque das Fitas, procure as duas velas gigantes."),
            6 => L("In Vértice, frame the Axis Gallery entrance sign.", "Em Vértice, enquadre a placa da Galeria do Eixo."),
            7 => L("In Costa Rosa, photograph the Nácar Resort sign.", "Em Costa Rosa, fotografe a placa do Resort Nácar."),
            _ => ""
        };

        private string avisoPostalGps;
        private float avisoPostalGpsAte;
        private static Vector3 DestinoPostalNoChao(int id) => id switch
        {
            0 => CostaCity.VisitaFarol,
            1 => CostaCity.ParkGate,
            2 => CostaCity.MiranteDasLajes,
            3 => CostaCity.EntradaTerminalCalado,
            4 => CostaCity.VisitaDaAlameda(1),
            5 => CostaCity.VisitaDaAlameda(2),
            6 => CostaCity.MarcoDoEixoCorporativoVertice,
            7 => CostaCity.PlacaParaPostalVice + new Vector3(0,-3.16f,-3.6f),
            _ => default
        };

        private void AvisarGpsPostal(CostaFotografia.BloqueioPostal motivo)
        {
            avisoPostalGps=CostaFotografia.MensagemGpsPostal(motivo,Portuguese);
            avisoPostalGpsAte=Time.unscaledTime+3f;
        }

        private void MarcarGpsDoPostal(int id)
        {
            if (cityMap == null || player == null)
            { AvisarGpsPostal(CostaFotografia.BloqueioPostal.MapaIndisponivel); return; }
            var rota = RotaVisualDaPartida(null);
            Vector3 destino = DestinoPostalNoChao(id);
            Vector3 origem=player.transform.position;
            bool estaNaIlha = CostaArquipelago.Ilha.Contains(new Vector2(origem.x,origem.z));
            bool mesmaMargem = estaNaIlha == CostaArquipelago.Ilha.Contains(new Vector2(destino.x,destino.z));
            bool contexto=PodeConsultarAchados24 && overlay==FieldOverlay.Achados24 && !inMenu && !pursuit && wantedLevel==0;
            int mascara = MascaraDosPostaisDaConta;
            bool temMarcador = cityMap.Waypoint.HasValue, temObjetivo = rota.Obrigatorio.HasValue||rota.Missao.HasValue;
            var etapa = CostaFotografia.PrepararRotaPostal(id,mascara,contexto,temMarcador,temObjetivo,mesmaMargem);
            if (etapa == CostaFotografia.RotaPostal.Bloqueada)
            {
                AvisarGpsPostal(CostaFotografia.MotivoGpsPostal(id,mascara,contexto,temMarcador,temObjetivo));
                return;
            }
            bool atravessar = etapa==CostaFotografia.RotaPostal.Travessia;
            if (atravessar) destino = estaNaIlha ? CostaArquipelago.Atracadouro : CostaArquipelago.Porto;
            if (!cityMap.Marcar(destino,(atravessar ? L("Crossing for: ","Travessia para: ") :
                L("Photo spot: ","Local do postal: ")) + NomeDoPostal(id)))
            {
                AvisarGpsPostal(CostaFotografia.BloqueioPostal.DestinoInvalido);
                return;
            }
            CloseOverlay();
            ShowWorldNotice(atravessar ? L("Cross first, then mark this postcard again.", "Faça a travessia e marque o postal de novo.") :
                L("Photo landmark marked. Find your framing from there.", "Local do postal marcado. Enquadre a partir dali."));
        }

        private (Vector3 Origem,int Mascara) chaveDaSugestaoPostal;
        private bool temSugestaoPostal, sugestaoCruzaMargem;
        private int sugestaoPostal;
        private (int Id,bool Travessia,bool Pt) chaveTituloPostal;
        private string tituloDaSugestaoPostal;

        private int SugerirPostal(int mascara)
        {
            if(player==null||cityMap==null)return -1;
            Vector3 origem=player.transform.position;
            if(temSugestaoPostal&&chaveDaSugestaoPostal.Origem.Equals(origem)&&chaveDaSugestaoPostal.Mascara==mascara)
                return sugestaoPostal;
            bool ilha=CostaArquipelago.Ilha.Contains(new Vector2(origem.x,origem.z));
            System.Span<CostaFotografia.CandidatoPostal> candidatos=stackalloc CostaFotografia.CandidatoPostal[CostaFotografia.TotalPostais];
            for(int i=0;i<candidatos.Length;i++)
            {
                Vector3 destino=DestinoPostalNoChao(i);
                bool mesma=ilha==CostaArquipelago.Ilha.Contains(new Vector2(destino.x,destino.z));
                bool valido=CostaRadar.DestinoRepresentavel(destino.x,destino.y,destino.z);
                candidatos[i]=new((origem-destino).sqrMagnitude,mesma,valido);
            }
            sugestaoPostal=CostaFotografia.ProximoPostal(mascara,candidatos);
            sugestaoCruzaMargem=sugestaoPostal>=0&&!candidatos[sugestaoPostal].MesmaMargem;
            chaveDaSugestaoPostal=(origem,mascara);
            temSugestaoPostal=true;
            return sugestaoPostal;
        }

        private string TituloDoProximoPostal(int mascara)
        {
            int id=SugerirPostal(mascara);
            if(id<0)return L("How to collect","Como colecionar");
            var chave=(id,sugestaoCruzaMargem,Portuguese);
            if(tituloDaSugestaoPostal==null||chaveTituloPostal!=chave)
            {
                chaveTituloPostal=chave;
                tituloDaSugestaoPostal=(sugestaoCruzaMargem?L("Crossing: ","Travessia: "):L("Nearby: ","Próximo: "))+NomeDoPostal(id);
            }
            return tituloDaSugestaoPostal;
        }

        private void MarcarProximoPostal()
        {
            if(player==null||cityMap==null)
            { AvisarGpsPostal(CostaFotografia.BloqueioPostal.MapaIndisponivel); return; }
            int id=SugerirPostal(MascaraDosPostaisDaConta);
            if(id>=0)MarcarGpsDoPostal(id); // Ainda revalida contexto e GPS.
            else AvisarGpsPostal(CostaFotografia.BloqueioPostal.ColetadoOuInvalido);
        }

        private void DesenharPaginaDosPostais(int mascara, int pagina)
        {
            int total = CostaFotografia.ContarPostais(mascara);
            int climas=CostaFotografia.TemasVisitados(MascaraDoTempoDaFoto);
            menu.GaragemTexto(new Rect(20,50,405,24),
                L($"Postcards {total}/{CostaFotografia.TotalPostais} · Weather {climas}/4 (session)",
                  $"Postais {total}/{CostaFotografia.TotalPostais} · Climas {climas}/4 (sessão)"),destaque:true);
            for (int linha = 0; linha < 4; linha++)
            {
                int id = pagina*4+linha;
                if (id >= CostaFotografia.TotalPostais) break;
                float y = 81 + 55 * linha;
                bool coletado = (mascara & (1 << id)) != 0;
                menu.GaragemCartao(new Rect(14, y, 588, 54));
                menu.GaragemTexto(new Rect(25, y + 1, coletado ? 566 : 445, 23), NomeDoPostal(id), destaque: true);
                if (!coletado && menu.GaragemBotao(new Rect(480,y+7,111,40),"GPS",24110+id,centralizar:true))
                {
                    MarcarGpsDoPostal(id);
                    return;
                }
                MostrarPistaDosAchados24(linha, new Rect(25, y + 24, coletado ? 566 : 445, 29), coletado
                    ? (PostaisNoSave & (1 << id)) != 0 ? L("Collected · saved", "Colecionado · gravado")
                        : L("Photo saved this session", "Foto salva nesta sessão") : PistaDoPostal(id));
            }
            menu.GaragemCartao(new Rect(14, 301, 588, 54));
            bool sugerir=total<CostaFotografia.TotalPostais;
            float largura=sugerir?398f:566f;
            menu.GaragemTexto(new Rect(25,302,largura,23),sugerir?
                TituloDoProximoPostal(mascara):L("Collection complete!","Coleção completa!"),destaque:true);
            MostrarPistaDosAchados24(4,new Rect(25,326,largura,29),Time.unscaledTime<avisoPostalGpsAte&&
                !string.IsNullOrEmpty(avisoPostalGps)?avisoPostalGps:L("GPS marks the vicinity. Frame and save a photo.",
                "GPS indica o local. Enquadre e salve uma foto."));
            if(sugerir&&menu.GaragemBotao(new Rect(431,307,160,43),L("Nearest GPS","GPS mais próximo"),24121,centralizar:true))
            {
                MarcarProximoPostal();
                return;
            }
        }

        private void DesenharCadernoDosAchados24()
        {
            DrawServiceFrame(L("WATERFRONT FIELD NOTES", "CADERNO DE ACHADOS DA COSTA"), 420, rodape: true, temaPausa: true);
            try
            {
                if (overlay != FieldOverlay.Achados24 || !PodeConsultarAchados24) return;
                const int porPagina = 5;
                var locais = CostaSegredos24.Todos;
                int mascara = jobs.Account.segredos24, encontrados = 0;
                for (int i = 0; i < locais.Length; i++)
                    if ((mascara & (1 << i)) != 0) encontrados++;
                int album = CostaFotografia.PaginaDoAlbum(locais.Length, porPagina);
                int paginas = album + CostaFotografia.PaginaDoAlbum(CostaFotografia.TotalPostais,4);
                paginaDosAchados24 = Mathf.Clamp(paginaDosAchados24, 0, paginas - 1);
                bool noAlbum = paginaDosAchados24 >= album;
                int postais = CostaFotografia.ContarPostais(MascaraDosPostaisDaConta);
                if (menu.GaragemBotao(new Rect(436, 49, 163, 29), noAlbum ? L("Discoveries", "Achados") :
                    L($"Postcards {postais}/{CostaFotografia.TotalPostais}", $"Postais {postais}/{CostaFotografia.TotalPostais}"),
                    24103, centralizar: true))
                {
                    paginaDosAchados24 = noAlbum ? 0 : album;
                    return;
                }
                if (noAlbum)
                    DesenharPaginaDosPostais(MascaraDosPostaisDaConta,paginaDosAchados24-album);
                else
                {
                    menu.GaragemTexto(new Rect(20, 50, 405, 24),
                        L($"{encontrados}/{locais.Length} discoveries · no GPS",
                            $"{encontrados}/{locais.Length} achados · sem GPS"), destaque: true);
                    for (int linha = 0; linha < porPagina; linha++)
                    {
                        int i = paginaDosAchados24 * porPagina + linha;
                        if (i >= locais.Length) break;
                        var lugar = locais[i];
                        bool achado = (mascara & (1 << i)) != 0;
                        float y = 81 + 55 * linha;
                        menu.GaragemCartao(new Rect(14, y, 588, 54));
                        string nome = achado ? L(lugar.NomeEn, lugar.NomePt) :
                            lugar.Veiculo >= 0 ? L("Vehicle rumor", "Rumor de veículo") : L("Coastal cache", "Esconderijo da costa");
                        menu.GaragemTexto(new Rect(25, y + 1, 566, 23), $"{i + 1:D2} · {nome}", destaque: true);
                        MostrarPistaDosAchados24(linha, new Rect(25, y + 24, 566, 29), achado
                            ? L("Discovered and saved", "Descoberto e salvo") : L(lugar.PistaEn, lugar.PistaPt));
                    }
                }
                if (overlay != FieldOverlay.Achados24) return;
                if (menu.GaragemBotao(new Rect(16, 365, 160, 40), L("Previous", "Anterior"), 24101, centralizar: true))
                    paginaDosAchados24 = (paginaDosAchados24 + paginas - 1) % paginas;
                menu.GaragemTexto(new Rect(241, 373, 150, 26),
                    L($"Page {paginaDosAchados24 + 1}/{paginas}", $"Página {paginaDosAchados24 + 1}/{paginas}"));
                if (menu.GaragemBotao(new Rect(440, 365, 160, 40), L("Next", "Próxima"), 24102, centralizar: true))
                    paginaDosAchados24 = (paginaDosAchados24 + 1) % paginas;
            }
            finally { EndServiceFrame(); }
        }
    }
}
