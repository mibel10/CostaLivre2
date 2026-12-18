using System;
using UnityEngine;
using Mecanica = CostaLivre.CostaVehicle;

namespace CostaLivre
{
    // A cena de teste tem piso plano, sem obstáculos. Não há simulação de parkour.
    internal sealed class CostaCaminhoDaTestemunha
    {
        // Piso do laboratório sem obstáculos; NavMesh real só é testável no Player.
        internal void Limpar() { }
        internal Vector3 Mover(Vector3 a, Vector3 b, float dt) => Vector3.MoveTowards(a, b, 4.4f * dt);
    }

    internal static class CostaParkour
    {
        internal enum Move { None, Mantle, WallRun, WallKick, WallClimb, Dash, Dive, Grapple }
        internal const float ClimbTime = .44f, WallTime = .67f, WallSpeed = 6.7f;
        internal const float JanelaDeEsquiva = .14f;
        internal const float WallClimbTime = .60f;
        internal const float WallClimbSpeed = 4.8f;

        internal static bool Impulso(Move move) => move is Move.Dash or Move.Dive or Move.Grapple;
        internal static float Duracao(Move move) => move == Move.Grapple ? 1.25f : move == Move.Dive ? .46f : .22f;
        internal static float Velocidade(Move move) => move == Move.Grapple ? 23f : move == Move.Dive ? 10f : 15f;
        internal static float Custo(Move move) => move == Move.Grapple ? 2.4f : 1.5f;

        internal static bool TryWallClimb(Vector3 p, Vector3 d, out Vector3 n) => throw new NotSupportedException();
        internal readonly struct Ledge
        {
            internal Vector3 End => throw new NotSupportedException();
            internal Vector3 Direction => throw new NotSupportedException();
            internal Vector3 Point(float t) => throw new NotSupportedException();
            internal bool NearPath(Vector3 p) => throw new NotSupportedException();
        }
        internal static Func<Vector3, bool> EspacoDoEnsaio;
        internal static bool Fits(Vector3 p) => EspacoDoEnsaio?.Invoke(p) ?? true;
        internal static bool Sweep(Vector3 a, Vector3 b) => true;
        internal static Vector3 Planar(Vector3 d) => new Vector3(d.x,0,d.z).normalized;
        internal static bool TryLedge(Vector3 p,Vector3 d,bool assistido,out Ledge ledge,bool bancoEstreito=false) => throw new NotSupportedException();
        internal static bool TryWall(Vector3 p,Vector3 d,out Vector3 n,out Vector3 lado) => throw new NotSupportedException();
        internal static bool TryWall(Vector3 p,Vector3 d,out Vector3 n,out Vector3 lado,out float distancia) =>
            throw new NotSupportedException();
        internal static bool ApoioNaBorda(Vector3 p,Collider corpo) => throw new NotSupportedException();
        internal static bool TryVault(in Ledge ledge, Collider own, out Ledge vault) => throw new NotSupportedException();
        internal static float DistanciaBorda(Vector3 p, in Ledge ledge) => throw new NotSupportedException();
        internal static bool ApoioAbaixoDoCofre(Vector3 p, Collider own) => throw new NotSupportedException();
        internal static int FallDamage(float h,bool rolou) => Mathf.Min(120, Mathf.FloorToInt(Mathf.Max(0, h - 3.8f) * (rolou ? 5f : 13f)));
    }

    internal sealed partial class CostaSession
    {
        // As conversões de ângulo da Unity chamariam código nativo, ausente no .NET.
        internal readonly record struct Quaternion(float yaw)
        {
            internal Vector3 eulerAngles => new(0, yaw, 0);
            internal static Quaternion Euler(float x, float y, float z) => new(y);
            internal static Quaternion Inverse(Quaternion q) => new(-q.yaw);
            internal static Quaternion LookRotation(Vector3 v) => new(Mathf.Atan2(v.x,v.z) * Mathf.Rad2Deg);
            public static Vector3 operator *(Quaternion q, Vector3 v)
            {
                float c = Mathf.Cos(q.yaw * Mathf.Deg2Rad), s = Mathf.Sin(q.yaw * Mathf.Deg2Rad);
                return new Vector3(v.x*c + v.z*s, v.y, v.z*c - v.x*s);
            }
        }

        // Os chamadores da cena real são compilados, mas não executados no teste.
        internal CostaSession(Mecanica[] carros, CostaWorldDamage dano, CostaTraffic trafego, CostaInteriors locais) =>
            throw new NotSupportedException();

        internal sealed class CostaVehicle : ICostaAcessoAoCarro
        {
            public bool Disponivel { get; set; } = true;
            public Vector3 Direita => Vector3.right;
            internal int portaBloqueada;
            internal bool desviar;
            public bool Saida(Vector3 centro, int lado, out Vector3 ponto)
            {
                ponto = centro + Vector3.right * lado * 1.64f;
                return portaBloqueada != 2 && lado != portaBloqueada;
            }
            public bool Livre(Vector3 de, Vector3 ate) => !desviar || de.z > .8f || ate.z > .8f;
            public bool Contorno(Vector3 porta, int indice, out Vector3 ponto)
            {
                ponto = porta + Vector3.forward;
                return indice == 0;
            }
            internal sealed class TransformTeste
            {
                internal TransformTeste gameObject => this;
                internal bool activeSelf { get; private set; } = true;
                internal void SetActive(bool active) => activeSelf = active;
                internal Vector3 position;
                internal Quaternion rotation;
                internal Vector3 eulerAngles => rotation.eulerAngles;
                internal void SetPositionAndRotation(Vector3 p, Quaternion q) => (position,rotation) = (p,q);
            }

            internal readonly TransformTeste Root = new();
            internal int ExtrasMask { get; private set; }
            internal void ApplyExtras(int extras) => ExtrasMask = extras;
            internal Vector3 Home;
            internal bool IsBike { get; set; }
            internal int SeatCount => IsBike || Mecanica.Servico21(VisualStyle) ? 2 : 4;
            internal bool Customizable { get; set; }
            internal Color OriginalPaint => throw new NotSupportedException();
            internal Mecanica.Style VisualStyle { get; set; }
            internal bool TemAcabamentoDaOrla => throw new NotSupportedException();
            public static implicit operator Mecanica(CostaVehicle v) => throw new NotSupportedException();
            internal const int GarageSize = Mecanica.GarageSize;
            internal const int NetworkGarageSize = Mecanica.NetworkGarageSize,
                FrotaOnlineSize = Mecanica.FrotaOnlineSize, PrimeiroServicoOnline = Mecanica.PrimeiroServicoOnline,
                ModeloServicoCount = Mecanica.ModeloServicoCount;
            internal static bool IndiceDeTransito(int idx) => Mecanica.IndiceDeTransito(idx);
            internal static int IndiceServico21(Mecanica.Style modelo, bool online) => Mecanica.IndiceServico21(modelo, online);
            internal static bool IndiceDeServico21(int idx, bool online) => Mecanica.IndiceDeServico21(idx, online);
            internal static Mecanica.Style EstiloServico21(int idx, bool online) => Mecanica.EstiloServico21(idx, online);
            internal bool RetiradoDoFluxo;
            internal static float TracaoDanificada(int mascara) => Mecanica.TracaoDanificada(mascara);
            internal float LimiteDosPneus(int mascara) => System.Numerics.BitOperations.PopCount((uint)mascara) switch
            {
                0 => TopSpeed, 1 => TopSpeed * .75f, 2 => TopSpeed * .45f, 3 => TopSpeed * .20f, _ => 10f / 3.6f
            };
            internal const float NitroSpeedMultiplier = Mecanica.NitroSpeedMultiplier,
                NitroAccelerationMultiplier = Mecanica.NitroAccelerationMultiplier, NitroThreshold = Mecanica.NitroThreshold;
            internal float BodyLength => 4f;
            internal float ExitOffset => IsBike ? .91f : 1.64f;
            internal float TopSpeed => 30;
            internal float Acceleration => 7;
            internal float BrakePower => 20;
            internal float ReverseSpeed => 5;
            internal bool HasNitro => false;
            internal static float DecodeSpeed(int n) => Mecanica.DecodeSpeed(n);
            internal static int EncodeSpeed(float n) => Mecanica.EncodeSpeed(n);
            internal static float PlanarVehicleDistance(Vector3 v) => Mecanica.PlanarVehicleDistance(v);
            internal static float StepNitro(float n,bool ativo,float dt) => Mecanica.StepNitro(n,ativo,dt);
            internal bool ValidTravelYaw(float delta, Vector3 v, float dt) => delta <= .01f;
            internal bool ValidNetworkTravel(Vector3 p,float yaw,Vector3 q,float yaw2,float v,float u,bool allowLateralSlide) =>
                throw new NotSupportedException();
            internal bool SweepsPedestrian(Vector3 a,Vector3 b,Quaternion rot,Vector3 p,float h,float r) =>
                throw new NotSupportedException();
            internal void AvaliarIncendioPorImpacto(float velocidade) => AvaliarIncendioPorImpacto(velocidade, 0f, 0f, 0);
            internal void AvaliarIncendioPorImpacto(float velocidade, float frente, float tras, int blindagem) =>
                FuelBurning |= !Wrecked && CostaDanoVeicular.Incendeia(velocidade, frente, tras, blindagem);
            internal static int DanoDaEjecao(float velocidade) => Mecanica.DanoDaEjecao(velocidade);
            internal bool TryBestExit(Vector3 p, Quaternion q, int lado, out int ladoReal, out Vector3 saida)
            {
                ladoReal = lado;
                if (TryExit(p, q, lado, out saida)) return true;
                ladoReal = -lado;
                return TryExit(p, q, ladoReal, out saida);
            }
            internal bool TryExit(Vector3 p, Quaternion q, int lado, out Vector3 saida)
            {
                saida = p + q * Vector3.right * (lado * 2.2f);
                return portaBloqueada != 2 && portaBloqueada != lado;
            }
            internal bool TentarSaidaNaDirecao(Vector3 p, Vector3 deslocamento, out Vector3 saida) =>
                TentarPisoDaSaida(p + deslocamento, out saida);
            internal static bool TentarPisoDaSaida(Vector3 ponto, out Vector3 saida)
            {
                saida = ponto;
                return CostaParkour.Fits(ponto);
            }
            internal bool TryBoard(Vector3 origem, Vector3 p, Quaternion q, out int lado, out Vector3 passo)
            {
                lado = origem.x < p.x ? -1 : 1;
                return TryExit(p, q, lado, out passo);
            }
            internal void ApplyBuild(long ajuste) { if (ajuste != 0 && !Customizable) throw new NotSupportedException(); }
            internal bool SetAuthoritativePose(Vector3 p, float yaw)
            {
                Root.SetPositionAndRotation(p, new Quaternion(yaw));
                return false;
            }
            internal float SignedSpeed => 0;
            internal float RiderLean => 0;
            internal bool NitroActive => false;
            internal float NitroCharge => 1;
            internal Vector2 Damage => default;
            internal Collider DriveObstacle => null;
            internal float ImpactNormalSpeed => 0;
            internal Vector3 ImpactDirection => default;
            internal bool FuelBurning { get; private set; }
            internal bool Wrecked { get; private set; }
            internal int TireMask => 0;
            internal int GlassMask => 0;
            internal void Reset() { Root.position = Home; FuelBurning = Wrecked = false; }
            internal void Drive(Vector2 entrada, bool freio, bool nitro, bool ilimitado, float dt) { } // pose injetada
            internal bool OwnsCollider(Collider c) => false;
            internal (float Piso, float Teto)? CorredorVertical;
            internal float SimulatedTravel(Vector3 p, Quaternion q, Vector3 d, float alcance)
            {
                if (CorredorVertical is not { } limites || Mathf.Abs(d.y) != 1f)
                    throw new NotSupportedException();
                float folga = d.y > 0f ? limites.Teto - p.y : p.y - limites.Piso;
                return Mathf.Clamp(folga, 0f, alcance);
            }
            internal float SimulatedTravel(Vector3 p, Quaternion q, Vector3 d, float alcance, out RaycastHit contato)
            {
                contato = default;
                return SimulatedTravel(p, q, d, alcance);
            }
            internal bool FollowChaosHeight(float y, bool snap) => throw new NotSupportedException();
            internal bool IncendioInjetado;
            internal bool TickCombat(float dt, object contexto, out bool explodiu)
            {
                explodiu = IncendioInjetado;
                Wrecked |= explodiu;
                IncendioInjetado = false;
                return explodiu;
            }
            internal bool TryHitLocalized(Vector3 p, int dano, object contexto, out bool atingiu) => throw new NotSupportedException();
            internal void StopForBoarding() { }
            internal void ResetCombat() { }
            internal void SetDamage(Vector2 v) { }
            internal bool PodeRestaurarEm(Vector3 p, Quaternion r, Collider jogador) => true;
            internal bool TravarTrajetoGuincho;
            internal bool TrajetoLivre(Vector3 de, Vector3 ate, Quaternion inicio, Quaternion fim) => !TravarTrajetoGuincho;
            internal bool CorrigirEncaixe(Vector3 p, Quaternion r, out Vector3 destino)
            {
                destino = p;
                return false;
            }
            internal void FollowPresentation() { }
        }
    }
}
