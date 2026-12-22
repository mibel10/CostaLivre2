using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int comercioAberto;
        private struct MoradorDaBanca
        {
            internal HarborCharacter corpo;
            internal GameObject caixa;
        }

        private readonly MoradorDaBanca[] moradoresDaBanca = new MoradorDaBanca[6];
        private HarborCharacter clienteNaVaranda;

        private void LiberarMoradoresDaOrla()
        {
            clienteNaVaranda?.Release();
            foreach (var morador in moradoresDaBanca)
                morador.corpo?.Release();
            if (testemunhasDaOrla != null)
                foreach (var testemunha in testemunhasDaOrla)
                    testemunha?.Release();
        }

        private void MontarComercio()
        {
            for (int i = 0; i < CostaComercio.Pontos.Length; i++)
            {
                Vector3 p = CostaComercio.Pontos[i];
                harbor.Box("Balcão do comércio", p + new Vector3(0, .51f, 1.6f), new(2.4f, 1.02f, .55f), new(.46f, .32f, .20f), true);
                if (i == 0) MontarLanchonete(p);
                else harbor.Sign(CostaComercio.Nome(i), p + new Vector3(0, 1.93f, 1.62f), .42f, HarborBlockout.Mint);
                for (int lado = 0; lado < 2; lado++)
                {
                    HarborCharacter pessoa = harbor.Person("Morador da banca", transform, p, lado == 0 ? HarborBlockout.Amber : HarborBlockout.Mint);
                    var caixa = harbor.Box("Encomenda", Vector3.zero, new(.34f, .28f, .24f), new(.56f, .41f, .25f), bake: false);
                    moradoresDaBanca[2 * i + lado] = new MoradorDaBanca { corpo = pessoa, caixa = caixa };
                    pessoa.Root.gameObject.SetActive(false);
                    caixa.SetActive(false);
                }
            }
        }

        private void MontarLanchonete(Vector3 p)
        {
            Color verde = new(.06f, .31f, .30f), creme = new(1f, .91f, .73f), coral = new(.95f, .32f, .19f);
            // A varanda começa 9 m após o meio-fio e não intercepta o posto de
            // venda a oeste. A circulação entre o atendimento e as mesas fica livre.
            harbor.BatchDecoration(p + new Vector3(0, .012f, .60f), new(9.5f, .024f, 6.1f), new(.64f, .55f, .42f));
            city.VenueLighting.Add(transform, new Bounds(p + new Vector3(0, 1.30f, .96f), new(5.1f, 2.6f, 4.6f)),
                new(1f, .79f, .54f), new(.46f, .84f, .78f), 3.1f, 17, 6);
            clienteNaVaranda = harbor.Person("Cliente da varanda", transform, p + new Vector3(-3.4f, 0, -1.65f), coral);
            clienteNaVaranda.Root.rotation = Quaternion.identity;
            clienteNaVaranda.Root.gameObject.SetActive(false);
            harbor.Box("Parede da cozinha", p + new Vector3(0, 1.4f, 3.4f), new(4.5f, 2.8f, .2f), verde, true);
            harbor.Box("Bancada de pedra", p + new Vector3(0, 1.05f, 1.6f), new(3.4f, .13f, .8f), creme, true);
            harbor.Box("Cobertura", p + new Vector3(0, 2.87f, 2.25f), new(4.8f, .17f, 2.7f), verde, true);
            harbor.MarcarAbrigo(p + new Vector3(0, 2.87f, 2.25f), 4.8f, 2.7f);
            for (int j = -5; j <= 5; j++)
            {
                Color faixa = j % 2 == 0 ? creme : coral;
                harbor.BatchDecoration(p + new Vector3(j * .43f, 2.64f, .57f), new(.43f, .12f, 1.25f), faixa);
                harbor.BatchDecoration(p + new Vector3(j * .43f, 2.51f, -.03f), new(.43f, .22f, .06f), faixa);
            }
            harbor.Box("Letreiro", p + new Vector3(0, 3.16f, .93f), new(4.55f, .64f, .16f), verde);
            harbor.Sign("BRISA  •  LANCHES", p + new Vector3(0, 3.17f, .83f), .18f, creme);
            harbor.NeonTrim(p + new Vector3(0, 2.85f, .81f), new(4.6f, .055f, .08f), HarborBlockout.Amber);
            harbor.Box("Cardápio", p + new Vector3(0, 2.13f, 3.25f), new(3.5f, .65f, .08f), new(.045f, .12f, .14f));
            harbor.Sign($"PASTEL   {CostaComercio.PrecoLanche(CostaComercio.Pastel)}     SUCO   {CostaComercio.PrecoLanche(CostaComercio.Suco)}",
                p + new Vector3(0, 2.13f, 3.19f), .12f, creme);
            harbor.NeonTrim(p + new Vector3(0, 2.74f, 1.82f), new(2.64f,.06f,.10f), creme);
            harbor.BatchDecoration(p + new Vector3(-1.18f, 1.23f, 1.56f), new(.48f,.23f,.39f), verde);
            for (int i = 0; i < 3; i++)
                harbor.BatchDecoration(p + new Vector3(.78f + i*.21f, 1.23f, 1.57f), new(.14f,.23f,.14f), i == 1 ? creme : coral);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                harbor.Box("Pilar da banca", p + new Vector3(2.1f * lado, 1.4f, 1.33f), new(.15f, 2.8f, .15f), verde, true);
                Vector3 mesa = p + new Vector3(3.4f * lado, 0, -.65f);
                harbor.Box("Mesa da orla", mesa + Vector3.up * .71f, new(1.1f, .1f, 1.1f), creme, true);
                harbor.Box("Haste", mesa + Vector3.up * 1.17f, new(.1f, 2.34f, .1f), verde, true);
                harbor.MarcarAbrigo(mesa + Vector3.up * 2.28f, 2.25f, 2.25f);
                harbor.BatchDecoration(mesa + Vector3.up * 2.28f, new(2.25f, .09f, 2.25f), coral);
                harbor.BatchDecoration(mesa + Vector3.up * 2.38f, new(1.48f, .12f, 1.48f), creme);
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 banco = mesa + Vector3.forward * z;
                    harbor.Box("Banco da varanda", banco + Vector3.up * .23f, new(.46f, .46f, .45f), verde, true);
                    harbor.Box("Encosto da varanda", banco + new Vector3(0, .67f, .19f * z), new(.46f, .44f, .08f), verde, true);
                }
            }
        }

        private void AnimarComercio()
        {
            for (int i = 0; i < moradoresDaBanca.Length; i++)
            {
                MoradorDaBanca morador = moradoresDaBanca[i];
                Vector3 ponto = CostaComercio.Pontos[i / 2];
                bool visivel = (ponto - followCamera.transform.position).sqrMagnitude < 35f * 35f;
                if (i == 0 && clienteNaVaranda != null)
                {
                    if (clienteNaVaranda.Root.gameObject.activeSelf != visivel)
                        clienteNaVaranda.Root.gameObject.SetActive(visivel);
                    if (visivel) clienteNaVaranda.Sit();
                }
                if (morador.corpo.Root.gameObject.activeSelf != visivel)
                {
                    morador.corpo.Root.gameObject.SetActive(visivel);
                    morador.caixa.SetActive(visivel && i % 2 == 1);
                }
                if (!visivel)
                    continue;
                float fase = Mathf.Repeat(Time.time + i * 2f, 9f);
                if (i < 2)
                {
                    morador.caixa.SetActive(false);
                    morador.corpo.Root.SetPositionAndRotation(ponto + new Vector3(i == 0 ? -.48f : .97f, 0, i == 0 ? 2.32f : .62f),
                        Quaternion.Euler(0, i == 0 ? 158 : -27, 0));
                    morador.corpo.Animate(HarborCharacter.Motion.Idle);
                    continue;
                }
                bool entrega = i % 2 == 1 && fase < 5f;
                float caminho = entrega ? Mathf.PingPong(fase, 2.5f) : 0f;
                morador.corpo.Root.SetPositionAndRotation(ponto + new Vector3(i % 2 == 0 ? -.65f : .7f + caminho, 0, 2.15f),
                    Quaternion.Euler(0, entrega ? (fase < 2.5f ? 90 : -90) : (i % 2 == 0 ? 90 : -90), 0));
                morador.corpo.Animate(entrega ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
                if (morador.caixa.activeSelf)
                    morador.caixa.transform.position = morador.corpo.Root.position + morador.corpo.Root.forward * .27f + Vector3.up * .89f;
            }
        }

        // Atender pela rua usa exatamente a mesma venda e o mesmo cooldown global
        // do balcão, sem remover o menu normal nem criar uma segunda fonte de renda.
        private bool PodeAtenderNaRua(int local) => local >= 0 && Lazer22Livre && car == null &&
            grounded && !Sliding && rollClock <= 0f && !photoActive && !trocandoSlot &&
            !pursuit && wantedLevel == 0 && jobs?.Account != null &&
            CostaComercio.Nivel(jobs.Account.comercio, local) > 0;

        private string DicaDoAtendimentoNaRua(int local, string usar, string menu = null)
        {
            if (!PodeAtenderNaRua(local)) return null;
            if (!crouching)
                return textoConducao.Acao(usar, (menu ?? CostaComercio.Nome(local)) + L(" · Crouch to serve", " · Agache para atender"));
            var conta = jobs.Account;
            long agora = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int valor = CostaComercio.ValorAtendimento(conta.comercio, conta.cash, local, agora);
            return valor > 0 ? textoConducao.Acao(usar, L($"Serve at the counter · +${valor}", $"Atender no balcão · +${valor}")) :
                agora < conta.comercio.proximoAtendimento ? L("Waiting for the next customers", "Esperando os próximos clientes") :
                L("No service available", "Atendimento indisponível");
        }

        private bool TentarAtenderNaRua(int local)
        {
            if (!crouching || !PodeAtenderNaRua(local)) return false;
            var conta = jobs.Account;
            if (!jobs.Ledger.OperarComercio(conta, local, 2))
            {
                ShowWorldNotice(System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() < conta.comercio.proximoAtendimento
                    ? L("Waiting for the next customers.", "Esperando os próximos clientes.")
                    : L("Service could not be completed.", "Não foi possível atender."));
                return true;
            }
            effects.Play(CostaEffects.Cue.Sale, .26f);
            ShowWorldNotice(L("Customers served.", "Clientes atendidos."));
            return true;
        }

        private int bancasApresentadas;
        private bool UsarComercio()
        {
            comercioAberto = car == null ? CostaComercio.Perto(player.transform.position) : -1;
            if (comercioAberto < 0 || session.UsesChaosRounds)
                return false;
            int indice = comercioAberto;
            if (TentarAtenderNaRua(indice)) return true;
            if ((bancasApresentadas & (1 << indice)) == 0 &&
                ConversarComMorador("banca_" + indice, moradoresDaBanca[2 * indice].corpo, () =>
                {
                    if (CostaComercio.Perto(player.transform.position) == indice)
                        OpenOverlay(FieldOverlay.Comercio);
                }))
            {
                bancasApresentadas |= 1 << indice;
                return true;
            }
            OpenOverlay(FieldOverlay.Comercio);
            return true;
        }

        private void DesenharComercio()
        {
            int local = comercioAberto;
            var conta = session.Online ? session.ComercioRecebido : jobs.Account.comercio;
            int nivel = CostaComercio.Nivel(conta, local);
            long agora = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool lanche = local == 0;
            bool frete = lanche && OferecerFrete && !FreteEmReplay && grounded && !vehicleMotion.Active;
            DrawServiceFrame(CostaComercio.Nome(local), frete ? 362 : lanche ? 308 : 270);
            GUI.Label(new Rect(22, 67, 568, 28), L($"Customers {conta.clientes} · Total sales ${conta.vendas:N0}", $"Clientes {conta.clientes} · Vendas totais ${conta.vendas:N0}"));
            GUI.Label(new Rect(22, 100, 568, 28), L($"Level {nivel}/3", $"Nível {nivel}/3"));
            bool enabled = GUI.enabled;
            int acao = -1;
            if (nivel == 0)
            {
                GUI.enabled = enabled && CurrentCash >= CostaComercio.Precos[local] &&
                    (local == 0 || CostaComercio.Nivel(conta, local - 1) >= 2 && conta.clientes >= local * 5);
                if (CostaUi.Button(new Rect(22, 143, 290, 42), L($"Open for ${CostaComercio.Precos[local]}", $"Abrir por ${CostaComercio.Precos[local]}"), serviceButton))
                    acao = 0;
                if (local > 0)
                    GUI.Label(new Rect(22, 198, 566, 27), L($"Requires the previous store at level 2 and {local * 5} customers", $"Requer loja anterior no nível 2 e {local * 5} clientes"));
            }
            else
            {
                GUI.enabled = enabled && nivel < 3 && CurrentCash >= CostaComercio.Custo(conta, local);
                string melhoria = nivel >= 3 ? L("Max level reached", "Nível máximo atingido") :
                    L($"Upgrade ${CostaComercio.Custo(conta, local)}", $"Melhorar ${CostaComercio.Custo(conta, local)}");
                if (CostaUi.Button(new Rect(22, 143, 270, 42), melhoria, serviceButton))
                    acao = 1;
                bool atendimentoPronto = agora >= conta.proximoAtendimento;
                GUI.enabled = enabled && atendimentoPronto;
                string atendimento = atendimentoPronto ? L("Serve customers", "Atender clientes") :
                    L($"Next customers in {conta.proximoAtendimento - agora}s",
                        $"Próximos clientes em {conta.proximoAtendimento - agora}s");
                if (CostaUi.Button(new Rect(314, 143, 270, 42), atendimento, serviceButton))
                    acao = 2;
            }
            if (lanche)
            {
                int vida = session.Online ? session.Local.health : encounter.Health;
                bool precisa = CostaComercio.PrecisaLanche(vida, session.Online ? CostaEncounter.VidaPadrao : encounter.MaximumHealth,
                    stamina, MaxStamina);
                bool liberado = precisa && agora >= conta.proximoLanche && car == null &&
                    CostaComercio.Perto(player.transform.position) == 0;
                GUI.enabled = enabled;
                GUI.Label(new Rect(22, 191, 568, 31), !precisa ? L("Full health and stamina", "Vida e fôlego completos") :
                    agora < conta.proximoLanche ? L($"Preparing · {conta.proximoLanche-agora}s", $"Preparando · {conta.proximoLanche-agora}s") :
                    L("Order at the counter · Restores stamina", "Pedir no balcão · Recupera fôlego"));
                void Pedido(int item, string nome, float x)
                {
                    int preco = CostaComercio.PrecoLanche(item);
                    GUI.enabled = enabled && liberado && CurrentCash >= preco;
                    if (CostaUi.Button(new Rect(x, 228, 272, 46),
                        $"{nome} · ${preco}  (+{CostaComercio.VidaLanche(item)} HP)", serviceButton))
                        acao = item;
                }
                Pedido(CostaComercio.Pastel, L("Pastry", "Pastel"), 22);
                Pedido(CostaComercio.Suco, L("Juice", "Suco"), 312);
                GUI.enabled = enabled;
                if (frete && CostaUi.Button(new Rect(22, 291, 562, 46), L("Last Delivery", "Último Frete"), serviceButton))
                    OpenOverlay(FieldOverlay.Frete);
            }
            GUI.enabled = enabled;
            EndServiceFrame();
            if (acao < 0 || overlay != FieldOverlay.Comercio || car != null ||
                CostaComercio.Perto(player.transform.position) != local)
                return;
            if (acao is CostaComercio.Pastel or CostaComercio.Suco)
            {
                if (session.Online)
                    session.PedirLanche(acao, CurrentCash, conta.proximoLanche);
                else if (jobs.Ledger.OperarComercio(jobs.Account, local, acao, CurrentCash, conta.proximoLanche))
                {
                    encounter.RestoreHealth(CostaComercio.VidaLanche(acao));
                    stamina = MaxStamina;
                    effects.Play(CostaEffects.Cue.Purchase, .48f);
                    ShowWorldNotice(L("Order served.", "Pedido servido."));
                }
                else ShowWorldNotice(L("Order failed.", "Não foi possível concluir o pedido."));
                CloseOverlay();
                return;
            }
            if (session.Online)
                session.Request("comercio_" + acao, local);
            else if (!jobs.Ledger.OperarComercio(jobs.Account, local, acao))
                ShowWorldNotice(L("The operation could not be completed", "Não foi possível concluir a operação"));
            else
                effects.Play(acao == 2 ? CostaEffects.Cue.Sale : CostaEffects.Cue.Purchase, .26f);
        }
    }
}
