using System;
using CostaLivre;
using UnityEngine;

var cena = new HarborRun();
int n = 0;
void Igual(int recebido, int esperado)
{
    if (recebido != esperado) throw new Exception($"Esperado {esperado}, recebido {recebido}.");
    n++;
}
// 10 mil quadros sem pacote e com P1, P2 e duas prévias existentes.
for (int i = 0; i < 10000; i++)
{
    cena.Tick();
    Igual(cena.Cidade.Deslocamentos,0);
    Igual(Transform.Leituras,0);
    Igual(cena.AntigaPrevia.Chamadas,0);
}
cena.Ativar(true);
cena.Tick();
Igual(cena.Cidade.Deslocamentos,1);
Igual(Transform.Leituras,4);
Igual(cena.VeiculoP1.Estado,1);
Igual(cena.VeiculoP2.Estado,1);
Igual(cena.AntigaPrevia.Estado,1);
cena.Ativar(false);
cena.Tick();
Igual(cena.Cidade.LiberacoesComConteudo,1);
Igual(Transform.Leituras,4);
Igual(cena.VeiculoP1.Estado,0);
Igual(cena.VeiculoP2.Estado,0);
Igual(cena.AntigaPrevia.Estado,0);
Igual(cena.AntigaPrevia.Chamadas,2);
cena.Tick();
Igual(cena.AntigaPrevia.Chamadas,2);
cena.Ativar(true);
cena.Tick();
Igual(cena.Cidade.Deslocamentos,2);
Igual(Transform.Leituras,8);
Igual(cena.AntigaPrevia.Estado,1);
Console.WriteLine($"{n} verificações com os métodos reais: pacote desligado não consulta câmera nem reconfigura prévia; retorna ao normal ao desligar.");

namespace UnityEngine
{
    public struct Vector3 { }
    public class Transform
    {
        public static int Leituras;
        public Vector3 position { get { Leituras++; return default; } }
    }
    public class Vivo
    {
        public Transform transform { get; } = new();
        public bool isActiveAndEnabled { get; } = true;
        public static implicit operator bool(Vivo o) => o != null;
    }
}
namespace CostaLivre
{
    internal class HarborBlockout { internal bool PacoteHdAtivo, PacoteUltraAtivo; }
    internal class CostaVehicle
    {
        internal Transform Root { get; } = new();
        internal int Chamadas, Estado;
        internal void DefinirEsculturaHd(HarborBlockout _, bool ativa) { Chamadas++; Estado = ativa ? 1 : 0; }
    }
    internal class CidadeFalsa
    {
        internal int Deslocamentos, LiberacoesComConteudo;
        private bool conteudo;
        internal void LiberarBairrosUltra() { if (conteudo) LiberacoesComConteudo++; conteudo = false; }
        internal void AtualizarBairrosUltra(bool ativa, bool rede, Vector3 vista, Vector3? outra,
            Vector3? p1, Vector3? p2, float noite, bool pressao)
        {
            if (!ativa) throw new Exception("Verificação de posição acionada com pacote desligado.");
            Deslocamentos++;
            conteudo = true;
        }
    }
    internal class Sessao { public bool Online => false; public bool Hosting => false; public bool Connecting => false; public bool EmRetomada => false; }
    internal class Menu { public int PressaoGrafica => 0; public bool MemoriaPressionada => false; }
    public sealed partial class HarborRun
    {
        private readonly HarborBlockout harbor = new();
        private readonly CostaVehicle car = new(), carroP2 = new(), workshopModel = new(), vitrineDaCapa = new();
        private readonly CidadeFalsa city = new();
        private readonly Vivo followCamera = new(), secondCamera = new(), player = new(), secondPlayer = new();
        private readonly Sessao session = new();
        private readonly Menu menu = new();
        private readonly bool worldReady = true, blockingWorldLoad = false;
        private readonly float cityNight = 0;
        internal CostaVehicle VeiculoP1 => car;
        internal CostaVehicle VeiculoP2 => carroP2;
        internal CostaVehicle AntigaPrevia => workshopModel;
        internal CidadeFalsa Cidade => city;
        internal void Ativar(bool ativo) => harbor.PacoteHdAtivo = harbor.PacoteUltraAtivo = ativo;
        internal void Tick() { AtualizarGeometriaVeicularHd(); AtualizarBairrosUltra(); }
    }
}
