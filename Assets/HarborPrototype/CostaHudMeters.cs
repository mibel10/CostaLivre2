using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaHudMeters
    {
        private const float DamageHold = .38f;
        private const float DamageFade = .19f;
        private const float DamageVisibility = 4f;
        private const float Width = CostaHudLayout.LarguraMedidor;
        private const int MaximumSpeedLabel = 360;
        private static readonly Color Healthy = new(.42f, .80f, .54f);
        private static readonly Color DamageTrail = new(1f, .89f, .64f);

        private sealed class Meter
        {
            private readonly CanvasGroup group;
            private readonly GameObject host;
            // O grupo é privado: nenhum outro sistema escreve seu alfa.
            // Layout, desenho e fade leem a mesma amostra já aplicada.
            internal float Alpha { get; private set; }
            internal readonly RectTransform Layout;
            internal readonly Text Label, Unit;
            internal readonly Image Bar;
            private readonly Image back;
            internal readonly Image Trail;
            private readonly Image marcaDeLimite;
            private int ultimoLimite;
            private readonly float barWidth;
            private float fill = -1f, trail = -1f;

            internal Meter(Transform parent, Font font, string name, float height, bool speed = false, bool ghost = false, bool tv = false)
            {
                Layout = Element(parent, name, 0, 0, Width, height);
                host = Layout.gameObject;
                group = host.AddComponent<CanvasGroup>();
                group.alpha = 0;
                group.interactable = false;
                group.blocksRaycasts = false;
                back = ColorPanel(Layout, "Background", 0, 0, Width, height, HarborHud.Panel);
                float inset = speed ? 10 : 7;
                barWidth = Width - inset * 2;
                float y = speed ? 38 : height - 5;
                float trackHeight = speed ? 4 : 3;
                ColorPanel(Layout, "Track", inset, y, barWidth, trackHeight, HarborHud.Edge);
                if (ghost)
                    Trail = ColorPanel(Layout, "Delayed damage", inset, y, 0, trackHeight, DamageTrail);
                Bar = ColorPanel(Layout, "Fill", inset, y, 0, trackHeight, HarborBlockout.Mint);
                Label = MakeLabel(Layout, font, "Label", inset, speed ? 3 : 0, speed ? 86 : barWidth - 42,
                    speed ? 32 : height - 4, speed ? (tv ? 30 : 28) : (tv ? 15 : 13), HarborHud.Paper);
                if (speed)
                {
                    Unit = MakeLabel(Layout, font, "Unit", 96, 11, 48, 22, 12, HarborHud.Muted);
                    Unit.text = "km/h";
                    for (int i = 1; i < 8; i++)
                        ColorPanel(Layout, "Division", inset + barWidth * i / 8f, y, 1, trackHeight, HarborHud.Panel);
                    // Uma marca na própria escala: sem painel, texto ou hitbox extra.
                    marcaDeLimite=ColorPanel(Layout,"Limite de passeio",inset,y-2f,2f,trackHeight+4f,HarborBlockout.Amber);
                    marcaDeLimite.gameObject.SetActive(false);
                }
                else
                    Unit = MakeLabel(Layout, font, "Value", Width - inset - 43, 0, 43, height - 4,
                        tv ? 15 : 13, HarborHud.Paper);
                Unit.alignment = TextAnchor.MiddleRight;
            }

            internal void MarcarLimite(int kmh)
            {
                if(marcaDeLimite==null||ultimoLimite==kmh)return;
                ultimoLimite=kmh;
                bool visivel=kmh>0;
                marcaDeLimite.gameObject.SetActive(visivel);
                if(visivel)
                {
                    Vector2 p=marcaDeLimite.rectTransform.anchoredPosition;
                    p.x=10f+barWidth*Mathf.Clamp01(kmh/240f)-1f;
                    marcaDeLimite.rectTransform.anchoredPosition=p;
                }
            }

            internal void Show(bool show, float damping, float fatorAlfa = 1f)
            {
                float alvo = show ? Mathf.Clamp01(fatorAlfa) : 0f;
                float alpha = alvo <= 0f ? HarborHud.Approach(Alpha, false, damping)
                    : Mathf.Abs(Alpha - alvo) < 0.002f ? alvo : Mathf.Lerp(Alpha, alvo, damping);
                if (alpha != Alpha)
                {
                    group.alpha = alpha;
                    // Leia de volta somente depois de uma escrita para manter
                    // o estado efetivo da Unity (por exemplo, limites do alfa).
                    Alpha = group.alpha;
                }
                bool ativo = alpha > 0f;
                if (host.activeSelf != ativo)
                    host.SetActive(ativo);
            }

            internal void SetValue(string label, float value, Color color, string number = null, float ghost = 0f)
            {
                bool contrast = CostaTvSettings.ContrasteNaTv;
                Color background = contrast ? Color.black : HarborHud.Panel;
                if (back.color != background) back.color = background;
                if (number != null && Unit.text != number) Unit.text = number;
                Color accent = contrast ? Color.white : number == null ? HarborHud.Muted : color;
                if (Unit.color != accent) Unit.color = accent;
                if (Label.text != label)
                    Label.text = label;
                if (Bar.color != color)
                    Bar.color = color;
                if (marcaDeLimite != null)
                {
                    Color corMarca = contrast ? Color.white : (color == HarborBlockout.Amber ? HarborHud.Paper : HarborBlockout.Amber);
                    if (marcaDeLimite.color != corMarca) marcaDeLimite.color = corMarca;
                }
                float clamped = Mathf.Clamp01(value);
                if (clamped != fill)
                {
                    fill = clamped;
                    Bar.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barWidth * fill);
                }
                float ghostClamped = Mathf.Clamp01(ghost);
                if (Trail != null && ghostClamped != trail)
                {
                    trail = ghostClamped;
                    Trail.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barWidth * trail);
                }
            }
        }

        private readonly Canvas canvas;
        private readonly RectTransform content;
        private readonly Meter speed, stamina, health, armor;
        private readonly string[] speeds = new string[MaximumSpeedLabel + 1];
        private int speedDigit, speedUnits = -1;
        private bool displayedDriving;
        private int sampledHealth = -1, sampledArmor = -1;
        private float ghostHealth, ghostRelease, damageVisibleUntil, armorVisibleUntil, displayedSpeed;

        internal float StackHeight => 50 * speed.Alpha + 27 * stamina.Alpha +
            29 * health.Alpha + 27 * armor.Alpha;

        internal CostaHudMeters(Scene scene)
        {
            GameObject hud = new("HUD status meters", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(hud, scene);
            canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.enabled = false;
            content = Element(hud.transform, "Safe area", 0, 0, 0, 0);
            SafeAreaFitter.Current.Fit(content);
            Font font = CostaFonteDaInterface.Fonte();
            bool tv = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            speed = new Meter(content, font, "Speed", 46, speed: true, tv: tv);
            stamina = new Meter(content, font, "Stamina", 24, tv: tv);
            health = new Meter(content, font, "Health", 26, ghost: true, tv: tv);
            armor = new Meter(content, font, "Armor", 24, tv: tv);
            for (int i = 0; i < speeds.Length; i++)
                speeds[i] = i.ToString();
        }

        internal void Hide()
        {
            if (canvas != null && canvas.enabled)
                canvas.enabled = false;
        }

        internal void Release()
        {
            if (canvas != null)
                Object.Destroy(canvas.gameObject);
        }

        internal void Update(float speedMeters, float staminaRatio, int healthValue, int armorValue,
            HarborHud.Mode mode, bool danger, bool touch, float mapAlpha, float damping, int velocimetro, bool fixados = false,
            int limitePasseio=0, float opacidadeDinamica = 1f)
        {
            float now = Time.time;
            bool driving = speedMeters >= 0f;
            bool full = mode == HarborHud.Mode.Full;
            bool contextual = mode == HarborHud.Mode.Contextual;
            SampleDamage(healthValue, armorValue, now);
            float opacidade = Mathf.Clamp01(opacidadeDinamica);
            speed.Show(driving && velocimetro != 2, driving ? damping : 1f);
            speed.MarcarLimite(driving&&velocimetro!=2?limitePasseio:0);
            stamina.Show(!driving && (full || fixados || staminaRatio < .97f), damping, staminaRatio < .97f ? 1f : opacidade);
            bool alertaVida = now < damageVisibleUntil || danger;
            bool alertaColete = now < armorVisibleUntil || danger;
            health.Show(healthValue >= 0 && (full || fixados || now < damageVisibleUntil || contextual && danger), damping, alertaVida ? 1f : opacidade);
            armor.Show(armorValue >= 0 && (full || fixados || now < armorVisibleUntil || contextual && danger), damping, alertaColete ? 1f : opacidade);

            if (driving)
                displayedSpeed = FiltrarVelocidade(displayedSpeed, speedMeters, Time.unscaledDeltaTime, !displayedDriving);
            displayedDriving = driving;
            float kmh = displayedSpeed * 3.6f;
            if (speed.Alpha > 0f)
            {
                string unidade = velocimetro == 1 ? "mph" : "km/h";
                if (speed.Unit.text != unidade && velocimetro != 2)
                    speed.Unit.text = unidade;
                float valor = speed.Unit.text == "mph" ? displayedSpeed * 2.236936f : kmh;
                // Keep a Schmitt band around the displayed integer so tenths around the
                // rounding boundary do not cause alternating digits at a steady speed.
                if (speedUnits != velocimetro || !driving || Mathf.Abs(valor - speedDigit) >= .68f)
                {
                    speedDigit = Mathf.Clamp(Mathf.RoundToInt(valor), 0, MaximumSpeedLabel);
                    speedUnits = velocimetro;
                }
                speed.SetValue(speeds[speedDigit], kmh / 240f,
                    kmh > 180f ? HarborHud.Danger : kmh > 110f ? HarborBlockout.Amber : HarborHud.Foam);
            }
            if (stamina.Alpha > 0f)
                stamina.SetValue(L("Stamina", "Fôlego"), staminaRatio, HarborHud.Foam, speeds[Mathf.RoundToInt(100 * Mathf.Clamp01(staminaRatio))]);
            if (healthValue >= 0 && health.Alpha > 0f)
                health.SetValue(L("Health", "Vida"), healthValue / 100f,
                    healthValue > 55 ? Healthy : healthValue > 25 ? HarborBlockout.Amber : HarborHud.Danger, speeds[Mathf.Clamp(healthValue, 0, 100)], ghostHealth);
            if (armorValue >= 0 && armor.Alpha > 0f)
                armor.SetValue(L("Armor", "Colete"),
                    CostaSession.PoliceArmor > 0 ? armorValue / (float)CostaSession.PoliceArmor : 0f, new Color(.43f, .78f, 1f), speeds[Mathf.Clamp(armorValue, 0, CostaSession.PoliceArmor)]);

            var layout = CostaHudLayout.Current;
            SafeAreaFitter safe = layout.Safe;
            safe.Fit(content);
            float scale = safe.Scale;
            if (canvas.scaleFactor != scale)
                canvas.scaleFactor = scale;
            float top = layout.Android ? 52f : touch ? 39f + 119f * mapAlpha : safe.Height - 24f - StackHeight;
            float x = layout.Android ? layout.ColunaDireita : 18f;
            Place(speed, x, ref top, 50);
            Place(stamina, x, ref top, 27);
            Place(health, x, ref top, 29);
            Place(armor, x, ref top, 27);
            bool visible = StackHeight > 0f;
            if (canvas.enabled != visible)
                canvas.enabled = visible;
        }

        internal static float FiltrarVelocidade(float atual, float alvo, float dt, bool novoVeiculo)
        {
            if (float.IsNaN(alvo) || float.IsInfinity(alvo))
                alvo = 0;
            alvo = Mathf.Max(0, alvo);
            if (novoVeiculo || Mathf.Abs(alvo - atual) > 35f || alvo < .22f && atual < .65f)
                return alvo < .22f ? 0f : alvo;
            float tempo = alvo > atual ? .095f : .145f;
            return Mathf.Lerp(atual, alvo, 1f - Mathf.Exp(-Mathf.Clamp(dt, 0f, .25f) / tempo));
        }

        private void SampleDamage(int healthValue, int armorValue, float now)
        {
            float current = Mathf.Clamp01(healthValue / 100f);
            if (sampledHealth < 0 || healthValue < 0 || healthValue > sampledHealth)
            {
                ghostHealth = current;
                ghostRelease = damageVisibleUntil = 0f;
            }
            else if (healthValue < sampledHealth)
            {
                ghostHealth = Mathf.Max(ghostHealth, Mathf.Clamp01(sampledHealth / 100f));
                ghostRelease = now + DamageHold;
                damageVisibleUntil = now + DamageVisibility;
            }
            else if (now >= ghostRelease && ghostHealth > current)
            {
                float blend = 1f - Mathf.Exp(-Mathf.Min(Time.deltaTime, .08f) / DamageFade);
                ghostHealth = Mathf.Lerp(ghostHealth, current, blend);
                if (ghostHealth - current < .002f)
                    ghostHealth = current;
            }
            if (sampledArmor < 0 || armorValue < 0 || armorValue > sampledArmor)
                armorVisibleUntil = 0f;
            else if (armorValue < sampledArmor)
                armorVisibleUntil = now + DamageVisibility;
            sampledHealth = healthValue;
            sampledArmor = armorValue;
        }

        private static void Place(Meter meter, float x, ref float y, float row)
        {
            Vector2 position = new(x, -y);
            if (meter.Layout.anchoredPosition != position)
                meter.Layout.anchoredPosition = position;
            y += row * meter.Alpha;
        }

        private static RectTransform Element(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static Image ColorPanel(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            Image graphic = Element(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }

        private static Text MakeLabel(Transform parent, Font font, string name, float x, float y,
            float width, float height, int size, Color color)
        {
            Text label = Element(parent, name, x, y, width, height).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }
    }
}
