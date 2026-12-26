using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// The 3D Lodge's city map and Find people (owner, 25 Dec).
    /// - The map is a painting of the whole city seen from above, baked once in the editor (Aetherweave > Labs >
    ///   "3D Lodge: bake the city map", with the 3D Lodge open in Play): every district is built, the city is photographed
    ///   straight down in daylight and toned like parchment, and saved to Resources/LodgeMap (city_map.png and its bounds).
    ///   Until it's baked, the old hand-drawn island maps stay.
    /// - The minimap (bigger now) shows the city around you, north up, you in the middle; heroes nearby are dots in their
    ///   element's colour, and the hero you're finding stays pinned to the edge in his direction when he's off the map.
    /// - Tap the minimap for the big map: the whole city, every hero, the places you can travel to. Tap a hero to find him,
    ///   a place to travel there.
    /// - Find people: every hero, where he is now and how far, nearest first; All / Favourites / Has new, and a search box.
    /// </summary>
    public partial class LodgeCityScreen
    {
        Texture2D cityMap;
        float cmX0, cmX1, cmZ0, cmZ1;
        const float MiniView = 75f;          // metres from you to the minimap's edge
        RectTransform miniView, miniArrow;
        RawImage miniImg;
        readonly Dictionary<Standee, Image> miniDots = new Dictionary<Standee, Image>();
        RectTransform bigMap; RectTransform bigArea; RectTransform bigPlayer;
        readonly Dictionary<Standee, Image> bigDots = new Dictionary<Standee, Image>();

        bool LoadCityMap()
        {
            cityMap = Resources.Load<Texture2D>("LodgeMap/city_map");
            var b = Resources.Load<TextAsset>("LodgeMap/city_map_bounds");
            if (cityMap == null || b == null) { cityMap = null; return false; }
            var p = b.text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length < 4) { cityMap = null; return false; }
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            cmX0 = float.Parse(p[0], ci); cmX1 = float.Parse(p[1], ci); cmZ0 = float.Parse(p[2], ci); cmZ1 = float.Parse(p[3], ci);
            return cmX1 > cmX0 && cmZ1 > cmZ0;
        }

        /// <summary>The minimap over the baked city painting: a framed window that follows you.</summary>
        void BuildCityMinimap()
        {
            var bg = UI.Image(hud, new Color32(236, 220, 186, 255), UI.ParchmentTablet != null ? UI.ParchmentTablet : UI.RoundedSmall, "Map");
            map = bg.rectTransform;
            UI.Place(map, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -86), new Vector2(MapW + 16, MapH + 16));
            UI.Trim(bg, UI.Sandstone);
            miniView = UI.Node("View", map);
            UI.Fill(miniView, 8, 8, 8, 8);
            miniView.gameObject.AddComponent<RectMask2D>();
            var imgGo = UI.Node("City", miniView);
            UI.Fill(imgGo);
            miniImg = imgGo.gameObject.AddComponent<RawImage>();
            miniImg.texture = cityMap; miniImg.raycastTarget = true;
            UI.Click(miniImg, OpenBigMap, false);
            foreach (var st in standees)
            {
                var d = UI.Image(miniView, ElementInfo.Color(st.c.element), UI.Circle, "Dot");
                d.raycastTarget = false;
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                d.rectTransform.sizeDelta = new Vector2(11, 11);
                UI.Outline(d, new Color(0.1f, 0.06f, 0.04f, 0.9f), 1);
                miniDots[st] = d;
            }
            var me = UI.Image(miniView, Color.white, UI.Triangle, "You");
            me.raycastTarget = false;
            UI.Outline(me, new Color(0.1f, 0.06f, 0.04f, 1f), 2);
            miniArrow = me.rectTransform;
            miniArrow.anchorMin = miniArrow.anchorMax = new Vector2(0.5f, 0.5f);
            miniArrow.sizeDelta = new Vector2(20, 16);
            var hint = UI.Text(map, "Tap for the map", 15, new Color(0.3f, 0.2f, 0.12f, 0.9f), TextAnchor.LowerRight, false, FontStyle.Italic);
            UI.Fill(hint.rectTransform, 12, 10, 12, 10); hint.raycastTarget = false;
            mapPlayer = miniArrow;   // the old map code reads this
        }

        void UpdateCityMinimap()
        {
            if (miniImg == null || player == null) return;
            var pp = player.position;
            float w = cmX1 - cmX0, h = cmZ1 - cmZ0;
            float vx = MiniView * 2f, vz = MiniView * 2f * (MapH / MapW);
            miniImg.uvRect = new Rect((pp.x - vx * 0.5f - cmX0) / w, (pp.z - vz * 0.5f - cmZ0) / h, vx / w, vz / h);
            miniArrow.localEulerAngles = new Vector3(0, 0, 90f - yaw);
            miniArrow.anchoredPosition = Vector2.zero;
            float hw = MapW * 0.5f - 8f, hh = MapH * 0.5f - 8f;
            foreach (var kv in miniDots)
            {
                if (kv.Key.root == null) continue;
                var d = kv.Key.root.position - pp;
                var p = new Vector2(d.x / vx * MapW, d.z / vz * MapH);
                bool t = kv.Key == goTarget;
                bool inside = Mathf.Abs(p.x) <= hw && Mathf.Abs(p.y) <= hh;
                if (!inside && t)
                {
                    // pinned to the edge in his direction
                    float k = Mathf.Min(hw / Mathf.Max(0.001f, Mathf.Abs(p.x)), hh / Mathf.Max(0.001f, Mathf.Abs(p.y)));
                    p *= k; inside = true;
                }
                kv.Value.gameObject.SetActive(inside);
                if (!inside) continue;
                kv.Value.rectTransform.anchoredPosition = p;
                kv.Value.rectTransform.sizeDelta = t ? new Vector2(20, 20) : new Vector2(11, 11);
                kv.Value.color = t ? UI.GoldBright : ElementInfo.Color(kv.Key.c.element);
            }
            if (bigMap != null && bigMap.gameObject.activeSelf) UpdateBigMap();
        }

        // ---------- the big map ----------

        Vector2 BigPos(Vector3 w)
        {
            var r = bigArea.rect;
            return new Vector2((w.x - cmX0) / (cmX1 - cmX0) * r.width - r.width * 0.5f, (w.z - cmZ0) / (cmZ1 - cmZ0) * r.height - r.height * 0.5f);
        }

        void OpenBigMap()
        {
            if (cityMap == null) return;
            if (bigMap != null) Object.Destroy(bigMap.gameObject);
            bigDots.Clear();
            var shade = UI.Image(hud, new Color(0, 0, 0, 0.72f), UI.White, "BigMap");
            bigMap = shade.rectTransform; UI.Fill(bigMap);
            shade.raycastTarget = true;
            UI.Click(shade, CloseBigMap, false);
            var hudRect = hud.rect;
            float aspect = (cmX1 - cmX0) / (cmZ1 - cmZ0);
            float hMax = hudRect.height - 170f, wMax = hudRect.width - 160f;
            float bh = Mathf.Min(hMax, wMax / aspect), bw = bh * aspect;
            var frame = UI.Image(bigMap, new Color32(236, 220, 186, 255), UI.ParchmentTablet != null ? UI.ParchmentTablet : UI.RoundedSmall, "Frame");
            UI.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(bw + 28, bh + 28));
            UI.Trim(frame, UI.Sandstone);
            frame.raycastTarget = true;   // taps on the map don't close it
            var img = UI.Node("City", frame.transform).gameObject.AddComponent<RawImage>();
            img.texture = cityMap; img.raycastTarget = false;
            bigArea = img.rectTransform;
            UI.Place(bigArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(bw, bh));
            var title = UI.Text(bigMap, "Tonatitlan", 40, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UI.Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(800, 60));
            UI.Shadow(title, 3);
            var note = UI.Text(bigMap, "Tap a hero to find him, or a place to travel there.", 21, UI.GoldLight, TextAnchor.MiddleCenter);
            UI.Place(note.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(900, 30));
            var close = UI.Button(bigMap, "Close", CloseBigMap, BtnStyle.Dark, 22);
            UI.Place(close.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(150, 56));
            var find = UI.Button(bigMap, "Find people", () => { CloseBigMap(); ShowGoTo(); }, BtnStyle.Gold, 22);
            UI.Place(find.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(220, 56));

            // the places you can travel to, as small labels
            bool canGo = CanFastTravel;
            foreach (var d in TravelDests())
            {
                var dd = d;
                var lab = UI.Text(bigArea, d.name, 15, new Color(0.24f, 0.14f, 0.08f, 1f), TextAnchor.MiddleCenter, false, FontStyle.Bold);
                lab.rectTransform.anchorMin = lab.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                lab.rectTransform.anchoredPosition = BigPos(d.at) + new Vector2(0, 14);
                lab.rectTransform.sizeDelta = new Vector2(180, 22);
                var ow = lab.gameObject.AddComponent<Outline>(); ow.effectColor = new Color(1f, 0.95f, 0.82f, 0.85f); ow.effectDistance = new Vector2(1.5f, -1.5f);
                var pin = UI.Image(bigArea, new Color(0.55f, 0.18f, 0.12f, 1f), UI.Diamond, "Pin");
                pin.rectTransform.anchorMin = pin.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                pin.rectTransform.anchoredPosition = BigPos(d.at); pin.rectTransform.sizeDelta = new Vector2(10, 10);
                pin.raycastTarget = false;
                if (canGo)
                {
                    lab.raycastTarget = true;
                    UI.Click(lab, () => { CloseBigMap(); GameRoot.I.StartCoroutine(Travel(dd)); }, false);
                }
                else lab.raycastTarget = false;
            }
            foreach (var st in standees)
            {
                var pick = st;
                var hit = UI.Image(bigArea, new Color(0, 0, 0, 0.004f), UI.Circle, "Hero");
                hit.rectTransform.anchorMin = hit.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                hit.rectTransform.sizeDelta = new Vector2(40, 40);
                hit.raycastTarget = true;
                var dot = UI.Image(hit.transform, ElementInfo.Color(st.c.element), UI.Circle, "Dot");
                dot.raycastTarget = false;
                UI.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
                UI.Outline(dot, new Color(0.1f, 0.06f, 0.04f, 1f), 2);
                UI.Click(hit, () => { CloseBigMap(); SetGoTo(pick); GameRoot.I.Toast("Finding " + pick.c.ShortName); }, false);
                bigDots[st] = dot;
            }
            var me = UI.Image(bigArea, Color.white, UI.Triangle, "You");
            me.raycastTarget = false;
            UI.Outline(me, new Color(0.1f, 0.06f, 0.04f, 1f), 2);
            bigPlayer = me.rectTransform;
            bigPlayer.anchorMin = bigPlayer.anchorMax = new Vector2(0.5f, 0.5f);
            bigPlayer.sizeDelta = new Vector2(24, 20);
            UpdateBigMap();
        }

        void UpdateBigMap()
        {
            if (bigArea == null || player == null) return;
            foreach (var kv in bigDots)
            {
                if (kv.Key.root == null || kv.Value == null) continue;
                var holder = (RectTransform)kv.Value.transform.parent;
                holder.anchoredPosition = BigPos(kv.Key.root.position);
                bool t = kv.Key == goTarget;
                kv.Value.color = t ? UI.GoldBright : ElementInfo.Color(kv.Key.c.element);
                kv.Value.rectTransform.sizeDelta = t ? new Vector2(24, 24) : new Vector2(16, 16);
            }
            bigPlayer.anchoredPosition = BigPos(player.position);
            bigPlayer.localEulerAngles = new Vector3(0, 0, 90f - yaw);
            bigPlayer.SetAsLastSibling();
        }

        void CloseBigMap()
        {
            if (bigMap != null) Object.Destroy(bigMap.gameObject);
            bigMap = null; bigArea = null; bigDots.Clear();
        }

        // ---------- Find people ----------

        int findFilter;          // 0 all, 1 favourites, 2 has new
        string findSearch = "";

        /// <summary>Where a hero is right now, in words: his own place in his hours, else the nearest named place.</summary>
        string WhereIs(Standee s)
        {
            HeroCityHours.Entry e;
            if (HeroCityHours.Current(Game.Card(s.c.id), out e) && !string.IsNullOrEmpty(e.place)) return "At " + e.place;
            var p = s.root.position;
            string best = null; float bd = float.MaxValue;
            foreach (var d in TravelDests())
            {
                float dd = (new Vector2(d.at.x - p.x, d.at.z - p.z)).sqrMagnitude;
                if (dd < bd) { bd = dd; best = d.name; }
            }
            if (best == null) return "";
            if (best.StartsWith("The ")) best = "the " + best.Substring(4);
            return (bd < 30f * 30f ? "At " : "Near ") + best;
        }

        bool HasNew(CharacterData c)
        {
            if (Game.Unread(c) > 0) return true;
            foreach (var o in InviteOptions(c.id)) if (string.IsNullOrEmpty(o.why) && !o.seen) return true;
            return false;
        }

        /// <summary>Find people: every hero, where he is and how far, nearest first. Find puts the guide on him.</summary>
        void ShowGoTo()
        {
            var m = GameRoot.I.Modal(1100);
            GameRoot.ModalTitle(m, "Find people");
            var bar = Widgets.Row(m, 60, 12);
            string[] names = { "All", "Favourites", "Has new" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                UI.Size(UI.Button(bar, names[i], () => { findFilter = k; GameRoot.I.CloseModal(); ShowGoTo(); }, findFilter == i ? BtnStyle.Gold : BtnStyle.Dark, 21), 180, 54);
            }
            var search = AccountScreen.TextField(bar, findSearch, "Search a name", 24);
            UI.Size(search, -1, 54, 1);
            var listBox = UI.Node("List", m);
            UI.Size(listBox, -1, Mathf.Min(620f, hud.rect.height - 360f));
            var content = UI.Scroll(listBox, 8, 6);
            var pp = player != null ? player.position : Vector3.zero;
            var list = standees.Where(s => s.root != null).OrderBy(s => (s.root.position - pp).sqrMagnitude).ToList();
            var rows = new List<KeyValuePair<Standee, GameObject>>();
            foreach (var st in list)
            {
                if (findFilter == 1 && !Game.Save.liked.Contains(st.c.id)) continue;
                if (findFilter == 2 && !HasNew(st.c)) continue;
                var pick = st;
                var row = UI.Panel(content, st == goTarget ? UI.Panel2 : UI.PanelColor, false);
                UI.Trim(row, st == goTarget ? UI.GoldBright : UI.Sandstone, true);
                UI.Size(row, -1, 84);
                var face = UI.Image(row.transform, Color.white, st.c.GetPortrait(0), "Face"); face.preserveAspect = true; face.raycastTarget = false;
                UI.Place(face.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(66, 66));
                var dist = Mathf.RoundToInt(new Vector2(st.root.position.x - pp.x, st.root.position.z - pp.z).magnitude);
                var nm = UI.Text(row.transform, st.c.ShortName + (HasNew(st.c) ? "   <size=17><color=#ff8a9a><b>new</b></color></size>" : ""), 25, UI.Ink, TextAnchor.LowerLeft, false, FontStyle.Bold);
                UI.Fill(nm.rectTransform, 92, 8, 330, 42);
                var wh = UI.Text(row.transform, WhereIs(st), 19, UI.Mute, TextAnchor.UpperLeft);
                UI.Fill(wh.rectTransform, 92, 44, 330, 6);
                var dt = UI.Text(row.transform, dist + " m", 22, UI.GoldLight, TextAnchor.MiddleRight, false, FontStyle.Bold);
                UI.Place(dt.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-196, 0), new Vector2(110, 40));
                var b = UI.Button(row.transform, st == goTarget ? "Finding ✓" : "Find", () => { GameRoot.I.CloseModal(); SetGoTo(pick); }, st == goTarget ? BtnStyle.Gold : BtnStyle.Dark, 21);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(170, 56));
                rows.Add(new KeyValuePair<Standee, GameObject>(st, row.gameObject));
            }
            if (rows.Count == 0)
            {
                var e = UI.Text(content, findFilter == 1 ? "No favourite heroes here yet. Heart a hero on his page." : "Nobody has anything new right now.", 22, UI.Mute);
                UI.Size(e, -1, 60);
            }
            UI.AddScrollBar(content);
            // the search filters the rows as you type
            Action<string> apply = q =>
            {
                findSearch = q ?? "";
                string t = findSearch.Trim().ToLowerInvariant();
                foreach (var r in rows) r.Value.SetActive(t.Length == 0 || r.Key.c.displayName.ToLowerInvariant().Contains(t));
            };
            search.onValueChanged.AddListener(q => apply(q));
            apply(findSearch);
            var brow = GameRoot.ButtonRow(m);
            if (goTarget != null) UI.Size(UI.Button(brow, "Stop finding", () => { GameRoot.I.CloseModal(); SetGoTo(null); }, BtnStyle.Dark), 240, 60);
            UI.Size(UI.Button(brow, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
        }

        // ---------- baking the map (editor) ----------

        /// <summary>
        /// Builds every district, photographs the city straight down in daylight, tones it like parchment and writes
        /// Resources/LodgeMap/city_map.png and city_map_bounds.txt (editor only; Aetherweave > Labs > "3D Lodge: bake the
        /// city map" calls it with the 3D Lodge open in Play). Returns what it did.
        /// </summary>
        public string BakeCityMap()
        {
#if UNITY_EDITOR
            if (world == null) return "Open the 3D Lodge first.";
            // every district, shown
            foreach (var d in districts)
            {
                if (!d.built)
                {
                    d.built = true; d.root.gameObject.SetActive(true);
                    int before = torches.Count;
                    d.build(d.root);
                    SpawnDistrictFolk(d);
                    for (int i = before; i < torches.Count; i++) d.lights.Add(torches[i]);
                }
                d.root.gameObject.SetActive(true); d.shown = true;
                if (d.far != null) d.far.gameObject.SetActive(false);
            }
            // the area: every district, the island and the travel spots
            float x0 = -70f, x1 = 70f, z0 = -125f, z1 = 115f;
            foreach (var d in districts) { x0 = Mathf.Min(x0, d.near.x); x1 = Mathf.Max(x1, d.near.x + d.near.width); z0 = Mathf.Min(z0, d.near.y); z1 = Mathf.Max(z1, d.near.y + d.near.height); }
            foreach (var t in TravelDests()) { x0 = Mathf.Min(x0, t.at.x - 20f); x1 = Mathf.Max(x1, t.at.x + 20f); z0 = Mathf.Min(z0, t.at.z - 20f); z1 = Mathf.Max(z1, t.at.z + 20f); }
            x0 -= 10f; x1 += 10f; z0 -= 10f; z1 += 10f;
            float w = x1 - x0, h = z1 - z0;
            int pw = 2048, ph = Mathf.RoundToInt(2048f * h / w);
            if (ph > 2048) { ph = 2048; pw = Mathf.RoundToInt(2048f * w / h); }
            // daylight from straight above, no fog
            bool fogWas = RenderSettings.fog; var ambWas = RenderSettings.ambientLight; var modeWas = RenderSettings.ambientMode;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.6f, 0.56f);
            float sunWas = sceneLight != null ? sceneLight.intensity : 0f; var sunRot = sceneLight != null ? sceneLight.transform.rotation : Quaternion.identity;
            if (sceneLight != null) { sceneLight.intensity = 1.15f; sceneLight.transform.rotation = Quaternion.Euler(70f, 30f, 0f); }
            var camGo = new GameObject("MapCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = h * 0.5f; cam.aspect = w / h;
            cam.transform.position = new Vector3((x0 + x1) * 0.5f, 400f, (z0 + z1) * 0.5f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.nearClipPlane = 1f; cam.farClipPlane = 900f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.28f, 0.46f, 0.5f);
            var rt = new RenderTexture(pw, ph, 24);
            cam.targetTexture = rt;
            cam.Render();
            var was = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0); tex.Apply();
            RenderTexture.active = was;
            cam.targetTexture = null; Object.Destroy(camGo); rt.Release();
            RenderSettings.fog = fogWas; RenderSettings.ambientLight = ambWas; RenderSettings.ambientMode = modeWas;
            if (sceneLight != null) { sceneLight.intensity = sunWas; sceneLight.transform.rotation = sunRot; }
            UpdateDistricts(0f, true);   // back to only the districts near you

            // toned like parchment: levels, a little less colour, warm, darker at the edges
            var px = tex.GetPixels32();
            var lum = new int[256];
            foreach (var c in px) lum[(c.r * 30 + c.g * 59 + c.b * 11) / 100]++;
            int lo = 0, hi = 255, acc = 0, n = px.Length;
            for (int i = 0; i < 256; i++) { acc += lum[i]; if (acc > n * 0.02f) { lo = i; break; } }
            acc = 0;
            for (int i = 255; i >= 0; i--) { acc += lum[i]; if (acc > n * 0.01f) { hi = i; break; } }
            float span = Mathf.Max(30f, hi - lo);
            var paper = new Color(0.93f, 0.86f, 0.72f);
            for (int y = 0; y < ph; y++)
                for (int x = 0; x < pw; x++)
                {
                    int i = y * pw + x;
                    var c = (Color)px[i];
                    c.r = Mathf.Clamp01((c.r * 255f - lo) / span); c.g = Mathf.Clamp01((c.g * 255f - lo) / span); c.b = Mathf.Clamp01((c.b * 255f - lo) / span);
                    float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    var sep = new Color(l * 0.98f + 0.04f, l * 0.86f + 0.03f, l * 0.66f + 0.02f);
                    c = Color.Lerp(c, sep, 0.42f);
                    c = Color.Lerp(c, new Color(c.r * paper.r, c.g * paper.g, c.b * paper.b), 0.5f);
                    float ex = Mathf.Min(x, pw - 1 - x) / (pw * 0.08f), ey = Mathf.Min(y, ph - 1 - y) / (ph * 0.08f);
                    float edge = Mathf.Clamp01(Mathf.Min(ex, ey));
                    c *= Mathf.Lerp(0.72f, 1f, edge);
                    c.a = 1f;
                    px[i] = c;
                }
            tex.SetPixels32(px); tex.Apply();
            var dir = System.IO.Path.Combine(Application.dataPath, "Aetherweave/Resources/LodgeMap");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "city_map.png"), tex.EncodeToPNG());
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "city_map_bounds.txt"), x0.ToString("0.##", ci) + " " + x1.ToString("0.##", ci) + " " + z0.ToString("0.##", ci) + " " + z1.ToString("0.##", ci));
            Object.Destroy(tex);
            return "Baked the city map: " + pw + "x" + ph + ", x " + x0.ToString("0") + " to " + x1.ToString("0") + ", z " + z0.ToString("0") + " to " + z1.ToString("0") + ". Reopen the 3D Lodge to see it.";
#else
            return "Only in the editor.";
#endif
        }
    }
}
