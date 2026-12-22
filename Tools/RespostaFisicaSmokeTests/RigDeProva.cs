// Executa o arquivo de produção HarborCharacter.Impacto.cs em .NET com
// rotações compostas e pontos de junta do Blender. Não emula Animator,
// renderização, skinning, física do cenário ou comportamento nativo da Unity.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Q = System.Numerics.Quaternion;
using V = System.Numerics.Vector3;

namespace UnityEngine
{
    internal record struct Vector3(float x, float y, float z)
    {
        internal V N => new(x,y,z);
        internal Vector3(V v) : this(v.X,v.Y,v.Z) {}
        public static Vector3 operator +(Vector3 a,Vector3 b) => new(a.N+b.N);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.N-b.N);
        public static Vector3 operator -(Vector3 a) => new(-a.N);
        public static Vector3 operator *(Vector3 a,float b) => new(a.N*b);
        internal float magnitude => N.Length();
        internal float sqrMagnitude => N.LengthSquared();
        internal Vector3 normalized => magnitude > .00001f ? new(V.Normalize(N)) : default;
        internal static Vector3 up => new(V.UnitY);
        internal static Vector3 Cross(Vector3 a,Vector3 b) => new(V.Cross(a.N,b.N));
        internal static float Dot(Vector3 a,Vector3 b) => V.Dot(a.N,b.N);
        internal static float Angle(Vector3 a,Vector3 b) =>
            MathF.Acos(Math.Clamp(Dot(a.normalized,b.normalized),-1,1))*180f/MathF.PI;
    }

    internal record struct Quaternion(Q N)
    {
        internal static float Dot(Quaternion a, Quaternion b) => Q.Dot(a.N,b.N);
        internal static Quaternion identity => new(Q.Identity);
        internal static Quaternion AngleAxis(float graus,Vector3 eixo) =>
            eixo.sqrMagnitude < 1e-10f ? identity : new(Q.CreateFromAxisAngle(eixo.normalized.N,graus*MathF.PI/180));
        internal static Quaternion FromToRotation(Vector3 a,Vector3 b) =>
            AngleAxis(Vector3.Angle(a,b),Vector3.Cross(a,b));
        internal static Quaternion RotateTowards(Quaternion a,Quaternion b,float limite)
        {
            float graus = MathF.Acos(Math.Clamp(MathF.Abs(Q.Dot(a.N,b.N)),0,1))*360f/MathF.PI;
            return graus <= limite ? b : new(Q.Slerp(a.N,b.N,limite/graus));
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new(Q.Normalize(a.N*b.N));
        public static Vector3 operator *(Quaternion a, Vector3 b) => new(V.Transform(b.N,a.N));
    }

    internal static class Mathf
    {
        internal static float Min(float a, float b) => MathF.Min(a,b);
        internal static float Max(float a, float b) => MathF.Max(a,b);
        internal static float Sqrt(float x) => MathF.Sqrt(x);
        internal static float Abs(float x) => MathF.Abs(x);
        internal static float Clamp(float x,float a,float b) => Math.Clamp(x,a,b);
    }

    internal sealed class Transform
    {
        internal readonly Transform pai;
        internal Transform(Transform p = null) => pai = p;
        internal Vector3 localPosition;
        internal Quaternion localRotation = Quaternion.identity;
        internal Vector3 position
        {
            get => pai == null ? localPosition : pai.position + pai.rotation * localPosition;
            set => localPosition = pai == null ? value : new Quaternion(Q.Inverse(pai.rotation.N)) * (value-pai.position);
        }
        internal Quaternion rotation
        {
            get => pai == null ? localRotation : pai.rotation * localRotation;
            set => localRotation = pai == null ? value : new Quaternion(Q.Inverse(pai.rotation.N)) * value;
        }
        internal Vector3 forward => rotation * new Vector3(V.UnitZ);
        internal Vector3 right => rotation * new Vector3(V.UnitX);
        internal Vector3 up => rotation * Vector3.up;
        internal void SetLocalPositionAndRotation(Vector3 p, Quaternion r) => (localPosition,localRotation) = (p,r);
    }

    internal record GameObject(Transform transform);
}

namespace CostaLivre
{
    using UnityEngine;
    internal static class CostaCitizenNavigation
    {
        internal static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
    }

    internal sealed partial class HarborCharacter
    {
        private readonly Transform Root = new();
        private readonly GameObject mesh;
        private readonly Transform meshVisual;
        private readonly Transform Chest,Head,leftShoulder,leftElbow,leftHand,rightShoulder,rightElbow,rightHand;
        private readonly Transform leftThigh,leftCalf,leftFoot,rightThigh,rightCalf,rightFoot;
        private readonly Transform[] pontos;

        private HarborCharacter(float[] v)
        {
            mesh = new GameObject(new Transform(Root));
            meshVisual = mesh.transform;
            int i = 0;
            Transform Junta(Transform pai) => new(pai) { position = new Vector3(v[i++],v[i++],v[i++]) };
            pontos = new[] {
                Chest = Junta(mesh.transform), Head = Junta(Chest),
                leftShoulder = Junta(Chest), leftElbow = Junta(leftShoulder), leftHand = Junta(leftElbow),
                rightShoulder = Junta(Chest), rightElbow = Junta(rightShoulder), rightHand = Junta(rightElbow),
                leftThigh = Junta(mesh.transform), leftCalf = Junta(leftThigh), leftFoot = Junta(leftCalf),
                rightThigh = Junta(mesh.transform), rightCalf = Junta(rightThigh), rightFoot = Junta(rightCalf)
            };
        }

        internal static void Verificar(string caminho)
        {
            int amostras = 0, transicoes = 0, trocasDeLOD = 0;
            float peito = 0f, distante = 0f;
            string ponto = "";
            float pior = float.MaxValue, maiorDeriva = 0f;
            foreach (string linha in File.ReadLines(caminho))
            {
                var p = linha.Split(' ');
                var ator = new HarborCharacter(p.Skip(2).Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray());
                var antes = ator.pontos.Select(x => x.position).ToArray();
                foreach (int rumo in new[] { 0,45,90,135,180,225,270,315 })
                {
                    var eixo = Quaternion.AngleAxis(rumo,Vector3.up) * ator.Root.right;
                    var empurrao = Vector3.Cross(eixo,Vector3.up);
                    ator.ReagirAoImpacto(empurrao,.2f,.9f);
                    var cabeca = ator.Head.position;
                    if ((cabeca - antes[1]).magnitude < .001f) throw new Exception("sem resposta "+linha);
                    ator.ReagirAoImpacto(empurrao,.2f,.9f);
                    if ((cabeca - ator.Head.position).magnitude > .0001f) throw new Exception("abalo acumulado");
                    CostaQueda queda = default;
                    queda.Iniciar(.78f);
                    for (int f=0; f<88; f++)
                    {
                        queda.Avancar(1f/60f,false);
                        if (f is not (7 or 14 or 25 or 87)) continue;
                        foreach (bool detalhe in new[] { true, false })
                        {
                            ator.AplicarQueda(eixo,queda,detalhe);
                            if (ator.Root.rotation != Quaternion.identity || ator.Root.position != default)
                                throw new Exception("autoridade do Root");
                            if (f==87 && detalhe && ator.Chest.position.y > peito)
                            {
                                peito = ator.Chest.position.y;
                                ponto = p[0] + " " + p[1] + " rumo " + rumo;
                            }
                            if (f==87 && !detalhe) distante = Math.Max(distante,ator.Chest.position.y);
                            foreach (var junta in ator.pontos)
                            {
                                if (!CostaCitizenNavigation.Finite(junta.position)) throw new Exception("posição inválida");
                                if (f == 87) pior = Math.Min(pior,junta.position.y);
                            }
                            amostras++;
                        }
                        // Recuperação e novo abalo podem ocorrer entre avaliações da animação.
                        ator.ReagirAoImpacto(empurrao,.2f,.9f);
                        if ((cabeca - ator.Head.position).magnitude > .0001f)
                            throw new Exception("abalo herdou pose da queda encerrada");
                        ator.RetirarQueda();
                        ator.RetirarAbalo();
                        for (int i=0;i<antes.Length;i++)
                            if ((ator.pontos[i].position - antes[i]).magnitude > .0001f)
                                throw new Exception("devolução acumulou articulações da queda");
                        transicoes++;
                        bool leve = rumo % 90 == 0; // perfis alternados entre as direções
                        float limite = leve ? 18f : 35f;
                        float dentro = limite * limite * .72f, fora = limite * limite * 1.25f;
                        void ConferirLOD(Action<float> apresentar)
                        {
                            apresentar(dentro);
                            if (!ator.quedaDetalhada) throw new Exception("aproximação não refinou juntas");
                            apresentar(limite * limite * 1.04f);
                            if (!ator.quedaDetalhada) throw new Exception("oscilação tirou detalhes");
                            apresentar(fora);
                            if (ator.quedaDetalhada) throw new Exception("afastamento não simplificou juntas");
                            apresentar(limite * limite * .96f);
                            if (ator.quedaDetalhada) throw new Exception("oscilação trouxe detalhes");
                            apresentar(dentro);
                            if (!ator.quedaDetalhada) throw new Exception("aproximação não recuperou detalhes");
                            trocasDeLOD += 5;
                        }
                        ConferirLOD(d => ator.ApresentarQuedaLocal(eixo, queda, d, leve));
                        ator.RetirarQueda();
                        ator.Root.rotation = Quaternion.AngleAxis(queda.Inclinacao,eixo);
                        ConferirLOD(d => ator.ApresentarQuedaRemota(d, leve));
                        ator.RetirarQueda();
                        ator.ApresentarQuedaRemota(1f,false);
                        var remota = ator.Head.position;
                        ator.ApresentarQuedaRemota(1f,false);
                        if ((remota-ator.Head.position).magnitude > .0001f) throw new Exception("réplica acumulada");
                        ator.RetirarQueda();
                        ator.Root.rotation = Quaternion.identity;
                        for (int i=0;i<antes.Length;i++)
                            maiorDeriva = Math.Max(maiorDeriva, (ator.pontos[i].position-antes[i]).magnitude);
                    }
                }
            }
            Console.WriteLine($"Posição Y máxima do peito em repouso: {peito:F3} m ({ponto}), LOD {distante:F3} m");
            Console.WriteLine($"Rig .NET/FBX: {amostras} poses; menor Y de junta em repouso {pior:F4} m; deriva após reset {maiorDeriva:G4} m.");
            Console.WriteLine($"Ciclo de queda: {transicoes} transições para abalo e {trocasDeLOD} verificações de LOD (local e réplica).");
            if (amostras == 0 || !(pior >= -.001f && maiorDeriva < .0001f && peito < .35f && distante < .35f)) throw new Exception("apoio ou reset");
        }
    }
}
