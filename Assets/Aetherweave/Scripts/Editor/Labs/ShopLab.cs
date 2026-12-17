using UnityEditor;
using UnityEngine;

namespace Aetherweave.EditorTools
{
    /// <summary>Edit the shop: catalogue, prices, daily limits, the rotating Armory and item effects.</summary>
    public class ShopLab : EditorWindow
    {
        GameDatabase db;
        SerializedObject so;
        int tab, selected = -1;
        Vector2 listScroll, scroll;

        [MenuItem("Aetherweave/Labs/Shop Lab", false, 5)]
        public static void Open() { GetWindow<ShopLab>("Shop Lab").minSize = new Vector2(900, 600); }

        void OnGUI()
        {
            if (!LabUtil.RequireDB(out db)) return;
            if (db.shop == null)
            {
                EditorGUILayout.HelpBox("The Game Database has no Shop Config yet.", MessageType.Warning);
                if (GUILayout.Button("Apply content update (adds the default shop)", GUILayout.Height(30))) ContentGenerator.Update(true);
                if (GUILayout.Button("Create an empty Shop Config", GUILayout.Height(26)))
                {
                    var s = LabUtil.CreateAsset<ShopConfig>(LabUtil.DataRoot, "ShopConfig");
                    Undo.RecordObject(db, "Add shop"); db.shop = s; LabUtil.Dirty(db);
                }
                return;
            }
            if (so == null || so.targetObject != db.shop) so = new SerializedObject(db.shop);
            int was = tab;
            tab = GUILayout.Toolbar(tab, new[] { "Catalogue", "Armory (retired)", "Settings", "Testing" }, GUILayout.Height(26));
            if (tab != was) selected = -1;
            so.Update();
            switch (tab)
            {
                case 0: ListGUI("items", "Deals, Summoning, Supplies and Exchange. Each item has a price, a currency and an optional daily limit. Section decides the tab it appears on."); break;
                case 1: ListGUI("armory", "Retired: weapons now come from the Fangforge banner (Gacha Lab > Weapon Banner) and relics from the daily dungeon (Event Lab > Daily Dungeon). The shop no longer shows this list."); break;
                case 2: SettingsGUI(); break;
                case 3: TestGUI(); break;
            }
            if (so.ApplyModifiedProperties()) LabUtil.Dirty(db.shop);
        }

        void ListGUI(string prop, string help)
        {
            var arr = so.FindProperty(prop);
            EditorGUILayout.HelpBox(help, MessageType.None);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(300));
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < arr.arraySize; i++)
            {
                var el = arr.GetArrayElementAtIndex(i);
                var r = EditorGUILayout.GetControlRect(false, 40);
                if (i == selected) EditorGUI.DrawRect(r, new Color(0.3f, 0.45f, 0.8f, 0.35f));
                var icon = el.FindPropertyRelative("icon").objectReferenceValue as Sprite;
                LabUtil.DrawSprite(new Rect(r.x + 2, r.y + 2, 36, 36), icon, Color.white);
                bool on = el.FindPropertyRelative("enabled").boolValue;
                string price = el.FindPropertyRelative("price").intValue + " " + (el.FindPropertyRelative("currency").enumValueIndex == (int)Currency.Gems ? "gems" : "gold");
                GUI.Label(new Rect(r.x + 44, r.y + 2, r.width - 44, 18), (on ? "" : "(off) ") + el.FindPropertyRelative("displayName").stringValue, EditorStyles.boldLabel);
                GUI.Label(new Rect(r.x + 44, r.y + 20, r.width - 44, 18), el.FindPropertyRelative("section").enumDisplayNames[el.FindPropertyRelative("section").enumValueIndex] + " · " + price, EditorStyles.miniLabel);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) { selected = i; GUI.FocusControl(null); Event.current.Use(); Repaint(); }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ New"))
            {
                arr.InsertArrayElementAtIndex(arr.arraySize);
                var el = arr.GetArrayElementAtIndex(arr.arraySize - 1);
                el.FindPropertyRelative("id").stringValue = (prop == "armory" ? "gear_" : "item_") + System.DateTime.Now.ToString("HHmmss");
                el.FindPropertyRelative("displayName").stringValue = prop == "armory" ? "New Weapon" : "New Item";
                el.FindPropertyRelative("enabled").boolValue = true;
                if (prop == "armory")
                {
                    el.FindPropertyRelative("kind").enumValueIndex = (int)ShopItemKind.Gear;
                    el.FindPropertyRelative("section").enumValueIndex = (int)ShopSection.Armory;
                }
                selected = arr.arraySize - 1;
            }
            EditorGUI.BeginDisabledGroup(selected < 0 || selected >= arr.arraySize);
            if (GUILayout.Button("Duplicate")) { arr.InsertArrayElementAtIndex(selected); selected++; var el = arr.GetArrayElementAtIndex(selected); el.FindPropertyRelative("id").stringValue += "_copy"; }
            if (GUILayout.Button("Delete") && EditorUtility.DisplayDialog("Delete item?", "Remove this item from the shop?", "Delete", "Cancel")) { arr.DeleteArrayElementAtIndex(selected); selected = -1; }
            if (GUILayout.Button("▲", GUILayout.Width(28)) && selected > 0) { arr.MoveArrayElement(selected, selected - 1); selected--; }
            if (GUILayout.Button("▼", GUILayout.Width(28)) && selected < arr.arraySize - 1) { arr.MoveArrayElement(selected, selected + 1); selected++; }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (selected >= 0 && selected < arr.arraySize)
            {
                var el = arr.GetArrayElementAtIndex(selected);
                var icon = el.FindPropertyRelative("icon").objectReferenceValue as Sprite;
                LabUtil.Preview(icon, 120, Color.white);
                var end = el.GetEndProperty();
                var it = el.Copy();
                it.NextVisible(true);
                while (!SerializedProperty.EqualContents(it, end))
                {
                    EditorGUILayout.PropertyField(it, true);
                    if (!it.NextVisible(false)) break;
                }
                var kind = (ShopItemKind)el.FindPropertyRelative("kind").enumValueIndex;
                EditorGUILayout.HelpBox(KindHelp(kind), MessageType.None);
            }
            else EditorGUILayout.HelpBox("Select an item, or add one with + New. Icons live in Assets/Aetherweave/Art/Items.", MessageType.Info);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        string KindHelp(ShopItemKind k)
        {
            switch (k)
            {
                case ShopItemKind.Gems: return "Gives Aether Gems (Amount).";
                case ShopItemKind.Gold: return "Gives gold (Amount).";
                case ShopItemKind.SummonTicket: return "Gives Summon Tickets. One ticket pays for one summon on any banner.";
                case ShopItemKind.XpTonic: return "Gives Wild Tonics. Each gives " + db.shop.tonicXp + " EXP, used on a hero's Stats tab.";
                case ShopItemKind.BondTreat: return "Gives Honey Treats. Each gives " + db.shop.treatBond + " bond, used in Interact or on Bond & Stories.";
                case ShopItemKind.AwakeningShard: return "Retired. Pays out 5 Gold Totems per shard.";
                case ShopItemKind.FangCrystal: return "Fang Crystals pay for the Fangforge weapon banner.";
                case ShopItemKind.Moonglint: return "Moonglints: the hero summon rebate currency, traded for tickets and Fang Crystals.";
                case ShopItemKind.Totem3: return "Bronze Totems ascend any 3-star hero. Put them in the Totem Hall section.";
                case ShopItemKind.Totem4: return "Silver Totems ascend any 4-star hero. Put them in the Totem Hall section.";
                case ShopItemKind.Totem5: return "Gold Totems ascend any 5-star hero. Put them in the Totem Hall section.";
                case ShopItemKind.Gear: return "A weapon or relic with the slot, rarity, stat and value below. Put gear in the Armory list.";
                case ShopItemKind.Selector: return "Gives a 5-Star Selector: the player picks any 5-star from the standard banner (Account > Inventory). Set Lifetime Limit to 1 for a one-time item.";
                case ShopItemKind.StaminaDrink: return "Gives Stamina Drinks. Each restores " + db.shop.staminaDrink + " stamina.";
                case ShopItemKind.EventCurrency: return "Gives the active event's currency.";
            }
            return "";
        }

        void SettingsGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var n in new[] { "shopkeeper", "shopName", "keeperLines", "armorySlots", "refreshGems", "tonicXp", "treatBond", "staminaDrink" })
                EditorGUILayout.PropertyField(so.FindProperty(n), true);
            LabUtil.Header("Interact room");
            var dso = new SerializedObject(db);
            dso.Update();
            foreach (var n in new[] { "interactBackground", "interactTapsPerDay", "interactBondPerTap" }) EditorGUILayout.PropertyField(dso.FindProperty(n), true);
            if (dso.ApplyModifiedProperties()) LabUtil.Dirty(db);
            EditorGUILayout.EndScrollView();
        }

        void TestGUI()
        {
            EditorGUILayout.HelpBox("Helpers for testing the shop in Play Mode. They change the save on this computer only.", MessageType.None);
            EditorGUI.BeginDisabledGroup(!Application.isPlaying || Game.Save == null);
            if (GUILayout.Button("Reset today's purchases and Armory", GUILayout.Height(28)))
            {
                Game.Save.purchases.Clear(); Game.Save.shopDate = ""; Game.Save.armoryStock.Clear(); Game.Save.armoryBought.Clear(); Game.Save.armoryRefreshes = 0;
                Game.Commit(); if (GameRoot.I != null) GameRoot.I.RefreshScreen();
            }
            if (GUILayout.Button("+10,000 gems and +100,000 gold", GUILayout.Height(28)))
            {
                Game.Save.gems += 10000; Game.Save.gold += 100000; Game.Commit(); if (GameRoot.I != null) GameRoot.I.RefreshScreen();
            }
            if (GUILayout.Button("Reset today's Interact hearts", GUILayout.Height(28)))
            {
                foreach (var h in Game.Save.heroes) { h.petDate = ""; h.petCount = 0; }
                Game.Commit(); if (GameRoot.I != null) GameRoot.I.RefreshScreen();
            }
            EditorGUI.EndDisabledGroup();
            if (!Application.isPlaying) EditorGUILayout.LabelField("Press Play to use these.", LabUtil.Wrap);
        }
    }
}
