using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Finish = CostaLivre.HarborBlockout.Finish;

namespace CostaLivre
{
    // A catalogue belongs to one HarborBlockout. Workshop previews must not destroy
    // pooled meshes still being used by the fleet.
    internal sealed partial class CostaOrlaModels
    {
        internal readonly struct Piece
        {
            internal readonly int Kind, Parent;
            internal readonly Vector3 Pivot;
            internal readonly Mesh Mesh, Contorno;
            internal readonly Mesh[] Avarias;
            internal Piece(int kind, int parent, Vector3 pivot, Mesh mesh, Mesh contorno, Mesh[] avarias)
            {
                Kind = kind; Parent = parent; Pivot = pivot; Mesh = mesh; Contorno = contorno; Avarias = avarias;
            }
        }

        private static readonly string[] Labels = {
            "Sculpted body", "Glazing", "Graphite", "Satin", "Headlight", "Tail light",
            "Roof ivory", "Mirror", "Door skin", "Door seal", "Tire", "Alloy rim", "Brake disc",
            "Deformable front trim", "Deformable rear trim", "Interior", "Body stripe"
        };
        private readonly Dictionary<(CostaVehicle.Style, bool), Piece[]> fleet = new();

        // O Sedã Lite também é o carro personalizável no Android. Nunca troque
        // a malha compartilhada da oficina pela variante exclusiva do trânsito.
        internal Mesh[] RodasDoTrafego { get; private set; }

        internal Piece[] Get(CostaVehicle.Style style, bool lite)
        {
            if (fleet.TryGetValue((style, lite), out Piece[] result))
                return result;
            string path = "Harbor/Orla" + style + (lite ? "Lite" : "");
            var data = Resources.Load<TextAsset>(path);
            if (data != null)
            {
                try
                {
                    var rodas = lite && style == CostaVehicle.Style.Sedan ? new Mesh[4] : null;
                    result = Decode(CostaLeitorDeMalhas.Fonte(data), style == CostaVehicle.Style.Executive, rodas, !lite && CostaPacoteHd.Plataforma);
                    if (rodas != null) RodasDoTrafego = rodas;
                }
                catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException)
                {
                    Debug.LogWarning($"Modelo {path} inválido: {error.Message}. Usando modelo anterior.");
                    result = null;
                }
                finally { Resources.UnloadAsset(data); }
            }
            else Debug.LogWarning($"Modelo {path} ausente. Usando modelo anterior.");
            fleet.Add((style, lite), result);
            return result;
        }

        private static Piece[] Decode(ReadOnlySpan<byte> bytes, bool executivo, Mesh[] rodas, bool acabamentoNovo = false)
        {
            var reader = new CostaLeitorDeMalhas(bytes);
            if (reader.ReadUInt32() != 0x31564C43) throw new InvalidDataException("CLV1");
            int count = reader.ReadUInt16();
            if (count is < 1 or > 32) throw new InvalidDataException("peças");
            var pieces = new Piece[count];
            int mask = 0;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    int k = reader.ReadByte(), p = reader.ReadByte();
                    Vector3 pivot = new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                    int n = reader.ReadUInt16(), m = reader.ReadInt32();
                    if (k >= Labels.Length || !(pivot.sqrMagnitude < 16f) || n is < 3 or > 18000 ||
                        m is < 3 or > 90000 || m % 3 != 0 || n * 12 + m * 2 > reader.Restantes)
                        throw new InvalidDataException("limites");
                    if (k is 8 or 9 ? p is not (1 or 2) :
                        k is 10 or 11 or 12 ? p is not (3 or 4) : p != 0)
                        throw new InvalidDataException("pivô");
                    if (k is 8 or 9 or 10 or 11 or 12)
                        mask |= 1 << (2 * (k - 8) + ((p - 1) & 1));
                    else if (k is 0 or 1 or 4 or 5 or 13 or 14)
                        mask |= 1 << (10 + k);
                    var vertices = new Vector3[n];
                    var normals = new Vector3[n];
                    var uv = new Vector2[n];
                    for (int j = 0; j < n; j++)
                    {
                        var ponto = reader.ReadVertice();
                        var v = new Vector3(ponto.x, ponto.y, ponto.z) * .001f;
                        var normal = new Vector3(ponto.nx, ponto.ny, ponto.nz) / 32767f;
                        if (v.sqrMagnitude > 16f || Mathf.Abs(normal.sqrMagnitude - 1f) > .002f)
                            throw new InvalidDataException("geometria");
                        vertices[j] = v;
                        normals[j] = normal;
                        uv[j] = k is 0 or 2 or 8 or 13 or 14 ? UvTerra(v + pivot, k, executivo)
                            : new Vector2(v.x + .61f * v.z, v.y + .37f * v.z);
                    }
                    // Só a laminação dos vidros e a costura dos pneus reescrevem
                    // os índices. O restante já vem em UInt16, com até 18 mil vértices.
                    int[] triangles = k is 1 or 10 ? new int[m] : null;
                    ushort[] fixos = triangles == null ? new ushort[m] : null;
                    if (fixos != null) reader.ReadIndices(fixos, n, "índice");
                    else
                        for (int j = 0; j < m; j++)
                        {
                            triangles[j] = reader.ReadUInt16();
                            if (triangles[j] >= n) throw new InvalidDataException("índice");
                        }
                    if (k == 10) UvPneu(ref vertices, ref normals, ref uv, triangles, false);
                    Mesh acabamento = acabamentoNovo ? k switch
                    {
                        1 => Guarnicao(vertices,normals,triangles),
                        4 or 5 => Lapidar(vertices,normals,uv,fixos,k==5),
                        _ => null
                    } : null;
                    Vector4[] borda = k == 1 ? Laminar(ref vertices, ref normals, ref uv, ref triangles) : null;
                    var mesh = new Mesh { name = Labels[k] };
                    Mesh contorno = k == 10 ? CostaContornoDePneu.Criar(vertices) :
                        k == 11 ? CostaContornoDePneu.CriarLiga(vertices, p == 4) : acabamento;
                    // Apenas frisos pequenos (32/48 vértices nos modelos atuais). Limitar
                    // o custo inclusive se um catálogo futuro trouxer uma peça pesada.
                    Mesh[] avarias = (k is 13 or 14) && n <= 96 && m <= 384
                        ? new Mesh[CostaAvariaVisual.Variantes + 1] : null;
                    pieces[i] = new Piece(k, p, pivot, mesh, contorno, avarias);
                    if (rodas != null && (k == 10 || k == 11))
                    {
                        int j = 2 * (k - 10) + (p - 3);
                        if (rodas[j] == null)
                            rodas[j] = k == 10 ? CostaContornoDePneu.Criar(vertices, true) :
                                CostaContornoDePneu.Raios(vertices, normals, uv, fixos, p == 4);
                    }
                    mesh.vertices = vertices;
                    mesh.normals = normals;
                    mesh.uv = uv;
                    if (borda != null) mesh.SetUVs(1, borda);
                    if (fixos != null) mesh.SetTriangles(fixos, 0);
                    else mesh.triangles = triangles;
                    mesh.RecalculateTangents();
                    mesh.UploadMeshData(true);
                    if (avarias != null)
                    {
                        avarias[0] = mesh;
                        PrepararAvarias(avarias, k == 13, vertices, uv, fixos);
                    }
                }
                const int required = 1023 | (1 << 10) | (1 << 11) | (1 << 14) | (1 << 15) | (1 << 23) | (1 << 24);
                if (mask != required || reader.Restantes != 0)
                    throw new InvalidDataException("catálogo incompleto");
                return pieces;
            }
            catch
            {
                LiberarRodas(rodas);
                DestroyPieces(pieces);
                throw;
            }
        }

        // Uma vez ao decodificar o estilo. Compartilhar os seis perfis na frota
        // evita clonar Mesh e recalcular tangentes durante colisões em jogo.
        private static void PrepararAvarias(Mesh[] perfis, bool frente, Vector3[] original, Vector2[] uv, ushort[] indices)
        {
            var pontos = new Vector3[original.Length];
            for (int i = 1; i < perfis.Length; i++)
            {
                for (int j = 0; j < original.Length; j++)
                {
                    var p = original[j];
                    var vinco = CostaAvariaVisual.Vinco(i, frente, p.x);
                    pontos[j] = new Vector3(p.x, p.y + vinco.y, p.z + vinco.z);
                }
                var malha = perfis[i] = new Mesh();
                malha.name = perfis[0].name;
                malha.vertices = pontos;
                malha.uv = uv;
                malha.SetTriangles(indices, 0);
                malha.RecalculateNormals();
                malha.RecalculateTangents();
                malha.UploadMeshData(true);
            }
        }

        private static void DestroyPieces(Piece[] pieces)
        {
            if (pieces == null) return;
            foreach (var piece in pieces)
            {
                if (piece.Mesh != null) UnityEngine.Object.Destroy(piece.Mesh);
                if (piece.Contorno != null) UnityEngine.Object.Destroy(piece.Contorno);
                if (piece.Avarias != null)
                    for (int i = 1; i < piece.Avarias.Length; i++)
                        if (piece.Avarias[i] != null) UnityEngine.Object.Destroy(piece.Avarias[i]);
            }
        }

        private static void LiberarRodas(Mesh[] rodas)
        {
            if (rodas == null) return;
            foreach (var malha in rodas)
                if (malha != null) UnityEngine.Object.Destroy(malha);
        }

        internal void Release()
        {
            LiberarRodas(RodasDoTrafego);
            RodasDoTrafego = null;
            foreach (var pieces in fleet.Values) DestroyPieces(pieces);
            fleet.Clear();
            LiberarRevestimentos();
        }
    }

    internal sealed partial class CostaVehicle
    {
        private Transform orlaFront, orlaRear;
        private Mesh orlaStripe;
        private Mesh[] vincosFrontais, vincosTraseiros;
        private MeshFilter frisoFrontal, frisoTraseiro;

        private bool BuildOrla(HarborBlockout art, Color paint, Color glass, Finish glazing,
            bool mirrors, bool detailed, bool sedanDoTrafego)
        {
            // Fleet traffic and Android use authored lighter geometry, preserving all pivots.
            var pieces = art.Orla.Get(style, !detailed || Application.isMobilePlatform);
            if (pieces == null) return false;
            portasDaOrla = true;
            for (int side = -1; side <= 1; side += 2)
            {
                int i = DoorIndex(side);
                // O trânsito também pode receber motorista e passageiro. O CLV1 Lite já
                // contém as portas: use seus pivôs sem carregar a carroceria detalhada.
                Transform hinge = new GameObject("Door hinge").transform;
                hinge.SetParent(shell, false);
                hinge.localPosition = new Vector3(side * (style == Style.Voluta ? .88f : IsSportsBody ? 1.01f : .98f), .63f, .65f);
                doors[i] = hinge;
                if (detailed && Application.isMobilePlatform && art.MalhaDoAtelie("CabinesDaRua", "Macaneta") is Mesh puxador)
                    art.FinishedModel(hinge, puxador, new Color(.16f,.18f,.20f), Finish.Rubber, true)
                        .localPosition = MacanetaLocal(side);
                for (int j = 0; j < 2; j++)
                {
                    Transform wheel = new GameObject("Wheel").transform;
                    wheel.SetParent(shell, false);
                    wheel.localPosition = new Vector3(side * .93f, .35f, (j * 2 - 1) * (style == Style.Executive ? 1.5f : 1.4f));
                    wheels[i * 2 + j] = wheel;
                }
            }

            foreach (var piece in pieces)
            {
                if (piece.Kind == 16) { orlaStripe = piece.Mesh; continue; } // Reserva para renderizadores sem o vinil projetado.
                (Color color, Finish finish) = piece.Kind switch
                {
                    0 or 8 or 13 or 14 => (paint, Finish.Paint),
                    1 => (glass, glazing),
                    3 or 11 => (new Color(.70f,.74f,.78f), Finish.Metal),
                    4 => (new Color(.81f,.91f,1f), Finish.Standard),
                    5 => (new Color(.82f,.05f,.04f), Finish.Standard),
                    6 => (new Color(.87f,.81f,.69f), Finish.Paint),
                    10 => (new Color(.075f,.078f,.081f), Finish.Rubber),
                    12 => (new Color(.23f,.25f,.27f), Finish.Metal),
                    15 => (new Color(.12f,.14f,.16f), Finish.Rubber),
                    _ => (new Color(.055f,.069f,.084f), Finish.Standard)
                };
                if (piece.Parent >= 3)
                {
                    int start = (piece.Parent - 3) * 2;
                    for (int j = start; j < start + 2; j++)
                    {
                        var peca = art.FinishedModel(wheels[j], piece.Mesh, color, finish, true);
                        peca.localPosition = piece.Pivot;
                        if (piece.Kind == 10) art.Orla.Revestir(peca, true);
                    }
                    continue;
                }
                var parent = piece.Parent == 0 ? shell : doors[piece.Parent - 1];
                Transform part = art.FinishedModel(parent, piece.Mesh, color, finish, true);
                part.localPosition = parent == shell ? piece.Pivot : piece.Pivot - parent.localPosition;
                if (piece.Kind is 0 or 2 or 8 or 13 or 14) art.Orla.Revestir(part, false);
                if (piece.Contorno != null)
                {
                    if (piece.Kind == 1)
                        RegistrarGuarnicao(art, part, piece.Contorno);
                    else if (piece.Kind is 4 or 5)
                        PrepararFarolLapidado(part.GetComponent<MeshFilter>(),piece.Mesh,piece.Contorno);
                }
                if (piece.Kind == 13)
                {
                    orlaFront = part;
                    frisoFrontal = part.GetComponent<MeshFilter>();
                    vincosFrontais = piece.Avarias;
                }
                if (piece.Kind == 14)
                {
                    orlaRear = part;
                    frisoTraseiro = part.GetComponent<MeshFilter>();
                    vincosTraseiros = piece.Avarias;
                }
                if (piece.Kind == 7 && mirrors)
                    art.Mirrors?.Install(shell, piece.Pivot + Vector3.back * .077f,
                        new Vector3(Mathf.Sign(piece.Pivot.x) * .16f, .03f, -1), new Vector2(.173f, .067f), this);
            }
            InstalarLodDosPneus(pieces, sedanDoTrafego ? art.Orla.RodasDoTrafego : null);
            return true;
        }
    }
}
