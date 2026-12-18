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

    /// <summary>Stamina refills: a dropdown under the stamina counter in the top bar, or a window when a mission needs more.</summary>
    public static class StaminaUI
    {
        /// <summary>The dropdown that opens when you tap the stamina counter.</summary>
        public static void ShowDropdown(RectTransform anchor)
        {
            var db = Game.DB;
            var p = GameRoot.I.Dropdown(anchor, 620);
            var head = UI.Text(p, "Stamina  <b>" + Account.Stamina + " / " + Account.MaxStamina + "</b>", 30, UI.Gold, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UI.Size(head, -1, 44);
            Widgets.Bar(p, Account.MaxStamina > 0 ? Mathf.Clamp01(Account.Stamina / (float)Account.MaxStamina) : 0f, UI.Green, 12);
            var next = UI.Text(p, Account.NextText + "  ·  one every " + db.staminaRegenMinutes.ToString("0.#") + " min. Event missions cost stamina; campaign story missions are free.", 20, UI.Mute);
            UI.Size(next, -1, 56);
            var drink = UI.Button(p, "Use Stamina Drink  +" + (db.shop != null ? db.shop.staminaDrink : 60) + "   (" + Game.Save.staminaDrinks + " owned)", () =>
            {
                if (Account.UseDrink()) { AudioManager.I.Sfx("buff"); GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); GameRoot.I.Toast("Stamina restored"); }
            }, BtnStyle.Dark, 22);
            UI.Size(drink, -1, 64);
            drink.interactable = Game.Save.staminaDrinks > 0;
            var gems = UI.Button(p, "Full refill · " + db.staminaRefillGems + " gems   (" + Account.RefillsLeft + " left today)", () =>
            {
                if (Account.RefillWithGems()) { AudioManager.I.Sfx("coin"); GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); GameRoot.I.Toast("Stamina refilled"); }
                else GameRoot.I.Toast("Not enough gems, or no refills left today");
            }, BtnStyle.Gold, 22);
            UI.Size(gems, -1, 64);
            gems.interactable = Account.RefillsLeft > 0 && Game.Save.gems >= db.staminaRefillGems;
            var shop = UI.Button(p, "Buy drinks in the Shop", () => { GameRoot.I.CloseModal(); ShopScreen.StartSection = ShopSection.Supplies; GameRoot.I.Navigate(ScreenId.Shop); }, BtnStyle.Ghost, 20);
            UI.Size(shop, -1, 54);
        }

        public static void ShowRefill(string reason = null)
        {
            var db = Game.DB;
            var m = GameRoot.I.Modal(820);
            GameRoot.ModalTitle(m, "Stamina");
            if (!string.IsNullOrEmpty(reason)) GameRoot.ModalText(m, "<color=#ff9a8a>" + reason + "</color>", 26);
            GameRoot.ModalText(m, "<b>" + Account.Stamina + " / " + Account.MaxStamina + "</b>   ·   " + Account.NextText, 30);
            GameRoot.ModalText(m, "Event missions cost stamina; campaign story missions are free. One stamina returns every " + db.staminaRegenMinutes.ToString("0.#") + " minutes, and each account level-up fills a whole bar.", 22, UI.Mute);
            var drink = UI.Button(m, "Use Stamina Drink  +" + (db.shop != null ? db.shop.staminaDrink : 60) + "   (" + Game.Save.staminaDrinks + " owned)", () =>
            {
                if (Account.UseDrink()) { AudioManager.I.Sfx("buff"); GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); GameRoot.I.Toast("Stamina restored"); }
            }, BtnStyle.Dark, 24);
            UI.Size(drink, -1, 66);
            drink.interactable = Game.Save.staminaDrinks > 0;
            var gems = UI.Button(m, "Full refill for " + db.staminaRefillGems + " gems   (" + Account.RefillsLeft + " left today)", () =>
            {
                if (Account.RefillWithGems()) { AudioManager.I.Sfx("coin"); GameRoot.I.CloseModal(); GameRoot.I.RefreshScreen(); GameRoot.I.Toast("Stamina refilled"); }
                else GameRoot.I.Toast("Not enough gems, or no refills left today");
            }, BtnStyle.Gold, 24);
            UI.Size(gems, -1, 66);
            gems.interactable = Account.RefillsLeft > 0 && Game.Save.gems >= db.staminaRefillGems;
            var row = GameRoot.ButtonRow(m);
            UI.Size(UI.Button(row, "Shop", () => { GameRoot.I.CloseModal(); GameRoot.I.Navigate(ScreenId.Shop); }, BtnStyle.Dark), 200, 60);
            UI.Size(UI.Button(row, "Close", GameRoot.I.CloseModal, BtnStyle.Dark), 200, 60);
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
