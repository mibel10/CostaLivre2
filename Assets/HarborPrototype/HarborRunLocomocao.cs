using UnityEngine;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaLocomocao.Pulso pulsoAPe;
        private CostaLocomocao.Corrida corridaAPe;
        private CostaLocomocao.SaltoLocal saltoP2;
        private CostaCameraAPe cameraAPe, cameraAPeP2;
        private Vector3 velocidadeP2;
        private int quadroAnteriorP2;
        private float bracoP2, focoP2;

        // Consulta de ombro separada da proteção do braço: somente o braço
        // precisa de uma varredura por quadro. Nunca brigar com a espiada.
        private void EnquadrarAPe(Vector3 pivot, Quaternion rotacao, bool fixar)
        {
            float agora = Time.unscaledTime;
            if (!cameraAPe.Sondar(agora, Application.isMobilePlatform, fixar)) return;
            Vector3 lado = rotacao * Vector3.right * cameraAPe.Preferencia;
            bool ocupado = Physics.Raycast(pivot, lado, 1.15f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            bool outro = ocupado && Physics.Raycast(pivot, -lado, 1.15f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            shoulderSide = cameraAPe.Escolher(agora, shoulderSide, ocupado, outro);
        }

        private static CollisionFlags AvancarCapsula(CharacterController corpo, Vector3 percurso, float degrau)
        {
            CollisionFlags hit = CollisionFlags.None;
            int partes = CostaLocomocao.Trechos(percurso.magnitude);
            Vector3 passo = percurso / partes;
            for (int i = 0; i < partes; i++)
            {
                // Só o último contato indica apoio. Não repetir o impulso no
                // teto durante os subpassos restantes do mesmo quadro.
                hit = (hit & ~CollisionFlags.Below) | corpo.Move(passo);
                if ((hit & CollisionFlags.Above) != 0 && passo.y > 0f) passo.y = 0f;
            }
            // Descendo uma escada, o piso deixa de tocar a cápsula entre degraus.
            // Sondar apenas ao perder contato em marcha; jamais colar saltos,
            // rolamentos, quedas grandes ou impulsos à superfície de baixo.
            if (degrau > 0f && percurso.y <= 0f && (percurso.x != 0f || percurso.z != 0f) &&
                (hit & CollisionFlags.Below) == 0 &&
                Physics.Raycast(corpo.transform.position + Vector3.up * .085f, Vector3.down,
                    out var piso, degrau + .085f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                float altura = piso.distance - .085f;
                if (CostaLocomocao.Descer(altura, piso.normal.y, degrau))
                    hit |= corpo.Move(Vector3.down * (altura + .015f));
            }
            return hit;
        }

        // O corredor usa a camada Ignore Raycast. Sem veículo a ignorar, uma
        // consulta de primeiro impacto basta, mesmo em ruas com muitos colisores.
        private static float AlcanceAPe(Vector3 pivot, Vector3 direcao, float distancia, float raio)
        {
            if (Physics.SphereCast(pivot, raio, direcao, out var hit, distancia,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return Mathf.Min(distancia, Mathf.Max(.02f, hit.distance - .04f));
            return distancia;
        }
    }
}
