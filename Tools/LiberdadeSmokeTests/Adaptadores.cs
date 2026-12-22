// O livro, a campanha, os golpes, o arquivo e a garagem são os de produção.
// Sem Unity: JsonUtility usa System.Text.Json; estes tipos delimitam o mundo simulado.
using UnityEngine;
namespace CostaLivre
{
    internal static class CostaText { internal static string L(string en, string pt) => pt; }
    // Campanha e migração exercitam a bolsa real, sem carregar os balcões da cidade.
    // Se uma dessas rotas passar a depender de saques, falhe em vez de simular itens.
    internal static class CostaRobberies
    {
        internal readonly struct Site { internal int[] Produtos => throw new NotSupportedException(); }
        internal static Site[] Sites => throw new NotSupportedException("Balcões fora da bancada de campanha.");
    }
    // Só o tipo de modelo exigido pelo contrato da garagem; sem física.
    internal sealed partial class CostaVehicle
    {
        internal enum Style { Sedan, Caminhao, Guincho, Ambulancia }
    }
    internal sealed class HarborCharacter
    {
        internal enum Motion { Idle }
        internal Transform Root => throw new NotSupportedException();
        internal void Animate(Motion m, bool snap) => throw new NotSupportedException();
    }
    internal sealed class HarborBlockout
    {
        internal enum Finish { Standard, Metal }
        internal GameObject Part(Transform parent, PrimitiveType tipo, string nome, Vector3 p, Vector3 size, Color cor,
            Finish finish = Finish.Standard) => throw new NotSupportedException("Arte fora da bancada.");
        internal static readonly Color Mint = default, Amber = default;
        internal void Sign(string s, Vector3 p, float f, Color c) => throw new NotSupportedException();
        internal void Box(string s, Vector3 p, Vector3 v, Color c, bool bake) => throw new NotSupportedException();
        internal void VestirCena(HarborCharacter corpo, string molde, Color tinta) => throw new NotSupportedException();
        internal HarborCharacter Person(string s, Transform t, Vector3 p, Color c) => throw new NotSupportedException();
        internal static readonly Vector3 Cargo = new(17,0,12), Safehouse = new(-20,0,-11);
    }
    internal static class CostaBuildTuning { internal static Vector3 CityWorkshop = new(-40,0,51); }
    internal static class CostaCity
    {
        internal readonly record struct District(string Name, float Center);
        internal static readonly District[] Districts = { new("Calado",265), new("Vértice",495), new("Costa Rosa",721) };
        internal const float HighwayX = -30;
        internal static readonly Vector3 Museum = new(-99,0,98), Hotel = new(-55,0,56), Station = new(-54,0,99);
        internal static readonly Vector3[] Vendors = { new(-23,0,45), new(-83,0,132) };
        internal static readonly Vector3[] Estate = { new(-102,0,53), new(-102,0,141), new(-54,0,141) };
    }
    internal static class CostaPreferencias
    {
        internal static string GetString(string chave, string padrao) => padrao;
    }
    internal static class CostaSede { internal static bool Perto(Vector3 p, Vector3 m) => (p-m).sqrMagnitude <= 9f; }
    internal static class CostaJobs
    {
        internal static bool Near(Vector3 p, Vector3 m, float r)
        { float x=p.x-m.x,z=p.z-m.z; return x*x+z*z<=r*r; }
    }
    internal sealed class CostaCheckpoint
    {
        internal const string Livre = "modo_livre";
        public string node;
        public Vector3 position;
        public int vehicle = -1, health, healthMaximum;
        public float stamina;
        public double daylight;
        public long ordemGravacao, gravadoEmUtc;
        public bool atObjective, operacaoSalva, segundaFrente;
        public CostaCampaignExecution.State execution;
        internal bool Valid(string id) => id == node;
        internal bool EquivalenteNoModoLivre(CostaCheckpoint outro, bool mesmaInterrupcao = false) => false;
        internal CostaCheckpoint CopiarParaGravacao() => (CostaCheckpoint)MemberwiseClone();
    }
}

namespace UnityEngine { public enum PrimitiveType { Cube } }
