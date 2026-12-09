using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaAcousticScene
    {
        internal enum Floor { Stone, Asphalt, Earth, Wood, Metal, Carpet, Grass, Water, Sand }

        internal readonly struct RespostaDaSala
        {
            internal readonly float Enclosure, Exterior, Decay;
            internal RespostaDaSala(float enclosure, float exterior, float decay)
            {
                Enclosure = enclosure;
                Exterior = exterior;
                Decay = decay;
            }
        }

        private readonly struct Sala
        {
            internal readonly Bounds Area;
            internal readonly Vector3? Porta;
            internal readonly Vector3 ParaFora;
            internal readonly float Largura;
            internal readonly float Cauda;

            internal Sala(Bounds area, Vector3? porta, Vector3 paraFora, float largura, Floor piso)
            {
                Area = area;
                Porta = porta;
                ParaFora = paraFora;
                Largura = largura;
                float reflexao = piso is Floor.Wood or Floor.Carpet ? .48f : .66f;
                Cauda = reflexao + .24f * Mathf.InverseLerp(55f, 370f, area.size.x * area.size.z);
            }
        }

        private const float CelulaDaSala = 24f;
        private readonly Dictionary<Vector2Int, List<Sala>> salas = new();
        private readonly Dictionary<Collider, CostaWorldDamage.Surface> materialSonoro = new();
        private readonly List<(Bounds Bounds, Floor Floor)> floorFinishes = new();
        private readonly HashSet<Collider> asphalt = new();
        private readonly Dictionary<PhysicsMaterial, Floor?> materialFloors = new();

        internal void AddAsphalt(Collider floor) => asphalt.Add(floor);
        internal bool EhAsfalto(Collider piso) => asphalt.Contains(piso);
        internal void AddFloor(Bounds bounds, Floor floor) => floorFinishes.Add((bounds, floor));

        internal Floor PisoDeRoda(Collider apoio, Vector3 contato, CostaWorldDamage damage)
        {
            if (apoio == null)
                return Floor.Asphalt;
            Floor piso = ClassificarApoio(apoio, damage);
            float topo = contato.y - .005f;
            for (int i = 0; i < floorFinishes.Count; i++)
            {
                var acabamento = floorFinishes[i];
                Bounds area = acabamento.Bounds;
                if (area.max.y < topo || area.max.y > contato.y + .13f || contato.x < area.min.x ||
                    contato.x > area.max.x || contato.z < area.min.z || contato.z > area.max.z)
                    continue;
                topo = area.max.y;
                piso = acabamento.Floor;
            }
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
            float highest = supported ? hit.point.y - .005f : feet.y - .50f;
            point = supported ? hit.point : feet;
            normal = supported ? hit.normal : Vector3.zero;
            Floor floor = Floor.Stone;
            if (supported)
            {
                floor = ClassificarApoio(hit.collider, damage);
            }
            for (int i = 0; i < floorFinishes.Count; i++)
            {
                var finish = floorFinishes[i];
                Bounds bounds = finish.Bounds;
                float top = bounds.max.y;
                if (top < highest || top > feet.y + (finish.Floor == Floor.Water ? .27f : .18f) ||
                    (finish.Floor == Floor.Water && (!supported || top - hit.point.y > .27f)))
                    continue;
                if (feet.x >= bounds.min.x && feet.x <= bounds.max.x
                    && feet.z >= bounds.min.z && feet.z <= bounds.max.z)
                {
                    highest = top;
                    floor = finish.Floor;
                    point.y = top;
                    if (floor == Floor.Water)
                        normal = Vector3.up;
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

        internal void AddRoom(Bounds bounds, Floor piso, Vector3? porta = null, float largura = 0f, Vector3 paraFora = default)
        {
            Sala sala = new(bounds, porta, paraFora == Vector3.zero ? Vector3.back : paraFora, largura, piso);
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
                Vector3 face = Mathf.Abs(sala.ParaFora.x) > .5f ? new(sala.Area.max.x, ouvido.y, ouvido.z)
                    : new(ouvido.x, ouvido.y, sala.Area.min.z);
                float passagem = EscutarAbertura(face, ouvido, sala.ParaFora, superficies, .67f);
                float profundidade = Vector3.Dot(face - ouvido, sala.ParaFora);
                if (sala.Porta is Vector3 entrada)
                {
                    Vector3 portal = new(entrada.x, ouvido.y, entrada.z);
                    float lateral = Mathf.Abs(Vector3.Dot(ouvido - portal, Vector3.Cross(Vector3.up, sala.ParaFora)));
                    if (lateral <= sala.Largura * .5f + 3.2f)
                        passagem = Mathf.Max(passagem, EscutarAbertura(portal, ouvido, sala.ParaFora, superficies, 1f));
                }
                float dentro = EntradaSuave(profundidade);
                return new(dentro, MisturaExterior(dentro, passagem), sala.Cauda);
            }
            return new(0f, 1f, .32f);
        }

        private static float EntradaSuave(float profundidade) =>
            Mathf.SmoothStep(0f, 1f, (profundidade + .12f) / .94f);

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
