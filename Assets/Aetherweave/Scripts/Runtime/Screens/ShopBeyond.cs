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
            var grid = Widgets.GridOf(content, new Vector2(330, 430), BeyondShop.Items.Length, 1370);
            grid.GetComponent<GridLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            foreach (var it in BeyondShop.Items) BeyondCard(grid, it);
        }

        /// <summary>A stylised world (placeholder shapes, no map art) with the three heroes' homelands.</summary>
        void OriginsMap(RectTransform content)
        {
            var panel = UI.Image(content, new Color32(16, 30, 44, 255), UI.Rounded, "OriginsMap");
            UI.Outline(panel, UI.SandstoneDark, 2);
            UI.Size(panel, 1370, 380);
            var sea = panel.rectTransform;
            // rough land masses: soft ovals in parchment brown
            var land = new Color(0.42f, 0.34f, 0.22f, 0.85f);
            float[,] blobs =
            {
                // x, y, w, h (fractions of the panel)
                { 0.17f, 0.70f, 0.16f, 0.30f },  // North America
                { 0.27f, 0.30f, 0.09f, 0.36f },  // South America
                { 0.49f, 0.74f, 0.08f, 0.16f },  // Europe
                { 0.45f, 0.77f, 0.02f, 0.07f },  // Britain
                { 0.53f, 0.42f, 0.11f, 0.40f },  // Africa
                { 0.60f, 0.30f, 0.018f, 0.08f }, // Madagascar
                { 0.70f, 0.70f, 0.24f, 0.30f },  // Asia
                { 0.84f, 0.26f, 0.09f, 0.16f },  // Australia
            };
            for (int i = 0; i < blobs.GetLength(0); i++)
            {
                var b = UI.Image(sea, land, UI.Circle, "Land");
                b.raycastTarget = false;
                Vector2 at = new Vector2(blobs[i, 0], blobs[i, 1]);
                b.rectTransform.anchorMin = b.rectTransform.anchorMax = at;
                b.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                b.rectTransform.sizeDelta = new Vector2(blobs[i, 2] * 1370f, blobs[i, 3] * 380f);
                b.rectTransform.anchoredPosition = Vector2.zero;
            }
            foreach (var it in BeyondShop.Items)
            {
                if (!it.hero) continue;
                bool lit = BeyondShop.Lit(it);
                var pin = UI.Image(sea, lit ? UI.GoldBright : UI.Disabled, UI.Circle, "Pin_" + it.id);
                pin.raycastTarget = false;
                pin.rectTransform.anchorMin = pin.rectTransform.anchorMax = new Vector2(it.x, it.y);
                pin.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                pin.rectTransform.sizeDelta = new Vector2(30, 30);
                pin.rectTransform.anchoredPosition = Vector2.zero;
                UI.Outline(pin, UI.Obsidian, 2);
                if (lit)
                {
                    var glow = UI.Image(pin.transform, new Color(1f, 0.85f, 0.4f, 0.45f), UI.Soft, "Glow");
                    glow.raycastTarget = false;
                    UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90, 90));
                    glow.transform.SetAsFirstSibling();
                }
                var c = Game.DB.Character(it.id);
                var label = UI.Text(sea, it.place + (c != null ? "\n<size=18>" + c.ShortName + "</size>" : ""), 20, lit ? UI.GoldBright : UI.Mute, TextAnchor.UpperCenter, true);
                label.raycastTarget = false;
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(it.x, it.y);
                label.rectTransform.pivot = new Vector2(0.5f, 1f);
                label.rectTransform.sizeDelta = new Vector2(260, 56);
                label.rectTransform.anchoredPosition = new Vector2(0, -20);
                UI.Shadow(label, 2);
            }
            bool done = Game.Save.beyondTitle;
            var cap = UI.Text(sea, done ? "Title unlocked: " + BeyondShop.Title : "Own all three heroes to light every pin: title \"" + BeyondShop.Title + "\"", 20, done ? UI.GoldBright : UI.Mute, TextAnchor.LowerLeft);
            cap.raycastTarget = false;
            UI.Fill(cap.rectTransform, 20, 10, 20, 12);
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
                var rp = UI.Button(card.transform, "Replay arrival", () => PlayArrival(it.id, null), BtnStyle.Dark, 20);
                UI.Place(rp.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 84), new Vector2(250, 50));
            }
            bool can = BeyondShop.CanBuy(it.id);
            var buy = UI.Button(card.transform, bought ? "Bought" : "Buy · " + BeyondShop.Price, () => ConfirmBeyond(it, hero, weapon), bought ? BtnStyle.Dark : BtnStyle.Gold, 24);
            UI.Place(buy.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(290, 58));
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
