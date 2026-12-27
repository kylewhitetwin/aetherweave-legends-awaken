using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Finding the next mission (owner, 25 Dec: "sometimes I have a hard time finding the next mission"), on the world
    /// map and on a city's map: a jade marker bobs over the next stone with a ring pulsing out round it on the ground,
    /// kept the same size on screen at any zoom, and a "Next stage" button opens its card from anywhere (owner, 27 Dec: one tap).
    /// The arrow at the frame's edge (CampaignMapView) still points the way while it is out of sight.
    /// </summary>
    public partial class CampaignMapScreen
    {
        Transform beacon, beaconRing;
        Material beaconMat, ringMat;
        UnityEngine.UI.Button nextBtn;

        Hex NextHex() { foreach (var h in hexes) if (h.next) return h; return null; }

        void BuildBeacon()
        {
            beaconMat = RenderKit.Lit(null, new Color32(70, 200, 150, 255), 0.6f);
            beacon = new GameObject("NextMarker").transform;
            beacon.SetParent(worldRoot, false);
            var tip = Piece("Tip", Meshes.Pyramid(0.16f, 0.26f), beaconMat, beacon);
            tip.transform.localRotation = Quaternion.Euler(180f, 45f, 0f);   // points down at the stone
            tip.transform.localPosition = new Vector3(0f, 0.26f, 0f);
            var cap = Piece("Cap", Meshes.Pyramid(0.16f, 0.07f), beaconMat, beacon);
            cap.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            cap.transform.localPosition = new Vector3(0f, 0.26f, 0f);
            ringMat = RenderKit.Unlit(null, new Color(0.45f, 1f, 0.78f, 0.7f), 3002);
            beaconRing = new GameObject("NextRing").transform;
            beaconRing.SetParent(worldRoot, false);
            Piece("Up", Meshes.Annulus(0.86f, 1f, 40, 1f), ringMat, beaconRing);
            var dn = Piece("Down", Meshes.Annulus(0.86f, 1f, 40, 1f), ringMat, beaconRing);
            dn.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);   // whichever way the ring's faces wind, one side shows
            beacon.gameObject.SetActive(false); beaconRing.gameObject.SetActive(false);

            nextStage = CampaignScreen.NextIndex();
            nextBtn = UI.Button(root, nextStage < 0 ? "" : "Next stage: " + Game.DB.stages[nextStage].id, OpenNext, BtnStyle.Gold, 30);
            if (TestMode.On) UI.Place(nextBtn.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 136), new Vector2(380, 100));   // clear of the test buttons
            else UI.Place(nextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(380, 100));
            if (nextStage >= 0) TutorialCoach.Mark("stage_" + Game.DB.stages[nextStage].id, nextBtn);   // the tutorial points here for 1-1
            nextBtn.gameObject.SetActive(false);
        }

        int nextStage = -1;                                      // the stage the button opens
        [AutoStaticsCleanup] static bool openNextOnArrival;      // the button led to another map: the card opens once it is up

        public static void OpenNextOnArrival() { openNextOnArrival = true; }

        /// <summary>Opens the next stage's card, wherever the view is. In the same chapter Tezca is simply there; into a new
        /// chapter he makes the journey first. A stage on another map (the city's, or the world) turns to that map.</summary>
        void OpenNext()
        {
            if (nextStage < 0 || CampaignScreen.Waiting()) return;
            var s = Game.DB.stages[nextStage];
            if (CityOf(s) != city)
            {
                city = CityOf(s); cityWalkInPending = false; openNextOnArrival = true;
                AudioManager.I.Sfx("page");
                GameRoot.I.Navigate(ScreenId.CampaignMap3D);
                return;
            }
            var h = HexFor(nextStage); var at = HexFor(tokenAt);
            if (h != null && at != null && at != h && token != null && city == null && at.chapter != h.chapter) { HopTo(h); return; }
            if (h != null)
            {
                tokenAt = nextStage; tokenShown = 1f;
                if (token != null) { token.gameObject.SetActive(true); token.localPosition = h.top + Vector3.up * 0.14f; }
                GlideTo(new Vector2(h.top.x, h.top.z), Mathf.Max(viewS, city != null ? 0.8f : ChapterS));
            }
            AudioManager.I.Sfx("choice");
            CampaignScreen.ReturnTo(ScreenId.CampaignMap3D, ScreenId.Campaign);
            CampaignScreen.Prepare(s);
        }

        void UpdateBeacon(bool risen)
        {
            if (beacon == null) return;
            var h = NextHex();
            bool busy = hops.Count > 0 || journey != null || cityWalk != null;
            bool vis = h != null && risen && !busy && h.index != tokenAt && h.t.gameObject.activeInHierarchy;
            if (vis) vis = Inside(OnPaper(h.top.x, h.top.z)) > 0.15f;
            if (beacon.gameObject.activeSelf != vis) { beacon.gameObject.SetActive(vis); beaconRing.gameObject.SetActive(vis); }
            if (nextBtn != null)
            {
                bool b = nextStage >= 0 && risen && !busy;
                if (nextBtn.gameObject.activeSelf != b) nextBtn.gameObject.SetActive(b);
                if (b && openNextOnArrival && tokenShown >= 1f) { openNextOnArrival = false; OpenNext(); return; }
            }
            if (!vis) return;
            float t = Time.unscaledTime;
            float size = Mathf.Clamp(1f / viewS, 1f, 3.2f);   // as big on screen zoomed out as in
            beacon.localScale = Vector3.one * size;
            beacon.localPosition = h.top + Vector3.up * (0.12f * size + Mathf.Abs(Mathf.Sin(t * 3f)) * 0.1f * size);
            beacon.localRotation = Quaternion.Euler(0f, t * 70f, 0f);
            RenderKit.Emit(beaconMat, new Color(0.1f, 0.55f, 0.38f) * (0.8f + 0.4f * Mathf.Sin(t * 4f)));
            float k = (t * 0.8f) % 1f;   // the ring spreads out and fades, again and again
            beaconRing.localPosition = h.top + Vector3.up * 0.01f;
            beaconRing.localScale = new Vector3(1f, 1f, 1f) * (HexR * (1.2f + k * 1.8f) * size);
            var c = ringMat.color; c.a = 0.75f * (1f - k); ringMat.color = c;
        }
    }
}
