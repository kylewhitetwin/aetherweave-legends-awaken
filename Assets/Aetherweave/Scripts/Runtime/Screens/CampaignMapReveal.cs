using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// War room, step 4: a newly reached chapter inks itself in. The war room remembers which chapters it has shown
    /// (PlayerPrefs aw_war_seen). When you come back having reached a new one, the map opens as you last saw it, the
    /// camera glides over the blank paper, the coast, its ripples and the land's wash spread out from the region's
    /// heart like ink soaking into paper, and then the land rises and its miniatures and hexes pop up. Tap to skip.
    /// The first visit ever just shows everything reached so far (no reveal).
    /// Also here: coming back to the war room after a battle that was started from it.
    /// </summary>
    public partial class CampaignMapScreen
    {
        const string SeenKey = "aw_war_seen";

        /// <summary>The Home button, and Back on a phone.</summary>
        public static void Leave()
        {
            CampaignScreen.Return3D = ScreenId.Campaign;
            GameRoot.I.Navigate(ScreenId.Home);
        }

        /// <summary>Opening the map from anywhere but a battle: straight to the city's own map when the next stage is in one.</summary>
        public static void Arrive()
        {
            openNextOnArrival = false; actShown = 0;
            int i = CampaignScreen.NextIndex();
            if (previewAll || i < 0) return;
            city = CityOf(Game.DB.stages[i]); cityWalkInPending = false;
        }

        readonly List<int> revealing = new List<int>();
        Texture2D revealTex;
        Color32[] livePx, afterPx;
        List<int>[] buckets;
        int bucketsDone;
        int revealPhase;                    // 0 none, 1 waiting for the map, 2 camera, 3 ink, 4 rising, 5 done
        float revealT, revealRise = 1f, revealFrame;
        Vector2 revealLookFrom, revealLookTo; float revealDistFrom;
        const int Buckets = 48;

        /// <summary>Before the parchment is made: which chapters are new since the last visit. For those, the map is
        /// painted twice (as it was, and as it is now) and the difference sorted by when the ink reaches each pixel.</summary>
        void PrepareReveal()
        {
            revealing.Clear(); revealPhase = 0; revealRise = 1f;
            int open = OpenMask();
            int seen = PlayerPrefs.HasKey(SeenKey) ? PlayerPrefs.GetInt(SeenKey, 1) : open;
            int fresh = open & ~seen;
            if (fresh == 0) { PlayerPrefs.SetInt(SeenKey, open | seen); PlayerPrefs.Save(); return; }
            for (int c = 0; c < chapterOpen.Length; c++) if ((fresh & (1 << c)) != 0) revealing.Add(c);
            if (world3D) { revealRise = 0f; revealPhase = 1; return; }   // the 3D world inks in by itself (MakeBlank)
            int W, H;
            afterPx = PaintParchment(quality, out W, out H);
            foreach (var c in revealing) chapterOpen[c] = false;
            var before = PaintParchment(quality, out W, out H);
            foreach (var c in revealing) chapterOpen[c] = true;
            // which pixels change, and when the ink gets there: outward from the region's heart, with a ragged front
            buckets = new List<int>[Buckets];
            for (int b = 0; b < Buckets; b++) buckets[b] = new List<int>();
            for (int y = 0; y < H; y++)
            {
                float v = (y + 0.5f) / H;
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    var a = before[i]; var z = afterPx[i];
                    if (a.r == z.r && a.g == z.g && a.b == z.b) continue;
                    float u = (x + 0.5f) / W, d = 9f;
                    foreach (var c in revealing) d = Mathf.Min(d, new Vector2((u - RegionAt[c].x) * Aspect, v - RegionAt[c].y).magnitude);
                    float t = d / 0.34f + (Mathf.PerlinNoise(u * 16f, v * 16f) - 0.5f) * 0.3f;
                    buckets[Mathf.Clamp((int)(Mathf.Clamp01(t) * (Buckets - 1)), 0, Buckets - 1)].Add(i);
                }
            }
            livePx = before;
            revealTex = new Texture2D(W, H, TextureFormat.RGBA32, false);   // no mipmaps: it is updated as the ink spreads
            revealTex.SetPixels32(livePx);
            revealTex.Apply(false, false);
            revealTex.wrapMode = TextureWrapMode.Clamp;
            revealTex.anisoLevel = quality >= 1 ? 4 : 1;
            bucketsDone = 0;
            revealRise = 0f;
            revealPhase = 1;
        }

        bool Revealing(int chapter) { return revealPhase > 0 && revealPhase < 5 && revealing.Contains(chapter); }

        /// <summary>The reveal, step by step, once the map is open. Returns true while it has the camera.</summary>
        bool UpdateReveal(float dt, bool risen)
        {
            if (revealPhase == 0 || revealPhase == 5) return false;
            // a tap skips to the end
            if (revealPhase >= 2 && Input.GetMouseButtonDown(0)) { FinishInk(); revealRise = 1f; ApplyLand(99f); EndReveal(); return false; }
            switch (revealPhase)
            {
                case 1:
                    if (!risen) return false;
                    revealPhase = 2; revealT = 0f;
                    revealLookFrom = viewC; revealDistFrom = viewS; viewGoing = false; glideV = Vector2.zero;
                    var c = WorldAt(RegionAt[revealing[0]].x, RegionAt[revealing[0]].y);
                    revealLookTo = new Vector2(c.x, c.z);
                    GameRoot.I.Toast("A new land: " + Game.DB.ChapterName(revealing[0]));
                    return true;
                case 2:
                    revealT += dt / 1.0f;
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(revealT));
                    viewC = Vector2.Lerp(revealLookFrom, revealLookTo, e);
                    viewS = Mathf.Lerp(revealDistFrom, 0.42f, e);   // a region's view: the overview painting is sharp enough here
                    if (revealT >= 1f) { revealPhase = 3; revealT = 0f; AudioManager.I.Sfx("page"); }
                    return true;
                case 3:
                    revealT += dt / 2.6f;
                    // the texture is sent to the screen every other frame (it is big); each time, the next stretch of ink
                    revealFrame += 1f;
                    if (world3D) { if (((int)revealFrame & 1) == 0 || revealT >= 1f) ShowBlank(Mathf.Clamp01(revealT)); if (revealT >= 1f) { revealPhase = 4; revealT = 0f; } return true; }
                    int upTo = Mathf.Min(Buckets, Mathf.CeilToInt(Mathf.Clamp01(revealT) * Buckets));
                    if (((int)revealFrame & 1) == 0 || revealT >= 1f)
                    {
                        if (CopyBuckets(upTo)) { revealTex.SetPixels32(livePx); revealTex.Apply(false, false); }
                    }
                    if (revealT >= 1f) { FinishInk(); revealPhase = 4; revealT = 0f; }
                    return true;
                case 4:
                    revealRise = Mathf.Min(1f, revealRise + dt / 1.4f);
                    ApplyLand(99f);
                    if (revealRise >= 1f) EndReveal();
                    return true;
            }
            return false;
        }

        bool CopyBuckets(int upTo)
        {
            bool any = false;
            for (; bucketsDone < upTo; bucketsDone++) { foreach (var i in buckets[bucketsDone]) livePx[i] = afterPx[i]; any = true; }
            return any;
        }

        void FinishInk()
        {
            if (world3D && blankTex != null) { ShowBlank(1f); return; }
            if (revealTex == null) return;
            CopyBuckets(Buckets);
            revealTex.SetPixels32(livePx); revealTex.Apply(false, false);
        }

        void EndReveal()
        {
            revealPhase = 5;
            PlayerPrefs.SetInt(SeenKey, OpenMask() | (PlayerPrefs.HasKey(SeenKey) ? PlayerPrefs.GetInt(SeenKey, 1) : 0));
            PlayerPrefs.Save();
            if (world3D) return;
            // this is now the map for the run (no mipmaps, which is fine at this size)
            if (parchTex != null && parchTex != revealTex) Object.Destroy(parchTex);
            parchTex = revealTex; parchQuality = quality; parchMask = PaintKey();
            afterPx = null; livePx = null; buckets = null;
            RefreshTileTextures();   // every tile wears the new overview until its sharp painting is redone
        }
    }
}
