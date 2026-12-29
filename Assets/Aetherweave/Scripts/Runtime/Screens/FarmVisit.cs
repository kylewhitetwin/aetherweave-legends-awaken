using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Aetherweave
{
    /// <summary>Tells the farm where a finger is while it slides over the crops.</summary>
    public class FarmSwipe : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public Action<Vector2> at;
        public void OnPointerDown(PointerEventData e) { if (at != null) at(e.position); }
        public void OnDrag(PointerEventData e) { if (at != null) at(e.position); }
    }

    /// <summary>
    /// Things to do on a visit to the fields (Kyle, 29 Dec): swipe over ripe crops to pick them into the basket, water a crop
    /// once (it finishes a tenth sooner), a word with whoever tends the plot (a little bond once a day), and up to three times
    /// a day a golden butterfly (a bright firefly after dark) to catch for beans or a seed. The rules are in Farm.cs.
    /// </summary>
    public partial class FarmScreen
    {
        // ---------- where things are on the screen ----------

        /// <summary>A place in the world as a place on the HUD, from its bottom left corner; z below 0 when it is behind the camera.</summary>
        Vector3 OnHud(Vector3 world)
        {
            var p = cam.WorldToScreenPoint(world);
            var h = ScreenToHud(new Vector2(p.x, p.y));
            return new Vector3(h.x, h.y, p.z);
        }

        Vector2 ScreenToHud(Vector2 p)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, p, null, out local)) return new Vector2(-999f, -999f);
            return new Vector2(local.x - hud.rect.xMin, local.y - hud.rect.yMin);
        }

        // ---------- picking by hand ----------

        readonly HashSet<Transform> picked = new HashSet<Transform>();
        bool gathering;

        void SwipeArea(int i)
        {
            var area = UI.Image(near, new Color(1, 1, 1, 0.001f), null, "Swipe");
            area.raycastTarget = true;
            UI.Fill(area.rectTransform, 0, 0, 542, 0);
            area.gameObject.AddComponent<FarmSwipe>().at = p => PickAt(i, p);
        }

        void PickAt(int i, Vector2 screen)
        {
            if (gathering || glide < 1f || !Farm.Ready(i)) return;
            var finger = ScreenToHud(screen);
            var v = views[i];
            foreach (var c in v.cards)
            {
                if (c == null || picked.Contains(c)) continue;
                var h = OnHud(c.position + Vector3.up * 0.35f);
                if (h.z < 0f || (new Vector2(h.x, h.y) - finger).sqrMagnitude > 78f * 78f) continue;
                PickOne(i, c);
            }
            RefreshHud();
            if (picked.Count >= v.cards.Count) Gather(i, 0.45f);
        }

        /// <summary>One plant is picked: it hops up out of the soil and its crop flies to the panel.</summary>
        void PickOne(int i, Transform c)
        {
            picked.Add(c);
            Haptics.Tick();
            if (picked.Count % 3 == 1) AudioManager.I.Sfx("click");
            var from = OnHud(c.position + Vector3.up * 0.4f);
            c.gameObject.SetActive(false);
            Sparkle(c.position + Vector3.up * 0.4f);
            var art = Farm.CropArt(Farm.Crop(Farm.Plot(i).crop));
            if (art == null || near == null) return;
            var im = UI.Image(near, Color.white, art, "Picked"); im.preserveAspect = true; im.raycastTarget = false;
            var to = new Vector2(hud.rect.width - 440f, hud.rect.height - 120f);
            UI.Place(im.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(from.x, from.y), new Vector2(84, 84));
            UI.Tween(0.55f, k =>
            {
                if (im == null) return;
                float e = k * k * (3f - 2f * k);
                im.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(from.x, from.y), to, e) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 130f);
                im.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(k * Mathf.PI) - 0.35f * k);
            }, () => { if (im != null) Object.Destroy(im.gameObject); });
        }

        /// <summary>The Harvest button: the rest is picked row by row, then counted.</summary>
        void PickAll(int i)
        {
            if (gathering || !Farm.Ready(i)) return;
            if (Settings.ReduceMotion) { HarvestAll(i); return; }
            var left = new List<Transform>();
            foreach (var c in views[i].cards) if (c != null && !picked.Contains(c)) left.Add(c);
            gathering = true;
            int done = 0;
            UI.Tween(0.6f, k =>
            {
                if (world == null || focus != i) return;
                while (done < left.Count && done < k * left.Count) PickOne(i, left[done++]);
            }, () => { gathering = false; if (world != null && focus == i) Gather(i, 0.4f); });
        }

        void Gather(int i, float wait)
        {
            if (gathering) return;
            gathering = true;
            UI.Tween(wait, k => { }, () =>
            {
                gathering = false;
                if (world == null) return;
                if (focus == i && Farm.Ready(i)) HarvestAll(i);
            });
        }

        // ---------- water ----------

        void WaterPlot(int i)
        {
            if (!Farm.Water(i)) return;
            AudioManager.I.Sfx("heal");
            var soft = UI.Soft != null ? UI.Soft.texture : null;
            if (dropMesh == null) dropMesh = Meshes.Quad(0.07f, 0.17f, 0.5f);
            for (int k = 0; k < 46; k++)
                Effect(drops, "Drop", dropMesh, soft, views[i].root.position + new Vector3(Random.Range(-1.15f, 1.15f), Random.Range(1f, 2.6f), Random.Range(-1.3f, 1.3f)), Random.Range(0.45f, 0.9f), 3004);
            RefreshAll(); ShowHud();
            GameRoot.I.Toast(Farm.Ready(i) ? "That was all it needed. It's ready!" : "Watered. It will be ready a little sooner.");
        }
        Mesh dropMesh;

        // ---------- a word with the tender ----------

        RectTransform bubble; float bubbleLeft; int bubblePlot = -1, lastLine = -1;

        void TalkTo(int i)
        {
            var hero = Game.DB.Character(Farm.Plot(i).tender);
            if (hero == null) return;
            StopTalk();
            var lines = FarmTalk.Lines(hero, Farm.Crop(Farm.Plot(i).crop), Farm.Ready(i));
            int n = Random.Range(0, lines.Length); if (n == lastLine) n = (n + 1) % lines.Length;
            lastLine = n;
            int bond = Farm.Talk(i);
            var b = UI.Image(near, new Color32(255, 248, 234, 250), UI.ParchmentTablet, "Bubble"); b.raycastTarget = false;
            bubble = b.rectTransform;
            UI.Place(bubble, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(520, 150));
            var t = UI.Text(b.transform, lines[n], 28, new Color32(42, 26, 16, 255), TextAnchor.MiddleCenter);
            UI.Fill(t.rectTransform, 34, 22, 34, 22);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate;
            bubblePlot = i; bubbleLeft = 5f;
            AudioManager.I.Sfx("click");
            if (bond > 0) { AudioManager.I.Sfx("heart"); GameRoot.I.Toast("+" + bond + " bond with " + hero.ShortName); }
            PlaceBubble();
        }

        void PlaceBubble()
        {
            if (bubble == null || bubblePlot < 0) return;
            var w = views[bubblePlot].walker;
            if (w == null || w.root == null) { StopTalk(); return; }
            var h = OnHud(w.root.position + Vector3.up * (w.tall + 0.12f));
            float half = bubble.sizeDelta.x * 0.5f;
            bubble.anchoredPosition = new Vector2(Mathf.Clamp(h.x, half + 24f, hud.rect.width - 566f - half), Mathf.Clamp(h.y, 40f, hud.rect.height - 310f));   // clear of the panel and the back button
        }

        void StopTalk() { if (bubble != null) Object.Destroy(bubble.gameObject); bubble = null; bubblePlot = -1; }

        // ---------- the golden butterfly ----------

        Transform find; Material findMat; Image findTap; float nextFind = 9f, findAge, findSeed;

        void UpdateVisit(float t, float dt)
        {
            if (bubble != null) { bubbleLeft -= dt; if (bubbleLeft <= 0f) StopTalk(); else PlaceBubble(); }
            if (find == null)
            {
                nextFind -= dt;
                if (nextFind > 0f || !Farm.FindLeft) return;
                nextFind = Random.Range(28f, 55f);
                bool dark = tod == Tod.Night || tod == Tod.Dusk;
                findMat = RenderKit.Unlit(dark ? (UI.Soft != null ? UI.Soft.texture : null) : FarmArt.Butterfly(), dark ? new Color(1f, 0.95f, 0.45f, 0.95f) : new Color(1f, 0.8f, 0.2f, 1f), 3005);
                var g = Piece("GoldenFind", dark ? Meshes.Quad(0.42f, 0.42f, 0.5f) : Meshes.Quad(0.5f, 0.5f, 0.5f), findMat, world.transform, Vector3.zero);
                g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                find = g.transform; findAge = 0f; findSeed = Random.value * 40f;
                findTap = UI.Image(hud, new Color(1, 1, 1, 0.001f), null, "FindTap"); findTap.raycastTarget = true;
                UI.Place(findTap.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
                UI.Click(findTap, CatchFind);
                UpdateFind(t);
                return;
            }
            findAge += dt;
            if (findAge > 16f) { EndFind(); return; }   // it flew off; another comes by later
            UpdateFind(t);
            if (Random.value < dt * 7f) Sparkle(find.position);
        }

        void UpdateFind(float t)
        {
            // it wanders over the plots, in front of whatever is being looked at
            float s = t * 0.5f + findSeed;
            var mid = focus >= 0 ? PlotPos(focus) + new Vector3(-0.2f, 1.5f, -0.4f) : new Vector3(0f, 1.9f, 1.2f);
            float wide = focus >= 0 ? 1.7f : 6f;
            float leave = Mathf.Clamp01((findAge - 14f) / 2f);
            find.position = mid + new Vector3(Mathf.Sin(s) * wide, Mathf.Sin(s * 2.3f) * 0.28f + leave * leave * 3f, Mathf.Cos(s * 0.8f) * 0.7f);
            find.rotation = Quaternion.LookRotation(find.position - cam.transform.position) * Quaternion.Euler(0f, 0f, Mathf.Sin(s * 1.7f) * 18f);
            find.localScale = new Vector3(tod == Tod.Night || tod == Tod.Dusk ? 1f : 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 9f)), 1f, 1f);
            var h = OnHud(find.position);
            findTap.rectTransform.anchoredPosition = new Vector2(h.x, h.y);
            findTap.transform.SetAsLastSibling();
        }

        void CatchFind()
        {
            if (find == null) return;
            var at = find.position;
            var got = Farm.Catch();
            EndFind();
            if (got == null) return;
            for (int k = 0; k < 10; k++) Sparkle(at + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.3f, 0.3f), 0f));
            AudioManager.I.Sfx("coin"); Haptics.Tick();
            GameRoot.I.Toast((tod == Tod.Night || tod == Tod.Dusk ? "A bright firefly! " : "A golden butterfly! ") + got);
            RefreshHud();
        }

        void EndFind()
        {
            if (find != null) Object.Destroy(find.gameObject);
            if (findTap != null) Object.Destroy(findTap.gameObject);
            if (findMat != null) Object.Destroy(findMat);
            find = null; findTap = null; findMat = null;
        }
    }

    /// <summary>What a tender says when you talk to him, by his nature and how his crop is doing. First drafts (29 Dec): Kyle
    /// hasn't read these lines yet.</summary>
    public static class FarmTalk
    {
        public static string[] Lines(CharacterData hero, Farm.CropDef crop, bool ready)
        {
            string c = crop != null ? crop.name.ToLowerInvariant() : "";
            switch (hero.personality)
            {
                case Personality.Cheerful:
                    return crop == null ? new[] { "All this good mud, and nothing in it! Pick something, Weaver!", "Can we grow something orange? I like orange." }
                         : ready ? new[] { "Look at it! Look at it! We did that!", "Ready! Bring the big basket!" }
                         : new[] { "I told the " + c + " a joke. I think it grew.", "Muddy to the knees. Best day all week." };
                case Personality.Stoic:
                    return crop == null ? new[] { "The soil is ready. So am I.", "Empty ground. It won't stay that way." }
                         : ready ? new[] { "It's done. Good work, all of us.", "Ready. Take it before the birds do." }
                         : new[] { "It grows. I wait. That is the job.", "Quiet out here. I don't mind it." };
                case Personality.Brooding:
                    return crop == null ? new[] { "Bare earth. It's waiting for something.", "Give me a seed. I'd rather be busy." }
                         : ready ? new[] { "Hm. It came up well. Don't look so surprised.", "Things do grow, if you stay long enough." }
                         : new[] { "No one asks questions in a field. I like that.", "The " + c + " listens better than most people." };
                case Personality.Fierce:
                    return crop == null ? new[] { "Give me something to plant. I'm getting bored!", "I didn't roll up my sleeves for nothing." }
                         : ready ? new[] { "Ha! Biggest on the lake. Go on, look around!", "Ready! Who said I couldn't farm?" }
                         : new[] { "I fought three weeds this morning. I won.", "Grow faster, " + c + ". That's an order." };
                case Personality.Suave:
                    return crop == null ? new[] { "Such a fine plot, and so empty. Shall we fix that?", "I dressed for this, you know. Do plant something." }
                         : ready ? new[] { "Beautiful, isn't it? The " + c + " is nice too.", "Ready when you are, Weaver." }
                         : new[] { "Mud on my best sleeves. The things I do for you.", "Patience. The best things take their time." };
                case Personality.Gracious:
                    return crop == null ? new[] { "The lake gave us good soil. Let's thank it with a seed.", "What would you like to grow, Weaver?" }
                         : ready ? new[] { "There's enough here to share. That's the best part.", "It's ready. Would you like to pick it with me?" }
                         : new[] { "I sang to the " + c + " a little. Please don't tell anyone.", "It's peaceful here. Thank you for asking me." };
                case Personality.Honorable:
                    return crop == null ? new[] { "Give me a crop, and I'll guard it well.", "An empty field feeds no one. Let's begin." }
                         : ready ? new[] { "I said I'd see it grown. Here it is.", "The harvest is yours, Weaver. I'm glad I could help." }
                         : new[] { "Every row is straight. I checked twice.", "Feeding a city is worthy work." };
                default:
                    return crop == null ? new[] { "Nothing planted, nothing to guard. Easiest job I've had.", "Slip me a seed and I'll make it worth your while." }
                         : ready ? new[] { "Ready! I only tasted one. Maybe two.", "Quick, before someone counts them." }
                         : new[] { "I'm working. This is what working looks like.", "An egret keeps staring at me. I think it knows." };
            }
        }
    }
}
