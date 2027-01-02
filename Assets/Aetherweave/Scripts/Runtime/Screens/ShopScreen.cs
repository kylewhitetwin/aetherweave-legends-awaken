using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Wild Bazaar: daily deals, summon tickets, supplies, currency exchange and the Totem Hall.</summary>
    public partial class ShopScreen : GameScreen
    {
        [AutoStaticsCleanup] static AudioClip shopClip;
        /// <summary>The shop's own music: the Game Database's Shop Music, else Resources/Music/shop_theme (our own, from Tools/music/themes.py), else the home music.</summary>
        public override AudioClip MusicClip
        {
            get
            {
                if (Game.DB.shopMusic != null) return Game.DB.shopMusic;
                if (shopClip == null) shopClip = Resources.Load<AudioClip>("Music/shop_theme");
                return shopClip;
            }
        }
        [AutoStaticsCleanup] static ShopSection section = ShopSection.Deals;
        /// <summary>Set before navigating here to open a section.</summary>
        [AutoStaticsCleanup] public static ShopSection StartSection = (ShopSection)(-1);
        static readonly ShopSection[] Order = { ShopSection.Deals, ShopSection.Summoning, ShopSection.TotemHall, ShopSection.Supplies, ShopSection.Exchange, ShopSection.Tianguis, ShopSection.Beyond };
        static readonly string[] SectionNames = { "Daily Deals", "Armory", "Summoning", "Supplies", "Exchange", "Totem Hall", "Tianguis", "Beyond" };   // short enough for one size on every tab (Kyle, 28 Dec)
        static readonly string[] SectionIcons = { "shop_deals", "shop_armory", "shop_summoning", "shop_supplies", "shop_exchange", "shop_totems", "shop_supplies", "shop_summoning" };
        static readonly string[] SectionNotes =
        {
            "New offers every day at midnight.",
            "",
            "Tickets summon heroes. Fang Crystals summon weapons.",
            "Food, treats and drinks for your heroes.",
            "Trade cacao beans and gems.",
            "Ten Totems raise a hero one rank.",
            "Sell what the Chinampa Fields grow, and buy everyday seeds.",
            "Bound from Beyond. Finish a campaign chapter for " + BeyondShop.ChapterReward + " Beyond Threads. Each item can be bought once.",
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
            if (section == ShopSection.Armory) section = ShopSection.Deals; // retired section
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
            var tsun = Relic.Sun(title.transform, 50, 4f);
            tsun.anchorMin = tsun.anchorMax = new Vector2(0, 0.5f);
            tsun.anchoredPosition = new Vector2(Mathf.Min(400, title.preferredWidth + 34), 0);
            WalletBox(stack);
            var ev = Game.DB.ActiveEvent;
            if (ev != null)
            {
                var eb = UI.Button(stack, "Event Store", () => { EventScreen.StartTab = 1; GameRoot.I.Navigate(ScreenId.Event, ev); }, BtnStyle.Banner, 32); // the limited event: red banner
                UI.Size(eb, -1, 100);
                if (ev.currencyIcon != null)
                {
                    var ei = UI.Image(eb.transform, Color.white, ev.currencyIcon, "Icon");
                    ei.preserveAspect = true;
                    UI.Place(ei.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(64, 64));
                    var ec = UI.Text(eb.transform, GameRoot.Short(EventSys.Currency(ev)), 26, UI.Parchment, TextAnchor.MiddleLeft, false, FontStyle.Bold); ec.raycastTarget = false;
                    UI.Place(ec.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(70, 40));
                    var et = eb.GetComponentInChildren<Text>(true); if (et != null) UI.Fill(et.rectTransform, 160, 4, 20, 4);
                }
            }

            // bottom: this counter's keeper in full view, with the speech bubble above
            var who = KeeperOf(cfg);
            if (who != null)
            {
                // the stall: a great sun arch behind the keeper, with red banners hanging at its sides
                var arch = Relic.Sun(col, 470, 2f);
                arch.anchorMin = arch.anchorMax = new Vector2(0.5f, 0); arch.anchoredPosition = new Vector2(0, 210);
                foreach (var im in arch.GetComponentsInChildren<Image>()) im.color = new Color(im.color.r, im.color.g, im.color.b, im.color.a * 0.35f);
                Relic.Pennant(col, new Vector2(0, 0), new Vector2(16, 420), new Vector2(40, 210));
                Relic.Pennant(col, new Vector2(1, 0), new Vector2(-16, 420), new Vector2(40, 210));
                var glow = UI.Image(col, new Color(1f, 0.8f, 0.45f, 0.22f), UI.Soft, "Glow");
                UI.Place(glow.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(520, 460));
                // owner, 23 Dec: the home screen's cut-out (figure only), so his pleased face can swap in as it does at home
                var portrait = who.portrait;
                var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
                var keeper = cut != null ? HomeScreen.CutoutArt(col, cut, Color.white) : UI.FadedArt(col, portrait, Color.white);
                UI.Place(keeper.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -10), new Vector2(440, 440));
                keeper.raycastTarget = true;
                var hop = keeper.gameObject.AddComponent<HappyHop>();
                if (cut != null)
                {
                    var face = Resources.Load<Sprite>("Reactions/" + portrait.name + "_pleased");
                    if (face == null) face = Resources.Load<Sprite>("Reactions/" + who.id + "_pleased");
                    Texture2D faceTex = null;
                    if (face == null) faceTex = Resources.Load<Texture2D>("Reactions/" + portrait.name + "_pleased");
                    if (face == null && faceTex == null) faceTex = Resources.Load<Texture2D>("Reactions/" + who.id + "_pleased");
                    RawImage rx = null;
                    if (face != null) rx = HomeScreen.CutoutArt(keeper.rectTransform, face, Color.white);
                    else if (faceTex != null) { rx = UI.Node("Face", keeper.rectTransform).gameObject.AddComponent<RawImage>(); rx.texture = faceTex; rx.raycastTarget = false; }
                    if (rx != null)
                    {
                        UI.Fill(rx.rectTransform);
                        hop.face = rx.gameObject.AddComponent<CanvasGroup>();
                        hop.face.alpha = 0f; hop.face.blocksRaycasts = false; hop.face.interactable = false;
                        hop.body = keeper;
                    }
                }
                UI.Click(keeper, () => { SayLine(cfg); hop.Hop(22f); }, false);
                // owner, 23 Dec: a happy hop when you buy something (the screen rebuilds after a purchase, so it plays on the new one)
                if (hopNext) { hopNext = false; hop.Hop(36f); }
            }
            // owner, 23 Dec: the home screen's bubble: parchment gradient, the thin trim, a red name tag on the top edge and
            // the words clear of the border (the carved trim ran over "Hildergrant:")
            var cream = new Color32(255, 248, 234, 255);
            var bub = UI.Image(col, cream, UI.ParchmentTablet, "Bubble");
            UI.Place(bub.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 450), new Vector2(460, 124));
            UI.Shadow(bub, 5);
            UI.Tail(bub, cream, false);
            UI.Trim(bub, UI.Sandstone, true);
            UI.BubblePaper(bub, 124);
            if (who != null) UI.NameTag(bub, who.ShortName, 19);
            bubble = UI.Text(bub.transform, "", 22, new Color32(42, 26, 16, 255), TextAnchor.MiddleLeft, true, FontStyle.Italic);
            UI.Fill(bubble.rectTransform, 24, 24, 24, 10);
            bubble.resizeTextForBestFit = true; bubble.resizeTextMinSize = 15; bubble.resizeTextMaxSize = 22;
            if (pendingLine != null) { Say(who, pendingLine); pendingLine = null; } // a thank-you survives the refresh after buying
            else SayLine(cfg);
        }

        // ---------- the wallet (Kyle, 28 Dec: the full list ran over its own border) ----------

        struct Purse { public ShopItemKind kind; public string name; public int count; public Sprite icon; }

        static List<Purse> Purses()
        {
            var s = Game.Save;
            var l = new List<Purse>();
            Action<ShopItemKind, string, int> add = (k, n, c) => l.Add(new Purse { kind = k, name = n, count = c, icon = (k == ShopItemKind.XpTonic ? Farm.Art("dish_atole") : null) ?? AccountScreen.IconFor(k) });
            add(ShopItemKind.SummonTicket, "Summon Tickets", s.tickets); add(ShopItemKind.FangCrystal, "Fang Crystals", s.fangCrystals); add(ShopItemKind.Moonglint, "Moonglints", s.moonglints);
            add(ShopItemKind.Totem3, "Bronze Totems", s.totem3); add(ShopItemKind.Totem4, "Silver Totems", s.totem4); add(ShopItemKind.Totem5, "Gold Totems", s.totem5);
            add(ShopItemKind.XpTonic, "Dishes", FarmUI.DishCount()); add(ShopItemKind.BondTreat, "Honey Treats", s.treats); add(ShopItemKind.StaminaDrink, "Stamina Drinks", s.staminaDrinks);
            add(ShopItemKind.SkillScroll, "Painted Codices", s.scrolls); add(ShopItemKind.ElderTome, "Old Codices", s.tomes);
            if (s.selectors > 0) add(ShopItemKind.Selector, "Starlight Selectors", s.selectors);
            return l;
        }

        /// <summary>What the open counter sells, by kind: the wallet shows how many of those you have.</summary>
        static ShopItemKind[] PurseOf(ShopSection s)
        {
            switch (s)
            {
                case ShopSection.TotemHall: return new[] { ShopItemKind.Totem3, ShopItemKind.Totem4, ShopItemKind.Totem5 };
                case ShopSection.Supplies: return new[] { ShopItemKind.XpTonic, ShopItemKind.BondTreat, ShopItemKind.StaminaDrink };
                case ShopSection.Deals: return new[] { ShopItemKind.SummonTicket, ShopItemKind.BondTreat };
                default: return new[] { ShopItemKind.SummonTicket, ShopItemKind.FangCrystal };
            }
        }

        void WalletBox(RectTransform stack)
        {
            var box = UI.Button(stack, null, ShowWallet, BtnStyle.Dark);
            UI.Size(box, -1, 112);
            var kinds = PurseOf(section); var all = Purses();
            float w = 336f / kinds.Length;
            for (int i = 0; i < kinds.Length; i++)
            {
                var p = all.Find(q => q.kind == kinds[i]);
                var ic = UI.Image(box.transform, p.icon != null ? Color.white : UI.Gold, p.icon != null ? p.icon : UI.Diamond, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
                float s = kinds.Length > 2 ? 50f : 60f;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22 + i * w, 0), new Vector2(s, s));
                var t = UI.Text(box.transform, GameRoot.Short(p.count), 28, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Place(t.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22 + i * w + s + 4, 0), new Vector2(w - s - 6, 44));
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 28; t.verticalOverflow = VerticalWrapMode.Truncate;
            }
            var a = UI.Text(box.transform, "All ›", 26, UI.GoldBright, TextAnchor.MiddleRight, false, FontStyle.Bold);
            UI.Place(a.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(70, 44));
        }

        static void ShowWallet()
        {
            var m = GameRoot.I.Modal(1240);
            GameRoot.ModalTitle(m, "Your wallet");
            var all = Purses();
            var grid = Widgets.GridCols(m, new Vector2(370, 104), all.Count, 3, 14);
            foreach (var p0 in all)
            {
                var p = p0;
                var c = UI.Image(grid, UI.PanelColor, UI.RoundedSmall, p.name); UI.Trim(c, UI.SandstoneDark);
                var ic = UI.Image(c.transform, p.icon != null ? Color.white : UI.Gold, p.icon != null ? p.icon : UI.Diamond, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false;
                UI.Place(ic.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(66, 66));
                var t = UI.Text(c.transform, "<b>" + p.count.ToString("N0") + "</b>\n<size=23><color=#cbb99e>" + p.name + "</color></size>", 30, UI.Ink, TextAnchor.MiddleLeft);
                UI.Fill(t.rectTransform, 98, 8, 14, 8); t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 30; t.verticalOverflow = VerticalWrapMode.Truncate;
                UI.Hold(c, () => ItemInfo.Show(p.kind, p.count));
            }
            UI.Size(UI.Button(GameRoot.ButtonRow(m), "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 28), 260, 100);
        }

        [AutoStaticsCleanup] static string pendingLine;
        [AutoStaticsCleanup] static bool hopNext;

        /// <summary>The hero running the open counter: its own keeper, else the main shopkeeper.</summary>
        CharacterData KeeperOf(ShopConfig cfg)
        {
            var k = cfg.Keeper(section);
            return k != null ? k.character : cfg.shopkeeper;
        }

        List<string> LinesOf(ShopConfig cfg, bool thanks)
        {
            var k = cfg.Keeper(section);
            if (k != null) return thanks ? k.thanks : k.lines;
            return thanks ? null : cfg.keeperLines;
        }

        void Say(CharacterData who, string line)
        {
            if (bubble == null) return;
            bubble.text = line;   // the speaker's name is on the bubble's tag
            if (who != null) Voice.Speak(who, line);
        }

        static bool HasFreeDeal()
        {
            foreach (var i in Shop.Section(ShopSection.Deals)) if (i.price <= 0 && Shop.Left(i) != 0) return true;
            return false;
        }

        void SayLine(ShopConfig cfg)
        {
            if (bubble == null) return;
            var lines = LinesOf(cfg, false);
            Say(KeeperOf(cfg), lines != null && lines.Count > 0 ? lines[UnityEngine.Random.Range(0, lines.Count)] : "Take a look around.");
        }

        void BuildRight(ShopConfig cfg)
        {
            var right = UI.Node("Right", root);
            right.anchorMin = new Vector2(0, 0); right.anchorMax = new Vector2(1, 1);
            right.offsetMin = new Vector2(500, 20); right.offsetMax = new Vector2(-30, -20 - GameRoot.PillClear);   // the tabs start under the currency pill
            var tabs = Widgets.Row(right, 112, 8);
            tabs.anchorMin = new Vector2(0, 1); tabs.anchorMax = new Vector2(1, 1); tabs.pivot = new Vector2(0.5f, 1);
            tabs.sizeDelta = new Vector2(0, 112); tabs.anchoredPosition = Vector2.zero;
            foreach (var sec0 in Order)
            {
                var sec = sec0;
                var b = UI.Button(tabs, SectionNames[(int)sec], () => { if (section == sec) return; section = sec; Rebuild(); }, sec == section ? BtnStyle.Gold : BtnStyle.Dark, 25);
                // the picture over the name (27 Dec): seven thumb-sized tabs, and the names stay readable on a short screen
                UI.Size(b, Mathf.Min(230f, (GameRoot.Room(530) - 48f) / Order.Length), 112);
                var pic = UI.Image(b.transform, Color.white, Game.DB.MenuIcon(SectionIcons[(int)sec]), "Icon"); pic.preserveAspect = true; pic.raycastTarget = false;
                if (pic.sprite == null) pic.color = Color.clear;
                UI.Place(pic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(48, 48));
                var tl = b.GetComponentInChildren<Text>(true);
                if (tl != null)
                {
                    UI.Fill(tl.rectTransform, 6, 62, 6, 12); tl.font = UI.Body; UI.SetFontStyle(tl, false, FontStyle.Bold);   // the plain face: all seven at one size
                    tl.resizeTextForBestFit = false; tl.fontSize = 25; tl.horizontalOverflow = HorizontalWrapMode.Overflow; tl.verticalOverflow = VerticalWrapMode.Overflow; if (sec == section) tl.color = new Color32(22, 13, 2, 255);
                }
                if (sec == ShopSection.Deals && HasFreeDeal())
                {
                    Relic.GemDot(b.transform); // a free deal is waiting
                }
            }
            var body = UI.Node("Body", right);
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = Vector2.zero; body.offsetMax = new Vector2(0, -122);
            var content = UI.Scroll(body, 14, 10);
            // the picked tab is the heading; one line says what the counter is for
            bool hold = section != ShopSection.Beyond && section != ShopSection.Tianguis;
            var note = UI.Text(content, SectionNotes[(int)section] + (hold ? "  <color=#8f8271>" + UI.ByDevice("Hold an item for details.", "Hold the mouse on an item for details.") + "</color>" : ""), 24, UI.Mute);
            UI.Size(note, -1, section == ShopSection.Beyond && GameRoot.Room(554) < 1500f ? 68 : 38);
            var list = Shop.Section(section).FindAll(i => !Shop.Hidden(i));   // used one-time items leave the store
            if (section == ShopSection.TotemHall) { TotemHall(content, list); return; }
            if (section == ShopSection.Beyond) { BeyondTab(content); return; }
            if (section == ShopSection.Tianguis)
            {
                UI.Size(UI.Text(content, "Sell crops", 30, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 48);
                FarmUI.SellRows(content, Color.white, () => { hopNext = true; Rebuild(); });
                UI.Size(UI.Text(content, "Buy seeds", 30, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 48);
                FarmUI.BuySeedRows(content, Color.white, () => { hopNext = true; Rebuild(); });
                return;
            }
            if (list.Count == 0)
            {
                var e = UI.Text(content, "Nothing on sale here. Add items in Aetherweave > Labs > Shop Lab.", 26, UI.Mute);
                UI.Size(e, -1, 60);
                return;
            }
            var grid = Widgets.GridOf(content, new Vector2(ItemW, CardH), list.Count, GameRoot.Room(530 + 24));
            foreach (var item in list) Card(grid, item);
        }

        /// <summary>How tall a shop card is, here and in the event stores: room for a thumb-tall price button.</summary>
        public const float CardH = 360f, ItemW = 386f;   // two full rows of three on 16:9 (Kyle, 28 Dec)

        void TotemHall(RectTransform content, List<ShopItem> list)
        {
            if (list.Count > 0)
            {
                var grid = Widgets.GridOf(content, new Vector2(ItemW, CardH), list.Count, GameRoot.Room(530 + 24));
                grid.GetComponent<GridLayoutGroup>().childAlignment = TextAnchor.UpperLeft;   // lines up with the heading and the hero totems
                foreach (var item in list) Card(grid, item);
            }
            // a hero's own Totems come only from his duplicates (10 each, one rank); the Hall sells the colored ones
            var nt = UI.Text(content, "Every rank costs 10 Totems. A duplicate summon gives 10 of that hero's own Totems: one rank.", 22, UI.Mute);
            UI.Size(nt, -1, 34);
            Exchange(content);
        }

        /// <summary>Trade spare Totems (from duplicates of fully ascended heroes) for tickets, Fang Crystals and treats.</summary>
        void Exchange(RectTransform content)
        {
            UI.Size(UI.Text(content, "Trade spare Totems", 34, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold), -1, 56);
            UI.Size(UI.Text(content, "A duplicate of a fully ascended hero gives 10 Totems of his rarity. Spend them on ascension, or trade them here.   Spare: Gold " + Ascension.Spare(5) + " · Silver " + Ascension.Spare(4) + " · Bronze " + Ascension.Spare(3), 22, UI.Mute), -1, 60);
            foreach (var t0 in Ascension.Trades)
            {
                var t = t0;
                var row = Widgets.Row(content, 100, 16);
                var ic = UI.Image(row, Color.white, t.rarity >= 5 ? Game.DB.totem5Icon : t.rarity == 4 ? Game.DB.totem4Icon : Game.DB.totem3Icon, "Totem");
                ic.preserveAspect = true; UI.Size(ic, 80, 80);
                if (ic.sprite == null) ic.color = Color.clear;
                UI.Size(UI.Text(row, t.cost + " " + Ascension.GeneralName(t.rarity) + "s  →  1 " + t.label, 26, Color.white, TextAnchor.MiddleLeft), 620, 90);
                var b = UI.Button(row, "Trade", () =>
                {
                    var got = Ascension.DoTrade(t);
                    if (got == null) return;
                    AudioManager.I.Sfx("coin");
                    GameRoot.I.Toast(got);
                    GameRoot.I.RefreshTopBar();
                    hopNext = true;
                    Rebuild();
                }, Ascension.CanTrade(t) ? BtnStyle.Gold : BtnStyle.Dark, 28);
                UI.Size(b, 220, 100);
                b.interactable = Ascension.CanTrade(t);
            }
        }

        void Card(Transform parent, ShopItem item)
        {
            int left = Shop.Left(item);
            string stock = left < 0 ? ""
                : item.lifetimeLimit > 0 && (item.dailyLimit <= 0 || Shop.BoughtEver(item.id) >= item.lifetimeLimit - 1) ? (left == 0 ? "Claimed" : left + " left · once per account")
                : left + " / " + item.dailyLimit + " left today";
                        Color coin = item.currency == Currency.Gems ? (Color)new Color32(122, 216, 255, 255) : (Color)new Color32(240, 192, 80, 255);
            var mark = item.currency == Currency.Gems ? UI.GemIcon : UI.GoldIcon;   // the painted gem or gold coin
            if (mark != null) coin = Color.white;
            string price = item.price <= 0 ? "Free" : Shop.PriceText(item) + (mark != null ? "" : item.currency == Currency.Gems ? " gems" : " beans");   // the picture beside it says which
            ItemCard(parent, item, left, stock, price, item.price > 0 ? (mark != null ? mark : UI.Diamond) : null, coin, Shop.CanAfford(item), () => Confirm(item));
        }

        /// <summary>A shop card. Also used by the event store.</summary>
        public static void ItemCard(Transform parent, ShopItem item, int left, string stock, string priceLabel, Sprite coinSprite, Color coinColor, bool canAfford, Action onBuy)
        {
            bool soldOut = left == 0;
            bool free = item.price <= 0;
            bool gems = item.kind == ShopItemKind.Gems; // gems glow aether-blue, gold stays gold, so a trade reads by colour
            // the accent is the card's role: free = jade, totems = rarity frame, selector = gold, else carved sandstone
            Color rim = free ? UI.JadeBright : item.kind == ShopItemKind.Selector ? UI.GoldBright
                : item.kind == ShopItemKind.Totem5 ? UI.RarityColor(5) : item.kind == ShopItemKind.Totem4 ? UI.RarityColor(4) : item.kind == ShopItemKind.Totem3 ? UI.RarityColor(3) : UI.Sandstone;
            if (soldOut) rim = UI.Disabled;
            // Kyle, 28 Dec, from the picture he approved: picture on the left, name and stock beside it, what it is, and a full-width price
            var card = UI.Image(parent, UI.Panel1, UI.RoundedSmall, "Item_" + item.id);
            UI.Hold(card, () => ItemInfo.ShowShopItem(item)); // hold: full text, how many you have, what it's for (owner, 22 Dec)
            bool prize = !soldOut && (free || item.kind == ShopItemKind.Selector || item.kind == ShopItemKind.Totem5);
            UI.Trim(card, prize ? Color.white : UI.SandstoneDark);
            Color glowC = gems ? new Color(0.35f, 0.8f, 1f, 0.45f) : new Color(rim.r, rim.g, rim.b, 0.42f);
            var glow = UI.Image(card.transform, glowC, UI.Soft, "Glow"); glow.raycastTarget = false;
            UI.Place(glow.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(88, -86), new Vector2(180, 170));
            var art = Shop.Icon(item);
            var icon = UI.Image(card.transform, art != null ? Color.white : UI.Gold, art != null ? art : UI.Diamond, "Icon");
            icon.preserveAspect = true; icon.raycastTarget = false;
            UI.Place(icon.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(88, -84), new Vector2(130, 130));
            if (item.amount > 1 || item.kind == ShopItemKind.Gems || item.kind == ShopItemKind.Gold)
            {
                var tag = UI.Image(card.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.94f), UI.Pill, "Amount"); tag.raycastTarget = false;
                UI.Trim(tag, UI.SandstoneDark);
                UI.Place(tag.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(112, -136), new Vector2(92, 36));
                var amt = UI.Text(tag.transform, "×" + item.amount.ToString("N0"), 24, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Fill(amt.rectTransform, 8, 1, 8, 1); FitIn(amt, 14, 25);
            }
            var nm = UI.Text(card.transform, item.displayName, 29, UI.GoldBright, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(172, -20), new Vector2(ItemW - 172 - 20, 76)); FitIn(nm, 18, 29);
            if (stock != "")
            {
                var sk = UI.Text(card.transform, stock, 24, soldOut ? UI.Red : UI.Parchment, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UI.Place(sk.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(172, -100), new Vector2(ItemW - 172 - 20, 48)); FitIn(sk, 15, 24);
            }
            var d = UI.Text(card.transform, item.description, 23, UI.Mute, TextAnchor.UpperLeft);
            UI.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -160), new Vector2(ItemW - 52, 70)); FitIn(d, 15, 25);
            string label = soldOut ? (free ? "Claimed" : "Sold out") : priceLabel;
            var buy = UI.Button(card.transform, label, () => onBuy(), soldOut ? BtnStyle.Dark : free ? BtnStyle.Free : BtnStyle.Gold, 36); // gold = pay, jade = free
            UI.Place(buy.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(ItemW - 36, 104));
            var bt = buy.GetComponentInChildren<Text>(true);
            if (bt != null && !soldOut) bt.color = free ? (Color)new Color32(6, 37, 26, 255) : (Color)new Color32(22, 13, 2, 255);
            if (!soldOut && coinSprite != null)
            {
                // the coin beside the number, both in the middle
                var coin = UI.Image(buy.transform, coinColor, coinSprite, "Coin");
                coin.preserveAspect = true; coin.raycastTarget = false;
                float cs = coinSprite == UI.Diamond ? 36 : 56, tw = bt != null ? bt.preferredWidth : 80f;
                UI.Place(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-(tw * 0.5f + 8f), 0), new Vector2(cs, cs));
                if (bt != null) UI.Fill(bt.rectTransform, 10 + cs + 8f, 2, 10, 2);
            }
            buy.interactable = !soldOut && canAfford;
            if (soldOut) { var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.55f; }
            else if (prize) Relic.Shimmer(card.rectTransform, 0.2f, card.transform.GetSiblingIndex() * 0.6f);   // a faint light sweep on what is free or rare
        }

        static void FitIn(Text t, int least, int most)
        {
            t.resizeTextForBestFit = true; t.resizeTextMinSize = least; t.resizeTextMaxSize = most; t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        void Confirm(ShopItem item)
        {
            if (item.price <= 0) { Purchase(item); return; }
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, item.displayName);
            var confirmArt = Shop.Icon(item);
            if (confirmArt != null)
            {
                var ic = UI.Image(m, Color.white, confirmArt, "Icon");
                ic.preserveAspect = true;
                UI.Size(ic, 150, 150);
            }
            GameRoot.ModalText(m, item.description, 24, UI.Mute);
            GameRoot.ModalText(m, "Buy for <b>" + item.price.ToString("N0") + " " + (item.currency == Currency.Gems ? "Aether Gems" : "cacao beans") + "</b>?  You have " + Shop.Wallet(item.currency).ToString("N0") + ".", 26);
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
            var thanks = LinesOf(cfg, true);
            pendingLine = thanks != null && thanks.Count > 0 ? thanks[UnityEngine.Random.Range(0, thanks.Count)] : "Pleasure doing business.";
            hopNext = true;
            Rebuild();
        }
    }
}
