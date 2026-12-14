using System;
using CostaLivre;

int falhas = CostaSession.RodarCenarios(args);
return falhas == 0 ? 0 : 1;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal static int RodarCenarios(string[] filtro)
        {
            int erros = 0, executados = 0;
            void Rodar(string nome, Action teste)
            {
                if (filtro.Length > 0 && Array.IndexOf(filtro, nome) == -1) return;
                executados++;
                try { teste(); Console.WriteLine("OK " + nome); }
                catch (Exception e) { Console.Error.WriteLine("FALHOU " + nome + ": " + e); erros++; }
            }

            Console.WriteLine("Integração .NET/CostaSession, protocolo " + Protocol +
                ", TCP privado em um processo. Sem Player, cena, física ou JsonUtility da Unity.");
            Rodar("carona", TestarCarona);
            Rodar("entrega", TestarEntrega);
            Rodar("equipe", TestarEquipe);
            Rodar("recibos", TestarRecibos);
            Rodar("sprint", () => TestarChegada(CostaModosDeCorrida.Sprint));
            Rodar("circuito", () => TestarChegada(CostaModosDeCorrida.Circuito));
            Rodar("tempo", () => TestarChegada(CostaModosDeCorrida.Tempo));
            if (executados == 0) throw new ArgumentException("Nenhum cenário selecionado.");
            Console.WriteLine($"{executados-erros}/{executados} cenários; {Laboratorio.conexoes} conexões iniciais, " +
                $"{Laboratorio.retomadas} retomadas confirmadas, {Laboratorio.quadros} passos de rede.");
            return erros;
        }
    }
}
