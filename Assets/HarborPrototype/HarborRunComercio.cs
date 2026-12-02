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

        private void LiberarMoradoresDaOrla()
        {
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
                harbor.Sign(CostaComercio.Nome(i), p + new Vector3(0, 1.93f, 1.62f), .42f, HarborBlockout.Mint);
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

        private void AnimarComercio()
        {
            for (int i = 0; i < moradoresDaBanca.Length; i++)
            {
                MoradorDaBanca morador = moradoresDaBanca[i];
                Vector3 ponto = CostaComercio.Pontos[i / 2];
                bool visivel = (ponto - followCamera.transform.position).sqrMagnitude < 35f * 35f;
                if (morador.corpo.Root.gameObject.activeSelf != visivel)
                {
                    morador.corpo.Root.gameObject.SetActive(visivel);
                    morador.caixa.SetActive(visivel && i % 2 == 1);
                }
                if (!visivel)
                    continue;
                float fase = Mathf.Repeat(Time.time + i * 2f, 9f);
                bool entrega = i % 2 == 1 && fase < 5f;
                float caminho = entrega ? Mathf.PingPong(fase, 2.5f) : 0f;
                morador.corpo.Root.SetPositionAndRotation(ponto + new Vector3(i % 2 == 0 ? -.65f : .7f + caminho, 0, 2.15f),
                    Quaternion.Euler(0, entrega ? (fase < 2.5f ? 90 : -90) : (i % 2 == 0 ? 90 : -90), 0));
                morador.corpo.Animate(entrega ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
                if (morador.caixa.activeSelf)
                    morador.caixa.transform.position = morador.corpo.Root.position + morador.corpo.Root.forward * .27f + Vector3.up * .89f;
            }
        }

        private bool UsarComercio()
        {
            comercioAberto = car == null ? CostaComercio.Perto(player.transform.position) : -1;
            if (comercioAberto < 0 || session.UsesChaosRounds)
                return false;
            OpenOverlay(FieldOverlay.Comercio);
            return true;
        }

        private void DesenharComercio()
        {
            int local = comercioAberto;
            var conta = session.Online ? session.ComercioRecebido : jobs.Account.comercio;
            int nivel = CostaComercio.Nivel(conta, local);
            long agora = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            DrawServiceFrame(CostaComercio.Nome(local), 270);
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
                if (CostaUi.Button(new Rect(22, 143, 270, 42), L($"Upgrade ${CostaComercio.Custo(conta, local)}", $"Melhorar ${CostaComercio.Custo(conta, local)}"), serviceButton))
                    acao = 1;
                GUI.enabled = enabled && agora >= conta.proximoAtendimento;
                string atendimento = agora >= conta.proximoAtendimento ? L("Serve customers", "Atender clientes") : $"⏱ {conta.proximoAtendimento - agora}s";
                if (CostaUi.Button(new Rect(314, 143, 270, 42), atendimento, serviceButton))
                    acao = 2;
            }
            GUI.enabled = enabled;
            EndServiceFrame();
            if (acao < 0)
                return;
            if (session.Online)
                session.Request("comercio_" + acao, local);
            else if (!jobs.Ledger.OperarComercio(jobs.Account, local, acao))
                ShowWorldNotice(L("The operation could not be completed", "Não foi possível concluir a operação"));
        }
    }
}
