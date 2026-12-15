using CostaLivre;
using UnityEngine;

// Reutiliza o coletor do litoral e os geradores reais. Não há simulação
// de câmera, rasterizador, TextMesh ou física do Unity nesta suíte.
int completo = 0, leve = 0;
foreach (var (id, legenda) in new[] { (0,"FAROL DO COBRE"), (1,"ASTROLÁBIO DO SAL"), (2,"VELAS DO POENTE") })
{
    var a = new CostaCity();
    var b = new CostaCity {RuaLeve = true};
    int custoA = a.MedirMarco(id, legenda);
    int custoB = b.MedirMarco(id, legenda);
    if (!a.art.colisoes.SequenceEqual(b.art.colisoes) || !a.art.placas.SequenceEqual(b.art.placas))
        throw new Exception($"{legenda}: o perfil leve alterou volumes ou letreiros");
    if (custoB >= custoA) throw new Exception($"{legenda}: a opção leve não reduziu a geometria");
    completo += custoA;
    leve += custoB;
    Console.WriteLine($"{legenda}: {custoA}/{custoB} triângulos nominais (completo/leve)");
}
if (completo > 2100 || leve > 1440) throw new Exception("Orçamento geométrico excedido");
Console.WriteLine($"Três marcos: {completo}/{leve} triângulos nominais, sem glifos, antes do batching.");

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        internal int MedirMarco(int id, string legenda)
        {
            bool ilha=id==0;
            if (ilha) FarolDoCobre();
            else MarcoDoParque(ParqueRegional(id), id==1);
            var visita=ilha ? VisitaFarol : VisitaDaAlameda(id);
            var placa=art.placas.Single();
            if (placa.texto!=legenda || art.colisoes.Count!=2)
                throw new Exception($"{legenda}: quantidade de sólidos ou identificação");
            var baseDoMarco=art.colisoes[0];
            var borda=ilha ? baseDoMarco.p.z-baseDoMarco.s.z*.5f : baseDoMarco.p.x+baseDoMarco.s.x*.5f;
            float recuo=ilha ? borda-placa.p.z : placa.p.x-borda;
            float alinhamento=ilha ? placa.p.x-visita.x : placa.p.z-visita.z;
            float distancia=ilha ? placa.p.z-visita.z : visita.x-placa.p.x;
            if (MathF.Abs(alinhamento)>.001f || recuo is <.03f or >.09f || distancia is <1.5f or >2.5f ||
                placa.p.y<=.25f || placa.p.y>=baseDoMarco.s.y)
                throw new Exception($"{legenda}: placa fora da face de visita");

            foreach (var (_,p,s) in art.colisoes)
                if (MathF.Abs(visita.x-p.x)<s.x*.5f+.5f && MathF.Abs(visita.z-p.z)<s.z*.5f+.5f)
                    throw new Exception($"{legenda}: visita bloqueada");

            // Conta cubos (sólidos, detalhes e travessas) e os índices de
            // cada perfil de revolução. Não é medição de draw calls.
            int custo=12*(art.colisoes.Count+art.detalhes);
            foreach (var m in art.modulosUrbanos)
            {
                if (!float.IsFinite(m.centro.magnitude) || !float.IsFinite(m.mundo.S.magnitude) ||
                    m.mundo.S.x<=0 || m.mundo.S.y<=0 || m.mundo.S.z<=0)
                    throw new Exception($"{legenda}: módulo inválido");
                custo+=m.forma==art.cubeMesh ? 12 : m.forma.triangles.Length/3;
            }
            return custo;
        }
    }
}
