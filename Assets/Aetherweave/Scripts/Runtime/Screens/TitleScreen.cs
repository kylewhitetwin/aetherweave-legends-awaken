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
        public override AudioClip MusicClip { get { return Game.DB.titleMusic; } }

        RectTransform logo, art;
        Text prompt;
        readonly List<RectTransform> motes = new List<RectTransform>();
        readonly List<Vector3> moteData = new List<Vector3>();
        float started, leaving = -1f;

        public override void Build()
        {
            var db = Game.DB;
            started = Time.unscaledTime;
            var bg = UI.Cover(root, db.titleBackground != null ? db.titleBackground : db.keyArt, new Color(0.55f, 0.5f, 0.62f, 1f));
            art = bg.rectTransform;
            var shade = UI.Image(root, Color.white, UI.White, "Shade");
            UI.Fill(shade.rectTransform);
            var g = shade.gameObject.AddComponent<UIGradient>();
            g.top = new Color(0.049f, 0.041f, 0.034f, 0.35f); g.bottom = new Color(0.049f, 0.041f, 0.034f, 0.92f);

            // embers
            var rng = new System.Random(7);
            for (int i = 0; i < 40; i++)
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
            if (db.titleLogo != null)
            {
                var li = UI.Image(logo, Color.white, db.titleLogo, "Art"); li.preserveAspect = true; UI.Fill(li.rectTransform);
            }
            else
            {
                var glow = UI.Image(logo, new Color(1f, 0.72f, 0.3f, 0.35f), UI.Soft, "Glow");
                UI.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 420));
                var t = UI.Text(logo, db.gameTitle.ToUpperInvariant(), 150, UI.Gold, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                UI.Shadow(t, 8);
                var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color32(60, 28, 8, 255); o.effectDistance = new Vector2(3, -3);
                UI.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1500, 180));
                var line = UI.Image(logo, UI.Gold, UI.White, "Rule");
                UI.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(760, 3));
                var gemL = UI.Image(logo, UI.Gold, UI.Diamond, "Gem"); UI.Place(gemL.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(26, 26));
                var s = UI.Text(logo, db.titleSubtitle, 56, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Italic);
                UI.Shadow(s, 4);
                UI.Place(s.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(1200, 80));
            }

            prompt = UI.Text(root, "Tap to begin", 40, UI.Ink, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UI.Shadow(prompt, 3);
            UI.Place(prompt.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(800, 60));
            var info = UI.Text(root, "Player " + Game.Save.playerName + "  ·  ID " + Account.PlayerId + "  ·  v" + Application.version, 20, UI.Mute, TextAnchor.LowerRight);
            UI.Place(info.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), new Vector2(1000, 30));

            var hit = UI.Image(root, new Color(0, 0, 0, 0), null, "Tap");
            UI.Fill(hit.rectTransform);
            UI.Click(hit, Begin, false);
        }

        void Begin()
        {
            if (leaving >= 0) return;
            leaving = Time.unscaledTime;
            AudioManager.I.Sfx("reveal5");
        }

        public override void OnKey(KeyCode k) { if (k == KeyCode.Return || k == KeyCode.Space) Begin(); }

        public override void Update()
        {
            if (logo == null) return;
            float t = Time.unscaledTime;
            float intro = Mathf.Clamp01((t - started) / 1.2f);
            float e = 1 - Mathf.Pow(1 - intro, 3);
            logo.localScale = Vector3.one * (0.85f + 0.15f * e + Mathf.Sin(t * 1.2f) * 0.008f);
            art.localScale = Vector3.one * (1.06f + Mathf.Sin(t * 0.15f) * 0.03f);
            if (prompt != null) prompt.color = new Color(1, 1, 1, intro * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 1.8f))));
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
                float k = Mathf.Clamp01((t - leaving) / 0.45f);
                logo.localScale = Vector3.one * (1f + k * 0.25f);
                var cg = root.GetComponent<CanvasGroup>();
                if (cg == null) cg = root.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 1 - k;
                if (k >= 1) { leaving = float.MaxValue; GameRoot.I.Navigate(ScreenId.Home); }
            }
        }
    }
}
