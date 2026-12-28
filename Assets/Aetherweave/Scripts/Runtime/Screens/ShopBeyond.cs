using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The Shop's "Bound from Beyond" tab (owner-approved 26 Dec; logic in Core/BeyondShop.cs): the Beyond Thread
    /// balance, the origins map (a pin per hero, lit once he's owned), and six cards (three heroes, their weapons), each
    /// bought once for 22 Threads. Buying a hero plays his arrival scene; an owned hero's card can replay it.</summary>
    public partial class ShopScreen
    {
        static readonly Color ThreadColor = new Color32(196, 160, 255, 255);

        void BeyondTab(RectTransform content)
        {
            if (BeyondShop.GrantTitle()) { Game.Commit(); GameRoot.I.Toast("Title unlocked: " + BeyondShop.Title); }
            var bal = UI.Text(content, "Beyond Threads: <b>" + BeyondShop.Threads + "</b>", 30, ThreadColor, TextAnchor.MiddleLeft, true);
            UI.Size(bal, -1, 46);
            OriginsMap(content);
            var grid = Widgets.GridOf(content, new Vector2(330, 520), BeyondShop.Items.Length, GameRoot.Room(530 + 24));
            grid.GetComponent<GridLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            foreach (var it in BeyondShop.Items) BeyondCard(grid, it);
        }

        // as wide as the shelf, up to the painting's own size
        static float MapW { get { return Mathf.Min(1370f, GameRoot.Room(554)); } }
        static float MapH { get { return MapW * 380f / 1370f; } }

        /// <summary>The world as Tonatitlan's painters see it (Muse's map, 27 Dec 2026: Resources/Backdrops/origins_map) with the
        /// three heroes' homelands. Every hero you own lights his pin, and a gold thread ties his home to the Sunwheel.</summary>
        void OriginsMap(RectTransform content)
        {
            var art = Resources.Load<Sprite>("Backdrops/origins_map");
            var panel = UI.Image(content, art != null ? Color.white : (Color)new Color32(16, 30, 44, 255), art != null ? art : UI.Rounded, "OriginsMap");
            UI.Outline(panel, UI.SandstoneDark, 2);
            UI.Size(panel, MapW, MapH);
            var sea = panel.rectTransform;
            foreach (var it in BeyondShop.Items) if (it.hero && BeyondShop.Lit(it)) Thread(sea, it);
            foreach (var it in BeyondShop.Items)
            {
                if (!it.hero) continue;
                bool lit = BeyondShop.Lit(it);
                var spot = UI.Node("Pin_" + it.id, sea);
                spot.anchorMin = spot.anchorMax = new Vector2(it.x, it.y); spot.pivot = new Vector2(0.5f, 0.5f);
                spot.sizeDelta = new Vector2(30, 30); spot.anchoredPosition = Vector2.zero;
                if (lit)
                {
                    var glow = UI.Image(spot, new Color(1f, 0.85f, 0.4f, 0.55f), UI.Soft, "Glow"); glow.raycastTarget = false;
                    UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90, 90));
                }
                var rim = UI.Image(spot, UI.Obsidian, UI.Circle, "Rim"); rim.raycastTarget = false; UI.Fill(rim.rectTransform);
                var pin = UI.Image(spot, lit ? UI.GoldBright : UI.Disabled, UI.Circle, "Pin"); pin.raycastTarget = false; UI.Fill(pin.rectTransform, 4, 4, 4, 4);
                // the name on a dark plate: the painting under it is too lively to read on
                var c = Game.DB.Character(it.id);
                var plate = UI.Image(sea, new Color(0.07f, 0.055f, 0.045f, 0.84f), UI.RoundedSmall, "Name_" + it.id); plate.raycastTarget = false;
                var label = UI.Text(plate.transform, it.place + (c != null ? "\n<size=18><color=#e9dfc8>" + c.ShortName + "</color></size>" : ""), 20, lit ? UI.GoldBright : UI.Mute, TextAnchor.MiddleCenter, true);
                label.raycastTarget = false; UI.Fill(label.rectTransform, 8, 2, 8, 2);
                var pr = plate.rectTransform;
                pr.anchorMin = pr.anchorMax = new Vector2(it.x, it.y);
                pr.pivot = it.beside ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 1f);
                pr.sizeDelta = new Vector2(Mathf.Max(130f, label.preferredWidth + 26f), 56);
                pr.anchoredPosition = it.beside ? new Vector2(22, 0) : new Vector2(0, -20);
            }
            bool done = Game.Save.beyondTitle;
            var strip = UI.Image(sea, new Color(0.07f, 0.055f, 0.045f, 0.84f), UI.RoundedSmall, "Caption"); strip.raycastTarget = false;
            var cap = UI.Text(strip.transform, done ? "Title unlocked: " + BeyondShop.Title : "Own all three heroes for the title \"" + BeyondShop.Title + "\"", 20, done ? UI.GoldBright : UI.Parchment, TextAnchor.MiddleCenter, true);
            cap.raycastTarget = false; UI.Fill(cap.rectTransform, 8, 2, 8, 2);
            UI.Place(strip.rectTransform, Vector2.zero, Vector2.zero, new Vector2(26, 24), new Vector2(Mathf.Min(560f, cap.preferredWidth + 28f), 38));
        }

        /// <summary>A gold thread from the Sunwheel to a hero's home, in short straight pieces along a curve.</summary>
        static void Thread(RectTransform sea, BeyondShop.Item it)
        {
            var from = new Vector2(BeyondShop.SunX, BeyondShop.SunY); var to = new Vector2(it.x, it.y);
            var mid = (from + to) * 0.5f + new Vector2(0f, it.bend);
            const int n = 28;
            for (int pass = 0; pass < 2; pass++)   // a dark edge under it, then the gold
            {
                var last = from;
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n, u = 1f - t;
                    var p = u * u * from + 2f * u * t * mid + t * t * to;
                    var a = new Vector2(last.x * MapW, last.y * MapH); var d = new Vector2(p.x * MapW, p.y * MapH) - a;
                    var s = UI.Image(sea, pass == 0 ? new Color(0.42f, 0.2f, 0.04f, 0.75f) : UI.GoldBright, UI.White, "Thread"); s.raycastTarget = false;
                    var r = s.rectTransform;
                    r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0f, 0.5f);
                    r.anchoredPosition = a; r.sizeDelta = new Vector2(d.magnitude + 1f, pass == 0 ? 8f : 3.5f);
                    r.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    last = p;
                }
            }
        }

        void BeyondCard(Transform parent, BeyondShop.Item it)
        {
            var db = Game.DB;
            var hero = it.hero ? db.Character(it.id) : null;
            var weapon = it.hero ? null : db.Weapon(it.id);
            if (hero == null && weapon == null) return;
            bool bought = BeyondShop.Bought(it.id);
            bool owned = hero != null && Game.Owned(it.id) != null;
            int rarity = hero != null ? hero.rarity : weapon.rarity;
            Color rim = bought ? UI.Disabled : UI.RarityColor(rarity);
            var card = UI.Image(parent, UI.Panel1, UI.Rounded, "Beyond_" + it.id);
            UI.Outline(card, rim, 2);
            var glow = UI.Image(card.transform, new Color(ThreadColor.r, ThreadColor.g, ThreadColor.b, 0.22f), UI.Soft, "Glow");
            glow.raycastTarget = false;
            UI.Place(glow.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(280, 220));
            var art = hero != null ? hero.GetPortrait(0) : weapon.icon;
            var pic = UI.Image(card.transform, art != null ? Color.white : UI.Gold, art != null ? art : UI.Diamond, "Art");
            pic.preserveAspect = true; pic.raycastTarget = false;
            UI.Place(pic.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(200, 190));
            var stars = UI.Text(card.transform, new string('★', rarity), 22, UI.RarityColor(rarity), TextAnchor.MiddleCenter);
            UI.Place(stars.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -206), new Vector2(300, 26));
            var nm = UI.Text(card.transform, hero != null ? hero.displayName : weapon.displayName, 24, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 16; nm.resizeTextMaxSize = 24;
            UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -238), new Vector2(310, 34));
            string status = bought ? "Bought" : owned ? "Owned" : !BeyondShop.CanAfford() ? "Not enough Beyond Threads" : "";
            if (status != "")
            {
                var st = UI.Text(card.transform, status, 19, bought || !owned ? UI.Mute : UI.JadeBright, TextAnchor.MiddleCenter);
                UI.Place(st.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -272), new Vector2(310, 28));
            }
            // an owned hero (from any source) can watch his arrival again
            if (owned && BeyondShop.Arrival(it.id) != null)
            {
                var rp = UI.Button(card.transform, "Replay arrival", () => PlayArrival(it.id, null), BtnStyle.Dark, 26);
                UI.Place(rp.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 118), new Vector2(300, 96));
            }
            bool can = BeyondShop.CanBuy(it.id);
            var buy = UI.Button(card.transform, bought ? "Bought" : "Buy · " + BeyondShop.Price, () => ConfirmBeyond(it, hero, weapon), bought ? BtnStyle.Dark : BtnStyle.Gold, 32);
            UI.Place(buy.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(300, 100));
            buy.interactable = can;
            if (bought) { var cg = card.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.7f; }
        }

        void ConfirmBeyond(BeyondShop.Item it, CharacterData hero, WeaponData weapon)
        {
            string name = hero != null ? hero.displayName : weapon.displayName;
            var m = GameRoot.I.Modal(760);
            GameRoot.ModalTitle(m, name);
            if (hero != null && Game.Owned(it.id) != null)
                GameRoot.ModalText(m, "You already own " + hero.ShortName + ": this copy becomes Totems, like a duplicate summon.", 24, UI.Mute);
            GameRoot.ModalText(m, "Buy for <b>" + BeyondShop.Price + " Beyond Threads</b>?  You have " + BeyondShop.Threads + ".", 26);
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Buy", () => { GameRoot.I.CloseModal(); BuyBeyond(it); }), 240, 64);
            UI.Size(UI.Button(row, "Cancel", GameRoot.I.CloseModal, BtnStyle.Dark), 240, 64);
        }

        void BuyBeyond(BeyondShop.Item it)
        {
            bool titled = Game.Save.beyondTitle;
            string got = BeyondShop.Buy(it.id);
            if (got == null) { GameRoot.I.Toast("Not enough Beyond Threads"); return; }
            Game.Commit();
            AudioManager.I.Sfx("coin");
            GameRoot.I.Toast(got);
            string after = !titled && Game.Save.beyondTitle ? "Title unlocked: " + BeyondShop.Title : null;
            hopNext = true;
            if (it.hero && BeyondShop.Arrival(it.id) != null) { PlayArrival(it.id, after); return; }
            if (after != null) GameRoot.I.Toast(after);
            Rebuild();
        }

        /// <summary>Plays a hero's arrival scene, then comes back to this tab.</summary>
        void PlayArrival(string heroId, string toastAfter)
        {
            var sc = BeyondShop.Arrival(heroId);
            if (sc == null) { Rebuild(); return; }
            GameRoot.I.Story.Play(sc, () =>
            {
                GameRoot.I.RefreshScreen();   // the tab is still open behind the scene (section is static)
                if (toastAfter != null) GameRoot.I.Toast(toastAfter);
            }, -1, null, BeyondShop.Name);
        }
    }
}
