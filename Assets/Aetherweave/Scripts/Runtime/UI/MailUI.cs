using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The mailbox (Kyle, 29 Dec: "the raccoon delivering it", and on bark paper, as the Aztecs sent messages): one page. Every
    /// letter is a sheet of amate with a painted sign; unread ones are folded and tied. The list is on the left, the open one in the
    /// middle, and Mapach, the city's courier, hands it over. Pictures: Resources/Mail (paper_*, glyph_*, mapach_courier).
    /// </summary>
    public class MailUI : MonoBehaviour
    {
        [AutoStaticsCleanup] static MailUI open;

        RectTransform frame;
        MailSave cur;
        int leaf;   // which letter of a birthday bundle is open
        string says;
        int sayAt;
        float listAt = 1f;
        ScrollRect list;

        static readonly Color32 Ink = new Color32(42, 26, 16, 255), Paint = new Color32(122, 42, 20, 255), Clay = new Color32(107, 67, 32, 255);

        static readonly string[] Lines =
        {
            "Folded twice, tied once. I didn't read it. ...Much.",
            "That knot was already loose. I'd remember.",
            "Tavi gets the roads. I get the rooftops.",
            "I only checked that it was the right one. Twice.",
        };

        static Sprite Art(string name) { return Resources.Load<Sprite>("Mail/" + name); }

        public static void Show()
        {
            MailSys.DeliverPending();
            if (open != null) { open.Draw(); return; }
            var m = GameRoot.I.Modal(900);
            var page = (RectTransform)m.parent;
            m.gameObject.SetActive(false);   // a page of its own in place of the window's tablet
            CoverScreen.On(UI.Image(page, new Color(0.09f, 0.065f, 0.05f, 1f), UI.White, "Back")).raycastTarget = true;
            ResultsUI.Painting(page, "bg_courtyard", new Color(0.62f, 0.6f, 0.58f, 1f));
            var k = page.gameObject.AddComponent<MailUI>();
            k.frame = ResultsUI.Frame(page, "Mail");
            open = k;
            var all = MailSys.All;
            foreach (var x in all) if (k.cur == null && (!x.read || x.HasRewards && !x.claimed)) k.cur = x;   // the first one waiting
            if (k.cur == null && all.Count > 0) k.cur = all[0];
            k.Read();
            k.Draw();
        }

        void OnDestroy() { if (open == this) open = null; }

        void Read() { if (cur != null && !cur.read) { cur.read = true; Game.Commit(); } }

        static void Close()
        {
            GameRoot.I.CloseModal();
            if (GameRoot.I.CurrentId == ScreenId.Home) GameRoot.I.RefreshScreen(); // updates the Mail dot
        }

        static void At(RectTransform rt, float x, float y, float w, float h) { ResultsUI.At(rt, x, y, w, h); }

        static Image Pic(Transform p, Sprite s, float x, float y, float w, float h, bool keep = true)
        {
            var i = UI.Image(p, s != null ? Color.white : Color.clear, s, "Pic"); i.type = Image.Type.Simple; i.preserveAspect = keep; i.raycastTarget = false;
            At(i.rectTransform, x, y, w, h);
            return i;
        }

        static Image Sheet(Transform p, string name, float x, float y, float w, float h)
        {
            var s = Art(name);
            var i = UI.Image(p, s != null ? Color.white : UI.Parchment, s != null ? s : UI.ParchmentTablet, "Sheet"); if (s != null) i.type = Image.Type.Simple;
            At(i.rectTransform, x, y, w, h);
            UI.Shadow(i, 6);
            return i;
        }

        void Draw()
        {
            if (list != null) listAt = list.verticalNormalizedPosition;
            UI.Clear(frame);
            var shade = UI.Image(frame, Color.white, UI.White, "Shade"); shade.raycastTarget = false; At(shade.rectTransform, -400, -200, 2720, 380);
            var g = shade.gameObject.AddComponent<UIGradient>(); g.top = new Color(0.04f, 0.03f, 0.02f, 0.95f); g.bottom = new Color(0.04f, 0.03f, 0.02f, 0f);
            var back = UI.Button(frame, "‹ Back", Close, BtnStyle.Dark, 34); At((RectTransform)back.transform, 30, 24, 230, 110);
            ResultsUI.Line(frame, "Mail", 60, UI.Gold, 292, 38, 400, 80, true, TextAnchor.MiddleLeft, 3).fontStyle = FontStyle.Bold;
            DrawList();
            writer = Writer();
            if (cur != null) DrawLetter();
            if (writer != null) DrawWriter(); else DrawMapach();
        }

        void DrawList()
        {
            var all = MailSys.All;
            var holder = UI.Node("List", frame); At(holder, 20, 156, 582, 758);
            var content = UI.Scroll(holder, 16, 0);
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 14, 14);
            list = holder.GetComponentInChildren<ScrollRect>();
            foreach (var x in all) Row(content, x);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            list.verticalNormalizedPosition = listAt;

            bool gifts = false, old = false;
            foreach (var x in all) { if (x.HasRewards && !x.claimed) gifts = true; else if (x.read) old = true; }
            var claim = UI.Button(frame, "Claim all", () =>
            {
                Claimed(MailSys.ClaimAll());
                says = "All of it? My back says thank you.";
                Draw();
            }, BtnStyle.Free, 34);
            At((RectTransform)claim.transform, 34, 932, 306, 116); claim.interactable = gifts;
            var clear = UI.Button(frame, "Clear read", () =>
            {
                int n = MailSys.DeleteRead();
                if (n > 0) GameRoot.I.Toast(n + " letter" + (n > 1 ? "s" : "") + " cleared");
                if (!MailSys.All.Contains(cur)) { cur = MailSys.All.Count > 0 ? MailSys.All[0] : null; Read(); }
                says = null; listAt = 1f;
                Draw();
            }, BtnStyle.Dark, 30);
            At((RectTransform)clear.transform, 356, 932, 236, 116); clear.interactable = old;
        }

        void Row(Transform parent, MailSave x)
        {
            bool on = x == cur, gift = x.HasRewards && !x.claimed;
            var cell = UI.Node("Letter", parent); UI.Size(cell, -1, 172);
            float left = on ? 34 : 12; bool tied = !x.read;   // an unread letter is still folded and tied
            if (on)
            {
                var glow = UI.Image(cell, new Color(1f, 0.84f, 0.42f, 0.55f), UI.Soft, "Glow"); glow.raycastTarget = false; At(glow.rectTransform, left - 34, -26, 596, 230);
            }
            var s = Sheet(cell, tied ? "paper_folded" : "paper_small", left, 0, 532, 166);
            if (!on && !gift && x.read) s.color = new Color(0.74f, 0.71f, 0.68f, 1f);
            UI.Click(s, () => { if (cur == x) return; cur = x; leaf = 0; says = null; Read(); Draw(); });
            Pic(s.transform, Art("glyph_" + MailSys.GlyphOf(x)), 20, 24, 112, 112);
            var t = ResultsUI.Line(s.transform, x.title, 29, Ink, 146, 20, tied ? 276 : 366, 44, false, TextAnchor.MiddleLeft, 0); t.fontStyle = FontStyle.Bold;
            ResultsUI.Line(s.transform, x.from, 27, Clay, 146, 64, 250, 38, false, TextAnchor.MiddleLeft, 0);
            if (x.HasRewards && x.claimed) ResultsUI.Line(s.transform, "Claimed", 26, new Color32(28, 106, 76, 255), 146, 102, 250, 38, false, TextAnchor.MiddleLeft, 0).fontStyle = FontStyle.Bold;
            if (gift && !tied) Pic(s.transform, AccountScreen.IconFor(x.rewards[0].kind), 424, 70, 76, 76);
            if (gift || !x.read) Pic(s.transform, UI.Circle, 494, 10, 28, 28).color = new Color32(200, 34, 28, 255);
        }

        CharacterData writer;
        bool Bundle { get { return cur != null && cur.letters != null && cur.letters.Count > 0; } }

        /// <summary>The hero who stands beside a birthday letter; null for ordinary mail, which Mapach hands over.</summary>
        CharacterData Writer()
        {
            if (cur == null) return null;
            string card = cur.hero;
            if (Bundle) { leaf = Mathf.Clamp(leaf, 0, cur.letters.Count - 1); card = cur.letters[leaf]; }
            return BirthdayLetters.Get(card) == null ? null : Birthdays.Hero(card);
        }

        void DrawWriter()
        {
            var h = Game.Owned(writer.id); int costume = h != null ? h.costume : 0;
            var portrait = writer.GetPortrait(costume); var tint = writer.GetTint(costume);
            Sprite art = null;
            if (portrait != null)
            {
                if (costume == 0) { art = Resources.Load<Sprite>("Reactions/" + portrait.name + "_pleased"); if (art == null) art = Resources.Load<Sprite>("Reactions/" + writer.id + "_pleased"); }
                if (art == null) art = Resources.Load<Sprite>("HomeCutouts/" + portrait.name);
            }
            RawImage body = art != null ? HomeScreen.CutoutArt(frame, art, tint) : portrait != null ? UI.FadedArt(frame, portrait, tint) : null;
            var o = BirthdayLetters.Get(writer.FormGroup);
            Bubble(writer.ShortName, Bundle ? o.yoursSay : o.hisSay);
            if (body != null)
            {
                At(body.rectTransform, 1376, 486, 594, 594);
                body.raycastTarget = true;
                var hop = body.gameObject.AddComponent<HappyHop>();
                UI.Click(body, () => { AudioManager.I.Sfx("heart"); hop.Hop(20f); }, false);
            }
            if (!Bundle || cur.letters.Count < 2) return;
            // through the bundle, one letter at a time, round and round
            int n = cur.letters.Count;
            var prev = UI.Button(frame, "‹", () => { leaf = (leaf + n - 1) % n; Draw(); }, BtnStyle.Dark, 44); At((RectTransform)prev.transform, 1452, 386, 130, 108);
            var next = UI.Button(frame, "›", () => { leaf = (leaf + 1) % n; Draw(); }, BtnStyle.Gold, 44); At((RectTransform)next.transform, 1762, 386, 130, 108);
            ResultsUI.Line(frame, (leaf + 1) + " of " + n, 36, UI.GoldBright, 1584, 386, 176, 108, false, TextAnchor.MiddleCenter, 3).fontStyle = FontStyle.Bold;
        }

        Text Bubble(string who, string line)
        {
            var bub = UI.Image(frame, new Color32(255, 248, 234, 250), UI.ParchmentTablet, "Bubble"); At(bub.rectTransform, 1452, 160, 440, 210);
            UI.BubblePaper(bub, 210); UI.Trim(bub, UI.Sandstone, true);
            ResultsUI.Line(bub.transform, who, 27, new Color32(138, 74, 26, 255), 28, 16, 380, 34, false, TextAnchor.MiddleLeft, 0).fontStyle = FontStyle.Bold;
            var t = ResultsUI.Line(bub.transform, line, 31, Ink, 28, 54, 386, 138, false, TextAnchor.UpperLeft, 0); t.fontStyle = FontStyle.Italic;
            return t;
        }

        void DrawLetter()
        {
            const float X = 622, Y = 34, W = 800, H = 1024;
            var s = Sheet(frame, "paper_large", X, Y, W, H); s.raycastTarget = true;
            var p = s.transform;
            Pic(p, Art("glyph_" + (Bundle && writer != null ? Birthdays.Sign(writer) : MailSys.GlyphOf(cur))), W * 0.5f - 92, 36, 184, 184);
            ResultsUI.Line(p, cur.title, 42, Paint, 60, 232, W - 120, 58, true, TextAnchor.MiddleCenter, 0).fontStyle = FontStyle.Bold;

            // the words: one block for each paragraph; the last line is the name, a little larger
            bool gifts = cur.HasRewards;
            var holder = UI.Node("Words", p); At(holder, 66, 302, W - 132, gifts ? 440 : 580);
            var words = UI.Scroll(holder, 14, 4);
            var paras = new List<string>();
            foreach (var line in (Bundle && writer != null ? Birthdays.YoursBody(writer) : cur.body ?? "").Split('\n')) if (line.Trim() != "") paras.Add(line.Trim());
            for (int i = 0; i < paras.Count; i++)
            {
                bool name = i > 0 && i == paras.Count - 1 && paras[i].Length < 40;
                var t = UI.Text(words, paras[i], name ? 36 : 31, name ? Paint : Ink, TextAnchor.UpperLeft, false, FontStyle.Italic);
                t.lineSpacing = 1.08f; t.raycastTarget = false;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(words);
            if (words.rect.height > holder.rect.height + 2f) UI.AddScrollBar(words);
            if (!gifts) return;

            int n = Mathf.Min(3, cur.rewards.Count);
            float w = (n == 1 ? 330f : 372f), cw = (w - (n - 1) * 8f) / n;
            for (int i = 0; i < n; i++)
            {
                var r = cur.rewards[i];
                var box = UI.Image(p, new Color(0.23f, 0.14f, 0.07f, 0.92f), UI.RoundedSmall, "Gift"); At(box.rectTransform, 44 + i * (cw + 8), 764, cw, 128);
                UI.Trim(box, UI.GoldDeep);
                var icon = Pic(box.transform, AccountScreen.IconFor(r.kind), n == 1 ? 16 : cw * 0.5f - 38, n == 1 ? 14 : 8, n == 1 ? 100 : 76, n == 1 ? 100 : 76);
                if (cur.claimed) icon.color = new Color(1f, 1f, 1f, 0.45f);
                string many = "×" + r.amount.ToString("N0");
                if (n == 1)
                {
                    ResultsUI.Line(box.transform, many, 42, UI.GoldBright, 128, 16, cw - 142, 54, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
                    ResultsUI.Line(box.transform, Many(r), 26, UI.Parchment, 128, 70, cw - 142, 40, false, TextAnchor.MiddleLeft);
                }
                else ResultsUI.Line(box.transform, many, 30, UI.GoldBright, 6, 82, cw - 12, 38, false).fontStyle = FontStyle.Bold;
                UI.Click(box, () => ItemInfo.Show(r.kind));
            }
            float bx = 44 + w + 18;
            var b = UI.Button(p, cur.claimed ? "Claimed" : "Claim", () =>
            {
                Claimed(MailSys.Claim(cur));
                says = "One less on my back. Thank you.";
                Draw();
            }, cur.claimed ? BtnStyle.Dark : BtnStyle.Free, 44);
            At((RectTransform)b.transform, bx, 764, W - 44 - bx, 128); b.interactable = !cur.claimed;
        }

        static string Many(MailReward r)
        {
            string n = ItemInfo.Name(r.kind);
            bool one = r.amount == 1 || n.EndsWith("s") || r.kind == ShopItemKind.XpTonic || r.kind == ShopItemKind.Moonglint;
            return one ? n : n.EndsWith("x") ? n + "es" : n + "s";
        }

        void DrawMapach()
        {
            var art = Art("mapach_courier");
            bool own = art != null;
            if (!own) art = Resources.Load<Sprite>("HomeCutouts/jasper");
            RawImage body = null;
            if (art != null)
            {
                body = HomeScreen.CutoutArt(frame, art, Color.white);
                At(body.rectTransform, own ? 1368 : 1340, own ? 476 : 420, own ? 604 : 680, own ? 604 : 680);
            }
            string line = says ?? (cur == null ? "Nothing today. I checked the whole bundle." : Lines[sayAt % Lines.Length]);
            var t = Bubble("Mapach", line);
            if (body == null) return;
            body.raycastTarget = true;
            var hop = body.gameObject.AddComponent<HappyHop>();
            UI.Click(body, () => { if (cur != null) { says = null; sayAt++; t.text = Lines[sayAt % Lines.Length]; } hop.Hop(20f); }, false);
        }

        static void Claimed(List<string> lines)
        {
            if (lines.Count == 0) return;
            AudioManager.I.Sfx("coin");
            Haptics.Tick();
            GameRoot.I.Toast(string.Join("   ", lines.ToArray()));
        }
    }
}
