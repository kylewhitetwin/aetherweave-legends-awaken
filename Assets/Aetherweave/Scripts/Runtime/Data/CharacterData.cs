using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Character", fileName = "Character")]
    public class CharacterData : ScriptableObject
    {
        public string id = "new_hero";
        public string displayName = "New Hero";
        [Tooltip("His full name, shown only in the hero page header when it differs from the name he goes by (Cuetlachtli Tepan goes by Tlachi, owner 26 Dec). Empty: displayName.")]
        public string fullName = "";
        public string FullName { get { return string.IsNullOrEmpty(fullName) ? displayName : fullName; } }
        public string title = "Title";
        [Range(3, 5)] public int rarity = 3;
        public Element element;
        [Tooltip("His class: his main kit and class passive.")]
        public Role role;
        public string weapon = "Sword";
        [Tooltip("His personality: voice, greetings and his subclass (a small effect borrowed from its class; pure when it matches his class).")]
        public Personality personality;
        /// <summary>The hero's class (main kit). Set on its own since 22 Dec 2026; his personality is his subclass.</summary>
        public Role Class { get { return role; } }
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
        [Tooltip("His own time-of-day greetings (morning, afternoon, evening, night). Empty: his personality's shared set.")]
        public List<string> greetings = new List<string>();
        public List<StoryScene> episodes = new List<StoryScene>();
        [Tooltip("Story busts by emotion: Neutral, Happy, Serious, Surprised, Angry, Sad, Embarrassed, Confused, then Teary, Yelling, Determined, Grieving, Awe, Frightened (Art/Expressions/<id>_<emotion>.png).")]
        public Sprite[] expressions = new Sprite[0];

        /// <summary>The story bust for an emotion, else the neutral one, else null (the portrait is used).</summary>
        public Sprite Expression(Emotion e)
        {
            if (expressions == null || expressions.Length == 0) return null;
            int i = (int)e;
            if (i < expressions.Length && expressions[i] != null) return expressions[i];
            i = (int)Emotions.Near(e);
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
            i = (int)Emotions.Near(e);
            if (i < fullBody.Length && fullBody[i] != null) return fullBody[i];
            return fullBody[0];
        }

        [Header("Ascension")]
        [Tooltip("What this hero's three Ascension milestones add in battle.")]
        public MilestoneData milestones = new MilestoneData();

        [Header("Forms (shifts)")]
        [Tooltip("Another form of this hero (his young self's id, e.g. tezca for the prince): the two share one card and their bond. Empty for a hero's main form.")]
        public string formOf = "";
        [Tooltip("The form's short name on the hero page's switch (Prince, Sunfeather).")]
        public string formLabel = "";
        [Tooltip("Order on the switch (lower first).")]
        public int formOrder;
        [Tooltip("A later form: his own lines; like every hero who isn't a child, his bond goes past 5 once Act 2 starts.")]
        public bool adult;
        [Tooltip("A hero under 18 (Tezca, the prince, Mazātl, Tochin, Tlachi, Tzayul): his bond stops at 5; a later form of his goes on to 10 (owner, 22 Dec).")]
        public bool child;
        [Tooltip("Not released yet: hidden from players (lists, summons) unless owned; test mode shows him and adds him when tapped.")]
        public bool unreleased;
        /// <summary>The card this hero shows on: his own id, or the hero he is a form of.</summary>
        public string FormGroup { get { return string.IsNullOrEmpty(formOf) ? id : formOf; } }

        [Tooltip("Only ever lent for a fight (Huemac): lives in GameDatabase.lent, never in the hero lists, pools or a save.")]
        public bool lendOnly;

        [Header("Gacha")]
        public bool inGachaPool = true;
        [Tooltip("Limited heroes only appear as the featured hero of a limited banner.")]
        public bool limited;
        [Tooltip("A standard-banner hero who joins the summon pools only once Act 2 has started (Game.Act2Started). Nobody at the moment (it was Lin Yunshan).")]
        public bool act2Pool;

        public int CostumeCount { get { return 1 + costumes.Count; } }

        /// <summary>Costume 1..n (0 is the default outfit, which has no entry).</summary>
        public CostumeData Costume(int costume) { return costume > 0 && costume <= costumes.Count ? costumes[costume - 1] : null; }

        public string CostumeName(int costume) { var k = Costume(costume); return k == null ? "Default" : k.name; }

        /// <summary>The owned-costume key, "hero id/costume id" (a hand-made costume without an id uses its name).</summary>
        public string CostumeKey(int costume)
        {
            var k = Costume(costume);
            return k == null ? null : id + "/" + (string.IsNullOrEmpty(k.id) ? k.name : k.id);
        }

        /// <summary>Loads a costume's portrait and full body from Resources/Costumes the first time they're needed
        /// (they stay out of memory until a menu shows them).</summary>
        CostumeData CostumeArt(int costume)
        {
            var k = Costume(costume);
            if (k == null || k.artLoaded) return k;
            k.artLoaded = true;
            if (!string.IsNullOrEmpty(k.id))
            {
                k.idPortrait = Resources.Load<Sprite>("Costumes/Portraits/" + id + "_" + k.id);
                k.idFull = Resources.Load<Sprite>("Costumes/Full/" + id + "_" + k.id);
            }
            return k;
        }

        Sprite CostumePortrait(int costume)
        {
            var k = CostumeArt(costume);
            return k == null ? null : k.portrait != null ? k.portrait : k.idPortrait;
        }

        /// <summary>His menu portrait in a costume; the code-made stand-in (ArtPlaceholder) while his art isn't in yet (Lin, 26 Dec).</summary>
        public Sprite GetPortrait(int costume) { var s = CostumePortrait(costume) ?? portrait; return s != null ? s : ArtPlaceholder.Sprite; }

        public Color GetTint(int costume)
        {
            var k = Costume(costume);
            return k != null && CostumePortrait(costume) == null ? k.tint : Color.white;
        }

        /// <summary>His art in battle; a hero whose art isn't in yet (Lin, 26 Dec) shows the code-made stand-in (ArtPlaceholder).</summary>
        public Sprite GetBattleSprite(int costume) { var s = CostumePortrait(costume) ?? (battleSprite != null ? battleSprite : portrait); return s != null ? s : ArtPlaceholder.Sprite; }

        /// <summary>The full-body art in a costume (cut out, transparent); the default outfit's neutral full body for 0 or a costume without one.</summary>
        public Sprite Body(int costume)
        {
            var k = CostumeArt(costume);
            return k != null && k.idFull != null ? k.idFull : FullBody(Emotion.Neutral);
        }

        /// <summary>A costume's reference sheet (Resources/Costumes/Sheets), or null. Loaded each time: sheets are big.</summary>
        public Sprite CostumeSheet(int costume)
        {
            var k = Costume(costume);
            return k == null || !k.hasSheet || string.IsNullOrEmpty(k.id) ? null : Resources.Load<Sprite>("Costumes/Sheets/" + id + "_" + k.id);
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
