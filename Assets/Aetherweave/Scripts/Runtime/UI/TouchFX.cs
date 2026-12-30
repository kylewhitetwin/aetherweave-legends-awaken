using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// A gold ripple with a few sparkles wherever the screen is touched (or clicked).
    /// Lives on its own layer above everything else and never blocks input.
    /// </summary>
    public partial class TapFX : MonoBehaviour
    {
        public RectTransform layer;
        [AutoStaticsCleanup] public static bool Enabled = true;

        const float Life = 0.42f;
        const int Sparks = 5;

        class Fx
        {
            public RectTransform root;
            public Image ring, glow;
            public Image[] sparks;
            public Vector2[] dirs;
            public float age;
        }

        readonly List<Fx> live = new List<Fx>();
        readonly Stack<Fx> pool = new Stack<Fx>();

        void Update()
        {
            if (layer == null) return;
            if (Enabled)
            {
                try
                {
                    if (Input.touchCount > 0)
                    {
                        for (int i = 0; i < Input.touchCount; i++)
                        {
                            var t = Input.GetTouch(i);
                            if (t.phase == TouchPhase.Began) Spawn(t.position);
                        }
                    }
                    else if (Input.GetMouseButtonDown(0)) Spawn(Input.mousePosition);
                }
                catch (InvalidOperationException) { enabled = false; return; } // new Input System only
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var f = live[i];
                f.age += dt;
                float k = Mathf.Clamp01(f.age / Life);
                float e = UI.EaseOut(k);
                float fade = 1f - k;
                f.ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(28f, 120f, e);
                f.ring.color = new Color(UI.GoldLight.r, UI.GoldLight.g, UI.GoldLight.b, 0.9f * fade);
                f.glow.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(70f, 40f, e);
                f.glow.color = new Color(1f, 0.93f, 0.7f, 0.55f * fade * fade);
                for (int s = 0; s < f.sparks.Length; s++)
                {
                    var rt = f.sparks[s].rectTransform;
                    rt.anchoredPosition = f.dirs[s] * Mathf.Lerp(10f, 78f, e);
                    float sz = Mathf.Lerp(16f, 6f, k);
                    rt.sizeDelta = new Vector2(sz, sz);
                    f.sparks[s].color = new Color(UI.Gold.r, UI.Gold.g, UI.Gold.b, fade);
                }
                if (k >= 1f)
                {
                    f.root.gameObject.SetActive(false);
                    live.RemoveAt(i);
                    pool.Push(f);
                }
            }
        }

        void Spawn(Vector2 screen)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out local)) return;
            var f = pool.Count > 0 ? pool.Pop() : Make();
            f.root.gameObject.SetActive(true);
            f.root.SetAsLastSibling();
            f.root.anchoredPosition = local;
            f.age = 0;
            float a0 = UnityEngine.Random.value * Mathf.PI * 2f;
            for (int s = 0; s < f.dirs.Length; s++)
            {
                float a = a0 + s * Mathf.PI * 2f / f.dirs.Length + UnityEngine.Random.Range(-0.3f, 0.3f);
                f.dirs[s] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(0.75f, 1.1f);
                f.sparks[s].rectTransform.localEulerAngles = new Vector3(0, 0, UnityEngine.Random.Range(0f, 90f));
            }
            live.Add(f);
        }

        Fx Make()
        {
            var f = new Fx();
            f.root = UI.Node("Tap", layer);
            f.root.anchorMin = f.root.anchorMax = new Vector2(0.5f, 0.5f);
            f.root.sizeDelta = Vector2.zero;
            f.glow = UI.Image(f.root, Color.clear, UI.Soft, "Glow");
            f.ring = UI.Image(f.root, Color.clear, UI.Ring, "Ring");
            f.sparks = new Image[Sparks];
            f.dirs = new Vector2[Sparks];
            for (int s = 0; s < Sparks; s++) f.sparks[s] = UI.Image(f.root, Color.clear, UI.Diamond, "Spark");
            foreach (var g in f.root.GetComponentsInChildren<Graphic>(true))
            {
                g.raycastTarget = false;
                var rt = g.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
            }
            return f;
        }
    }

    /// <summary>Buttons sink a little while pressed, so a tap feels like it landed.</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float Pressed = 0.94f;
        Vector3 rest;
        bool down;
        Selectable sel;

        void Awake() { sel = GetComponent<Selectable>(); }

        public void OnPointerDown(PointerEventData e)
        {
            if (down || (sel != null && !sel.IsInteractable())) return;
            down = true;
            rest = transform.localScale;
            transform.localScale = rest * Pressed;
        }

        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { Release(); }
        void OnDisable() { Release(); }

        void Release()
        {
            if (!down) return;
            down = false;
            transform.localScale = rest;
        }
    }
}

namespace Aetherweave
{
    /// <summary>
    /// Turns finger (or mouse) drags over an area into a horizontal movement, 1:1 in UI units.
    /// Used by the Feather Catch mini-game: grab the icon, or drag anywhere, and it follows the finger.
    /// </summary>
    public class DragPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public bool Held { get; private set; }
        RectTransform rt;
        Vector2 last;
        bool hasLast;
        float pending;

        void Awake() { rt = (RectTransform)transform; }

        bool Local(PointerEventData e, out Vector2 p)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out p);
        }

        public void OnPointerDown(PointerEventData e) { Held = true; hasLast = Local(e, out last); }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e)
        {
            Vector2 p;
            if (!Local(e, out p)) return;
            if (hasLast) pending += p.x - last.x;
            last = p; hasLast = true;
        }
        public void OnEndDrag(PointerEventData e) { Held = false; hasLast = false; }
        public void OnPointerUp(PointerEventData e) { Held = false; hasLast = false; }

        /// <summary>The horizontal distance dragged since the last call.</summary>
        public float TakeDelta() { float d = pending; pending = 0; return d; }
    }
}

namespace Aetherweave
{
    /// <summary>
    /// Press and hold (about half a second, without moving) to run <see cref="onHold"/>.
    /// The hold cancels the tap, so holding a button shows its details instead of pressing it.
    /// Moving the finger (scrolling) cancels the hold.
    /// </summary>
    public class HoldInfo : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action onHold;
        public float delay = 0.45f;
        PointerEventData press;
        float held;

        public void OnPointerDown(PointerEventData e) { press = e; held = 0; }
        public void OnPointerUp(PointerEventData e) { press = null; }
        public void OnPointerExit(PointerEventData e) { press = null; }
        void OnDisable() { press = null; }

        void Update()
        {
            if (press == null) return;
            if (press.dragging || (press.position - press.pressPosition).sqrMagnitude > 28f * 28f) { press = null; return; }
            held += Time.unscaledDeltaTime;
            if (held < delay) return;
            press.eligibleForClick = false; // releasing now won't also tap
            press = null;
            Haptics.Tick();
            if (onHold != null) onHold();
        }
    }
}

namespace Aetherweave
{
    /// <summary>A sideways swipe (or mouse drag) on a graphic: left goes to the next item, right to the previous one.</summary>
    public class SwipeNav : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action onNext, onPrev;
        public float threshold = 110f;
        Vector2 start;

        public void OnBeginDrag(PointerEventData e) { start = e.position; }
        public void OnDrag(PointerEventData e) { }
        public void OnEndDrag(PointerEventData e)
        {
            var d = e.position - start;
            float scale = Screen.height / 1080f; // threshold in layout units
            if (Mathf.Abs(d.x) < threshold * scale || Mathf.Abs(d.x) < Mathf.Abs(d.y) * 1.3f) return;
            if (d.x < 0) { if (onNext != null) onNext(); }
            else if (onPrev != null) onPrev();
        }
    }

    /// <summary>Idle motion for character art: a slow breath (slight scale) and sway.</summary>
    public class IdleBreath : MonoBehaviour
    {
        public float amount = 0.018f, sway = 5f, speed = 0.33f;
        RectTransform rt;
        Vector2 home;
        float phase;

        // one shared clock (no random phase), so a page rebuilt by a tab change carries on mid-motion instead of jumping
        void Awake() { rt = (RectTransform)transform; phase = 0f; }
        void Start() { home = rt.anchoredPosition; }
        void Update()
        {
            float t = (Time.unscaledTime + phase) * speed * Mathf.PI * 2f;
            rt.localScale = Vector3.one * (1f + amount * (0.5f + 0.5f * Mathf.Sin(t)));
            rt.anchoredPosition = home + new Vector2(0, sway * Mathf.Sin(t * 0.5f));
        }
    }

    /// <summary>
    /// A sunken, pressed-in look for the selected top bar tab: the gradient flips darker, the label sits a little lower,
    /// and a shadow lines the top edge.
    /// </summary>
    public class PressedLook : MonoBehaviour
    {
        public bool On { get; private set; }
        bool ready;
        UIGradient g;
        Color top, bottom;
        Image shade, trim;
        Color trimColor;
        readonly List<RectTransform> content = new List<RectTransform>();
        readonly List<Vector2> homes = new List<Vector2>();

        void Init()
        {
            // once only (Kyle, 29 Dec): the side menu's tiles have no gradient, so testing that ran this on every visit, and each
            // time added another dark line and took the pushed-down icon for its resting place: the menu sank as you played
            if (ready) return;
            ready = true;
            g = GetComponent<UIGradient>();
            if (g != null) { top = g.top; bottom = g.bottom; }
            var tr = transform.Find(UI.TrimName);
            if (tr != null) { trim = tr.GetComponent<Image>(); if (trim != null) trimColor = trim.color; }
            foreach (Transform ch in transform)
            {
                var r = ch as RectTransform;
                if (r == null || ch.name == "TouchPad" || ch.name == UI.TrimName) continue;
                content.Add(r); homes.Add(r.anchoredPosition);
            }
            shade = UI.Image(transform, new Color(0, 0, 0, 0.35f), UI.White, "PressShade");
            shade.raycastTarget = false;
            UI.Place(shade.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 6));
            shade.rectTransform.anchorMax = new Vector2(1, 1); shade.rectTransform.offsetMin = new Vector2(16, -9); shade.rectTransform.offsetMax = new Vector2(-16, -3); // inside the stepped corners
            var le = shade.gameObject.AddComponent<LayoutElement>(); le.ignoreLayout = true;
        }

        public void Apply(bool on)
        {
            Init();
            On = on;
            if (g != null)
            {
                g.top = on ? bottom * new Color(0.7f, 0.7f, 0.7f, 1f) : top;
                g.bottom = on ? top * new Color(0.82f, 0.82f, 0.82f, 1f) : bottom;
                var gr = GetComponent<Graphic>(); if (gr != null) gr.SetVerticesDirty();
            }
            for (int i = 0; i < content.Count; i++) if (content[i] != null) content[i].anchoredPosition = homes[i] + (on ? new Vector2(0, -3) : Vector2.zero);
            shade.gameObject.SetActive(on);
            if (trim != null) { trim.color = on ? UI.TrimColorFor(trim, UI.GoldBright) : trimColor; UI.SelectGlow(trim, on); } // the current tab is picked out in gold, with Muse's glow behind a painted border
        }
    }
}
