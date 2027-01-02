using Unity.Scripting.LifecycleManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Ultimates on screen, for the 2D and the 3D battle alike: each hero's ultimate video the first time he uses it in
    /// a mission (owner, 21 Dec), then the quick drawn cut-in; enemy hero-boss cut-ins. Moved out of BattleScreen.
    /// </summary>
    public partial class UltimateShow
    {
        readonly System.Func<float> speed;
        readonly System.Func<bool> ended;
        public UltimateShow(System.Func<float> speed, System.Func<bool> ended) { this.speed = speed; this.ended = ended; }

        /// <summary>A mission won: the next one (even this one again) shows the videos again.</summary>
        public static void MissionWon() { ultShownMission = null; }

        public IEnumerator Hero(RectTransform fx, BattleUnit u, string ultName)
        {
            Haptics.Ultimate();
            // a hero with an ultimate video plays it (its own music and voice line) in place of the drawn cut-in
            UltimateCinematic video;
            if (u != null && u.isHero && u.hero != null && videos.TryGetValue(u.hero.id, out video) && video != null && !video.Failed)
            {
                bool played = false;
                yield return PlayUltimateVideo(video, ok => played = ok);
                if (played)
                {
                    // shown once this mission (Skip counts): later ultimates use the drawn cut-in, and the clip is freed
                    ultShown.Add(u.hero.id);
                    video.Dispose(); videos.Remove(u.hero.id);
                    yield break;
                }
            }
            // no voice here: the ultimate lines live in the ultimate videos only (owner, 20 Dec)
            if (u == null || !u.isHero || (u.hero != null && !u.hero.ultimate.playCutIn)) { AudioManager.I.Sfx("ult"); yield return new WaitForSecondsRealtime(0.3f / Mathf.Max(1f, speed())); yield break; }
            yield return Art(fx, u.hero.GetBattleSprite(u.costume), u.hero.GetTint(u.costume), u.hero.displayName, ultName, u.element, u.hero.ultimate.effect, false);
        }

        /// <summary>Full-screen ultimate cut-in. Enemy cut-ins come from the right with a darker band.</summary>
        /// <summary>The new battle stage (owner, 22 Dec: "Video first, then sequence"): only his video, if he has one ready
        /// and hasn't shown it this mission. done(true) when it played (his on-stage leap and hit follow; no drawn cut-in).</summary>
        public IEnumerator VideoOnly(BattleUnit u, System.Action<bool> done)
        {
            UltimateCinematic video;
            if (u == null || !u.isHero || u.hero == null || !videos.TryGetValue(u.hero.id, out video) || video == null || video.Failed) { done(false); yield break; }
            Haptics.Ultimate();
            bool played = false;
            yield return PlayUltimateVideo(video, ok => played = ok);
            if (played) { ultShown.Add(u.hero.id); video.Dispose(); videos.Remove(u.hero.id); }
            done(played);
        }

        public IEnumerator Art(RectTransform fx, Sprite artSprite, Color tint, string whoName, string ultName, Element element, BattleEffect effect, bool enemy)
        {
            if (effect != null) AudioManager.I.PlayEffect(effect);
            AudioManager.I.Sfx(enemy ? "boss" : "ult");
            var o = UI.Fill(UI.Node("CutIn", fx));
            var dim = UI.Image(o, new Color(0, 0, 0, 0.55f), UI.White, "Dim"); UI.Fill(dim.rectTransform);
            var band = UI.Image(o, Color.white, UI.White, "Band");
            var g = band.gameObject.AddComponent<UIGradient>(); g.top = enemy ? Color.Lerp(ElementInfo.Color(element), new Color32(120, 20, 40, 255), 0.5f) : ElementInfo.Color(element); g.bottom = new Color32(14, 12, 10, 255);
            UI.Place(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2600, 520));
            band.rectTransform.localEulerAngles = new Vector3(0, 0, enemy ? -7 : 7);
            for (int i = 0; i < 14; i++)
            {
                var line = UI.Image(band.transform, new Color(1, 1, 1, 0.16f), UI.White, "Speed");
                UI.Place(line.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(i * 190, Random.Range(-220f, 220f)), new Vector2(Random.Range(120f, 340f), 4));
            }
            var art = UI.FadedArt(o, artSprite, tint);
            UI.Place(art.rectTransform, new Vector2(enemy ? 0.7f : 0.3f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 900));
            var who = UI.Text(o, whoName, 34, Color.white, enemy ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true);
            UI.Place(who.rectTransform, new Vector2(enemy ? 0.07f : 0.93f, 0.56f), new Vector2(enemy ? 0 : 1, 0.5f), Vector2.zero, new Vector2(1100, 50));
            var nm = UI.Text(o, ultName, 92, enemy ? new Color32(255, 150, 140, 255) : new Color32(255, 226, 140, 255), enemy ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true, FontStyle.BoldAndItalic);
            UI.Outline(nm, new Color(0, 0, 0, 0.8f), 3);
            UI.Place(nm.rectTransform, new Vector2(enemy ? 0.07f : 0.93f, 0.46f), new Vector2(enemy ? 0 : 1, 0.5f), Vector2.zero, new Vector2(1300, 120));
            float dir = enemy ? -1 : 1;
            var cg = o.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            float dur = Game.DB.battle.ultimateCutInSeconds / Mathf.Max(1f, speed()), t = 0;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float inK = UI.EaseOut(Mathf.Clamp01(k * 4));
                art.rectTransform.anchoredPosition = new Vector2(dir * (Mathf.Lerp(-700, 0, inK) + k * 60), 0);
                band.rectTransform.localScale = new Vector3(1, Mathf.Clamp01(k * 6), 1);
                nm.rectTransform.anchoredPosition = new Vector2(dir * Mathf.Lerp(400, 0, UI.EaseOut(Mathf.Clamp01(k * 3 - 0.3f))), 0);
                cg.alpha = k > 0.85f ? 1 - (k - 0.85f) / 0.15f : 1;
                foreach (Transform s in band.transform) s.localPosition += new Vector3(-dir * 3000 * Time.unscaledDeltaTime, 0, 0);
                yield return null;
            }
            Object.Destroy(o.gameObject);
        }

        // ---------- ultimate videos ----------

        readonly Dictionary<string, UltimateCinematic> videos = new Dictionary<string, UltimateCinematic>();
        // owner, 21 Dec: each hero's video plays only the first time he uses his ultimate in a mission; after that, the
        // quick drawn cut-in. Retrying the same mission (after a loss) doesn't bring the videos back; winning it, or
        // starting a different one, does. Static, so it outlives the screen being rebuilt for a Retry.
        [AutoStaticsCleanup] static readonly HashSet<string> ultShown = new HashSet<string>();
        [AutoStaticsCleanup] static string ultShownMission;

        /// <summary>Loads the ultimate video of each hero on the team who has one, so it plays without a wait.</summary>
        public void Prepare(List<BattleUnit> heroes, string missionKey)
        {
            Dispose();
            if (ultShownMission != missionKey) { ultShown.Clear(); ultShownMission = missionKey; }   // a different mission: everyone's videos again
            if (!Settings.UltimateVideos) return;
            foreach (var u in heroes)
            {
                if (u == null || u.hero == null || videos.ContainsKey(u.hero.id) || ultShown.Contains(u.hero.id)) continue;   // already shown this mission: not even loaded
                var c = UltimateCinematic.Prepare(u.hero.id);
                if (c != null) videos[u.hero.id] = c;
            }
        }

        // the video now covering the screen. The battle stops its coroutine when it closes, so nothing else would take the
        // cover away: retreating as an Ultimate began left the game behind it (27 Dec)
        RectTransform cover;

        public void Dispose()
        {
            if (cover != null) { Object.Destroy(cover.gameObject); AudioManager.I.Duck(1f, 0.6f); }
            cover = null;
            foreach (var c in videos.Values) if (c != null) c.Dispose();
            videos.Clear();
        }

        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] public static float ClosedAt = -9f;   // when the last video left the screen

        /// <summary>Plays an ultimate video over the whole screen. Skip cuts it short. Reports false if the clip
        /// could not start (the drawn cut-in plays instead).</summary>
        IEnumerator PlayUltimateVideo(UltimateCinematic c, System.Action<bool> done)
        {
            float wait = 0;
            while (!c.Ready && !c.Failed && wait < 1.5f) { wait += Time.unscaledDeltaTime; yield return null; }
            if (!c.Ready || c.Failed) { done(false); yield break; }

            AudioManager.I.Duck(0f, 0.25f);
            var o = GameRoot.I.Overlay("UltimateVideo");
            cover = o;
            var black = CoverScreen.On(UI.Image(o, new Color(0, 0, 0, 0), UI.White, "Black"));
            black.raycastTarget = true;
            var vgo = new GameObject("Video", typeof(RectTransform));
            vgo.transform.SetParent(o, false);
            var raw = vgo.AddComponent<RawImage>();
            raw.texture = c.texture;
            raw.raycastTarget = false;
            raw.color = new Color(1, 1, 1, 0);
            CoverScreen.On(raw, c.Aspect);
            bool skip = false;
            var skipBtn = UI.Button(o, "Skip  ›", () => skip = true, BtnStyle.Dark, 24);
            UI.Place((RectTransform)skipBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(170, 60));
            var skipGroup = skipBtn.gameObject.AddComponent<CanvasGroup>();
            skipGroup.alpha = 0; skipGroup.interactable = false;

            // a rising whoosh pulls the screen into the video; most clips open quietly, so it fills that first moment
            AudioManager.I.Sfx("whoosh");
            c.Play();
            float t = 0;
            while (c.player != null && c.player.frame < 1 && !c.Failed && t < 1.5f) { t += Time.unscaledDeltaTime; yield return null; }

            float shown = 0, safety = 0, len = c.Length;
            while (!c.Ended && !skip && !c.Failed && safety < len + 3f && !ended())
            {
                float d = Time.unscaledDeltaTime;
                if (Application.isFocused) safety += d;
                shown += d;
                // fade in from the battle, and out over the clip's last few frames
                float vt = c.Time;
                float a = Mathf.Clamp01(shown / 0.25f) * Mathf.Clamp01((len - vt) / 0.3f + 0.15f);
                raw.color = new Color(1, 1, 1, a);
                black.color = new Color(0, 0, 0, Mathf.Clamp01(shown / 0.25f) * 0.9f);
                if (shown > 0.6f && skipGroup.alpha < 0.85f) { skipGroup.alpha = Mathf.Min(0.85f, skipGroup.alpha + d * 2f); skipGroup.interactable = true; }
                yield return null;
            }
            skipGroup.alpha = 0; skipGroup.interactable = false;
            float from = raw.color.a, vol = c.audio != null ? c.audio.volume : 0f;
            yield return UI.TweenRoutine(skip ? 0.18f : 0.25f, k =>
            {
                if (raw != null) raw.color = new Color(1, 1, 1, from * (1 - k));
                if (black != null) black.color = new Color(0, 0, 0, 0.9f * (1 - k));
                if (c.audio != null) c.audio.volume = vol * (1 - k);
            });
            if (o != null) Object.Destroy(o.gameObject);
            cover = null; ClosedAt = Time.unscaledTime;
            c.Rewind();
            AudioManager.I.Duck(1f, 0.6f);
            done(true);
        }

    }
}
