using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The townsfolk of the 3D Lodge: the owner's 31 citizen types (Data/Citizens.cs) as cut-outs that stay where their
    /// role puts them. Soldiers guard the gates and the temple stair (with torches after dark), the macaw nobles stroll
    /// the palace terrace, three servant families carry their loads between the palace and the market or the streets,
    /// children play in the courtyard and the streets, fishermen work the canal, the farmer his chinampa field, the
    /// merchant the market, and the coati, peccary and kinkajou folk are everywhere. The crowd follows the graphics
    /// quality (about 20 / 35 / 50) and thins out at night. Walk up to anyone and Talk.
    /// </summary>
    public partial class LodgeCityScreen
    {
        class Walker
        {
            public Citizens.Type type;
            public Transform t, card;
            public Vector3 target, home;
            public float wait, speed, seed, radius = -1f;
            public float x0, x1, z0, z1, y;
            public Vector3[] route; public int leg; public bool back;   // a servant's errand, walked there and back
            public Walker leader; public float lag, side;              // family members follow the one in front
            public bool talking;
            public string title, nightLine; public string[] dayLines;   // a town room's keeper (LodgeCityTownRooms)
        }
        readonly List<Walker> walkers = new List<Walker>();
        readonly Dictionary<string, Material> citizenMats = new Dictionary<string, Material>();
        Transform citizenRoot;
        Walker nearCitizen, talkCitizen;
        RectTransform citizenButtons;

        // where people go (y = 0 unless said)
        static readonly Rect MarketArea = new Rect(22.4f, -28.8f, 20.4f, 51.6f);
        static readonly Rect StreetsEast = new Rect(-29.2f, -28.8f, 6.8f, 57.6f);
        static readonly Rect StreetsWest = new Rect(-42.5f, -28.8f, 3.7f, 57.6f);
        static readonly Rect CourtSW = new Rect(-18f, -17f, 10f, 9f), CourtSE = new Rect(8f, -17f, 10f, 9f);
        static readonly Rect CourtNW = new Rect(-18f, 4f, 7f, 9f), CourtNE = new Rect(11f, 4f, 7f, 9f);
        static readonly Rect TemplePlazaW = new Rect(-30f, -110f, 20f, 58f), TemplePlazaE = new Rect(10f, -110f, 17f, 58f);
        static readonly Rect MarketMiddle = new Rect(28f, -6f, 8f, 12f);
        static readonly Rect Terrace = new Rect(-9f, 18f, 18f, 3.5f);

        // soldiers' posts, in the order they're manned: the east gate, the south gate, the temple stair, the west gate
        static readonly Vector3[] Posts =
        {
            new Vector3(18.4f, 0f, -9.2f), new Vector3(18.4f, 0f, -2.8f), new Vector3(-5.8f, 0f, -17.6f), new Vector3(5.8f, 0f, -17.6f),
            new Vector3(-8.2f, 0f, -46.8f), new Vector3(8.2f, 0f, -46.8f), new Vector3(-18.4f, 0f, -7.2f), new Vector3(-18.4f, 0f, -0.8f),
        };

        // the servant families' errands: rabbits bring food from the market, deer firewood from the streets,
        // xolos carry weapons between the south gate and the courtyard
        static readonly Vector3[] RabbitRoute = { new Vector3(33f, 0f, -10f), new Vector3(24f, 0f, -6f), new Vector3(16f, 0f, -6f), new Vector3(9f, 0f, 10f) };
        static readonly Vector3[] DeerRoute = { new Vector3(-26f, 0f, -14f), new Vector3(-24f, 0f, -4f), new Vector3(-15f, 0f, -4f), new Vector3(-9f, 0f, 11f) };
        static readonly Vector3[] XoloRoute = { new Vector3(0f, 0f, -24f), new Vector3(-3f, 0f, -18.5f), new Vector3(-11f, 0f, -13f), new Vector3(-15f, 0f, 6f) };

        void BuildCitizens(Transform root)
        {
            if (citizenRoot == null) { citizenRoot = new GameObject("Citizens").transform; citizenRoot.SetParent(root, false); }
            bool night = tod == Tod.Night;
            int q = Mathf.Clamp(Quality, 0, 2);
            var rng = new System.Random(20261220);

            // soldiers: 4 / 6 / 8 posts, the three kinds in turn; after dark each has a torch beside him
            var soldiers = Citizens.OfRole(CitizenRole.Soldier);
            int posts = q == 0 ? 4 : q == 1 ? 6 : 8;
            for (int i = 0; i < posts; i++)
            {
                var w = AddCitizen(soldiers[i % soldiers.Count], Posts[i], rng);
                w.radius = 0.5f;
                if (night || tod == Tod.Dusk) Torch(citizenRoot, Posts[i] + new Vector3(Posts[i].x > 0 ? -0.7f : 0.7f, 1.7f, 0.4f), 6f, 0.35f, 0f);
            }
            if (!night)
            {
                // the nobles on the terrace, she a step behind him
                var lord = AddCitizen(Citizens.Get("nobleman_macaw"), new Vector3(-3f, Upper, 19.5f), rng);
                Wander(lord, Terrace, Upper); lord.speed = 0.45f;
                var lady = AddCitizen(Citizens.Get("noblewoman_macaw"), new Vector3(-4f, Upper, 19.5f), rng);
                lady.leader = lord; lady.lag = 1.1f; lady.side = 0.6f; lady.y = Upper;
                // the servant families: rabbits always, deer from Medium, xolos on High
                Family("rabbit", RabbitRoute, rng);
                if (q >= 1) Family("deer", DeerRoute, rng);
                if (q >= 2) Family("xolo", XoloRoute, rng);
                // children at play: two in the courtyard, two more in the streets from Medium
                var kids = Citizens.OfRole(CitizenRole.Child);
                Rect[] play = { CourtNW, CourtSE, StreetsEast, StreetsEast };
                int nk = q == 0 ? 2 : 4;
                for (int i = 0; i < nk; i++)
                {
                    var k = AddCitizen(kids[i % kids.Count], Spot(play[i], rng), rng);
                    Wander(k, play[i], 0f); k.speed = 1.2f + (float)rng.NextDouble() * 0.5f;
                }
                // the merchant among the stalls
                var m = AddCitizen(Citizens.Get("merchant_armadillo"), Spot(MarketMiddle, rng), rng);
                Wander(m, MarketMiddle, 0f);
                // the cormorant on the canal's east bank
                var cor = AddCitizen(Citizens.Get("fisherman_cormorant"), new Vector3(-29.6f, 0f, 14f), rng);
                cor.radius = 1.4f;
            }
            // the otter at the streets' pier, mending his net day and night
            var otter = AddCitizen(Citizens.Get("fisherman_otter"), new Vector3(-31.2f, 0f, 4f), rng);
            otter.radius = 0.5f;

            // the townsfolk: everyone else in the crowd, spread over the market, the streets, the courtyard and the plaza
            int crowd = q == 0 ? 20 : q == 1 ? 35 : 50;
            int adults = Mathf.Max(0, crowd - walkers.Count);
            if (night) adults /= 3;
            if (Settings.BatterySaver) adults /= 2;
            var folk = Citizens.OfRole(CitizenRole.Adult);
            Rect[] areas = { MarketArea, StreetsEast, CourtSW, MarketArea, StreetsWest, TemplePlazaW, CourtNE, StreetsEast, TemplePlazaE, MarketArea };
            for (int i = 0; i < adults; i++)
            {
                var area = areas[i % areas.Length];
                var a = AddCitizen(folk[rng.Next(folk.Count)], Spot(area, rng), rng);
                Wander(a, area, 0f);
            }
        }

        void Family(string family, Vector3[] route, System.Random rng)
        {
            var members = Citizens.Family(family);   // man, woman, boy, girl
            Walker lead = null, prev = null;
            for (int i = 0; i < members.Count; i++)
            {
                var w = AddCitizen(members[i], route[0] + new Vector3(0, 0, -i * 0.9f), rng);
                if (lead == null) { lead = w; w.route = route; w.leg = 1; w.speed = 0.8f; }
                else { w.leader = prev; w.lag = members[i].child ? 0.8f : 1.0f; w.side = (i % 2 == 0 ? 1f : -1f) * 0.45f; }
                prev = w;
            }
        }

        static Vector3 Spot(Rect r, System.Random rng)
        {
            return new Vector3(r.xMin + (float)rng.NextDouble() * r.width, 0f, r.yMin + (float)rng.NextDouble() * r.height);
        }

        static void Wander(Walker w, Rect r, float y)
        {
            w.x0 = r.xMin; w.x1 = r.xMax; w.z0 = r.yMin; w.z1 = r.yMax; w.y = y; w.radius = -1f;
        }

        /// <summary>One citizen: the full-body cut-out, standing at its own shape, a little taller or shorter than the next.</summary>
        Walker AddCitizen(Citizens.Type type, Vector3 at, System.Random rng)
        {
            var w = new Walker { type = type, home = at, target = at, y = at.y, speed = 0.6f + (float)rng.NextDouble() * 0.45f, seed = (float)rng.NextDouble() * 10f, wait = (float)rng.NextDouble() * 4f };
            w.t = new GameObject(type.name).transform;
            w.t.SetParent(citizenRoot, false);
            w.t.position = at;
            var spr = Citizens.Full(type.key);
            float hgt = type.height * (0.97f + 0.06f * (float)rng.NextDouble());
            float wid = spr != null && spr.rect.height > 0 ? hgt * spr.rect.width / spr.rect.height : hgt * 0.5f;
            var card = Piece("Figure", Meshes.Card(wid, hgt, spr, 0f, 0f), CitizenMat(type, spr), w.t);
            w.card = card.transform;
            walkers.Add(w);
            return w;
        }

        Material CitizenMat(Citizens.Type type, Sprite spr)
        {
            Material m;
            if (citizenMats.TryGetValue(type.key, out m)) return m;
            m = new Material(UnlitShader);
            if (spr != null) m.mainTexture = spr.texture;
            float lit = Mathf.Lerp(Shade, 1f, 0.45f);   // like the heroes: a little dimmer after dark
            m.color = spr != null ? new Color(lit, lit, lit, 1f) : new Color(0.16f, 0.12f, 0.12f, 0.8f);
            m.renderQueue = 2958;
            citizenMats[type.key] = m;
            return m;
        }

        /// <summary>A citizen that stands in one place (guards, the farmer), for the places that build their own.</summary>
        void PlaceCitizen(Transform parent, string key, Vector3 at, float radius) { PlaceCitizenW(parent, key, at, radius); }

        Walker PlaceCitizenW(Transform parent, string key, Vector3 at, float radius)
        {
            if (citizenRoot == null) { citizenRoot = new GameObject("Citizens").transform; citizenRoot.SetParent(world.transform, false); }
            var w = AddCitizen(Citizens.Get(key), at, new System.Random(key.GetHashCode() ^ (int)(at.x * 31f)));
            if (w != null) w.radius = radius;
            return w;
        }

        void UpdateWalkers(float dt)
        {
            var cp = cam.transform.position;
            float t = Time.time;
            int frame = Time.frameCount, idx = 0;
            foreach (var w in walkers)
            {
                idx++;
                if (w.t == null || !w.t.gameObject.activeInHierarchy) continue;   // in a hidden district, or gone indoors
                // far away (over 90 m): moved only every eighth frame, by eight frames' worth
                float step = dt;
                var far = w.t.position - cp;
                if (far.x * far.x + far.z * far.z > 90f * 90f) { if ((frame + idx) % 8 != 0) continue; step = dt * 8f; }
                Vector3 goal;
                float speed = w.speed;
                if (w.talking) goal = w.t.position;
                else if (w.leader != null)
                {
                    // keep a step behind the one in front, a little to the side
                    var lp = w.leader.t.position;
                    var away = w.t.position - lp; away.y = 0;
                    if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                    var right = Vector3.Cross(Vector3.up, away.normalized);
                    goal = lp + away.normalized * w.lag + right * w.side * 0.3f;
                    goal.y = w.y;
                    speed = Mathf.Max(w.leader.speed, w.speed) * 1.25f;
                }
                else
                {
                    var to0 = w.target - w.t.position; to0.y = 0;
                    if (to0.magnitude <= 0.1f && FolkArrived(w)) continue;   // a townsperson home at dusk goes in
                    if (to0.magnitude <= 0.1f && (w.wait -= step) <= 0f) NextTarget(w);
                    goal = w.target;
                }
                var to = goal - w.t.position; to.y = 0;
                bool moving = to.magnitude > (w.leader != null ? 0.25f : 0.1f);
                if (moving) w.t.position += to.normalized * Mathf.Min(to.magnitude, speed * step);
                if (Mathf.Abs(goal.y - w.t.position.y) > 0.001f && !w.talking)   // level changes (a townsperson's next stretch of street)
                    w.t.position = new Vector3(w.t.position.x, Mathf.MoveTowards(w.t.position.y, goal.y, step), w.t.position.z);
                var d = cp - w.t.position; d.y = 0;
                if (d.sqrMagnitude > 0.001f) w.card.rotation = Quaternion.LookRotation(-d);
                w.card.localPosition = new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(t * 6f + w.seed)) * 0.05f : 0f, 0);
            }
        }

        void NextTarget(Walker w)
        {
            if (NextFolkTarget(w)) return;   // townsfolk across the city (LodgeCityFolk)
            if (w.route != null)
            {
                // on to the next point of the errand; at either end they pause (unloading, loading) and turn back
                int last = w.route.Length - 1;
                if (!w.back && w.leg >= last) { w.back = true; w.wait = Random.Range(4f, 9f); }
                else if (w.back && w.leg <= 0) { w.back = false; w.wait = Random.Range(4f, 9f); }
                else w.wait = 0f;
                w.leg = Mathf.Clamp(w.leg + (w.back ? -1 : 1), 0, last);
                w.target = w.route[w.leg];
                return;
            }
            if (w.radius >= 0f)
            {
                // a post: shift about it now and then
                var o = Random.insideUnitCircle * w.radius;
                w.target = w.home + new Vector3(o.x, 0f, o.y);
                w.wait = Random.Range(4f, 12f);
                return;
            }
            w.target = new Vector3(Random.Range(w.x0, w.x1), w.y, Random.Range(w.z0, w.z1));
            w.wait = Random.Range(1.5f, 6f);
        }

        /// <summary>The citizen just in front of you, if no hero is closer.</summary>
        Walker NearestCitizen(Vector3 p, Vector3 fwd)
        {
            Walker found = null;
            float best = 2.6f;
            foreach (var w in walkers)
            {
                if (w.t == null || !w.t.gameObject.activeInHierarchy) continue;   // hidden district, or gone indoors
                var d = w.t.position - p;
                if (Mathf.Abs(d.y) > 1.5f) continue;
                d.y = 0;
                float dist = d.magnitude;
                if (dist > best) continue;
                if (dist > 1.0f && Vector3.Dot(fwd, d.normalized) < 0.3f) continue;
                best = dist; found = w;
            }
            return found;
        }

        // ---------- talking to a citizen: the same text box, their portrait, a line, and Bye ----------

        string[] citizenLines;
        int citizenLine;

        void StartCitizenTalk(Walker w)
        {
            if (w == null) return;
            talkCitizen = w; w.talking = true;
            moveFinger = -1; lookFinger = -1; HideStick(); mouseLooking = false;
            speaking = null; speakingC = null;
            ShowSpeakerFrame(true);
            nameText.text = (w.title ?? w.type.name).ToUpperInvariant();
            emblemL.enabled = emblemR.enabled = false;
            var spr = Citizens.Portrait(w.type.key);
            if (spr != null)
            {
                // the head and shoulders: the top of the half-body portrait
                var tr = spr.textureRect;
                float tw = spr.texture.width, th = spr.texture.height, side = tr.width * 0.78f;
                face.texture = spr.texture;
                face.uvRect = new Rect((tr.x + (tr.width - side) * 0.5f) / tw, (tr.y + tr.height - side * 1.02f) / th, side / tw, side / th);
            }
            face.enabled = spr != null;
            if (talkButtons != null) talkButtons.gameObject.SetActive(false);
            if (citizenButtons == null)
            {
                citizenButtons = UI.Node("CitizenButtons", talkBox);
                UI.Place(citizenButtons, new Vector2(1, 1), new Vector2(1, 0), new Vector2(-200 * K, 10), new Vector2(400, 64));
                UI.HLayout(citizenButtons, 14, 0, TextAnchor.MiddleRight);
                UI.Size(UI.Button(citizenButtons, "Bye", EndTalk, BtnStyle.Dark, 22), 150, 60);
            }
            citizenButtons.gameObject.SetActive(true);
            talkBox.gameObject.SetActive(true);
            if (w.dayLines != null) { citizenLines = tod == Tod.Night ? new[] { w.nightLine } : w.dayLines; citizenLine = 0; }   // a town room's keeper
            else
            {
                citizenLines = Citizens.Lines(w.type, tod == Tod.Night);
                citizenLine = Random.Range(0, citizenLines.Length);
            }
            CitizenSay(citizenLines[citizenLine]);
        }

        void CitizenSay(string text)
        {
            if (typing != null) GameRoot.I.StopCoroutine(typing);
            if (talkCitizen != null) Voice.Speak(Citizens.Voice(talkCitizen.type), text);
            typing = GameRoot.I.StartCoroutine(Type(text));
        }

        /// <summary>A tap in the box: finish the line, then the next line, and after the last one the talk ends.</summary>
        void NextCitizenLine()
        {
            if (!lineDone) { lineDone = true; return; }
            if (citizenLines == null || citizenLines.Length <= 1) { EndTalk(); return; }
            citizenLine = (citizenLine + 1) % citizenLines.Length;
            CitizenSay(citizenLines[citizenLine]);
        }

        void EndCitizenTalk()
        {
            if (talkCitizen != null) { talkCitizen.talking = false; talkCitizen.wait = Random.Range(1f, 3f); }
            talkCitizen = null;
            if (citizenButtons != null) citizenButtons.gameObject.SetActive(false);
        }
    }
}
