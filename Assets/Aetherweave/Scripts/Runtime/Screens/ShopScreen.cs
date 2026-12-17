using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Wild Bazaar: daily deals, a rotating armory, summon tickets, supplies and currency exchange.</summary>
    public class ShopScreen : GameScreen
    {
        static ShopSection section = ShopSection.Deals;
        /// <summary>Set before navigating here to open a section.</summary>
        public static ShopSection StartSection = (ShopSection)(-1);
        static readonly ShopSection[] Order = { ShopSection.Deals, ShopSection.Summoning, ShopSection.TotemHall, ShopSection.Supplies, ShopSection.Exchange };
        static readonly string[] SectionNames = { "Daily Deals", "Armory", "Summoning", "Supplies", "Exchange", "Totem Hall" };
        static readonly string[] SectionNotes =
        {
            "Limited offers that reset every day at midnight.",
            "",
            "Summon Tickets pay for character summons in place of gems. Fang Crystals pay for the Fangforge weapon banner.",
            "Tonics level heroes, treats raise bond, scrolls and tomes level moves.",
            "Trade gold and gems.",
            "Totems ascend heroes. Gold, Silver and Bronze Totems work for any hero of that rarity; a hero's own Totem works only for them.",
        };
        Text bubble;

        public override void Build()
        {
            var cfg = Game.DB.shop;
            if (cfg == null)
            {
                var t = UI.Text(root, "No shop yet. In the Unity Editor run Aetherweave > Setup > Generate Default Content, or create a Shop Config in the Shop Lab.", 30, UI.Ink, TextAnchor.MiddleCenter);
                UI.Fill(t.rectTransform, 200, 200, 200, 200);
                return;
            }
            Shop.Daily();
            if ((int)StartSection >= 0) { section = StartSection; StartSection = (ShopSection)(-1); }
            if (section == ShopSection.Armory) section = ShopSection.Deals;
            BuildLeft(cfg);
            BuildRight(cfg);
        }

        void BuildLeft(ShopConfig cfg)
        {
            var col = UI.Node("Left", root);
            col.anchorMin = new Vector2(0, 0); col.anchorMax = new Vector2(0, 1); col.pivot = new Vector2(0, 0.5f);
            col.sizeDelta = new Vector2(440, -40); col.anchoredPosition = new Vector2(30, 0);

            // top: shop name, wallet, event store
            var stack = UI.Node("Stack", col);
            UI.Place(stack, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(440, 360));
            UI.VLayout(stack, 10);
            var title = UI.Text(stack, cfg.shopName, 46, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(title, -1, 60);
            var wallet = UI.Panel(stack);
            UI.Size(wallet, -1, 180);
            var s = Game.Save;
            var wt = UI.Text(wallet.transform,
                "<b>Wallet</b>\n" + s.gems.ToString("N0") + " gems   ·   " + s.gold.ToString("N0") + " gold\n" +
                "<color=#bdb0c9>Tickets " + s.tickets + " · Fang Crystals " + s.fangCrystals + " · Moonglints " + s.moonglints + "\nTotems  Gold " + s.totem5 + " · Silver " + s.totem4 + " · Bronze " + s.totem3 + "\nTonics " + s.tonics + " · Treats " + s.treats + " · Drinks " + s.staminaDrinks + " · Scrolls " + s.scrolls + " · Tomes " + s.tomes + (s.selectors > 0 ? " · Selector " + s.selectors : "") + "</color>",
                21, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(wt.rectTransform, 18, 12, 14, 10);
            var ev = Game.DB.ActiveEvent;
            if (ev != null)
            {
                var eb = UI.Button(stack, "Event Store · " + EventSys.Currency(ev).ToString("N0") + " " + ev.currencyName + "s", () => { EventScreen.StartTab = 1; GameRoot.I.Navigate(ScreenId.Event, ev); }, BtnStyle.Dark, 22);
                UI.Size(eb, -1, 62);
                UI.Outline(eb.GetComponent<Image>(), UI.Gold, 2);
                if (ev.currencyIcon != null)
                {
                    var ei = UI.Image(eb.transform, Color.white, ev.currencyIcon, "Icon");
                    ei.preserveAspect = true;
                    UI.Place(ei.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(44, 44));
                }
            }

            // bottom: the shopkeeper in full view, with the speech bubble above
            if (cfg.shopkeeper != null)
            {
                var glow = UI.Image(col, new Color(1f, 0.8f, 0.45f, 0.22f), UI.Soft, "Glow");
                UI.Place(glow.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(520, 460));
                var keeper = UI.FadedArt(col, cfg.shopkeeper.portrait, Color.white);
                UI.Place(keeper.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -10), new Vector2(440, 440));
                keeper.raycastTarget = true;
                UI.Click(keeper, () => SayLine(cfg), false);
            }
            var bub = UI.Image(col, new Color32(255, 248, 234, 255), UI.Rounded, "Bubble");
            UI.Place(bub.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 444), new Vector2(430, 110));
            UI.Shadow(bub, 5);
            var tail = UI.Image(bub.transform, new Color32(255, 248, 234, 255), UI.Diamond, "Tail");
            UI.Place(tail.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(20, 0), new Vector2(30, 30));
            bubble = UI.Text(bub.transform, "", 21, new Color32(42, 26, 16, 255), TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Fill(bubble.rectTransform, 18, 8, 18, 8);
            SayLine(cfg);
        }

        static bool HasFreeDeal()
        {
            foreach (var i in Shop.Section(ShopSection.Deals)) if (i.price <= 0 && Shop.Left(i) != 0) return true;
            return false;
        }

        void SayLine(ShopConfig cfg)
        {
            if (bubble == null) return;
            var lines = cfg.keeperLines;
            string who = cfg.shopkeeper != null ? cfg.shopkeeper.ShortName + ": " : "";
            bubble.text = who + (lines.Count > 0 ? lines[UnityEngine.Random.Range(0, lines.Count)] : "Take a look around.");
        }

        void BuildRight(ShopConfig cfg)
        {
            var right = UI.Node("Right", root);
            right.anchorMin = new Vector2(0, 0); right.anchorMax = new Vector2(1, 1);
            right.offsetMin = new Vector2(500, 20); right.offsetMax = new Vector2(-30, -20);
            var tabs = Widgets.Row(right, 62, 10);
            tabs.anchorMin = new Vector2(0, 1); tabs.anchorMax = new Vector2(1, 1); tabs.pivot = new Vector2(0.5f, 1);
            tabs.sizeDelta = new Vector2(0, 62); tabs.anchoredPosition = Vector2.zero;
            foreach (var sec0 in Order)
            {
                var sec = sec0;
                var b = UI.Button(tabs, SectionNames[(int)sec], () => { section = sec; Rebuild(); }, sec == section ? BtnStyle.Gold : BtnStyle.Dark, 24);
                UI.Size(b, 250, 60);
                if (sec == ShopSection.Deals && HasFreeDeal())
                {
                    var dot = UI.Image(b.transform, UI.Red, UI.Circle, "Dot");
                    UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-14, -12), new Vector2(18, 18));
                }
            }
            var body = UI.Node("Body", right);
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = Vector2.zero; body.offsetMax = new Vector2(0, -76);
            var content = UI.Scroll(body, 14, 10);
            var head = Widgets.Row(content, 64, 16);
            var ht = UI.Text(head, SectionNames[(int)section], 44, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(ht, 600, 64);
            if (section == ShopSection.Armory)
            {
                var spacer = UI.Node("Spacer", head); UI.Size(spacer, -1, -1, 1);
                int cost = Shop.RefreshCost;
                var rb = UI.Button(head, "Refresh stock · " + cost + " gems", () =>
                {
                    if (Shop.RefreshArmory()) { AudioManager.I.Sfx("coin"); Rebuild(); }
                    else GameRoot.I.Toast("Not enough Aether Gems");
                }, BtnStyle.Dark, 22);
                UI.Size(rb, 330, 56);
                rb.interactable = Game.Save.gems >= cost;
            }
            var note = UI.Text(content, SectionNotes[(int)section], 24, UI.Mute);
            UI.Size(note, -1, 36);
            var list = Shop.Section(section);
            if (section == ShopSection.TotemHall) { TotemHall(content, list); return; }
            if (list.Count == 0)
            {
                var e = UI.Text(content, "Nothing on sale here. Add items in Aetherweave > Labs > Shop Lab.", 26, UI.Mute);
                UI.Size(e, -1, 60);
                return;
            }
            var grid = Widgets.GridOf(content, new Vector2(330, 430), list.Count, 1370);
            foreach (var item in list) Card(grid, item);
        }

        void TotemHall(RectTransform content, List<ShopItem> list)
        {
            if (list.Count > 0)
            {
                var grid = Widgets.GridOf(content, new Vector2(330, 430), list.Count, 1370);
                foreach (var item in list) Card(grid, item);
            }
            var ht = UI.Text(content, "Hero Totems", 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(ht, -1, 54);
            var nt = UI.Text(content, "Each recruited hero's own Totem. Up to " + Shop.HeroTotemDaily + " per hero each day.", 22, UI.Mute);
            UI.Size(nt, -1, 34);
            var heroes = new List<CharacterData>();
            foreach (var c in Game.DB.characters) if (c != null && Game.Owned(c.id) != null) heroes.Add(c);
            heroes.Sort((a, b) => a.rarity != b.rarity ? b.rarity.CompareTo(a.rarity) : string.Compare(a.displayName, b.displayName, StringComparison.Ordinal));
            var hg = Widgets.GridCols(content, new Vector2(258, 372), heroes.Count, 5);
            foreach (var c in heroes) HeroTotemCard(hg, c);
        }

        void HeroTotemCard(Transform parent, CharacterData c)
        {
            var card = UI.Image(parent, new Color32(26, 16, 40, 245), UI.Rounded, "Totem_" + c.id);
            AscensionUI.Border(card, c, 2);
            var pb = Widgets.PortraitBox(card.transform, c.GetPortrait(0), c.GetTint(0));
            UI.Place(pb.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(150, 150));
            if (Game.DB.totemIcon != null)
            {
                var ti = UI.Image(card.transform, UI.RarityColor(c.rarity), Game.DB.totemIcon, "Totem"); ti.preserveAspect = true;
                UI.Place(ti.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(78, -110), new Vector2(64, 64));
            }
            var st = AscensionUI.Stars(card.transform, c, 18);
            UI.Place(st, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -168), new Vector2(c.rarity * 19, 18));
            var h = Game.Owned(c.id);
            int cost; string why;
            Ascension.CanAscend(c, out cost, out why);
            var t = UI.Text(card.transform, "<b>" + c.ShortName + "</b> <color=#ffc54a>+" + h.awakening + "</color>\n<size=18><color=#bdb0c9>Owned " + Ascension.Totems(c.id) + (cost > 0 ? " · next rank " + cost : " · max rank") + "</color></size>", 22, UI.Ink, TextAnchor.UpperCenter);
            UI.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -194), new Vector2(240, 64));
            int left = Shop.HeroTotemLeft(c);
            int price = Shop.HeroTotemPrice(c);
            var sk = UI.Text(card.transform, left + " / " + Shop.HeroTotemDaily + " left today", 17, left == 0 ? UI.Red : UI.Mute, TextAnchor.MiddleCenter);
            UI.Place(sk.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 112), new Vector2(240, 22));
            var row = UI.Node("Buy", card.transform);
            UI.Place(row, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(240, 92));
            UI.VLayout(row, 6);
            for (int k = 0; k < 2; k++)
            {
                int n = k == 0 ? 1 : Mathf.Min(5, Mathf.Max(1, left));
                var b = UI.Button(row, "×" + n + " · " + (price * n) + " gems", () =>
                {
                    if (!Shop.BuyHeroTotems(c, n)) { GameRoot.I.Toast("Can't buy that right now"); return; }
                    AudioManager.I.Sfx("coin"); GameRoot.I.Toast("+" + n + " " + Ascension.HeroTotemName(c)); Rebuild();
                }, k == 0 ? BtnStyle.Dark : BtnStyle.Gold, 20);
                UI.Size(b, -1, 42);
                b.interactable = left >= n && Game.Save.gems >= price * n && (k == 0 || n > 1);
            }
        }

        void Card(Transform parent, ShopItem item)
        {
            int left = Shop.Left(item);
            string stock = item.IsGear ? (left == 0 ? "Sold" : "1 in stock")
                : left < 0 ? ""
                : item.lifetimeLimit > 0 && (item.dailyLimit <= 0 || Shop.BoughtEver(item.id) >= item.lifetimeLimit - 1) ? (left == 0 ? "Claimed" : left + " left · once per account")
                : left + " / " + item.dailyLimit + " left today";
            string price = item.price <= 0 ? "Free" : Shop.PriceText(item) + (item.currency == Currency.Gems ? " gems" : " gold");
            Color coin = item.currency == Currency.Gems ? (Color)new Color32(122, 216, 255, 255) : (Color)new Color32(240, 192, 80, 255);
            ItemCard(parent, item, left, stock, price, item.price > 0 ? UI.Diamond : null, coin, Shop.CanAfford(item), () => Confirm(item));
        }

        /// <summary>A shop card. Also used by the event store.</summary>
        public static void ItemCard(Transform parent, ShopItem item, int left, string stock, string priceLabel, Sprite coinSprite, Color coinColor, bool canAfford, Action onBuy)
        {
            bool soldOut = left == 0;
            Color rim = item.IsGear ? UI.RarityColor(item.rarity) : item.price <= 0 ? UI.Green : item.kind == ShopItemKind.Selector ? UI.Gold
                : item.kind == ShopItemKind.Totem5 ? UI.RarityColor(5) : item.kind == ShopItemKind.Totem4 ? UI.RarityColor(4) : item.kind == ShopItemKind.Totem3 ? UI.RarityColor(3) : UI.Line;
            var card = UI.Image(parent, new Color32(26, 16, 40, 245), UI.Rounded, "Item_" + item.id);
            UI.Outline(card, rim, item.IsGear ? 3 : 2);
            var glow = UI.Image(card.transform, (item.IsGear ? UI.RarityColor(item.rarity) : UI.Gold) * new Color(1, 1, 1, 0.28f), UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(260, 200));
            var icon = UI.Image(card.transform, item.icon != null ? Color.white : UI.Gold, item.icon != null ? item.icon : UI.Diamond, "Icon");
            icon.preserveAspect = true;
            UI.Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(150, 150));
            if (item.IsGear)
            {
                var st = UI.Stars(card.transform, item.rarity, 20);
                UI.Place(st, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -182), new Vector2(item.rarity * 21, 20));
            }
            else if (item.amount > 1 || item.kind == ShopItemKind.Gems || item.kind == ShopItemKind.Gold)
            {
                var amt = UI.Text(card.transform, Shop.Effect(item), 24, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Shadow(amt, 2);
                UI.Place(amt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(300, 30));
            }
            var nm = UI.Text(card.transform, item.displayName, 26, item.IsGear ? UI.RarityColor(item.rarity) : UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -210), new Vector2(310, 36));
            string desc = item.IsGear ? "<color=#e8c46c>" + Shop.Effect(item) + "</color>\n" + item.description : item.description;
            var d = UI.Text(card.transform, desc, 19, UI.Mute, TextAnchor.UpperCenter);
            UI.Place(d.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(300, 74));
            if (stock != "")
            {
                var sk = UI.Text(card.transform, stock, 18, soldOut ? UI.Red : UI.Mute, TextAnchor.MiddleCenter);
                UI.Place(sk.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(300, 24));
            }
            string label = soldOut ? (item.IsGear ? "Sold" : "Sold out") : priceLabel;
            var buy = UI.Button(card.transform, label, () => onBuy(), soldOut ? BtnStyle.Dark : BtnStyle.Gold, 24);
            UI.Place(buy.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(290, 58));
            if (!soldOut && coinSprite != null)
            {
                var coin = UI.Image(buy.transform, coinColor, coinSprite, "Coin");
                coin.preserveAspect = true;
                UI.Place(coin.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(26, 26));
            }
            buy.interactable = !soldOut && canAfford;
            if (soldOut) { var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.55f; }
        }

        void Confirm(ShopItem item)
        {
            if (item.price <= 0) { Purchase(item); return; }
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, item.displayName);
            if (item.icon != null)
            {
                var ic = UI.Image(m, Color.white, item.icon, "Icon");
                ic.preserveAspect = true;
                UI.Size(ic, 150, 150);
            }
            GameRoot.ModalText(m, (item.IsGear ? Shop.Effect(item) + ". " : "") + item.description, 24, UI.Mute);
            GameRoot.ModalText(m, "Buy for <b>" + item.price.ToString("N0") + " " + (item.currency == Currency.Gems ? "Aether Gems" : "gold") + "</b>?  You have " + Shop.Wallet(item.currency).ToString("N0") + ".", 26);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Buy", () => { GameRoot.I.CloseModal(); Purchase(item); }), 240, 64);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 240, 64);
        }

        void Purchase(ShopItem item)
        {
            string got = Shop.Buy(item);
            if (got == null) { GameRoot.I.Toast("Can't buy that right now"); return; }
            AudioManager.I.Sfx("coin");
            GameRoot.I.Toast(got);
            if (item.kind == ShopItemKind.Selector) { Rebuild(); AccountScreen.ShowSelector(); return; }
            var cfg = Game.DB.shop;
            if (bubble != null && cfg.shopkeeper != null) bubble.text = cfg.shopkeeper.ShortName + ": " + (item.IsGear ? "A fine choice. Treat it well." : "Pleasure doing business.");
            Rebuild();
        }
    }
}
