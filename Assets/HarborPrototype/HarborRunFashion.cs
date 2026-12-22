using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int fashionShop;
        private int fashionCity;
        private CostaFashion.Slot fashionSlot;
        private long fashionDraft;
        private int fashionColor;
        private int visualFavorito30;
        private readonly string[] registrosDeVisual30 = new string[3];
        private bool PodeUsarFavoritos30 => fashionShop < 0 && IsSinglePlayer &&
            !CostaSlots.SelecaoInsegura && !CostaPreferencias.SomenteNestaSessao;
        private static string ChaveVisual30(int indice) => CostaSlots.ChaveProgresso("VisualFavorito-v1-" + indice);
        private int pendingFashionPurchase;
        private bool pendingFashionEquip;
        private float fashionReplyUntil;
        private string fashionNotice;
        private bool footballRewarded;
        private GUIStyle fashionHeading, fashionStatusCompact;
        private readonly GUIContent fashionStatusContent = new();
        private float fashionStatusWidth;
        private int OwnedFashion => session.Online ? session.FashionOwned : jobs.Account.fashionOwned;
        private long EquippedFashion => session.Online ? session.Local.fashion : jobs.Account.fashionEquipped;

        private void BuildFashionStands()
        {
            for (int city = 0; city < CostaFashion.Cities; city++)
            {
                Vector3 point = CostaFashion.ShopPoint(city);
                Color color = CostaFashion.Tint(CostaFashion.ForCity(city, CostaFashion.Slot.Top), 0);
                harbor.Part(transform, PrimitiveType.Cube, "Fashion shop counter", point + new Vector3(0, .47f, .68f),
                    new Vector3(1.74f, .94f, .40f), color);
                harbor.Sign("MODA DE RUA", point + new Vector3(0, 1.64f, .59f), .115f, color);
            }
            for (int home = 0; home < CostaCity.Estate.Length; home++)
            {
                Vector3 point = CostaFashion.HomePoint(home);
                harbor.Part(transform, PrimitiveType.Cube, "Wardrobe", point + new Vector3(-.42f, .86f, .77f),
                    new Vector3(1.20f, 1.72f, .40f), new Color(.40f, .27f, .18f));
                Vector3 armario = CostaFashion.PontoDoArmarioDaSala(home);
                harbor.Part(transform, PrimitiveType.Cube, "Armário da varanda", armario + new Vector3(0, .76f, .56f),
                    new Vector3(1.08f, 1.52f, .35f), new Color(.22f, .40f, .41f));
                harbor.Sign("FIGURINO", armario + new Vector3(0, 1.41f, .37f), .082f, HarborBlockout.Mint);
            }
        }

        private bool FashionAvailable(Vector3 position, out int shop)
        {
            shop = -1;
            if (car != null || !grounded || rollClock > 0 || session.UsesChaosRounds ||
                session.Online && (session.Local.held > 0 || session.Local.seat >= 0 || session.Local.lift >= 0))
                return false;
            shop = CostaFashion.NearbyShop(position);
            int ownedHomes = session.Online ? session.FashionHomes : jobs.Account.properties;
            return shop >= 0 || CostaFashion.AtWardrobe(position, ownedHomes) ||
                session.Online && CostaFashion.NoArmarioDaSala(position, ownedHomes);
        }

        private void OpenFashion(int shop)
        {
            fashionShop = shop;
            fashionSlot = CostaFashion.Slot.Top;
            fashionDraft = EquippedFashion;
            (fashionCity, fashionColor) = CostaFashion.SelecaoDaPeca(fashionDraft, fashionSlot, fashionShop);
            if (PodeUsarFavoritos30)
            {
                visualFavorito30 = 0;
                for (int i = 0; i < registrosDeVisual30.Length; i++)
                    registrosDeVisual30[i] = CostaPreferencias.GetString(ChaveVisual30(i));
            }
            fashionNotice = "";
            pendingFashionEquip = false;
            pendingFashionPurchase = 0;
            OpenOverlay(FieldOverlay.Fashion);
            CreateMenuPreview();
            menuStage.gameObject.SetActive(true);
            menuWeaponMount.gameObject.SetActive(false);
            UpdateFashionPreview();
        }

        private void UpdateFashionPreview()
        {
            if (pendingFashionEquip && EquippedFashion == fashionDraft)
            {
                CloseOverlay();
                return;
            }
            if (pendingFashionPurchase > 0 && (OwnedFashion & CostaFashion.Bit(pendingFashionPurchase)) != 0)
            {
                pendingFashionPurchase = 0;
                fashionNotice = L("Added to your wardrobe", "Adicionada ao guarda-roupa");
            }
            if ((pendingFashionPurchase != 0 || pendingFashionEquip) && Time.unscaledTime >= fashionReplyUntil)
            {
                pendingFashionPurchase = 0;
                pendingFashionEquip = false;
                fashionNotice = string.IsNullOrEmpty(session.CurrentNotice)
                    ? L("The host did not confirm the change", "O anfitrião não confirmou a alteração") : session.CurrentNotice;
            }
            // O provador mostra a roupa civil mesmo para quem está de serviço.
            AplicarVisualDoProvador(menuLook, false, fashionDraft);
            menuBody.Animate(HarborCharacter.Motion.Idle);
            Vector3 facing = menuBody.Root.forward;
            Vector3 right = Vector3.Cross(Vector3.up, -facing);
            bool portrait = Screen.height > Screen.width;
            float side = portrait ? 0 : .87f;
            Vector3 position = MenuActorPosition + facing * 3.65f + Vector3.up * 1.03f + right * side;
            Vector3 target = MenuActorPosition + Vector3.up * (portrait ? .64f : .96f) + right * side;
            followCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            followCamera.fieldOfView = portrait ? 43f : 38f;
        }

        private void AplicarVisualDoProvador(CostaLook modelo, bool policial, long roupa)
        {
            if (session.Online && session.Local is { } avatar)
                modelo.AplicarOnline(avatar.visualSlot, avatar.id, avatar.outfit, policial, roupa);
            else
            {
                modelo.DefinirPerfil(0);
                modelo.Apply(onlinePanel?.Outfit ?? 0, false, roupa);
            }
        }

        private void ReleaseFashion()
        {
            menuWeaponMount.gameObject.SetActive(true);
            menuStage.gameObject.SetActive(false);
            AplicarVisualDoProvador(localLook, IsPolice, EquippedFashion);
            PositionCamera(false, true);
        }

        private void SetFashionPiece(CostaFashion.Piece piece) =>
            fashionDraft = CostaFashion.Choose(fashionDraft, fashionSlot, piece.Id, fashionColor);

        private void DrawFashion()
        {
            Rect safe = Screen.safeArea;
            bool portrait = safe.height > safe.width;
            bool favoritos = PodeUsarFavoritos30;
            const float width = 354f;
            float height = favoritos ? 361f : 327f;
            float escala = Mathf.Min(1f, Mathf.Min((safe.width - 16f) / width, (safe.height - 16f) / height));
            if (escala <= 0f) return;
            float x = portrait ? safe.center.x - width * escala * .5f : safe.xMax - width * escala - 8f;
            float y = portrait ? Screen.height - safe.yMin - height * escala - 8f :
                Screen.height - safe.center.y - height * escala * .5f;
            var matriz = GUI.matrix;
            try
            {
                GUI.matrix = matriz * Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.identity,
                    new Vector3(escala, escala, 1f));
                DesenharProvador30(width, height, favoritos);
            }
            finally { GUI.matrix = matriz; }
        }

        private void DesenharProvador30(float width, float height, bool favoritos)
        {
            const float x = 0f, y = 0f;
            GUI.Box(new Rect(x, y, width, height), GUIContent.none);
            fashionHeading ??= new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleCenter, fontSize = 17, fontStyle = FontStyle.Bold };
            string title = fashionShop < 0 ? L("Wardrobe", "Guarda-roupa") : L("Fitting room", "Provador");
            GUI.Label(new Rect(x, y + 4f, width, 28f), title, fashionHeading);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !pendingFashionEquip && pendingFashionPurchase == 0;
            float inset = x + 10f;
            float inner = width - 20f;
            DrawFashionSelector(inset, y + 36f, inner, CostaFashion.CityName(fashionCity), fashionShop < 0, delta =>
            {
                fashionCity = (fashionCity + delta + CostaFashion.Cities) % CostaFashion.Cities;
                var escolha = CostaFashion.SelecaoDaPeca(fashionDraft, fashionSlot, fashionCity);
                fashionColor = escolha.variante;
                fashionNotice = "";
            });
            DrawFashionSelector(inset, y + 71f, inner, CostaFashion.SlotName(fashionSlot), true, delta =>
            {
                fashionSlot = (CostaFashion.Slot)(((int)fashionSlot + delta + CostaFashion.Slots) % CostaFashion.Slots);
                (fashionCity, fashionColor) = CostaFashion.SelecaoDaPeca(fashionDraft, fashionSlot, fashionShop);
                fashionNotice = "";
            });
            CostaFashion.Piece piece = CostaFashion.ForCity(fashionCity, fashionSlot);
            GUI.Label(new Rect(inset, y + 108f, inner, 26f), piece.Name, fashionHeading);
            int owned = OwnedFashion;
            bool hasPiece = (owned & CostaFashion.Bit(piece.Id)) != 0;
            bool canBuy = !hasPiece && fashionShop == piece.City && piece.Unlock == CostaFashion.Source.Shop;
            string condition = hasPiece ? L("In your wardrobe", "No seu guarda-roupa") : FashionSource(piece);
            string estado = string.IsNullOrEmpty(fashionNotice) ? condition : fashionNotice;
            if (fashionStatusContent.text != estado)
            {
                fashionStatusContent.text = estado;
                fashionStatusWidth = fashionHeading.CalcSize(fashionStatusContent).x;
            }
            bool statusLongo = fashionStatusWidth > inner - 4f;
            fashionStatusCompact ??= new GUIStyle(fashionHeading) { fontSize = 13, wordWrap = true, clipping = TextClipping.Clip };
            GUI.Label(new Rect(inset, y + 135f, inner, 30f), fashionStatusContent,
                statusLongo ? fashionStatusCompact : fashionHeading);
            float button = (inner - 10f) * .5f;
            for (int color = 0; color < CostaFashion.Colors; color++)
            {
                Rect swatch = new(inset + color * inner / 3f, y + 166f, inner / 3f - 4f, 29f);
                Color original = GUI.backgroundColor;
                GUI.backgroundColor = CostaFashion.Tint(piece, color);
                if (CostaUi.Button(swatch, color == fashionColor ? $"✓ {color + 1}" : $"{color + 1}", GUI.skin.button))
                {
                    fashionColor = color;
                    SetFashionPiece(piece);
                }
                GUI.backgroundColor = original;
            }
            if (CostaUi.Button(new Rect(inset, y + 204f, button, 28f), L("Try", "Experimentar"), GUI.skin.button))
                SetFashionPiece(piece);
            if (CostaUi.Button(new Rect(inset + button + 10f, y + 204f, button, 28f), L("Original", "Original"), GUI.skin.button))
            {
                fashionDraft = CostaFashion.Choose(fashionDraft, fashionSlot, 0, 0);
                fashionColor = 0;
            }
            if (favoritos)
                DesenharFavoritos30(inset, inner, button);
            if (canBuy && CostaUi.Button(new Rect(inset, y + 238f, inner, 27f),
                L($"Buy · ${piece.Price}", $"Comprar · ${piece.Price}"), GUI.skin.button))
                BuyFashion(piece.Id);
            if (CostaUi.Button(new Rect(inset, y + height - 39f, button, 28f), L("Cancel", "Cancelar"), GUI.skin.button))
                CloseOverlay();
            if (CostaUi.Button(new Rect(inset + button + 10f, y + height - 39f, button, 28f), L("Confirm", "Confirmar"), GUI.skin.button))
            {
                ConfirmFashion();
            }
            GUI.enabled = wasEnabled;
        }

        private void DesenharFavoritos30(float x, float largura, float botao)
        {
            int possuidas = OwnedFashion;
            for (int i = 0; i < registrosDeVisual30.Length; i++)
            {
                bool salvo = CostaFashion.LerVisualSalvo(registrosDeVisual30[i], possuidas, out _);
                string rotulo = (i == visualFavorito30 ? "› " : "") + $"Look {i + 1}" + (salvo ? " ✓" : "");
                if (CostaUi.Button(new Rect(x + i * largura / 3f, 238f, largura / 3f - 4f, 28f), rotulo, GUI.skin.button,
                    focusId: 30300 + i))
                {
                    visualFavorito30 = i;
                    fashionNotice = "";
                }
            }

            if (CostaUi.Button(new Rect(x, 273f, botao, 28f), L("Save preset", "Guardar look"), GUI.skin.button))
            {
                if (!CostaFashion.OwnsLook(possuidas, fashionDraft))
                    fashionNotice = L("Own the items first", "Adquira as peças primeiro");
                else if (PodeUsarFavoritos30)
                {
                    string valor = fashionDraft.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    registrosDeVisual30[visualFavorito30] = valor;
                    CostaPreferencias.SetString(ChaveVisual30(visualFavorito30), valor);
                    CostaPreferencias.Save();
                    fashionNotice = L("Preset saved for this profile", "Look guardado neste perfil");
                }
            }
            if (CostaUi.Button(new Rect(x + botao + 10f, 273f, botao, 28f), L("Try saved look", "Experimentar salvo"), GUI.skin.button))
            {
                if (!CostaFashion.LerVisualSalvo(registrosDeVisual30[visualFavorito30], possuidas, out long salvo))
                    fashionNotice = L("No available preset here", "Nenhum look disponível aqui");
                else
                {
                    fashionDraft = salvo;
                    (fashionCity, fashionColor) = CostaFashion.SelecaoDaPeca(fashionDraft, fashionSlot, fashionShop);
                    fashionNotice = L("Preview · confirm to equip", "Prévia · confirme para equipar");
                }
            }
        }

        private void BuyFashion(int id)
        {
            if (session.Online)
            {
                pendingFashionPurchase = id;
                session.Request("fashion_buy", id);
                WaitForFashion();
            }
            else
                fashionNotice = jobs.Ledger.BuyFashion(jobs.Account, id)
                    ? L("Added to your wardrobe", "Adicionada ao guarda-roupa")
                    : L("Purchase could not be completed", "Não foi possível concluir a compra");
        }

        private void ConfirmFashion()
        {
            if (!CostaFashion.OwnsLook(OwnedFashion, fashionDraft))
            {
                fashionNotice = L("Own the items before confirming", "Adquira as peças antes de confirmar");
                return;
            }
            if (session.Online)
            {
                if (EquippedFashion == fashionDraft)
                    CloseOverlay();
                else
                {
                    pendingFashionEquip = true;
                    session.EquipFashion(fashionDraft);
                    WaitForFashion();
                }
            }
            else if (jobs.Ledger.EquipFashion(jobs.Account, fashionDraft))
                CloseOverlay();
            else
                fashionNotice = L("Could not save the look", "Não foi possível salvar o visual");
        }

        private void WaitForFashion()
        {
            fashionReplyUntil = Time.unscaledTime + 3.5f;
            fashionNotice = L("Waiting for the host…", "Aguardando o anfitrião…");
        }

        private static string FashionSource(CostaFashion.Piece piece) => piece.Unlock switch
        {
            CostaFashion.Source.Shop => L($"Shop · ${piece.Price}", $"Loja · ${piece.Price}"),
            CostaFashion.Source.Football => L("Win a beach football match", "Vença uma partida de futebol de areia"),
            CostaFashion.Source.Racing => L("Finish a street race", "Complete uma corrida de rua"),
            CostaFashion.Source.Fishing => L("Catch a fish", "Pesque um peixe"),
            _ => L("Complete a rooftop route", "Complete um percurso pelos telhados")
        };

        private static void DrawFashionSelector(float x, float y, float width, string label, bool enabled, System.Action<int> change)
        {
            if (enabled && CostaUi.Button(new Rect(x, y, 38f, 29f), "‹", GUI.skin.button))
                change(-1);
            GUI.Box(new Rect(x + 43f, y, width - 86f, 29f), label);
            if (enabled && CostaUi.Button(new Rect(x + width - 38f, y, 38f, 29f), "›", GUI.skin.button))
                change(1);
        }

        private bool RewardFashionActivity(int cash, string message, CostaFashion.Source source, Vector3? localDaAtividade=null)
        {
            if (cash <= 0)
                return true;
            // A moda é gravada primeiro porque GrantFashion é idempotente (já possuída,
            // retorna true sem nova escrita): uma nova tentativa não paga o dinheiro em dobro.
            if (CostaFashion.Rewards(source) != 0 && !jobs.Ledger.GrantFashion(jobs.Account, source))
                return false;
            return TryRewardWorldActivity(cash, message,localDaAtividade);
        }
    }
}
