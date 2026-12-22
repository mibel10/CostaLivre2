using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaTitleBackdrop
    {
        private readonly struct Shot
        {
            internal readonly Vector3 Start, End, Focus;
            internal readonly float Hour, Lens;

            internal Shot(Vector3 start, Vector3 end, Vector3 focus, float hour, float lens)
            {
                Start = start;
                End = end;
                Focus = focus;
                Hour = hour;
                Lens = lens;
            }
        }

        internal const float HoraDoCartaoDeCalado = 17.65f;
        private static readonly Shot CartaoDeCalado = new(new(34, 4.8f, 273), new(35, 5.3f, 275),
            new(53, 2.7f, 286), HoraDoCartaoDeCalado, 49);
        private static readonly Shot SantaLuz = new(new(44, 14, 24), new(49, 17, 18), new(-6, 4, 29), 9.4f, 49);
        private static readonly Shot[] Distritos =
        {
            CartaoDeCalado,
            new(new(34, 23, 451), new(41, 24, 466), new(-28, 4, 490), 18.1f, 45),
            new(new(46, 31, 681), new(52, 32, 700), new(-28, 4, 719), 20.8f, 46)
        };

        private static readonly (float Hora, float Lente, bool Inverter)[] Capitulo =
        {
            (8.6f, 47, false), (15.1f, 45, true), (18.1f, 42, false), (21.1f, 50, true)
        };

        private Shot enquadramento = SantaLuz;
        private const float ShotLength = 13f;
        private float start;
        private float darkness;

        internal float Hour { get; private set; }

        internal void Begin(int capitulo, CostaCheckpoint pontoVisitado)
        {
            start = Time.unscaledTime;
            // Não confia no ato sozinho para desbloquear vistas: um checkpoint prova que a região foi vista.
            int regiao = pontoVisitado == null ? -1 : CostaCity.RegionAt(pontoVisitado.position);
            Shot baseShot = regiao >= 0 && regiao < Distritos.Length ? Distritos[regiao] : SantaLuz;
            var perfil = Capitulo[Mathf.Clamp(capitulo, 1, Capitulo.Length) - 1];
            enquadramento = perfil.Inverter
                ? new Shot(baseShot.End, baseShot.Start, baseShot.Focus, perfil.Hora, perfil.Lente)
                : new Shot(baseShot.Start, baseShot.End, baseShot.Focus, perfil.Hora, perfil.Lente);
        }

        internal void Position(Camera camera,bool reduzirMovimento=false,bool reduzirClaroes=false)
        {
            float elapsed=Mathf.Max(0,Time.unscaledTime-start);
            float local=reduzirMovimento?ShotLength*.26f:elapsed%ShotLength;
            Shot shot=enquadramento;
            Hour=shot.Hour+local*.013f;
            Enquadrar(camera,shot,local/ShotLength);
            darkness=reduzirMovimento||reduzirClaroes?0f:1-Mathf.Min(Mathf.SmoothStep(0,1,local/.8f),
                Mathf.SmoothStep(0,1,(ShotLength-local)/.55f));
        }

        internal static void EnquadrarCalado(Camera camera) => Enquadrar(camera, CartaoDeCalado, .26f);

        private static void Enquadrar(Camera camera, Shot shot, float progresso)
        {
            float move = Mathf.SmoothStep(0, 1, progresso);
            Vector3 position = Vector3.Lerp(shot.Start, shot.End, move);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(shot.Focus - position));
            camera.fieldOfView = shot.Lens;
        }

        internal void DrawTransition()
        {
            if (Event.current.type != EventType.Repaint || darkness <= 0)
                return;
            Color previous = GUI.color;
            GUI.color = new Color(.013f, .024f, .032f, darkness);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
