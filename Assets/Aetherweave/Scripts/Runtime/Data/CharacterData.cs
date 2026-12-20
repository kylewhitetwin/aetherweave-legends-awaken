using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Character", fileName = "Character")]
    public class CharacterData : ScriptableObject
    {
        public string id = "new_hero";
        public string displayName = "New Hero";
        public string title = "Title";
        [Range(3, 5)] public int rarity = 3;
        public Element element;
        public Role role;
        public string weapon = "Sword";
        public Personality personality;
        /// <summary>The hero's class, set by their archetype.</summary>
        public Role Class { get { return ClassInfo.Of(personality); } }
        [TextArea(2, 4)] public string quote;

        [Header("Art")]
        public Sprite portrait;
        [Tooltip("Optional separate art used on the battlefield. Falls back to the portrait.")]
        public Sprite battleSprite;
        [Tooltip("Alternate outfits. Costume 0 is always the default portrait.")]
        public List<CostumeData> costumes = new List<CostumeData>();

        [Header("Battle")]
        public SkillData skill = new SkillData();
        public UltimateData ultimate = new UltimateData();
        [Tooltip("Basic attack (and single-target moves): Melee only reaches the enemy front row while it stands; Ranged reaches anyone.")]
        public AttackReach attackReach = AttackReach.Melee;
        [Tooltip("Row behaviour of the basic attack (Pierce also hits the enemy behind the target).")]
        public RowAttack attackRow = RowAttack.None;
        [Tooltip("Row behaviour of the skill: Sweep (front row only), Pierce (target and the one behind) or Snipe (may aim at the back row).")]
        public RowAttack skillRow = RowAttack.None;
        [Tooltip("Row behaviour of the ultimate. For a hero boss this shapes the boss special too.")]
        public RowAttack ultRow = RowAttack.None;
        public StatModifiers statModifiers = new StatModifiers();

        [Header("Personality")]
        [Tooltip("Pitch of the dialogue blip, 1 = default.")]
        [Range(0.4f, 2f)] public float voicePitch = 1f;
        public List<string> tapLines = new List<string>();
        public List<StoryScene> episodes = new List<StoryScene>();
        [Tooltip("Story busts by emotion: Neutral, Happy, Serious, Surprised, Angry, Sad, Embarrassed, Confused (Art/Expressions/<id>_<emotion>.png).")]
        public Sprite[] expressions = new Sprite[0];

        /// <summary>The story bust for an emotion, else the neutral one, else null (the portrait is used).</summary>
        public Sprite Expression(Emotion e)
        {
            if (expressions == null || expressions.Length == 0) return null;
            int i = (int)e;
            if (i < expressions.Length && expressions[i] != null) return expressions[i];
            return expressions[0];
        }

        [Tooltip("The hero's earlier painted art (Art/BattleArt/<id>.png), shown as \"Classic art\" in the art viewer.")]
        public Sprite classicArt;

        [Tooltip("Full-body story art by emotion, cut out on a transparent background (Art/FullBody/<id>.png, or <id>_<emotion>.png). When present it stands on the story stage in place of the bust.")]
        public Sprite[] fullBody = new Sprite[0];

        /// <summary>The full-body story art for an emotion, else the neutral one, else null.</summary>
        public Sprite FullBody(Emotion e)
        {
            if (fullBody == null || fullBody.Length == 0) return null;
            int i = (int)e;
            if (i < fullBody.Length && fullBody[i] != null) return fullBody[i];
            return fullBody[0];
        }

        [Header("Gacha")]
        public bool inGachaPool = true;
        [Tooltip("Limited heroes only appear as the featured hero of a limited banner.")]
        public bool limited;

        public int CostumeCount { get { return 1 + costumes.Count; } }

        public Sprite GetPortrait(int costume)
        {
            if (costume > 0 && costume <= costumes.Count && costumes[costume - 1].portrait != null)
                return costumes[costume - 1].portrait;
            return portrait;
        }

        public Color GetTint(int costume)
        {
            if (costume > 0 && costume <= costumes.Count && costumes[costume - 1].portrait == null)
                return costumes[costume - 1].tint;
            return Color.white;
        }

        public Sprite GetBattleSprite(int costume)
        {
            if (costume > 0 && costume <= costumes.Count && costumes[costume - 1].portrait != null)
                return costumes[costume - 1].portrait;
            return battleSprite != null ? battleSprite : portrait;
        }

        public string ShortName
        {
            get
            {
                var n = displayName ?? "";
                if (n.StartsWith("Sir ")) n = n.Substring(4);
                int i = n.IndexOf(' ');
                return i > 0 ? n.Substring(0, i) : n;
            }
        }
    }
}
