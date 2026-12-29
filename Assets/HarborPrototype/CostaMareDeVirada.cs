using System;
using UnityEngine;
using static CostaLivre.CostaCampaign;
using static CostaLivre.CostaCampaign.StageType;

namespace CostaLivre
{
    internal static class CostaPlanoDoCais
    {
        internal const float Duracao = 8.4f;
        internal static bool PodePular(float tempo) => tempo > .65f;

        // O relógio da câmera não depende do timeScale da simulação. O
        // chamador só avança a cena em foco e fora dos menus.
        internal static bool Encerrar(float tempo, bool pular) =>
            !float.IsFinite(tempo) || tempo >= Duracao || pular && PodePular(tempo);

        internal static float Avanco(float t, float inicio, float fim)
        {
            float x = Math.Clamp((t - inicio) / (fim - inicio), 0f, 1f);
            return x * x * (3f - 2f * x);
        }

        // O cruzamento da rota é um segmento curto, não um disco amostrado
        // somente no fim do quadro. Não aceite saltos de posição como condução.
        internal static bool Cruzou(float x0, float z0, float x1, float z1, float x, float z)
        {
            float dx = x1 - x0, dz = z1 - z0;
            float d2 = dx * dx + dz * dz;
            float u = d2 < .0001f || d2 > 18f * 18f ? 1f :
                Math.Clamp(((x - x0) * dx + (z - z0) * dz) / d2, 0f, 1f);
            float a = x0 + u * dx - x, b = z0 + u * dz - z;
            return a * a + b * b <= 64f;
        }

        internal static float InicioFala(int indice) => indice switch { 0 => 0f, 1 => 2.9f, _ => 5.6f };
        internal static int Fala(float t) => t < InicioFala(1) ? 0 : t < InicioFala(2) ? 1 : 2;
    }

    // Maré e Onda Curta têm trechos cronometrados. Uma nova tentativa
    // parte da passagem já conquistada, nunca do destino que ainda falta.
    internal struct CostaTrechoDaMare
    {
        internal Vector3? Partida { get; private set; }
        internal bool Aguardando { get; private set; }

        internal static CostaTrechoDaMare Em(Node no, int etapa, int flags, Vector3 passagem)
        {
            var etapas = no?.stages;
            bool onda = no?.id == CostaCampaignDefinition.OndaCurta;
            if ((!onda && !CostaMareDeVirada.Pertence(no?.id)) || etapas == null || etapa <= 0 || etapa >= etapas.Length ||
                etapas[etapa] == null || !(etapas[etapa].timeLimit > 0f) || etapas[etapa - 1]?.type != DriveGate ||
                (etapas[etapa].type != DriveGate && !(onda && etapas[etapa].type == VehicleDelivery)))
                return default;

            var anterior = etapas[etapa - 1];
            if (!CostaCampaign.TryPoint(anterior.anchor, out Vector3 inicio)) return default;
            if ((anterior.alternateFlag == 0 || (flags & anterior.alternateFlag) != 0) &&
                CostaCampaign.TryPoint(anterior.transfer, out Vector3 atalho) && CostaJobs.Near(passagem, atalho, 24f))
                inicio = atalho;
            return new CostaTrechoDaMare { Partida = inicio };
        }

        internal void Reiniciar() => Aguardando = Partida.HasValue;

        internal bool AguardarLargada(Vector3 jogador, bool dirigindo)
        {
            if (!Aguardando) return false;
            if (dirigindo && Math.Abs(jogador.y - Partida.Value.y) <= 1.5f && CostaJobs.Near(jogador, Partida.Value, 8f))
                Aguardando = false;
            // O delta deste quadro é anterior à largada.
            return true;
        }
    }

    // Portões do circuito e da rodovia são discos no pavimento, não colunas
    // infinitas. Só unimos posições consecutivas do mesmo veículo na mesma etapa.
    internal struct CostaPassagemDeCarro
    {
        private Vector3 anterior;
        private bool continua;
        private int veiculo;
        internal bool CruzouPrincipal { get; private set; }

        internal bool Observar(Vector3 atual, int id, Vector3 marco, Vector3? desvio)
        {
            if (!CostaCampaignExecution.Point(atual))
            {
                this = default;
                return false;
            }
            Vector3 de = continua && veiculo == id ? anterior : atual;
            anterior = atual;
            veiculo = id;
            continua = true;
            // A saída é determinada pelo segmento observado, não pela posição
            // final: em baixa taxa de quadros o carro já pode ter passado da marca.
            CruzouPrincipal = Cruzou(de, atual, marco);
            return CruzouPrincipal || desvio is Vector3 outro && Cruzou(de, atual, outro);
        }

        private static bool Cruzou(Vector3 de, Vector3 ate, Vector3 marco)
        {
            if (Math.Abs(ate.y - marco.y) > 1.5f) return false;
            if (Math.Abs(de.y - marco.y) > 1.5f) de = ate;
            return CostaPlanoDoCais.Cruzou(de.x, de.z, ate.x, ate.z, marco.x, marco.z);
        }
    }

    internal static class CostaMareDeVirada
    {
        internal const string Primeiro = "mare_01";
        internal const string Frete = "ultimo_frete";
        internal static bool Pertence(string id) => id?.StartsWith("mare_", StringComparison.Ordinal) == true;
        internal static bool Enquadrada(Vector3 tela) => tela.z is >= .1f and <= 55f &&
            tela.x is >= .19f and <= .81f && tela.y is >= .15f and <= .85f;

        internal static Vector3 PosteDaPonte(int indice) =>
            new(CostaCity.HighwayX - 8f, 0f, CostaCity.Districts[0].Center + 54f - 16f * Math.Clamp(indice, 0, 2));

        internal static bool TryPoint(string anchor, out Vector3 point)
        {
            point = anchor switch
            {
                "mare_lanchonete" => CostaComercio.Pontos[0],
                "mare_orla" => new(32f, .06f, 10f),
                // A mureta de 2,30 m em z=22 corta a antiga visada desde o estaleiro.
                // Aponte pela passagem aberta no frete (x=24,7; z=10..14).
                "mare_foto_pier" => new(22f, 0f, 12f),
                "mare_alvo_pier" => new(33.1f, 1.05f, 12f),
                "mare_circuito_a" => new(-30f, 0f, 76f),
                "mare_circuito_b" => new(18f, 0f, 76f),
                "mare_circuito_c" => new(18f, 0f, 29f),
                "mare_drenagem" => new(CostaCity.HighwayX - 18f, 0f, CostaCity.Districts[1].Center + 18f),
                "mare_regua" => new(-53f, 0f, CostaCity.Districts[1].Center + 7.4f),
                "mare_embarque" => new(67f, 0f, 46f),
                "mare_saida" => new(-25f, 0f, 151f),
                "mare_abrigo" => new(CostaCity.HighwayX - 12f, 0f, CostaCity.Districts[1].Center + 24f),
                "mare_documento" => CostaBuildTuning.CityWorkshop + new Vector3(-2f, 0f, -8.5f),
                "mare_laudo" => CostaBuildTuning.CityWorkshop + new Vector3(-2f, 1.5f, -4.74f),
                "mare_vento" => new(-53.5f, 0f, CostaCity.Districts[2].Center - 6.5f),
                "mare_desvio_costa_rosa" or "mare_desvio_vice" => new(-71f, 0f, CostaCity.Districts[2].Center - 3f),
                "mare_desvio_vertice" or "mare_desvio_antutu" => new(-45f, 0f, CostaCity.Districts[1].Center - 3f),
                "mare_bloqueio" => new(CostaCity.HighwayX - 6f, 0f, CostaCity.Districts[0].Center + 46f),
                "mare_outro_acesso" => new(-30f, 0f, 123f),
                "mare_quadro_ponte" => PosteDaPonte(0),
                "mare_estacionar" => new(18f, .04f, 12f),
                _ => default
            };
            return point.sqrMagnitude > 0f;
        }
    }
}
