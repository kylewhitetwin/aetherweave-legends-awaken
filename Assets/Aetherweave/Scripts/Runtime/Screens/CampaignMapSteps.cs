using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Kyle, 29 Dec: the arrows beside the mission card walk Tezca one mission back or on (the card then shows the mission he
    /// stands at, and only Play opens it), and the Act I / Act II tabs beside the map. Act II opens after the siege (Test Mode
    /// opens it): the same painted world with nothing of Act I on it. It has no missions yet.
    /// </summary>
    public partial class CampaignMapScreen
    {
        // ---------------------------------------------------------------------
        // the acts
        // ---------------------------------------------------------------------

        [AutoStaticsCleanup] static int actShown;   // 0: Act I, 1: Act II

        /// <summary>What the painted world depends on: the chapters reached, and the act shown.</summary>
        static int PaintKey() { return OpenMask() | (actShown << 20); }

        void BuildActTabs()
        {
            if (Tutorial.Active) return;
            for (int i = 0; i < 2; i++)
            {
                int act = i;
                bool open = act == 0 || Game.Act2Started;
                var b = UI.Button(root, act == 0 ? "Act I" : "Act II", () =>
                {
                    if (!open) { GameRoot.I.Toast("Act II opens after " + Game.DB.act2StartsAfter); AudioManager.I.Sfx("click", 0.8f); return; }
                    ShowAct(act);
                }, act == actShown ? BtnStyle.Gold : BtnStyle.Dark, 27);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8f, -124f - i * 106f), new Vector2(172f, 100f));
                if (!open) b.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
            }
        }

        void ShowAct(int act)
        {
            if (act == actShown || unrolling) return;
            actShown = act; city = null; cityWalkInPending = false; openNextOnArrival = false;
            savedC = Vector2.zero; savedS = 0.01f;   // the whole world first (ClampView makes it so)
            AudioManager.I.Sfx("page");
            GameRoot.I.Navigate(ScreenId.CampaignMap3D);
        }

        /// <summary>Act II's card while it has no missions.</summary>
        void BuildComingCard()
        {
            var card = UI.Panel(root); card.raycastTarget = true;
            UI.Place(card.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(760, 180));
            var t = UI.Text(card.transform, "Act II is coming", 40, UI.Gold, TextAnchor.LowerCenter, true, FontStyle.Bold);
            UI.Fill(t.rectTransform, 36, 30, 36, 88);
            var s = UI.Text(card.transform, "Its missions will stand on this map", 26, UI.Ink, TextAnchor.UpperCenter);
            UI.Fill(s.rectTransform, 36, 96, 36, 26);
        }

        // ---------------------------------------------------------------------
        // one mission back, one mission on
        // ---------------------------------------------------------------------

        int cardStage = -1;                                     // the stage the card shows: the next one, or where the arrows took him
        int cardOnArrival = -1;                                 // what it shows once he is there
        int homeStage = -1;                                     // at the capital's stone: which of its missions the arrows count from
        [AutoStaticsCleanup] static int openStage = -1;         // the card to open on the map just turned to (-1: the next stage)
        readonly UnityEngine.UI.Button[] stepBtn = new UnityEngine.UI.Button[2];
        readonly CanvasGroup[] stepGroup = new CanvasGroup[2];

        static bool OnMap(StageData s) { return s != null && s.chapter >= 0 && s.chapter < RegionAt.Length; }

        /// <summary>The mission one step on (dir 1) or back (-1) from one, on the map shown; -1 at the end. In the city: its own missions.
        /// On the world map a visit to the capital counts as one step, and gives the first mission of that visit.</summary>
        public static int StepStage(IList<StageData> st, int cur, int dir, bool inCity)
        {
            if (cur < 0 || cur >= st.Count) return -1;
            bool fromCity = OnMap(st[cur]) && CityOf(st[cur]) != null;
            int i = cur + dir;
            while (i >= 0 && i < st.Count && (!OnMap(st[i]) || (inCity ? CityOf(st[i]) == null : fromCity && CityOf(st[i]) != null))) i += dir;
            if (i < 0 || i >= st.Count) return -1;
            if (inCity || dir > 0 || CityOf(st[i]) == null) return i;
            int first = i;
            for (int k = i; k >= 0 && (!OnMap(st[k]) || CityOf(st[k]) != null); k--) if (OnMap(st[k])) first = k;
            return first;
        }

        /// <summary>Where the arrow leads: the stone he goes to, and the mission its card shows there.</summary>
        Hex StepTo(int dir, out int stage)
        {
            stage = -1;
            var at = HexFor(tokenAt); if (at == null) return null;
            int from = city == null && CityOf(at.s) != null && homeStage >= 0 ? homeStage : tokenAt;
            var st = MapStages;
            stage = StepStage(st, from, dir, city != null);
            if (stage < 0 || IsPreviewStone(stage)) { stage = -1; return null; }
            if (city != null || CityOf(st[stage]) == null) return HexFor(stage);
            // home again: of that visit's missions, the first still to do
            for (int k = stage; k < st.Count && (!OnMap(st[k]) || CityOf(st[k]) != null); k++)
                if (OnMap(st[k]) && StoneOpen(k) && !Game.Save.cleared.Contains(st[k].id)) { stage = k; break; }
            foreach (var h in hexes) if (CityOf(h.s) != null) return h;
            return null;
        }

        void BuildStepArrows()
        {
            if (Tutorial.Active) return;
            for (int i = 0; i < 2; i++)
            {
                int dir = i == 0 ? -1 : 1;
                var b = UI.Button(root, i == 0 ? "‹" : "›", () => Step(dir), BtnStyle.Dark, 54);
                UI.Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(112, 112));
                stepBtn[i] = b; stepGroup[i] = b.gameObject.AddComponent<CanvasGroup>();
                b.gameObject.SetActive(false);
            }
            PlaceCardRow();
        }

        /// <summary>The card between its arrows: in the middle, or to the left where the city's chapter picker holds the right corner.</summary>
        void PlaceCardRow()
        {
            bool left = city != null && cityChapters.Count > 1;
            var side = new Vector2(left ? 0f : 0.5f, 0f);
            if (nextCard != null) { nextCard.anchorMin = nextCard.anchorMax = side; nextCard.pivot = new Vector2(0.5f, 0f); nextCard.anchoredPosition = new Vector2(left ? 530f : 0f, 12f); }
            for (int i = 0; i < 2; i++)
            {
                if (stepBtn[i] == null) continue;
                var rt = stepBtn[i].GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = side; rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2((left ? 530f : 0f) + (i == 0 ? -450f : 450f), 46f);
            }
        }

        void ShowCard(int stage)
        {
            cardStage = stage;
            if (nextCard != null) { nextCard.gameObject.SetActive(false); Object.Destroy(nextCard.gameObject); }
            BuildNextCard();
            PlaceCardRow();
            DimArrows();
        }

        void DimArrows()
        {
            for (int i = 0; i < 2; i++)
            {
                if (stepGroup[i] == null) continue;
                int stage; var h = StepTo(i == 0 ? -1 : 1, out stage);
                stepGroup[i].alpha = h != null && StoneOpen(stage) ? 1f : 0.4f;
            }
        }

        /// <summary>An arrow: he walks (or sails) one mission back or on. While he is under way a press brings him there at once.</summary>
        void Step(int dir)
        {
            if (token == null || tokenShown < 1f || unrolling || CampaignScreen.Waiting()) return;
            if (hops.Count > 0 || journey != null || cityWalk != null) { FinishTrip(); return; }
            int stage; var to = StepTo(dir, out stage);
            if (to == null) { GameRoot.I.Toast(dir < 0 ? "This is the first mission" : "This is the last mission" + (city != null ? " here" : "")); return; }
            if (!StoneOpen(stage)) { var prev = StageBefore(stage); GameRoot.I.Toast(prev != null ? "Clear " + prev.id + " first" : "Not open yet"); AudioManager.I.Sfx("click", 0.8f); return; }
            openAfterHops = -1; openDelay = 0f;
            cardOnArrival = stage; homeStage = city == null && CityOf(to.s) != null ? stage : -1;
            if (to.index == tokenAt) return;
            if (city != null)
            {
                if (!InFocus(to)) { cityFocus = to.chapter; ApplyFocus(); }
                cityWalk = WalkTo(token.localPosition, to.top); cityWalk.to = to; cityWalk.started = true;
                return;
            }
            hops.Clear(); hops.Add(to.index);
            hopFrom = token.localPosition; hopT = 0f; journeyChecked = -1;
            SetRush(to);
        }

        static StageData StageBefore(int stage)
        {
            var st = MapStages;
            for (int i = stage - 1; i >= 0; i--) if (OnMap(st[i])) return st[i];
            return null;
        }

        /// <summary>Each frame: the arrows show once the map is up, and the card changes when he has arrived.</summary>
        void UpdateSteps(bool risen, bool busy)
        {
            if (stepBtn[0] != null)
            {
                bool on = risen && token != null && tokenShown >= 1f;
                if (stepBtn[0].gameObject.activeSelf != on) { foreach (var b in stepBtn) b.gameObject.SetActive(on); if (on) DimArrows(); }
            }
            if (busy || cardOnArrival < 0) return;
            int c = cardOnArrival; cardOnArrival = -1;
            ShowCard(c);
        }

        /// <summary>Straight over the ground between two stones, by boat wherever that crosses the sea.</summary>
        static void AddGround(Journey j, Vector3 a, Vector3 b)
        {
            var from = new Vector2(a.x / WorldW + 0.5f, a.z / WorldH + 0.5f); var to = new Vector2(b.x / WorldW + 0.5f, b.z / WorldH + 0.5f);
            int n = Mathf.Max(1, Mathf.CeilToInt(UvDist(from, to) / 0.5f));
            var pts = new List<Vector3> { a }; bool sea = false;
            for (int k = 1; k < n; k++)
            {
                var q = Vector2.Lerp(from, to, k / (float)n);
                bool wet = Land(q.x, q.y) < -0.004f && !InLake(q.x, q.y);
                var p = wet ? WorldAt(q.x, q.y) + Vector3.up * 0.02f : MapPoint(q.x, q.y);
                pts.Add(p);
                if (wet == sea) continue;
                j.segs.Add(MakeSeg(sea, pts.ToArray())); pts = new List<Vector3> { p }; sea = wet;
            }
            pts.Add(b);
            j.segs.Add(MakeSeg(sea, pts.ToArray()));
        }
    }
}
