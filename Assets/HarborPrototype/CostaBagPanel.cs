using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaBagPanel
    {
        private static readonly Color Background = new(0.056f, 0.075f, 0.078f, 0.97f);
        private static readonly Color Row = new(0.14f, 0.20f, 0.20f);
        private static readonly Color Ink = new(0.89f, 0.89f, 0.83f);
        private static readonly Color Detail = new(0.65f, 0.73f, 0.68f);
        private static readonly Color Gold = new(0.91f, 0.65f, 0.40f);
        private GUIStyle heading;
        private GUIStyle label;
        private GUIStyle button;
        private GUIStyle cifra;

        private readonly CostaItemPreview preview;
        private readonly int[] order = CriarOrdemManual();
        private readonly int[] ordemPorPilha = new int[CostaBag.Catalog.Length];
        private readonly int[] contagemNaOrdemPorPilha = new int[CostaBag.Catalog.Length];
        private bool ordenarPorPilha, ordemPorPilhaValida;
        private readonly Rect[] slots = new Rect[CostaBag.Catalog.Length];
        // Indexar pelo item, não pela posição: filtros e arraste mudam a ordem.
        private readonly Linha[] linhas = new Linha[CostaBag.Catalog.Length];
        private (int itens, int saldo, bool pt) ultimoSaldo;
        private (int valor, bool pt) ultimoTotal;
        private (int quantidade, int unitario, bool pt) ultimaPilha;
        private string textoSaldo, textoTotal, textoPilha;

        private struct Linha
        {
            internal int Quantidade, Preco;
            internal bool Portugues;
            internal string TextoQuantidade, TextoPreco;
        }

        private int selected = -1;
        private int filter;
        private int drag = -1;
        private bool dragWithPointer;
        private Vector2 dragOrigin;
        private bool moved;
        private float shownAt;
        private float selectedAt;
        private float rotation, tilt, previewFov = 28f;
        private bool inspecting, inspectWithPointer;
        private Vector2 inspectPosition;

        internal CostaBagPanel(HarborBlockout art, Transform root) => preview = new CostaItemPreview(art, root);

        internal void Open()
        {
            shownAt = Time.unscaledTime;
            drag = -1;
            inspecting = false;
        }

        internal void Hide()
        {
            preview.Hide(liberarTextura: true);
            drag = -1;
            inspecting = false;
        }

        internal void Release() => preview.Release();

        private static int Category(int index) => index switch { 2 or 3 or 10 => 2, 6 or 7 or 8 => 3, _ => 1 };

        internal void Draw(CostaBag bag, int cash, bool vendor, Action<int> sell, Action close,
            Action lanterna = null, bool lanternaLigada = false, Action lanternaEconomica = null)
        {
            if (heading == null)
            {
                heading = Style(28, TextAnchor.MiddleLeft);
                label = Style(15, TextAnchor.MiddleLeft);
                button = Style(14, TextAnchor.MiddleCenter);
                cifra = Style(14, TextAnchor.MiddleRight);
            }
            Matrix4x4 before = GUI.matrix;
            Rect screen = new(0, 0, Screen.width, Screen.height);
            Rect safe = SafeAreaFitter.AreaDaTela;
            if (safe.width <= 0 || safe.height <= 0)
                safe = screen;
            Box(screen, new Color(0.03f, 0.06f, 0.07f, 0.74f));
            float scale = Mathf.Min(Mathf.Min(safe.width / 740f, safe.height / 525f), 1.8f);
            float width = safe.width / scale;
            float height = safe.height / scale;
            GUI.matrix = before * Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0),
                Quaternion.identity, new Vector3(scale, scale, 1));

            float opening = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - shownAt) / .21f));
            Rect bounds = new((width - 700) * .5f, (height - 485) * .5f + (1-opening)*12, 700, 485);
            Box(bounds, Background);
            Box(new Rect(bounds.x, bounds.y, bounds.width, 3), Gold);
            Text(new Rect(bounds.x + 23, bounds.y + 9, lanternaEconomica != null ? 260 : 440, 42),
                vendor ? L("Loot exchange", "Posto de venda") : L("Backpack", "Mochila"), heading, Ink);
            if (Button(new Rect(bounds.xMax - 98, bounds.y + 15, 75, 29), L("Close", "Fechar"), true))
            {
                GUI.matrix = before;
                close();
                return;
            }
            if (!vendor && lanterna != null && Button(new Rect(bounds.xMax-250,bounds.y+11,139,38),
                lanternaLigada ? L("Turn light off","Apagar lanterna") : L("Flashlight","Ligar lanterna"),true,lanternaLigada))
            {
                GUI.matrix = before;
                lanterna();
                return;
            }
            if (!vendor && lanternaEconomica != null && Button(new Rect(bounds.xMax-392,bounds.y+11,132,38),
                L("Economy light", "Lanterna eco"),true))
            {
                GUI.matrix = before;
                lanternaEconomica();
                return;
            }
            if (textoSaldo == null || ultimoSaldo != (bag.Count, cash, Portuguese))
            {
                ultimoSaldo = (bag.Count, cash, Portuguese);
                string ocupacao = bag.Count == CostaBag.Capacity ? L("Backpack full", "Mochila cheia")
                    : $"{bag.Count} / {CostaBag.Capacity}  {L("spaces", "espaços")}";
                textoSaldo = $"{ocupacao}   ·   {Money(cash)}";
            }
            bool contraste = CostaTvSettings.ContrasteNaTv;
            Text(new Rect(bounds.x + 24, bounds.y + 51, 333, 27), textoSaldo, label, contraste ? Color.white : Gold);
            if (Button(new Rect(bounds.x + 366, bounds.y + 49, 159, 29),
                ordenarPorPilha ? L("Manual order", "Ordem manual") : L("Sort by stack value", "Por valor da pilha"),
                bag.Count > 0 || ordenarPorPilha, ordenarPorPilha))
                AlternarOrdemPorPilha();
            for (int i = 0; Event.current.type == EventType.Repaint && i < CostaBag.Capacity; i++)
            {
                float x = bounds.x + 540f + i * 13.5f, y = bounds.y + 59f;
                Color tinta = contraste ? Color.white : Gold;
                if (i < bag.Count) Box(new Rect(x, y, 11f, 10f), tinta);
                else
                {
                    Box(new Rect(x, y, 11f, 10f), contraste ? Color.white : Row);
                    if (contraste) Box(new Rect(x + 1f, y + 1f, 9f, 8f), Color.black);
                }
            }

            for (int i = 0; i < 4; i++)
            {
                string title = i switch
                {
                    0 => L("All", "Todos"), 1 => L("Valuables", "Valores"),
                    2 => L("Museum", "Museu"), _ => L("Electronics", "Eletrônicos")
                };
                Rect tab = new(bounds.x + 24 + i * 87, bounds.y + 81, 82, 29);
                if (Button(tab, title, true, filter == i))
                {
                    filter = i;
                    drag = -1;
                }
            }

            int[] ordemVisivel = OrdemDeTela(bag);
            if (selected < 0 || (selected >= bag.Amounts.Length) || bag.Amounts[selected] == 0 || (filter != 0 && Category(selected) != filter))
            {
                selected = -1;
                foreach (int id in ordemVisivel)
                    if (bag.Amounts[id] > 0 && (filter == 0 || Category(id) == filter))
                    {
                        Select(id);
                        break;
                    }
            }

            int visible = 0;
            Array.Clear(slots, 0, slots.Length);
            foreach (int id in ordemVisivel)
            {
                int quantity = bag.Amounts[id];
                if (quantity <= 0 || filter != 0 && Category(id) != filter)
                    continue;
                float y = bounds.y + 120 + visible++ * 31;
                Rect slot = slots[id] = new(bounds.x + 24, y, 350, 30);
                Box(slot, id == selected ? Color.Lerp(Row, new Color(.35f,.29f,.21f), .3f +
                    .7f * Mathf.Clamp01((Time.unscaledTime - selectedAt) * 6)) : Row);
                if (id == selected)
                    Box(new Rect(slot.x, slot.y, 3, slot.height), Gold);
                ref Linha linha = ref linhas[id];
                if (linha.Quantidade != quantity)
                {
                    linha.Quantidade = quantity;
                    linha.TextoQuantidade = $"{quantity}×";
                }
                int preco = CostaBag.Catalog[id].Price;
                if (linha.TextoPreco == null || linha.Preco != preco || linha.Portugues != Portuguese)
                {
                    linha.Preco = preco;
                    linha.Portugues = Portuguese;
                    linha.TextoPreco = Money(preco);
                }
                Text(new Rect(slot.x + 13, y, 45, slot.height), linha.TextoQuantidade, label, Gold);
                Text(new Rect(slot.x + 57, y, 200, slot.height), CostaBag.Catalog[id].Title, label, Ink);
                Text(new Rect(slot.xMax - 91, y, 82, slot.height), linha.TextoPreco, cifra, contraste ? Color.white : Detail);
                if (CostaUi.FocusArea(slot, 0x5B000000 + id))
                    Select(id);
            }
            if (visible == 0)
            {
                string recado = bag.Count == 0 ? L("Your backpack is empty.", "Sua mochila está vazia.")
                    : L("Nothing in this category. Try All.", "Nada nesta categoria. Abra Todos.");
                Text(new Rect(bounds.x + 25, bounds.y + 145, 349, 34), recado, label, contraste ? Color.white : Detail);
            }

            Rect showcase = new(bounds.x + 391, bounds.y + 85, 283, 241);
            Box(showcase, Row);
            if (selected >= 0)
            {
                Rect inspectArea = new(showcase.center.x - 114, showcase.y, 228, 208);
                Rect zoomOut = new(showcase.x + 7, showcase.y + 7, 29, 27);
                Rect zoomIn = new(showcase.xMax - 36, showcase.y + 7, 29, 27);
                if (CostaUi.NavigatingWithPad && Event.current.type == EventType.Repaint)
                {
                    inspecting = false;
                    Vector2 stick = CostaUi.MenuPad?.rightStick.ReadValue() ?? Vector2.zero;
                    if (stick.sqrMagnitude > .05f)
                    {
                        rotation = Mathf.Repeat(rotation - stick.x * 125f * Time.unscaledDeltaTime, 360f);
                        tilt = Mathf.Clamp(tilt - stick.y * 90f * Time.unscaledDeltaTime, -55f, 55f);
                    }
                }
                else if (!CostaUi.NavigatingWithPad)
                    HandlePreviewInput(inspectArea, zoomOut, zoomIn);
                if (Event.current.type == EventType.Repaint)
                {
                    var imagem = preview.Render(selected, rotation, tilt, previewFov);
                    if (imagem != null)
                        GUI.DrawTexture(new Rect(showcase.center.x - 97f, showcase.y, 194f, 194f), imagem);
                }
                if (Button(zoomOut, "−", previewFov < 42f))
                    previewFov = Mathf.Min(42f, previewFov + 3f);
                if (Button(zoomIn, "+", previewFov > 22f))
                    previewFov = Mathf.Max(22f, previewFov - 3f);
                Box(new Rect(showcase.x, showcase.yMax - 46f, showcase.width, 46f), contraste ? Color.black : Row);
                Text(new Rect(showcase.x + 12f, showcase.yMax - 46f, showcase.width - 24f, 24f),
                    CostaBag.Catalog[selected].Title, label, contraste ? Color.white : Ink);
                int quantidade = bag.Amounts[selected], unitario = CostaBag.Catalog[selected].Price;
                if (textoPilha == null || ultimaPilha != (quantidade, unitario, Portuguese))
                {
                    ultimaPilha = (quantidade, unitario, Portuguese);
                    textoPilha = $"{quantidade}×  ·  {L("Base value", "Valor base")} {Money(ValorBaseDaPilha(quantidade, unitario))}";
                }
                Text(new Rect(showcase.x + 12f, showcase.yMax - 22f, showcase.width - 24f, 20f), textoPilha, label,
                    contraste ? Color.white : Detail);
            }
            else
                preview.Hide();

            Rect drop = new(showcase.x, bounds.y + 338, showcase.width, 49);
            if (vendor)
            {
                Box(drop, drag >= 0 ? Color.Lerp(Row, Gold, .32f) : Row);
                Text(new Rect(drop.x+12, drop.y, drop.width-20, drop.height),
                    L("Drop an item here to sell", "Solte um item aqui para vender"), label, Ink);
                if (Button(new Rect(showcase.x, bounds.y + 402, 134, 32), L("Sell one", "Vender um"), selected >= 0))
                    sell(selected);
                if (Button(new Rect(showcase.x + 146, bounds.y + 402, 137, 32), L("Sell all", "Vender tudo"), bag.Count > 0))
                    sell(-1);
            }
            else
                Text(new Rect(showcase.x, bounds.y + 340, 279, 34), !CostaUi.NavigatingWithPad
                    ? ordenarPorPilha ? L("Sorted by stack value", "Ordenado por valor da pilha") :
                        L("Drag to reorder", "Arraste para reorganizar")
                    : CostaUi.DicasDeControle
                        ? L("A: inspect · Right stick: rotate", "A: inspecionar · Analógico D: girar")
                        : L("Tab: navigate · Enter: inspect", "Tab: navegar · Enter: inspecionar"), label, Detail);
            // A venda acima já pode ter alterado o estoque nesta chamada.
            if (textoTotal == null || ultimoTotal != (bag.Value, Portuguese))
            {
                ultimoTotal = (bag.Value, Portuguese);
                textoTotal = L("Total value  ", "Valor total  ") + Money(bag.Value);
            }
            Text(new Rect(showcase.x, bounds.yMax - 39, 279, 27), textoTotal, label, Gold);

            if (CostaUi.NavigatingWithPad)
                drag = -1;
            else
                HandleDrag(bag, vendor, sell, drop);
            GUI.matrix = before;
        }

        private static int[] CriarOrdemManual()
        {
            var indices = new int[CostaBag.Catalog.Length];
            for (int i = 0; i < indices.Length; ++i) indices[i] = i;
            return indices;
        }

        private void AlternarOrdemPorPilha()
        {
            ordenarPorPilha = !ordenarPorPilha;
            ordemPorPilhaValida = false;
            drag = -1; // O mesmo gesto não pode soltar em outra linha ou no vendedor.
            moved = false;
        }

        private bool ReordenarManualmente(int de, int para)
        {
            if (ordenarPorPilha || de == para) return false;
            int a = Array.IndexOf(order, de), b = Array.IndexOf(order, para);
            if (a < 0 || b < 0) return false;
            (order[a], order[b]) = (order[b], order[a]);
            return true;
        }

        private int[] OrdemDeTela(CostaBag bag)
        {
            if (!ordenarPorPilha) return order;
            bool mudou = !ordemPorPilhaValida;
            for (int i = 0; i < contagemNaOrdemPorPilha.Length; i++)
            {
                int quantidade = bag.Amounts[i];
                mudou |= contagemNaOrdemPorPilha[i] != quantidade;
                contagemNaOrdemPorPilha[i] = quantidade;
            }
            if (!mudou) return ordemPorPilha;

            // Empates mantêm a ordem manual. Só classificar com estoque
            // alterado; a tabela é pequena e reutiliza os mesmos buffers.
            Array.Copy(order, ordemPorPilha, order.Length);
            for (int i = 1; i < ordemPorPilha.Length; i++)
            {
                int id = ordemPorPilha[i], j = i;
                int valor = ValorBaseDaPilha(bag.Amounts[id], CostaBag.Catalog[id].Price);
                while (j > 0)
                {
                    int anterior = ordemPorPilha[j - 1];
                    if (ValorBaseDaPilha(bag.Amounts[anterior], CostaBag.Catalog[anterior].Price) >= valor) break;
                    ordemPorPilha[j--] = anterior;
                }
                ordemPorPilha[j] = id;
            }
            ordemPorPilhaValida = true;
            return ordemPorPilha;
        }

        private static int ValorBaseDaPilha(int quantidade, int precoUnitario) =>
            Math.Clamp(quantidade, 0, CostaBag.Capacity) * Math.Max(0, precoUnitario);

        private void HandlePreviewInput(Rect area, Rect zoomOut, Rect zoomIn)
        {
            Event input = Event.current;
            bool pointer = CostaUi.PointerActive;
            if (inspecting && pointer != inspectWithPointer)
                inspecting = false;
            if (pointer && input.type != EventType.Repaint)
                return;

            Vector2 position = pointer ? CostaUi.Position : input.mousePosition;
            if (!pointer && input.type == EventType.ScrollWheel && area.Contains(position))
            {
                previewFov = Mathf.Clamp(previewFov + input.delta.y * 1.6f, 22f, 42f);
                input.Use();
                return;
            }

            bool press = pointer ? CostaUi.IniciouArrasto : input.type == EventType.MouseDown && input.button == 0;
            Vector2 origem = pointer ? CostaUi.InicioDoArrasto : position;
            if (press) inspecting = false;
            if (drag < 0 && press && area.Contains(origem) &&
                !zoomOut.Contains(origem) && !zoomIn.Contains(origem))
            {
                inspecting = true;
                inspectWithPointer = pointer;
                inspectPosition = position;
                if (!pointer)
                    input.Use();
                return;
            }
            if (!inspecting)
                return;

            if (pointer ? !CostaUi.PointerHeld : input.type == EventType.MouseUp && input.button == 0)
            {
                inspecting = false;
                if (!pointer)
                    input.Use();
                return;
            }
            if (!pointer && input.type != EventType.MouseDrag)
                return;

            Vector2 delta = position - inspectPosition;
            rotation = Mathf.Repeat(rotation - delta.x * .8f, 360f);
            tilt = Mathf.Clamp(tilt + delta.y * .6f, -55f, 55f);
            inspectPosition = position;
            if (!pointer)
                input.Use();
        }

        private void HandleDrag(CostaBag bag, bool vendor, Action<int> sell, Rect drop)
        {
            Event input = Event.current;
            bool pointer = CostaUi.PointerActive;
            if (drag >= 0 && dragWithPointer != pointer)
                drag = -1;
            if (pointer && input.type != EventType.Repaint)
                return;
            Vector2 at = pointer ? CostaUi.Position : input.mousePosition;
            bool press = pointer ? CostaUi.IniciouArrasto : input.type == EventType.MouseDown && input.button == 0;
            bool release = pointer ? !CostaUi.PointerHeld : input.type == EventType.MouseUp && input.button == 0;
            Vector2 origem = pointer ? CostaUi.InicioDoArrasto : at;
            // Cancelamento, ID reutilizado ou perda do foco nunca são uma venda.
            if (press || !Application.isFocused || pointer && release && !CostaUi.ConcluiuArrasto)
                drag = -1;

            if (press && Application.isFocused)
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i].Contains(origem))
                    {
                        drag = i;
                        dragWithPointer = pointer;
                        dragOrigin = origem;
                        moved = false;
                        Select(i);
                        if (!pointer)
                            input.Use();
                        break;
                    }

            if (drag < 0)
                return;

            moved |= (at - dragOrigin).sqrMagnitude > 36;
            if (release)
            {
                if (drag >= 0 && drag < bag.Amounts.Length && moved && bag.Amounts[drag] > 0)
                {
                    if (vendor && drop.Contains(at))
                        sell(drag);
                    else if (!ordenarPorPilha)
                        for (int i = 0; i < slots.Length; i++)
                            if (i != drag && slots[i].Contains(at))
                            {
                                if (ReordenarManualmente(drag, i)) selectedAt = Time.unscaledTime;
                                break;
                            }
                }
                drag = -1;
                if (!pointer)
                    input.Use();
                return;
            }

            if (moved && input.type == EventType.Repaint)
            {
                Rect card = new(at.x + 8, at.y + 9, 207, 31);
                Box(card, new Color(Gold.r, Gold.g, Gold.b, .89f));
                Text(new Rect(card.x + 7, card.y, card.width - 14, card.height), CostaBag.Catalog[drag].Title, label, Background);
            }
        }

        private void Select(int index)
        {
            selected = index;
            selectedAt = Time.unscaledTime;
            rotation = 28f;
            tilt = 0f;
            previewFov = 28f;
            inspecting = false;
        }

        private bool Button(Rect area, string text, bool active, bool selected = true)
        {
            Box(area, active && selected ? Gold : Row);
            bool old = GUI.enabled;
            GUI.enabled = old && active;
            button.normal.textColor = active && selected ? Background : Ink;
            bool clicked = CostaUi.Button(area, text, button);
            GUI.enabled = old;
            return clicked;
        }

        private static GUIStyle Style(int size, TextAnchor anchor) => new(GUI.skin.label)
        {
            fontSize = size, fontStyle = FontStyle.Bold, alignment = anchor, clipping = TextClipping.Clip,
            wordWrap = false, padding = new RectOffset()
        };

        private static void Text(Rect area, string text, GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            GUI.Label(area, text, style);
        }

        private static void Box(Rect area, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
