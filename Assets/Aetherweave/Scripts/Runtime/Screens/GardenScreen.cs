using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>
    /// Thirsty Garden (Kyle, 1 Jan 2027): the ten gardens, the box of channels you slide, and the lily pond Mazātl crosses. The rules are in
    /// Core/GardenPuzzles, what is done in ThirstyGarden. The pictures (Resources/Hearth/Garden) are stand-ins from Tools/art/garden. Mazātl is
    /// his young self until Act 2 and grown up from then on (GameFigure).
    /// </summary>
    public class GardenScreen : GameScreen
    {
        const string Place = "Mazātl's Herb Garden";
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return HearthSounds.Music(Place); } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place(Place); } }

        static readonly Color Cool = new Color32(92, 186, 236, 255), Warm = new Color32(255, 176, 74, 255), Mud = new Color32(140, 104, 66, 255);
        class Tile { public RectTransform rt; public RawImage water; public Image glow; public int cell; public Vector2 to; public float wait, fill; public int kind; }
        class Bed { public RawImage art; public string dry, wet; public float wait, pop = 1f; public bool on, want; }
        class Leaf { public RectTransform rt; public RawImage art, herb, wake; public Image ring, halo; public int cell, kind; public Pond.Drift drift; public float shown = 1f, herbShown = 1f; public Vector2 to; }
        class Fly { public RectTransform rt, left, right; public Vector2 mid; public float turn, size; }

        int run, number; float W, H, c, ox, oy, speakLeft, poseLeft; bool busy, hinted; RectTransform stage, mazatl, bubble; RawImage art; Text says, title, sub, moves; Image undoGlow, ashore;
        Garden garden; Channels box; Pond pond; readonly List<int> holes = new List<int>(); readonly List<Pond> back = new List<Pond>(); Dictionary<string, int> known; int hintAt = -9;
        readonly List<GameObject> controls = new List<GameObject>(); readonly List<Tile> tiles = new List<Tile>(); readonly List<Bed> beds = new List<Bed>(); readonly List<Leaf> leaves = new List<Leaf>(); readonly List<Fly> flies = new List<Fly>(); int count;

        static Texture2D Art(string n) { return Resources.Load<Texture2D>("Hearth/Garden/" + n); }
        static float Speed(string dial) { return GameLab.By("garden." + dial); }

        public override void OnClose() { run++; box = null; pond = null; }
        public override void Build() { run++; W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f; stage = null; Ladder(); }

        void Clean() { run++; box = null; pond = null; busy = hinted = false; hintAt = -9; holes.Clear(); back.Clear(); controls.Clear(); tiles.Clear(); beds.Clear(); leaves.Clear(); flies.Clear(); known = null; count = 0; mazatl = bubble = null; art = null; undoGlow = ashore = null; moves = null; speakLeft = poseLeft = 0f; if (stage != null) Object.Destroy(stage.gameObject); stage = UI.Fill(UI.Node("Stage", root)); }

        // ---------- pieces ----------

        void Backdrop(float shade)
        {
            Color light; Rect uv; var a = HearthScene.Backdrop(Place, "", HearthPlaces.Time.Day, out light, out uv); float k = Mathf.Max(W / 1920f, H / 1080f);
            if (a != null) { var raw = Raw(stage, a, "Painting"); raw.uvRect = uv; raw.color = light; UI.Place(raw.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f * k, 1080f * k)); }
            var d = UI.Image(stage, new Color(0.08f, 0.06f, 0.02f, shade), UI.White, "Shade"); UI.Fill(d.rectTransform);
        }
        static RawImage Raw(Transform p, Texture t, string name) { var r = UI.Node(name, p).gameObject.AddComponent<RawImage>(); r.texture = t; r.raycastTarget = false; return r; }
        static RectTransform At(RectTransform r, Vector2 at, float w, float h) { return UI.Place(r, Vector2.zero, new Vector2(0.5f, 0.5f), at, new Vector2(w, h)); }
        void Hit(Transform p, Vector2 at, float w, float h, Action tap) { var i = UI.Image(p, new Color(0, 0, 0, 0.001f), UI.White, "Hit"); i.raycastTarget = true; At(i.rectTransform, at, w, h); i.gameObject.AddComponent<CourtPad>().onTap = tap; }
        void Back(string label, Action go) { var b = UI.Button(stage, label, go, BtnStyle.Dark, 30); UI.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100)); }
        Image Plate(Vector2 corner, Vector2 at, Vector2 size) { var i = UI.Image(stage, new Color(0.07f, 0.045f, 0.03f, 0.88f), UI.Pill, "Plate"); UI.Place(i.rectTransform, corner, corner, at, size); return i; }
        static Text Words(Transform p, string s, int size, Color c, bool head, float l, float t, float r, float b) { var x = UI.Text(p, s, size, c, TextAnchor.MiddleCenter, head, FontStyle.Bold); x.raycastTarget = false; UI.Fill(x.rectTransform, l, t, r, b); x.resizeTextForBestFit = true; x.resizeTextMinSize = 20; x.resizeTextMaxSize = size; return x; }

        void Hud(string help, Action undo, Action again, Action ask)
        {
            Back("‹ Back", Ladder); var t = Plate(new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(Mathf.Min(760f, W - 580f), 100)); title = Words(t.transform, "Garden " + (number + 1), 38, UI.Gold, true, 20, 6, 20, 44); sub = Words(t.transform, help, 26, UI.Ink, false, 16, 54, 16, 8);
            moves = Words(Plate(Vector2.one, new Vector2(-36, -16), new Vector2(210, 100)).transform, "", 32, UI.Ink, false, 12, 6, 12, 8); float w = Mathf.Min(270f, Mathf.Max(190f, (W - 940f) * 0.5f - 30f)); string[] names = { "Ask Mazātl", "Start over", "Undo" }; Action[] go = { ask, again, undo };
            for (int i = 0; i < 3; i++)
            {
                if (i == 2) { undoGlow = UI.Image(stage, UI.GoldBright, UI.Soft, "UndoGlow"); UI.Place(undoGlow.rectTransform, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-30f - w * 0.5f, 30f + 2 * 120f + 52f), new Vector2(w * 1.6f, 260)); undoGlow.gameObject.SetActive(false); }
                var b = UI.Button(stage, names[i], go[i], i == 0 ? BtnStyle.Gold : BtnStyle.Dark, 28); controls.Add(b.gameObject); UI.Place((RectTransform)b.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 30 + i * 120), new Vector2(w, 104));
            }
        }

        string who = "rowan";
        void Figure(float x, float y, float size) { who = GameFigure.Of("rowan"); size *= GameFigure.Size(who, "rowan"); mazatl = UI.Node("Mazatl", stage); UI.Place(mazatl, Vector2.zero, new Vector2(0.5f, 0), new Vector2(x, y), new Vector2(10, 10)); var s = UI.Image(mazatl, new Color(0, 0, 0, 0.45f), UI.Soft, "Shadow"); UI.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(size * 0.6f, size * 0.16f)); art = Raw(mazatl, null, "Art"); UI.Place(art.rectTransform, new Vector2(0.5f, 0), new Vector2(0.47f, 0.045f), Vector2.zero, new Vector2(size, size)); Pose("idle", 0f); }
        void Pose(string p, float time) { art.texture = GameFigure.Pose(who, p); poseLeft = time; }
        void Bubble(float x, float y, float w, float h) { var b = UI.Image(stage, UI.Parchment, UI.ParchmentTablet, "Bubble"); UI.BubblePaper(b, h); UI.Trim(b, UI.Sandstone, true); bubble = b.rectTransform; UI.Place(bubble, Vector2.zero, new Vector2(0.5f, 0), new Vector2(x, y), new Vector2(w, h)); says = Words(b.transform, "", 29, UI.DarkText, false, 20, 10, 20, 12); bubble.gameObject.SetActive(false); }
        void Speak(string s, float time) { if (bubble == null) return; bool on = !string.IsNullOrEmpty(s); bubble.gameObject.SetActive(on); if (on) { says.text = s; bubble.SetAsLastSibling(); } speakLeft = time; }
        IEnumerator Wait(float s, int id) { for (float t = 0f; t < s && id == run; t += Mathf.Min(0.05f, Time.unscaledDeltaTime)) yield return null; }
        bool Free { get { return !busy && !GameRoot.I.ModalOpen && !GameRoot.I.OverlayOpen; } }

        // ---------- the ten ----------

        void Ladder()
        {
            Clean(); Backdrop(0.4f); Back(GameLab.On ? "‹ Lab" : "‹ City", () => GameRoot.I.Navigate(ScreenId.HearthMap)); var plate = Plate(new Vector2(0, 1), new Vector2(262, -16), new Vector2(560, 100)); Words(plate.transform, "Thirsty Garden", 38, UI.Gold, true, 20, 6, 20, 42); Words(plate.transform, "Water the beds, then cross the pond.", 25, UI.Mute, false, 16, 56, 16, 8);
            int all = ThirstyGarden.All.Count; float gap = 22f, w = Mathf.Min(310f, (W - 80f - 4f * gap) / 5f), h = Mathf.Min(400f, (H - 170f - gap) * 0.5f), top = -146f - Mathf.Max(0f, (H - 170f - 2f * h - gap) * 0.5f);
            for (int i = 0; i < all; i++)
            {
                int n = i; bool open = ThirstyGarden.Open(i), done = ThirstyGarden.Done(i), wet = ThirstyGarden.Watered(i); var g = ThirstyGarden.All[i]; var card = UI.Image(stage, open && !done ? new Color(0.2f, 0.14f, 0.08f, 0.96f) : new Color(0.11f, 0.08f, 0.055f, 0.94f), UI.Rounded, "Card_" + i); UI.Trim(card, open && !done ? UI.GoldBright : UI.SandstoneDark, true);
                UI.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2((i % 5 - 2) * (w + gap), top - (i / 5) * (h + gap)), new Vector2(w, h));
                var b = g.channels.beds; float s = Mathf.Min((w - 40f) / Mathf.Max(2, b.Count) * 1.05f, h * 0.44f); for (int k = 0; k < b.Count; k++) { var pic = Raw(card.transform, Art(BedName(b[k].kind) + ((done || wet) && b[k].kind != Channels.Cactus ? "_wet" : "")), "Bed"); if (!open) pic.color = new Color(0.35f, 0.3f, 0.27f); UI.Place(pic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((k - (b.Count - 1) * 0.5f) * s * 0.9f, h * 0.17f + (b.Count > 2 && k % 2 == 1 ? -s * 0.3f : 0f)), new Vector2(s, s)); }
                var t = UI.Text(card.transform, "Garden " + (i + 1), 34, open ? UI.Gold : UI.Mute, TextAnchor.MiddleCenter, true, FontStyle.Bold); t.raycastTarget = false; UI.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 74), new Vector2(w - 24f, 48)); t.resizeTextForBestFit = true; t.resizeTextMinSize = 22; t.resizeTextMaxSize = 34;
                var u = UI.Text(card.transform, !open ? "First finish garden " + i + "." : done ? "In bloom" : wet ? "The pond is waiting." : "Thirsty", 26, done ? UI.JadeBright : open ? UI.Ink : UI.Mute, TextAnchor.MiddleCenter, false, FontStyle.Bold); u.raycastTarget = false; UI.Place(u.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(w - 24f, 44)); u.resizeTextForBestFit = true; u.resizeTextMinSize = 20; u.resizeTextMaxSize = 26;
                if (open) UI.Click(card, () => { if (wet) Cross(n); else Dig(n); });
            }
        }
        static string BedName(int kind) { return kind == Channels.Cactus ? "cactus" : kind == 1 ? "bed_warm" : "bed_cool"; }

        // ---------- the channels ----------

        Vector2 Spot(int cell, int w, int h) { return new Vector2(ox + (cell % w + 0.5f) * c, oy + (h - 1 - cell / w + 0.5f) * c); }
        Vector2 Around(Channels.End e) { var p = Spot(box.Beside(e), box.w, box.h); float o = c * 0.98f; return p + (e.side == 0 ? new Vector2(0, o) : e.side == 1 ? new Vector2(o, 0) : e.side == 2 ? new Vector2(0, -o) : new Vector2(-o, 0)); }

        void Dig(int n)
        {
            Clean(); number = n; garden = ThirstyGarden.All[n]; box = garden.channels.Copy(); Backdrop(0.5f); c = Mathf.Min(172f, Mathf.Min((H - 158f) / (box.h + 1.94f), (W - 640f) / (box.w + 1.94f))); float bw = box.w * c, bh = box.h * c; ox = (W - bw) * 0.5f; oy = (H - 128f - bh) * 0.5f;
            known = new Dictionary<string, int>(); var k = garden.channels.Copy(); foreach (int s in garden.slides) { known[k.Now] = s; k.Slide(s); }
            var wood = UI.Image(stage, new Color32(74, 42, 22, 255), UI.White, "Box"); UI.Place(wood.rectTransform, Vector2.zero, Vector2.zero, new Vector2(ox - 12f, oy - 12f), new Vector2(bw + 24f, bh + 24f)); var inner = UI.Image(wood.transform, new Color32(38, 20, 10, 255), UI.White, "Floor"); UI.Fill(inner.rectTransform, 8, 8, 8, 8);
            foreach (var s in box.springs) At(Raw(stage, Art(s.kind == 1 ? "spring_warm" : "spring_cool"), "Spring").rectTransform, Around(s), c * 0.96f, c * 0.96f);
            foreach (var b in box.beds) { var v = new Bed { dry = BedName(b.kind), art = Raw(stage, Art(BedName(b.kind)), "Bed") }; v.wet = v.dry + "_wet"; At(v.art.rectTransform, Around(b), c * 0.96f, c * 0.96f); beds.Add(v); }
            for (int i = 0; i < box.tiles.Length; i++)
            {
                if (box.tiles[i] == Channels.Gap) continue; int mask = box.tiles[i]; var t = new Tile { cell = i, rt = UI.Node("Tile", stage), to = Spot(i, box.w, box.h) }; At(t.rt, t.to, c, c); UI.Fill(Raw(t.rt, Art(box.stuck[i] ? "stone" : "tile"), "Clay").rectTransform, 1, 1, 1, 1);
                if (mask > 0) { UI.Fill(Raw(t.rt, Art("groove_" + mask), "Groove").rectTransform); t.water = Raw(t.rt, Art("water_" + mask), "Water"); t.water.color = Color.clear; UI.Fill(t.water.rectTransform); }
                t.glow = UI.Image(t.rt, UI.GoldBright, UI.Soft, "Glow"); UI.Fill(t.glow.rectTransform, -c * 0.16f, -c * 0.16f, -c * 0.16f, -c * 0.16f); t.glow.gameObject.SetActive(false); var hit = UI.Image(t.rt, new Color(0, 0, 0, 0.001f), UI.White, "Hit"); hit.raycastTarget = true; UI.Fill(hit.rectTransform); hit.gameObject.AddComponent<CourtPad>().onTap = () => Push(t); tiles.Add(t);
            }
            Hud("Slide the tiles. Every bed wants a drink.", Undo, () => Dig(number), Ask); float side = ox - c; bool roomy = side > 300f; Figure(side * 0.5f + 6f, 60f, Mathf.Min(360f, side * 1.05f)); Bubble(Mathf.Max(side * 0.5f + 6f, 150f), 70f + Mathf.Min(360f, side * 1.05f) * 0.93f, Mathf.Clamp(side - 16f, 260f, 400f), roomy ? 150f : 170f); Speak(ThirstyGarden.Hello(n), 7f); Flow(0f); Moves();
        }

        void Moves() { moves.text = pond != null ? (garden.pond.Left - pond.Left) + " of " + garden.pond.Left + (garden.pond.Left == 1 ? " herb" : " herbs") : count == 1 ? "1 move" : count + " moves"; }

        /// <summary>Looks where the water goes now, and lets it run there.</summary>
        void Flow(float after)
        {
            var f = box.Flow(); float per = 0.1f / Speed("water"); bool more = false;
            foreach (var t in tiles) { int k = f.kind[t.cell]; if (t.water == null || k == t.kind) { t.wait = Mathf.Max(0f, t.wait); continue; } if (k > 0) { t.water.color = Tint(k, t.kind == 0 ? 0f : t.fill); t.wait = after + f.far[t.cell] * per; more = true; } else t.wait = 0f; t.kind = k; }
            string say = f.mixed ? ThirstyGarden.Muddy : "";
            for (int i = 0; i < beds.Count; i++) { bool on = box.beds[i].kind == Channels.Cactus ? f.beds[i] != 0 : f.beds[i] == 1 << box.beds[i].kind; if (on != beds[i].want) { beds[i].want = on; beds[i].wait = on ? after + (f.far[box.Beside(box.beds[i])] + 1.5f) * per : 0f; if (on && box.beds[i].kind == Channels.Cactus) say = ThirstyGarden.WetCactus; } else if (!on && f.beds[i] != 0 && !f.mixed && box.beds[i].kind != Channels.Cactus && say == "") say = ThirstyGarden.WrongWater; }
            if (more) AudioManager.I.PlayClip(GardenSounds.Water, 0.4f, Random.Range(0.94f, 1.08f)); if (say != "" && count > 0) Speak(say, 3.5f);
        }
        static Color Tint(int kind, float a) { var t = kind == 1 ? Cool : kind == 2 ? Warm : Mud; t.a = a; return t; }

        void Push(Tile t) { if (!Free || box == null) return; var l = box.Push(t.cell); if (l.Count == 0) { if (box.stuck[t.cell]) { AudioManager.I.PlayClip(CourtSounds.Thud, 0.3f); sub.text = "The grey stones don't move."; } return; } int hole = box.Hole; Shift(l); holes.Add(hole); count += l.Count; Moved(); }
        void Shift(List<int> l) { foreach (int cell in l) { int hole = box.Hole; var t = tiles.Find(a => a.cell == cell); box.Slide(cell); t.cell = hole; t.to = Spot(hole, box.w, box.h); } }
        void Moved()
        {
            AudioManager.I.PlayClip(GardenSounds.Slide, 0.5f, Random.Range(0.92f, 1.1f)); Haptics.Tick(); Hint(-9); sub.text = "Slide the tiles. Every bed wants a drink."; Moves(); Flow(0.14f / Speed("slide")); if (box.Done) { busy = true; GameRoot.I.StartCoroutine(Drunk(run)); }
        }
        void Undo()
        {
            if (!Free) return; if (pond != null) { if (back.Count == 0) return; pond = back[back.Count - 1]; back.RemoveAt(back.Count - 1); Lay(); return; }
            if (box == null || holes.Count == 0) return; int h = holes[holes.Count - 1]; holes.RemoveAt(holes.Count - 1); var l = box.Push(h); Shift(l); count -= l.Count; Moved();
        }
        void Hint(int at) { hintAt = at; foreach (var t in tiles) { bool on = t.cell == at; t.glow.gameObject.SetActive(on); if (on) t.rt.SetAsLastSibling(); } if (undoGlow != null) undoGlow.gameObject.SetActive(at == -3); hinted = at != -9; }

        void Ask()
        {
            if (!Free) return;
            if (pond != null) { int d; if (!known.TryGetValue(pond.Now, out d)) { var w = pond.Solve(40000); if (w == null) { if (pond.Unsure) Speak(ThirstyGarden.Lighter, 3f); else { Speak(ThirstyGarden.NoWay, 4f); Hint(-3); } return; } d = w[0]; } Hint(100 + pond.Landing(d)); Rings(); return; }
            int cell; if (!known.TryGetValue(box.Now, out cell)) { var w = box.Solve(40000); if (w == null) { Speak(ThirstyGarden.TakeBack, 4f); Hint(-3); return; } cell = w[0]; } Hint(cell);
        }

        IEnumerator Drunk(int id)
        {
            yield return Wait(0.3f, id); while (id == run && (tiles.Exists(t => t.kind > 0 && t.fill < 1f) || beds.Exists(b => b.want != b.on))) yield return null; if (id != run) yield break;
            ThirstyGarden.Water(number); Speak(ThirstyGarden.Drinking, 0f); Pose("victory", 0f); sub.text = "The rest of the water runs on into the pond."; AudioManager.I.PlayClip(CourtSounds.Chime, 0.6f); Butterflies(3); yield return Wait(1.4f, id); if (id != run) yield break;
            foreach (var o in controls) Object.Destroy(o); controls.Clear();   // it takes their place, so that it doesn't lie over a bed
            float w = Mathf.Clamp((W - 940f) * 0.5f - 30f, 230f, 400f); var go = UI.Button(stage, "To the pond", () => Cross(number), BtnStyle.Gold, 32); UI.Place((RectTransform)go.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 40), new Vector2(w, 120));
        }

        // ---------- the pond ----------

        void Cross(int n)
        {
            Clean(); number = n; garden = ThirstyGarden.All[n]; pond = garden.pond.Copy(); known = new Dictionary<string, int>(); var k = garden.pond.Copy(); foreach (int s in garden.hops) { known[k.Now] = s; k.Hop(s); }
            var water = Raw(stage, Art("pond"), "Pond"); UI.Fill(water.rectTransform); c = Mathf.Min(174f, Mathf.Min((H - 176f) / pond.h, (W - 620f) / pond.w)); float bw = pond.w * c, bh = pond.h * c; ox = (W - bw) * 0.5f; oy = (H - 128f - bh) * 0.5f;
            for (int s = 0; s < 2; s++)
            {
                float edge = ox - 8f; var bank = Raw(stage, Art("bank"), "Bank"); bank.uvRect = new Rect(s * 0.5f, 0, Mathf.Clamp(edge / (1.6f * H), 0.1f, 0.5f), 1f); UI.Place(bank.rectTransform, new Vector2(s, 0), new Vector2(s, 0), Vector2.zero, new Vector2(edge, H)); var mud = UI.Image(bank.transform, new Color32(104, 68, 38, 255), UI.White, "Mud"); UI.Place(mud.rectTransform, new Vector2(1 - s, 0), new Vector2(1 - s, 0), Vector2.zero, new Vector2(16, H)); var lit = UI.Image(bank.transform, new Color32(122, 150, 70, 255), UI.White, "Grass"); UI.Place(lit.rectTransform, new Vector2(1 - s, 0), new Vector2(1 - s, 0), new Vector2(s == 0 ? -16 : 16, 0), new Vector2(10, H));
                int step = s == 0 ? pond.from : pond.to; for (int y = 0; y < pond.h + 2; y++) { if (y - 1 == step) continue; var r = Raw(stage, Art("reeds"), "Reeds"); At(r.rectTransform, new Vector2(s == 0 ? edge - 54f : W - edge + 54f, oy + (pond.h - y + 0.3f) * c), 150f, 100f); if (y % 2 == 1) r.rectTransform.localScale = new Vector3(-1, 1, 1); }
            }
            ashore = UI.Image(stage, UI.GoldBright, UI.Soft, "Ashore"); At(ashore.rectTransform, Where(Pond.Ashore), c * 2f, c * 1.5f); Hit(stage, Where(Pond.Ashore) + new Vector2(0, c * 0.2f), c, c * 1.2f, () => Go(Pond.Ashore));
            for (int i = 0; i < pond.pads.Length; i++) { var d = pond.Floating(i); if (d == null && pond.pads[i] == 0) continue; leaves.Add(Leafy(i, pond.pads[i], d != null ? pond.drift.IndexOf(d) : -1)); }
            for (int i = 0; i < pond.pads.Length; i++) { int at = i; Hit(stage, Spot(i, pond.w, pond.h), c, c, () => Go(at)); }
            Figure(0, 0, c * 1.32f); Hud("Fetch every herb, then the far bank.", Undo, () => Cross(number), Ask); Bubble(Mathf.Max(ox * 0.5f, 170f), oy + (pond.h - pond.from) * c + c * 0.75f > H - 300f ? oy + (pond.h - pond.from - 1) * c - 190f : oy + (pond.h - pond.from) * c + c * 0.75f, Mathf.Clamp(ox - 20f, 280f, 400f), 150f); Speak(ThirstyGarden.PondHello(n), 7f); Lay();
        }

        Leaf Leafy(int cell, int kind, int drift)
        {
            var l = new Leaf { cell = cell, kind = kind, rt = UI.Node("Leaf", stage), to = Spot(cell, pond.w, pond.h) }; l.drift = drift >= 0 ? pond.drift[drift] : null; At(l.rt, l.to, c * 0.98f, c * 0.98f); l.art = Raw(l.rt, Art(drift >= 0 ? "pad_drift" : kind == 2 ? "pad_big" : "pad"), "Pad"); UI.Fill(l.art.rectTransform); if (drift < 0 && kind != 2) l.art.rectTransform.localEulerAngles = new Vector3(0, 0, (cell * 67) % 360);
            l.ring = UI.Image(l.rt, UI.GoldBright, UI.Ring, "Ring"); UI.Fill(l.ring.rectTransform, -c * 0.02f, -c * 0.02f, -c * 0.02f, -c * 0.02f); l.ring.gameObject.SetActive(false); l.halo = UI.Image(l.rt, UI.GoldBright, UI.Soft, "Halo"); UI.Fill(l.halo.rectTransform, -c * 0.24f, -c * 0.24f, -c * 0.24f, -c * 0.24f); l.halo.transform.SetAsFirstSibling(); l.halo.gameObject.SetActive(false);
            if (drift >= 0) { l.wake = Raw(l.rt, Art("wake"), "Wake"); UI.Place(l.wake.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(c * 0.46f, c * 0.46f)); }
            if (garden.pond.herbs[cell] && drift < 0) { int nth = 0; for (int i = 0; i < cell; i++) if (garden.pond.herbs[i]) nth++; l.herb = Raw(l.rt, Art("herb_" + (1 + nth % 3)), "Herb"); UI.Place(l.herb.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, c * 0.1f), new Vector2(c * 0.6f, c * 0.6f)); }
            return l;
        }

        Vector2 Where(int at) { return at == Pond.Start ? new Vector2(ox - c * 0.62f, oy + (pond.h - 1 - pond.from + 0.5f) * c) : at == Pond.Ashore ? new Vector2(ox + pond.w * c + c * 0.62f, oy + (pond.h - 1 - pond.to + 0.5f) * c) : Spot(at, pond.w, pond.h); }
        Vector2 Feet(int at) { return Where(at) - new Vector2(0, c * 0.2f); }

        /// <summary>Everything where the pond says it is, at once (at the start and after an undo).</summary>
        void Lay()
        {
            for (int i = 0, d = 0; i < leaves.Count; i++) { var l = leaves[i]; if (l.drift != null) { l.drift = pond.drift[DriftOf(d++)]; l.cell = l.drift.cell; l.shown = l.drift.sunk ? 0f : 1f; } else { l.kind = pond.pads[l.cell]; l.shown = l.kind > 0 ? 1f : 0f; if (l.herb != null) l.herbShown = pond.herbs[l.cell] ? 1f : 0f; } l.to = Spot(l.cell, pond.w, pond.h); l.rt.anchoredPosition = l.to; }
            mazatl.anchoredPosition = Feet(pond.at); mazatl.localScale = Vector3.one; Pose("idle", 0f); Hint(-9); Faces(); Rings(); Moves(); Order();
        }
        /// <summary>The leaves were made place by place: which drifting one the nth of them was.</summary>
        int DriftOf(int nth) { var l = new List<int>(); for (int i = 0; i < garden.pond.drift.Count; i++) l.Add(i); l.Sort((a, b) => garden.pond.drift[a].cell - garden.pond.drift[b].cell); return l[nth]; }
        void Faces() { foreach (var l in leaves) { if (l.drift == null) { if (l.kind == 1) l.art.texture = Art("pad"); else if (l.kind == 2) l.art.texture = Art("pad_big"); continue; } int s = l.drift.side; l.wake.rectTransform.localEulerAngles = new Vector3(0, 0, s == 0 ? 90 : s == 1 ? 0 : s == 2 ? -90 : 180); } }
        void Rings() { var to = new List<int>(); if (!busy) for (int d = 0; d < 4; d++) { int a = pond.Landing(d); if (a != Pond.Start) to.Add(a); } foreach (var l in leaves) { bool on = l.shown > 0.5f && to.Contains(l.cell); l.ring.gameObject.SetActive(on); l.halo.gameObject.SetActive(on); l.ring.color = hintAt == 100 + l.cell ? Color.white : UI.GoldBright; } ashore.gameObject.SetActive(to.Contains(Pond.Ashore)); }
        void Order() { mazatl.SetAsLastSibling(); if (bubble != null) bubble.SetAsLastSibling(); }

        void Go(int at) { if (!Free || pond == null) return; for (int d = 0; d < 4; d++) if (pond.Landing(d) == at) { GameRoot.I.StartCoroutine(Leap(d, run)); return; } if (at == Pond.Ashore && pond.Left > 0) sub.text = pond.Left == 1 ? "There's one more herb out there." : "There are " + pond.Left + " more herbs out there."; }

        IEnumerator Leap(int side, int id)
        {
            busy = true; Hint(-9); back.Add(pond.Copy()); int was = pond.at, land = pond.Landing(side); Vector2 a = Feet(was), b = Feet(land); pond.Hop(side); Rings(); var left = leaves.Find(l => l.shown > 0.5f && l.cell == was); var on = leaves.Find(l => l.shown > 0.5f && l.cell == land); if (side == 1 || side == 3) mazatl.localScale = new Vector3(side == 3 ? -1f : 1f, 1f, 1f);
            Pose("victory", 0f); AudioManager.I.PlayClip(GardenSounds.Hop, 0.4f, Random.Range(0.94f, 1.1f)); Haptics.Tick(); float time = (Vector2.Distance(a, b) > c * 1.5f ? 0.42f : 0.3f) / Speed("hop"); if (left != null && left.drift == null) left.kind = pond.pads[was];
            for (float t = 0f; t < time && id == run; t += Time.unscaledDeltaTime) { float k = t / time; mazatl.anchoredPosition = Vector2.Lerp(a, b, k) + new Vector2(0, Mathf.Sin(k * Mathf.PI) * c * 0.5f); if (left != null) left.shown = left.drift != null || left.kind == 0 ? 1f - k : 1f; yield return null; } if (id != run) yield break;
            if (left != null) { if (left.drift != null || left.kind == 0) left.shown = 0f; Faces(); } mazatl.anchoredPosition = b; Pose("idle", 0f);
            if (on != null && on.herb != null && on.herbShown > 0f) { on.herbShown = 0f; AudioManager.I.PlayClip(CourtSounds.Chime, 0.4f, 1.3f); Pose("farm_carry", 0.5f); } Moves(); if (pond.at == Pond.Ashore) { GameRoot.I.StartCoroutine(Landed(id)); yield break; }
            // the brown leaves float on, and he with them
            bool moving = false; foreach (var l in leaves) if (l.drift != null && !l.drift.sunk && l.cell != l.drift.cell) { l.cell = l.drift.cell; l.to = Spot(l.cell, pond.w, pond.h); moving = true; } Faces();
            if (moving) { Vector2 f = mazatl.anchoredPosition, g = Feet(pond.at); float s = 0.26f / Speed("hop"); for (float t = 0f; t < s && id == run; t += Time.unscaledDeltaTime) { mazatl.anchoredPosition = Vector2.Lerp(f, g, t / s); yield return null; } if (id != run) yield break; mazatl.anchoredPosition = g; }
            if (!pond.Stuck) { busy = false; Rings(); yield break; }
            yield return Wait(0.35f, id); if (id != run) yield break; var under = leaves.Find(l => l.shown > 0.5f && l.cell == pond.at); Speak(ThirstyGarden.Splash, 3f); Pose("hurt", 0f); AudioManager.I.PlayClip(GardenSounds.Splash, 0.6f); Haptics.Hit(false); Vector2 m = mazatl.anchoredPosition;
            for (float t = 0f; t < 0.9f && id == run; t += Time.unscaledDeltaTime) { float k = Mathf.Clamp01(t / 0.4f); if (under != null) under.shown = 1f - k; mazatl.anchoredPosition = m - new Vector2(0, c * 0.16f * k); mazatl.localEulerAngles = new Vector3(0, 0, Settings.ReduceMotion ? 0f : Mathf.Sin(t * 26f) * 5f * (1f - t)); yield return null; } if (id != run) yield break;
            mazatl.localEulerAngles = Vector3.zero; pond = garden.pond.Copy(); back.Clear(); busy = false; Lay(); sub.text = "The leaves are back. Another way, perhaps?";
        }

        // ---------- in bloom ----------

        IEnumerator Landed(int id)
        {
            string bond = ThirstyGarden.Finish(number); Pose("victory", 0f); AudioManager.I.PlayClip(CourtSounds.Cheer, 0.35f); yield return Wait(0.9f, id); if (id != run) yield break; int n = number, herbs = garden.pond.Left; var g = garden; Clean(); number = n; garden = g; Backdrop(0.08f); Back("‹ Back", Ladder);
            var l = g.channels.beds; float s = Mathf.Min(230f, (W - 160f) / l.Count); for (int i = 0; i < l.Count; i++) { var p = Raw(stage, Art(BedName(l[i].kind) + (l[i].kind == Channels.Cactus ? "" : "_wet")), "Bed"); float off = i - (l.Count - 1) * 0.5f; At(p.rectTransform, new Vector2(W * 0.5f + off * (s + 30f) + (off < 0 ? -150f : off > 0 ? 150f : l.Count == 1 ? 300f : 0f), 440f - Mathf.Abs(off) * 24f), s, s); }
            Figure(W * 0.5f, 380f, 470f); Pose("victory", 0f); for (int i = 0; i < herbs; i++) At(Raw(stage, Art("herb_" + (1 + i % 3)), "Herb").rectTransform, new Vector2(W * 0.5f + (i - (herbs - 1) * 0.5f) * 84f, 372f), 90f, 90f); Butterflies(9);
            bool last = n == ThirstyGarden.All.Count - 1; Bubble(W * 0.5f + 420f, 790f, 420f, 130f); Speak(last ? ThirstyGarden.Last : ThirstyGarden.Across, 0f);
            var box = UI.Panel(stage); box.raycastTarget = true; UI.Place(box.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(980, 290)); var t = UI.Text(box.transform, "The whole garden is in bloom!", 44, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(880, 60));
            var u = UI.Text(box.transform, bond != "" ? bond : "Garden " + (n + 1) + ", watered and crossed.", 30, UI.Ink, TextAnchor.MiddleCenter); UI.Place(u.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -88), new Vector2(880, 44));
            Choice(box.transform, last ? "Again" : "Next garden", -215f, BtnStyle.Gold, () => Dig(last ? n : n + 1)); Choice(box.transform, "All gardens", 215f, BtnStyle.Dark, Ladder);
        }
        static void Choice(Transform p, string s, float x, BtnStyle style, Action go) { var b = UI.Button(p, s, go, style, 30); UI.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(x, 30), new Vector2(400, 110)); }

        void Butterflies(int n)
        {
            for (int i = 0; i < n; i++)
            {
                var f = new Fly { rt = UI.Node("Butterfly", stage), mid = new Vector2(Random.Range(0.12f, 0.88f) * W, Random.Range(0.45f, 0.85f) * H), turn = Random.value * 6f, size = Random.Range(44f, 72f) }; At(f.rt, f.mid, 10, 10);
                for (int s = 0; s < 2; s++) { var w = Raw(f.rt, Art("wing"), "Wing"); UI.Place(w.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(f.size * 0.75f, f.size)); w.rectTransform.localScale = new Vector3(s == 0 ? 1 : -1, 1, 1); if (i % 3 == 1) w.color = new Color(0.72f, 0.86f, 1f); if (s == 0) f.right = w.rectTransform; else f.left = w.rectTransform; } flies.Add(f);
            }
        }

        // ---------- every frame ----------

        public override void Update()
        {
            if (stage == null) return; float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime), now = Time.unscaledTime; bool still = Settings.ReduceMotion;
            if (speakLeft > 0f) { speakLeft -= dt; if (speakLeft <= 0f && bubble != null) bubble.gameObject.SetActive(false); } if (poseLeft > 0f) { poseLeft -= dt; if (poseLeft <= 0f && art != null) Pose("idle", 0f); }
            if (art != null && !still) art.rectTransform.localScale = new Vector3(1f, 1f + 0.008f * Mathf.Sin(now * 2.2f), 1f); if (hinted && undoGlow != null) { var g = UI.GoldBright; g.a = 0.6f + 0.3f * Mathf.Sin(now * 5f); undoGlow.color = g; }
            if (Free && (Key(0) || Key(1) || Key(2) || Key(3))) { for (int d = 0; d < 4; d++) if (Key(d)) { if (pond != null) { int a = pond.Landing(d); if (a != Pond.Start) Go(a); } else if (box != null) { int cell = Channels.Step(box.Hole, (d + 2) % 4, box.w, box.h); var t = tiles.Find(x => x.cell == cell); if (t != null) Push(t); } break; } }
            float move = c / 0.13f * Speed("slide") * dt;
            foreach (var t in tiles)
            {
                t.rt.anchoredPosition = Vector2.MoveTowards(t.rt.anchoredPosition, t.to, move * Mathf.Max(1f, Vector2.Distance(t.rt.anchoredPosition, t.to) / c)); t.rt.localScale = Vector3.one * (t.glow.gameObject.activeSelf && !still ? 1.05f + 0.05f * Mathf.Sin(now * 5f) : 1f); if (t.glow.gameObject.activeSelf) t.glow.color = new Color(1f, 0.93f, 0.6f, 0.68f + 0.3f * Mathf.Sin(now * 5f)); if (t.water == null) continue;
                if (t.kind > 0) { if (t.wait > 0f) t.wait -= dt; else t.fill = Mathf.MoveTowards(t.fill, 1f, dt * 7f * Speed("water")); } else t.fill = Mathf.MoveTowards(t.fill, 0f, dt * 6f); var k = t.water.color; k.a = t.fill * (still ? 1f : 0.96f + 0.04f * Mathf.Sin(now * 3f + t.cell)); t.water.color = k;
            }
            foreach (var b in beds) { if (b.want != b.on) { if (b.wait > 0f) b.wait -= dt; else { b.on = b.want; b.art.texture = Art(b.on ? b.wet : b.dry); b.pop = b.on ? 1.25f : 0.92f; if (b.on && b.dry != "cactus") AudioManager.I.PlayClip(CourtSounds.Chime, 0.35f, Random.Range(1.1f, 1.4f)); } } b.pop = Mathf.MoveTowards(b.pop, 1f, dt * 1.1f); b.art.rectTransform.localScale = Vector3.one * b.pop; }
            foreach (var l in leaves) { l.rt.anchoredPosition = Vector2.MoveTowards(l.rt.anchoredPosition, l.to, c / 0.26f * Speed("hop") * dt); l.rt.gameObject.SetActive(l.shown > 0.01f); float bob = still ? 1f : 1f + 0.012f * Mathf.Sin(now * 1.7f + l.cell); l.rt.localScale = Vector3.one * (0.6f + 0.4f * l.shown) * bob; l.art.color = new Color(1f, 1f, 1f, l.shown); if (l.wake != null) l.wake.color = new Color(1f, 1f, 1f, 0.9f * l.shown); if (l.herb != null) { l.herb.gameObject.SetActive(l.herbShown > 0f && l.shown > 0.5f); } if (l.ring.gameObject.activeSelf) { var k = l.ring.color; k.a = hintAt == 100 + l.cell ? 0.75f + 0.25f * Mathf.Sin(now * 8f) : 0.8f + 0.2f * Mathf.Sin(now * 3f); l.ring.color = k; k.a *= hintAt == 100 + l.cell ? 1f : 0.55f; l.halo.color = k; } }
            if (ashore != null && ashore.gameObject.activeSelf) { var k = UI.GoldBright; k.a = 0.5f + 0.25f * Mathf.Sin(now * 4f); ashore.color = k; }
            foreach (var f in flies) { float t = now * 0.5f + f.turn; if (!still) f.rt.anchoredPosition = f.mid + new Vector2(Mathf.Sin(t * 1.3f) * 150f + Mathf.Sin(t * 3.1f) * 30f, Mathf.Sin(t * 1.9f) * 80f + Mathf.Sin(t * 5f) * 16f); float flap = still ? 0.9f : 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(now * 7f + f.turn * 9f)); f.right.localScale = new Vector3(flap, 1, 1); f.left.localScale = new Vector3(-flap, 1, 1); f.rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 1.3f + 1.5f) * -18f); }
        }
        static bool Key(int side) { return side == 0 ? Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) : side == 1 ? Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) : side == 2 ? Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) : Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A); }
    }
}
