using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Small text made as big as its place allows (Kyle, 27 Dec 2026: the game is played on a phone, where 20 points are little
    /// over a millimetre). UI.Text starts such a text at the larger size (UI.PhoneSize); this steps it back down, never below
    /// the size it always had (UI.LeastSize), when the words would spill out of their box or break onto a line that has no room.
    /// A text whose size somebody sets by hand afterwards is left alone.
    /// </summary>
    public class GrowText : MonoBehaviour
    {
        public int least, most;
        Text t; RectTransform rt;
        string words; Vector2 box = new Vector2(-1f, -1f); int set;

        void Awake() { t = GetComponent<Text>(); rt = (RectTransform)transform; }

        void LateUpdate()
        {
            if (t == null || most <= least) { enabled = false; return; }
            if (set == 0) set = most;
            if (t.fontSize != set) { enabled = false; return; }   // sized by its owner
            var r = rt.rect.size;
            if (r.x < 2f) return;                                   // not laid out yet
            string now = t.text;
            if (ReferenceEquals(now, words)) { if (Mathf.Abs(r.x - box.x) < 0.5f && Mathf.Abs(r.y - box.y) < 0.5f) return; }
            else if (words != null && now != null && now.Length == words.Length && Mathf.Abs(r.x - box.x) < 0.5f && Mathf.Abs(r.y - box.y) < 0.5f) { words = now; return; }   // a counter ticking
            words = now; box = r;
            if (string.IsNullOrEmpty(now)) return;
            if (t.resizeTextForBestFit)
            {
                // best fit does the shrinking, but it only minds the height once the text may not overflow it
                if (t.verticalOverflow == VerticalWrapMode.Overflow && r.y > t.resizeTextMinSize * 1.3f) t.verticalOverflow = VerticalWrapMode.Truncate;
                enabled = false; return;
            }
            int size = most;
            for (; size > least; size--) { t.fontSize = size; if (Fits(r, size)) break; }
            t.fontSize = set = size;
        }

        bool Fits(Vector2 r, int size)
        {
            if (r.y < 4f) return false;                             // a box with no height: its text was meant to hang out, at its old size
            if (t.preferredHeight > r.y + 2f) return false;
            return r.y >= size * 2.3f || t.preferredWidth <= r.x + 1f;   // a one-line box: one line
        }
    }

    /// <summary>Keeps a popup on the screen: one that has grown taller than the screen is drawn a little smaller.</summary>
    public class FitPanel : MonoBehaviour
    {
        void LateUpdate()
        {
            var rt = (RectTransform)transform; var p = rt.parent as RectTransform;
            if (p == null || rt.rect.height < 10f) return;
            float most = (p.rect.height - 24f) / rt.rect.height;
            if (most < 1f && rt.localScale.x > most) rt.localScale = new Vector3(most, most, 1f);
        }
    }

    /// <summary>
    /// A tap that just misses a button still counts (Kyle, 27 Dec 2026). When a quick tap lands where nothing answers, the
    /// nearest button within Reach is pressed instead. A tap that something did take (a card, a map, a popup's edge) is never
    /// given to anybody else, so buttons can't steal from their neighbours.
    /// </summary>
    public partial class TapAssist : MonoBehaviour
    {
        /// <summary>How far from the finger a button is still found, in canvas units (about 2.5 mm on a phone).</summary>
        public const float Reach = 40f;
        public Canvas canvas;
        Vector2 from; float at; bool down; Button target;
        readonly List<RaycastResult> hits = new List<RaycastResult>();

        void Update()
        {
            try
            {
                if (Input.touchCount == 1)
                {
                    var t = Input.GetTouch(0);
                    if (t.phase == TouchPhase.Began) Down(t.position);
                    else if (t.phase == TouchPhase.Ended) Up(t.position);
                    else if (t.phase == TouchPhase.Canceled) down = false;
                }
                else if (Input.touchCount > 1) down = false;
                else if (Input.GetMouseButtonDown(0)) Down(Input.mousePosition);
                else if (Input.GetMouseButtonUp(0)) Up(Input.mousePosition);
            }
            catch (InvalidOperationException) { enabled = false; }   // new Input System only
        }

        // The button is chosen as the finger lands, not as it lifts: by then the tap may have closed the page it was meant for.
        [AutoStaticsCleanup] static float restUntil;
        /// <summary>No help for the next moment: the screen is reading taps itself (choosing a target in battle).</summary>
        public static void Rest() { restUntil = Time.unscaledTime + 0.15f; }

        void Down(Vector2 p) { from = p; at = Time.unscaledTime; target = Time.unscaledTime < restUntil ? null : Near(p); down = target != null; }

        void Up(Vector2 p)
        {
            if (!down) return;
            down = false;
            if (Time.unscaledTime - at > 0.4f || (p - from).magnitude > 24f * Unit) return;   // a hold or a drag
            if (target == null || !target.isActiveAndEnabled || !target.IsInteractable()) return;
            ExecuteEvents.Execute(target.gameObject, new PointerEventData(EventSystem.current) { position = from }, ExecuteEvents.pointerClickHandler);
        }

        float Unit { get { return canvas != null ? Mathf.Max(0.01f, canvas.scaleFactor) : 1f; } }

        /// <summary>The nearest button to a tap that nothing takes; none when something takes it.</summary>
        Button Near(Vector2 p)
        {
            var es = EventSystem.current;
            if (es == null) return null;
            var ped = new PointerEventData(es);
            var top = Top(es, ped, p);
            if (top == null) return null;                          // the bare battlefield, which reads its own taps
            if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) != null || ExecuteEvents.GetEventHandler<IPointerDownHandler>(top) != null) return null;
            for (int ring = 1; ring <= 3; ring++)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var g = Top(es, ped, p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Reach * ring / 3f * Unit));
                    var go = g != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(g) : null;
                    var b = go != null ? go.GetComponent<Button>() : null;
                    if (b != null && b.IsInteractable()) return b;
                }
            return null;
        }

        GameObject Top(EventSystem es, PointerEventData ped, Vector2 p)
        {
            ped.position = p; hits.Clear(); es.RaycastAll(ped, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }
    }
}
