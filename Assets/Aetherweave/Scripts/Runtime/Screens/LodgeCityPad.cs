using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// Controller support in the city (owner's plan, 20 Dec, "Controller support: plan for the city"). Xbox names below;
    /// the buttons go by position, so PlayStation and Switch-style pads use the same places.
    ///   Left stick walk · left stick click or right trigger held: run · right stick look
    ///   A talk, interact, Look / next line / Hip on the ball court
    ///   B close a panel / end a chat or skip a scene / stop the ball game
    ///   X invite the hero you're facing · Y the map board · Start leave the city (as the back button)
    ///   D-pad (or the stick, in lists) moves a gold outline over a panel's buttons; A presses it.
    /// Prompts switch to the pad's buttons while it is the last thing used; touching the screen switches them back.
    /// </summary>
    public partial class LodgeCityScreen
    {
        readonly PadMenu padMenu = new PadMenu();
        bool padTaken;   // a menu used the pad's buttons this frame
        Text keysHint;
        bool padShown;
        Pad.Kind padShownKind;

        const string KeyboardHint = "WASD move · drag to look · Shift run · E talk · Esc leave";

        string PadHint
        {
            get
            {
                return "Left stick move · right stick look · " + Pad.Name('A') + " talk · " + Pad.Name('B') + " close · "
                       + Pad.Name('X') + " invite · " + Pad.Name('Y') + " fast travel · stick click run · Start leave";
            }
        }

        /// <summary>Which open panel the pad's cursor works on, and what B does there.</summary>
        void PadMenus()
        {
            padTaken = false;
            if (!Pad.Connected) { padMenu.Clear(); return; }
            if (GameRoot.I.OverlayOpen || (GameRoot.I.Story != null && GameRoot.I.Story.IsOpen)) { padMenu.Clear(); padTaken = true; return; }

            Transform root = null; bool auto = true; Action back = null;
            if (GameRoot.I.ModalOpen) { root = GameRoot.I.TopModal; back = GameRoot.I.BackAction; }
            else if (pickPanel != null && pickPanel.gameObject.activeInHierarchy) { root = pickPanel; back = () => pickPanel.gameObject.SetActive(false); }
            else if (choiceRow != null && choiceRow.gameObject.activeInHierarchy) root = choiceRow;   // an answer must be picked: B does nothing here
            else if (photo && photoBar != null) { root = photoBar; auto = false; back = ExitPhoto; }
            else if (fishing != FishState.Off && fishPanel != null && fishPanel.gameObject.activeInHierarchy) { root = fishPanel; auto = false; back = StopFishing; }
            else if (talkCitizen != null && citizenButtons != null && citizenButtons.gameObject.activeInHierarchy) { root = citizenButtons; auto = false; }
            else if (talkingTo != null && scene == null && talkButtons != null && talkButtons.gameObject.activeInHierarchy) { root = talkButtons; auto = false; }

            padMenu.Track(root, auto);
            padMenu.Update();
            if (root == null) return;
            // auto lists take the stick too; the talk and fishing rows only the d-pad (the stick still walks there)
            int dx = auto ? Pad.NavX : Pad.DpadX, dy = auto ? Pad.NavY : Pad.DpadY;
            if (dx != 0 || dy != 0) padMenu.Step(dx, dy);
            if (Pad.A && padMenu.HasFocus) { padMenu.Press(); padTaken = true; if (!auto) padMenu.Clear(); }   // in a row, A goes back to next line afterwards
            else if (Pad.B && back != null) { back(); padTaken = true; }
            if (auto) padTaken = true;   // an open list owns A, B, X and Y
        }

        /// <summary>The sticks and the face buttons when no list has them.</summary>
        void PadPlay(float dt, bool talking, ref float turn, ref float tilt)
        {
            if (!Pad.Connected || GameRoot.I.ModalOpen) return;
            if (!talking)
            {
                var m = Pad.Move;
                if (m.sqrMagnitude > moveInput.sqrMagnitude) moveInput = m.sqrMagnitude > 1f ? m.normalized : m;
                var l = Pad.Look;
                turn += l.x * 150f * dt;
                tilt += l.y * 95f * dt;
            }
            if (padTaken) return;

            if (ballGame && hipBtn != null && hipBtn.activeInHierarchy)
            {
                if (Pad.A) HipTap();
                else if (Pad.B) EndBall();
                return;
            }
            if (fishing != FishState.Off)
            {
                if (Pad.A && fishReel != null && fishReel.gameObject.activeInHierarchy && fishReel.interactable) fishReel.onClick.Invoke();
                return;
            }
            if (photo) return;
            if (talking)
            {
                if (Pad.A) NextLine();
                else if (Pad.B) EndTalk();
                else if (Pad.X && talkingTo != null && scene == null && CanInvite(talkingTo)) ShowInvites();
                else if (Pad.Start) GameRoot.I.BackAction();
                return;
            }
            bool free = riding == null && !seatedInBoat && !ballGame;
            if (Pad.A) Interact();
            else if (Pad.X && near != null && free)
            {
                var who = near;
                Interact();
                if (talkingTo == who && CanInvite(who)) ShowInvites();
            }
            else if (Pad.Y && CanFastTravel) ShowTravel();
            else if (Pad.Start) GameRoot.I.BackAction();
        }

        /// <summary>Button labels and the hint line follow whichever is in use: the pad or the screen.</summary>
        void UpdatePadPrompts()
        {
            if (Pad.Active == padShown && Pad.Type == padShownKind) return;
            padShown = Pad.Active; padShownKind = Pad.Type;
            if (keysHint != null)
            {
                keysHint.text = padShown ? PadHint : KeyboardHint;
                keysHint.gameObject.SetActive(padShown || !Application.isMobilePlatform);
            }
            Label(hipBtn, "Hip", 'A');
            Label(stopBtn, "Stop", 'B');
            if (inviteBtn != null) Label(inviteBtn.gameObject, "Invite", 'X');
        }

        static void Label(GameObject b, string text, char which)
        {
            if (b == null) return;
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null) t.text = text + (Pad.Active ? "  (" + Pad.Name(which) + ")" : "");
        }

        /// <summary>"Tap Hip" or "Press A", for the ball game's instructions.</summary>
        static string HipVerb { get { return Pad.Active ? "Press " + Pad.Name('A') : "Tap Hip"; } }
    }
}
