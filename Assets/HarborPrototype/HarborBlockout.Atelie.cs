using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CostaLivre
{
    // Uma cópia das malhas para cada mundo ou prévia da oficina. O cache pertence
    // ao mesmo HarborBlockout que já gerencia os materiais e os modelos da Orla.
    internal sealed partial class HarborBlockout
    {
        internal readonly struct PecaDoAtelie
        {
            internal readonly Mesh Malha;
            internal readonly int Eixo;
            internal readonly Vector3 Pivo;
            internal readonly Finish Acabamento;
            internal readonly Color32 Cor;

            internal PecaDoAtelie(Mesh malha, DadosDaPeca dados)
            {
                Malha = malha;
                Eixo = dados.Eixo;
                Pivo = dados.Pivo;
                Acabamento = dados.Acabamento;
                Cor = dados.Cor;
            }
        }

        // Toda a leitura e a validação são gerenciadas. Nenhum Mesh é criado se uma
        // seção do arquivo estiver truncada ou em uma versão incompatível.
        internal sealed class DadosDaPeca
        {
            internal string Nome;
            internal int Eixo;
            internal Vector3 Pivo;
            internal Finish Acabamento;
            internal Color32 Cor;
            internal Vector3[] Posicoes, Normais;
            internal Vector2[] Uv;
            // Os índices locais do CLM2 já são UInt16 e validados contra n < 48000.
            // Não os expandir só para o Mesh voltar a usar 16 bits na carga.
            internal ushort[] Indices;
        }

        internal static Dictionary<string, DadosDaPeca[]> LerAtelie(System.ReadOnlySpan<byte> bytes)
        {
            var leitor = new CostaLeitorDeMalhas(bytes);
            if (leitor.ReadUInt32() != 0x324D4C43)
                throw new InvalidDataException("versão CLM2");
            int total = leitor.ReadUInt16();
            if (total is < 1 or > 128)
                throw new InvalidDataException("quantidade de modelos");
            var dados = new Dictionary<string, DadosDaPeca[]>(total);
            for (int modelo = 0; modelo < total; modelo++)
            {
                string nome = leitor.ReadString();
                int grupos = leitor.ReadByte();
                if (nome.Length is < 1 or > 127 || grupos is < 1 or > 32 || dados.ContainsKey(nome))
                    throw new InvalidDataException("índice de modelos");
                var partes = new DadosDaPeca[grupos];
                dados.Add(nome, partes);
                for (int grupo = 0; grupo < grupos; grupo++)
                {
                    var peca = new DadosDaPeca
                    {
                        Nome = leitor.ReadString(),
                        Eixo = leitor.ReadByte(),
                        Acabamento = (Finish)leitor.ReadByte(),
                        Cor = new Color32(leitor.ReadByte(), leitor.ReadByte(), leitor.ReadByte(), leitor.ReadByte()),
                        Pivo = new Vector3(leitor.ReadSingle(), leitor.ReadSingle(), leitor.ReadSingle())
                    };
                    int n = leitor.ReadUInt16(), m = leitor.ReadUInt16();
                    if (peca.Nome.Length is < 1 or > 127 || peca.Eixo > 8 ||
                        (int)peca.Acabamento > (int)Finish.Couro || !(peca.Pivo.sqrMagnitude < 1024f) ||
                        n is < 3 or >= 48000 || m < 3 || m % 3 != 0 ||
                        n * 16 + m * 2 > leitor.Restantes)
                        throw new InvalidDataException("dimensões CLM2");
                    peca.Posicoes = new Vector3[n];
                    peca.Normais = new Vector3[n];
                    peca.Uv = new Vector2[n];
                    peca.Indices = new ushort[m];
                    for (int i = 0; i < n; i++)
                    {
                        peca.Posicoes[i] = new Vector3(leitor.ReadInt16(), leitor.ReadInt16(), leitor.ReadInt16()) * .001f;
                        var normal = new Vector3(leitor.ReadInt16(), leitor.ReadInt16(), leitor.ReadInt16()) / 32767f;
                        if (Mathf.Abs(normal.sqrMagnitude - 1f) > .002f)
                            throw new InvalidDataException("normal da malha");
                        peca.Normais[i] = normal;
                        peca.Uv[i] = new Vector2(leitor.ReadInt16(), leitor.ReadInt16()) * .001f;
                    }
                    for (int i = 0; i < m; i++)
                    {
                        ushort vertice = leitor.ReadUInt16();
                        if (vertice >= n)
                            throw new InvalidDataException("índice de vértice");
                        peca.Indices[i] = vertice;
                    }
                    partes[grupo] = peca;
                }
            }
            if (leitor.Restantes != 0)
                throw new InvalidDataException("bytes excedentes");
            return dados;
        }

        private readonly Dictionary<string, Dictionary<string, PecaDoAtelie[]>> atelie = new();

        internal PecaDoAtelie[] ConsultarAtelie(string album, string nome)
        {
            // Um único catálogo residente no celular. Abrir o de alta apenas
            // para recuperar versão antiga, chave ausente ou arquivo inválido.
            if (album == "CidadeFlora" && Application.isMobilePlatform)
            {
                var leve = ConsultarAlbum("CidadeFloraLeve", nome);
                if (leve != null) return leve;
            }
            return ConsultarAlbum(album, nome);
        }

        private PecaDoAtelie[] ConsultarAlbum(string album, string nome)
        {
            if (!atelie.TryGetValue(album, out var colecao))
            {
                var recurso = Resources.Load<TextAsset>("Harbor/Atelie" + album);
                if (recurso != null)
                {
                    try
                    {
                        var origem = LerAtelie(CostaLeitorDeMalhas.Fonte(recurso));
                        colecao = new Dictionary<string, PecaDoAtelie[]>(origem.Count);
                        foreach (var modelo in origem)
                        {
                            var pecas = new PecaDoAtelie[modelo.Value.Length];
                            for (int i = 0; i < pecas.Length; i++)
                            {
                                var d = modelo.Value[i];
                                int[] pneu = null;
                                if (d.Nome == "Tire" && d.Eixo is 1 or 2)
                                {
                                    // A costura acrescenta vértices e reescreve os índices.
                                    // Preserve a faixa inteira e o caminho original do pneu.
                                    pneu = new int[d.Indices.Length];
                                    for (int j = 0; j < pneu.Length; j++) pneu[j] = d.Indices[j];
                                    CostaOrlaModels.UvPneu(ref d.Posicoes, ref d.Normais, ref d.Uv, pneu, true);
                                }
                                var malha = new Mesh { name = d.Nome };
                                models.Add(malha);
                                malha.vertices = d.Posicoes;
                                malha.normals = d.Normais;
                                malha.uv = d.Uv;
                                if (pneu != null) malha.triangles = pneu;
                                else malha.SetTriangles(d.Indices, 0);
                                malha.RecalculateTangents();
                                // Somente os módulos de cenário precisam ficar legíveis
                                // para a combinação por células e o streaming.
                                if (!album.StartsWith("Cidade", System.StringComparison.Ordinal))
                                    malha.UploadMeshData(true);
                                pecas[i] = new PecaDoAtelie(malha, d);
                            }
                            colecao.Add(modelo.Key, pecas);
                        }
                    }
                    catch (System.Exception ex) when (ex is IOException or InvalidDataException or System.ArgumentException or System.FormatException)
                    {
                        colecao = null;
                        Debug.LogWarning($"Ateliê {album}: {ex.Message}; usando visual anterior.");
                    }
                    finally { Resources.UnloadAsset(recurso); }
                }
                else Debug.LogWarning($"Ateliê {album} ausente; usando visual anterior.");
                atelie.Add(album, colecao);
            }
            return colecao != null && colecao.TryGetValue(nome, out var resultado) ? resultado : null;
        }

        internal Transform InstalarPeca(Transform pai, in PecaDoAtelie peca, Color tinta)
        {
            Color cor = peca.Cor.a == 0 ? tinta : (Color)peca.Cor;
            var parte = FinishedModel(pai, peca.Malha, cor, peca.Acabamento, true);
            parte.localPosition = peca.Pivo;
            return parte;
        }

        internal bool ExporAtelie(Transform pai, string album, string nome, Color tinta)
        {
            var partes = ConsultarAtelie(album, nome);
            if (partes == null) return false;
            foreach (var peca in partes) InstalarPeca(pai, peca, tinta);
            return true;
        }

        internal bool ExporSocorro(Transform pai, string nome, Color tinta)
        {
            if (Application.isMobilePlatform && ExporAtelie(pai, "SocorroLeve", nome, tinta))
                return true;
            return ExporAtelie(pai, "Socorro", nome, tinta);
        }

        internal static string AlbumBaia => Application.isMobilePlatform ? "BaiaLeve" : "Baia";
    }

    internal sealed partial class CostaVehicle
    {
        // Mesmos eixos e convenção de nomes da oficina, da direção e das avarias.
        private bool MotoDoAtelie(HarborBlockout arte, Color tinta, bool detalhada)
        {
            bool chopper = style == Style.Cruiser;
            string modelo = chopper ? "Cruiser" : "StreetBike";
            bool leve = !detalhada || Application.isMobilePlatform;
            var partes = arte.ConsultarAtelie(leve ? modelo + "Leve" : modelo, modelo);
            if (partes == null) return false;
            float eixo = chopper ? .91f : .83f;
            for (int i = 0; i < wheels.Length; i++)
            {
                wheels[i] = new GameObject("Motorcycle wheel").transform;
                wheels[i].SetParent(shell, false);
                wheels[i].localPosition = new Vector3(0, .34f, i == 0 ? -eixo : eixo);
            }
            steeringPivot = new GameObject("Guidao").transform;
            steeringPivot.SetParent(shell, false);
            steeringPivot.localPosition = new Vector3(0, 1.10f, .51f);
            foreach (var peca in partes)
            {
                Transform pai = peca.Eixo switch { 1 => wheels[0], 2 => wheels[1], 3 => steeringPivot, _ => shell };
                var parte = arte.InstalarPeca(pai, peca, tinta);
                if (peca.Malha.name == "Tire") arte.Orla.Revestir(parte, true);
                if (pai != shell) parte.localPosition -= pai.localPosition;
                if (peca.Malha.name == "Deformable front trim") orlaFront = parte;
                if (peca.Malha.name == "Deformable rear trim") orlaRear = parte;
            }
            return true;
        }
    }
}

