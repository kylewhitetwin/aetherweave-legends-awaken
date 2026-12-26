using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Tactics (Beta) additions (owner, 25 Dec; still a sandbox: no rewards, nothing in the save file):
    /// - Deploy: before the fight, pick up to six heroes from a strip of everyone you own and place them on the gold
    ///   start tiles (tap a hero, then a tile; tapping an occupied tile swaps). The line-up and places are remembered
    ///   in PlayerPrefs (aw.tactics.picks) for the next fight.
    /// - Danger zone: a toggle that shades every tile a foe could reach and hit next enemy phase.
    /// - Path arrow: the route is drawn as you pick a tile (and under the mouse on PC); enemy moves show a red arrow.
    /// - Attack close-up: the camera pushes in on each exchange, with a hit flash (none with Reduce motion).
    /// - Hold for info: press and hold a unit or tile for its full details (and, when idle, the unit's reach).
    /// - End turn asks first when heroes haven't acted; the action menu's Back is "Undo move".
    /// </summary>
    public partial class TacticsScreen
    {
        const string PicksKey = "aw.tactics.picks";

        // ---------- deploy ----------

        bool deploying;
        TUnit deploySel;
        RectTransform deployPanel, deployStrip;
        Text deployCount;
        readonly Dictionary<string, Image> stripRings = new Dictionary<string, Image>();

        /// <summary>The saved line-up: "id:x:y" entries, comma separated.</summary>
        static List<string> SavedPicks(out Dictionary<string, Vector2Int> spots)
        {
            spots = new Dictionary<string, Vector2Int>();
            var ids = new List<string>();
            string raw = PlayerPrefs.GetString(PicksKey, "");
            if (string.IsNullOrEmpty(raw)) return null;
            foreach (var part in raw.Split(','))
            {
                var bits = part.Split(':');
                if (bits.Length == 0 || bits[0].Length == 0 || Game.Owned(bits[0]) == null) continue;
                ids.Add(bits[0]);
                int x, y;
                if (bits.Length >= 3 && int.TryParse(bits[1], out x) && int.TryParse(bits[2], out y)) spots[bits[0]] = new Vector2Int(x, y);
            }
            return ids.Count > 0 ? ids : null;
        }

        void SavePicks()
        {
            var parts = new List<string>();
            foreach (var t in board.Side(true)) if (t.u.hero != null) parts.Add(t.u.hero.id + ":" + t.x + ":" + t.y);
            PlayerPrefs.SetString(PicksKey, string.Join(",", parts.ToArray()));
            PlayerPrefs.Save();
        }

        TacticsBoard MakeBoard(int seed)
        {
            Dictionary<string, Vector2Int> spots;
            var picks = SavedPicks(out spots);
            var b = TacticsBoard.Prototype(seed, picks);
            // put each hero back where he stood last time (start tiles only, two can't share)
            foreach (var t in new List<TUnit>(b.Side(true)))
            {
                Vector2Int p;
                if (t.u.hero != null && spots.TryGetValue(t.u.hero.id, out p) && b.InStartZone(p.x, p.y)) b.Swap(t, p.x, p.y);
            }
            return b;
        }

        void BuildDeployHud()
        {
            deployPanel = UI.Node("Deploy", hud);
            UI.Fill(deployPanel);
            // the strip of heroes along the bottom
            var bar = UI.Image(deployPanel, new Color32(16, 12, 10, 230), null, "Strip").rectTransform;
            UI.Place(bar, new Vector2(0, 0), new Vector2(1, 0), new Vector2(-190, 20), new Vector2(-420, 200));
            bar.pivot = new Vector2(0.5f, 0); bar.anchoredPosition = new Vector2(-190, 20);
            UI.Trim(bar.GetComponent<Image>(), UI.Gold, true);
            var scroll = bar.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true; scroll.vertical = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            var view = UI.Node("View", bar); UI.Fill(view, 14, 14, 14, 14); view.gameObject.AddComponent<RectMask2D>();
            deployStrip = UI.Node("Content", view);
            deployStrip.anchorMin = new Vector2(0, 0); deployStrip.anchorMax = new Vector2(0, 1); deployStrip.pivot = new Vector2(0, 0.5f);
            var hl = deployStrip.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.spacing = 12; hl.childControlWidth = false; hl.childControlHeight = false; hl.childAlignment = TextAnchor.MiddleLeft;
            var fit = deployStrip.gameObject.AddComponent<ContentSizeFitter>(); fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = view; scroll.content = deployStrip;
            var owned = new List<CharacterData>(Game.OwnedCharacters());
            owned.RemoveAll(c => c == null);
            owned.Sort((p, q) => Game.Stats(q.id).Power.CompareTo(Game.Stats(p.id).Power));
            foreach (var c in owned) AddStripCard(c);

            // the count and Start, right of the strip
            deployCount = UI.Text(deployPanel, "", 30, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(deployCount.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-200, 186), new Vector2(360, 50));
            UI.Shadow(deployCount, 2);
            var go = UI.Button(deployPanel, "Start battle", StartBattle, BtnStyle.Gold, 32);
            UI.Place(go.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-200, 90), new Vector2(360, 110));
            RefreshDeploy();
        }

        void AddStripCard(CharacterData c)
        {
            var cell = UI.Node(c.id, deployStrip); cell.sizeDelta = new Vector2(132, 172);
            var ring = UI.Image(cell, new Color(1f, 0.82f, 0.3f, 1f), UI.RoundedSmall, "Ring"); UI.Fill(ring.rectTransform);
            var back = UI.Image(cell, new Color32(36, 28, 24, 255), UI.RoundedSmall, "Back"); UI.Fill(back.rectTransform, 5, 5, 5, 5);
            var face = UI.Image(cell, Color.white, c.GetPortrait(0), "Face"); face.preserveAspect = true; face.raycastTarget = false;
            UI.Fill(face.rectTransform, 9, 40, 9, 9);
            var nm = UI.Text(cell, c.ShortName, 19, Color.white, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Place(nm.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 20), new Vector2(-8, 32)); nm.raycastTarget = false;
            var dot = UI.Image(cell, ElementInfo.Color(c.element), UI.Circle, "Element"); dot.raycastTarget = false;
            UI.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -20), new Vector2(22, 22));
            var btn = back.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => ToggleHero(c));
            stripRings[c.id] = ring;
        }

        TUnit OnBoard(CharacterData c) { foreach (var t in board.Side(true)) if (t.u.hero == c) return t; return null; }

        void ToggleHero(CharacterData c)
        {
            if (!deploying) return;
            var t = OnBoard(c);
            if (t != null)
            {
                int n = 0; foreach (var o in board.Side(true)) n++;
                if (n <= 1) { Toast("Keep at least one hero"); return; }
                Mini m; if (minis.TryGetValue(t, out m)) { Object.Destroy(m.root.gameObject); minis.Remove(t); }
                board.RemoveUnit(t);
                if (deploySel == t) deploySel = null;
                AudioManager.I.Sfx("close");
            }
            else
            {
                var added = board.AddHero(c);
                if (added == null) { Toast("Six heroes at most. Tap one to take him out."); return; }
                AddMini(added);
                AudioManager.I.Sfx("blip");
            }
            RefreshDeploy();
        }

        void RefreshDeploy()
        {
            int n = 0; foreach (var t in board.Side(true)) n++;
            foreach (var kv in stripRings)
            {
                bool on = false; foreach (var t in board.Side(true)) if (t.u.hero != null && t.u.hero.id == kv.Key) on = true;
                kv.Value.color = on ? new Color(1f, 0.82f, 0.3f, 1f) : new Color(0.3f, 0.26f, 0.22f, 1f);
            }
            if (deployCount != null) deployCount.text = n + " / 6 heroes";
            titleText.text = "Deploy  ·  tap a hero, then a gold tile to move him";
            ClearMarks();
            for (int x = 0; x < TacticsBoard.W; x++) for (int y = 0; y < TacticsBoard.H; y++) if (board.InStartZone(x, y)) Mark(x, y, StartTile);
            if (deploySel != null) Mark(deploySel.x, deploySel.y, Gold);
            ShowInfo(deploySel);
        }

        static readonly Color StartTile = new Color(1f, 0.82f, 0.3f, 0.22f);

        void DeployTap(TUnit u, int x, int y)
        {
            if (u != null && u.IsHero) { deploySel = deploySel == u ? null : u; AudioManager.I.Sfx("blip"); RefreshDeploy(); return; }
            if (u != null) { ShowThreat(u); return; }
            if (deploySel != null && x >= 0 && board.InStartZone(x, y))
            {
                board.Swap(deploySel, x, y);
                foreach (var t in board.Side(true)) PlaceMini(t);
                AudioManager.I.Sfx("blip", 0.7f);
                deploySel = null;
                RefreshDeploy();
                return;
            }
            deploySel = null; RefreshDeploy();
        }

        void StartBattle()
        {
            if (!deploying) return;
            SavePicks();
            deploying = false; deploySel = null;
            if (deployPanel != null) Object.Destroy(deployPanel.gameObject);
            endBtn.gameObject.SetActive(true); dangerBtn.gameObject.SetActive(true);
            ClearMarks(); ShowInfo(null);
            mode = Mode.Idle;
            RefreshHud();
            AudioManager.I.Sfx("open");
            GameRoot.I.StartCoroutine(Banner("Player Phase", new Color32(120, 190, 255, 255)));
        }

        // ---------- danger zone ----------

        bool dangerOn;
        Button dangerBtn;
        Renderer[,] danger;

        void BuildDangerMarks(Transform t)
        {
            danger = new Renderer[TacticsBoard.W, TacticsBoard.H];
            var mesh = Meshes.FlatQuad(S * 0.96f);
            var mat = RenderKit.Unlit(null, new Color(1f, 0.22f, 0.16f, 0.24f), 2590);
            for (int x = 0; x < TacticsBoard.W; x++)
                for (int y = 0; y < TacticsBoard.H; y++)
                {
                    var d = Piece("Danger", mesh, mat, t);
                    d.transform.position = TileCentre(x, y) + Vector3.up * (TileTop(x, y) + 0.012f);
                    danger[x, y] = d.GetComponent<MeshRenderer>();
                    d.SetActive(false);
                }
        }

        void RefreshDanger()
        {
            if (danger == null) return;
            HashSet<Vector2Int> zone = dangerOn && !deploying && board.playerPhase ? board.DangerZone() : null;
            for (int x = 0; x < TacticsBoard.W; x++)
                for (int y = 0; y < TacticsBoard.H; y++)
                    danger[x, y].gameObject.SetActive(zone != null && zone.Contains(new Vector2Int(x, y)));
            if (dangerBtn != null) dangerBtn.GetComponentInChildren<Text>().text = dangerOn ? "Danger: on" : "Danger: off";
        }

        void ToggleDanger() { dangerOn = !dangerOn; PlayerPrefs.SetInt("aw.tactics.danger", dangerOn ? 1 : 0); AudioManager.I.Sfx("blip"); RefreshDanger(); }

        // ---------- the path arrow ----------

        Transform arrow;
        Vector2Int arrowTo = new Vector2Int(-1, -1);
        Mesh arrowHead;

        void ShowPath(int fx, int fy, List<Vector2Int> path, Color c)
        {
            ClearPath();
            if (path == null || path.Count == 0) return;
            arrow = new GameObject("PathArrow").transform; arrow.SetParent(world.transform, false);
            var mat = RenderKit.Unlit(null, c, 2620);
            var pts = new List<Vector3> { TileCentre(fx, fy) + Vector3.up * (TileTop(fx, fy) + 0.06f) };
            foreach (var p in path) pts.Add(TileCentre(p.x, p.y) + Vector3.up * (TileTop(p.x, p.y) + 0.06f));
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[i + 1];
                bool last = i + 2 == pts.Count;
                var dir = b - a; dir.y = 0;
                float len = dir.magnitude - (last ? S * 0.32f : 0f);
                if (len <= 0.01f) continue;
                var seg = Piece("Seg", Meshes.FlatQuad(0.26f, len + 0.26f), mat, arrow);
                seg.transform.position = a + dir.normalized * (len * 0.5f) + Vector3.up * Mathf.Max(0f, b.y - a.y) * 0.5f;
                seg.transform.rotation = Quaternion.LookRotation(dir.normalized);
                if (last)
                {
                    var head = Piece("Head", ArrowHead(), mat, arrow);
                    head.transform.position = b - dir.normalized * (S * 0.32f);
                    head.transform.rotation = Quaternion.LookRotation(dir.normalized);
                }
            }
            // a ring on the tile it ends on
            var end = Piece("End", Meshes.Annulus(0.44f, 0.56f, 28, 1f), mat, arrow);
            end.transform.position = pts[pts.Count - 1] + Vector3.up * 0.005f;
        }

        Mesh ArrowHead()
        {
            if (arrowHead != null) return arrowHead;
            arrowHead = new Mesh { name = "ArrowHead" };
            arrowHead.vertices = new[] { new Vector3(-0.36f, 0, 0), new Vector3(0.36f, 0, 0), new Vector3(0, 0, 0.5f) };
            arrowHead.normals = new[] { Vector3.up, Vector3.up, Vector3.up };
            arrowHead.uv = new[] { Vector2.zero, Vector2.right, Vector2.one };
            arrowHead.triangles = new[] { 0, 2, 1, 0, 1, 2 };
            arrowHead.RecalculateBounds();
            return arrowHead;
        }

        void ClearPath() { if (arrow != null) Object.Destroy(arrow.gameObject); arrow = null; arrowTo = new Vector2Int(-1, -1); }

        static readonly Color PathGold = new Color(1f, 0.86f, 0.4f, 0.95f), PathRed = new Color(1f, 0.4f, 0.32f, 0.9f);

        /// <summary>On PC: the route under the mouse while a hero is selected.</summary>
        void HoverPath()
        {
            if (mode != Mode.Selected || sel == null || reach == null || Input.touchCount > 0 || Input.GetMouseButton(0)) return;
            int x, y; TUnit u;
            if (!PickAt(Input.mousePosition, out u, out x, out y)) return;
            var p = new Vector2Int(x, y);
            if (p == arrowTo) return;
            if (x >= 0 && reach.ContainsKey(p) && (u == null || u == sel) && (x != sel.x || y != sel.y)) { ShowPath(sel.x, sel.y, board.PathTo(sel, x, y), PathGold); arrowTo = p; }
            else if (arrow != null) ClearPath();
        }

        // ---------- the attack close-up and hit flash ----------

        bool closeOn;
        Vector3 closeLook;
        Image flashImg;

        void BuildFlash()
        {
            flashImg = UI.Image(hud, new Color(1, 1, 1, 0), null, "HitFlash");
            UI.Fill(flashImg.rectTransform); flashImg.raycastTarget = false;
            flashImg.transform.SetSiblingIndex(0);
        }

        void CloseUp(Mini a, Mini b)
        {
            if (Settings.ReduceMotion || a == null || b == null) return;
            closeOn = true;
            closeLook = (a.root.position + b.root.position) * 0.5f + Vector3.up * 0.6f;
        }

        void HitFlash(bool crit)
        {
            if (Settings.ReduceMotion || flashImg == null) return;
            GameRoot.I.StartCoroutine(FlashOut(crit ? 0.42f : 0.18f));
        }

        IEnumerator FlashOut(float a0)
        {
            float t = 0f;
            if (flashImg != null) flashImg.transform.SetAsLastSibling();   // over a battle scene too
            while (t < 1f && flashImg != null) { t += Time.unscaledDeltaTime / 0.22f; flashImg.color = new Color(1f, 0.96f, 0.88f, a0 * (1f - t)); yield return null; }
            if (flashImg != null) flashImg.color = new Color(1, 1, 1, 0);
        }

        // ---------- hold for info ----------

        bool held;
        RectTransform holdPanel;
        Text holdText;

        void BuildHoldPanel()
        {
            holdPanel = UI.Image(hud, new Color32(16, 12, 10, 240), null, "HoldInfo").rectTransform;
            UI.Place(holdPanel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(980, 380));
            holdPanel.pivot = new Vector2(0.5f, 1); holdPanel.anchoredPosition = new Vector2(0, -110);
            UI.Trim(holdPanel.GetComponent<Image>(), UI.Gold, true);
            holdText = UI.Text(holdPanel, "", 28, Color.white, TextAnchor.UpperLeft, false, FontStyle.Normal);
            UI.Fill(holdText.rectTransform, 30, 24, 30, 24);
            var fit = holdPanel.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var vl = holdPanel.gameObject.AddComponent<VerticalLayoutGroup>(); vl.padding = new RectOffset(30, 30, 24, 24); vl.childControlHeight = true; vl.childControlWidth = true;
            holdPanel.gameObject.SetActive(false);
        }

        void HideHold() { if (holdPanel != null) holdPanel.gameObject.SetActive(false); }

        void HoldAt(Vector2 screen)
        {
            TUnit u; int x, y;
            if (!PickAt(screen, out u, out x, out y)) return;
            Haptics.Tick();
            string text;
            if (u != null)
            {
                text = UnitDetails(u);
                if (mode == Mode.Idle || deploying) { ShowThreat(u); if (deploying) RefreshDeployMarksOver(); }
            }
            else if (x >= 0) text = TileDetails(x, y);
            else return;
            holdText.text = text;
            holdPanel.gameObject.SetActive(true);
        }

        void RefreshDeployMarksOver() { }   // deploy keeps the reach shown until the next tap

        string UnitDetails(TUnit u)
        {
            var b = u.u;
            string el = "<color=#" + ColorUtility.ToHtmlStringRGB(ElementInfo.Color(b.element)) + ">" + ElementInfo.Name(b.element) + "</color>";
            string role = u.IsHero ? ClassInfo.Name(b.cls) : (b.isBoss ? "Boss" : "Monster");
            var s = "<size=36><b>" + b.name + "</b></size>   " + el + "  ·  " + role;
            s += "\nHP <b>" + Mathf.CeilToInt(b.hp) + "</b> / " + Mathf.RoundToInt(b.maxHp) + (b.shield > 0 ? "   +" + Mathf.RoundToInt(b.shield) + " shield" : "");
            s += "\nATK " + Mathf.RoundToInt(b.Stat(StatKind.ATK)) + "    DEF " + Mathf.RoundToInt(b.Stat(StatKind.DEF)) + "    SPD " + Mathf.RoundToInt(b.Stat(StatKind.SPD));
            s += "\nMove " + u.move + " tiles    Range " + (u.maxRange > 1 ? "1-" + u.maxRange : "1 (melee)") + (b.isBoss && !u.IsHero ? "    Holds ground until you come near" : "");
            if (u.IsHero && b.hero != null)
            {
                s += "\nSkill: <b>" + b.hero.skill.name + "</b>  " + (u.skillWait > 0 ? "(ready in " + u.skillWait + ")" : "<color=#7CFF9A>(ready)</color>") + "\n<size=24>" + SkillBlurb(board.SkillOf(u)) + "</size>";
                s += "\nUltimate: <b>" + b.hero.ultimate.name + "</b>  Energy " + Mathf.RoundToInt(b.energy) + " / " + Mathf.RoundToInt(board.cfg.ultimateCost);
            }
            if (u.IsHero && b.hero != null)
            {
                s += "\n<color=#FFD24A>" + ClassInfo.Name(b.cls) + "</color>  <size=24>" + TacticsBoard.ClassPassive(b.cls) + "</size>";
                string cmd = TacticsBoard.CommandName(b.cls);
                if (cmd != null) s += "\n<color=#FFD24A>" + cmd + "</color>" + (u.cmdWait > 0 ? " (ready in " + u.cmdWait + ")" : "") + "  <size=24>" + TacticsBoard.CommandText(b.cls) + "</size>";
            }
            var st = new List<string>();
            if (u.snared) st.Add("Snared: 2 less move");
            if (u.poisonTurns > 0) st.Add("Poisoned (" + u.poisonTurns + ")");
            if (u.protectedBy != null && !u.protectedBy.Down) st.Add("Protected by " + u.protectedBy.Name);
            if (u.canto > 0) st.Add("Can still move " + u.canto);
            if (st.Count > 0) s += "\n<color=#FF8A7A>" + string.Join("  ·  ", st.ToArray()) + "</color>";
            int sup = board.Supports(u, u.x, u.y);
            s += "\n<size=24>" + TacticsBoard.TileName(board.tiles[u.x, u.y]) + (sup > 0 ? "    Supported by " + sup + " (+" + sup * 10 + "% dealt, -" + sup * 10 + "% taken)" : "") +
                 (u.IsHero ? (u.acted ? "    Done this turn" : "    Ready to act") : "") + "</size>";
            return s;
        }

        static string SkillBlurb(SkillType t)
        {
            switch (t)
            {
                case SkillType.Heal: return "Heals an ally (35% max HP), range 1-2.";
                case SkillType.Guard: return "Shields an ally for 25% of max HP.";
                case SkillType.Rally: case SkillType.Inspire: return "+20% ATK to allies within 2 tiles.";
                case SkillType.Hex: case SkillType.Hinder: return "Lowers a foe's DEF by 20%.";
                case SkillType.Venom: case SkillType.Shock: case SkillType.Trick: return "Lowers a foe's ATK by 15%.";
                case SkillType.Blast: return "Also hits foes standing next to the target.";
                case SkillType.Pounce: return "A strike with +1 range.";
                default: return "A strong strike. Skills are never countered.";
            }
        }

        string TileDetails(int x, int y)
        {
            var k = board.tiles[x, y];
            string s = "<size=36><b>" + (k == TTile.Ivy ? "Ivy" : k == TTile.Pool ? "Pool" : k == TTile.Ruin ? "Ruins" : "Floor") + "</b></size>";
            s += "\n" + (k == TTile.Ivy ? "Cover: 20% less damage taken here. Costs 2 move to enter." :
                         k == TTile.Pool ? "Slow to cross: costs 3 move to enter." :
                         k == TTile.Ruin ? "Blocks movement. Ranged attacks can still go over." :
                         "Open ground: costs 1 move.");
            if (deploying && board.InStartZone(x, y)) s += "\n<color=#FFD24A>Start tile: heroes can be placed here.</color>";
            else if (!deploying && board.DangerZone().Contains(new Vector2Int(x, y))) s += "\n<color=#FF8A7A>In the danger zone: a foe could hit this tile next enemy phase.</color>";
            return s;
        }

        // ---------- end turn ----------

        void AskEndTurn()
        {
            if (deploying || !(mode == Mode.Idle || mode == Mode.Selected)) return;
            int waiting = 0; foreach (var t in board.Side(true)) if (!t.acted) waiting++;
            if (waiting == 0) { Deselect(); GameRoot.I.StartCoroutine(EnemyPhase()); return; }
            GameRoot.I.Confirm("End turn?", waiting == 1 ? "One hero hasn't acted yet." : waiting + " heroes haven't acted yet.", "End turn",
                () => { if (mode == Mode.Idle || mode == Mode.Selected) { Deselect(); GameRoot.I.StartCoroutine(EnemyPhase()); } }, "Keep playing");
        }

        void UndoMove()
        {
            if (mode != Mode.Menu || sel == null) return;
            board.UndoMove(sel); PlaceMini(sel); ClearPath();
            AudioManager.I.Sfx("close");
            Select(sel);
        }
    }
}
