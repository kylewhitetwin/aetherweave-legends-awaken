using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>
    /// Your birthday party in Your Room (RoomParty has the rules): the guests behind a laid table, a garland above, the wish, and the year
    /// bundle. Muse painted the garland, table, food and reeds (Resources/Hearth/Party, cut and laid out by Tools/art/party/from_muse.py).
    /// </summary>
    public partial class YourRoomScreen
    {
        class PartyGuest { public CharacterData c; public RectTransform rt; public Vector2 at; public float tall, x; }
        readonly List<PartyGuest> party = new List<PartyGuest>();
        RectTransform partyBox, partySay, partyCheer; readonly List<Image> puffs = new List<Image>(); float wishAt = -1f; bool gave;

        static Texture2D Prop(string name) { return Resources.Load<Texture2D>("Hearth/Party/" + name); }

        static RawImage Raw(Transform parent, string name, Color tint)
        {
            var r = UI.Node(name, parent).gameObject.AddComponent<RawImage>(); r.texture = Prop(name); r.color = tint; r.raycastTarget = false; return r;
        }

        static float Shape(RawImage r) { return r.texture != null && r.texture.width > 0 ? r.texture.height / (float)r.texture.width : 0.15f; }

        // where they stand with 1 to 6 guests, tallest first, across 1280
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static readonly float[][] seats =
        {
            new float[] { 640 }, new float[] { 440, 840 }, new float[] { 320, 960, 640 }, new float[] { 230, 1050, 500, 780 }, new float[] { 170, 1110, 400, 880, 640 }, new float[] { 150, 1090, 842, 372, 684, 536 },
        };

        void Party()
        {
            if (partyBox != null) Object.Destroy(partyBox.gameObject);
            if (chip != null) Object.Destroy(chip.gameObject); chip = null;
            CloseCard(); party.Clear(); puffs.Clear(); wishAt = -1f; gave = false; partySay = partyCheer = null; partyOn = true;
            if (bundle != null) Object.Destroy(bundle.gameObject); bundle = null;   // it is on the table
            partyBox = UI.Fill(UI.Node("Party", root)); partyBox.SetSiblingIndex(1);   // over the room, under the way back and the title
            var veil = UI.Image(partyBox, new Color(0, 0, 0, 0.001f), UI.White, "Veil"); UI.Fill(veil.rectTransform); veil.raycastTarget = true;   // the room waits behind the table
            float f = H / 720f, wide = Mathf.Clamp(W / (1280f * f), 1f, 1.22f); var dim = night ? new Color(0.84f, 0.82f, 0.86f, 1f) : Color.white;
            var garland = Raw(partyBox, "garland", dim); UI.Place(garland.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(W, W * Shape(garland)));
            // the tall ones stand at the sides and behind, the small ones in front in the middle
            var guests = RoomParty.Guests();
            guests.Sort((a, b) => { int d = HearthScene.Tall(b).CompareTo(HearthScene.Tall(a)); return d != 0 ? d : string.CompareOrdinal(a.id, b.id); });
            if (guests.Count > seats.Length) guests.RemoveRange(seats.Length, guests.Count - seats.Length);
            for (int i = 0; i < guests.Count; i++)
            {
                var c = guests[i]; float cm = HearthScene.Tall(c);
                float size = Mathf.Lerp(296f, 410f, cm > 0f ? Mathf.InverseLerp(120f, 200f, cm) : 0.7f) * f;
                float x = W * 0.5f + (seats[guests.Count - 1][i] - 640f) * f * wide;
                var g = new PartyGuest { c = c, x = x };
                g.rt = Figure(partyBox, c, x, 126f * f, size, () => PartySpeak(g)); g.at = g.rt.anchoredPosition; g.tall = size;
                party.Add(g);
            }
            var table = Raw(partyBox, "table", dim); UI.Place(table.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, 172f * f), new Vector2(W, W * Shape(table)));   // its far edge stays put, the cloth runs off the screen
            var food = Raw(partyBox, "food", dim); UI.Place(food.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 112f * f), new Vector2(1140f * f, 1140f * f * Shape(food)));
            if (RoomParty.Count > 0 && RoomParty.Wished) Bundle(partyBox, RoomParty.Count, new Vector2(0.5f, 0), new Vector2(575f * f, 112f * f), 125f * f, dim);
            PartyButtons();
            if (party.Count > 0) PartySpeak(party[party.Count - 1]);
        }

        bool partyOn;

        void PartyButtons()
        {
            if (!RoomParty.Wished)
            {
                var b = UI.Button(partyBox, "Make a wish", MakeWish, BtnStyle.Gold, 32); b.name = "Wish";
                UI.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(390, 104));
                return;
            }
            var bye = UI.Button(partyBox, "See you later", LeaveTable, BtnStyle.Dark, 30);
            UI.Place((RectTransform)bye.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(360, 104));
        }

        void PartySpeak(PartyGuest g)
        {
            if (wishAt >= 0f || card != null) return;
            if (partySay != null) Object.Destroy(partySay.gameObject);
            string line = RoomParty.Line(g.c);
            var bubble = UI.Image(partyBox, new Color32(255, 248, 234, 246), UI.ParchmentTablet, "Bubble"); partySay = bubble.rectTransform;
            UI.Place(partySay, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(Mathf.Clamp(g.x, 380f, W - 380f), -150f), new Vector2(700, 140));
            UI.Trim(bubble, UI.Sandstone); UI.BubblePaper(bubble, 140); UI.NameTag(bubble, g.c.ShortName);
            var t = UI.Text(bubble.transform, line, 29, new Color32(42, 26, 16, 255), TextAnchor.UpperLeft, true, FontStyle.Italic);
            UI.Fill(t.rectTransform, 42, 30, 42, 16); t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = 29;
            Voice.Speak(g.c, line, VoiceMood.Happy);
        }

        void MakeWish()
        {
            if (wishAt >= 0f || RoomParty.Wished) return;
            RoomParty.Wish(); AudioManager.I.StopVoice();
            if (partySay != null) Object.Destroy(partySay.gameObject); partySay = null;
            var b = partyBox.Find("Wish"); if (b != null) Object.Destroy(b.gameObject);
            wishAt = Time.unscaledTime; gave = false;
            for (int i = 0; i < 16; i++) { var p = UI.Image(partyBox, new Color(1, 1, 1, 0), UI.Soft, "Smoke"); p.raycastTarget = false; UI.Place(p.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 130)); puffs.Add(p); }
            var plate = UI.Image(partyBox, UI.BannerRed, UI.Rounded, "Cheer"); plate.raycastTarget = false; UI.Trim(plate, UI.GoldBright); partyCheer = plate.rectTransform;
            UI.Place(partyCheer, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(960, 130));
            var t = UI.Text(plate.transform, "Happy birthday, Weaver!", 64, UI.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold); UI.Fill(t.rectTransform, 30, 6, 30, 10);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 36; t.resizeTextMaxSize = 64;
            AudioManager.I.PlayClip(CourtSounds.Cheer, 0.8f);
        }

        void UpdateParty()
        {
            if (!partyOn || partyBox == null || wishAt < 0f) return;
            float t = Time.unscaledTime - wishAt, f = H / 720f;
            for (int i = 0; i < puffs.Count; i++)
            {
                float k = (t - i * 0.21f) / 3.4f; if (k < 0f) continue; k %= 1f;
                var p = puffs[i]; if (p == null) continue;
                p.rectTransform.anchoredPosition = new Vector2((180f + Mathf.Sin(k * 5f + i) * 16f * k) * f, (222f + 400f * k) * f);
                p.rectTransform.localScale = Vector3.one * f * (0.6f + 2.4f * k);
                p.color = new Color(0.97f, 0.93f, 0.86f, 0.95f * Mathf.Min(1f, k * 9f) * Mathf.Pow(1f - k, 0.7f));
            }
            for (int i = 0; i < party.Count; i++)
            {
                float hop = t < 3.2f ? Mathf.Abs(Mathf.Sin((t - i * 0.07f) * 6.3f)) * 13f * f * Mathf.Min(1f, 3.2f - t) : 0f;
                if (party[i].rt != null) party[i].rt.anchoredPosition = party[i].at + new Vector2(0, hop);
            }
            if (t < 3.2f || gave) return;
            gave = true;
            if (partyCheer != null) Object.Destroy(partyCheer.gameObject); partyCheer = null;
            BundleCard("Put it in my room", () => { wishAt = -1f; Party(); });
        }

        /// <summary>The year bundle's card: at the party it is handed to you; later you can read it where it stands.</summary>
        void BundleCard(string button, Action then)
        {
            int n = Mathf.Max(1, RoomParty.Count);
            Card(r => Bundle(r, n, new Vector2(0, 0.5f), new Vector2(130, -118), 236f, Color.white), "Your year bundle", RoomParty.Which(n), RoomParty.About(n), null, button, then);
        }

        /// <summary>The reeds, one for each year, fanned a little, with the red cord and its jade bead. bottom middle at the spot.</summary>
        static RectTransform Bundle(Transform parent, int n, Vector2 corner, Vector2 at, float tall, Color tint, float spread = 0.62f)
        {
            var b = UI.Node("Bundle", parent); UI.Place(b, corner, new Vector2(0.5f, 0), at, new Vector2(tall * 0.8f, tall));
            int shown = Mathf.Clamp(n, 1, 13); float wide = tall * 0.12f, step = Mathf.Min(wide * 0.9f, tall * spread / shown);
            for (int i = 0; i < shown; i++)
            {
                float off = i - (shown - 1) * 0.5f;
                var r = Raw(b, "reed_" + i % 4, tint); var rt = r.rectTransform;
                UI.Place(rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(off * step, (i * 7 % 13) / 13f * tall * 0.09f), new Vector2(wide, tall * 0.88f));
                rt.localRotation = Quaternion.Euler(0, 0, -off * 16f / shown);
            }
            var cord = UI.Image(b, new Color32(184, 52, 42, 255), UI.White, "Cord"); cord.raycastTarget = false; cord.color *= tint;
            UI.Place(cord.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, tall * 0.45f), new Vector2(step * shown + wide * 0.35f, tall * 0.07f));
            var knot = Raw(b, "knot", tint); UI.Place(knot.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, tall * 0.52f), new Vector2(tall * 0.36f, tall * 0.36f * Shape(knot)));
            return b;
        }

        /// <summary>Back to the room as it always is; the pill at the corner leads to the table again.</summary>
        void LeaveTable()
        {
            partyOn = false; if (partyBox != null) Object.Destroy(partyBox.gameObject); partyBox = null; AudioManager.I.StopVoice(); CloseCard(); YearBundle();
            var plate = UI.Image(root, new Color(0.07f, 0.045f, 0.03f, 0.9f), UI.Pill, "ToParty"); UI.Trim(plate, UI.GoldBright); chip = plate.rectTransform;
            UI.Place(chip, Vector2.zero, Vector2.zero, new Vector2(36, 24), new Vector2(330, 100));
            var t = UI.Text(plate.transform, "It\u2019s your birthday", 30, UI.GoldLight, TextAnchor.MiddleCenter, false, FontStyle.Bold); t.raycastTarget = false; UI.Fill(t.rectTransform, 20, 0, 20, 2);
            UI.Click(plate, Party);
        }
    }
}
