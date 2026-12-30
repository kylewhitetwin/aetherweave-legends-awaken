using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Mapach brings the mail (Kyle, 29 Dec): when an unread letter waits, he runs in along the foot of the Home screen with the
    /// bundle on his back and stops beside the Codex and Mail banners, hopping now and then with a letter held up. A tap on him
    /// opens the mail. He runs once for each new letter; until it is read he stands there whenever you are Home.
    /// </summary>
    public class MailRunner : MonoBehaviour
    {
        const float Size = 184f, Foot = 10f, Speed = 760f, Wait = 1.1f;
        [AutoStaticsCleanup] static string ranFor;   // the newest unread letter he has already run in with

        [AutoStaticsCleanup] static bool trying;     // the test button: he comes even with every letter read

        RectTransform rt, beside, stage;
        Image art;
        float x, stop, hold = Wait, step, hop = -1f, nextHop = 2.5f;
        bool there, sized;
        string letter;

        /// <summary>The newest letter not read yet; null when there is none.</summary>
        public static string Newest()
        {
            if (Game.Save == null) return null;
            foreach (var m in MailSys.All) if (m != null && !m.read) return string.IsNullOrEmpty(m.id) ? "letter" : m.id;
            return null;
        }

        /// <summary>Testing: he runs in now, letter or not.</summary>
        public static void Try()
        {
            trying = true; ranFor = null;
            if (GameRoot.I.CurrentId == ScreenId.Home) GameRoot.I.RefreshScreen(); else GameRoot.I.Navigate(ScreenId.Home);
        }

        /// <summary>Puts him on the Home screen if a letter waits. beside: the row of banners he stops next to.</summary>
        public static void On(RectTransform home, RectTransform beside)
        {
            string id = Newest();
            if (id == null && trying) id = "test";
            trying = false;
            var pic = Resources.Load<Sprite>("Mail/mail_carry");
            if (id == null || pic == null || beside == null || Tutorial.Active) return;
            var i = UI.Image(home, Color.white, pic, "MailRunner");
            i.type = Image.Type.Simple; i.preserveAspect = true;
            var r = i.gameObject.AddComponent<MailRunner>();
            r.art = i; r.rt = i.rectTransform; r.stage = home; r.beside = beside; r.letter = id;
            r.there = ranFor == id || Settings.ReduceMotion || Settings.BatterySaver;
            r.rt.anchorMin = r.rt.anchorMax = Vector2.zero; r.rt.pivot = new Vector2(0.5f, 0f);
            r.rt.sizeDelta = new Vector2(Size, Size);
            r.x = -Size; r.rt.anchoredPosition = new Vector2(r.x, Foot);
            UI.Click(i, MailUI.Show);
            i.raycastTarget = true;
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (!sized)
            {
                if (stage.rect.width < 10f || beside == null) return;
                sized = true;
                var c = new Vector3[4]; beside.GetWorldCorners(c);
                stop = stage.InverseTransformPoint(c[0]).x - stage.rect.xMin - Size * 0.36f;   // just left of the banners
                if (there) { ranFor = letter; x = stop; }
            }
            float up = 0f, tilt = 0f;
            if (!there)
            {
                if (GameRoot.I != null && GameRoot.I.ModalOpen) return;   // not behind a window: he waits, or stops where he is
                if ((hold -= dt) > 0f) return;
                ranFor = letter;
                x = Mathf.MoveTowards(x, stop, Speed * dt);
                step += dt * 4.6f;
                up = Mathf.Abs(Mathf.Sin(step * Mathf.PI)) * 24f; tilt = -4f + Mathf.Sin(step * Mathf.PI * 2f) * 3f;
                if (x >= stop) { there = true; hop = 0f; AudioManager.I.Sfx("flip"); }
            }
            else
            {
                if (hop < 0f && !Settings.ReduceMotion && (nextHop -= dt) <= 0f) { hop = 0f; nextHop = 3.4f; }
                if (hop >= 0f)
                {
                    hop += dt / 0.36f;
                    if (hop >= 1f) hop = -1f; else up = 4f * hop * (1f - hop) * 20f;
                }
            }
            rt.anchoredPosition = new Vector2(x, Foot + up);
            rt.localEulerAngles = new Vector3(0f, 0f, tilt);
        }
    }
}
