using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// War room, build step 6 (owner-approved doc "War room hidden finds and mode spots", 25 Dec).
    /// Hidden finds: small glinting objects in reached chapters. A tap opens a card: treasure (gems, Painted Codices)
    /// or a lore scrap, which is kept in the Lore collection. Each is found once (SaveData.mapFinds) and never refills.
    /// Mode spots: Starlit Ascent, Prism Spire, the Serpent Roots and the Trial Grounds stand on the map near where they
    /// unlock, shown once their chapter is reached: dark stone with the unlock stage while locked, lit and tappable
    /// once open (a tap opens the mode; the Trial Grounds open Summon, where each banner's trial is).
    /// The Caribbean islands get their finds when Chapters V and IX are built.
    /// </summary>
    public partial class CampaignMapScreen
    {
        enum FindShape { Chest, Stone, Cache, Bowl }
        class FindDef
        {
            public string id, title, text; public int chapter; public Vector2 at; public FindShape shape;
            public int gems, scrolls;
            public bool Lore { get { return !string.IsNullOrEmpty(text); } }
        }

        // owner-approved 25 Dec (Chapter I); later chapters' finds come with their chapters
        static readonly FindDef[] Finds =
        {
            new FindDef { id = "find_1_chest", chapter = 0, at = new Vector2(0.245f, 0.57f), shape = FindShape.Chest, title = "A half-buried chest", gems = 50 },
            new FindDef { id = "find_1_causeway", chapter = 0, at = new Vector2(0.30f, 0.668f), shape = FindShape.Stone, title = "The Causeway Stone",
                text = "When the first families poled their canoes out to the island, there was no road back to the shore. Each family that built a stretch of the causeway carved its sign into a stone like this one. Count the signs and you count the families of Tonatitlan." },
            new FindDef { id = "find_1_cache", chapter = 0, at = new Vector2(0.31f, 0.574f), shape = FindShape.Cache, title = "A fisher's cache", scrolls = 2 },
            new FindDef { id = "find_1_watchers", chapter = 0, at = new Vector2(0.207f, 0.656f), shape = FindShape.Stone, title = "The Watchers in the West",
                text = "Fishers say the two mountains west of the lake are a brother and sister who stood guard while the city was built, and never sat down again. When the elder smokes, he is only keeping the watch-fire lit." },
            new FindDef { id = "find_1_bowl", chapter = 0, at = new Vector2(0.375f, 0.70f), shape = FindShape.Bowl, title = "An offering bowl",
                text = "A clay bowl on a flat rock, cacao beans still in it. Travellers leaving by the jungle road set a little aside for the road itself, so that it brings them home again." },
        };

        class Spot
        {
            public string name; public Feature feature; public int kind; public Vector2 at; public string tower;
            public Transform t; public Vector3 top; public RectTransform label; public CanvasGroup group; public bool open;
        }
        // kind: 0 tower, 1 spire, 2 cave, 3 court
        static Spot[] SpotDefs()
        {
            return new[]
            {
                new Spot { name = "Starlit Ascent", feature = Feature.Towers, kind = 0, at = new Vector2(0.47f, 0.69f), tower = "starlit" },
                new Spot { name = "Prism Spire", feature = Feature.Prism, kind = 1, at = new Vector2(0.28f, 0.86f), tower = "prism" },
                new Spot { name = "Serpent Roots", feature = Feature.Depths, kind = 2, at = new Vector2(0.175f, 0.70f) },
                new Spot { name = "Trial Grounds", feature = Feature.Summon, kind = 3, at = new Vector2(0.37f, 0.57f) },
            };
        }

        class FindLive { public FindDef def; public Transform t; public Transform glint; public Vector3 top; }
        readonly List<FindLive> finds = new List<FindLive>();
        readonly List<Spot> spots = new List<Spot>();

        static bool Found(string id) { return Game.Save != null && Game.Save.mapFinds != null && Game.Save.mapFinds.Contains(id); }

        void BuildFindsAndSpots()
        {
            var wood = RenderKit.Lit(null, new Color32(110, 72, 42, 255), 0.25f);
            var gold = RenderKit.Lit(null, new Color32(214, 168, 72, 255), 0.6f, 0.8f);
            var stone = RenderKit.Lit(null, new Color32(150, 142, 128, 255), 0.2f);
            var reed = RenderKit.Lit(null, new Color32(168, 140, 84, 255), 0.15f);
            var clay = RenderKit.Lit(null, new Color32(168, 92, 56, 255), 0.25f);
            var glintMat = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(1f, 0.86f, 0.45f, 0.9f), 3002);
            foreach (var d in Finds)
            {
                if (Found(d.id) || d.chapter < 0 || d.chapter >= chapterOpen.Length || !chapterOpen[d.chapter]) continue;
                var at = MapPoint(d.at.x, d.at.y);
                var g = new GameObject("Find " + d.id).transform; g.SetParent(worldRoot, false); g.localPosition = new Vector3(at.x, at.y, at.z);
                switch (d.shape)
                {
                    case FindShape.Chest:
                        Mini("Chest", Meshes.Box(0.16f, 0.09f, 0.11f, 1f), wood, g, at + Vector3.up * 0.02f, 25f);
                        Mini("Band", Meshes.Box(0.165f, 0.02f, 0.115f, 1f), gold, g, at + Vector3.up * 0.075f, 25f);
                        break;
                    case FindShape.Stone:
                        Mini("Stone", Meshes.Box(0.09f, 0.2f, 0.05f, 1f), stone, g, at, 15f);
                        break;
                    case FindShape.Cache:
                        var b = Mini("Basket", Meshes.Blob(0.07f, 10, 5), reed, g, at + Vector3.up * 0.03f);
                        b.transform.localScale = new Vector3(1.2f, 0.8f, 1.2f);
                        break;
                    case FindShape.Bowl:
                        Mini("Rock", Meshes.Box(0.18f, 0.03f, 0.14f, 1f), stone, g, at);
                        Mini("Bowl", Meshes.Cylinder(0.05f, 0.03f, 10, 1f), clay, g, at + Vector3.up * 0.03f);
                        break;
                }
                var gl = Piece("Glint", Meshes.Quad(0.34f, 0.34f, 0f), glintMat, g);
                gl.transform.localPosition = Vector3.up * 0.22f;
                Fold(g, 0.2f);
                finds.Add(new FindLive { def = d, t = g, glint = gl.transform, top = at + Vector3.up * 0.15f });
            }
            int si = 0;
            foreach (var s in SpotDefs())
            {
                if (world3D && si < Ours.spots.Length) s.at = Ours.spots[si]; si++;
                float m; int region = Region(s.at.x, s.at.y, out m);
                if (region < 0 || region >= chapterOpen.Length || !chapterOpen[region]) continue;   // its land is still a sketch
                s.open = Unlocks.Has(s.feature);
                BuildSpot(s);
                spots.Add(s);
            }
        }

        void BuildSpot(Spot s)
        {
            var at = MapPoint(s.at.x, s.at.y);
            var g = new GameObject("Spot " + s.name).transform; g.SetParent(worldRoot, false); g.localPosition = new Vector3(at.x, at.y, at.z);
            s.t = g;
            var dark = RenderKit.Lit(null, new Color32(92, 88, 84, 255), 0.2f);
            System.Func<Color32, Material> Lit = c => s.open ? RenderKit.Lit(null, c, 0.25f) : dark;
            float h = 0.6f;
            if (world3D) h = s.kind == 1 ? 0.7f : 0.45f;   // it is part of the 3D world already: only its name is put up here
            else switch (s.kind)
            {
                case 0:   // a tall stepped tower with a star at the top
                    for (int i = 0; i < 5; i++) Piece("Tier", Meshes.Box(0.36f - i * 0.06f, 0.14f, 0.36f - i * 0.06f, 1f), Lit(new Color32(176, 160, 196, 255)), g).transform.localPosition = Vector3.up * (i * 0.14f);
                    var star = Piece("Star", Meshes.Pyramid(0.12f, 0.16f), s.open ? RenderKit.Lit(null, new Color32(255, 226, 140, 255), 0.6f, 0.6f) : dark, g);
                    star.transform.localPosition = Vector3.up * 0.72f;
                    if (s.open) RenderKit.Emit(star.GetComponent<MeshRenderer>().sharedMaterial, new Color(1f, 0.8f, 0.4f));
                    h = 0.95f; break;
                case 1:   // a crystal spire catching the light
                    var sp = Piece("Spire", Meshes.Pyramid(0.22f, 0.9f), s.open ? RenderKit.Lit(null, new Color32(150, 220, 236, 255), 0.85f, 0.2f) : dark, g);
                    if (s.open) RenderKit.Emit(sp.GetComponent<MeshRenderer>().sharedMaterial, new Color(0.2f, 0.45f, 0.55f));
                    Piece("Base", Meshes.Box(0.34f, 0.08f, 0.34f, 1f), Lit(new Color32(170, 164, 150, 255)), g);
                    h = 1.0f; break;
                case 2:   // a cave mouth wrapped in great roots
                    var mound = Piece("Mound", Meshes.Blob(0.3f, 12, 6), Lit(new Color32(120, 104, 84, 255)), g);
                    mound.transform.localScale = new Vector3(1.2f, 0.7f, 1f);
                    var mouth = Piece("Mouth", Meshes.Box(0.18f, 0.16f, 0.06f, 1f), RenderKit.Lit(null, new Color32(14, 10, 8, 255), 0.05f), g);
                    mouth.transform.localPosition = new Vector3(0f, 0.02f, -0.27f);
                    for (int i = 0; i < 4; i++)
                    {
                        var root = Piece("Root", Meshes.Cylinder(0.025f, 0.42f, 6, 1f), Lit(new Color32(96, 70, 46, 255)), g);
                        root.transform.localPosition = new Vector3(-0.2f + i * 0.13f, 0.02f, -0.18f + (i % 2) * 0.08f);
                        root.transform.localRotation = Quaternion.Euler(70f + i * 6f, i * 40f, 0f);
                    }
                    h = 0.5f; break;
                default:  // a small walled practice court
                    var wall = Lit(new Color32(196, 182, 160, 255));
                    foreach (var z in new[] { -0.22f, 0.22f }) Piece("Wall", Meshes.Box(0.56f, 0.09f, 0.04f, 1f), wall, g).transform.localPosition = new Vector3(0f, 0f, z);
                    foreach (var x in new[] { -0.28f, 0.28f }) Piece("Wall", Meshes.Box(0.04f, 0.09f, 0.44f, 1f), wall, g).transform.localPosition = new Vector3(x, 0f, 0f);
                    Piece("Floor", Meshes.Box(0.52f, 0.01f, 0.4f, 1f), Lit(new Color32(176, 150, 112, 255)), g);
                    h = 0.3f; break;
            }
            g.localScale = Vector3.one * 1.6f;
            Fold(g, 0.6f);
            s.top = at + Vector3.up * (h * 1.6f + 0.1f);
            var plate = UI.Image(labelLayer, new Color(0.08f, 0.06f, 0.05f, 0.82f), UI.Pill, "SpotLabel " + s.name);
            plate.raycastTarget = false;
            var rule = Unlocks.Of(s.feature);
            string txt = s.open ? s.name : s.name + "  <color=#a89a86>(" + (rule != null ? rule.stage : "locked") + ")</color>";
            var t = UI.Text(plate.transform, txt, 22, s.open ? UI.Gold : UI.Mute, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Fill(t.rectTransform, 6, 2, 6, 2); t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            plate.rectTransform.sizeDelta = new Vector2(t.preferredWidth + 44f, 38f);   // as wide as its name (Kyle, 29 Dec: "Trial Grounds" ran off it)
            s.label = plate.rectTransform;
            s.group = plate.gameObject.AddComponent<CanvasGroup>(); s.group.blocksRaycasts = false;
        }

        void UpdateFindsAndSpots(bool risen)
        {
            float time = Time.unscaledTime;
            foreach (var f in finds)
            {
                if (f.glint == null) continue;
                float p = 0.75f + 0.35f * Mathf.Sin(time * 3.1f + f.top.x);
                f.glint.localScale = new Vector3(p, p, 1f);
                var face = cam.transform.position - f.glint.position;
                if (face.sqrMagnitude > 0.001f) f.glint.rotation = Quaternion.LookRotation(-face);
            }
            foreach (var s in spots)
            {
                if (s.label == null) continue;
                bool show = risen && s.t != null && s.t.gameObject.activeInHierarchy && viewS >= 0.3f;
                s.group.alpha = Mathf.MoveTowards(s.group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
                if (!show) continue;
                var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint(s.top));
                Vector2 local;
                if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(labelLayer, new Vector2(sp.x, sp.y), null, out local)) s.label.anchoredPosition = local;
            }
        }

        /// <summary>A tap near a find or a spot: true if it was one of them (the hexes get the tap otherwise).</summary>
        bool TapFindOrSpot(Vector2 screen)
        {
            float best = Screen.height * 0.06f; FindLive bf = null; Spot bs = null;
            foreach (var f in finds)
            {
                if (f.t == null || !f.t.gameObject.activeInHierarchy) continue;
                var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint(f.top));
                float d = sp.z > 0f ? (new Vector2(sp.x, sp.y) - screen).magnitude : 9e9f;
                if (d < best) { best = d; bf = f; bs = null; }
            }
            foreach (var s in spots)
            {
                if (s.t == null || !s.t.gameObject.activeInHierarchy) continue;
                var sp = cam.WorldToScreenPoint(worldRoot.TransformPoint((s.top + new Vector3(s.top.x, s.top.y * 0.3f, s.top.z)) * 0.5f));
                float d = sp.z > 0f ? (new Vector2(sp.x, sp.y) - screen).magnitude : 9e9f;
                if (d < best * 1.4f) { best = d / 1.4f; bs = s; bf = null; }
            }
            if (bf != null) { OpenFind(bf); return true; }
            if (bs != null) { OpenSpot(bs); return true; }
            return false;
        }

        void OpenFind(FindLive f)
        {
            var d = f.def;
            var s = Game.Save;
            if (s.mapFinds == null) s.mapFinds = new List<string>();
            if (!s.mapFinds.Contains(d.id)) s.mapFinds.Add(d.id);
            if (d.gems > 0) s.gems += d.gems;
            if (d.scrolls > 0) s.scrolls += d.scrolls;
            Game.Commit();
            AudioManager.I.Sfx(f.def.Lore ? "page" : "coin");
            Puff(f.top - Vector3.up * 0.12f);
            finds.Remove(f);
            if (f.t != null) Object.Destroy(f.t.gameObject);
            var m = GameRoot.I.Modal(820);
            GameRoot.ModalTitle(m, d.title);
            if (d.Lore)
            {
                GameRoot.ModalText(m, d.text, 26);
                GameRoot.ModalText(m, "Kept in your Lore.", 22, UI.Mute);
            }
            else
            {
                var parts = new List<string>();
                if (d.gems > 0) parts.Add(d.gems + " gems");
                if (d.scrolls > 0) parts.Add(d.scrolls + (d.scrolls > 1 ? " Painted Codices" : " Painted Codex"));
                GameRoot.ModalText(m, "Found: " + string.Join(" and ", parts.ToArray()), 30, UI.Gold);
            }
            var br = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(br, "OK", GameRoot.I.CloseModal, BtnStyle.Gold, 28), 200, 64);
        }

        void OpenSpot(Spot s)
        {
            if (!Unlocks.Gate(s.feature)) return;   // says which stage opens it
            AudioManager.I.Sfx("choice");
            switch (s.kind)
            {
                case 0:
                case 1:
                    TowerData t = null;
                    foreach (var x in Game.DB.towers) if (x != null && x.id == s.tower) t = x;
                    if (t != null) GameRoot.I.Navigate(ScreenId.Tower, t); else GameRoot.I.Navigate(ScreenId.Events);
                    break;
                case 2: GameRoot.I.Navigate(ScreenId.Dungeon); break;
                default: GameRoot.I.Navigate(ScreenId.Summon); break;
            }
        }

        // ---------------------------------------------------------------------
        // the Lore collection
        // ---------------------------------------------------------------------

        void OpenLore()
        {
            var m = GameRoot.I.Modal(900);
            GameRoot.ModalTitle(m, "Lore");
            int n = 0;
            foreach (var d in Finds)
            {
                if (!d.Lore || !Found(d.id)) continue;
                n++;
                var t = UI.Text(m, d.title, 28, UI.Gold, TextAnchor.UpperCenter, true, FontStyle.Bold);
                UI.Size(t, -1, 40);
                GameRoot.ModalText(m, d.text, 24);
            }
            if (n == 0) GameRoot.ModalText(m, "Nothing yet. Look for glints on the map.", 24, UI.Mute);
            var br = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(br, "Close", GameRoot.I.CloseModal, BtnStyle.Dark, 26), 200, 64);
        }
    }
}
