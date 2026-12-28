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
        /// <summary>The shop's own music: the Game Database's Shop Music, else Resources/Music/shop (kept out of git), else the home music.</summary>
        public override AudioClip MusicClip
        {
            get
            {
                if (Game.DB.shopMusic != null) return Game.DB.shopMusic;
                if (shopClip == null) shopClip = Resources.Load<AudioClip>("Music/shop");
                return shopClip;
            }
        }
        [AutoStaticsCleanup] static ShopSection section = ShopSection.Deals;
        /// <summary>Set before navigating here to open a section.</summary>
        [AutoStaticsCleanup] public static ShopSection StartSection = (ShopSection)(-1);
        static readonly ShopSection[] Order = { ShopSection.Deals, ShopSection.Summoning, ShopSection.TotemHall, ShopSection.Supplies, ShopSection.Exchange, ShopSection.Tianguis, ShopSection.Beyond };
        static readonly string[] SectionNames = { "Daily Deals", "Armory", "Summoning", "Supplies", "Exchange", "Totem Hall", "Tianguis", BeyondShop.Name };
        static readonly string[] SectionIcons = { "shop_deals", "shop_armory", "shop_summoning", "shop_supplies", "shop_exchange", "shop_totems", "shop_supplies", "shop_summoning" };
        static readonly string[] SectionNotes =
        {
            "Limited offers that reset every day at midnight.",
            "",
            "Summon Tickets pay for character summons in place of gems. Fang Crystals pay for the Fangforge weapon banner.",
            "Atole levels heroes, seeds grow more in the Chinampa Fields, treats raise bond, scrolls and tomes level moves.",
            "Trade cacao beans and gems.",
            "Totems ascend heroes: every rank costs 10. Bronze, Silver and Gold Totems work for any 3-, 4- or 5-star hero; a duplicate gives 10 of his own.",
            "Sell what the Chinampa Fields grow, and buy everyday seeds.",
            "Finish a campaign chapter for " + BeyondShop.ChapterReward + " Beyond Threads. Each item can be bought once.",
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
            var wallet = UI.Panel(stack, UI.PanelColor);
            UI.Size(wallet, -1, 190);
            var wsun = Relic.Sun(wallet.transform, 34);
            wsun.anchorMin = wsun.anchorMax = new Vector2(0, 1); wsun.anchoredPosition = new Vector2(34, -28);
            var s = Game.Save;
            var wt = UI.Text(wallet.transform,
                "<b>      Wallet</b>\n" +   // gems and beans are in the strip at the top right
                "<color=#cbb99e>Tickets " + s.tickets + " · Fang Crystals " + s.fangCrystals + " · Moonglints " + s.moonglints + "\nTotems  Gold " + s.totem5 + " · Silver " + s.totem4 + " · Bronze " + s.totem3 + "\nDishes " + FarmUI.DishCount() + " · Treats " + s.treats + " · Drinks " + s.staminaDrinks + " · Scrolls " + s.scrolls + " · Tomes " + s.tomes + (s.selectors > 0 ? " · Selector " + s.selectors : "") + "</color>",
                21, UI.Ink, TextAnchor.UpperLeft);
            UI.Fill(wt.rectTransform, 18, 12, 14, 10);
            var ev = Game.DB.ActiveEvent;
            if (ev != null)
            {
                var eb = UI.Button(stack, "Event Store · " + EventSys.Currency(ev).ToString("N0") + " " + ev.CurrencyNames + "", () => { EventScreen.StartTab = 1; GameRoot.I.Navigate(ScreenId.Event, ev); }, BtnStyle.Banner, 22); // the limited event: red banner
                UI.Size(eb, -1, 100);
                if (ev.currencyIcon != null)
                {
                    var ei = UI.Image(eb.transform, Color.white, ev.currencyIcon, "Icon");
                    ei.preserveAspect = true;
                    UI.Place(ei.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(64, 64));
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
                var b = UI.Button(tabs, SectionNames[(int)sec], () => { if (section == sec) return; section = sec; Rebuild(); }, sec == section ? BtnStyle.Gold : BtnStyle.Dark, 24);
                // the picture over the name (27 Dec): seven thumb-sized tabs, and the names stay readable on a short screen
                UI.Size(b, Mathf.Min(230f, (GameRoot.Room(530) - 48f) / Order.Length), 112);
                var pic = UI.Image(b.transform, Color.white, Game.DB.MenuIcon(SectionIcons[(int)sec]), "Icon"); pic.preserveAspect = true; pic.raycastTarget = false;
                if (pic.sprite == null) pic.color = Color.clear;
                UI.Place(pic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(48, 48));
                var tl = b.GetComponentInChildren<Text>(true);
                if (tl != null) { UI.Fill(tl.rectTransform, 14, 58, 14, 10); tl.resizeTextForBestFit = true; tl.resizeTextMinSize = 15; tl.resizeTextMaxSize = 26; tl.verticalOverflow = VerticalWrapMode.Truncate; }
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
            UI.Size(note, -1, GameRoot.Room(554) < 1500f ? 68 : 38);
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
            var grid = Widgets.GridOf(content, new Vector2(330, CardH), list.Count, GameRoot.Room(530 + 24));
            foreach (var item in list) Card(grid, item);
        }

        /// <summary>How tall a shop card is, here and in the event stores: room for a thumb-tall price button.</summary>
        public const float CardH = 476f;

        void TotemHall(RectTransform content, List<ShopItem> list)
        {
            if (list.Count > 0)
            {
                var grid = Widgets.GridOf(content, new Vector2(330, CardH), list.Count, GameRoot.Room(530 + 24));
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
            string price = item.price <= 0 ? "Free" : Shop.PriceText(item) + (item.currency == Currency.Gems ? " gems" : " beans");
            Color coin = item.currency == Currency.Gems ? (Color)new Color32(122, 216, 255, 255) : (Color)new Color32(240, 192, 80, 255);
            var mark = item.currency == Currency.Gems ? UI.GemIcon : UI.GoldIcon;   // the painted gem or gold coin
            if (mark != null) coin = Color.white;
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
            var card = UI.Image(parent, UI.Panel1, UI.Rounded, "Item_" + item.id);
            UI.Hold(card, () => ItemInfo.ShowShopItem(item)); // hold: full text, how many you have, what it's for (owner, 22 Dec)
            UI.Outline(card, rim, 2);
            var band = UI.Image(card.transform, new Color(rim.r * 0.55f, rim.g * 0.55f, rim.b * 0.55f, 1f), UI.TrimRounded, "Band");
            UI.Fill(band.rectTransform, 5, 5, 5, 5);
            Color glowC = gems ? new Color(0.35f, 0.8f, 1f, 0.4f) : free ? new Color(UI.JadeBright.r, UI.JadeBright.g, UI.JadeBright.b, 0.32f) : UI.Gold * new Color(1, 1, 1, 0.28f);
            var glow = UI.Image(card.transform, glowC, UI.Soft, "Glow");
            UI.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(260, 200));
            // the item medallion: an obsidian disc in a carved gold ring, rayed like a sun
            // the sun behind the item turns slowly and sits back at 50% opacity so the item reads first
            var medal = Relic.Sun(card.transform, 184, 10f);
            medal.anchorMin = medal.anchorMax = new Vector2(0.5f, 1); medal.anchoredPosition = new Vector2(0, -95);
            foreach (var im in medal.GetComponentsInChildren<Image>())
            {
                if (im.name == "Core" || im.name == "Shine") im.color = new Color(0, 0, 0, 0);
                else { var mc = im.color; mc.a *= 0.5f; im.color = mc; }
            }
            if (medal.Find("Rays") != null) medal.Find("Rays").gameObject.AddComponent<RelicSpin>().degreesPerSecond = 10f; // drawn sun (no painted art)
            var disc = UI.Image(medal, UI.Obsidian, UI.Circle, "Face");
            UI.Place(disc.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
            var ring = UI.Image(disc.transform, gems ? (Color)new Color32(111, 195, 255, 255) : UI.GoldBright, UI.Ring, "Ring");
            UI.Fill(ring.rectTransform, -4, -4, -4, -4);
            var art = Shop.Icon(item);
            var icon = UI.Image(card.transform, art != null ? Color.white : UI.Gold, art != null ? art : UI.Diamond, "Icon");
            icon.preserveAspect = true;
            UI.Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -21), new Vector2(148, 148)); // centred on the medallion, 30% larger than before
            if (item.amount > 1 || item.kind == ShopItemKind.Gems || item.kind == ShopItemKind.Gold)
            {
                var amt = UI.Text(card.transform, Shop.Effect(item), 24, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Shadow(amt, 2);
                UI.Place(amt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(300, 30));
            }
            var nm = UI.Text(card.transform, item.displayName, 26, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -210), new Vector2(310, 36));
            var d = UI.Text(card.transform, item.description, 19, UI.Mute, TextAnchor.UpperCenter);
            UI.Place(d.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(300, 74));
            if (stock != "")
            {
                // stock plaque
                var plaque = UI.Image(card.transform, new Color(UI.Obsidian.r, UI.Obsidian.g, UI.Obsidian.b, 0.92f), UI.Pill, "Stock");
                UI.Trim(plaque, UI.SandstoneDark);
                UI.Place(plaque.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(280, 32));
                var sk = UI.Text(plaque.transform, stock, 18, soldOut ? UI.Red : UI.Parchment, TextAnchor.MiddleCenter);
                UI.Fill(sk.rectTransform, 6, 0, 6, 0);
            }
            string label = soldOut ? "Sold out" : priceLabel;
            var buy = UI.Button(card.transform, label, () => onBuy(), soldOut ? BtnStyle.Dark : free ? BtnStyle.Free : BtnStyle.Gold, 32); // gold = pay, jade = free
            UI.Place(buy.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(300, 100));
            if (!soldOut && coinSprite != null)
            {
                var coin = UI.Image(buy.transform, coinColor, coinSprite, "Coin");
                coin.preserveAspect = true;
                float cs = coinSprite == UI.Diamond ? 36 : 58;
                UI.Place(coin.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(coinSprite == UI.Diamond ? 22 : 16, 0), new Vector2(cs, cs));
            }
            buy.interactable = !soldOut && canAfford;
            if (soldOut) { var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.55f; }
            else Relic.Shimmer(card.rectTransform, 0.26f, card.transform.GetSiblingIndex() * 0.6f);   // a faint light sweep, staggered across the grid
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
