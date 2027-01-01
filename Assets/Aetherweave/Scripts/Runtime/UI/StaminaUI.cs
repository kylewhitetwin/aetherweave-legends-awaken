using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>What a battle is for: a campaign stage, or an event mission.</summary>
    public class BattleRequest
    {
        public StageData stage;
        public EventData ev;
        public EventMission mission;
        public TowerData tower;
        public DungeonData dungeon;
        public int floor;
        /// <summary>A banner's trial battle: its featured heroes as guests, no stamina, no campaign progress.</summary>
        public BannerData trial;
    }

    /// <summary>The stamina window (Kyle, 29 Dec, from the picture he approved): the bar, and two cards, a drink or a refill for gems.
    /// It opens from the counter in the top bar, the account page, and a mission that needs more.</summary>
    public static class StaminaUI
    {
        public static void ShowRefill(string reason = null)
        {
            var db = Game.DB;
            var m = GameRoot.I.Modal(1260);
            GameRoot.ModalTitle(m, "Stamina");
            var x = UI.Button(m, "X", GameRoot.I.CloseModal, BtnStyle.Dark, 36);
            x.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UI.Place((RectTransform)x.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(104, 104));
            var p = UI.Node("Body", m); UI.Size(p, 1180, 700);

            var leaf = UI.Image(p, Color.white, UI.StaminaIcon != null ? UI.StaminaIcon : UI.Diamond, "Leaf"); leaf.preserveAspect = true; leaf.raycastTarget = false; ResultsUI.At(leaf.rectTransform, 10, 16, 126, 126);
            int have = Account.Stamina, max = Account.MaxStamina, full = Account.SecondsToFull;
            var num = ResultsUI.Line(p, have.ToString("N0") + " / " + max, 56, UI.Ink, 160, 8, 500, 74, false, TextAnchor.MiddleLeft); num.fontStyle = FontStyle.Bold;
            int saved = have - max;   // the overflow: in gold, beside the number and over the bar (Kyle, 31 Dec)
            if (saved > 0)
            {
                float nx = 160 + Mathf.Min(300f, num.preferredWidth) + 22;
                ResultsUI.Line(p, "+" + saved.ToString("N0") + " saved", 34, UI.GoldBright, nx, 20, 670 - nx, 56, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            }
            ResultsUI.Line(p, full <= 0 ? (have < Account.StaminaTop ? "Full, still filling to " + Account.StaminaTop.ToString("N0") : "Full") : "Full in " + (full >= 3600 ? full / 3600 + " h " : "") + Mathf.Max(1, full / 60 % 60) + " m", 30, UI.Parchment, 680, 26, 490, 44, false, TextAnchor.MiddleRight);
            var bar = UI.Node("Bar", p); ResultsUI.At(bar, 160, 90, 1010, 36);
            UI.Fill((RectTransform)Widgets.Bar(bar, max > 0 ? Mathf.Clamp01(have / (float)max) : 0f, UI.JadeBright, 36).transform.parent);
            if (saved > 0)
            {
                // gold over the green: how much of the overflow is saved up. Never thinner than 3%, so the first points can be seen
                int room = Mathf.Max(1, Account.StaminaTop - max);
                var gold = UI.Image(bar, UI.GoldBright, UI.White, "Overflow"); gold.raycastTarget = false;
                gold.type = Image.Type.Filled; gold.fillMethod = Image.FillMethod.Horizontal; gold.fillAmount = Mathf.Clamp(saved / (float)room, 0.03f, 1f);
                var shade = gold.gameObject.AddComponent<UIGradient>(); shade.top = Color.white; shade.bottom = new Color(0.7f, 0.7f, 0.7f, 1f);
                UI.Fill(gold.rectTransform, 4, 3, 4, 3);
            }
            bool needs = !string.IsNullOrEmpty(reason);
            ResultsUI.Line(p, needs ? reason : "Story missions are free. One point comes back every " + db.staminaRegenMinutes.ToString("0.#") + " minutes" + (db.staminaOverflowDays > 0f ? ", and more slowly past full." : "."), needs ? 31 : 28, needs ? (Color)new Color32(255, 154, 138, 255) : UI.Parchment, 10, 152, 1160, 48, false);

            int drinks = Game.Save.staminaDrinks, today = Farm.StaminaItemsLeft();
            Card(p, 0, AccountScreen.IconFor(ShopItemKind.StaminaDrink), "Stamina Drink", "+" + (db.shop != null ? db.shop.staminaDrink : 60),
                drinks > 0 ? "You have " + drinks + (today <= 0 ? ". No more today" : "") : "You have none",
                drinks > 0 ? "Drink one" : "Get some", null, drinks <= 0 || today > 0, drinks > 0, () =>
                {
                    if (drinks <= 0) { GameRoot.I.CloseModal(); ShopScreen.StartSection = ShopSection.Supplies; GameRoot.I.Navigate(ScreenId.Shop); return; }
                    if (Account.UseDrink()) Done("buff", "Stamina restored"); else GameRoot.I.Toast("No more stamina drinks today");
                });
            int left = Account.RefillsLeft; bool rich = Game.Save.gems >= db.staminaRefillGems;
            Card(p, 598, UI.GemIcon != null ? UI.GemIcon : AccountScreen.IconFor(ShopItemKind.Gems), "Full refill", "+" + max,
                left <= 0 ? "None left today" : !rich ? "Not enough gems" : left + " left today", db.staminaRefillGems.ToString("N0"), UI.GemIcon, left > 0 && rich, true, () =>
                {
                    if (Account.RefillWithGems()) Done("coin", "Stamina refilled"); else GameRoot.I.Toast("Not enough gems, or no refills left today");
                });
        }

        static void Done(string sound, string text)
        {
            AudioManager.I.Sfx(sound); GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); GameRoot.I.Toast(text);
        }

        static void Card(Transform p, float x, Sprite pic, string name, string gives, string note, string label, Sprite coin, bool can, bool gold, Action go)
        {
            const float w = 582, h = 474;
            var c = UI.Image(p, new Color(0.075f, 0.055f, 0.04f, 0.97f), UI.RoundedSmall, "Card"); c.raycastTarget = false; ResultsUI.At(c.rectTransform, x, 218, w, h);
            UI.Trim(c, UI.SandstoneDark);
            var rim = UI.Image(c.transform, UI.GoldDeep, UI.Circle, "Rim"); rim.raycastTarget = false; ResultsUI.At(rim.rectTransform, 36, 44, 220, 220);
            var disc = UI.Image(c.transform, new Color32(36, 24, 13, 255), UI.Circle, "Disc"); disc.raycastTarget = false; ResultsUI.At(disc.rectTransform, 41, 49, 210, 210);
            var ic = UI.Image(c.transform, Color.white, pic != null ? pic : UI.Diamond, "Icon"); ic.preserveAspect = true; ic.raycastTarget = false; ResultsUI.At(ic.rectTransform, 68, 76, 156, 156);
            ResultsUI.Line(c.transform, name, 34, UI.Ink, 282, 56, w - 304, 48, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            ResultsUI.Line(c.transform, gives, 58, UI.JadeBright, 282, 108, w - 304, 74, false, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            ResultsUI.Line(c.transform, note, 28, UI.Parchment, 282, 190, w - 304, 44, false, TextAnchor.MiddleLeft);
            var b = UI.Button(c.transform, label, go, gold ? BtnStyle.Gold : BtnStyle.Dark, 40); ResultsUI.At((RectTransform)b.transform, 36, 312, w - 72, 126);
            b.interactable = can;
            if (coin == null) return;
            var ci = UI.Image(b.transform, Color.white, coin, "Coin"); ci.preserveAspect = true; ci.raycastTarget = false;
            UI.Place(ci.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-46, 0), new Vector2(66, 66));
            var t = b.GetComponentInChildren<Text>(true); if (t != null) UI.Fill(t.rectTransform, 70, 2, 10, 2);
        }
    }

    /// <summary>Hold to trigger an action; a short tap still clicks the button normally.</summary>
    public class LongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action action;
        public float seconds = 0.5f;
        Button button;
        float held = -1f;
        bool fired;

        public static void Add(Component target, Action action)
        {
            if (target == null) return;
            var lp = target.gameObject.AddComponent<LongPress>();
            lp.action = action;
            lp.button = target.GetComponent<Button>();
        }

        public void OnPointerDown(PointerEventData e) { held = 0f; fired = false; if (button != null) button.interactable = true; }
        public void OnPointerExit(PointerEventData e) { held = -1f; transform.localScale = Vector3.one; }
        public void OnPointerUp(PointerEventData e)
        {
            held = -1f;
            transform.localScale = Vector3.one;
            if (fired && button != null) StartCoroutine(ReEnable());
        }

        System.Collections.IEnumerator ReEnable() { yield return null; if (button != null) button.interactable = true; }

        void Update()
        {
            if (held < 0f || fired) return;
            held += Time.unscaledDeltaTime;
            transform.localScale = Vector3.one * (1f - 0.04f * Mathf.Clamp01(held / seconds));
            if (held >= seconds)
            {
                fired = true;
                transform.localScale = Vector3.one;
                if (button != null) button.interactable = false; // swallow the click that would follow
                AudioManager.I.Sfx("click");
                if (action != null) action();
            }
        }
    }

    /// <summary>Tracks the pointer over a UI area, with either input system (it uses UI events, not Input).</summary>
    public class PointerTracker : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IDragHandler, IPointerDownHandler
    {
        public bool inside, hasPoint;
        public Vector2 local;
        RectTransform rt;

        void Awake() { rt = (RectTransform)transform; }

        void Track(PointerEventData e)
        {
            Vector2 p;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera != null ? e.pressEventCamera : e.enterEventCamera, out p)) { local = p; hasPoint = true; }
        }

        public void OnPointerEnter(PointerEventData e) { inside = true; Track(e); }
        public void OnPointerExit(PointerEventData e) { inside = false; }
        public void OnPointerMove(PointerEventData e) { Track(e); }
        public void OnDrag(PointerEventData e) { Track(e); }
        public void OnPointerDown(PointerEventData e) { Track(e); }
    }
}
