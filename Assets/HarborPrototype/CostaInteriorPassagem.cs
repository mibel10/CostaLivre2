using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaInteriors
    {
        private int passagemPredio = -1, passagemAndar = -1;
        private int ultimoPredioDaPassagem = -1;
        private float passagemVisibilidade, passagemMudou;
        private bool passagemDentro, passagemPronto;
        private string passagemTitulo;
        private GUIStyle passagemEstilo, passagemDetalhe;

        // Observa a soleira real e o progresso do streaming. Não toma controle,
        // não muda a posição do jogador nem fecha uma porta que o host abriu.
        internal void ObservarPassagem(Vector3 feet, bool enabled, float delta)
        {
            int id = -1, andar = 0;
            bool crossing = false, inLift = false;
            float distance = 5.8f * 5.8f;
            if (enabled)
            {
                ulong candidatos = FaixaInterior(feet.z, 0);
                for (int i = 0; i < buildings.Length && (candidatos != 0 || buildings.Length > 64); ++i, candidatos >>= 1)
                {
                    if (buildings.Length <= 64 && (candidatos & 1UL) == 0) continue;
                    var b = buildings[i];
                    var p = b.Plan;
                    bool dentro = p.Contains(feet, .16f);
                    bool pertoDaPorta = Mathf.Abs(feet.y - p.Entrance.y) < 1.6f &&
                        Mathf.Abs(feet.x - p.Entrance.x) < p.DoorSpan * .5f + 1.2f;
                    float d = (feet - p.Entrance).sqrMagnitude;
                    bool elevador = dentro && i < States.Length && States[i].moving && p.InCabin(feet, States[i].height);
                    bool abriu = i < States.Length && (States[i].open || b.DoorVisual > .20f);
                    if (!elevador && (!pertoDaPorta || (!dentro && !abriu) || d >= distance))
                        continue;
                    id = i;
                    crossing = dentro;
                    inLift = elevador;
                    andar = elevador ? Mathf.Clamp(States[i].target, 0, b.Rooms.Length - 1) : 0;
                    distance = d;
                    if (elevador) break;
                }
            }

            if (id >= 0)
            {
                var b = buildings[id];
                var sala = b.Rooms[andar];
                sala.LastNeeded = Time.unscaledTime;
                bool ready = !inLift && sala.Ready && (crossing || b.DoorVisual > .84f);
                if (id != passagemPredio || andar != passagemAndar || crossing != passagemDentro || ready != passagemPronto)
                {
                    passagemMudou = Time.unscaledTime;
                    passagemPredio = id;
                    passagemAndar = andar;
                    passagemDentro = crossing;
                    passagemPronto = ready;
                }
                if (ultimoPredioDaPassagem != id)
                {
                    ultimoPredioDaPassagem = id;
                    passagemTitulo = b.Plan.Purpose switch
                    {
                        CostaInteriorPlan.Use.Hotel => L("Hotel · Lobby", "Hotel · Saguão"),
                        CostaInteriorPlan.Use.Hospital => L("Hospital · Reception", "Hospital · Recepção"),
                        CostaInteriorPlan.Use.Garage => L("Public garage", "Garagem pública"),
                        CostaInteriorPlan.Use.Restaurant => L("Café · Dining room", "Café · Salão"),
                        CostaInteriorPlan.Use.Museum => L("Museum · Exhibition", "Museu · Exposição"),
                        CostaInteriorPlan.Use.Banco => L("Bank · Lobby", "Banco · Saguão"),
                        _ => L("Entrance", "Entrada")
                    };
                }
            }
            else passagemPredio = -1;
            bool mostrar = id >= 0 && (!passagemPronto || Time.unscaledTime - passagemMudou < (passagemDentro ? 1.2f : .48f));
            passagemVisibilidade = Mathf.MoveTowards(passagemVisibilidade, enabled && mostrar ? 1f : 0f,
                Mathf.Clamp(delta, 0f, .08f) * (mostrar ? 5.4f : 3.9f));
            if (!enabled) passagemVisibilidade = 0f;
        }

        internal void DesenharPassagem()
        {
            if (passagemVisibilidade < .01f || Event.current.type != EventType.Repaint || string.IsNullOrEmpty(passagemTitulo))
                return;
            var safe = Screen.safeArea;
            var layout = CostaHudLayout.Current;
            float scale = Mathf.Clamp(safe.width / 1050f, .65f, 1.3f);
            float width = Mathf.Min(320f*scale, safe.width*.62f);
            float alpha = passagemVisibilidade;
            float y = Screen.height - safe.yMax + safe.height * (layout.Android ? .29f : .71f);
            var area = new Rect(safe.center.x - width*.5f, y + 8f*(1f-alpha), width, 53f*scale);
            var tinta = GUI.color;
            GUI.color = new Color(.012f,.035f,.043f,.87f*alpha);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = new Color(.98f,.69f,.40f,alpha);
            GUI.DrawTexture(new Rect(area.x+11f*scale,area.y,31f*scale,2f),Texture2D.whiteTexture);
            passagemEstilo ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            passagemDetalhe ??= new GUIStyle(passagemEstilo) { fontStyle = FontStyle.Normal };
            passagemEstilo.fontSize = Mathf.RoundToInt(17f*scale);
            passagemDetalhe.fontSize = Mathf.RoundToInt(12f*scale);
            GUI.color = new Color(.98f,.94f,.87f,alpha);
            GUI.Label(new Rect(area.x+11f*scale,area.y+3f*scale,width-22f*scale,24f*scale),passagemTitulo,passagemEstilo);
            GUI.color = new Color(.77f,.83f,.85f,alpha);
            string status = passagemPronto ? L("Passage open", "Passagem aberta") :
                passagemDentro && passagemAndar > 0 ? L("Preparing the arrival floor", "Preparando o andar de destino") :
                L("Preparing the entrance", "Preparando a entrada");
            GUI.Label(new Rect(area.x+11f*scale,area.y+26f*scale,width-22f*scale,20f*scale),status,passagemDetalhe);
            GUI.color = tinta;
        }
    }
}
