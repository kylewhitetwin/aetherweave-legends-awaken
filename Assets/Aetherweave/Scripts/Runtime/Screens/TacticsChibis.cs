using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Tactics (Beta), owner 25 Dec: chibis instead of portrait cards, and Fire Emblem-style battle scenes.
    /// - On the board each unit with a chibi set (every hero; monsters with their own or a borrowed set) stands as his
    ///   chibi on the round base, facing where he last walked or struck (flipped to suit the camera). Guard pose when
    ///   selected, hurt when hit, downed when he falls, victory poses when you win. Units without a set keep the card.
    /// - Battle scenes: when an exchange starts, the screen wipes to a side view. The heroes' side is on the left (the
    ///   attacker when heroes fight each other's allies), names and HP bars across the top, the weapon-triangle arrow,
    ///   the duel played out with the chibi poses (wind-up and strike, hurt, counter, downed), skill and Ultimate poses,
    ///   damage numbers and draining bars, then a wipe back to the map. Background: Muse's Resources/Tactics/Duel art
    ///   (duel_back_arches_dusk, duel_floor_stone/ivy/pool, optional duel_front_leaves), else a painted gradient.
    /// - "Scenes: on/off" on the HUD (PlayerPrefs aw.tactics.anim); tap a scene to play it at triple speed.
    /// </summary>
    public partial class TacticsScreen
    {
        const float MapChibiHeight = 1.75f;   // world units: a little taller than the card (1.4)
        static int[] chibiTris;

        // ---------- chibis on the board ----------

        ChibiSet SetFor(TUnit u, out bool mirror, out Color tint)
        {
            mirror = false; tint = Color.white;
            if (u.IsHero) return u.u.hero != null ? ChibiSet.ForHero(u.u.hero) : null;
            return u.u.enemy != null ? ChibiSet.ForEnemy(u.u.enemy, out mirror, out tint) : null;
        }

        /// <summary>Stands the unit as his chibi (hides the card's art, frame and slab; the HP bar moves up). True when attached.</summary>
        bool AttachMapChibi(Mini m)
        {
            bool mirror; Color tint;
            var set = SetFor(m.t, out mirror, out tint);
            if (set == null) return false;
            if (chibiTris == null) chibiTris = ChibiMesh.Triangles();
            int n = (ChibiMesh.Grid + 1) * (ChibiMesh.Grid + 1);
            m.chibi = new ChibiActor(set);
            m.chibi.ranged = m.t.maxRange > 1;
            m.cpx = new Vector2[n]; m.cuv = new Vector2[n]; m.cverts = new Vector3[n];
            m.cTint = tint;
            var go = new GameObject("Chibi"); go.transform.SetParent(m.root, false);
            m.cT = go.transform;
            m.cMesh = new Mesh(); m.cMesh.MarkDynamic();
            m.cMesh.vertices = m.cverts; m.cMesh.uv = m.cuv; m.cMesh.triangles = chibiTris;
            go.AddComponent<MeshFilter>().sharedMesh = m.cMesh;
            var sh = Shader.Find("Aetherweave/ChibiSprite");
            m.cShader = sh != null;
            m.cMat = m.cShader ? new Material(sh) : RenderKit.Unlit(set.tex["idle"], Color.white, 3000);
            m.cMat.mainTexture = set.tex["idle"]; m.cMat.renderQueue = 3000;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = m.cMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the card's own pieces go; its HP bar stays, above the chibi's head
            foreach (Transform c in m.card) if (c.name == "Art" || c.name == "Frame" || c.name == "Slab") c.gameObject.SetActive(false);
            float top = MapChibiHeight * 1.05f;   // card space: the card is scaled by the boss size already, like the chibi
            m.hpBack.transform.localPosition = new Vector3(0, top, -0.04f);
            m.hpFill.transform.localPosition = new Vector3(m.hpFill.transform.localPosition.x, top, -0.05f);
            m.face = m.t.IsHero ? Vector3.forward : Vector3.back;   // heroes start facing north, monsters south
            m.chibi.Play("entrance");
            return true;
        }

        /// <summary>Each frame: act, bend, face the camera, flip toward where he's facing, grey when spent.</summary>
        void UpdateMapChibi(Mini m, float dt, float grey, float hurt)
        {
            var a = m.chibi; var u = m.t;
            a.Low = !u.Down && u.u.HpRatio < 0.3f;
            var c = a.Step(dt);
            var set = a.set;
            if (!set.poses.ContainsKey(c.pose)) return;
            if (m.cMat.mainTexture != set.tex[c.pose]) m.cMat.mainTexture = set.tex[c.pose];
            ChibiMesh.Build(set, c.pose, c, a.HeadLag, m.cpx, m.cuv);
            // which way he should look on screen: his facing against the camera's right
            var right = cam.transform.right; right.y = 0;
            bool wantRight = Vector3.Dot(m.face, right) >= 0f;
            bool flip = !set.FacesLeft != wantRight;   // the whole figure (and his lunges) turned to face that way
            float scale = u.u.isBoss ? 1.25f : 1f;
            float k = MapChibiHeight * scale / set.HeightPx, s = MapChibiHeight * scale / 300f;
            float ox = a.Action == "attack" ? 0f : c.x * s, oy = c.y * s;
            for (int i = 0; i < m.cpx.Length; i++)
            {
                float x = m.cpx[i].x * k + ox;
                m.cverts[i] = new Vector3(flip ? -x : x, -m.cpx[i].y * k + oy, 0f);
            }
            m.cMesh.vertices = m.cverts; m.cMesh.uv = m.cuv; m.cMesh.RecalculateBounds();
            // stand on the base, face the camera, with the lunge and shake of the card
            m.cT.position = m.root.position + Vector3.up * 0.1f + (m.card.position - m.root.position - Vector3.up * 0.1f);
            var to = m.cT.position - cam.transform.position; to.y = 0;
            if (to.sqrMagnitude > 0.001f) m.cT.rotation = Quaternion.LookRotation(to);
            var col = m.cTint * grey; col.a = c.alpha;
            if (hurt > 0f) col = Color.Lerp(col, new Color(1f, 0.4f, 0.35f, col.a), hurt * 0.6f);
            m.cMat.color = col;
            if (m.cShader) { m.cMat.SetColor("_Flash", new Color(c.fcol.r, c.fcol.g, c.fcol.b, c.flash)); m.cMat.SetFloat("_Sat", grey < 1f ? 0.45f : c.sat); }
        }

        void Face(TUnit u, Vector3 dir) { Mini m; dir.y = 0; if (dir.sqrMagnitude > 0.001f && minis.TryGetValue(u, out m)) m.face = dir.normalized; }
        void ChibiPlay(TUnit u, string pose) { Mini m; if (u != null && minis.TryGetValue(u, out m) && m.chibi != null) m.chibi.Play(pose); }
        bool IsChibi(TUnit u) { Mini m; return u != null && minis.TryGetValue(u, out m) && m.chibi != null; }

        // ---------- the battle scene ----------

        bool scenesOn = true;
        Button scenesBtn;
        bool duelFast;

        void ToggleScenes()
        {
            scenesOn = !scenesOn;
            PlayerPrefs.SetInt("aw.tactics.anim", scenesOn ? 1 : 0);
            AudioManager.I.Sfx("blip");
            RefreshScenesBtn();
        }

        void RefreshScenesBtn() { if (scenesBtn != null) scenesBtn.GetComponentInChildren<Text>().text = scenesOn ? "Scenes: on" : "Scenes: off"; }

        /// <summary>Plays an action's events: walks on the map first, then the exchange as a battle scene (when on), then
        /// anything the scene didn't show (other targets of a Blast, units falling) on the map.</summary>
        IEnumerator PlayAction(List<TEvent> evs)
        {
            int first = evs.FindIndex(e => e.kind != TEvent.Kind.Move && e.kind != TEvent.Kind.Phase);
            if (first < 0 || !scenesOn) { yield return Play(evs, null); yield break; }
            yield return Play(evs.GetRange(0, first), null);
            var rest = evs.GetRange(first, evs.Count - first);
            // who acts (the one striking, casting or healing) and who he faces (whoever he hits first, else helps)
            TUnit a = null, d = null;
            foreach (var e in rest) if (e.source != null && (e.kind == TEvent.Kind.Hit || e.kind == TEvent.Kind.Skill || e.kind == TEvent.Kind.Ultimate || e.kind == TEvent.Kind.Heal || e.kind == TEvent.Kind.Shield)) { a = e.source; break; }
            if (a == null) a = rest[0].source;
            foreach (var e in rest) if (e.kind == TEvent.Kind.Hit && e.source == a && e.target != null && e.target != a) { d = e.target; break; }
            if (d == null) foreach (var e in rest) if (e.target != null && e.target != a && (e.kind == TEvent.Kind.Heal || e.kind == TEvent.Kind.Shield || e.kind == TEvent.Kind.Buff)) { d = e.target; break; }
            if (a == null || d == null) { yield return Play(rest, null); yield break; }
            Face(a, MiniPos(d) - MiniPos(a)); Face(d, MiniPos(a) - MiniPos(d));
            yield return Duel(a, d, rest);
            yield return Play(rest, new HashSet<TUnit> { a, d });
        }

        class Side { public TUnit u; public ChibiActor actor; public ChibiGraphic g; public Image card; public RectTransform root; public Image bar; public Text hp; public float shown; public bool left; }

        IEnumerator Duel(TUnit a, TUnit d, List<TEvent> evs)
        {
            duelFast = false;
            // the heroes' side on the left; between two heroes (a heal), the caster on the left
            bool aLeft = a.IsHero || !d.IsHero;
            var overlay = UI.Node("Duel", hud); UI.Fill(overlay);
            overlay.SetAsLastSibling();
            var group = overlay.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f;
            var tapCatch = UI.Image(overlay, new Color(0, 0, 0, 0), null, "Tap"); UI.Fill(tapCatch.rectTransform);
            tapCatch.gameObject.AddComponent<Button>().onClick.AddListener(() => duelFast = true);
            BuildDuelBack(overlay, board.tiles[d.x, d.y]);
            // the start HP of each side, before this action's damage and heals
            var sa = MakeSide(overlay, a, aLeft, evs);
            var sd = MakeSide(overlay, d, !aLeft, evs);
            // the triangle: arrows by the names
            bool weak = evs.Exists(e => e.kind == TEvent.Kind.Hit && e.source == a && e.weak);
            if (weak) TriangleTag(sa.root, true);
            var front = Resources.Load<Sprite>("Tactics/Duel/duel_front_leaves");
            if (front != null) { var fl = UI.Image(overlay, Color.white, front, "Front"); fl.raycastTarget = false; UI.Place(fl.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 300)); fl.rectTransform.pivot = new Vector2(0.5f, 0); fl.rectTransform.anchoredPosition = Vector2.zero; var ff = fl.gameObject.AddComponent<AspectRatioFitter>(); ff.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight; ff.aspectRatio = (float)front.texture.width / front.texture.height; }

            // the wipe in
            AudioManager.I.Sfx("open");
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f) { group.alpha = t; yield return null; }
            group.alpha = 1f;
            yield return DWait(0.35f);
            var sides = new Dictionary<TUnit, Side> { { a, sa }, { d, sd } };
            foreach (var e in evs)
            {
                Side s = e.source != null && sides.ContainsKey(e.source) ? sides[e.source] : null;
                Side t = e.target != null && sides.ContainsKey(e.target) ? sides[e.target] : null;
                switch (e.kind)
                {
                    case TEvent.Kind.Skill:
                    case TEvent.Kind.Ultimate:
                        if (s == null) break;
                        bool ult = e.kind == TEvent.Kind.Ultimate;
                        DPlay(s, ult ? "ultimate" : "skill");
                        DToast(overlay, e.text, ult ? UI.Gold : (Color)new Color32(190, 220, 255, 255));
                        AudioManager.I.Sfx(ult ? "ult" : "skill");
                        if (ult) Haptics.Ultimate();
                        yield return DWait(ult ? 1.2f : 0.8f);
                        break;
                    case TEvent.Kind.Hit:
                    case TEvent.Kind.Counter:
                        if (s == null || t == null) break;
                        if (e.kind == TEvent.Kind.Counter) DToast(overlay, "Counter!", new Color32(255, 200, 140, 255));
                        DPlay(s, "attack");
                        AudioManager.I.Sfx("swing");
                        yield return DWait(s.actor != null ? s.actor.ImpactAt : 0.3f);
                        DPlay(t, "hurt");
                        HitFlash(e.crit);
                        AudioManager.I.Sfx(e.crit ? "crit" : "hit");
                        Haptics.Hit(e.crit);
                        DPop(overlay, t, e.amount + (e.crit ? "!" : ""), e.crit ? UI.Gold : (Color)Color.white, e.crit ? 72 : 60);
                        if (e.weak) DPop(overlay, t, "WEAK", new Color32(124, 255, 154, 255), 34, 70f);
                        yield return DrainTo(t, Mathf.Max(0f, t.shown - e.amount));
                        yield return DWait(0.45f);
                        break;
                    case TEvent.Kind.Heal:
                        if (t == null) break;
                        DPop(overlay, t, "+" + e.amount, UI.Green, 54);
                        AudioManager.I.Sfx("heal");
                        yield return DrainTo(t, Mathf.Min(t.u.u.maxHp, t.shown + e.amount));
                        yield return DWait(0.3f);
                        break;
                    case TEvent.Kind.Shield:
                        if (t == null) break;
                        DPop(overlay, t, "Shield " + e.amount, new Color32(191, 228, 255, 255), 44);
                        AudioManager.I.Sfx("shield");
                        yield return DWait(0.35f);
                        break;
                    case TEvent.Kind.Buff:
                        if (t == null) break;
                        DPop(overlay, t, (e.amount == 0 ? e.text : e.text + (e.amount > 0 ? " up" : " down")), e.amount == 0 ? (Color)new Color32(255, 214, 120, 255) : e.amount > 0 ? (Color)new Color32(126, 224, 160, 255) : (Color)new Color32(255, 140, 120, 255), 38, 40f);
                        yield return DWait(0.25f);
                        break;
                    case TEvent.Kind.Down:
                        if (t == null) break;
                        DPlay(t, "downed");
                        DPop(overlay, t, e.target.IsHero ? "Retreats" : "Defeated", e.target.IsHero ? (Color)new Color32(255, 170, 120, 255) : (Color)UI.Gold, 44, 90f);
                        AudioManager.I.Sfx("death");
                        yield return DWait(1.1f);
                        break;
                }
            }
            yield return DWait(0.5f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f) { group.alpha = 1f - t; yield return null; }
            Object.Destroy(overlay.gameObject);
        }

        IEnumerator DWait(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.unscaledDeltaTime * (duelFast ? 3f : 1f); yield return null; }
        }

        void DPlay(Side s, string pose)
        {
            if (s.actor != null) s.actor.Play(pose);
            if (s.g != null) s.g.speed = duelFast ? 3f : 1f;
            if (s.card != null && pose == "attack") GameRoot.I.StartCoroutine(CardLunge(s));
            if (s.card != null && pose == "downed") GameRoot.I.StartCoroutine(CardFall(s));
        }

        IEnumerator CardLunge(Side s)
        {
            var rt = s.card.rectTransform; var p0 = rt.anchoredPosition; float dir = s.left ? 1f : -1f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f) { if (rt == null) yield break; rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * Mathf.PI) * 160f * dir, 0); yield return null; }
            if (rt != null) rt.anchoredPosition = p0;
        }

        IEnumerator CardFall(Side s)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f) { if (s.card == null) yield break; s.card.color = new Color(1, 1, 1, 1f - t); yield return null; }
        }

        Side MakeSide(RectTransform overlay, TUnit u, bool left, List<TEvent> evs)
        {
            var s = new Side { u = u, left = left };
            // feet a third of the way in from each side, 22% up the screen
            var spot = UI.Node(left ? "Left" : "Right", overlay);
            spot.anchorMin = spot.anchorMax = new Vector2(left ? 0.33f : 0.67f, 0.22f);
            spot.sizeDelta = new Vector2(10, 10);
            bool mirror; Color tint;
            var set = SetFor(u, out mirror, out tint);
            float boss = u.u.isBoss ? 1.2f : 1f;
            if (set != null)
            {
                s.actor = new ChibiActor(set) { ranged = u.maxRange > 1 };
                s.g = ChibiGraphic.Make(spot, s.actor, 470f * boss);
                // face the other side: flip a figure drawn the wrong way
                s.g.mirror = left == set.FacesLeft;   // a figure drawn facing away from the other side is turned round
                s.g.color = tint;
                s.actor.Play("entrance");
            }
            else
            {
                s.card = UI.Image(spot, Color.white, u.u.Art, "Card"); s.card.preserveAspect = true; s.card.raycastTarget = false;
                var rt = s.card.rectTransform; rt.pivot = new Vector2(0.5f, 0); rt.sizeDelta = new Vector2(340, 440) * boss; rt.anchoredPosition = Vector2.zero;
                if (!left) rt.localScale = new Vector3(-1, 1, 1);
            }
            s.root = spot;
            // the name and HP bar along the top
            float startHp = u.u.hp;
            foreach (var e in evs)
            {
                if (e.target != u) continue;
                if (e.kind == TEvent.Kind.Hit || e.kind == TEvent.Kind.Counter) startHp += e.amount;
                if (e.kind == TEvent.Kind.Heal) startHp -= e.amount;
            }
            startHp = Mathf.Clamp(startHp, 0f, u.u.maxHp);
            s.shown = startHp;
            var plate = UI.Image(overlay, new Color32(16, 12, 10, 225), null, "Plate").rectTransform;
            UI.Place(plate, new Vector2(left ? 0f : 1f, 1f), new Vector2(left ? 0f : 1f, 1f), new Vector2(left ? 40f : -40f, -30f), new Vector2(760, 150));
            plate.pivot = new Vector2(left ? 0f : 1f, 1f); plate.anchoredPosition = new Vector2(left ? 40f : -40f, -30f);
            UI.Trim(plate.GetComponent<Image>(), u.IsHero ? UI.Gold : (Color)new Color32(200, 90, 80, 255), true);
            var el = ElementInfo.Color(u.u.element);
            var nm = UI.Text(plate, u.Name + "   <color=#" + ColorUtility.ToHtmlStringRGB(el) + ">" + ElementInfo.Name(u.u.element) + "</color>", 34, Color.white, left ? TextAnchor.UpperLeft : TextAnchor.UpperRight, false, FontStyle.Bold);
            UI.Fill(nm.rectTransform, 24, 16, 24, 70); nm.supportRichText = true; UI.Shadow(nm, 2);
            var back = UI.Image(plate, new Color(0, 0, 0, 0.7f), null, "BarBack");
            UI.Place(back.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 40), new Vector2(-48, 28));
            s.bar = UI.Image(back.rectTransform, u.IsHero ? new Color(0.45f, 0.9f, 0.5f) : new Color(0.95f, 0.35f, 0.3f), null, "Bar");
            var br = s.bar.rectTransform; br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(1, 1); br.offsetMin = new Vector2(3, 3); br.offsetMax = new Vector2(-3, -3);
            br.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            s.hp = UI.Text(plate, "", 26, Color.white, left ? TextAnchor.LowerRight : TextAnchor.LowerLeft, false, FontStyle.Bold);
            UI.Fill(s.hp.rectTransform, 24, 70, 24, 72); UI.Shadow(s.hp, 2);
            SetBar(s);
            return s;
        }

        void SetBar(Side s)
        {
            float k = Mathf.Clamp01(s.shown / Mathf.Max(1f, s.u.u.maxHp));
            s.bar.rectTransform.localScale = new Vector3(Mathf.Max(0.001f, k), 1f, 1f);
            s.hp.text = Mathf.CeilToInt(s.shown) + " / " + Mathf.RoundToInt(s.u.u.maxHp);
        }

        IEnumerator DrainTo(Side s, float to)
        {
            float from = s.shown;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * (duelFast ? 3f : 1f) / 0.45f) { s.shown = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t)); SetBar(s); yield return null; }
            s.shown = to; SetBar(s);
        }

        void TriangleTag(RectTransform spot, bool up)
        {
            var t = UI.Text(spot, up ? "▲ Advantage" : "▼ Disadvantage", 30, up ? (Color)new Color32(124, 255, 154, 255) : (Color)new Color32(255, 138, 122, 255), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            t.rectTransform.sizeDelta = new Vector2(360, 50); t.rectTransform.anchoredPosition = new Vector2(0, 540); UI.Shadow(t, 2); t.raycastTarget = false;
        }

        void DPop(RectTransform overlay, Side s, string text, Color c, int size, float lift = 0f)
        {
            var tx = UI.Text(overlay, text, size, c, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Shadow(tx, 3); tx.raycastTarget = false;
            var rt = tx.rectTransform; rt.anchorMin = rt.anchorMax = s.root.anchorMin; rt.sizeDelta = new Vector2(520, 100);
            rt.anchoredPosition = new Vector2(0, 380f + lift);
            GameRoot.I.StartCoroutine(Float(tx));
        }

        void DToast(RectTransform overlay, string text, Color c)
        {
            if (string.IsNullOrEmpty(text)) return;
            var tx = UI.Text(overlay, text, 46, c, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Shadow(tx, 3); tx.raycastTarget = false;
            UI.Place(tx.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -220), new Vector2(1000, 70));
            GameRoot.I.StartCoroutine(Float(tx));
        }

        /// <summary>Muse's painted backdrop and the floor strip for the defender's tile, else a dusk gradient and stone band.</summary>
        void BuildDuelBack(RectTransform overlay, TTile tile)
        {
            var back = Resources.Load<Sprite>("Tactics/Duel/duel_back_arches_dusk");
            if (back != null)
            {
                var b = UI.Image(overlay, Color.white, back, "Back"); b.raycastTarget = false;
                b.preserveAspect = false; UI.Fill(b.rectTransform);
                var env = b.gameObject.AddComponent<AspectRatioFitter>();   // covers the screen without stretching; the spare width lets it drift
                env.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; env.aspectRatio = (float)back.texture.width / back.texture.height;
                GameRoot.I.StartCoroutine(Drift(b.rectTransform));
            }
            else
            {
                var top = UI.Image(overlay, new Color32(96, 92, 150, 255), null, "Sky"); UI.Fill(top.rectTransform); top.raycastTarget = false;
                var glow = UI.Image(overlay, new Color32(240, 160, 118, 255), UI.Soft, "Glow"); glow.raycastTarget = false;
                UI.Place(glow.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 260), new Vector2(400, 900));
                var hills = UI.Image(overlay, new Color32(110, 76, 96, 255), null, "Hills"); hills.raycastTarget = false;
                UI.Place(hills.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 200), new Vector2(0, 240));
            }
            string fn = tile == TTile.Ivy ? "duel_floor_ivy" : tile == TTile.Pool ? "duel_floor_pool" : "duel_floor_stone";
            var floor = Resources.Load<Sprite>("Tactics/Duel/" + fn);
            if (floor != null)
            {
                var fl = UI.Image(overlay, Color.white, floor, "Floor"); fl.raycastTarget = false;
                UI.Place(fl.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 420));
                fl.rectTransform.pivot = new Vector2(0.5f, 0); fl.rectTransform.anchoredPosition = Vector2.zero;
                var fit = fl.gameObject.AddComponent<AspectRatioFitter>();   // full width, its own height
                fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight; fit.aspectRatio = (float)floor.texture.width / floor.texture.height;
            }
            else
            {
                var col = tile == TTile.Ivy ? new Color32(84, 120, 72, 255) : tile == TTile.Pool ? new Color32(62, 104, 112, 255) : new Color32(176, 150, 128, 255);
                var fl = UI.Image(overlay, col, null, "Floor"); fl.raycastTarget = false;
                UI.Place(fl.rectTransform, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 260));
                fl.rectTransform.pivot = new Vector2(0.5f, 0); fl.rectTransform.anchoredPosition = Vector2.zero;
                var edge = UI.Image(overlay, new Color(0, 0, 0, 0.25f), null, "Edge"); edge.raycastTarget = false;
                UI.Place(edge.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 255), new Vector2(0, 10));
            }
        }

        IEnumerator Drift(RectTransform rt)
        {
            float t = 0f;
            while (rt != null)
            {
                t += Time.unscaledDeltaTime;
                var parent = rt.parent as RectTransform;
                float spare = parent != null ? Mathf.Max(0f, (rt.rect.width - parent.rect.width) * 0.5f - 4f) : 0f;
                rt.anchoredPosition = new Vector2(Mathf.Sin(t * 0.25f) * Mathf.Min(60f, spare), 0);
                yield return null;
            }
        }
    }
}
