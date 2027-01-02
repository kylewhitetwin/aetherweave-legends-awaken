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
    /// Nilo's Mural (Kyle, 1 Jan 2027): the wall of six pictures, and the one you paint, patch by patch, with Nilo beside you. The rules are
    /// NilosMural's and MuralPaint's. The pictures, pots and Maya numbers (Resources/Hearth/Mural) are stand-ins from Tools/art/mural.
    /// </summary>
    public class MuralScreen : GameScreen
    {
        const string Place = "The Dawn Mural"; const int Wide = NilosMural.Wide, High = NilosMural.High;
        public override bool ShowTopBar { get { return false; } }
        public override AudioClip MusicClip { get { return HearthSounds.Music(Place); } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place(Place); } }

        int run; float W, H, scale; RectTransform stage, board, potRow, bubble, nilo; RawImage niloArt; Text says, title, sub, count; float speakLeft, poseLeft, wrongLeft; int asides;
        NilosMural.Picture picture; NilosMural.Sheet sheet; MuralPaint paint; bool[] painted; int chosen = -1; bool finishing, dirty, unsaved, lab;
        Color32[] line, art, view; Texture2D wall; readonly List<Texture2D> made = new List<Texture2D>(); readonly List<Coat> flows = new List<Coat>();
        /// <summary>Paint on its way through a patch: first dark and wet, then lighter, then dry (k: of 256).</summary>
        class Coat { public MuralPaint.Flow flow; public int k; }
        class Drip { public RawImage art; public float age, length; public Color colour; }
        Fx air, front; RectTransform drips, brush; RawImage hair; readonly List<Drip> runs = new List<Drip>(); Vector2 finger, moving; bool held; float heldLeft, lastUp, mote, hop;
        RawImage[] numbers; class Pot { public RectTransform rt; public Image glow, tick; public CanvasGroup all; public RawImage number, paint; public float w, shake; public Color colour; } readonly List<Pot> pots = new List<Pot>(); int wrong = -1; Vector2 last;

        static Texture2D Art(string n) { return Resources.Load<Texture2D>("Hearth/Mural/" + n); }

        /// <summary>A picture out of its file, readable. Whoever asks for it destroys it.</summary>
        public static Texture2D Load(string name, bool smooth = false)
        {
            var file = Resources.Load<TextAsset>("Hearth/Mural/" + name); if (file == null) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGB24, smooth); bool ok = t.LoadImage(file.bytes); Resources.UnloadAsset(file); t.wrapMode = TextureWrapMode.Clamp; if (ok) return t; Object.Destroy(t); return null;
        }
        static Color32[] Pixels(string name) { var t = Load(name); if (t == null) return null; var p = t.GetPixels32(); Object.Destroy(t); return p; }
        static byte[] Map(Color32[] p) { var b = new byte[p.Length]; for (int i = 0; i < b.Length; i++) b[i] = p[i].r; return b; }
        static NilosMural.Sheet Sheet(string id) { var t = Resources.Load<TextAsset>("Hearth/Mural/" + id); return t == null ? null : NilosMural.Read(t.text); }

        public override void OnClose() { Leave(); }
        public override void Build() { run++; lab = GameLab.On; W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f; stage = null; Wall(); }

        void Leave() { run++; if (unsaved && picture != null && lab == GameLab.On) NilosMural.Keep(picture.id, painted); unsaved = false; picture = null; flows.Clear(); foreach (var t in made) if (t != null) Object.Destroy(t); made.Clear(); wall = null; line = art = view = null; paint = null; }
        void Clean() { Leave(); pots.Clear(); numbers = null; board = potRow = bubble = nilo = drips = brush = null; hair = null; air = front = null; runs.Clear(); held = false; heldLeft = hop = 0f; chosen = wrong = -1; finishing = false; if (stage != null) Object.Destroy(stage.gameObject); stage = UI.Fill(UI.Node("Stage", root)); }

        void Backdrop(float shade)
        {
            Color light; Rect uv; var a = HearthScene.Backdrop(Place, "", HearthPlaces.Time.Day, out light, out uv); float k = Mathf.Max(W / 1920f, H / 1080f);   // he only paints by daylight
            if (a != null) { var raw = UI.Node("Painting", stage).gameObject.AddComponent<RawImage>(); raw.texture = a; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false; UI.Place(raw.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f * k, 1080f * k)); }
            var d = UI.Image(stage, new Color(0.11f, 0.06f, 0.03f, shade), UI.White, "Shade"); d.raycastTarget = false; UI.Fill(d.rectTransform);
        }
        void Back(string label, Action go) { var b = UI.Button(stage, label, go, BtnStyle.Dark, 30); UI.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100)); }
        Image Plate(Vector2 corner, Vector2 at, Vector2 size) { var i = UI.Image(stage, new Color(0.07f, 0.045f, 0.03f, 0.88f), UI.Pill, "Plate"); i.raycastTarget = false; UI.Place(i.rectTransform, corner, corner, at, size); return i; }
        static Text Words(Transform p, string s, int size, Color c, bool head, float l, float t, float r, float b) { var x = UI.Text(p, s, size, c, TextAnchor.MiddleCenter, head, FontStyle.Bold); x.raycastTarget = false; UI.Fill(x.rectTransform, l, t, r, b); x.resizeTextForBestFit = true; x.resizeTextMinSize = 20; x.resizeTextMaxSize = size; return x; }

        /// <summary>A beam, as Thirsty Garden's box has.</summary>
        static RawImage Wood(Transform p, float length, float thick, float from) { var t = Resources.Load<Texture2D>("Hearth/Garden/wood"); if (t != null) t.wrapMode = TextureWrapMode.Repeat; var r = UI.Node("Beam", p).gameObject.AddComponent<RawImage>(); r.texture = t; r.raycastTarget = false; r.uvRect = new Rect(from, 0, length / Mathf.Max(60f, thick * 16f), 1f); return r; }
        /// <summary>Where a place of a piece is, from the stage's bottom left.</summary>
        Vector2 On(RectTransform r, Vector2 local) { Vector2 p = stage.InverseTransformPoint(r.TransformPoint(local)); return p - new Vector2(stage.rect.xMin, stage.rect.yMin); }

        /// <summary>A painted panel in a wooden frame.</summary>
        static RawImage Framed(Transform p, Texture t, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size, float rim)
        {
            var all = size + new Vector2(rim * 2f, rim * 2f); var wood = UI.Image(p, new Color32(52, 28, 14, 255), UI.White, "Frame"); wood.raycastTarget = false; UI.Place(wood.rectTransform, anchor, pivot, at, all); var dark = UI.Image(wood.transform, new Color(0f, 0f, 0f, 0.55f), UI.Soft, "Shadow"); dark.raycastTarget = false; UI.Fill(dark.rectTransform, -70f, -50f, -70f, -90f); var over = UI.Image(wood.transform, new Color32(52, 28, 14, 255), UI.White, "Back"); over.raycastTarget = false; UI.Fill(over.rectTransform);
            for (int i = 0; i < 4; i++) { bool lying = i < 2; float len = lying ? all.x : all.y - 2f * rim; var b = Wood(wood.transform, len, rim, i * 0.23f); b.color = i == 1 || i == 3 ? new Color(0.8f, 0.78f, 0.78f) : Color.white; UI.Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), lying ? new Vector2(0, (i == 0 ? 1f : -1f) * (all.y - rim) * 0.5f) : new Vector2((i == 2 ? -1f : 1f) * (all.x - rim) * 0.5f, 0), new Vector2(len, rim)); if (!lying) b.rectTransform.localEulerAngles = new Vector3(0, 0, 90f); }
            var raw = UI.Node("Picture", wood.transform).gameObject.AddComponent<RawImage>(); raw.texture = t; raw.raycastTarget = false; UI.Fill(raw.rectTransform, rim, rim, rim, rim); return raw;
        }

        // ---------- the wall of six ----------

        void Wall()
        {
            Clean(); Backdrop(0.5f); Back(GameLab.On ? "‹ Lab" : "‹ City", () => GameRoot.I.Navigate(ScreenId.HearthMap)); var plate = Plate(new Vector2(0, 1), new Vector2(262, -16), new Vector2(560, 100)); Words(plate.transform, "Nilo's Mural", 38, UI.Gold, true, 20, 6, 20, 42); Words(plate.transform, "What shall we paint?", 25, UI.Mute, false, 16, 56, 16, 8);
            var l = NilosMural.All; float gap = 34f, w = Mathf.Min(500f, Mathf.Min((W - 80f - 2f * gap) / 3f, (H - 348f) * 0.8f)), h = w * 0.625f, cell = h + 84f, top = -138f - Mathf.Max(0f, (H - 150f - 2f * cell) * 0.5f);
            for (int i = 0; i < l.Count; i++)
            {
                var p = l[i]; bool open = NilosMural.Open(p.id), done = NilosMural.Done(p.id); var at = new Vector2((i % 3 - 1) * (w + gap), top - (i / 3) * cell);
                var card = UI.Image(stage, new Color(0, 0, 0, 0.001f), UI.White, "Card_" + p.id); UI.Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), at, new Vector2(w, h + 62f));
                var pic = Framed(card.transform, Small(p.id, done), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(w - 32f, h - 32f), 16f); if (!open) pic.color = new Color(0.42f, 0.37f, 0.33f);
                var name = UI.Image(card.transform, new Color(0.07f, 0.045f, 0.03f, 0.92f), UI.Pill, "Name"); name.raycastTarget = false; UI.Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(w - 30f, 58));
                Words(name.transform, open ? p.title + (done ? "" : NilosMural.Started(p.id) ? "  (begun)" : "") : "First finish " + l[i - 1].title + ".", 28, !open ? UI.Mute : done ? UI.Gold : UI.Ink, false, 14, 3, 14, 5);
                if (open) UI.Click(card, () => Open(p));
            }
        }

        /// <summary>A small picture of the wall as you left it.</summary>
        Texture2D Small(string id, bool done)
        {
            var t = Load(id + (done ? "_small_art" : "_small"), true); if (t != null) made.Add(t); if (t == null || done || !NilosMural.Started(id)) return t;
            var s = Sheet(id); var a = Pixels(id + "_small_art"); var m = Pixels(id + "_small_map"); var v = t.GetPixels32(); if (s == null || a == null || m == null || m.Length != v.Length || a.Length != v.Length) return t;
            var have = NilosMural.Painted(id, s.patches.Count); for (int i = 0; i < v.Length; i++) { int q = m[i].r - 1; if (q >= 0 && q < have.Length && have[q]) v[i] = a[i]; } t.SetPixels32(v); t.Apply(); return t;
        }

        // ---------- at work ----------

        void Open(NilosMural.Picture p)
        {
            bool done = NilosMural.Done(p.id); Clean(); picture = p; sheet = Sheet(p.id); art = Pixels(p.id + "_art"); line = Pixels(p.id + "_line"); var m = Pixels(p.id + "_map"); if (sheet == null || art == null || line == null || m == null) { Wall(); return; }
            paint = new MuralPaint(Map(m), Wide, High, sheet.patches.Count); painted = NilosMural.Painted(p.id, sheet.patches.Count); view = new Color32[art.Length];
            Backdrop(0.58f); Back("‹ Back", Wall); bool wide = W >= 1700f; float side = wide ? 300f : 200f, bottom = 168f, h = Mathf.Min(H - 136f - bottom, (W - 2f * side) * 0.625f); scale = h / High;
            var raw = Framed(stage, null, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -128f - Mathf.Max(0f, (H - 136f - bottom - h) * 0.5f)), new Vector2(Wide * scale, h), 14f); board = raw.rectTransform;
            wall = new Texture2D(Wide, High, TextureFormat.RGBA32, false); wall.wrapMode = TextureWrapMode.Clamp; made.Add(wall); raw.texture = wall; raw.raycastTarget = true; for (int i = 0; i < sheet.patches.Count; i++) Colour(i); wall.SetPixels32(view); wall.Apply(false);
            var pad = raw.gameObject.AddComponent<WaterPad>(); pad.down = a => Touch(a, true); pad.drag = a => Touch(a, false); pad.up = a => { held = false; Keep(); };
            var t = Plate(new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(Mathf.Min(760f, W - 2f * 290f), 100)); title = Words(t.transform, p.title, 38, UI.Gold, true, 20, 6, 20, 44); sub = Words(t.transform, "", 26, UI.Ink, false, 16, 54, 16, 8);
            var c = Plate(Vector2.one, new Vector2(-36, -16), new Vector2(210, 100)); count = Words(c.transform, "", 34, UI.Ink, false, 14, 6, 14, 8);
            // Nilo, on the end of his scaffold
            float size = wide ? 350f : 260f, nx = Mathf.Min(side * 0.5f, (W - Wide * scale) * 0.25f) + 4f; var plank = UI.Node("Scaffold", stage).gameObject.AddComponent<RawImage>(); plank.texture = Art("scaffold"); plank.raycastTarget = false; UI.Place(plank.rectTransform, Vector2.zero, new Vector2(0.5f, 0), new Vector2(nx, 0f), new Vector2(size * 0.9f, 363f)); var feet = UI.Image(stage, new Color(0f, 0f, 0f, 0.5f), UI.Soft, "Feet"); feet.raycastTarget = false; UI.Place(feet.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(nx, 250f), new Vector2(size * 0.55f, 26));
            nilo = UI.Node("Nilo", stage); UI.Place(nilo, Vector2.zero, new Vector2(0.5f, 0), new Vector2(nx, 248f), new Vector2(10, 10)); niloArt = UI.Node("Art", nilo).gameObject.AddComponent<RawImage>(); niloArt.raycastTarget = false; UI.Place(niloArt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.045f), Vector2.zero, new Vector2(size, size)); Pose("idle");
            var b = UI.Image(stage, UI.Parchment, UI.ParchmentTablet, "Bubble"); b.raycastTarget = false; UI.BubblePaper(b, 190); UI.Trim(b, UI.Sandstone, true); bubble = b.rectTransform; float bw = Mathf.Max(nx * 2f - 14f, 190f); UI.Place(bubble, Vector2.zero, new Vector2(0.5f, 0), new Vector2(Mathf.Max(nx, bw * 0.5f + 8f), 248f + size * 0.92f), new Vector2(bw, 190)); says = Words(b.transform, "", 29, UI.DarkText, false, 20, 12, 20, 14); bubble.gameObject.SetActive(false);
            drips = UI.Fill(UI.Node("Drips", board)); drips.gameObject.AddComponent<RectMask2D>(); air = new Fx(UI.Fill(UI.Node("Air", stage)), Color.white, 110);
            if (done) { Finished("", false); return; }
            Numbers(); Pots(); front = new Fx(UI.Fill(UI.Node("Front", stage)), Color.white, 90); brush = UI.Node("Brush", stage); UI.Place(brush, Vector2.zero, new Vector2(0.52f, 0.012f), new Vector2(W * 0.5f, -400f), new Vector2(84, 350)); foreach (var part in new[] { "brush", "brush_tip" }) { var b2 = UI.Node(part, brush).gameObject.AddComponent<RawImage>(); b2.texture = Art(part); b2.raycastTarget = false; UI.Fill(b2.rectTransform); hair = b2; }
            brush.gameObject.SetActive(false); Speak(NilosMural.Started(p.id) ? "" : p.hello, 6f); Say(""); Count(); asides = Mathf.FloorToInt(Share() * 6f);
        }

        float Share() { int n = 0; foreach (var b in painted) if (b) n++; return n / (float)Mathf.Max(1, painted.Length); }
        void Count() { int n = 0; foreach (var b in painted) if (b) n++; count.text = n + " of " + painted.Length; }
        void Say(string s) { sub.text = s != "" ? s : chosen < 0 ? "Pick a pot, then the patches with its number." : "Tap the glowing patches, or brush across them."; }
        void Pose(string s) { niloArt.texture = Resources.Load<Texture2D>("BattleSprites/nilo_chibi/" + s); }
        void Speak(string s, float time) { bool on = !string.IsNullOrEmpty(s); bubble.gameObject.SetActive(on); if (on) says.text = s; speakLeft = time; }

        /// <summary>What a patch looks like now: painted, waiting for the pot in your hand, or bare.</summary>
        void Colour(int i)
        {
            if (painted[i]) { bool running = flows.Exists(f => f.flow.patch == i); if (!running) paint.Each(i, p => view[p] = art[p]); return; }
            if (sheet.patches[i].pot != chosen) { paint.Each(i, p => view[p] = line[p]); return; }
            var c = sheet.pots[chosen].colour; bool pale = c.r + c.g + c.b > 560; float k = pale ? 0.62f : 0.42f; paint.Each(i, p => { var l = line[p]; view[p] = new Color32((byte)(l.r + (c.r - l.r) * k), (byte)(l.g + (c.g - l.g) * k), (byte)(l.b + (c.b - l.b) * k), 255); });
        }

        void Numbers()
        {
            numbers = new RawImage[sheet.patches.Count]; float by = GameLab.By("mural.size");
            for (int i = 0; i < numbers.Length; i++)
            {
                if (painted[i]) continue; var q = sheet.patches[i]; var n = numbers[i] = UI.Node("Number", board).gameObject.AddComponent<RawImage>(); n.texture = Art("maya_" + (q.pot + 1)); n.raycastTarget = false;
                float s = Mathf.Clamp(q.room * 2.1f, 34f, 72f) * by * Mathf.Max(0.8f, scale); UI.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2((q.x + 0.5f) * scale, -(q.y + 0.5f) * scale), new Vector2(s, s));
            }
            Ink();
        }
        void Ink() { for (int i = 0; i < numbers.Length; i++) if (numbers[i] != null) { bool mine = sheet.patches[i].pot == chosen; numbers[i].color = i == wrong && wrongLeft > 0f ? UI.Red : new Color(0.2f, 0.09f, 0.05f, mine ? 1f : chosen < 0 ? 0.85f : 0.62f); } }

        void Pots()
        {
            var shelf = Wood(stage, W, 40f, 0.1f); shelf.color = new Color(0.86f, 0.82f, 0.8f); potRow = UI.Node("Pots", stage); shelf.transform.SetParent(potRow, false); UI.Place(shelf.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, -12), new Vector2(W, 42)); UI.Place(potRow, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(10, 150)); int n = sheet.pots.Count; float cell = Mathf.Min(168f, (W - 40f) / n), w = Mathf.Min(132f, cell - 4f);
            for (int i = 0; i < n; i++)
            {
                int k = i; var hit = UI.Image(potRow, new Color(0, 0, 0, 0.001f), UI.White, "Pot_" + sheet.pots[i].name); hit.raycastTarget = true; var p = new Pot { rt = hit.rectTransform, all = hit.gameObject.AddComponent<CanvasGroup>() }; UI.Place(p.rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2((i - (n - 1) * 0.5f) * cell, 0), new Vector2(cell, 148));
                p.w = w; p.colour = sheet.pots[i].colour; var sh = UI.Image(hit.transform, new Color(0.02f, 0.01f, 0f, 0.75f), UI.Soft, "Shadow"); sh.raycastTarget = false; UI.Place(sh.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(8, 10), new Vector2(w * 1.05f, 30));
                p.glow = UI.Image(hit.transform, UI.GoldBright, UI.Soft, "Glow"); p.glow.raycastTarget = false; UI.Place(p.glow.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 66), new Vector2(w * 1.75f, 210));
                foreach (var part in new[] { "pot", "paint" }) { var raw = UI.Node(part, hit.transform).gameObject.AddComponent<RawImage>(); raw.texture = Art(part); raw.raycastTarget = false; if (part == "paint") { raw.color = sheet.pots[i].colour; p.paint = raw; } UI.Place(raw.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(w, w * 0.875f)); }
                p.number = UI.Node("Number", hit.transform).gameObject.AddComponent<RawImage>(); p.number.texture = Art("maya_" + (i + 1)); p.number.raycastTarget = false; p.number.color = UI.DarkText; UI.Place(p.number.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 6 + w * 0.3f), new Vector2(w * 0.4f, w * 0.4f));
                p.tick = UI.Image(hit.transform, Color.white, UI.CtlCheck, "Done"); p.tick.raycastTarget = false; p.tick.preserveAspect = true; UI.Place(p.tick.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 6 + w * 0.3f), new Vector2(56, 56)); pots.Add(p); hit.gameObject.AddComponent<CourtPad>().onTap = () => Choose(k);
            }
            ShowPots();
        }
        Vector2 Well(Pot p) { return On(p.rt, new Vector2(0, 6f + p.w * 0.655f)); }
        bool Empty(int pot) { for (int i = 0; i < painted.Length; i++) if (!painted[i] && sheet.patches[i].pot == pot) return false; return true; }
        void ShowPots() { for (int i = 0; i < pots.Count; i++) { bool over = Empty(i); pots[i].glow.gameObject.SetActive(i == chosen); pots[i].tick.gameObject.SetActive(over); pots[i].number.gameObject.SetActive(!over); pots[i].all.alpha = over ? 0.45f : 1f; } }

        void Choose(int pot)
        {
            if (finishing || picture == null || pot == chosen || Empty(pot)) return; if (pot < pots.Count && front != null) { var po = pots[pot]; po.shake = 1f; var at = Well(po); if (!brush.gameObject.activeSelf) { hair.color = po.colour; brush.gameObject.SetActive(true); } front.Ring(at, po.w * 0.5f, 0.26f, Color.Lerp(po.colour, Color.white, 0.55f), 0.5f); front.Burst("drop", at, 7, 300f, 0.55f, new Vector2(13, 17), po.colour, Color.Lerp(po.colour, Color.white, 0.3f)); } int was = chosen; chosen = pot; for (int i = 0; i < painted.Length; i++) if (!painted[i] && (sheet.patches[i].pot == was || sheet.patches[i].pot == pot)) Colour(i);
            dirty = true; AudioManager.I.PlayClip(MuralSounds.Pot, 0.5f, 0.92f + 0.02f * pot); Haptics.Tick(); wrongLeft = 0f; Ink(); ShowPots(); Say("");
        }

        // ---------- the finger ----------

        void Touch(Vector2 at, bool tap)
        {
            if (finishing || paint == null || GameRoot.I.ModalOpen || GameRoot.I.OverlayOpen) return; if (tap && chosen >= 0 && hair != null) hair.color = pots[chosen].colour; finger = On(board, new Vector2(board.rect.xMin + at.x, board.rect.yMax - at.y)); held = true; heldLeft = 0.4f; var p = at / scale; if (tap) { last = p; Brush(p, true); return; }
            float d = Vector2.Distance(last, p); int n = Mathf.Clamp(Mathf.CeilToInt(d / 10f), 1, 60); for (int i = 1; i <= n; i++) Brush(Vector2.Lerp(last, p, i / (float)n), false); last = p;
        }

        void Brush(Vector2 p, bool tap)
        {
            int x = Mathf.RoundToInt(p.x), y = High - 1 - Mathf.RoundToInt(p.y), hit = paint.At(x, y); if (chosen < 0) { if (tap) Say(""); return; }   // the texture's rows go from the bottom up
            int q = paint.Near(ref x, ref y, (tap ? 22f : 9f) * GameLab.By("mural.reach"), i => !painted[i] && sheet.patches[i].pot == chosen);
            if (q >= 0) { Pour(q, x, y); return; }
            if (!tap || hit < 0 || painted[hit]) return; wrong = hit; wrongLeft = 0.7f; Ink(); Say("That patch has another number."); AudioManager.I.PlayClip(CourtSounds.Thud, 0.25f);
        }

        void Pour(int q, int x, int y)
        {
            painted[q] = true; unsaved = true; Wet(q, x, y); if (numbers[q] != null) Object.Destroy(numbers[q].gameObject); numbers[q] = null; AudioManager.I.PlayClip(MuralSounds.Brush, 0.55f, Random.Range(0.85f, 1.2f)); Haptics.Tick(); Count(); if (poseLeft <= 0f) { Pose(Random.value < 0.5f ? "strike" : "windup"); poseLeft = 0.45f; }
            float s = Share(); if (s < 1f && Mathf.FloorToInt(s * 6f) > asides) { asides = Mathf.FloorToInt(s * 6f); Speak(NilosMural.Asides[Mathf.Clamp(asides - 1, 0, NilosMural.Asides.Length - 1)], 4.5f); } if (wrongLeft > 0f) { wrongLeft = 0f; Ink(); } Say("");
            if (!Empty(chosen)) return; if (chosen < pots.Count) { var e = Well(pots[chosen]); front.Add("glint", e, Vector2.zero, 0.7f, Vector2.one * 150f, Fx.Gold, 0f, 0f, 60f, 0.4f); } ShowPots(); if (s >= 1f) { finishing = true; GameRoot.I.StartCoroutine(Ending(run)); return; }
            int next = chosen; do next = (next + 1) % sheet.pots.Count; while (Empty(next)); Choose(next);   // the next pot that is still wanted
        }
        /// <summary>The paint runs into a patch: dark at its edge, wet behind it, and drying the way it came. Some of it splashes, some runs down.</summary>
        void Wet(int q, int x, int y)
        {
            var f = paint.Pour(q, x, y); hop = 1f; if (Settings.ReduceMotion || Settings.BatterySaver) { flows.Add(new Coat { flow = f, k = 256 }); return; }
            flows.Add(new Coat { flow = f, k = 150 }); flows.Add(new Coat { flow = paint.Again(f, 0.09f), k = 188 }); flows.Add(new Coat { flow = paint.Again(f, 1.1f), k = 222 }); flows.Add(new Coat { flow = paint.Again(f, 1.8f), k = 256 });
            Color c = sheet.pots[chosen].colour, pale = Color.Lerp(c, Color.white, 0.35f); var at = On(board, new Vector2(board.rect.xMin + x * scale, board.rect.yMin + y * scale)); front.Burst("drop", at, 6, 290f, 0.5f, new Vector2(12, 16), c, pale); front.Add("ripple", at, Vector2.zero, 0.45f, Vector2.one * 70f, pale, 0f, 0f, 0f, 1.4f);
            if (paint.Size(q) < 9000 || Random.value < 0.35f) return; int n = Random.Range(1, 3); for (int i = 0; i < n; i++) { var r = UI.Node("Run", drips).gameObject.AddComponent<RawImage>(); r.texture = Art("run"); r.raycastTarget = false; UI.Place(r.rectTransform, Vector2.zero, new Vector2(0.5f, 1), new Vector2(x * scale + Random.Range(-46f, 46f), y * scale - Random.Range(0f, 14f)), Vector2.zero); runs.Add(new Drip { art = r, length = Random.Range(54f, 128f), colour = Color.Lerp(c, Color.black, 0.16f), age = -0.12f * i }); }
        }

        /// <summary>The brush: under your finger while you paint, else across the pot you have chosen.</summary>
        void Hand(float dt, bool still)
        {
            if (brush == null || chosen < 0 || chosen >= pots.Count) return; if (finishing) { brush.gameObject.SetActive(false); return; } if (!held) heldLeft -= dt; bool work = held || heldLeft > 0f; if (!work) hair.color = pots[chosen].colour; Vector2 want = work ? finger : Well(pots[chosen]) + new Vector2(-4f, -2f); var was = brush.anchoredPosition; if (was.y < -300f) was = want;
            var at = Vector2.Lerp(was, want, 1f - Mathf.Exp(-(work ? 30f : 11f) * dt)); moving = Vector2.Lerp(moving, dt > 0f ? (at - was) / dt : Vector2.zero, 1f - Mathf.Exp(-12f * dt)); brush.anchoredPosition = at; float size = Mathf.MoveTowards(brush.localScale.x, work ? 0.8f : 0.5f, dt * 2.4f), lean = (work ? -32f : -58f) + (still ? 0f : Mathf.Clamp(moving.x * 0.02f, -16f, 16f)); brush.localScale = Vector3.one * size; brush.localEulerAngles = new Vector3(0, 0, Mathf.LerpAngle(brush.localEulerAngles.z, lean, 1f - Mathf.Exp(-14f * dt)));
        }

        void Keep() { if (!unsaved || picture == null || finishing) return; unsaved = false; NilosMural.Keep(picture.id, painted); }

        // ---------- finished ----------

        IEnumerator Ending(int id)
        {
            unsaved = false; string bond = NilosMural.Finish(picture.id); Say("The last one!"); while (id == run && flows.Count > 0) yield return null; for (float t = 0f; t < 0.5f && id == run; t += Time.unscaledDeltaTime) yield return null; if (id != run) yield break; Finished(bond, true);
        }

        void Finished(string bond, bool now)
        {
            finishing = true; if (potRow != null) Object.Destroy(potRow.gameObject); pots.Clear(); var all = painted.Length; count.text = all + " of " + all; sub.text = now ? "Finished!" : "Painted with Nilo"; Pose(now ? "victory" : "idle"); poseLeft = 0f; Speak(now ? picture.done : "", 0f);
            if (now) { for (int i = 0; i < 7; i++) { Color a1 = sheet.pots[i % sheet.pots.Count].colour, a2 = sheet.pots[(i * 3 + 1) % sheet.pots.Count].colour; air.Burst(i % 2 == 0 ? "petal" : "drop", new Vector2(W * (0.14f + 0.12f * i), H * 0.24f), 9, 820f, 2.3f, i % 2 == 0 ? new Vector2(34, 21) : new Vector2(18, 24), a1, a2, Fx.Gold); } hop = 1f; AudioManager.I.PlayClip(CourtSounds.Chime, 0.7f); Haptics.Hit(false); GameRoot.I.StartCoroutine(Shine(run)); }
            var l = NilosMural.All; int at = l.FindIndex(p => p.id == picture.id); var next = at + 1 < l.Count && !NilosMural.Done(l[at + 1].id) ? l[at + 1] : null; var row = new List<KeyValuePair<string, Action>>(); var mine = picture;
            if (!GameLab.On) { bool there = NilosMural.Shown == mine; row.Add(new KeyValuePair<string, Action>(there ? "Take it out of your room" : "Put it in your room", () => { NilosMural.Show(there ? "" : mine.id); AudioManager.I.Sfx("choice"); Open(mine); })); }
            if (next != null) row.Add(new KeyValuePair<string, Action>("Next picture", () => Open(next))); row.Add(new KeyValuePair<string, Action>("Back to the wall", Wall));
            float w = Mathf.Min(430f, (W - 60f) / row.Count - 20f); for (int i = 0; i < row.Count; i++) { var b = UI.Button(stage, row[i].Key, row[i].Value, row[i].Key == "Next picture" || (next == null && i == 0) ? BtnStyle.Gold : BtnStyle.Dark, 30); UI.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2((i - (row.Count - 1) * 0.5f) * (w + 20f), 22), new Vector2(w, 108)); }
            if (bond != "") sub.text = "Finished!  " + bond;
        }

        /// <summary>Light goes over the finished picture.</summary>
        IEnumerator Shine(int id)
        {
            var mask = UI.Fill(UI.Node("Light", board)); mask.gameObject.AddComponent<RectMask2D>(); var flash = UI.Image(mask, Color.clear, UI.White, "Flash"); flash.raycastTarget = false; UI.Fill(flash.rectTransform); var beam = UI.Image(mask, new Color(1f, 0.93f, 0.7f, 0.8f), UI.Soft, "Beam"); beam.raycastTarget = false; float w = Wide * scale, h = High * scale; var frame = (RectTransform)board.parent;
            for (float t = 0f; t < 1.7f && id == run; t += Time.unscaledDeltaTime) { float k = t / 1.7f; UI.Place(beam.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Lerp(-0.4f, 1.4f, k) * w, 0), new Vector2(w * 0.55f, h * 2f)); flash.color = new Color(1f, 0.95f, 0.8f, 0.4f * Mathf.Clamp01(1f - k * 1.6f)); if (!Settings.ReduceMotion) frame.localScale = Vector3.one * (1f + 0.018f * Mathf.Sin(Mathf.PI * k)); yield return null; }
            if (id != run) yield break; frame.localScale = Vector3.one; Object.Destroy(mask.gameObject);
        }

        // ---------- every frame ----------

        public override void Update()
        {
            if (picture == null || paint == null) return; float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (!finishing || flows.Count > 0) { var keys = Mathf.Min(9, pots.Count); for (int i = 0; i < keys; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Choose(i); }
            for (int i = 0; i < flows.Count; i++) {   // the wet coat first, so that the drying ones go over it
                int k = flows[i].k, warm = k + (256 - k) / 4, cool = k - (256 - k) / 12; if (k >= 256)   // wet yellow goes to ochre, not to green
                    { if (paint.Run(flows[i].flow, dt * GameLab.By("mural.spread"), p => view[p] = art[p])) dirty = true; } else if (paint.Run(flows[i].flow, dt * GameLab.By("mural.spread"), p => { var a = art[p]; view[p] = new Color32((byte)(a.r * warm >> 8), (byte)(a.g * cool >> 8), (byte)(a.b * k >> 8), 255); })) dirty = true; }
            flows.RemoveAll(f => f.flow.Done);
            if (dirty && (Time.unscaledTime - lastUp > 0.03f || flows.Count == 0)) { lastUp = Time.unscaledTime; dirty = false; wall.SetPixels32(view); wall.Apply(false); }
            if (speakLeft > 0f) { speakLeft -= dt; if (speakLeft <= 0f) bubble.gameObject.SetActive(false); } if (poseLeft > 0f) { poseLeft -= dt; if (poseLeft <= 0f && !finishing) Pose("idle"); } if (wrongLeft > 0f) { wrongLeft -= dt; if (wrongLeft <= 0f) { Ink(); Say(""); } }
            float now = Time.unscaledTime; if (!Settings.ReduceMotion && nilo != null) { hop = Mathf.MoveTowards(hop, 0f, dt * 2.6f); float sq = Mathf.Sin(hop * Mathf.PI * 2f) * hop; niloArt.rectTransform.localScale = new Vector3(1f - 0.03f * sq, 1f + 0.009f * Mathf.Sin(now * 2.1f) + 0.05f * sq, 1f); }
            bool still = Settings.ReduceMotion; if (air != null) air.Tick(dt); if (front != null) front.Tick(dt); Hand(dt, still);
            mote -= dt; if (mote <= 0f && air != null && dt > 0f) { mote = Random.Range(0.3f, 0.7f); air.Add("spark", new Vector2(Random.Range(0f, W), Random.Range(H * 0.15f, H * 0.9f)), new Vector2(Random.Range(-14f, 14f), Random.Range(-12f, 12f)), Random.Range(3f, 5f), Vector2.one * Random.Range(7f, 15f), new Color(1f, 0.93f, 0.7f, 0.55f), 0f, 0f, 0f, 0f, 14f); }
            for (int i = runs.Count - 1; i >= 0; i--) { var r = runs[i]; r.age += dt; float q = Mathf.Clamp01(r.age / 1.1f); q = 1f - (1f - q) * (1f - q); r.art.rectTransform.sizeDelta = new Vector2(11f, Mathf.Max(0f, r.length * q)); var c = r.colour; c.a = r.age < 0f ? 0f : 0.9f * Mathf.Clamp01(2.4f - r.age); r.art.color = c; if (r.age > 2.4f) { Object.Destroy(r.art.gameObject); runs.RemoveAt(i); } }
            for (int i = 0; i < pots.Count; i++) { bool up = i == chosen; var c = pots[i].glow.color; c.a = 0.55f + (Settings.ReduceMotion ? 0f : 0.15f * Mathf.Sin(now * 3f)); pots[i].glow.color = c; pots[i].shake = Mathf.MoveTowards(pots[i].shake, 0f, dt * 1.8f); pots[i].rt.localEulerAngles = new Vector3(0, 0, still ? 0f : 5f * Mathf.Sin(pots[i].shake * 22f) * pots[i].shake); pots[i].paint.rectTransform.localScale = Vector3.one * (1f + (still || !up ? 0f : 0.012f * Mathf.Sin(now * 4f))); pots[i].rt.anchoredPosition = new Vector2(pots[i].rt.anchoredPosition.x, Mathf.MoveTowards(pots[i].rt.anchoredPosition.y, up ? 14f : 0f, dt * 120f)); }
        }
    }
}
