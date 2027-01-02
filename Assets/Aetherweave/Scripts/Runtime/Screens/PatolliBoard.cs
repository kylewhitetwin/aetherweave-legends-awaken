using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The event map's board (owner, 21 Dec: the patolli board became the event's map). The festival's missions are
    /// laid round the cross: each act (a story, then its battles) runs out along arms I-III with a Trial on the rounded
    /// tip; arm IV is the festival grounds (the event store, the mini-game); the shrine on the centre pyramid shows the
    /// event's progress. Tap a square: the beans are thrown (the number of squares he will move, up to five), Tezca
    /// hops there along the track, and the square opens: a mission's card (the event screen's own), the store or
    /// the mini-game. After a battle the game comes back here.
    /// </summary>
    public partial class PatolliScreen
    {
        // the centre pyramid: three tiers (half widths in squares, tops above the mat)
        const float T1Half = 0.96f, T2Half = 0.6f, T3Half = 0.22f;
        const float T1Top = MatTop + 0.13f, T2Top = MatTop + 0.27f, T3Top = MatTop + 0.45f;
        const float TileH = 0.035f;

        class Node { public Vector3 pos; public int stage = -1; }   // stage: the tile on this square (-1: none)
        enum Spot { Mission, Store, Game, Shrine }
        class Tile
        {
            public Spot kind; public EventMission m; public int node;
            public Transform t; public Material mat;
            public bool open, cleared, next, trial, story;
            public int number, order;
            public string title;
            public RectTransform label; public CanvasGroup labelGroup;
        }
        readonly List<Node> track = new List<Node>();
        readonly List<Tile> tiles = new List<Tile>();
        Tile TileAt(int node) { foreach (var t in tiles) if (t.node == node) return t; return null; }

        [AutoStaticsCleanup] static int tokenAt = -1;          // the square Tezca stands on (kept for the session, per event)
        [AutoStaticsCleanup] static string tokenEvent;
        Transform token;
        int tokenNode = -1;
        float tokenShown;
        readonly List<int> hops = new List<int>();   // track nodes still to hop to
        float hopT, hopLen = 0.34f; Vector3 hopFrom;
        int openAfterHops = -1; float openDelay, squash;
        RectTransform labelLayer;
        readonly List<RectTransform> chapterLabels = new List<RectTransform>();
        readonly List<Vector3> chapterLabelAt = new List<Vector3>();
        readonly LabelDeclutter declutter = new LabelDeclutter();

        bool Busy { get { return beanT >= 0f || hops.Count > 0 || openAfterHops >= 0; } }

        static Vector3 ArmDir(int arm)
        {
            switch (arm) { case 0: return Vector3.back; case 1: return Vector3.right; case 2: return Vector3.forward; default: return Vector3.left; }
        }
        /// <summary>Across the arm, toward the next arm round the cross (the side of its way back).</summary>
        static Vector3 ArmSide(int arm) { var d = ArmDir(arm); return new Vector3(-d.z, 0f, d.x); }
        static Vector3 ArmSquare(int arm, int k, int lane) { return ArmDir(arm) * (Sq * (1.5f + k)) + ArmSide(arm) * (0.5f * Sq * lane); }

        // ---------------------------------------------------------------------
        // building the board
        // ---------------------------------------------------------------------

        void BuildBoard()
        {
            labelLayer = UI.Fill(UI.Node("TileLabels", root));
            labelLayer.SetAsFirstSibling();
            BuildTrack();
            BuildPyramid();
            foreach (var nd in track) nd.stage = -1;
            if (Event == null) { GameRoot.I.Toast("No event is running"); return; }

            // the acts: each story starts one; its battles follow. The trials go on the tips.
            var acts = new List<List<EventMission>>();
            var trials = new List<EventMission>();
            foreach (var m in Event.missions)
            {
                if (m == null) continue;
                if (m.kind == EventMissionKind.Trial) { trials.Add(m); continue; }
                if (acts.Count == 0 || (m.kind == EventMissionKind.Story && acts[acts.Count - 1].Count > 0) || acts[acts.Count - 1].Count >= 5) acts.Add(new List<EventMission>());
                acts[acts.Count - 1].Add(m);
            }
            EventMission next = null;
            foreach (var m in Event.missions) if (m != null && EventSys.Unlocked(Event, m) && !EventSys.Cleared(Event, m)) { next = m; break; }
            int battleNo = 0, order = 0;
            var numbers = new Dictionary<EventMission, int>();
            foreach (var m in Event.missions) if (m != null && m.kind == EventMissionKind.Battle) numbers[m] = ++battleNo;
            for (int a = 0; a < 3 && a < acts.Count; a++)
                for (int k = 0; k < acts[a].Count && k < 5; k++) AddMission(acts[a][k], a * 11 + k, next, numbers, ref order);
            for (int a = 0; a < 3 && a < trials.Count; a++) AddMission(trials[a], a * 11 + 5, next, numbers, ref order);
            if (acts.Count > 3 || trials.Count > 3) Debug.LogWarning("Event map: only three acts and three trials fit; the rest are on the mission list");
            // arm IV, the festival grounds: the store and the mini-game; the shrine on the pyramid's top
            // (three squares apart, so their labels have room)
            if (Event.store != null && Event.store.Count > 0) AddSpot(Spot.Store, "Store", 33, ref order);
            if (Event.HasGame) AddSpot(Spot.Game, string.IsNullOrEmpty(Event.miniGameName) ? "Mini-game" : Event.miniGameName, 36, ref order);
            AddSpot(Spot.Shrine, "Festival Shrine", track.Count - 1, ref order);
            foreach (var t in tiles) { BuildTile(t); t.label = MakeLabel(t); }
            BuildChapterLabels(acts);

            // Tezca: where he was in this event, else on the next mission
            if (tokenEvent != Event.id || tokenAt < 0 || tokenAt >= track.Count) { tokenAt = -1; tokenEvent = Event.id; }
            if (tokenAt < 0) { foreach (var t in tiles) if (t.next) tokenAt = t.node; }
            if (tokenAt < 0 && tiles.Count > 0) tokenAt = tiles[0].node;
            tokenNode = tokenAt;
            if (tokenNode >= 0)
            {
                token = JadeTezca.Build(world.transform);
                token.position = track[tokenNode].pos + Vector3.up * 0.12f;
                token.gameObject.SetActive(false);
            }
            BuildBeans();
        }

        void AddMission(EventMission m, int node, EventMission next, Dictionary<EventMission, int> numbers, ref int order)
        {
            int n; numbers.TryGetValue(m, out n);
            var t = new Tile
            {
                kind = Spot.Mission, m = m, node = node, order = order++, number = n,
                open = EventSys.Unlocked(Event, m), cleared = EventSys.Cleared(Event, m), next = m == next,
                trial = m.kind == EventMissionKind.Trial, story = m.kind == EventMissionKind.Story,
            };
            // owner screenshot: on the side arms the long labels hid each other. Battles show their number, stories
            // "Story" (the act's name stands beside the arm); trials keep their names on the roomy tips
            t.title = t.trial ? m.displayName : t.story ? "Story" : n.ToString();
            track[node].stage = tiles.Count;
            tiles.Add(t);
        }

        void AddSpot(Spot kind, string title, int node, ref int order)
        {
            track[node].stage = tiles.Count;
            tiles.Add(new Tile { kind = kind, node = node, order = order++, open = true, title = title });
        }

        /// <summary>The track, in order: for each arm (11 squares) five out along one lane, the rounded tip, five back
        /// along the other; then the pyramid's four corners, its terrace and its top. BuildBoard puts the tiles on it.</summary>
        void BuildTrack()
        {
            float y = MatTop + TileH;
            for (int arm = 0; arm < 4; arm++)
            {
                for (int k = 0; k < 5; k++) track.Add(new Node { pos = ArmSquare(arm, k, -1) + Vector3.up * y, stage = arm * 10 + k });
                track.Add(new Node { pos = ArmDir(arm) * (Sq * 6.42f) + Vector3.up * y, stage = arm * 10 + 5 });
                for (int k = 4; k >= 0; k--) track.Add(new Node { pos = ArmSquare(arm, k, 1) + Vector3.up * (MatTop + 0.004f) });
            }
            // the centre: the four corners of the lowest tier (from the south-west, round), the terrace, the top
            float c = Sq * (T1Half + T2Half) * 0.5f;
            var corners = new[] { new Vector3(-c, 0f, -c), new Vector3(c, 0f, -c), new Vector3(c, 0f, c), new Vector3(-c, 0f, c) };
            for (int k = 0; k < 4; k++) track.Add(new Node { pos = corners[k] + Vector3.up * (T1Top + TileH), stage = 40 + k });
            track.Add(new Node { pos = new Vector3(0f, T2Top + TileH, -Sq * (T2Half + T3Half) * 0.5f), stage = 44 });
            track.Add(new Node { pos = new Vector3(0f, T3Top + TileH, 0f), stage = 45 });
        }

        void BuildPyramid()
        {
            var stone = RenderKit.Lit(Tex("temple_stone_dark"), new Color32(206, 186, 160, 255), 0.2f);   // lighter: it read as a dark hole from above
            RenderKit.Bump(stone, Nrm("temple_stone_dark"), 0.8f);
            var trim = RenderKit.Lit(null, new Color32(150, 40, 28, 255), 0.25f);
            var tiers = new[] { new Vector3(T1Half, MatTop, T1Top), new Vector3(T2Half, T1Top, T2Top), new Vector3(T3Half, T2Top, T3Top) };
            foreach (var tr in tiers)
            {
                float w = Sq * tr.x * 2f, h = tr.z - tr.y;
                var g = Piece("Tier", Meshes.BevelBox(w, h, w, 0.015f, 0.6f), stone, world.transform);
                g.transform.position = new Vector3(0f, tr.y, 0f);
                // a painted red band just under each tier's top edge
                var band = Piece("TierBand", Meshes.Box(w + 0.006f, h * 0.22f, w + 0.006f, 1f), trim, world.transform);
                band.transform.position = new Vector3(0f, tr.y + h * 0.58f, 0f);
            }
        }

        void BuildTile(Tile tl)
        {
            var nd = track[tl.node];
            var go = new GameObject("Tile " + tl.title); go.transform.SetParent(world.transform, false);
            go.transform.position = nd.pos - Vector3.up * TileH;
            tl.t = go.transform;
            tl.mat = RenderKit.Lit(null, Color.white, 0.22f, 0.05f);   // matte clay (glossy, the round ones read as red domes)
            // the shape follows the square: round on an arm's tip and the pyramid's top, small on the pyramid, square on the arms
            bool tip = tl.node < 44 && tl.node % 11 == 5, top = tl.node == track.Count - 1, centre = tl.node >= 44;
            Mesh m = tip ? Meshes.Cylinder(Sq * 0.46f, TileH, 28, 1f)
                   : top ? Meshes.Cylinder(Sq * 0.17f, TileH, 22, 1f)
                   : centre ? Meshes.BevelBox(Sq * 0.3f, TileH, Sq * 0.3f, 0.01f, 1f)
                   : Meshes.BevelBox(Sq * 0.64f, TileH, Sq * 0.64f, 0.012f, 1f);
            Piece("Clay", m, tl.mat, tl.t);
            // a flat face on the round ones (the cylinder's soft edge shading made them look like domes)
            if (tip || top) { var face = Piece("Face", Meshes.Disc(tip ? Sq * 0.44f : Sq * 0.16f, 28, 1f), tl.mat, tl.t); face.transform.localPosition = Vector3.up * (TileH + 0.0015f); }
            PaintTile(tl);
            tl.t.localScale = new Vector3(1f, 0.001f, 1f);   // they rise as the camera comes down
        }

        /// <summary>A tile's colour: gold once cleared, jade glowing for the next, rose for a story, pale clay if open,
        /// slate if locked; trials red. The store is turquoise, the mini-game marigold, the shrine gold.</summary>
        void PaintTile(Tile t)
        {
            switch (t.kind)
            {
                case Spot.Store: t.mat.color = new Color32(40, 168, 170, 255); RenderKit.Emit(t.mat, new Color(0.03f, 0.14f, 0.14f)); return;
                case Spot.Game: t.mat.color = new Color32(244, 156, 46, 255); RenderKit.Emit(t.mat, new Color(0.16f, 0.08f, 0.01f)); return;
                case Spot.Shrine: t.mat.color = new Color32(226, 180, 80, 255); RenderKit.Emit(t.mat, new Color(0.22f, 0.15f, 0.04f)); return;
            }
            if (t.cleared) { t.mat.color = new Color32(214, 168, 72, 255); RenderKit.Emit(t.mat, new Color(0.25f, 0.18f, 0.05f)); }
            else if (t.next) { t.mat.color = new Color32(70, 200, 150, 255); RenderKit.Emit(t.mat, new Color(0.1f, 0.5f, 0.35f)); }
            else if (!t.open) t.mat.color = new Color32(104, 98, 90, 255);
            else if (t.story) t.mat.color = new Color32(226, 150, 182, 255);
            else t.mat.color = new Color32(214, 196, 160, 255);
            if (t.trial && !t.cleared) { t.mat.color = t.open ? new Color32(214, 70, 56, 255) : new Color32(90, 36, 32, 255); }
        }

        RectTransform MakeLabel(Tile t)
        {
            var plate = UI.Image(labelLayer, new Color(0.08f, 0.06f, 0.05f, 0.82f), UI.Pill, "Label " + t.title);
            plate.raycastTarget = false;
            var rt = plate.rectTransform;
            rt.sizeDelta = new Vector2(Mathf.Max(48f, 30f + t.title.Length * 13f), 40);
            Color c = t.cleared ? UI.Green : !t.open ? UI.Mute : t.next ? (Color)new Color32(120, 236, 190, 255) : t.kind == Spot.Store ? (Color)new Color32(120, 220, 220, 255)
                    : t.story ? (Color)new Color32(255, 170, 200, 255) : t.trial ? (Color)new Color32(255, 140, 120, 255) : UI.Gold;
            var txt = UI.Text(plate.transform, t.title, 24, c, TextAnchor.UpperCenter, true, FontStyle.Bold);
            UI.Fill(txt.rectTransform, 4, 4, 4, 0); txt.raycastTarget = false;   // cleared ones read green
            t.labelGroup = plate.gameObject.AddComponent<CanvasGroup>();
            t.labelGroup.blocksRaycasts = false; t.labelGroup.alpha = 0f;
            return rt;
        }

        /// <summary>Each act's name beside the tip of its arm, "Festival grounds" by arm IV, the event's name in front of the pyramid.</summary>
        void BuildChapterLabels(List<List<EventMission>> acts)
        {
            string[] roman = { "I", "II", "III" };
            for (int c = 0; c < 5; c++)
            {
                string name; bool reached = true;
                if (c < 3)
                {
                    if (c >= acts.Count) continue;
                    var first = acts[c][0];
                    name = "Act " + roman[c] + "  ·  " + (first.kind == EventMissionKind.Story ? first.displayName : "Missions");
                    reached = EventSys.Unlocked(Event, first);
                }
                else name = c == 3 ? "Festival grounds" : Event.displayName;
                var txt = UI.Text(labelLayer, name, 24, reached ? UI.Gold : UI.Mute, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                txt.raycastTarget = false; UI.Shadow(txt, 2);
                txt.rectTransform.sizeDelta = new Vector2(30f + name.Length * 14f, 40);   // its own width, not a wide box that crowds out the others
                var g = txt.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0f; g.blocksRaycasts = false;
                chapterLabels.Add(txt.rectTransform);
                chapterLabelAt.Add(c < 4 ? ArmDir(c) * (Sq * 5.6f) + ArmSide(c) * (Sq * 2.4f) : new Vector3(0f, MatTop, -Sq * 1.25f));
            }
        }

        // ---------------------------------------------------------------------
        // the beans: five black beans with a white dot on one side
        // ---------------------------------------------------------------------

        class Bean { public Transform t; public Vector3 from, to; public Quaternion rotFrom, rotTo; public Vector3 axis; public float spin, delay; }
        readonly List<Bean> beans = new List<Bean>();
        float beanT = -1f;
        int beanMoves;
        bool beanSound;
        Text countText; CanvasGroup countGroup; float countShow; Vector3 countAt;
        AudioClip beanClip;

        void BuildBeans()
        {
            var beanMat = RenderKit.Lit(null, new Color32(46, 26, 20, 255), 0.78f);
            var dotMat = RenderKit.Lit(null, new Color32(240, 232, 214, 255), 0.4f);
            var rest = BeanSpot(token != null ? token.position : Vector3.zero);
            var rng = new System.Random(5);
            for (int i = 0; i < 5; i++)
            {
                var b = new Bean();
                var root = new GameObject("Bean"); root.transform.SetParent(world.transform, false);
                var body = Piece("BeanBody", Meshes.Blob(0.2f, 16, 30 + i), beanMat, root.transform);   // owner: twice as big, then twice again
                body.transform.localScale = new Vector3(1f, 0.55f, 1.6f);
                var dot = Piece("BeanDot", Meshes.Disc(0.08f, 16, 1f), dotMat, root.transform);
                dot.transform.localPosition = new Vector3(0f, 0.111f, 0f);
                b.t = root.transform;
                b.t.position = rest + new Vector3(((float)rng.NextDouble() - 0.5f) * 1.4f, MatTop + 0.11f, ((float)rng.NextDouble() - 0.5f) * 1.4f);
                b.t.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, rng.Next(2) == 0 ? 0f : 180f);
                beans.Add(b);
            }
            countText = UI.Text(labelLayer, "", 44, UI.Gold, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            countText.raycastTarget = false; UI.Shadow(countText, 3);
            countText.rectTransform.sizeDelta = new Vector2(320, 70);
            countGroup = countText.gameObject.AddComponent<CanvasGroup>(); countGroup.alpha = 0f; countGroup.blocksRaycasts = false;
            beanClip = Resources.Load<AudioClip>("Audio/Board/sfx_beans");
        }

        /// <summary>Where the beans land: off the board, in the empty corner of the cross nearest the piece.</summary>
        static Vector3 BeanSpot(Vector3 p)
        {
            float sx = p.x < 0f ? -1f : 1f, sz = p.z < 0f ? -1f : 1f;
            return new Vector3(sx * Mathf.Clamp(Mathf.Abs(p.x), 2.7f, 5.6f), 0f, sz * Mathf.Clamp(Mathf.Abs(p.z), 2.7f, 5.6f));
        }

        /// <summary>Throw the beans: as many show their dot as the squares he will move (five at most).</summary>
        void ThrowBeans(int moves)
        {
            beanMoves = moves;
            int marked = Mathf.Min(5, moves);
            var spot = BeanSpot(token.position);
            var order = new List<int> { 0, 1, 2, 3, 4 };
            for (int i = 4; i > 0; i--) { int j = Random.Range(0, i + 1); int x = order[i]; order[i] = order[j]; order[j] = x; }
            for (int i = 0; i < beans.Count; i++)
            {
                var b = beans[i];
                b.from = b.t.position; b.rotFrom = b.t.rotation;
                var off = Random.insideUnitCircle * 1.0f;
                b.to = spot + new Vector3(off.x, MatTop + 0.11f, off.y);
                bool dot = order[i] < marked;
                b.rotTo = Quaternion.Euler(0f, Random.Range(0f, 360f), dot ? 0f : 180f);
                b.axis = Random.onUnitSphere; b.spin = Random.Range(540f, 1080f);
                b.delay = i * 0.05f;
            }
            countAt = spot;
            beanT = 0f; beanSound = false;
            AudioManager.I.Sfx("whoosh", 1.3f);
        }

        /// <summary>The beans in the air: a high arc, two small bounces, the spin dying away onto the chosen face.</summary>
        void UpdateBeans(float dt)
        {
            if (beanT < 0f) return;
            beanT += dt;
            const float Fly = 0.95f;
            foreach (var b in beans)
            {
                float k = Mathf.Clamp01((beanT - b.delay) / Fly);
                float h = k < 0.62f ? 0.85f * (k / 0.62f) : 0.85f + 0.15f * Mathf.SmoothStep(0f, 1f, (k - 0.62f) / 0.38f);
                var p = Vector3.Lerp(b.from, b.to, h);
                if (k < 0.62f) p.y = Mathf.Lerp(b.from.y, b.to.y, k / 0.62f) + Mathf.Sin(Mathf.PI * k / 0.62f) * 1.3f;
                else if (k < 0.84f) p.y = b.to.y + Mathf.Sin(Mathf.PI * (k - 0.62f) / 0.22f) * 0.14f;
                else p.y = b.to.y + Mathf.Sin(Mathf.PI * (k - 0.84f) / 0.16f) * 0.04f;
                b.t.position = p;
                float sp = b.spin * (1f - k) * (1f - k);
                b.t.rotation = Quaternion.AngleAxis(sp, b.axis) * (k < 0.3f ? Quaternion.Slerp(b.rotFrom, b.rotTo, k / 0.3f) : b.rotTo);
            }
            if (!beanSound && beanT > Fly * 0.58f)
            {
                beanSound = true;
                if (beanClip != null) AudioManager.I.PlayClip(beanClip, 0.9f); else AudioManager.I.Sfx("click");
            }
            float done = Fly + 0.2f + 0.15f;
            if (beanT >= done && countShow <= 0f)
            {
                countText.text = beanMoves == 1 ? "1 square" : beanMoves + " squares";
                countShow = 1.5f;
                AudioManager.I.Sfx("blip");
            }
            if (beanT >= done + 0.45f)
            {
                beanT = -1f;
                hopFrom = token.position; hopT = 0f;
                hopLen = Mathf.Lerp(0.34f, 0.2f, Mathf.InverseLerp(4f, 14f, hops.Count));
            }
        }

        // ---------------------------------------------------------------------
        // every frame: the tiles rising, the piece, its hops, the labels
        // ---------------------------------------------------------------------

        void UpdateBoard(float dt, float open)
        {
            float time = Time.unscaledTime;
            // the tiles rise one after another as the camera comes down
            foreach (var t in tiles)
            {
                float k = Mathf.Clamp01((open - 0.35f) * 2.2f - t.order * 0.012f);
                float pop = k < 1f ? Mathf.SmoothStep(0f, 1f, k) * (1f + Mathf.Sin(k * Mathf.PI) * 0.4f) : 1f;
                t.t.localScale = new Vector3(1f, Mathf.Max(0.001f, pop), 1f);
                if (t.next) RenderKit.Emit(t.mat, new Color(0.1f, 0.5f, 0.35f) * (0.6f + 0.6f * Mathf.Sin(time * 2.4f)));
            }
            bool settled = open >= 1f;

            if (token != null && tokenNode >= 0)
            {
                if (settled && tokenShown < 1f)
                {
                    if (!token.gameObject.activeSelf) token.gameObject.SetActive(true);
                    tokenShown = Mathf.Min(1f, tokenShown + dt * 2.2f);
                    if (tokenShown >= 1f) Landing(tokenNode, true);
                }
                UpdateBeans(dt);
                if (hops.Count > 0 && beanT < 0f)
                {
                    var to = track[hops[0]].pos + Vector3.up * 0.12f;
                    hopT += dt / hopLen;
                    float k = Mathf.Clamp01(hopT);
                    float arc = 0.3f + Mathf.Max(0f, to.y - hopFrom.y) * 1.2f;
                    token.position = Vector3.Lerp(hopFrom, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * arc;
                    var dir = to - hopFrom; dir.y = 0f;
                    if (dir.sqrMagnitude > 0.0001f) token.rotation = Quaternion.Slerp(token.rotation, Quaternion.LookRotation(dir), dt * 12f);
                    if (k >= 1f)
                    {
                        tokenNode = hops[0]; hops.RemoveAt(0);
                        if (track[tokenNode].stage >= 0) tokenAt = tokenNode;
                        Landing(tokenNode, track[tokenNode].stage >= 0);
                        hopFrom = token.position; hopT = 0f;
                        if (hops.Count == 0 && openAfterHops >= 0) openDelay = 0.3f;
                    }
                    look = Vector3.Lerp(look, new Vector3(token.position.x, 0f, token.position.z - 0.3f), dt * 2.5f);
                }
                else if (hops.Count == 0)
                {
                    float drop = 1f - tokenShown;
                    float bob = Mathf.Sin(time * 2.1f) * 0.028f;
                    token.position = track[tokenNode].pos + Vector3.up * (0.12f + bob + drop * drop * 1.6f);
                    var face = cam.transform.position - token.position; face.y = 0f;
                    if (face.sqrMagnitude > 0.001f) token.rotation = Quaternion.Slerp(token.rotation, Quaternion.LookRotation(face) * Quaternion.Euler(0f, Mathf.Sin(time * 0.7f) * 14f, 0f), dt * 2f);
                }
                squash = Mathf.MoveTowards(squash, 0f, dt * 4f);
                float sq = Mathf.Sin(squash * Mathf.PI) * 0.18f;
                token.localScale = new Vector3(1f + sq, 1f - sq, 1f + sq);
                if (openDelay > 0f && (openDelay -= dt) <= 0f && openAfterHops >= 0)
                {
                    int node = openAfterHops; openAfterHops = -1;
                    OpenSpot(TileAt(node));
                }
            }
            PlaceLabels(settled);
            UpdatePuffs(dt);
        }

        /// <summary>What a square does: a mission opens the event's mission card (after its battle the game comes back
        /// here); the store and the mini-game open those tabs of the event; the shrine shows the event's progress.</summary>
        void OpenSpot(Tile t)
        {
            if (t == null) return;
            switch (t.kind)
            {
                case Spot.Mission:
                    CampaignScreen.ReturnTo(ScreenId.CampaignBoard3D, ScreenId.Event);
                    EventScreen.ShowMission(Event, t.m, null);
                    return;
                case Spot.Store:
                case Spot.Game:
                    CampaignScreen.Return3D = ScreenId.Campaign;
                    EventScreen.StartTab = t.kind == Spot.Store ? 1 : 2;
                    GameRoot.I.Navigate(ScreenId.Event, Event);
                    return;
                default:
                    var md = GameRoot.I.Modal(860);
                    GameRoot.ModalTitle(md, Event.displayName);
                    if (!string.IsNullOrEmpty(Event.subtitle)) GameRoot.ModalText(md, Event.subtitle, 24, UI.Mute);
                    GameRoot.ModalText(md, "Missions cleared  <b>" + EventSys.ClearedCount(Event) + " / " + Event.missions.Count + "</b>\n" + Event.currencyName + "s  <b>" + EventSys.Currency(Event).ToString("N0") + "</b>" + (string.IsNullOrEmpty(Event.endDate) ? "" : "\nEnds " + Event.endDate), 28);
                    var row = GameRoot.ButtonRow(md);
                    UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 220, 64);
                    AudioManager.I.Sfx("choice");
                    return;
            }
        }

        /// <summary>A landing: a click (softer on the plain squares of the way back), a squash, a puff on stage squares.</summary>
        void Landing(int node, bool stage)
        {
            squash = stage ? 1f : 0.5f;
            AudioManager.I.Sfx("click", stage ? 1f : 1.2f);
            if (stage) { Puff(track[node].pos + Vector3.up * 0.005f); Pad.Rumble(0.15f, 0.1f, 0.06f); }
        }

        /// <summary>A tap: the nearest tile under the finger. Open: the beans fly and Tezca hops there along the track
        /// (his own tile opens its card); not open yet: says which stage comes first.</summary>
        void TapAt(Vector2 screen)
        {
            if (Busy || tokenShown < 1f || token == null) return;
            Tile best = null; float bestD = Screen.height * 0.07f;
            foreach (var t in tiles)
            {
                var sp = cam.WorldToScreenPoint(track[t.node].pos);
                if (sp.z <= 0f) continue;
                float d = (new Vector2(sp.x, sp.y) - screen).magnitude;
                if (d < bestD) { bestD = d; best = t; }
            }
            if (best == null) return;
            if (!best.open)
            {
                GameRoot.I.Toast(best.trial ? "Clear every mission before the trials" : "Clear the previous mission first");
                AudioManager.I.Sfx("click", 0.8f);
                return;
            }
            if (best.node == tokenNode) { AudioManager.I.Sfx("choice"); OpenSpot(best); return; }
            hops.Clear();
            int step = best.node > tokenNode ? 1 : -1;
            for (int n = tokenNode + step; ; n += step)
            {
                hops.Add(n);
                if (n == best.node) break;
            }
            openAfterHops = best.node;
            ThrowBeans(hops.Count);
        }

        void PlaceLabels(bool settled)
        {
            if (labelLayer == null) return;
            float fade = Time.unscaledDeltaTime * 3f;
            Vector2 local;
            // the pyramid's labels spread outward from its middle, each toward its own corner
            Vector2 mid = Vector2.zero;
            var csp = cam.WorldToScreenPoint(new Vector3(0f, T2Top, 0f));
            if (csp.z > 0f) RectTransformUtility.ScreenPointToLocalPointInRectangle(labelLayer, new Vector2(csp.x, csp.y), null, out mid);
            declutter.Clear();
            foreach (var t in tiles)
            {
                var sp = cam.WorldToScreenPoint(track[t.node].pos);
                bool vis = settled && sp.z > 0f;
                if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(labelLayer, new Vector2(sp.x, sp.y), null, out local))
                {
                    var off = new Vector2(0f, -40f);
                    if (t.node == track.Count - 1) off = new Vector2(0f, -40f);   // the shrine: below (above, it hid act III's story)
                    else if (t.node < 44 && t.node % 11 == 5 && (t.node / 11) % 2 == 1) off = new Vector2(0f, -84f);   // side tips: clear of the last mission's label
                    else if (t.node >= 44) { var d = local - mid; off = d.sqrMagnitude > 1f ? d.normalized * 58f + new Vector2(0f, -8f) : off; }
                    t.label.anchoredPosition = local + off;
                }
                int pri = t.node == tokenAt ? 0 : t.next ? 1 : t.kind != Spot.Mission || t.trial ? 2 : 3;
                declutter.Add(t.label, t.labelGroup, vis, pri * 1000 + t.order);
            }
            for (int c = 0; c < chapterLabels.Count; c++)
            {
                var sp = cam.WorldToScreenPoint(chapterLabelAt[c]);
                if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(labelLayer, new Vector2(sp.x, sp.y), null, out local))
                    chapterLabels[c].anchoredPosition = local;
                declutter.Add(chapterLabels[c], chapterLabels[c].GetComponent<CanvasGroup>(), settled && sp.z > 0f, 5000 + c);
            }
            declutter.Apply(fade);
            if (countShow > 0f)
            {
                countShow -= Time.unscaledDeltaTime;
                var sp = cam.WorldToScreenPoint(countAt + Vector3.up * 0.3f);
                if (sp.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(labelLayer, new Vector2(sp.x, sp.y), null, out local))
                    countText.rectTransform.anchoredPosition = local + new Vector2(0f, 40f);
                countGroup.alpha = Mathf.Clamp01(countShow / 0.4f);
                float pop = Mathf.Clamp01((1.5f - countShow) / 0.15f);
                countText.rectTransform.localScale = Vector3.one * (0.6f + 0.4f * pop);
            }
            else countGroup.alpha = 0f;
        }

        // dust puffs, as in the war room
        class Puff_ { public Transform t; public Material m; public float age; }
        readonly List<Puff_> puffs = new List<Puff_>();

        void Puff(Vector3 at)
        {
            var m = RenderKit.Unlit(UI.Soft != null ? UI.Soft.texture : null, new Color(0.85f, 0.76f, 0.58f, 0.55f), 3001);
            var go = Piece("Puff", Meshes.FlatQuad(0.5f), m, world.transform);
            go.transform.position = at;
            puffs.Add(new Puff_ { t = go.transform, m = m, age = 0f });
        }

        void UpdatePuffs(float dt)
        {
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.age += dt / 0.45f;
                if (p.age >= 1f) { Object.Destroy(p.t.gameObject); puffs.RemoveAt(i); continue; }
                p.t.localScale = Vector3.one * (0.6f + p.age * 1.4f);
                var c = p.m.color; c.a = 0.55f * (1f - p.age); p.m.color = c;
            }
        }
    }
}
