using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>Reports when an action disc is pressed and let go (or the finger slides off), for the skill preview.</summary>
    public class ProtoHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action<bool> changed;
        public void OnPointerDown(PointerEventData e) { if (changed != null) changed(true); }
        public void OnPointerUp(PointerEventData e) { if (changed != null) changed(false); }
        public void OnPointerExit(PointerEventData e) { if (changed != null) changed(false); }
    }

    /// <summary>The 3D prototype's panels and helpers: card info, action previews, the turn marker,
    /// card idle life, the pause and settings menu (with the arena picker) and the element sounds.</summary>
    public partial class Battle3DScreen
    {
        /// <summary>Any open panel (pause, info) holds the battle still; the background keeps moving.</summary>
        bool Paused { get { return GameRoot.I != null && GameRoot.I.ModalOpen; } }

        // =====================================================================
        // card info
        // =====================================================================

        void ShowUnitInfo(BattleUnit u)
        {
            if (u == null) return;
            AudioManager.I.Sfx("click");
            var m = GameRoot.I.Modal(1180);
            GameRoot.ModalTitle(m, u.isHero && u.hero != null ? u.hero.displayName : u.name);

            var top = UI.Node("Top", m);
            UI.HLayout(top, 26, 0, TextAnchor.UpperLeft);
            UI.Size(top, -1, 300);
            // the card
            var frame = UI.Image(top, UI.Obsidian, UI.RoundedSmall, "Card");
            UI.Size(frame, 220, 294);
            UI.Trim(frame, u.isHero ? UI.Gold : (Color)new Color32(190, 70, 56, 255));
            var art = UI.Image(frame.transform, u.Tint, u.Art, "Art");
            art.preserveAspect = true;
            UI.Fill(art.rectTransform, 8, 8, 8, 8);
            var el = UI.ElementIcon(frame.transform, u.element, 44);
            UI.Place(el.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(30, -30), new Vector2(44, 44));

            // who they are and their numbers
            var col = UI.Node("Facts", top);
            UI.VLayout(col, 6, 0, TextAnchor.UpperLeft);
            UI.Size(col, 820, 294);
            string who = ElementInfo.Name(u.element) + (u.isHero ? "  ·  " + ClassInfo.Name(u.cls) : u.isBoss ? "  ·  <color=#ff8a78>Boss</color>" : "  ·  Monster");
            InfoLine(col, who, 26, UI.GoldLight);
            var stats = UI.Node("Stats", col);
            UI.HLayout(stats, 18, 0, TextAnchor.MiddleLeft);
            UI.Size(stats, -1, 54);
            Stat(stats, UI.StatHp, "HP", Mathf.CeilToInt(u.hp) + "/" + Mathf.CeilToInt(u.maxHp));
            Stat(stats, UI.StatAtk, "ATK", Mathf.RoundToInt(u.Stat(StatKind.ATK)).ToString());
            Stat(stats, UI.StatDef, "DEF", Mathf.RoundToInt(u.Stat(StatKind.DEF)).ToString());
            Stat(stats, UI.StatSpd, "SPD", Mathf.RoundToInt(u.Stat(StatKind.SPD)).ToString());
            var extra = new List<string>();
            if (u.isHero) extra.Add("Energy " + Mathf.RoundToInt(u.energy) + "/" + Mathf.RoundToInt(u.ultCost) + (u.energy >= u.ultCost ? "  <color=#ffd060>Ultimate ready</color>" : ""));
            if (u.shield > 0) extra.Add("Shield " + Mathf.CeilToInt(u.shield));
            if (extra.Count > 0) InfoLine(col, string.Join("    ", extra.ToArray()), 22, UI.Ink);
            // statuses: buffs, debuffs and conditions
            var st = StatusLines(u);
            InfoLine(col, st.Count > 0 ? "<b>Now:</b>  " + string.Join("  ·  ", st.ToArray()) : "<b>Now:</b>  <color=#cbb99e>no buffs or conditions</color>", 22, UI.Ink, 64);
            if (u.isHero)
                InfoLine(col, "<b>" + ClassInfo.Name(u.cls) + ":</b>  <color=#cbb99e>" + ClassInfo.Passive(u.cls) + "</color>", 20, UI.Ink, 60);
            else if (u.enemy != null && !string.IsNullOrEmpty(u.enemy.description))
                InfoLine(col, "<color=#cbb99e>" + u.enemy.description + "</color>", 20, UI.Ink, 60);

            // what they can do
            var moves = UI.Node("Moves", m);
            UI.VLayout(moves, 8, 0, TextAnchor.UpperLeft);
            UI.FitHeight(moves);
            if (u.isHero && u.hero != null)
            {
                string cd = u.sealLeft > 0 ? "  <color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Amethyst) + ">(sealed, " + u.sealLeft + " turn" + (u.sealLeft == 1 ? "" : "s") + ")</color>" : u.cooldown > 0 ? "  <color=#cbb99e>(ready in " + u.cooldown + " turn" + (u.cooldown == 1 ? "" : "s") + ")</color>" : "  <color=#7be0a0>(ready)</color>";
                Move(moves, "Skill · " + u.hero.skill.name + cd, Cfg.DescribeSkill(u.hero.skill));
                Move(moves, "Ultimate · " + u.hero.ultimate.name, Cfg.DescribeUltimate(u.hero.ultimate));
            }
            else if (u.enemy != null)
            {
                if (u.enemy.trait != MonsterTrait.None) Move(moves, "Trait · " + u.enemy.trait, TraitText(u.enemy.trait));
                if (u.isBoss) Move(moves, "Special · " + u.enemy.SpecialName, "Every " + Cfg.bossSpecialEvery + " turns the boss unleashes its special on your team.");
                Move(moves, "Weak to", WeakTo(u.element));
            }
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Gold), 240, 64);
        }

        static void InfoLine(Transform parent, string s, int size, Color c, float h = 34)
        {
            var t = UI.Text(parent, s, size, c, TextAnchor.MiddleLeft);
            UI.Size(t, -1, h);
        }

        static void Stat(Transform parent, Sprite icon, string label, string value)
        {
            var cell = UI.Node(label, parent);
            UI.HLayout(cell, 6, 0, TextAnchor.MiddleLeft);
            UI.Size(cell, 190, 50);
            if (icon != null) { var i = UI.Image(cell, Color.white, icon, "Icon"); i.preserveAspect = true; UI.Size(i, 44, 44); }
            var t = UI.Text(cell, (icon == null ? label + " " : "") + value, 26, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UI.Size(t, 140, 50);
        }

        static void Move(Transform parent, string title, string body)
        {
            var p = UI.Panel(parent, new Color(0.07f, 0.058f, 0.049f, 0.85f), false);
            UI.Trim(p, UI.SandstoneDark);
            var v = UI.VLayout(p, 4, 0, TextAnchor.UpperLeft); v.padding = new RectOffset(20, 20, 10, 12);
            UI.FitHeight(p);
            var t = UI.Text(p.transform, title, 24, UI.GoldLight, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(t, -1, 34);
            var b = UI.Text(p.transform, body, 21, UI.Ink, TextAnchor.UpperLeft);
            UI.Size(b, -1, Mathf.Max(30, (body.Length / 95 + 1) * 28));
        }

        List<string> StatusLines(BattleUnit u)
        {
            var l = new List<string>();
            foreach (var b in u.buffs)
            {
                if (b.turns > 999) continue;   // shown as Enraged below
                string pct = Mathf.RoundToInt(Mathf.Abs(b.value) * 100) + "%";
                l.Add((b.value >= 0 ? "<color=#7be0a0>" + b.stat + " +" : "<color=#ff8c78>" + b.stat + " −") + pct + "</color> (" + b.turns + "t)");
            }
            if (u.enraged) l.Add("<color=#ff6a4c>Enraged</color>");
            if (u.poisonTurns > 0) l.Add("<color=#8ee07a>Poisoned</color> (" + u.poisonTurns + "t)");
            if (u.paralyzed > 0) l.Add("<color=#ffe066>Paralyzed</color>");
            if (u.sealLeft > 0) l.Add("<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Amethyst) + ">Sealed</color> (" + u.sealLeft + "t)");
            if (u.ultSealed > 0) l.Add("<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Amethyst) + ">Ultimate sealed</color> (" + u.ultSealed + "t)");
            if (u.wardTurns > 0) l.Add("<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.GoldBright) + ">Ward</color> (" + u.wardTurns + "t)");
            if (u.regrowth.Count > 0) l.Add("<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Amethyst) + ">Regrowth</color> (" + u.RegrowTurns + "t)");
            if (u.Burning) l.Add("<color=" + "#" + ColorUtility.ToHtmlStringRGB(UI.Ember) + ">Burning x" + u.burnStacks + "</color> (" + u.burnTurns + "t)");
            if (u.taunt > 0) l.Add("<color=#ffe08a>Taunting</color> (" + u.taunt + "t)");
            if (u.defending) l.Add("<color=#bfe4ff>Defending</color>");
            if (u.counter) l.Add("<color=#ffd060>Counter stance</color>");
            return l;
        }

        static string TraitText(MonsterTrait t)
        {
            switch (t)
            {
                case MonsterTrait.Drain: return "Heals itself from the damage it deals.";
                case MonsterTrait.Harden: return "Sometimes hardens its shell, taking less damage.";
                case MonsterTrait.Sunder: return "Its hits can break your defence.";
                case MonsterTrait.Weaken: return "Its hits can lower your attack.";
                case MonsterTrait.TwinStrike: return "Sometimes strikes twice in one turn.";
                case MonsterTrait.Enrage: return "Below half HP it flies into a rage and hits much harder.";
                case MonsterTrait.Seal: return "Its hits can seal a hero's Skill.";
                case MonsterTrait.Marksman: return "Always aims at your most hurt hero. A taunt still draws its fire.";
                case MonsterTrait.Banner: return "The others hit harder while it stands. Take it down first.";
                case MonsterTrait.Cover: return "The others take less damage while it stands.";
                case MonsterTrait.Mend: return "Heals its hurt allies instead of attacking.";
                case MonsterTrait.Snare: return "Its bite can slow you.";
                case MonsterTrait.Undertow: return "Reaches past your front row and steals energy.";
                case MonsterTrait.Rockslide: return "Can roll through your whole front row.";
                case MonsterTrait.Vengeance: return "The others hit harder once it falls. Leave it for last.";
                case MonsterTrait.Snatch: return "Steals a feather and hides, then runs away. Catch it early.";
                case MonsterTrait.Plumage: return "His feathers soften hits, and every hit knocks one off.";
                case MonsterTrait.StealHeart: return "Steals a heart: that hero is healed half as much until you beat it.";
                case MonsterTrait.Scatter: return "Use attacks that hit several. One target at a time hardly works.";
                case MonsterTrait.Gale: return "Its wind strips shields and boosts. Hit it hard when it lands.";
                case MonsterTrait.Swallow: return "Swallows a hero for a turn. Hurt it and it spits him out sooner.";
                case MonsterTrait.Hoard: return "Stronger for every stolen heart. Beat the scarabs that carry them.";
                case MonsterTrait.Veil: return "The first hit each round misses. Attacks that hit several always find it.";
                case MonsterTrait.Refold: return "Gets up once after it falls. Burn it, or beat it with an Ember hero.";
                case MonsterTrait.Pair: return "Takes half damage while the other lion stands. Beat them together.";
                case MonsterTrait.Orders: return "Forbids one kind of move. Disobey: it hurts, but it cracks the drum.";
                case MonsterTrait.Straight: return "Strikes back if the same hero hits him twice running. When he can't be hurt, guard with everyone.";
                case MonsterTrait.Sneeze: return "His sneeze can stun you for a turn.";
                default: return "";
            }
        }

        static string WeakTo(Element e)
        {
            foreach (Element a in System.Enum.GetValues(typeof(Element)))
                if (ElementInfo.Beats(a, e)) return ElementInfo.Name(a) + " attacks deal extra damage to it.";
            return "No element has an edge on it.";
        }

        // =====================================================================
        // previews: what the chosen action will do
        // =====================================================================

        int holdAction = -1;               // the action disc being held down
        BattleUnit pvUnit, pvTarget; int pvAction = -2; bool pvDirty = true;
        ActionPreview preview;

        /// <summary>Works out the preview when what is shown would change, and lays it over the cards and HP bars.</summary>
        void UpdatePreview(float time)
        {
            var cur = eng != null ? eng.current : null;
            bool show = waiting && !ended && cur != null && cur.isHero && !Paused;
            int act = show ? (holdAction >= 0 ? holdAction : 0) : -1;
            if (show && !eng.CanUse(cur, (ActionKind)act)) act = 0;
            if (pvDirty || cur != pvUnit || act != pvAction || selected != pvTarget)
            {
                pvDirty = false; pvUnit = cur; pvAction = act; pvTarget = selected;
                preview = act >= 0 ? eng.Preview(cur, (ActionKind)act, selected) : null;
                foreach (var kv in views) ApplyPreview(kv.Key, kv.Value);
            }
            // a gentle pulse on everything the action touches
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 6f);
            foreach (var kv in views)
            {
                var v = kv.Value;
                if (v.ghost != null && v.ghost.gameObject.activeSelf) v.ghost.color = new Color(1f, 0.92f, 0.82f, 0.45f + 0.45f * pulse);
                if (v.mark != null && v.mark.gameObject.activeSelf)
                {
                    var c = v.mark.material.color; c.a = 0.45f + 0.4f * pulse; v.mark.material.color = c;
                    v.mark.transform.localScale = Vector3.one * (1f + 0.05f * pulse);
                }
            }
        }

        void ApplyPreview(BattleUnit u, View v)
        {
            bool touched = preview != null && preview.targets.Contains(u) && !u.dead;
            if (v.mark != null)
            {
                v.mark.gameObject.SetActive(touched && (preview.allies || preview.targets.Count > 1 || holdAction >= 0));
                if (touched) v.mark.material.color = preview.allies ? new Color(0.45f, 1f, 0.6f, 0.7f) : new Color(1f, 0.35f, 0.25f, 0.7f);
            }
            int dmg = 0;
            bool hit = touched && !preview.allies && preview.damage.TryGetValue(u, out dmg);
            if (v.ghost != null) v.ghost.gameObject.SetActive(hit);
            if (v.pvText != null) v.pvText.gameObject.SetActive(hit);
            if (!hit) return;
            int hits = preview.randomTargets ? 1 : preview.hits;
            float total = dmg * hits;
            float lost = Mathf.Max(0f, total - u.shield);
            float before = u.HpRatio, after = Mathf.Clamp01((u.hp - lost) / Mathf.Max(1f, u.maxHp));
            var rt = v.ghost.rectTransform;
            rt.anchorMin = new Vector2(after, 0); rt.anchorMax = new Vector2(Mathf.Max(after + 0.01f, before), 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            bool ko = u.hp - lost <= 0;
            string num = "−" + dmg + (preview.hits > 1 ? " ×" + preview.hits + (preview.randomTargets ? "?" : "") : "");
            string tag = ko ? "  <color=#ff6a4c>KO</color>" : "";
            if (preview.weak.Contains(u)) tag += "  <color=#" + ColorUtility.ToHtmlStringRGB(ElementInfo.Color(eng.current.element)) + ">WEAK</color>";
            else if (preview.resisted.Contains(u)) tag += "  <color=#a0a0a0>RESIST</color>";
            v.pvText.text = num + tag;
        }

        void OnHold(int k, bool down)
        {
            if (down) { if (waiting) holdAction = k; }
            else if (holdAction == k) holdAction = -1;
        }

        // =====================================================================
        // the turn marker and the aim line
        // =====================================================================

        Transform turnMarker;
        Renderer turnMarkerR;
        readonly List<Renderer> chevrons = new List<Renderer>();

        void BuildMarkers()
        {
            var ring = UI.GlyphRing != null ? UI.GlyphRing.texture : null;
            var tm = Piece("TurnMarker", Meshes.FlatQuad(3.2f), Unlit(ring != null ? ring : Soft, new Color(1f, 0.85f, 0.4f, 0.9f), 2006), world.transform);
            turnMarker = tm.transform; turnMarkerR = tm.GetComponent<MeshRenderer>();
            tm.SetActive(false);
            for (int i = 0; i < 14; i++)
            {
                var ch = Piece("AimChevron", Meshes.FlatQuad(0.9f, 0.9f), Unlit(ProtoTextures.Chevrons(), new Color(1f, 0.85f, 0.4f, 0.8f), 2006), world.transform);
                ch.SetActive(false);
                chevrons.Add(ch.GetComponent<MeshRenderer>());
            }
        }

        void UpdateMarkers(float time)
        {
            if (turnMarker == null) return;
            var cur = eng != null ? eng.current : null;
            View cv = cur != null && views.ContainsKey(cur) ? views[cur] : null;
            bool on = cv != null && !cur.dead && !ended;
            turnMarker.gameObject.SetActive(on);
            if (on)
            {
                float sc = cur.isBoss ? 1.45f : 1f;
                turnMarker.position = new Vector3(cv.pivot.position.x, 0.07f, cv.pivot.position.z);
                turnMarker.rotation = Quaternion.Euler(0, time * 40f, 0);
                turnMarker.localScale = Vector3.one * sc * (1f + 0.04f * Mathf.Sin(time * 4f));
                turnMarkerR.material.color = cur.isHero ? new Color(1f, 0.85f, 0.4f, 0.9f) : new Color(1f, 0.4f, 0.3f, 0.9f);
            }
            // while choosing, a line of chevrons runs along the floor from the hero to the target
            bool aim = on && waiting && cur.isHero && selected != null && !selected.dead && views.ContainsKey(selected)
                       && (preview == null || !preview.allies) && !(preview != null && preview.targets.Count > 1);
            float len = 0f; Vector3 from = Vector3.zero, dir = Vector3.forward;
            if (aim)
            {
                var a = cv.pivot.position; var b = views[selected].pivot.position;
                a.y = b.y = 0.08f;
                var d = b - a; len = d.magnitude - 2.8f;
                dir = d.normalized; from = a + dir * 1.4f;
            }
            const float gap = 1.05f;
            float phase = Mathf.Repeat(time * 1.3f, gap);
            for (int i = 0; i < chevrons.Count; i++)
            {
                float along = i * gap + phase;
                bool show = aim && along < len;
                if (chevrons[i].gameObject.activeSelf != show) chevrons[i].gameObject.SetActive(show);
                if (!show) continue;
                chevrons[i].transform.position = from + dir * along;
                chevrons[i].transform.rotation = Quaternion.LookRotation(dir);
                float k = along / Mathf.Max(0.1f, len);
                float fade = Mathf.Clamp01(k * 4f) * Mathf.Clamp01((1f - k) * 4f);
                chevrons[i].material.color = new Color(1f, 0.85f, 0.4f, 0.85f * fade);
            }
        }

        // =====================================================================
        // card idle life: a little sway, a glint across the frame, a flicker when nearly beaten
        // =====================================================================

        void AddCardLife(View v, float w, float h)
        {
            var g = Piece("Glint", Meshes.Quad(0.34f, h * 1.05f, 0.5f), Unlit(ProtoTextures.Streak(), new Color(1f, 1f, 0.92f, 0f), 3001), v.card);
            g.transform.localPosition = new Vector3(0, h * 0.5f, -0.14f);
            g.transform.localRotation = Quaternion.Euler(0, 0, -24f);
            v.glint = g.GetComponent<MeshRenderer>();
            v.glintNext = Random.Range(1.5f, 6f);
            // the preview mark on the floor
            var mk = Piece("PreviewMark", Meshes.Annulus(1.25f, 1.55f, 40, 1f), Unlit(null, new Color(1f, 0.35f, 0.25f, 0.7f), 2005), v.pivot);
            mk.transform.localPosition = new Vector3(0, 0.065f, 0);
            v.mark = mk.GetComponent<MeshRenderer>();
            mk.SetActive(false);
            v.cardW = w;
        }

        Quaternion CardSway(View v, float time)
        {
            if (v.unit.dead) return Quaternion.identity;
            return Quaternion.Euler(Mathf.Sin(time * 1.1f + v.bobSeed * 2f) * 1.6f, Mathf.Sin(time * 0.8f + v.bobSeed) * 4f, Mathf.Sin(time * 1.3f + v.bobSeed) * 2.2f);
        }

        void UpdateCardLife(View v, float time, float dt)
        {
            if (v.rimR != null)
            {
                if (v.unit.dead) v.rimR.gameObject.SetActive(false);
                else
                {
                    // animated rarity: 5-star rims shimmer brighter and faster, 4-star breathe, others glow softly
                    float a = v.rarity >= 5 ? 0.3f + 0.16f * Mathf.Sin(time * 3.1f + v.bobSeed) + 0.06f * Mathf.Sin(time * 7.3f)
                            : v.rarity == 4 ? 0.27f + 0.12f * Mathf.Sin(time * 2.2f + v.bobSeed)
                            : 0.24f + 0.1f * Mathf.Sin(time * 1.7f + v.bobSeed);
                    v.rimR.material.color = new Color(v.rimBase.r, v.rimBase.g, v.rimBase.b, a);
                    if (v.rarity >= 5) { float s = 1f + 0.04f * Mathf.Sin(time * 3.1f + v.bobSeed); v.rimR.transform.localScale = new Vector3(s, s, 1f); }
                }
            }
            if (v.glint == null) return;
            if (v.unit.dead) { v.glint.gameObject.SetActive(false); return; }
            v.glintNext -= dt;
            if (v.glintNext <= 0f) { v.glintT = 0f; v.glintNext = v.rarity >= 5 ? Random.Range(1.8f, 3.2f) : v.rarity == 4 ? Random.Range(3f, 5.5f) : Random.Range(4f, 8f); }
            if (v.glintT >= 0f)
            {
                v.glintT += dt / 0.7f;
                float k = Mathf.Clamp01(v.glintT);
                // brighter when the card faces the light
                float face = sunLight != null ? Mathf.Clamp01(0.5f + 0.5f * Vector3.Dot(-v.card.forward, -sunLight.transform.forward)) : 0.7f;
                v.glint.transform.localPosition = new Vector3(Mathf.Lerp(-v.cardW * 0.55f, v.cardW * 0.55f, k), v.glint.transform.localPosition.y, -0.14f);
                v.glint.material.color = new Color(1f, 1f, 0.92f, Mathf.Sin(k * Mathf.PI) * (0.35f + 0.45f * face));
                if (v.glintT >= 1f) { v.glintT = -1f; v.glint.material.color = new Color(1f, 1f, 1f, 0f); }
            }
        }

        static Color LowHpFlicker(BattleUnit u, Color tint, float time)
        {
            if (u.dead || u.HpRatio >= 0.25f) return tint;
            float f = 0.5f + 0.5f * Mathf.Sin(time * 7f);
            if (Mathf.Sin(time * 23f) > 0.93f) f = 1f;   // an occasional sharper flicker
            return Color.Lerp(tint, new Color(1f, 0.45f, 0.4f, tint.a), f * 0.4f);
        }

        // =====================================================================
        // pause and settings
        // =====================================================================

        void ShowPause()
        {
            if (ended) return;
            AudioManager.I.Sfx("click");
            holdAction = -1;
            var m = GameRoot.I.Modal(1400);
            GameRoot.ModalTitle(m, "Paused");
            var cols = UI.Node("Columns", m);
            UI.HLayout(cols, 40, 0, TextAnchor.UpperCenter);
            var left = UI.Node("Left", cols); UI.VLayout(left, 10); UI.Size(left, 620, -1); UI.FitHeight(left);
            var right = UI.Node("Right", cols); UI.VLayout(right, 10); UI.Size(right, 620, -1); UI.FitHeight(right);

            GameRoot.SettingsHeader(left, "Arena");
            var where = UI.Text(left, (map != null ? map.name : ProtoSettings.ArenaName(arena)) + "  ·  " + timeOfDay, 26, UI.Ink, TextAnchor.MiddleLeft);
            UI.Size(where, -1, 44);
            if (!Real) UI.Size(UI.Button(left, "Change arena", ShowArenaPicker, BtnStyle.Gold, 26), 320, 66);   // a real fight keeps its chapter's arena
            GameRoot.SettingsHeader(left, "Battle");
            if (Real)
            {
                var rt = UI.Button(left, "Retreat", () => { GameRoot.I.CloseAllModals(); if (!outcome.StoryOpeningBattle) outcome.AskRetreat(); }, BtnStyle.Dark, 24);
                UI.Size(rt, 260, 62);
                rt.interactable = !outcome.StoryOpeningBattle;
            }
            else
            {
            var stageNote = UI.Text(left, "Fight (changing it starts a new fight)", 20, UI.Mute, TextAnchor.MiddleLeft);
            UI.Size(stageNote, -1, 30);
            Segmented(left, new[] { "Normal fight", "Boss fight" }, ProtoSettings.Stage, 290, k =>
            {
                if (k == ProtoSettings.Stage) return;
                ProtoSettings.Stage = k;
                GameRoot.I.CloseAllModals();
                GameRoot.I.Navigate(ScreenId.Battle3D);
            });
            }
            var speedNote = UI.Text(left, "Battle speed (the ×2 button doubles it again)", 20, UI.Mute, TextAnchor.MiddleLeft);
            UI.Size(speedNote, -1, 30);
            float sp = ProtoSettings.BattleSpeed;
            Segmented(left, new[] { "1×", "1.5×", "2×" }, sp < 1.25f ? 0 : sp < 1.75f ? 1 : 2, 190, k => ProtoSettings.BattleSpeed = k == 0 ? 1f : k == 1 ? 1.5f : 2f);

            GameRoot.SettingsHeader(right, "Camera");
            GameRoot.SliderRow(right, "Turn speed", (ProtoSettings.Sensitivity - 0.5f) / 1.5f, v => ProtoSettings.Sensitivity = 0.5f + v * 1.5f);
            UI.Size(UI.Button(right, "Reset camera", ResetCamera, BtnStyle.Dark, 24), 280, 62);
            GameRoot.SettingsHeader(right, "Graphics");
            var qNote = UI.Text(right, "Auto picks for your phone. Low turns off shadows, reflections and most of the background life.", 20, UI.Mute, TextAnchor.MiddleLeft);
            UI.Size(qNote, -1, 56);
            Segmented(right, new[] { "Auto", "Low", "Med", "High" }, Settings.AutoQuality ? 0 : ProtoSettings.Quality + 1, 145, k =>
            {
                if (k == 0) { if (Settings.AutoQuality) return; Settings.AutoQuality = true; }
                else { if (!Settings.AutoQuality && k - 1 == ProtoSettings.Quality) return; ProtoSettings.Quality = k - 1; }
                RenderKit.CameraFX(cam, ProtoSettings.Quality, false);
                BuildEnvironment();
                GameRoot.I.CloseAllModals(); ShowPause();
            });

            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Quit to Home", () => { GameRoot.I.CloseAllModals(); GameRoot.I.Navigate(ScreenId.Home); }, BtnStyle.Dark), 280, 64);
            UI.Size(UI.Button(row, "Resume", GameRoot.I.CloseModal, BtnStyle.Gold), 240, 64);
        }

        /// <summary>A row of buttons where one is picked (lit gold).</summary>
        static void Segmented(Transform parent, string[] labels, int sel, float w, System.Action<int> pick)
        {
            var row = UI.Node("Choice", parent);
            UI.HLayout(row, 10, 0, TextAnchor.MiddleLeft);
            UI.Size(row, -1, 66);
            var btns = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                btns[i] = UI.Button(row, labels[i], () =>
                {
                    for (int j = 0; j < btns.Length; j++) UI.SetStyle(btns[j], j == k ? BtnStyle.Gold : BtnStyle.Dark);
                    AudioManager.I.Sfx("click");
                    pick(k);
                }, i == sel ? BtnStyle.Gold : BtnStyle.Dark, 22);
                UI.Size(btns[i], w, 62);
            }
        }

        void ShowArenaPicker()
        {
            var maps = ProtoMaps.All;
            var pick = map; int pickTime = ProtoSettings.TimeOverride;
            var m = GameRoot.I.Modal(1660);
            GameRoot.ModalTitle(m, "Change arena");
            // the maps from battle_maps.json, five to a row
            var tiles = new List<Image>();
            var swatches = new List<RectTransform>();
            System.Action redraw = null;
            RectTransform row = null;
            for (int i = 0; i < maps.Count; i++)
            {
                if (i % 5 == 0)
                {
                    row = UI.Node("Maps", m);
                    UI.HLayout(row, 12, 0, TextAnchor.UpperCenter);
                    UI.Size(row, -1, 246);
                }
                var mp = maps[i];
                var tile = UI.Image(row, new Color(0.07f, 0.058f, 0.049f, 0.92f), UI.RoundedSmall, "Map");
                UI.Size(tile, 300, 242);
                tiles.Add(tile);
                var sw = UI.Node("Swatch", tile.transform);
                UI.Place(sw, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(280, 96));
                swatches.Add(sw);
                var nm = UI.Text(tile.transform, mp.name, 22, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Place(nm.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(284, 30));
                nm.resizeTextForBestFit = true; nm.resizeTextMinSize = 14; nm.resizeTextMaxSize = 22;
                string sub = (mp.chapter > 0 ? "Chapter " + mp.chapter + "  ·  " : "") + mp.Time;
                var st = UI.Text(tile.transform, sub, 16, UI.Mute, TextAnchor.MiddleCenter);
                UI.Place(st.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -136), new Vector2(284, 22));
                var bl = UI.Text(tile.transform, string.IsNullOrEmpty(mp.description) ? ProtoSettings.ArenaBlurb(mp.Arena) : mp.description, 16, UI.Ink, TextAnchor.UpperCenter);
                UI.Place(bl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(280, 80));
                UI.Click(tile, () => { pick = mp; AudioManager.I.Sfx("click"); redraw(); }, false);
            }
            var tnote = UI.Text(m, "Time of day", 24, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Size(tnote, -1, 38);
            var trow = UI.Node("Time", m);
            UI.HLayout(trow, 12, 0, TextAnchor.MiddleCenter);
            UI.Size(trow, -1, 64);
            var tb = new Button[4];
            string[] tl = { "Map's own", "Noon", "Dusk", "Night" };
            for (int i = 0; i < 4; i++)
            {
                int k = i - 1;
                tb[i] = UI.Button(trow, tl[i], () => { pickTime = k; AudioManager.I.Sfx("click"); redraw(); }, BtnStyle.Dark, 22);
                UI.Size(tb[i], i == 0 ? 220 : 180, 60);
            }
            redraw = () =>
            {
                for (int i = 0; i < tiles.Count; i++)
                {
                    bool on = maps[i] == pick;
                    UI.Trim(tiles[i], on ? UI.GoldBright : UI.SandstoneDark);
                    tiles[i].color = on ? (Color)new Color32(60, 46, 24, 245) : new Color(0.07f, 0.058f, 0.049f, 0.92f);
                    Swatch(swatches[i], maps[i].Arena, pickTime >= 0 ? (ProtoTime)pickTime : maps[i].Time);
                }
                for (int i = 0; i < 4; i++) UI.SetStyle(tb[i], i - 1 == pickTime ? BtnStyle.Gold : BtnStyle.Dark);
            };
            redraw();
            var brow = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(brow, "Back", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 64);
            UI.Size(UI.Button(brow, "Go there", () =>
            {
                bool boss = ProtoSettings.Stage == 1;
                bool sameFight = map != null && pick.BattleKey(boss) == map.BattleKey(boss);
                ProtoSettings.MapId = pick.id; ProtoSettings.TimeOverride = pickTime;
                GameRoot.I.CloseAllModals();
                if (!sameFight) { GameRoot.I.Navigate(ScreenId.Battle3D); return; }   // other monsters: a new fight
                BuildEnvironment();
                var clip = ProtoMaps.Music(boss ? map.bossMusic : map.music, stage);
                if (clip != null) AudioManager.I.PlayMusicClip(clip); else AudioManager.I.PlayMusic(MusicTrack.Battle);
                RefreshHud();
                Banner(map.name, UI.GoldLight);
            }, BtnStyle.Gold), 260, 64);
        }

        /// <summary>A little painted view of an arena: its sky at that time of day over its ground.</summary>
        static void Swatch(RectTransform holder, ProtoArena a, ProtoTime t)
        {
            UI.Clear(holder);
            var l = LookFor(a, t);
            var sky = UI.Image(holder, Color.white, UI.RoundedSmall, "Sky");
            UI.Fill(sky.rectTransform);
            var g = sky.gameObject.AddComponent<UIGradient>(); g.top = l.zenith; g.bottom = l.horizon;
            var sunDot = UI.Image(holder, l.glow, UI.Circle, "Sun");
            float sy = t == ProtoTime.Noon ? -26f : t == ProtoTime.Dusk ? -70f : -34f;
            UI.Place(sunDot.rectTransform, new Vector2(0.72f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, sy), new Vector2(t == ProtoTime.Dusk ? 34 : 22, t == ProtoTime.Dusk ? 34 : 22));
            Color far, near;
            switch (a)
            {
                case ProtoArena.Desert: far = C(196, 112, 70); near = C(232, 196, 140); break;
                case ProtoArena.Forest: far = C(42, 80, 46); near = C(110, 150, 80); break;
                case ProtoArena.Summit: far = C(236, 238, 246); near = C(186, 168, 150); break;
                case ProtoArena.Jungle: far = C(34, 74, 42); near = C(60, 110, 96); break;
                case ProtoArena.ShatteredArches: far = C(150, 140, 128); near = C(196, 184, 168); break;
                case ProtoArena.SkyIsles: far = C(236, 240, 248); near = C(130, 170, 100); break;
                case ProtoArena.Duskwood: far = C(44, 42, 62); near = C(70, 84, 76); break;
                case ProtoArena.RootHollow: far = C(34, 36, 36); near = C(110, 96, 86); break;
                case ProtoArena.NightLoom: far = C(60, 50, 96); near = C(70, 64, 90); break;
                default: far = C(150, 88, 96); near = C(205, 190, 172); break;
            }
            if (t == ProtoTime.Night) { far = Color.Lerp(far * 0.35f, C(30, 40, 80), 0.35f); near = Color.Lerp(near * 0.4f, C(30, 40, 80), 0.3f); }
            var hills = UI.Image(holder, far, UI.White, "Far");
            UI.Place(hills.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(272, 26));
            var ground = UI.Image(holder, near, UI.White, "Ground");
            UI.Place(ground.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(272, 34));
            if (a == ProtoArena.Jungle || a == ProtoArena.Forest || a == ProtoArena.SunTemple || a == ProtoArena.NightLoom || a == ProtoArena.ShatteredArches || a == ProtoArena.RootHollow)
            {
                // a strip of shine: this arena has reflections
                var shine = UI.Image(holder, new Color(1f, 1f, 1f, 0.28f), UI.White, "Shine");
                UI.Place(shine.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(a == ProtoArena.Forest ? -70 : 0, 10), new Vector2(a == ProtoArena.Forest ? 70 : 200, 6));
            }
        }

        // =====================================================================
        // sound: a hit for each element, a low hum while an Ultimate is ready
        // =====================================================================

        AudioSource hum;
        float humVol;

        void PlayElementHit(Element e, bool big)
        {
            var clip = ProtoSounds.Hit(e);
            if (clip != null) AudioManager.I.PlayClip(clip, big ? 0.9f : 0.65f, Random.Range(0.94f, 1.06f) * (big ? 0.92f : 1f));
        }

        void UpdateHum(float dt)
        {
            var a = AudioManager.I;
            if (a == null || world == null) return;
            int ready = 0;
            if (eng != null && !ended) foreach (var h in eng.heroes) if (!h.dead && h.energy >= h.ultCost) ready++;
            float target = a.SoundOn && ready > 0 ? 0.16f * a.SfxVolume * (1f + 0.25f * (ready - 1)) : 0f;
            if (hum == null)
            {
                if (target <= 0f) return;
                hum = world.AddComponent<AudioSource>();
                hum.clip = ProtoSounds.Hum();
                hum.loop = true; hum.playOnAwake = false; hum.volume = 0f;
                hum.Play();
            }
            humVol = Mathf.MoveTowards(humVol, target, dt * 0.4f);
            hum.volume = humVol;
            hum.pitch = 1f + 0.06f * Mathf.Max(0, ready - 1);
        }

        void StopHum()
        {
            if (hum != null) { hum.Stop(); hum = null; }
        }
    }

    /// <summary>Sounds made from code for the prototype: one impact per element and a looping hum.</summary>
    public static partial class ProtoSounds
    {
        const int Rate = 22050;
        [AutoStaticsCleanup] static readonly Dictionary<Element, AudioClip> hits = new Dictionary<Element, AudioClip>();
        [AutoStaticsCleanup] static AudioClip hum;

        public static AudioClip Hit(Element e)
        {
            AudioClip c;
            if (hits.TryGetValue(e, out c) && c != null) return c;
            var data = Render(e);
            c = AudioClip.Create("hit_" + e, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            hits[e] = c;
            return c;
        }

        static float[] Render(Element e)
        {
            var rng = new System.Random((int)e * 97 + 13);
            float len = e == Element.Tide ? 0.45f : e == Element.Arcane ? 0.5f : 0.35f;
            int n = (int)(Rate * len);
            var d = new float[n];
            float lp = 0f, hpPrev = 0f, hpOut = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                float thump = Mathf.Sin(2f * Mathf.PI * (60f + 60f * Mathf.Exp(-t * 30f)) * t) * Mathf.Exp(-t * 18f);
                float s = 0f;
                switch (e)
                {
                    case Element.Ember:
                        // a burst of fire with crackles
                        lp += (noise - lp) * 0.35f;
                        s = lp * Mathf.Exp(-t * 9f) * 0.8f + thump * 0.6f;
                        if (rng.NextDouble() < 0.004) s += (float)(rng.NextDouble() - 0.5) * 1.4f * Mathf.Exp(-t * 4f);
                        break;
                    case Element.Tide:
                        // a splash: noise whose brightness falls away, and a bubble
                        lp += (noise - lp) * Mathf.Lerp(0.6f, 0.05f, Mathf.Clamp01(t * 3f));
                        s = lp * Mathf.Exp(-t * 6f) * 0.9f + thump * 0.4f
                            + Mathf.Sin(2f * Mathf.PI * (500f + 900f * t) * t) * Mathf.Exp(-Mathf.Abs(t - 0.12f) * 40f) * 0.35f;
                        break;
                    case Element.Verdant:
                        // a woody knock and a rustle of leaves
                        hpOut = 0.7f * (hpOut + noise - hpPrev); hpPrev = noise;
                        s = (Mathf.Sin(2f * Mathf.PI * 210f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 430f * t)) * Mathf.Exp(-t * 28f) * 0.7f
                            + hpOut * Mathf.Exp(-t * 10f) * 0.35f + thump * 0.4f;
                        break;
                    case Element.Solar:
                        // a bright chime over a thump
                        s = (Mathf.Sin(2f * Mathf.PI * 880f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1320f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * 1760f * t)) * Mathf.Exp(-t * 9f) * 0.35f
                            + thump * 0.6f;
                        break;
                    default:
                        // arcane: a shimmering bell
                        float mod = Mathf.Sin(2f * Mathf.PI * 780f * t) * 3f * Mathf.Exp(-t * 5f);
                        s = Mathf.Sin(2f * Mathf.PI * 520f * t + mod) * Mathf.Exp(-t * 6f) * 0.45f + thump * 0.4f;
                        break;
                }
                float attack = Mathf.Clamp01(t / 0.004f);
                d[i] = Mathf.Clamp(s * attack, -1f, 1f) * 0.8f;
            }
            return d;
        }

        /// <summary>A low drone that loops without a seam (every partial fits the loop exactly).</summary>
        public static AudioClip Hum()
        {
            if (hum != null) return hum;
            int n = Rate * 2;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float beat = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                d[i] = (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.3f
                        + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.15f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.05f * (1f - beat)) * beat * 0.7f;
            }
            hum = AudioClip.Create("ultimate_hum", n, 1, Rate, false);
            hum.SetData(d, 0);
            return hum;
        }
    }
}
