using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Aetherweave
{
    /// <summary>Photo mode in the 3D Lodge: the HUD fades away, the camera floats free (the stick flies it the way
    /// you look, up to 10 m from where you stood), a filter tints the view, and Take saves a picture into the
    /// game's Photos folder.</summary>
    public partial class LodgeCityScreen
    {
        bool photo;
        Vector3 photoOffset;
        RectTransform photoBar;
        Image photoTint, photoFlash;
        Text photoFilterLabel, photoNote;
        int photoFilter;
        readonly List<CanvasGroup> photoHidden = new List<CanvasGroup>();
        const float PhotoReach = 10f;

        static readonly string[] FilterNames = { "No filter", "Warm", "Sepia", "Night glow" };
        static readonly Color[] FilterTints =
        {
            new Color(0f, 0f, 0f, 0f), new Color(1f, 0.6f, 0.25f, 0.16f), new Color(0.55f, 0.38f, 0.18f, 0.34f), new Color(0.25f, 0.35f, 0.95f, 0.22f)
        };

        void BuildPhotoUi()
        {
            var btn = UI.Button(hud, "Photo", EnterPhoto, BtnStyle.Dark, 22);
            UI.Place(btn.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(204, -20), new Vector2(130, 58));

            photoTint = UI.Image(hud, Color.clear, null, "PhotoTint");
            UI.Fill(photoTint.rectTransform); photoTint.raycastTarget = false;
            photoTint.transform.SetAsFirstSibling();
            photoFlash = UI.Image(hud, Color.clear, null, "PhotoFlash");
            UI.Fill(photoFlash.rectTransform); photoFlash.raycastTarget = false;

            photoBar = UI.Node("PhotoBar", hud);
            UI.Place(photoBar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(820, 70));
            var filter = UI.Button(photoBar, FilterNames[0], () =>
            {
                photoFilter = (photoFilter + 1) % FilterNames.Length;
                photoFilterLabel.text = FilterNames[photoFilter];
                photoTint.color = FilterTints[photoFilter];
            }, BtnStyle.Dark, 24);
            UI.Place(filter.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(250, 66));
            photoFilterLabel = filter.GetComponentInChildren<Text>();
            var take = UI.Button(photoBar, "Take photo", () => GameRoot.I.StartCoroutine(TakePhoto()), BtnStyle.Gold, 26);
            UI.Place(take.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(260, 66));
            var done = UI.Button(photoBar, "Done", ExitPhoto, BtnStyle.Dark, 24);
            UI.Place(done.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(250, 66));
            photoNote = UI.Text(hud, "", 22, UI.Ink, TextAnchor.LowerCenter);
            UI.Place(photoNote.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(900, 30));
            UI.Shadow(photoNote, 2); photoNote.raycastTarget = false;
            photoBar.gameObject.SetActive(false);
        }

        void EnterPhoto()
        {
            if (photo || riding != null || talkingTo != null) return;
            photo = true;
            photoOffset = Vector3.zero;
            photoHidden.Clear();
            foreach (Transform child in hud)
            {
                if (child == photoBar || child == stickBase || child == photoTint.transform || child == photoFlash.transform || child == photoNote.transform) continue;
                var g = child.GetComponent<CanvasGroup>() ?? child.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f; g.blocksRaycasts = false;
                photoHidden.Add(g);
            }
            photoBar.gameObject.SetActive(true);
            photoTint.color = FilterTints[photoFilter];
            photoNote.text = "Drag to look, the stick flies the camera";
        }

        void ExitPhoto()
        {
            if (!photo) return;
            photo = false;
            photoOffset = Vector3.zero;
            foreach (var g in photoHidden) if (g != null) { g.alpha = 1f; g.blocksRaycasts = true; }
            photoHidden.Clear();
            photoBar.gameObject.SetActive(false);
            photoTint.color = Color.clear;
            photoNote.text = "";
        }

        /// <summary>Flies the free camera: forward goes where you look (so looking up and pushing rises).</summary>
        void PhotoFly(float dt)
        {
            var look = Quaternion.Euler(pitch, yaw, 0);
            var v = (look * Vector3.forward * moveInput.y + look * Vector3.right * moveInput.x) * 4f;
            photoOffset += v * dt;
            if (photoOffset.magnitude > PhotoReach) photoOffset = photoOffset.normalized * PhotoReach;
            if (photoOffset.y < -Eye + 0.3f) photoOffset.y = -Eye + 0.3f;
        }

        IEnumerator TakePhoto()
        {
            photoBar.gameObject.SetActive(false);
            photoNote.text = "";
            yield return new WaitForEndOfFrame();
            string name = "lodge_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ".png";
            string dir = Path.Combine(Application.persistentDataPath, "Photos");
            try { Directory.CreateDirectory(dir); } catch (Exception) { }
            // read the finished frame and write it out (the Screen Capture module is off in this project)
            var shot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            shot.Apply();
            try { File.WriteAllBytes(Path.Combine(dir, name), shot.EncodeToPNG()); } catch (Exception e) { Debug.LogWarning("Photo not saved: " + e.Message); }
            Object.Destroy(shot);
            yield return null;
            AudioManager.I.Sfx("click");
            float t = 0f;
            while (t < 0.35f) { t += Time.deltaTime; photoFlash.color = new Color(1f, 1f, 1f, 0.8f * (1f - t / 0.35f)); yield return null; }
            photoFlash.color = Color.clear;
            if (photo) { photoBar.gameObject.SetActive(true); photoNote.text = "Saved to the game's Photos folder"; }
        }
    }
}
