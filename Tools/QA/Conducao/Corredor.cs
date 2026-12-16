// O integrador e a escolha de direção são do jogo. Injeta-se somente o
// espaço disponível, sem tentar reproduzir os contatos da PhysX.
using UnityEngine;

namespace CostaLivre;

internal partial class CostaVehicle
{
    private (Vector3 Saida, bool LivreNoDestino)? corredorDoEnsaio;
    private int sondasDeEncaixe;
    private Vector3 ultimaDirecaoDeEncaixe;

    private bool PodeRestaurarEm(Vector3 p, Quaternion q, Collider colisor) =>
        Sondas.Reposicao != null ? CabeNaPoseReal(p, q, colisor) : corredorDoEnsaio?.LivreNoDestino == true;

    private void TestarSaidaComSobreposicao()
    {
        Vector3 origem = new(4f, 0f, -6f);
        var manejo = CategoryHandling(Style.Sedan);
        var balanco = Distribuicao(Style.Sedan);
        var parametros = new ParametrosDeMarcha(21f, 8f, 20f, 1.12f, 1f, 0f, false, false);
        foreach (float dt in new[] { .02f, 1f / 60f, 1f / 120f })
        foreach (float yaw in new[] { 0f, 90f, -90f, 180f })
        foreach (int sentido in new[] { -1, 1 })
        foreach (bool inverter in new[] { false, true })
        foreach (var piso in new[] { PisoDosEixos.Seco, new PisoDosEixos(.68f, .74f, .06f) })
        {
            var rumo = Quaternion.Euler(0f, yaw, 0f);
            Vector3 saida = rumo * Vector3.forward * sentido;
            speed = sentido * .10f;
            float volante = .3f;
            slip = .7f;
            var marcha = Integrar(manejo, balanco, parametros, piso, ref speed, ref volante, ref slip,
                dt, .3f, inverter ? -sentido : 0f, !inverter, false, 0f);
            string caso = $"dt {dt}, rumo {yaw}, sentido {sentido}, invertendo {inverter}, piso {piso.Medio}";
            Exigir(speed == 0f && marcha.Sentido == sentido && marcha.Distancia is > .00001f and < .001f,
                "último trecho registrado após zerar a velocidade: " + caso);
            corredorDoEnsaio = (saida, false);
            sondasDeEncaixe = 0;
            var (deslocamento, giro) = Desencaixar(origem, rumo, marcha, true);
            Exigir(giro == 0f && sondasDeEncaixe == 2 &&
                Vector3.Dot(ultimaDirecaoDeEncaixe, saida) >= .98f &&
                MathF.Abs(deslocamento.magnitude - marcha.Distancia) < .0000001f,
                "a parede não pode inverter o sentido do último trecho: " + caso);

            corredorDoEnsaio = (Vector3.zero, false);
            (deslocamento, giro) = Desencaixar(origem, rumo, marcha, true);
            Exigir(giro == 0f && deslocamento == Vector3.zero, "permanece parado se não existe passagem: " + caso);

            sondasDeEncaixe = 0;
            (deslocamento, giro) = Desencaixar(origem, rumo, marcha, false);
            Exigir(giro == marcha.Giro && sondasDeEncaixe == 0 && Vector3.Dot(deslocamento, saida) > 0f,
                "trajeto livre preserva o giro sem varredura extra: " + caso);

            // Quando já cabe na esquina, não descartar a rotação aceita.
            speed = sentido * 2.3f;
            marcha = Integrar(manejo, balanco, parametros, piso, ref speed, ref volante, ref slip,
                dt, .3f, sentido, false, false, 0f);
            corredorDoEnsaio = (saida, true);
            sondasDeEncaixe = 0;
            (deslocamento, giro) = Desencaixar(origem, rumo, marcha, true);
            Exigir(marcha.Distancia > .001f && giro == marcha.Giro && sondasDeEncaixe == 1 &&
                MathF.Abs(deslocamento.magnitude - marcha.Distancia) < .0000001f,
                "mantém a curva que já cabe fora da sobreposição: " + caso);
        }
        corredorDoEnsaio = null;
    }
}
