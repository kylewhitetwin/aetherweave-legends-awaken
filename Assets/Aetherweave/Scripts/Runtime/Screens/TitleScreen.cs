using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>The title page shown at startup: key art, the logo, drifting embers and "Tap to begin".</summary>
    public class TitleScreen : GameScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override MusicTrack Music { get { return MusicTrack.Home; } }
        public override AudioClip MusicClip { get { return Game.DB.TitleMusic; } }

        RectTransform logo, art;
        Text prompt;
        readonly List<RectTransform> motes = new List<RectTransform>();
        readonly List<Vector3> moteData = new List<Vector3>();
        float started, leaving = -1f;
        bool paintedTitle;
        TitleIntro intro;
        CanvasGroup tabletGroup;
        TitleGate gate;
        bool IntroPlaying { get { return intro != null && !intro.Done; } }

        public override void Build()
        {
            var db = Game.DB;
            started = Time.unscaledTime;
            // the title fills the whole screen, past the notch: the art reaches every edge and the logo sits in the true centre
            var ins = ScreenFit.Insets;
            root.offsetMin = new Vector2(-ins.x, -ins.y); root.offsetMax = new Vector2(ins.z, ins.w);
            // the painted Sunweaver title (Resources/Title/title_sunweaver: the wordmark over Tonatitlan at dawn; owner's pick,
            // 20 Dec) carries its own lettering, so the drawn logo and the pennants are left out. The Game Database's Title
            // Background overrides it; without either, the temple at sunrise with the drawn logo, then the key art.
            var painted = db.titleBackground == null ? Resources.Load<Sprite>("Title/title_sunweaver") : null;
            var backdrop = db.titleBackground != null ? db.titleBackground : painted != null ? painted : Resources.Load<Sprite>("Title/title_temple");
            var bg = UI.Cover(root, backdrop != null ? backdrop : db.keyArt, painted != null ? Color.white : backdrop != null ? new Color(0.9f, 0.86f, 0.8f, 1f) : new Color(0.82f, 0.74f, 0.64f, 1f));
            art = bg.rectTransform;
            paintedTitle = painted != null;
            if (paintedTitle)
            {
                var fx = TitleFX.Attach(bg);   // sun pulse, the glint on the gold, corner sparks, platform shimmer
                // the first time this launch: "The Sunwheel Turns" opening (a tap skips it)
                if (!TitleIntro.Shown) intro = TitleIntro.Play(bg, fx);
            }
            var shade = UI.Image(root, Color.white, UI.White, "Shade");
            UI.Fill(shade.rectTransform);
            var g = shade.gameObject.AddComponent<UIGradient>();
            // the painted title shows at its full brightness (Kyle, 29 Dec: the button outshone it); its bar carries its own dark
            g.top = new Color(0.09f, 0.07f, 0.06f, 0.2f); g.bottom = new Color(0.09f, 0.07f, 0.06f, 0.88f);

            shade.gameObject.SetActive(painted == null);
            // red woven temple banners hanging at both edges (not over the painted title)
            if (painted == null)
            {
                Relic.Pennant(root, new Vector2(0, 1), new Vector2(110, 0), new Vector2(120, 520));
                Relic.Pennant(root, new Vector2(1, 1), new Vector2(-110, 0), new Vector2(120, 520));
            }

            // embers (the painted title has its own sparks)
            var rng = new System.Random(7);
            for (int i = 0; i < (paintedTitle ? 0 : 40); i++)
            {
                var m = UI.Image(root, new Color(1f, 0.75f, 0.35f, 0.6f), UI.Soft, "Mote");
                m.raycastTarget = false;
                float sz = 10 + (float)rng.NextDouble() * 26;
                UI.Place(m.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(sz, sz));
                motes.Add(m.rectTransform);
                moteData.Add(new Vector3((float)rng.NextDouble() * 1920f, (float)rng.NextDouble(), 0.03f + (float)rng.NextDouble() * 0.06f));
            }

            logo = UI.Node("Logo", root);
            UI.Place(logo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1400, 360));
            if (painted != null) { }   // the wordmark is in the art
            else if (db.titleLogo != null)
            {
                var li = UI.Image(logo, Color.white, db.titleLogo, "Art"); li.preserveAspect = true; UI.Fill(li.rectTransform);
            }
            else
            {
                var glow = UI.Image(logo, new Color(1f, 0.72f, 0.3f, 0.35f), UI.Soft, "Glow");
                UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 420));
                // the sun-disc medallion behind the name, turning slowly
                var sun = Relic.Sun(logo, 400, 4f);
                sun.anchoredPosition = new Vector2(0, 50);
                foreach (var im in sun.GetComponentsInChildren<Image>()) im.color = new Color(im.color.r, im.color.g, im.color.b, im.color.a * 0.55f);
                // carved gold lettering with the aether thread woven through it
                var t = UI.Text(logo, db.gameTitle.ToUpperInvariant(), 150, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                var tg = t.gameObject.AddComponent<UIGradient>(); tg.top = UI.GoldBright; tg.bottom = UI.GoldDeep;
                UI.Shadow(t, 8);
                var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color32(60, 28, 8, 255); o.effectDistance = new Vector2(3, -3);
                UI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1500, 180));
                var thread = Relic.AetherThread(logo, 1240, 38, 9);
                thread.anchoredPosition = new Vector2(0, 30);
                thread.SetSiblingIndex(t.transform.GetSiblingIndex());   // behind the lettering, so the name stays readable
                var line = UI.Image(logo, UI.Gold, UI.White, "Rule");
                UI.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(760, 3));
                var gemL = UI.Image(logo, UI.Gold, UI.Diamond, "Gem"); UI.Place(gemL.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(26, 26));
                var s = UI.Text(logo, db.titleSubtitle, 56, UI.Ink, TextAnchor.MiddleCenter, true, FontStyle.Italic);
                UI.Shadow(s, 4);
                UI.Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(1200, 80));
            }

            // "Tap to begin": Muse's carved bar, which slides open and splits on the tap (TitleGate); the obsidian tablet stands in without her picture
            gate = TitleGate.Build(root, UI.ByDevice("Tap to begin", "Click to begin"), paintedTitle ? 150 : 200);
            if (gate == null)
            {
                var tablet = Relic.Tablet(root, new Vector2(560, 110));
                tabletGroup = tablet.gameObject.AddComponent<CanvasGroup>();   // hidden while the opening plays
                UI.Place(tablet.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, paintedTitle ? 150 : 200), new Vector2(560, 110));   // lower under the painted title, clear of its subtitle
                var crown = Relic.Sun(tablet.transform, 64, 10f);
                crown.anchorMin = crown.anchorMax = new Vector2(0.5f, 1f); crown.anchoredPosition = new Vector2(0, 6);
                prompt = UI.Text(tablet.transform, UI.ByDevice("Tap to begin", "Click to begin"), 46, UI.Parchment, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                UI.Shadow(prompt, 3);
                UI.Fill(prompt.rectTransform, 10, 8, 10, 4);
            }
            // player ID and version on a small stepped plaque
            string infoText = "Player " + Game.Save.playerName + "  ·  ID " + Account.PlayerId + "  ·  v" + Application.version;
            var plaque = Relic.Tablet(root, new Vector2(Mathf.Max(360, infoText.Length * 11 + 60), 46), true);
            UI.Place(plaque.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), plaque.rectTransform.sizeDelta);
            var info = UI.Text(plaque.transform, infoText, 20, UI.Parchment, TextAnchor.MiddleCenter);
            UI.Fill(info.rectTransform, 14, 0, 14, 0);

            var hit = UI.Image(root, new Color(0, 0, 0, 0), null, "Tap");
            UI.Fill(hit.rectTransform);
            UI.Click(hit, Begin, false);
        }

        void Begin()
        {
            if (IntroPlaying) { intro.Skip(); return; }   // the first tap finishes the opening
            if (leaving >= 0) { if (gate != null) gate.Leave(); return; }   // a second tap goes straight in
            leaving = Time.unscaledTime;
            var e = Game.DB != null ? Game.DB.Sound("reveal5") : null; AudioManager.I.PlayClip(Resources.Load<AudioClip>("Audio/UI/title_begin"), e != null ? e.volume : 1f);   // its own sound, not the summon's conch (Kyle, 2 Jan 2027)
            if (gate != null) gate.Leave();
        }

        public override void OnKey(KeyCode k) { if (k == KeyCode.Return || k == KeyCode.Space) Begin(); }

        public override void Update()
        {
            if (logo == null) return;
            float t = Time.unscaledTime;
            float introK = Mathf.Clamp01((t - started) / 1.2f);
            float e = 1 - Mathf.Pow(1 - introK, 3);
            logo.localScale = Vector3.one * (0.85f + 0.15f * e + Mathf.Sin(t * 1.2f) * 0.008f);
            art.localScale = Vector3.one * (paintedTitle ? 1.02f + Mathf.Sin(t * 0.15f) * 0.01f : 1.06f + Mathf.Sin(t * 0.15f) * 0.03f);
            float shown = intro == null ? 1f : intro.Finish;
            if (tabletGroup != null) tabletGroup.alpha = shown;
            if (gate != null && shown > 0.4f && introK > 0.3f) gate.Show();
            if (prompt != null) prompt.color = new Color(UI.Parchment.r, UI.Parchment.g, UI.Parchment.b, introK * shown * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 1.8f))));
            for (int i = 0; i < motes.Count; i++)
            {
                var d = moteData[i];
                float y = Mathf.Repeat(d.y + t * d.z, 1f);
                motes[i].anchoredPosition = new Vector2(d.x + Mathf.Sin(t * 0.7f + i) * 30f, y * 1180f - 60f);
                var img = motes[i].GetComponent<Image>();
                if (img != null) img.color = new Color(1f, 0.75f, 0.35f, 0.55f * Mathf.Sin(y * Mathf.PI));
            }
            if (leaving >= 0)
            {
                float k = Mathf.Clamp01((t - leaving) / (gate != null ? 0.9f : 0.45f));
                logo.localScale = Vector3.one * (1f + k * 0.25f);
                if (paintedTitle) art.localScale = Vector3.one * (1.02f + k * 0.08f);   // the art carries the logo: it swells as you go in
                if (gate != null) return;   // the gate fades the title and opens Home
                var cg = root.GetComponent<CanvasGroup>();
                if (cg == null) cg = root.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 1 - k;
                if (k >= 1) { leaving = float.MaxValue; GameRoot.I.Navigate(ScreenId.Home); }
            }
        }
    }
}
