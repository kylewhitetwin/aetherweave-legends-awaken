using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// Your room in the palace (Kyle, 1 Jan 2027; tried in the mockup first): the room's own painting by day and night, with eight of your
    /// keepsakes on the sill, hanging in the window and on the ledge, your favourites in frames, all the keepsakes behind the wooden shelf,
    /// and now and then somebody who drops by (YourRoom).
    /// </summary>
    public partial class YourRoomScreen : GameScreen
    {
        public override AudioClip MusicClip { get { return HearthSounds.Music("Your Room"); } }
        public override AudioClip PlaceSound { get { return HearthSounds.Place("Your Room"); } }

        // places on the painting, 1280 by 720 from its top left: the middle of the thing and the line it stands on (or hangs from)
        struct Spot { public float x, y; public bool hangs; public Spot(float x, float y, bool hangs = false) { this.x = x; this.y = y; this.hangs = hangs; } }
        [NoAutoStaticsCleanup] static readonly Spot[] spots =
        {
            new Spot(640, 106, true), new Spot(490, 429), new Spot(577, 429), new Spot(664, 429), new Spot(751, 429), new Spot(838, 429), new Spot(770, 106, true), new Spot(1232, 492),
        };
        const float Tall = 78f;

        // the painted part of each keepsake's picture, so it stands on its feet (shares of the picture, from its bottom left)
        [NoAutoStaticsCleanup] static readonly Dictionary<string, Rect> painted = new Dictionary<string, Rect>
        {
            { "ari", new Rect(0.031f, 0.025f, 0.916f, 0.477f) }, { "aurelian", new Rect(0.027f, 0.008f, 0.945f, 0.859f) }, { "bartholomew", new Rect(0.031f, 0.008f, 0.938f, 0.674f) },
            { "bram", new Rect(0.031f, 0.008f, 0.938f, 0.727f) }, { "brannoc", new Rect(0.295f, 0.006f, 0.410f, 0.861f) }, { "breno", new Rect(0.074f, 0.008f, 0.850f, 0.859f) },
            { "caelum", new Rect(0.152f, 0.008f, 0.695f, 0.859f) }, { "corin", new Rect(0.012f, 0.008f, 0.961f, 0.211f) }, { "cuica", new Rect(0.174f, 0.008f, 0.654f, 0.859f) },
            { "durgan", new Rect(0.102f, 0.029f, 0.787f, 0.838f) }, { "elden", new Rect(0.031f, 0.008f, 0.938f, 0.441f) }, { "finn", new Rect(0.021f, 0.008f, 0.957f, 0.859f) },
            { "garrick", new Rect(0.260f, 0.008f, 0.480f, 0.859f) }, { "griff", new Rect(0.031f, 0.021f, 0.938f, 0.596f) }, { "hector", new Rect(0.350f, 0.012f, 0.301f, 0.855f) },
            { "hildergrant", new Rect(0.188f, 0.008f, 0.594f, 0.859f) }, { "ishan", new Rect(0.012f, 0.008f, 0.977f, 0.580f) }, { "jasper", new Rect(0.027f, 0.107f, 0.945f, 0.785f) },
            { "kael", new Rect(0.357f, 0.008f, 0.285f, 0.859f) }, { "kemmet", new Rect(0.346f, 0.008f, 0.295f, 0.859f) }, { "kesh", new Rect(0.188f, 0.008f, 0.625f, 0.859f) },
            { "kusi", new Rect(0.031f, 0.008f, 0.938f, 0.422f) }, { "lanu", new Rect(0.137f, 0.008f, 0.725f, 0.859f) }, { "lin", new Rect(0.252f, 0.008f, 0.496f, 0.859f) },
            { "lucien", new Rect(0.178f, 0.016f, 0.645f, 0.852f) }, { "lumen", new Rect(0.012f, 0.012f, 0.977f, 0.645f) }, { "marrek", new Rect(0.021f, 0.008f, 0.957f, 0.746f) },
            { "nilo", new Rect(0.084f, 0.016f, 0.832f, 0.852f) }, { "noct", new Rect(0.012f, 0.008f, 0.977f, 0.373f) }, { "ollin", new Rect(0.137f, 0.008f, 0.727f, 0.859f) },
            { "ozric", new Rect(0.146f, 0.016f, 0.707f, 0.852f) }, { "pip", new Rect(0.176f, 0.008f, 0.648f, 0.859f) }, { "pizo", new Rect(0.199f, 0.008f, 0.602f, 0.859f) },
            { "renzo", new Rect(0.152f, 0.008f, 0.695f, 0.859f) }, { "reyn", new Rect(0.178f, 0.008f, 0.645f, 0.859f) }, { "rowan", new Rect(0.031f, 0.008f, 0.938f, 0.443f) },
            { "tavi", new Rect(0.031f, 0.008f, 0.938f, 0.836f) }, { "tezca", new Rect(0.344f, 0.008f, 0.312f, 0.859f) }, { "thane", new Rect(0.229f, 0.021f, 0.543f, 0.840f) },
            { "toma", new Rect(0.150f, 0.006f, 0.699f, 0.863f) }, { "tzayul", new Rect(0.031f, 0.008f, 0.938f, 0.254f) }, { "vesper", new Rect(0.236f, 0.008f, 0.525f, 0.859f) },
            { "xico", new Rect(0.150f, 0.008f, 0.699f, 0.859f) },
            // from the town (TownGifts)
            { "town_nets", new Rect(0.041f, 0.008f, 0.916f, 0.859f) },
            { "town_baskets", new Rect(0.045f, 0.008f, 0.908f, 0.859f) },
            { "town_water", new Rect(0.031f, 0.008f, 0.938f, 0.576f) },
            { "town_garlands", new Rect(0.250f, 0.008f, 0.500f, 0.859f) },
            { "town_supper", new Rect(0.031f, 0.008f, 0.938f, 0.646f) },
            { "town_turkeys", new Rect(0.133f, 0.008f, 0.734f, 0.859f) },
            { "town_traders", new Rect(0.152f, 0.008f, 0.693f, 0.859f) },
            { "town_blankets", new Rect(0.031f, 0.008f, 0.938f, 0.623f) },
            { "town_atole", new Rect(0.078f, 0.008f, 0.842f, 0.859f) },
            { "town_gate", new Rect(0.074f, 0.008f, 0.852f, 0.859f) },
            { "town_moss", new Rect(0.119f, 0.008f, 0.762f, 0.859f) },
            { "town_bigwords", new Rect(0.031f, 0.008f, 0.938f, 0.857f) },
            { "town_monster", new Rect(0.031f, 0.008f, 0.938f, 0.824f) },
            { "town_kiln", new Rect(0.031f, 0.008f, 0.938f, 0.594f) },
            { "town_dance", new Rect(0.031f, 0.008f, 0.938f, 0.602f) },
        };

        float W, H; RectTransform stage, card, guest, chip, bundle; HearthScene player; CharacterData visitor; bool away; int said; Color tone = Color.white; bool night;

        public override void Build()
        {
            W = root.rect.width > 300f ? root.rect.width : 1920f; H = root.rect.height > 300f ? root.rect.height : 1080f;
            card = guest = chip = bundle = null; player = null; away = false;
            YourRoom.Enter();
            var time = HearthCity.Time; night = time == HearthPlaces.Time.Night || time == HearthPlaces.Time.Dusk;
            float k = Mathf.Max(W / 1280f, H / 720f), spare = 720f * k - H;
            var window = UI.Fill(UI.Node("Window", root)); window.gameObject.AddComponent<RectMask2D>();
            stage = UI.Node("Room", window);
            UI.Place(stage, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -0.2f * spare), new Vector2(1280, 720));   // on a narrow screen the lamp at the left goes, not the ledge
            stage.localScale = Vector3.one * k;
            Color light; Rect uv; var art = HearthScene.Backdrop("Your Room", "", time, out light, out uv);
            if (art != null) { var raw = UI.Node("Art", stage).gameObject.AddComponent<RawImage>(); raw.texture = art; raw.uvRect = uv; raw.color = light; raw.raycastTarget = false; UI.Fill(raw.rectTransform); }
            tone = night ? new Color(0.76f, 0.76f, 0.84f, 1f) : Color.Lerp(Color.white, light, 0.5f);
            Frames(); Mural(); Things(); YearBundle(); Shelf();
            var back = UI.Button(root, "‹ City", () => { if (player == null || !player.Playing) GameRoot.I.Navigate(ScreenId.HearthMap); }, BtnStyle.Dark, 30);
            UI.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -16), new Vector2(210, 100));
            var plate = UI.Image(root, new Color(0.07f, 0.045f, 0.03f, 0.84f), UI.Pill, "Title"); plate.raycastTarget = false;
            UI.Place(plate.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(262, -16), new Vector2(330, 100));
            var t = UI.Text(plate.transform, "Your Room", 36, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(t.rectTransform, 20, 0, 20, 2);
            partyOn = false; partyBox = null; bool festive = RoomParty.On;
            visitor = festive ? null : YourRoom.Visitor();
            if (festive) { Party(); if (Game.Save.roomMet != Game.Today) { Game.Save.roomMet = Game.Today; Game.Commit(); } }
            if (visitor != null) { Guest(); if (Game.Save.roomMet != Game.Today) { Game.Save.roomMet = Game.Today; Game.Commit(); } }
        }

        static RectTransform At(RectTransform r, float x, float y, Vector2 pivot, float w, float h) { return UI.Place(r, new Vector2(0, 1), pivot, new Vector2(x, -y), new Vector2(w, h)); }

        // ---------- what stands about ----------

        /// <summary>A keepsake, without the empty edge of its picture, as large as fits.</summary>
        public static void Keepsake(RectTransform holder, string id, Vector2 pivot, float w, float h, Color tint)
        {
            var tex = Resources.Load<Texture2D>("Keepsakes/" + id);
            if (tex == null) { var d = UI.Image(holder, UI.Gold, UI.Diamond, "Picture"); d.raycastTarget = false; UI.Place(d.rectTransform, pivot, pivot, Vector2.zero, new Vector2(h * 0.6f, h * 0.6f)); return; }
            Rect r; if (!painted.TryGetValue(id, out r)) r = new Rect(0, 0, 1, 1);
            float shape = r.width * tex.width / Mathf.Max(1f, r.height * tex.height), high = Mathf.Min(h, w / Mathf.Max(0.01f, shape));
            var pic = UI.Node("Picture", holder).gameObject.AddComponent<RawImage>(); pic.texture = tex; pic.uvRect = r; pic.color = tint; pic.raycastTarget = false;
            UI.Place(pic.rectTransform, pivot, pivot, Vector2.zero, new Vector2(high * shape, high));
        }

        void Things()
        {
            var shelf = YourRoom.Shelf();
            for (int i = 0; i < spots.Length; i++)
            {
                var c = shelf[i]; if (c == null) continue;
                int place = i; var s = spots[i]; var pivot = new Vector2(0.5f, s.hangs ? 1f : 0f);
                var hit = UI.Image(stage, new Color(0, 0, 0, 0.001f), UI.White, "Keepsake_" + c.Key);
                At(hit.rectTransform, s.x, s.y, pivot, 80, Tall + 4f);
                if (s.hangs) { var cord = UI.Image(stage, new Color32(91, 67, 43, 255), UI.White, "Cord"); cord.raycastTarget = false; At(cord.rectTransform, s.x, 64, new Vector2(0.5f, 1), 2.4f, s.y - 60f); hit.transform.SetAsLastSibling(); }
                else { var shade = UI.Image(hit.transform, new Color(0, 0, 0, 0.5f), UI.Soft, "Shade"); shade.raycastTarget = false; UI.Place(shade.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(84, 20)); }
                bool lamp = night && c.Key == "toma";   // Ming's lantern is lit after dark
                if (lamp) { var glow = UI.Image(hit.transform, new Color(1f, 0.67f, 0.28f, 0.8f), UI.Soft, "Glow"); glow.raycastTarget = false; UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190, 190)); }
                Keepsake(hit.rectTransform, c.Key, pivot, 78, Tall, lamp ? Color.white : tone);
                if (YourRoom.IsNew(c)) New(hit.transform, new Vector2(1, 1), new Vector2(-8, 2));
                UI.Click(hit, () => Read(c, place));
            }
        }

        /// <summary>The picture you painted with Nilo leans on the wall under the window (Kyle, 1 Jan).</summary>
        void Mural()
        {
            if (mural != null) Object.Destroy(mural); mural = null; var p = NilosMural.Shown; if (p == null) return; mural = MuralScreen.Load(p.id + "_art", true); if (mural == null) return;
            var hit = UI.Image(stage, new Color32(66, 38, 20, 255), UI.White, "Mural"); At(hit.rectTransform, 690, 560, new Vector2(0.5f, 0), 190, 121); var shade = UI.Image(stage, new Color(0, 0, 0, 0.55f), UI.Soft, "Shade"); shade.raycastTarget = false; At(shade.rectTransform, 690, 561, new Vector2(0.5f, 0.5f), 240, 26); hit.transform.SetAsLastSibling();
            var edge = UI.Image(hit.transform, new Color32(139, 88, 46, 255), UI.White, "Edge"); edge.raycastTarget = false; UI.Fill(edge.rectTransform, 2, 2, 2, 2); var art = UI.Node("Art", hit.transform).gameObject.AddComponent<RawImage>(); art.texture = mural; art.color = tone; art.raycastTarget = false; UI.Fill(art.rectTransform, 6, 6, 6, 6);
            UI.Click(hit, () => { if (player != null && player.Playing) return; var next = NilosMural.After(p.id); Card(r => { var f = UI.Node("Picture", r).gameObject.AddComponent<RawImage>(); f.texture = mural; f.raycastTarget = false; UI.Place(f.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(206, 129)); },
                p.title, "You painted it with Nilo", "It stands where the morning light finds it.", next == null || next == p ? (Action)null : () => { NilosMural.Show(next.id); GameRoot.I.Navigate(ScreenId.YourRoom); }); });
        }
        Texture2D mural;
        public override void OnClose() { if (mural != null) Object.Destroy(mural); mural = null; }

        static void New(Transform p, Vector2 corner, Vector2 at)
        {
            var tag = UI.Image(p, UI.BannerRed, UI.Pill, "New"); tag.raycastTarget = false; UI.Trim(tag, UI.GoldBright);
            UI.Place(tag.rectTransform, corner, new Vector2(0.5f, 0.5f), at, new Vector2(46, 21));
            var t = UI.Text(tag.transform, "New", 16, UI.Parchment, TextAnchor.MiddleCenter, false, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 2, 0, 2, 1);
        }

        void Frames()
        {
            var l = YourRoom.Favourites(3);
            for (int i = 0; i < l.Count; i++)
            {
                var c = l[i];
                var frame = UI.Image(stage, UI.GoldDeep, UI.White, "Frame_" + c.id); At(frame.rectTransform, 989, 162 + i * 82, new Vector2(0.5f, 0.5f), 66, 66);
                var edge = UI.Image(frame.transform, UI.Obsidian, UI.White, "Edge"); edge.raycastTarget = false; UI.Fill(edge.rectTransform, 4, 4, 4, 4); edge.gameObject.AddComponent<RectMask2D>();
                var el = ElementInfo.Color(c.element); var ground = UI.Image(edge.transform, new Color(el.r * 0.36f, el.g * 0.36f, el.b * 0.36f, 1f), UI.White, "Ground"); ground.raycastTarget = false; UI.Fill(ground.rectTransform, 1, 1, 1, 1);
                var art = UI.Image(edge.transform, Color.white, null, "Art"); art.raycastTarget = false; Widgets.FrameFace(art, c, 58f); art.color = tone;
                UI.Click(frame, () => Card(r => { var f = UI.Node("Face", r); UI.Place(f, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(180, 180)); f.gameObject.AddComponent<RectMask2D>(); var a = UI.Image(f, Color.white, null, "Art"); a.raycastTarget = false; Widgets.FrameFace(a, c, 180f); },
                    c.ShortName, "One of your favourites", "Choose who hangs here on your profile.", null));
            }
        }

        /// <summary>The year bundle stands by the window once you have a reed.</summary>
        void YearBundle()
        {
            if (RoomParty.Count == 0) return;
            var hit = UI.Image(stage, new Color(0, 0, 0, 0.001f), UI.White, "YearBundle"); bundle = hit.rectTransform; At(hit.rectTransform, 946, 548, new Vector2(0.5f, 0), 100, 150);
            var shade = UI.Image(hit.transform, new Color(0, 0, 0, 0.5f), UI.Soft, "Shade"); shade.raycastTarget = false; UI.Place(shade.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(112, 28));
            var jar = Raw(hit.transform, "jar", tone); UI.Place(jar.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(78, 83));   // a clay jar on the floor by the window: its back, the reeds, then its front
            Bundle(hit.transform, RoomParty.Count, new Vector2(0.5f, 0), new Vector2(0, 40), 112f, tone, 0.3f);
            var front = Raw(hit.transform, "jar_front", tone); UI.Place(front.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(78, 83));
            UI.Click(hit, () => { if (player == null || !player.Playing) BundleCard("Close", null); });
        }

        /// <summary>The wooden shelf in the painting holds all of them.</summary>
        void Shelf()
        {
            int have = 0, all = 0; foreach (var c in Game.OwnedCharacters()) if (Keepsakes.Of(c) != null) { all++; if (Keepsakes.Has(c)) have++; }
            foreach (var f in TownGifts.All) { all++; if (TownGifts.Has(f)) have++; }
            var hit = UI.Image(stage, new Color(0, 0, 0, 0.001f), UI.White, "AllKeepsakes"); At(hit.rectTransform, 225, 204, new Vector2(0.5f, 1), 124, 212);
            var plate = UI.Image(hit.transform, new Color(0.07f, 0.045f, 0.03f, 0.9f), UI.Pill, "Plate"); plate.raycastTarget = false;
            UI.Place(plate.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(128, 44));
            var t = UI.Text(plate.transform, "All keepsakes\n" + have + " of " + all, 16, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold); UI.Fill(t.rectTransform, 4, 1, 4, 2);
            bool more = false; var shown = YourRoom.Shelf(); foreach (var t2 in YourRoom.News()) if (!shown.Exists(x => x != null && x.Key == t2.Key)) more = true;
            if (more) New(hit.transform, new Vector2(1, 0), new Vector2(-6, 46));
            UI.Click(hit, () => { foreach (var n in YourRoom.News()) YourRoom.Saw(n); CloseCard(); KeepsakesUI.Show(); });
        }

        // ---------- the small card at the foot ----------

        void CloseCard() { if (card != null) Object.Destroy(card.gameObject); card = null; }

        void Card(Action<RectTransform> picture, string name, string from, string line, Action swap, string closes = "Close", Action closed = null)
        {
            CloseCard(); if (guest != null) SeeOff();
            var box = UI.Panel(root); box.raycastTarget = true; card = box.rectTransform;
            UI.Place(card, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(1060, 350));
            picture(card);
            var t = UI.Text(card, name, 36, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold); Row(t.rectTransform, 246, -22, 40, 52); t.resizeTextForBestFit = true; t.resizeTextMinSize = 22; t.resizeTextMaxSize = 36;
            var f = UI.Text(card, from, 26, UI.Mute, TextAnchor.MiddleLeft); Row(f.rectTransform, 246, -74, 40, 36);
            var l = UI.Text(card, line, 29, UI.Ink, TextAnchor.UpperLeft); Row(l.rectTransform, 246, -116, 44, 96); l.resizeTextForBestFit = true; l.resizeTextMinSize = 20; l.resizeTextMaxSize = 29;
            if (swap != null) { var s = UI.Button(card, "Put something else here", () => swap(), BtnStyle.Gold, 28); UI.Place((RectTransform)s.transform, Vector2.zero, Vector2.zero, new Vector2(246, 24), new Vector2(430, 100)); }
            var x = UI.Button(card, closes, () => { CloseCard(); if (closed != null) closed(); }, closed != null ? BtnStyle.Gold : BtnStyle.Dark, 28); UI.Place((RectTransform)x.transform, Vector2.zero, Vector2.zero, new Vector2(swap != null ? 692 : 246, 24), new Vector2(closed != null ? 360 : 220, 100));
            AudioManager.I.Sfx("choice");
        }

        static void Row(RectTransform r, float left, float top, float right, float height)
        {
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1); r.offsetMin = new Vector2(left, top - height); r.offsetMax = new Vector2(-right, top);
        }

        void Read(YourRoom.Thing c, int place)
        {
            if (player != null && player.Playing) return;
            YourRoom.Saw(c);
            Card(r => { var h = UI.Node("Holder", r); UI.Place(h, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(190, 190)); Keepsake(h, c.Key, new Vector2(0.5f, 0.5f), 190, 190, Color.white); },
                c.Name, c.From, c.Line, () => KeepsakesUI.Show(other => { YourRoom.Saw(other); YourRoom.Put(place, other); GameRoot.I.Navigate(ScreenId.YourRoom); }));
        }

        // ---------- somebody drops by ----------

        /// <summary>A hero on his feet at a spot of the screen, his body's middle on x.</summary>
        static RectTransform Figure(Transform parent, CharacterData c, float x, float y, float size, Action tap)
        {
            var own = Game.Owned(c.id); int costume = own != null ? own.costume : 0;
            var portrait = c.GetPortrait(costume); var cut = portrait != null ? Resources.Load<Sprite>("HomeCutouts/" + portrait.name) : null;
            var body = HearthFit.Body(portrait != null ? portrait.name : null);
            var stand = UI.Node("Stand_" + c.id, parent); stand.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(Mathf.RoundToInt(size * 0.09f), y > 0f ? Mathf.RoundToInt(size * 0.05f) : 0);
            var art = cut != null ? HomeScreen.CutoutArt(stand, cut, c.GetTint(costume)) : UI.FadedArt(stand, portrait, c.GetTint(costume));
            UI.Fill(art.rectTransform);
            UI.Place(stand, Vector2.zero, new Vector2(0.5f, 0), new Vector2(x - ((body.x + body.y) * 0.5f - 0.5f) * size, y), new Vector2(size, size));
            UI.Click(art, tap);
            return stand;
        }

        void Guest()
        {
            if (guest != null) Object.Destroy(guest.gameObject); if (chip != null) Object.Destroy(chip.gameObject); chip = null; away = false;
            CloseCard();
            var c = visitor; guest = UI.Fill(UI.Node("Guest", root));
            Action talk = null; Figure(guest, c, W * 0.46f, 0f, Mathf.Min(H * 0.74f, 820f), () => { if (talk != null) talk(); });
            var scene = YourRoom.Scene(c);
            var bubble = UI.Image(guest, new Color32(255, 248, 234, 240), UI.ParchmentTablet, "Bubble"); bubble.raycastTarget = true;
            var words = UI.Text(bubble.transform, "", 29, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, true, FontStyle.Italic);
            Action speak = () =>
            {
                string line = Birthdays.IsHis(c.FormGroup, Game.Clock) ? Birthdays.Greeting(c) : HearthCity.Line(c, HearthCity.Get("room"), HearthDay.Roll("room:line") % 97 + said++);
                words.text = line; Voice.Speak(c, line, VoiceMood.Happy);
            };
            UI.Place(bubble.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 136), new Vector2(900, 150)); UI.Trim(bubble, UI.Sandstone); UI.BubblePaper(bubble, 150); UI.NameTag(bubble, c.ShortName);
            UI.Fill(words.rectTransform, 46, 32, 46, 18); words.resizeTextForBestFit = true; words.resizeTextMinSize = 20; words.resizeTextMaxSize = 29;
            talk = speak; UI.Click(bubble, speak, false);
            var go = UI.Button(guest, "Spend time" + (scene != null ? "  (new)" : ""), () => SpendTime(c), BtnStyle.Gold, 30);
            UI.Place((RectTransform)go.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-190, 18), new Vector2(360, 104));
            var bye = UI.Button(guest, "See you later", SeeOff, BtnStyle.Dark, 30);
            UI.Place((RectTransform)bye.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(190, 18), new Vector2(360, 104));
            speak();
        }

        /// <summary>He steps aside so you can look about; he stays the day, and his picture brings him back.</summary>
        void SeeOff()
        {
            if (player != null && player.Playing) return;
            if (guest != null) Object.Destroy(guest.gameObject); guest = null; away = true;
            if (chip != null) Object.Destroy(chip.gameObject);
            var c = visitor; var plate = UI.Image(root, new Color(0.07f, 0.045f, 0.03f, 0.9f), UI.Pill, "Guest"); UI.Trim(plate, UI.GoldBright); chip = plate.rectTransform;
            UI.Place(chip, Vector2.zero, Vector2.zero, new Vector2(36, 24), new Vector2(330, 100));
            var ring = UI.Image(plate.transform, UI.GoldBright, UI.Circle, "Face"); ring.raycastTarget = false; UI.Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(84, 84));
            var w = UI.Image(ring.transform, UI.Obsidian, UI.Circle, "Window"); w.raycastTarget = false; UI.Fill(w.rectTransform, 3, 3, 3, 3); w.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = UI.Image(w.transform, Color.white, null, "Art"); art.raycastTarget = false; Widgets.FrameFace(art, c, 78f);
            var t = UI.Text(plate.transform, c.ShortName, 30, UI.Ink, TextAnchor.MiddleLeft, false, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 106, 0, 20, 2); t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 30;
            UI.Click(plate, Guest);
        }

        public override void Update() { UpdateParty(); }

        void SpendTime(CharacterData c)
        {
            HearthDay.Looked(c);
            var scene = YourRoom.Scene(c, true);   // the one he came for, straight away; else whatever he offers
            if (scene != null && !LodgeCityScreen.InviteSpentToday) { GameRoot.I.StartCoroutine(Play(c, scene)); return; }
            HearthScene.ShowInvites(c, () => LodgeCityScreen.InviteOptions(c.id), o => GameRoot.I.StartCoroutine(Play(c, o)), p => GameRoot.I.StartCoroutine(Play(c, p)));
        }

        IEnumerator Play(CharacterData c, LodgeCityScreen.InviteOption o)
        {
            if (player != null && player.Playing) yield break;
            var p = player = new HearthScene(); var pair = o as LodgeCityScreen.PairOption;
            yield return pair != null ? p.PlayPair(c, pair) : p.Play(c, o);
            if (p.Finished && root != null && GameRoot.I.CurrentId == ScreenId.YourRoom) GameRoot.I.Navigate(ScreenId.YourRoom);
        }
    }
}
