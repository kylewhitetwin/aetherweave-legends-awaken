using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// What the battle screen tells you before you choose (Kyle, 1 Jan, from the pictures he saw first): arrows for weak and resisting
    /// enemies, what the hit will do, a boss's big attack coming, statuses as pictures, and the card a tap on a fighter opens.
    /// </summary>
    public partial class StageHud
    {
        // cells of tex_fx_elements (8 x 8; Tools/art/stage3d/elements.py)
        const int PicUp = 18, PicDown = 19, PicStar = 24, PicRage = 37, PicWeak = 40, PicResist = 41;
        [AutoStaticsCleanup] static readonly Dictionary<int, Sprite> pics = new Dictionary<int, Sprite>();
        /// <summary>One picture of the effects sheet as a sprite (the same shapes the fighters wear).</summary>
        static Sprite Pic(int cell)
        {
            Sprite s; if (pics.TryGetValue(cell, out s) && s != null) return s;
            var t = CityTex.Load("fx_elements"); if (t == null) return null;
            float q = t.width / 8f, x = (cell % 4 + cell / 32 * 4) * q, y = t.height - (cell % 32 / 4 + 1) * q;
            s = Sprite.Create(t, new Rect(x + 2, y + 2, q - 4, q - 4), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect); pics[cell] = s; return s;
        }

        // ------------------------------------------------------------------ statuses
        struct Mark { public int pic, turns; public bool good; public string name, text; }
        static Mark M(int pic, int turns, bool good, string name, string text) { return new Mark { pic = pic, turns = turns, good = good, name = name, text = text }; }
        static string Pct(float v) { return Mathf.RoundToInt(Mathf.Abs(v) * 100f) + "%"; }

        /// <summary>Everything he is under, what hurts most first.</summary>
        static List<Mark> Marks(BattleUnit u)
        {
            var l = new List<Mark>(); if (u == null || u.dead) return l; var cfg = Cfg; bool foe = !u.isHero;
            if (u.paralyzed > 0) l.Add(M(24, 0, false, foe ? "Paralyzed" : "Stunned", foe ? "May lose his turn" : "Loses his next turn"));
            if (u.ultSealed > 0) l.Add(M(25, u.ultSealed, false, "Ultimate sealed", "Can't use his Ultimate"));
            if (u.sealLeft > 0) l.Add(M(25, u.sealLeft, false, "Sealed", foe ? "No trait and no big attack" : "Can't use his Skill"));
            if (u.Burning) l.Add(M(0, u.burnTurns, false, u.burnStacks > 1 ? "Burning x" + u.burnStacks : "Burning", "Hurt at the start of his turn, and healing is weaker"));
            if (u.poisonTurns > 0) l.Add(M(23, u.rot > 0f ? 0 : u.poisonTurns, false, "Poisoned", "Hurt at the start of his turn" + (u.rot > 0f ? ", more each time" : "")));
            if (u.markTurns > 0) l.Add(M(34, u.markTurns, false, "Marked", "Takes more damage"));
            float down = 0f, up = 0f; int dt = 99, ut = 99; var ds = new List<string>(); var us = new List<string>();
            foreach (var b in u.buffs) { if (b.turns > 999) continue; if (b.value < 0f) { down += b.value; dt = Mathf.Min(dt, b.turns); ds.Add(b.stat + " -" + Pct(b.value)); } else { up += b.value; ut = Mathf.Min(ut, b.turns); us.Add(b.stat + " +" + Pct(b.value)); } }
            if (ds.Count > 0) l.Add(M(PicDown, dt, false, "Weakened", string.Join(", ", ds.ToArray())));
            if (u.enraged || u.furyStacks > 0) { float more = 0f; foreach (var b in u.buffs) if (b.turns > 999 && b.stat == StatKind.ATK) more += b.value; l.Add(M(PicRage, 0, true, "Enraged", "Attacks " + Pct(more) + " harder until the fight ends")); }
            if (u.shield >= 1f) l.Add(M(16, 0, true, "Shield", "Takes the next " + Mathf.CeilToInt(u.shield).ToString("N0") + " damage for him"));
            if (u.wardTurns > 0) l.Add(M(27, u.wardTurns, true, "Ward", "Blocks the next bad effect"));
            if (u.taunt > 0) l.Add(M(32, u.taunt, true, "Taunt", "Enemies go for him first"));
            if (u.counter) l.Add(M(33, 0, true, "Counter stance", u.counterAll ? "Strikes back at every hit until his next turn" : "Strikes back at the next hit"));
            if (us.Count > 0) l.Add(M(PicUp, ut, true, "Strengthened", string.Join(", ", us.ToArray())));
            if (u.RegrowTurns > 0) l.Add(M(20, u.RegrowTurns, true, "Regrowth", "Heals at the start of his turn"));
            if (u.thornsTurns > 0) l.Add(M(35, u.thornsTurns, true, "Thorns", "Whoever hits him is hurt"));
            if (u.fireKissTurns > 0) l.Add(M(39, u.fireKissTurns, true, "Fire-kissed", "His attacks may burn"));
            return l;
        }

        static readonly Color GoodRim = new Color32(74, 180, 128, 255), BadRim = new Color32(206, 70, 54, 255), MarkBack = new Color(0.07f, 0.045f, 0.035f, 0.95f);

        /// <summary>One status as a small round picture: a red rim is bad for him, a green one good; the number is the turns left.</summary>
        static RectTransform Badge(Transform parent, Mark m, Vector2 at, float size)
        {
            var back = UI.Image(parent, m.good ? GoodRim : BadRim, UI.Circle, "Mark"); back.raycastTarget = false; var rt = back.rectTransform;
            UI.Place(rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), at, new Vector2(size, size));
            var dark = UI.Image(rt, MarkBack, UI.Circle, "Back"); dark.raycastTarget = false; float e = size * 0.07f; UI.Fill(dark.rectTransform, e, e, e, e);
            var art = UI.Image(rt, Color.white, Pic(m.pic), "Pic"); art.raycastTarget = false; art.preserveAspect = true; e = size * 0.13f; UI.Fill(art.rectTransform, e, e, e, e);
            if (m.turns > 0) Small(rt, m.turns.ToString(), size * 0.62f, new Vector2(1, 0), new Vector2(size * 0.02f, size * 0.10f));
            return rt;
        }
        /// <summary>A small number with a dark edge, drawn at twice its size so it stays sharp.</summary>
        static Text Small(Transform parent, string s, float size, Vector2 corner, Vector2 at)
        {
            var t = UI.Text(parent, s, Mathf.RoundToInt(size * 2f), Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold); t.fontSize = Mathf.RoundToInt(size * 2f); t.raycastTarget = false;
            UI.Place(t.rectTransform, corner, new Vector2(0.5f, 0.5f), at, new Vector2(size * 6f, size * 3f)); t.rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.95f); o.effectDistance = new Vector2(3, -3); return t;
        }

        /// <summary>The first few of his statuses in a row, then "+2"; right: lined up to the right end (the boss's).</summary>
        static void UpdateMarks(BattleUnit u, RectTransform holder, ref string key, float size, int most, bool right = false)
        {
            if (holder == null) return;
            var l = Marks(u); var sb = new System.Text.StringBuilder(); foreach (var m in l) sb.Append(m.pic).Append(':').Append(m.turns).Append(m.good ? '+' : '-'); string k = sb.ToString(); if (k == key) return; key = k;
            for (int i = holder.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(holder.GetChild(i).gameObject);
            int n = Mathf.Min(most, l.Count), more = l.Count - n; float step = size * 1.26f, x = right ? holder.sizeDelta.x - step * (n + (more > 0 ? 1 : 0)) : 0f;
            for (int i = 0; i < n; i++) Badge(holder, l[i], new Vector2(x + i * step, 0), size);
            if (more > 0)
            {
                var b = UI.Image(holder, UI.Gold, UI.Circle, "More"); b.raycastTarget = false; UI.Place(b.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + n * step, 0), new Vector2(size, size));
                var d = UI.Image(b.transform, MarkBack, UI.Circle, "Back"); d.raycastTarget = false; float e = size * 0.07f; UI.Fill(d.rectTransform, e, e, e, e); Small(b.transform, "+" + more, size * 0.52f, new Vector2(0.5f, 0.5f), Vector2.zero);
            }
        }

        // ------------------------------------------------------------------ a boss's big attack
        /// <summary>How many of his turns since the last big attack, and whether the next one is it (BattleEngine.EnemyAct).</summary>
        static bool BigNext(BattleUnit u) { var c = Cfg; return u != null && u.isBoss && !u.dead && c != null && c.bossSpecialEvery > 0 && u.sealLeft <= 0 && (u.turns + 1) % c.bossSpecialEvery == 0; }
        Image[] flames; Text bossSoon;
        void BuildFlames()
        {
            var c = Cfg; int n = c != null ? Mathf.Clamp(c.bossSpecialEvery, 0, 5) : 0; flames = new Image[n];
            for (int i = 0; i < n; i++) { flames[i] = UI.Image(bossBar, Color.white, Pic(PicRage), "Flame"); flames[i].raycastTarget = false; flames[i].preserveAspect = true; UI.Place(flames[i].rectTransform, new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(-190 - (n - 1 - i) * 29f, -24), new Vector2(40, 40)); }
        }
        void TickFlames(float time)
        {
            if (flames == null || bossUnit == null || hold) return; int lit = flames.Length > 0 ? bossUnit.turns % flames.Length : 0; bool next = BigNext(bossUnit), quiet = bossUnit.sealLeft > 0;
            for (int i = 0; i < flames.Length; i++) { bool on = i < lit || next; float p = next ? 0.5f + 0.5f * Mathf.Sin(time * 6f) : 0f; flames[i].color = quiet ? new Color(0.45f, 0.35f, 0.6f, 0.5f) : on ? Color.Lerp(Color.white, new Color(1f, 0.75f, 0.6f, 1f), p) : new Color(0.28f, 0.22f, 0.22f, 0.75f); float s = next ? 1f + 0.14f * p : 1f; flames[i].rectTransform.localScale = new Vector3(s, s, 1f); }
        }

        // ------------------------------------------------------------------ what the hit will do
        BattleUnit aimBy, aimAt, aimShown; ActionPreview aim; ActionKind aimKind; RectTransform tag; Text tagTop, tagMain; Image tagTab;
        /// <summary>World point over his head (the screen knows how tall he stands).</summary>
        public Func<BattleUnit, Vector3?> HeadOf;

        /// <summary>Your turn: who acts, whom he aims at and with what. Null: nothing to show.</summary>
        public void SetAim(BattleUnit by, BattleUnit at, ActionKind kind)
        {
            if (by == aimBy && at == aimAt && kind == aimKind && aim != null == (by != null)) return;
            aimBy = by; aimAt = at; aimKind = kind; aim = by != null && eng != null ? eng.Preview(by, kind, at) : null;
            aimShown = at; if (aim != null && !aim.allies && aim.targets.Count > 0 && (at == null || !aim.damage.ContainsKey(at))) aimShown = aim.targets[0];   // this move can't reach him: whom it would hit instead
        }

        void BuildTag()
        {
            tag = UI.Node("AimTag", enemyLayer); UI.Place(tag, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(150, 54));
            tagTab = UI.Image(tag, new Color(0.08f, 0.05f, 0.04f, 0.93f), UI.RoundedSmall, "Tablet"); tagTab.raycastTarget = false; UI.Fill(tagTab.rectTransform); UI.Trim(tagTab, UI.Gold);
            tagTop = UI.Text(tag, "", 30, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold); tagMain = UI.Text(tag, "", 38, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            foreach (var t in new[] { tagTop, tagMain }) { t.raycastTarget = false; t.rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f); t.horizontalOverflow = HorizontalWrapMode.Overflow; }
            tag.gameObject.SetActive(false);
        }

        static readonly Color WeakCol = new Color32(122, 224, 116, 255), ResistCol = new Color32(186, 170, 150, 255);

        void TickAim(Camera cam, float time)
        {
            if (tag == null) BuildTag();
            bool show = aim != null && aimShown != null && !aimShown.dead && !aim.allies && aim.damage.ContainsKey(aimShown) && !hold; Vector2 at = Vector2.zero;
            if (show) { var w = HeadOf != null ? HeadOf(aimShown) : null; show = w.HasValue && cam != null; if (show) { var sp = cam.WorldToScreenPoint(w.Value); show = sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(enemyLayer, new Vector2(sp.x, sp.y), null, out at); } }
            if (tag.gameObject.activeSelf != show) tag.gameObject.SetActive(show);
            if (!show) return;
            int dmg = aim.damage[aimShown]; bool weak = aim.weak.Contains(aimShown), res = aim.resisted.Contains(aimShown); string top = weak ? "WEAK" : res ? "RESISTS" : "HIT";   // never a bare number (Kyle, 1 Jan: "whats the numbers above the enemy?")
            bool down = Falls(aimShown); if (down && !weak && !res) { top = "DEFEATS"; down = false; } string main = dmg.ToString("N0") + (aim.hits > 1 ? " x" + aim.hits : "") + (down ? "  DEFEATS" : "");
            if (tagTop.text != top) tagTop.text = top; if (tagMain.text != main) tagMain.text = main;
            tagTop.color = weak ? WeakCol : res ? ResistCol : UI.GoldLight; float width = Mathf.Max(tagMain.preferredWidth, top != "" ? tagTop.preferredWidth : 0f) * 0.5f + 46f, height = top != "" ? 64f : 44f; tag.sizeDelta = new Vector2(width, height);
            UI.Place(tagTop.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -21), new Vector2(600, 50)); UI.Place(tagMain.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(900, 60));
            float s = Mathf.Min(BottomScale, 2f); tag.localScale = new Vector3(s, s, 1f);
            // under the top row, and clear of a boss's long bar: beside him when his head is up there
            float half = enemyLayer.rect.height * 0.5f, roof = half - (aimShown.isBoss ? (10f + TopBtn * TopZoom + 126f * bossBar.localScale.x) : TopInset) - height * s - 6f;
            if (at.y > roof) { if (aimShown.isBoss && at.y > roof + 70f * s) at.x -= (width * 0.5f + 70f) * s; at.y = roof; }
            float side = enemyLayer.rect.width * 0.5f - width * 0.5f * s - 12f; at.x = Mathf.Clamp(at.x, -side, side); tag.anchoredPosition = at; tag.SetAsLastSibling();
        }

        /// <summary>Whether the move should finish him even on a low roll.</summary>
        bool Falls(BattleUnit u)
        {
            int d; if (aim == null || !aim.damage.TryGetValue(u, out d)) return false; var c = Cfg; float low = d * (aim.randomTargets ? 1 : Mathf.Max(1, aim.hits)) * (1f - (c != null ? c.damageVariance : 0f)); return low >= u.hp + u.shield;
        }
        /// <summary>What part of his health the move would take (0 when he isn't in its reach).</summary>
        float Loses(BattleUnit u) { int d; if (aim == null || hold || aim.allies || !aim.damage.TryGetValue(u, out d)) return 0f; return Mathf.Clamp01(Mathf.Max(0f, d * (aim.randomTargets ? 1 : Mathf.Max(1, aim.hits)) - u.shield) / Mathf.Max(1f, u.maxHp)); }

        /// <summary>The striped end of a bar: what the move would take.</summary>
        static void SetGhost(Image ghost, float hp, float loss, float time)
        {
            bool on = loss > 0.001f && hp > 0.001f; if (ghost.enabled != on) ghost.enabled = on; if (!on) return;
            var rt = ghost.rectTransform; rt.anchorMin = new Vector2(Mathf.Max(0f, hp - loss), 0); rt.anchorMax = new Vector2(hp, 1); rt.offsetMin = new Vector2(0, 2); rt.offsetMax = new Vector2(0, -2); float p = 0.5f + 0.5f * Mathf.Sin(time * 5f); ghost.color = new Color(1f, 0.86f, 0.55f, 0.55f + 0.4f * p);
        }

        // ------------------------------------------------------------------ a fighter's card
        /// <summary>Called when a card opens: the fight waits until it closes.</summary>
        public Func<bool> OnCard;   // false: not now (a lesson, or the fight is over)
        void OpenCard(BattleUnit u)
        {
            if (u == null || GameRoot.I == null || GameRoot.I.ModalOpen) return;
            if (OnCard != null && !OnCard()) return;
            var m = GameRoot.I.Modal(1180); GameRoot.ModalTitle(m, u.name);
            var marks = Marks(u); int rows = Mathf.Max(1, marks.Count); bool big = u.isBoss && Cfg != null && Cfg.bossSpecialEvery > 0 && u.enemy != null; const float Row = 76f; float lines = 128f + Mathf.Min(rows, 6) * Row + (big ? 92f : 0f) + (u.isHero ? 104f : 0f), high = Mathf.Max(430f, lines);
            var body = UI.Node("Body", m); UI.Size(body, 1100, high);
            var art = UI.Image(body, u.Tint, u.Art, "Art"); art.preserveAspect = true; art.raycastTarget = false; UI.Place(art.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(360, Mathf.Min(high, 560f)));
            const float X = 390f, Wide = 700f; float y = 0f;
            var hp = UI.Text(body, Mathf.CeilToInt(Mathf.Max(0, u.hp)).ToString("N0") + " / " + Mathf.CeilToInt(u.maxHp).ToString("N0") + (u.dead ? "   Fallen" : ""), 30, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); Put(hp, X, y, Wide, 36); y += 40;
            var back = UI.Image(body, HpBack, UI.Pill, "HpBack"); UI.Place(back.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, -y), new Vector2(Wide, 22)); SetBar(BarFill(back.rectTransform, u.isHero ? HpGreen : EnemyRed, "Hp"), u.HpRatio); y += 34;
            string weak = "", strong = ""; foreach (Element e in Enum.GetValues(typeof(Element))) { if (ElementInfo.Beats(e, u.element)) weak += (weak == "" ? "" : " and ") + e; if (ElementInfo.Beats(u.element, e)) strong += (strong == "" ? "" : " and ") + e; }
            var el = UI.ElementIcon(body, u.element, 34); UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, -y - 2), new Vector2(34, 34));
            var c = ElementInfo.Color(u.element); Put(UI.Text(body, "<b><color=" + Hex(Color.Lerp(c, Color.white, 0.35f)) + ">" + u.element + "</color></b>   " + (weak != "" ? "Weak to " + weak + ". " : "") + (strong != "" ? "Strong against " + strong + "." : ""), 27, UI.Ink, TextAnchor.MiddleLeft), X + 44, y, Wide - 44, 38); y += 54;
            if (marks.Count == 0) { Put(UI.Text(body, u.dead ? "" : "Nothing on him right now.", 27, new Color32(203, 185, 158, 255), TextAnchor.MiddleLeft), X, y, Wide, 50); y += Row; }
            for (int i = 0; i < marks.Count && i < 6; i++)
            {
                var k = marks[i]; var b = Badge(body, k, Vector2.zero, 60); UI.Place(b, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, -y), new Vector2(60, 60));
                Put(UI.Text(body, k.name + (k.turns > 0 ? "  <size=24><color=#cbb99e>" + k.turns + (k.turns == 1 ? " turn left" : " turns left") + "</color></size>" : ""), 30, UI.GoldLight, TextAnchor.MiddleLeft, false, FontStyle.Bold), X + 78, y - 2, Wide - 78, 34); Put(UI.Text(body, k.text, 25, UI.Ink, TextAnchor.MiddleLeft), X + 78, y + 30, Wide - 78, 32); y += Row;
            }
            if (big)
            {
                int left = Cfg.bossSpecialEvery - u.turns % Cfg.bossSpecialEvery; Rule(body, X, y, Wide); y += 10; var f = UI.Image(body, Color.white, Pic(PicRage), "Flame"); f.preserveAspect = true; f.raycastTarget = false; UI.Place(f.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, -y), new Vector2(64, 64));
                Put(UI.Text(body, u.enemy.SpecialName + (u.sealLeft > 0 ? ": held back by the seal" : left == 1 ? ": on his next turn" : ": in " + left + " of his turns"), 30, new Color32(255, 140, 104, 255), TextAnchor.MiddleLeft, false, FontStyle.Bold), X + 78, y, Wide - 78, 34); Put(UI.Text(body, "His big attack. Guard takes half the damage off.", 25, UI.Ink, TextAnchor.MiddleLeft), X + 78, y + 32, Wide - 78, 32); y += 82;
            }
            if (u.isHero && u.hero != null)
            {
                Rule(body, X, y, Wide); y += 10; var cfg = Cfg; Put(UI.Text(body, "Skill   <color=#ffd970>" + (u.hero.skill != null ? u.hero.skill.name : "") + "</color>" + (u.cooldown > 0 ? "   ready in " + u.cooldown + (u.cooldown == 1 ? " turn" : " turns") : "   ready"), 27, UI.Ink, TextAnchor.MiddleLeft), X, y, Wide, 38);
                int pct = u.ultCost > 0 ? Mathf.Clamp(Mathf.FloorToInt(u.energy / u.ultCost * 100f), 0, 100) : 0; Put(UI.Text(body, "Ultimate   <color=#ffd970>" + (u.hero.ultimate != null ? u.hero.ultimate.name : "") + "</color>   " + (pct >= 100 ? "ready" : pct + "% charged"), 27, UI.Ink, TextAnchor.MiddleLeft), X, y + 42, Wide, 38);
            }
            UI.Size(UI.Button(m, "Back to the fight", GameRoot.I.CloseModal, BtnStyle.Gold, 32), 460, 100);
        }
        static void Put(Text t, float x, float y, float w, float h) { t.raycastTarget = false; t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; UI.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h)); }
        static void Rule(Transform body, float x, float y, float w) { var r = UI.Image(body, UI.GoldDeep, UI.White, "Rule"); r.raycastTarget = false; UI.Place(r.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, 2)); }
    }
}
