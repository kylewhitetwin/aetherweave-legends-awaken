using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>
    /// Write mail with item attachments.
    /// "Send to my save now" puts it in the mailbox of the save on this computer (in Play mode or not).
    /// "Add to the game" stores it in the Game Database: every player, phones included, gets it once after the next build.
    /// </summary>
    public class MailLab : EditorWindow
    {
        GameDatabase db;
        MailDef draft = NewDraft();
        Vector2 scroll;

        [MenuItem("Aetherweave/Labs/Mail Lab", false, 7)]
        public static void Open() { GetWindow<MailLab>("Mail Lab").minSize = new Vector2(620, 560); }

        static MailDef NewDraft()
        {
            return new MailDef
            {
                id = "mail-" + System.DateTime.Now.ToString("yyyyMMdd-HHmm"),
                from = "Aetherweave",
                title = "A gift",
                body = "Thank you for playing, Weaver.",
                rewards = new List<MailReward> { new MailReward { kind = ShopItemKind.Gems, amount = 1600 } },
            };
        }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Write a mail", EditorStyles.boldLabel);
            draft.id = EditorGUILayout.TextField("Id (unique)", draft.id);
            draft.from = EditorGUILayout.TextField("From", draft.from);
            draft.title = EditorGUILayout.TextField("Title", draft.title);
            EditorGUILayout.LabelField("Message");
            draft.body = EditorGUILayout.TextArea(draft.body, GUILayout.MinHeight(90));

            EditorGUILayout.LabelField("Attached items", EditorStyles.boldLabel);
            for (int i = 0; i < draft.rewards.Count; i++)
            {
                var r = draft.rewards[i];
                EditorGUILayout.BeginHorizontal();
                r.kind = (ShopItemKind)EditorGUILayout.EnumPopup(r.kind, GUILayout.Width(220));
                r.amount = EditorGUILayout.IntField(r.amount, GUILayout.Width(120));
                if (GUILayout.Button("Remove", GUILayout.Width(80))) { draft.rewards.RemoveAt(i); GUIUtility.ExitGUI(); }
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("+ Add item", GUILayout.Width(120))) draft.rewards.Add(new MailReward());
            EditorGUILayout.HelpBox("Pull currency is Gems (160 per summon, 1,600 for ten). Gear and AwakeningShard are retired and give nothing.", MessageType.None);

            GUILayout.Space(8);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Send to my save now", GUILayout.Height(32))) SendNow();
            if (GUILayout.Button("Add to the game (every player, once)", GUILayout.Height(32))) AddToGame();
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("New blank mail", GUILayout.Height(22))) draft = NewDraft();
            EditorGUILayout.HelpBox("Send to my save now: the mailbox on this computer (Editor play mode). Works in or out of Play mode.\n" +
                "Add to the game: shipped inside the build. Each player gets it once, by id, the next time the game starts. Build a new APK to get it on your phone.", MessageType.Info);

            GUILayout.Space(10);
            EditorGUILayout.LabelField("Mail in the game (" + db.mail.Count + ")", EditorStyles.boldLabel);
            foreach (var b in MailSys.BuiltIn)
            {
                var items = new List<string>();
                foreach (var r in b.rewards) items.Add(r.amount + " " + r.kind);
                EditorGUILayout.LabelField("Built in: " + b.title + "  [" + b.id + "]", string.Join(", ", items.ToArray()), EditorStyles.miniLabel);
            }
            for (int i = 0; i < db.mail.Count; i++)
            {
                var m = db.mail[i];
                if (m == null) continue;
                EditorGUILayout.BeginHorizontal();
                var items = new List<string>();
                foreach (var r in m.rewards) if (r != null) items.Add(r.amount + " " + r.kind);
                EditorGUILayout.LabelField(m.title + "  [" + m.id + "]", string.Join(", ", items.ToArray()));
                if (GUILayout.Button("Edit", GUILayout.Width(60))) draft = Copy(m);
                if (GUILayout.Button("Delete", GUILayout.Width(70)) && EditorUtility.DisplayDialog("Mail Lab", "Remove \"" + m.title + "\" from the game? Players who already got it keep it.", "Remove", "Cancel"))
                {
                    Undo.RecordObject(db, "Remove mail"); db.mail.RemoveAt(i); LabUtil.Dirty(db); GUIUtility.ExitGUI();
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        static MailDef Copy(MailDef d)
        {
            var c = new MailDef { id = d.id, from = d.from, title = d.title, body = d.body };
            foreach (var r in d.rewards) if (r != null) c.rewards.Add(new MailReward { kind = r.kind, amount = r.amount });
            return c;
        }

        void SendNow()
        {
            if (Game.Save == null || !Application.isPlaying) Game.Load();
            MailSys.Send(Copy(draft));
            if (Application.isPlaying && GameRoot.I != null) { GameRoot.I.RefreshScreen(); GameRoot.I.Toast("New mail: " + draft.title); }
            ShowNotification(new GUIContent("Sent to this computer's save"));
        }

        void AddToGame()
        {
            if (string.IsNullOrEmpty(draft.id)) { EditorUtility.DisplayDialog("Mail Lab", "Give the mail an id first.", "OK"); return; }
            Undo.RecordObject(db, "Add mail");
            int at = db.mail.FindIndex(m => m != null && m.id == draft.id);
            if (at >= 0)
            {
                if (!EditorUtility.DisplayDialog("Mail Lab", "A mail with the id \"" + draft.id + "\" is already in the game. Replace it? Players who already got that id won't get it again; use a new id to send it again.", "Replace", "Cancel")) return;
                db.mail[at] = Copy(draft);
            }
            else db.mail.Add(Copy(draft));
            LabUtil.Dirty(db);
            AssetDatabase.SaveAssets();
            if (Application.isPlaying && Game.Save != null && MailSys.DeliverPending() > 0 && GameRoot.I != null) GameRoot.I.RefreshScreen();
            ShowNotification(new GUIContent("Added to the game"));
        }
    }
}
