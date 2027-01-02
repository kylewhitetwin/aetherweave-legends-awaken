using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// What lives in the Great Ball Court's painting (Kyle, 2 Jan 2027: the minigames looked too simple): townsfolk along the tops of both walls,
    /// behind the vines, who lean in as a rally grows, jump when you score and sink when you lose the point, and the four fires, which burn.
    /// Pictures: Resources/Hearth/Court, from Tools/art/court/make.py. Only townsfolk, so nobody is seen before the story brings them.
    /// The stage is 1280 by 720 with the painting 16 wider and 10 taller on every side.
    /// </summary>
    public class CourtLife
    {
        class Fan { public RectTransform rt; public Vector2 at; public float h, beat, keen; }
        class Fire { public RectTransform rt; public RawImage art; public Image glow; public float h, beat; }
        readonly List<Fan> fans = new List<Fan>(); readonly List<Fire> fires = new List<Fire>(); readonly Fx air; float now, joy, gloom, hush, spark;

        // the middle of the vines on either wall, in the painting's own pixels (2560 by 1440)
        [NoAutoStaticsCleanup] static readonly Vector2[] Vines = { new Vector2(100, 45), new Vector2(200, 75), new Vector2(300, 130), new Vector2(400, 185), new Vector2(500, 232), new Vector2(600, 300), new Vector2(700, 365), new Vector2(800, 425), new Vector2(900, 505), new Vector2(1000, 560) };
        [NoAutoStaticsCleanup] static readonly Vector2[] VinesR = { new Vector2(1560, 545), new Vector2(1660, 488), new Vector2(1760, 440), new Vector2(1860, 385), new Vector2(1960, 300), new Vector2(2060, 238), new Vector2(2160, 160), new Vector2(2260, 105), new Vector2(2360, 55), new Vector2(2460, 0) };

        static float On(Vector2[] l, float x) { for (int i = 1; i < l.Length; i++) if (x <= l[i].x || i == l.Length - 1) return Mathf.LerpUnclamped(l[i - 1].y, l[i].y, (x - l[i - 1].x) / (l[i].x - l[i - 1].x)); return 0f; }
        /// <summary>From the painting's pixels to the stage, from its bottom left.</summary>
        static Vector2 Spot(float x, float y) { return new Vector2(x * 1312f / 2560f - 16f, 730f - y * 740f / 1440f); }

        public CourtLife(RectTransform stage, Color light)
        {
            var box = UI.Fill(UI.Node("Life", stage)); var sheet = Resources.Load<Texture2D>("Hearth/Court/crowd");
            if (sheet != null)
            {
                var dice = new System.Random(System.DateTime.Now.DayOfYear); var back = UI.Fill(UI.Node("Back", box)); var front = UI.Fill(UI.Node("Front", box)); var order = new List<int>(); int next = 0;   // other faces every day
                for (int i = 0; i < 24; i++) order.Insert(dice.Next(order.Count + 1), i);
                for (int s = 0; s < 2; s++)
                {
                    float x = 985f; int n = 0;   // from the far end to the near one
                    while (x > 130f)
                    {
                        float h = (1280f - x) * 0.18f, px = s == 0 ? x : 2560f - x, lift = n % 2 == 0 ? 0.06f : -0.12f; var f = new Fan { h = h * 1312f / 2560f, beat = (float)dice.NextDouble() * 7f, keen = 0.6f + 0.7f * (float)dice.NextDouble() };
                        var art = UI.Node("Fan", n % 2 == 0 ? front : back).gameObject.AddComponent<RawImage>(); art.texture = sheet; art.raycastTarget = false; int k = order[next++ % 24]; bool turn = dice.Next(2) == 0;
                        art.uvRect = new Rect((k % 6 + (turn ? 1 : 0)) / 6f, 1f - (k / 6 + 1) / 4f, turn ? -1f / 6f : 1f / 6f, 0.25f);
                        var shade = s == 1 ? new Color(0.66f, 0.56f, 0.58f) : x < 300f ? new Color(0.7f, 0.6f, 0.6f) : new Color(1f, 0.93f, 0.82f); if (n % 2 == 1) shade = Color.Lerp(shade, Color.black, 0.14f); shade *= light; shade.a = 1f; art.color = shade;
                        f.rt = art.rectTransform; f.at = Spot(px, On(s == 0 ? Vines : VinesR, px) + h * lift); UI.Place(f.rt, Vector2.zero, new Vector2(0.5f, 0f), f.at, new Vector2(f.h, f.h)); fans.Add(f);
                        x -= h * 0.34f; n++;
                    }
                }
                Ledge(box, "ledge_l", 0f, light); Ledge(box, "ledge_r", 1500f, light);
            }
            Burn(box, 1096f, 742f, 62f); Burn(box, 1463f, 742f, 62f); Burn(box, 1000f, 476f, 50f); Burn(box, 1560f, 474f, 50f);
            air = new Fx(UI.Fill(UI.Node("Air", box)), Color.white, 130);
        }

        static void Ledge(RectTransform box, string n, float x, Color light)
        {
            var i = UI.Node(n, box).gameObject.AddComponent<RawImage>(); i.texture = Resources.Load<Texture2D>("Hearth/Court/" + n); i.raycastTarget = false; i.color = light;
            var a = Spot(x, 600f); var b = Spot(x + 1060f, 0f); UI.Place(i.rectTransform, Vector2.zero, Vector2.zero, a, b - a);
        }

        void Burn(RectTransform box, float x, float y, float h)
        {
            var f = new Fire { h = h * 1312f / 2560f, beat = x }; var at = Spot(x, y);
            f.glow = UI.Image(box, new Color(1f, 0.6f, 0.2f, 0.3f), UI.Soft, "Glow"); f.glow.raycastTarget = false; UI.Place(f.glow.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), at + new Vector2(0f, f.h * 0.5f), Vector2.one * f.h * 4.6f);
            f.art = UI.Node("Flame", box).gameObject.AddComponent<RawImage>(); f.art.texture = Resources.Load<Texture2D>("Hearth/Fx/flame"); f.art.raycastTarget = false; f.rt = f.art.rectTransform; UI.Place(f.rt, Vector2.zero, new Vector2(0.5f, 0f), at, new Vector2(f.h * 0.72f, f.h)); fires.Add(f);
        }

        /// <summary>You scored: they jump, and flowers come down (most, for a shot through the ring).</summary>
        public void Cheer(float much)
        {
            joy = Mathf.Max(joy, much); gloom = 0f; int n = Mathf.RoundToInt(22f * much); if (fans.Count == 0) return;
            for (int i = 0; i < n; i++)
            {
                var f = fans[Random.Range(0, fans.Count)]; bool left = f.at.x < 640f; float s = Random.Range(11f, 19f);
                air.Add("petal", f.at + new Vector2(0f, f.h * 0.7f), new Vector2((left ? 1f : -1f) * Random.Range(60f, 420f), Random.Range(30f, 190f)), Random.Range(2f, 3.4f), new Vector2(s * 1.5f, s), i % 3 == 0 ? new Color(1f, 0.9f, 0.45f) : i % 3 == 1 ? new Color(1f, 0.58f, 0.16f) : new Color(1f, 0.42f, 0.3f), 150f, 0.9f, Random.Range(-240f, 240f), 0f, 22f, Random.Range(0f, 360f));
            }
        }
        /// <summary>He scored.</summary>
        public void Groan() { gloom = 1f; joy = 0f; }

        /// <summary>keen: 0 to 1, how long the rally has been going.</summary>
        public void Tick(float dt, float keen)
        {
            now += dt; air.Tick(dt); joy = Mathf.Max(0f, joy - dt * 0.55f); gloom = Mathf.Max(0f, gloom - dt * 0.6f); hush = Mathf.MoveTowards(hush, keen, dt * 0.5f); if (Settings.ReduceMotion) return;
            float up = Mathf.Min(1f, joy);
            foreach (var f in fans)
            {
                float idle = Mathf.Sin(now * (1.3f + f.keen * 0.5f) + f.beat), hop = Mathf.Abs(Mathf.Sin(now * (6.5f + f.keen * 2f) + f.beat)) * (up * 0.26f + hush * 0.05f) * f.keen;
                f.rt.anchoredPosition = f.at + new Vector2(0f, f.h * (idle * 0.014f + hop + hush * 0.04f - gloom * 0.1f * f.keen)); f.rt.localEulerAngles = new Vector3(0f, 0f, idle * (1.6f + up * 4f));
            }
            spark -= dt; bool shed = spark <= 0f; if (shed) spark = Random.Range(0.12f, 0.3f); int which = shed ? Random.Range(0, fires.Count) : -1;
            for (int i = 0; i < fires.Count; i++)
            {
                var f = fires[i]; float a = Mathf.PerlinNoise(now * 3.4f, f.beat), b = Mathf.PerlinNoise(f.beat, now * 5.2f); f.rt.localScale = new Vector3(0.86f + b * 0.3f, 0.78f + a * 0.5f, 1f); f.rt.localEulerAngles = new Vector3(0f, 0f, (b - 0.5f) * 16f);
                f.glow.color = new Color(1f, 0.58f, 0.2f, 0.2f + a * 0.26f);
                if (i == which) air.Add("spark", f.rt.anchoredPosition + new Vector2(Random.Range(-4f, 4f), f.h * 0.7f), new Vector2(Random.Range(-8f, 12f), Random.Range(20f, 46f)), Random.Range(0.8f, 1.6f), Vector2.one * Random.Range(3f, 6f), new Color(1f, 0.7f, 0.3f), -10f, 0.3f, 0f, -0.5f, 5f);
            }
        }
    }
}
