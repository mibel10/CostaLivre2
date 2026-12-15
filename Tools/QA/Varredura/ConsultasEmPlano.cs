#if CL2_QA_GEOMETRIA
// Adaptador independente do PhysX: obstáculo pontual contra o volume varrido.
// A fronteira de um BoxCollider real fica alguns centímetros além do ponto.
// Os casos não tentam distinguir contatos separados por menos da meia largura.
namespace UnityEngine
{
    public partial struct Quaternion
    {
        public static float Angle(Quaternion a, Quaternion b) =>
            MathF.Abs(Mathf.DeltaAngle(a.EulerAngles.y, b.EulerAngles.y));

        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) =>
            Euler(0, a.EulerAngles.y + Mathf.DeltaAngle(a.EulerAngles.y, b.EulerAngles.y) * t, 0);
    }

    public class BoxCollider : Collider
    {
        public Vector3 size;
        public BoxCollider() => Physics.Pontos.Add(this);
    }

    public static partial class Physics
    {
        internal static readonly List<BoxCollider> Pontos = new();

        // Intervalo de tempo normalizado no qual um ponto ocupa uma faixa do chassi.
        static bool Faixa(float origem, float delta, float limite, ref float entrada, ref float saida)
        {
            if (MathF.Abs(delta) < .000001f) return MathF.Abs(origem) <= limite;
            float a = (-limite - origem) / delta, b = (limite - origem) / delta;
            entrada = MathF.Max(entrada, MathF.Min(a, b));
            saida = MathF.Min(saida, MathF.Max(a, b));
            return entrada <= saida;
        }

        static int Consulta(Vector3 centro, Vector3 metade, Vector3 deslocamento, Quaternion giro,
            Collider[] sobreposicoes, RaycastHit[] impactos, int camadas, QueryTriggerInteraction gatilhos)
        {
            if (camadas != DefaultRaycastLayers || gatilhos != QueryTriggerInteraction.Ignore)
                throw new Exception("Camadas ou gatilhos inesperados");
            int n = 0;
            Quaternion inversa = Quaternion.Euler(0, -giro.EulerAngles.y, 0);
            Vector3 d = inversa * -deslocamento;
            foreach (BoxCollider obstaculo in Pontos)
            {
                if (obstaculo.isTrigger || !obstaculo.enabled) continue;
                Vector3 p = inversa * (obstaculo.transform.position - centro);
                float de = 0, ate = 1;
                if (!Faixa(p.x, d.x, metade.x, ref de, ref ate) ||
                    !Faixa(p.y, d.y, metade.y, ref de, ref ate) ||
                    !Faixa(p.z, d.z, metade.z, ref de, ref ate)) continue;
                // BoxCast não é usado para contatos existentes no início.
                if (impactos != null && de <= 0) continue;
                if (sobreposicoes != null) sobreposicoes[n] = obstaculo;
                else impactos[n] = new RaycastHit(default, default, obstaculo);
                if (++n == (sobreposicoes?.Length ?? impactos.Length)) break;
            }
            return n;
        }

        public static int OverlapBoxNonAlloc(Vector3 p, Vector3 m, Collider[] c, Quaternion q, int l, QueryTriggerInteraction t) =>
            Consulta(p, m, default, q, c, null, l, t);

        public static int BoxCastNonAlloc(Vector3 p, Vector3 m, Vector3 d, RaycastHit[] c, Quaternion q,
            float alcance, int l, QueryTriggerInteraction t) => Consulta(p, m, d * alcance, q, null, c, l, t);
    }
}
#endif
