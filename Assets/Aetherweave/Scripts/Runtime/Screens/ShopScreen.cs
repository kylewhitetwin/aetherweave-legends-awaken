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
        static readonly string[] SectionNames = { "Daily Deals", "Armory", "Summoning", "Supplies", "Exchange" };
        static readonly string[] SectionNotes =
        {
            "Limited offers that reset every day at midnight.",
            "Weapons and relics. New stock every day; each piece sells once per rotation.",
            "Summon Tickets pay for summons in place of gems, on any banner.",
            "Tonics level heroes, treats raise bond, shards awaken.",
            "Trade gold and gems.",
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
            BuildLeft(cfg);
            BuildRight(cfg);
        }

        void BuildLeft(ShopConfig cfg)
        {
            var col = UI.Node("Left", root);
            col.anchorMin = new Vector2(0, 0); col.anchorMax = new Vector2(0, 1); col.pivot = new Vector2(0, 0.5f);
            col.sizeDelta = new Vector2(430, -40); col.anchoredPosition = new Vector2(30, 0);

            if (cfg.shopkeeper != null)
            {
                var keeper = UI.FadedArt(col, cfg.shopkeeper.portrait, Color.white);
                UI.Place(keeper.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -16), new Vector2(380, 380));
                keeper.raycastTarget = true;
                UI.Click(keeper, () => SayLine(cfg), false);
            }
            var stack = UI.Node("Stack", col);
            UI.Fill(stack);
            UI.VLayout(stack, 10);
            var title = UI.Text(stack, cfg.shopName, 46, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(title, -1, 60);
            var bub = UI.Image(stack, new Color32(255, 248, 234, 255), UI.Rounded, "Bubble");
            UI.Size(bub, -1, 92);
            bubble = UI.Text(bub.transform, "", 22, new Color32(42, 26, 16, 255), TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Fill(bubble.rectTransform, 18, 8, 18, 8);
            SayLine(cfg);
            for (int i = 0; i < SectionNames.Length; i++)
            {
                var sec = (ShopSection)i;
                var b = UI.Button(stack, SectionNames[i], () => { section = sec; Rebuild(); }, sec == section ? BtnStyle.Gold : BtnStyle.Dark, 26);
                UI.Size(b, -1, 62);
                if (sec == ShopSection.Deals && HasFreeDeal())
                {
                    var dot = UI.Image(b.transform, UI.Red, UI.Circle, "Dot");
                    UI.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-14, -12), new Vector2(18, 18));
                }
            }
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
            var wallet = UI.Panel(stack);
            UI.Size(wallet, -1, 132);
            var s = Game.Save;
            var wt = UI.Text(wallet.transform,
                "<b>Wallet</b>\n" + s.gems.ToString("N0") + " gems   ·   " + s.gold.ToString("N0") + " gold\n" +
                "<color=#bdb0c9>Tickets " + s.tickets + " · Tonics " + s.tonics + " · Treats " + s.treats + " · Shards " + s.shards + " · Drinks " + s.staminaDrinks + (s.selectors > 0 ? " · Selector " + s.selectors : "") + "</color>",
                21, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(wt.rectTransform, 18, 12, 14, 10);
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
            var content = UI.Scroll(right, 14, 10);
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
            if (list.Count == 0)
            {
                var e = UI.Text(content, "Nothing on sale here. Add items in Aetherweave > Labs > Shop Lab.", 26, UI.Mute);
                UI.Size(e, -1, 60);
                return;
            }
            var grid = Widgets.GridOf(content, new Vector2(330, 430), list.Count, 1370);
            foreach (var item in list) Card(grid, item);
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
            Color rim = item.IsGear ? UI.RarityColor(item.rarity) : item.price <= 0 ? UI.Green : item.kind == ShopItemKind.Selector ? UI.Gold : UI.Line;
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
