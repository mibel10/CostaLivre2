using UnityEngine;

namespace CostaLivre;

// Apresentação real com os objetos de cena da bancada, sem câmera ou física.
internal sealed partial class CostaSideJobs
{
    internal static void TestarCenaDoServico()
    {
        static void Exigir(bool ok, string motivo)
        {
            if (!ok) throw new Exception("Cena do serviço: " + motivo);
        }

        Time.deltaTime = 1f/60f;
        var arte = new HarborBlockout();
        var pai = new GameObject("pai").transform;
        var servico = new CostaSideJobs(arte, pai);
        var baliza = servico.beacon;
        var corpo = servico.passageira.Root;
        var pessoa = corpo.gameObject;
        int Ativacoes() => pessoa.Ativacoes + baliza.Ativacoes;
        int inicio = Ativacoes();
        for (int i=0; i<1000; i++)
        {
            servico.Present();
            servico.Present(null, null);
        }
        Exigir(Ativacoes() == inicio && !baliza.activeSelf && !pessoa.activeSelf, "repouso local e remoto");

        var vista = new View { job = JobType.Delivery, target = new Vector3(5, 0, 7) };
        servico.Present(vista, null);
        var posicao = vista.target + Vector3.up * 1.4f;
        var marcador = baliza.transform;
        float angulo = marcador.eulerAngles.y;
        int escritas = marcador.Escritas;
        servico.Present();
        Exigir(baliza.activeSelf && !pessoa.activeSelf && Ativacoes() == inicio+1 &&
            marcador.position.Equals(posicao) && marcador.Escritas == escritas &&
            marcador.eulerAngles.y != angulo, "entrega gira sem reativar ou reposicionar");
        marcador.position += Vector3.forward;
        servico.Present();
        Exigir(marcador.position.Equals(posicao), "recupera posição de mundo");

        // A réplica pode reutilizar a mesma View. Não confundir igualdade
        // aproximada de Vector3 com permanência exata do alvo.
        vista.job = JobType.Taxi;
        vista.target.x = MathF.BitIncrement(vista.target.x);
        vista.passageiro = vista.target;
        servico.Present(vista, null);
        Exigir(pessoa.activeSelf && Ativacoes() == inicio+2 && marcador.position.x == vista.target.x &&
            corpo.position.Equals(vista.passageiro), "troca de serviço e correção mínima");
        escritas = corpo.Escritas;
        servico.Present();
        Exigir(escritas == corpo.Escritas, "espera não reescreve a raiz");
        vista.andando = true;
        vista.passageiro += Vector3.right;
        vista.passo = vista.passageiro + Vector3.right;
        servico.Present();
        Exigir(corpo.position.Equals(vista.passageiro) && corpo.eulerAngles.y != 0, "passo em andamento");
        vista.paymentPending = true;
        servico.Present();
        Exigir(!pessoa.activeSelf && baliza.activeSelf, "pagamento em confirmação");
        vista.paymentPending = false;
        servico.Present();
        Exigir(pessoa.activeSelf, "próxima corrida");
        servico.Present(null, null);
        servico.Cancel();
        Exigir(!pessoa.activeSelf && !baliza.activeSelf && Ativacoes() == inicio+6, "saída e cancelamento repetido");

        var escolta = new CostaSideJobs(arte, pai, replica: true);
        vista.historia = true;
        escolta.Present(vista, null);
        Exigir(escolta.beacon == null && escolta.PassageiroDaHistoria.Root.gameObject.activeSelf,
            "escolta sem marcador próprio");
        escolta.Cancel();
        Exigir(!escolta.passageira.Root.gameObject.activeSelf && !escolta.Active, "fim da escolta");
        Console.WriteLine("Táxi/entrega: repouso, baliza, passageira, pagamento, cancelamento e escolta.");
    }
}
