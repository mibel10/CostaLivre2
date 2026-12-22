using System.Collections.Generic;
using UnityEngine;
using Timbre = CostaLivre.CostaSinteseDaOrla.Timbre;

namespace CostaLivre
{
    internal sealed class CostaAcousticScene
    {
        internal enum Floor { Stone, Asphalt, Earth, Wood, Metal, Carpet, Grass, Water, Sand }

        internal readonly struct RespostaDaSala
        {
            internal readonly float Enclosure, Exterior, Decay;
            internal readonly Vector3? Goteira;
            internal RespostaDaSala(float enclosure, float exterior, float decay, Vector3? goteira = null)
            {
                Enclosure = enclosure;
                Exterior = exterior;
                Decay = decay;
                Goteira = goteira;
            }
        }

        internal readonly struct Sala
        {
            internal readonly Bounds Area;
            internal readonly Vector3? Porta, Saida;
            internal readonly Vector3 ParaFora;
            internal readonly float Largura;
            internal readonly float Cauda;

            internal Sala(Bounds area, Vector3? porta, Vector3 paraFora, float largura, Floor piso,
                Vector3? saida = null)
            {
                Area = area;
                Porta = porta;
                Saida = saida;
                ParaFora = paraFora;
                Largura = largura;
                float reflexao = piso is Floor.Wood or Floor.Carpet ? .48f : .66f;
                Cauda = reflexao + .24f * Mathf.InverseLerp(55f, 370f, area.size.x * area.size.z);
            }

            // Câmaras de passagem têm saídas opostas e descentralizadas. Um
            // único par de sondas por sala, orientado para o vão mais próximo.
            internal Vector3? Abertura(Vector3 ouvido, out Vector3 normal, out Vector3 face)
            {
                Vector3? entrada = Porta;
                normal = ParaFora;
                if (Saida is Vector3 saida && Porta is Vector3 porta &&
                    DistanciaPlana2(ouvido, saida) < DistanciaPlana2(ouvido, porta))
                {
                    entrada = saida;
                    normal = -normal;
                }
                face = ouvido;
                if (Mathf.Abs(normal.x) > .5f) face.x = normal.x > 0 ? Area.max.x : Area.min.x;
                else face.z = normal.z > 0 ? Area.max.z : Area.min.z;
                if (entrada is not Vector3 ponto) return null;
                ponto.y = ouvido.y;
                return ponto;
            }

            private static float DistanciaPlana2(Vector3 a, Vector3 b) =>
                (a.x-b.x)*(a.x-b.x) + (a.z-b.z)*(a.z-b.z);
        }

        private const float CelulaDaSala = 24f;
        private readonly Dictionary<Vector2Int, List<Sala>> salas = new();
        private readonly Dictionary<Collider, CostaWorldDamage.Surface> materialSonoro = new();
        // A consulta usa apenas a face de cima. Conservar min/max exatos (sem
        // reconstruir a largura) inclusive nas emendas entre dois pisos.
        private readonly List<(float X0, float X1, float Z0, float Z1, float Topo, Floor Piso)> pisos = new();
        private const int PisosPorBloco = 8;
        private struct BlocoDePisos
        {
            internal ulong Xz;
            internal float TopoMin, TopoMax;
        }
        private readonly List<BlocoDePisos> blocosDePisos = new();
        // Física, poeira e som frequentemente consultam a mesma pegada.
        // O piso base continua vindo do collider naquele instante; só o
        // acabamento geométrico imutável/cacheável é reutilizado.
        private readonly (Vector3 Ponto,int Quantidade,Floor Base,Floor Resultado)[] cacheDaRoda =
            new (Vector3,int,Floor,Floor)[128];
        private readonly HashSet<Collider> asphalt = new();
        private readonly Dictionary<PhysicsMaterial, Floor?> materialFloors = new();

        private readonly Dictionary<Timbre, List<Vector3>> fontesPorTimbre = new();

        internal void AddAsphalt(Collider floor) => asphalt.Add(floor);
        internal bool EhAsfalto(Collider piso) => asphalt.Contains(piso);

        internal void MarcarFonte(Timbre som, Vector3 centro)
        {
            if (!fontesPorTimbre.TryGetValue(som, out var pontos))
                fontesPorTimbre.Add(som, pontos = new List<Vector3>(4));
            pontos.Add(centro);
        }

        internal bool FonteProxima(Timbre som, Vector3 pessoa, float raio, out Vector3 ponto)
        {
            ponto = default;
            if (!fontesPorTimbre.TryGetValue(som, out var pontos)) return false;
            float melhor = raio * raio;
            bool achou = false;
            foreach (Vector3 centro in pontos)
            {
                float d = (pessoa - centro).sqrMagnitude;
                if (d >= melhor) continue;
                ponto = centro;
                melhor = d;
                achou = true;
            }
            return achou;
        }

        // Um mapa conservador de faixas por bloco: 32 bits para X e 32 para Z.
        // Repetir as faixas a cada 512 m só inclui candidatos extras. As duas
        // consultas ainda verificam limites exatos e visitam na ordem de criação:
        // em topos iguais vence o último, inclusive entre blocos.
        private static int Faixa(float eixo) => Mathf.FloorToInt(eixo / 16f) & 31;

        private static uint Cobertura(float min, float max)
        {
            if (!(min <= max && max - min < 31 * 16f)) return uint.MaxValue;
            int inicio = Faixa(min), fim = Faixa(max);
            uint primeira = uint.MaxValue << inicio;
            uint ultima = uint.MaxValue >> (31 - fim);
            return inicio <= fim ? primeira & ultima : primeira | ultima;
        }

        private static ulong Mascara(Vector3 ponto) =>
            float.IsFinite(ponto.x) && float.IsFinite(ponto.z)
                ? (1UL << Faixa(ponto.x)) | (1UL << (32 + Faixa(ponto.z))) : 0UL;

        internal void AddFloor(Bounds bounds, Floor floor)
        {
            Vector3 min = bounds.min, max = bounds.max;
            int bloco = pisos.Count / PisosPorBloco;
            if (bloco == blocosDePisos.Count)
                blocosDePisos.Add(new BlocoDePisos { TopoMin = float.PositiveInfinity, TopoMax = float.NegativeInfinity });
            BlocoDePisos faixa = blocosDePisos[bloco];
            faixa.Xz |= Cobertura(min.x, max.x) | ((ulong)Cobertura(min.z, max.z) << 32);
            // Uma altura inválida nunca permite descartar o bloco: preserve
            // as comparações do teste original até para dados não finitos.
            if (float.IsNaN(max.y))
            {
                faixa.TopoMin = float.NegativeInfinity;
                faixa.TopoMax = float.PositiveInfinity;
            }
            else
            {
                if (max.y < faixa.TopoMin) faixa.TopoMin = max.y;
                if (max.y > faixa.TopoMax) faixa.TopoMax = max.y;
            }
            blocosDePisos[bloco] = faixa;
            pisos.Add((min.x, max.x, min.z, max.z, max.y, floor));
            if (floor != Floor.Grass) return;
            // Nos canteiros compridos, distribuir focos fixos em vez de
            // arrastar o som junto da câmera ou criar uma fonte por árvore.
            int trechos = Mathf.Clamp(Mathf.CeilToInt(bounds.size.z / 16f), 1, 4);
            for (int i = 0; i < trechos; ++i)
            {
                float lado = (i % 2 == 0 ? -1f : 1f) * bounds.extents.x * .61f;
                MarcarFonte(Timbre.Grilo, new Vector3(bounds.center.x + lado, bounds.max.y + .24f,
                    bounds.min.z + bounds.size.z * ((i + .5f) / trechos)));
            }
        }

        internal Floor PisoDeRoda(Collider apoio, Vector3 contato, CostaWorldDamage damage)
        {
            if (apoio == null)
                return Floor.Asphalt;
            return AcabamentoDaRoda(contato, ClassificarApoio(apoio, damage));
        }

        internal Floor AcabamentoDaRoda(Vector3 contato, Floor piso)
        {
            int quantidade=pisos.Count;
            if(quantidade==0)return piso;
            Floor original=piso;
            int indiceCache=-1;
            if(float.IsFinite(contato.x)&&float.IsFinite(contato.y)&&float.IsFinite(contato.z))
            {
                indiceCache=(int)(unchecked((uint)(contato.GetHashCode()*397^(int)piso))% (uint)cacheDaRoda.Length);
                var mem=cacheDaRoda[indiceCache];
                // A contagem muda na inclusão de qualquer novo piso,
                // inclusive quando termina uma fatia de streaming.
                if(mem.Quantidade==quantidade&&mem.Base==piso&&mem.Ponto.Equals(contato))
                    return mem.Resultado;
            }
            float topo = contato.y - .005f, teto = contato.y + .13f;
            ulong mascara = Mascara(contato);
            for (int b = 0; b < blocosDePisos.Count; ++b)
            {
                BlocoDePisos faixa = blocosDePisos[b];
                if ((faixa.Xz & mascara) != mascara || faixa.TopoMax < topo || faixa.TopoMin > teto) continue;
                int fim = Mathf.Min((b + 1) * PisosPorBloco, pisos.Count);
                for (int i = b * PisosPorBloco; i < fim; ++i)
                {
                    var p = pisos[i];
                    if (p.Topo < topo || p.Topo > teto || contato.x < p.X0 ||
                        contato.x > p.X1 || contato.z < p.Z0 || contato.z > p.Z1)
                        continue;
                    topo = p.Topo;
                    piso = p.Piso;
                }
            }
            if(indiceCache>=0)cacheDaRoda[indiceCache]=(contato,quantidade,original,piso);
            return piso;
        }

        private Floor ClassificarApoio(Collider apoio, CostaWorldDamage damage) =>
            MaterialFloor(apoio.sharedMaterial) ?? (damage.Resolve(apoio) switch
            {
                CostaWorldDamage.Surface.Earth => Floor.Earth,
                CostaWorldDamage.Surface.Wood => Floor.Wood,
                CostaWorldDamage.Surface.Metal => Floor.Metal,
                _ => asphalt.Contains(apoio) ? Floor.Asphalt : Floor.Stone
            });

        internal Floor FloorAt(Vector3 feet, CostaWorldDamage damage) => FloorAt(feet, damage, out _, out _);

        internal Floor FloorAt(Vector3 feet, CostaWorldDamage damage, out Vector3 point, out Vector3 normal)
        {
            bool supported = Physics.Raycast(feet + Vector3.up * .37f, Vector3.down, out RaycastHit hit, .86f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            point = supported ? hit.point : feet;
            normal = supported ? hit.normal : Vector3.zero;
            Floor floor = supported ? ClassificarApoio(hit.collider, damage) : Floor.Stone;
            return AcabamentoDoPasso(feet, supported, floor, ref point, ref normal);
        }

        internal Floor AcabamentoDoPasso(Vector3 feet, bool supported, Floor floor, ref Vector3 point, ref Vector3 normal)
        {
            // A profundidade da água depende do apoio físico original, mesmo
            // depois de outro acabamento ter alterado a altura do passo.
            float apoio = point.y;
            float highest = supported ? apoio - .005f : feet.y - .50f;
            float tetoSeco = feet.y + .18f, tetoDaAgua = feet.y + .27f;
            ulong mascara = Mascara(feet);
            for (int b = 0; b < blocosDePisos.Count; ++b)
            {
                BlocoDePisos faixa = blocosDePisos[b];
                // Use a margem maior da água só na triagem. O predicado
                // exato ainda decide o piso e o desempate por ordem de criação.
                if ((faixa.Xz & mascara) != mascara || faixa.TopoMax < highest || faixa.TopoMin > tetoDaAgua) continue;
                int fim = Mathf.Min((b + 1) * PisosPorBloco, pisos.Count);
                for (int i = b * PisosPorBloco; i < fim; ++i)
                {
                    var p = pisos[i];
                    if (p.Topo < highest || p.Topo > (p.Piso == Floor.Water ? tetoDaAgua : tetoSeco) ||
                        (p.Piso == Floor.Water && (!supported || p.Topo - apoio > .27f)))
                        continue;
                    if (feet.x >= p.X0 && feet.x <= p.X1 && feet.z >= p.Z0 && feet.z <= p.Z1)
                    {
                        highest = p.Topo;
                        floor = p.Piso;
                        point.y = p.Topo;
                        if (floor == Floor.Water)
                            normal = Vector3.up;
                    }
                }
            }
            return floor;
        }

        private Floor? MaterialFloor(PhysicsMaterial material)
        {
            if (material == null)
                return null;
            if (!materialFloors.TryGetValue(material, out Floor? floor))
            {
                floor = System.Enum.TryParse(material.name, true, out Floor named) && named is >= Floor.Stone and <= Floor.Sand
                    ? named : null;
                materialFloors.Add(material, floor);
            }
            return floor;
        }

        internal void AddRoom(Bounds bounds, Floor piso, Vector3? porta = null, float largura = 0f,
            Vector3 paraFora = default, Vector3? saida = null)
        {
            Sala sala = new(bounds, porta, paraFora == Vector3.zero ? Vector3.back : paraFora, largura, piso, saida);
            Vector2Int min = Celula(bounds.min), max = Celula(bounds.max);
            for (int z = min.y; z <= max.y; z++)
            for (int x = min.x; x <= max.x; x++)
            {
                Vector2Int chave = new(x, z);
                if (!salas.TryGetValue(chave, out List<Sala> itens))
                    salas.Add(chave, itens = new List<Sala>(3));
                itens.Add(sala);
            }
        }

        private static Vector2Int Celula(Vector3 point) =>
            new(Mathf.FloorToInt(point.x / CelulaDaSala), Mathf.FloorToInt(point.z / CelulaDaSala));

        internal void MarcarMaterialSonoro(GameObject objeto, CostaWorldDamage.Surface material)
        {
            if (objeto.TryGetComponent(out Collider collider))
                materialSonoro.Add(collider, material);
        }

        internal CostaWorldDamage.Surface MaterialDeTransmissao(Collider collider, CostaWorldDamage superficies) =>
            materialSonoro.TryGetValue(collider, out var material) ? material : superficies.Resolve(collider);

        internal RespostaDaSala AmostrarSala(Vector3 ouvido, CostaWorldDamage superficies)
        {
            if (!salas.TryGetValue(Celula(ouvido), out List<Sala> proximas))
                return new(0f, 1f, .32f);
            foreach (Sala sala in proximas)
            {
                if (!sala.Area.Contains(ouvido))
                    continue;
                Vector3? abertura = sala.Abertura(ouvido, out Vector3 normal, out Vector3 face);
                float passagem = EscutarAbertura(face, ouvido, normal, superficies, .67f);
                float aberturaLivre = 0;
                Vector3? goteira = null;
                if (abertura is Vector3 portal)
                {
                    float lateral = Mathf.Abs(Vector3.Dot(ouvido - portal, Vector3.Cross(Vector3.up, normal)));
                    if (lateral <= sala.Largura * .5f + 3.2f)
                    {
                        float peloVao = EscutarAbertura(portal, ouvido, normal, superficies, 1f);
                        passagem = Mathf.Max(passagem, peloVao);
                        aberturaLivre = peloVao * (1f - Mathf.InverseLerp(sala.Largura * .5f, sala.Largura * .5f + .4f, lateral));
                        if (peloVao > .45f)
                            goteira = new Vector3(portal.x, sala.Area.min.y + .14f, portal.z) + normal * .31f;
                    }
                }
                // Não abrir o som ao encostar em uma parede cega ou na
                // fachada de um andar superior sem porta.
                float dentro = EntradaSuave(Vector3.Dot(face - ouvido, normal), aberturaLivre);
                return new(dentro, MisturaExterior(dentro, passagem), sala.Cauda, goteira);
            }
            return new(0f, 1f, .32f);
        }

        internal static float EntradaSuave(float profundidade, float aberturaLivre) =>
            Mathf.Lerp(1f, Mathf.SmoothStep(0f, 1f, (profundidade + .12f) / .94f), aberturaLivre);

        internal static float MisturaExterior(float dentro, float passagem) =>
            Mathf.Lerp(1f, Mathf.Lerp(.15f, .73f, passagem), dentro);

        private float EscutarAbertura(Vector3 portal, Vector3 ouvido, Vector3 paraFora, CostaWorldDamage superficies, float peso)
        {
            Vector3 fim = portal + paraFora * .85f;
            Vector3 delta = fim - ouvido;
            float distancia = delta.magnitude;
            if (distancia > 11f)
                return 0f;
            float transmissao = 1f;
            if (Physics.Raycast(ouvido, delta / Mathf.Max(.01f, distancia), out RaycastHit hit, distancia,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                transmissao = MaterialDeTransmissao(hit.collider, superficies) == CostaWorldDamage.Surface.Glass ? .36f : 0f;
            return transmissao * peso * (1f - Mathf.InverseLerp(2.3f, 11f, distancia));
        }
    }
}
