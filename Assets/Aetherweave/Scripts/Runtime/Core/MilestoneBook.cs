using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// The words for each hero's three Ascension milestones (owner-approved doc, 22 Dec 2026:
    /// https://claude.ai/artifact/QRs4uPv6iaZHmUGZUxwZwK). What they do in battle is in Battle/BattleMilestones.cs.
    /// Milestone 1 changes the Skill, 2 is a named passive, 3 changes the Ultimate. Heroes are added batch by batch
    /// (5-stars first); a hero not listed has no milestones yet. How many are open: Ascension.Milestones.
    /// </summary>
    public static partial class MilestoneBook
    {
        public class Entry
        {
            public string passive;          // milestone 2's name (also its battle popup)
            public string[] text = new string[3];
        }

        [NoAutoStaticsCleanup] static readonly Dictionary<string, Entry> book = new Dictionary<string, Entry>
        {
            // batch 2: the 4-stars (rank 6, turning 5-star, full Ascension)
            { "kael", new Entry { passive = "One Cut", text = new[] {
                "Ember Draw's counter always crits.",
                "+20% damage against bosses and lone enemies.",
                "Thousand Ash Petals always leaves his chosen target at 3 Burn stacks." } } },
            { "rowan", new Entry { passive = "The Flowers Talk Back", text = new[] {
                "Glade Song also gives the back row 6 energy.",
                "Allies in his row heal 3% max HP each turn.",
                "Bloom of the First Spring also lifts every ally's seals." } } },
            { "marrek", new Entry { passive = "Hidden Cargo", text = new[] {
                "Harpoon Hook steals the target's shield, or one buff if it has no shield.",
                "Kanek starts every battle with 30 energy.",
                "Maelstrom Heist also pushes every enemy's turn back." } } },
            { "lucien", new Entry { passive = "A Bow Before the Charge", text = new[] {
                "White Rose Vow also gives the back row +15% ATK for 2 turns.",
                "On his first turn he taunts and gains +20% DEF for 2 turns.",
                "Charge of the Dawn Lance strikes 100% ATK harder and pushes the target's turn back." } } },
            { "noct", new Entry { passive = "Requiem in Advance", text = new[] {
                "Sealed or paralyzed enemies take 15% more damage from everyone (once, even if both apply).",
                "+25% damage to enemies below 30% HP.",
                "Midnight Requiem also Seals each enemy it fails to paralyze, for 1 turn." } } },
            { "ishan", new Entry { passive = "Never Lost", text = new[] {
                "Starchart also gives the next ally to act 20 energy.",
                "The party starts every battle with +5 SPD.",
                "Polaris Alignment also gives the party +10% SPD for 2 turns." } } },
            { "griff", new Entry { passive = "Paid in Coin", text = new[] {
                "Chain Rush bounces to a second enemy for a third of the damage.",
                "Each enemy that falls gives him 15 energy.",
                "Cackling Carnage hits paralyzed enemies 15% harder." } } },
            { "thane", new Entry { passive = "Roots Go Deep", text = new[] {
                "Rootbound Stance heals him 10% max HP each turn while he taunts.",
                "He can't be sealed and his stats can't be lowered.",
                "Oakwarden's Grove also heals the party 10% max HP on each of the next 2 turns." } } },
            { "lumen", new Entry { passive = "The Crickets Clap Loudest", text = new[] {
                "Verse of the Wandering Stars also gives +10% DEF.",
                "Each ally Ultimate gives Lumen 15 energy.",
                "Constellation Overture lasts 1 turn longer and gives 10 more energy." } } },
            { "garrick", new Entry { passive = "Builds the Walls", text = new[] {
                "Tempered Stand also gives him +20% DEF while the shield holds.",
                "The front row starts every battle with a shield worth 10% of their max HP.",
                "Forgeheart Bulwark's shields are 20% bigger, and the front row gets +15% DEF for 2 turns." } } },
            // Suamo (owner-approved, 25 Dec): the Keeper of the Golden Lake, 4-star Tide Tank (Brannoc's card)
            { "brannoc", new Entry { passive = "The Golden Vow", text = new[] {
                "Gilded Vow also gives the ally it shields +10% DEF for 2 turns.",
                "Suamo starts every battle with a gold shield worth 10% of his max HP.",
                "The Lake's Offering also clears harmful effects from the whole team." } } },
            // Kusi (owner-approved, 25 Dec): the road runner, 4-star Arcane Healer
            { "kusi", new Entry { passive = "Every Knot a Message", text = new[] {
                "Mending Knot also gives the most hurt ally it heals +10% SPD for 2 turns.",
                "Kusi starts every battle with 20 energy.",
                "The Thousand-Knot Road also gives the whole party +10% SPD for 2 turns." } } },
            // Tavi (owner-approved, 23 Dec): the speed striker
            { "tavi", new Entry { passive = "First to the Gate", text = new[] {
                "Sound the Alarm also gives the whole party +10% SPD for 2 turns.",
                "He starts every battle with 30 energy.",
                "Every enemy Dawnconch Blast hits is pushed back in the turn order." } } },
            // Lanu and Pizo (owner-approved, 23 Dec): the first 3-star and 4-star heroes who hit every enemy
            { "lanu", new Entry { passive = "Playing Possum", text = new[] {
                "Thorn-Rot also poisons its target.",
                "Once per battle, a hit that would down him leaves him at 1 HP. Enemies leave him alone until his next turn, when he gets back up with 20% HP.",
                "Nightbloom Burst also poisons every enemy it hits." } } },
            { "pizo", new Entry { passive = "Nose First", text = new[] {
                "Each enemy Pizo defeats gives him 15 energy.",
                "Pizo deals 15% more damage to enemies above half HP.",
                "After Turn Every Stone, Pizo gets +20% SPD for 2 turns." } } },
            // Breno (owner-approved, 23 Dec): the bridled bandit, 3-star Verdant Specialist
            { "breno", new Entry { passive = "Born in the Mask", text = new[] {
                "Tangle Toss also slows each enemy it hits by 15% for 2 turns.",
                "Breno starts every battle with 20 energy.",
                "If Heads or Tails defeats an enemy, Breno gets 25 energy back." } } },
            // young Tzayul (owner-approved, 23 Dec): the herald-in-training, 3-star Verdant Support
            { "tzayul", new Entry { passive = "The Herald's Voice", text = new[] {
                "Hear Ye! gives the ally with the least energy 10 more.",
                "The first time an ally falls each battle, every other ally gains 15 energy.",
                "First Proclamation lasts 1 turn longer." } } },
            // Cuica Emberstep (owner-approved, 24 Dec): the fire dancer, 3-star Ember Support
            { "cuica", new Entry { passive = "Every Eye on Me", text = new[] {
                "Fire-kissed attacks have a 40% chance to Burn instead of 25%.",
                "Fire-kissed lasts 1 turn longer.",
                "Each time a Fire-kissed attack Burns an enemy, Cuica gains 5 energy." } } },
            // Xico Notchear (owner-approved, 24 Dec): the Maizecrown war captain, 4-star Verdant Duelist
            { "xico", new Entry { passive = "Never Kneel", text = new[] {
                "Obsidian Answer also cuts the target's DEF by 10% for 2 turns.",
                "Xico starts every battle already in his counter stance.",
                "Maizecrown Onslaught strikes one more time." } } },
            // Ari Riverdrum (owner-approved, 24 Dec): the river captain, 5-star Tide Support (limited)
            { "ari", new Entry { passive = "Captain's Rhythm", text = new[] {
                "Riverdrum Cadence also heals each ally for 5% of his max HP.",
                "At the start of every battle, every ally gains 15 energy.",
                "All Hands, Full Stroke! lasts 1 turn longer." } } },
            // Lin Yunshan (owner-approved effects, 26 Dec): the wandering swordsman, 5-star Verdant Striker, the Act 1 gift.
            // The passive's name, "One Vow", is a placeholder from his quote: the owner hasn't named it yet
            { "lin", new Entry { passive = "One Vow", text = new[] {
                "Canopy Strike deals 30% more damage to an enemy above 70% HP.",
                "After Thousand-Leaf Storm, Lin gains +15% crit rate for 2 turns.",
                "Thousand-Leaf Storm hits every enemy one more time." } } },
            // Nilo (owner-approved, 23 Dec): the mural painter, 4-star Verdant Specialist
            { "nilo", new Entry { passive = "Fresh Coat", text = new[] {
                "Wet Paint also cuts the ATK of each enemy it hits by 10% for 2 turns.",
                "Nilo starts every battle with +15% SPD for 2 turns.",
                "The Noon Mural also gives every ally +10% ATK for 2 turns." } } },
            // Renzo (owner-approved, 23 Dec): the stallholder healer, 3-star
            { "renzo", new Entry { passive = "Nobody Leaves Hungry", text = new[] {
                "Second Helping heals the most hurt ally 15% more.",
                "After Second Helping, every ally gets +10% DEF for 2 turns.",
                "Harvest Table also gives every ally 10 energy." } } },
            // batch 3: the 3-stars (turning 4-star, turning 5-star, full Ascension)
            { "pip", new Entry { passive = "Just in Case", text = new[] {
                "Brave Hop gives 5 more energy and Tochin a shield worth 10% of his max HP.",
                "When an ally falls, Tochin gains +20% ATK and 20 energy.",
                "Bloom Charge also strikes the enemy behind its target." } } },   // Pip is a Striker (23 Dec; was: lasts 1 turn longer)
            { "toma", new Entry { passive = "Lights the Way Home", text = new[] {
                "Lantern Glow also heals each ally it Cleanses for 8% max HP.",
                "Allies below 30% HP take 15% less damage.",
                "Festival of Lights heals 20% instead of 10%." } } },
            { "bram", new Entry { passive = "Undefeated", text = new[] {
                "Tail Slam also pushes the target's turn back.",
                "+10% ATK for each enemy he defeats, up to 3.",
                "Death Roll Fists: the first two hits always land on the same target." } } },
            // young Ollin (owner-approved, 23 Dec)
            { "ollin", new Entry { passive = "Spare Blanket", text = new[] {
                "At the start of a battle, the ally with the lowest health gets a small shield.",
                "When an ally drops below 30% health, Ollin's next Mind the Step! shields that ally, whoever is lowest.",
                "Everyone Inside! also lifts one stat cut from each ally." } } },
            { "hector", new Entry { passive = "A Name and a Reason", text = new[] {
                "While he taunts, the back row takes 15% less damage.",
                "The first enemy to hit him each battle is slowed for 2 turns.",
                "Shield-bearer's Oath's taunt lasts 1 turn longer." } } },
            { "reyn", new Entry { passive = "Tracker", text = new[] {
                "Pinning Shot also cuts the target's DEF by 15%.",
                "+20% damage to slowed enemies.",
                "Mirage Stampede also makes enemies deal 15% less damage for 2 turns." } } },
            { "finn", new Entry { passive = "All Teeth", text = new[] {
                "Bite Down poisons the target for 2 turns.",
                "Each critical hit gives him 5 energy.",
                "Riptide Flurry gets 1 more strike." } } },
            { "jasper", new Entry { passive = "Special Delivery", text = new[] {
                "Pickpocket gives the party 10 energy.",
                "His Skill comes back 1 turn sooner.",
                "Smoke and Mirrors also makes the party take 15% less damage for 1 turn." } } },
            { "ozric", new Entry { passive = "Gourd-Cup Hexes", text = new[] {
                "Swamp Hex also poisons the target for 2 turns.",
                "His debuffs last 1 turn longer.",
                "Bog Curse also cuts every enemy's DEF by 20% for 2 turns." } } },
            { "corin", new Entry { passive = "Keeps a Tally", text = new[] {
                "Hearthglow heals allies below half HP 15% more.",
                "Each heal raises his healing by 3%, up to 30%.",
                "Kindled Mercy also lifts every ally's seals." } } },
            { "kesh", new Entry { passive = "Never as Far Away", text = new[] {
                "Sting of the Dunes also slows the target by 15% SPD.",
                "+20% damage to back-row enemies.",
                "Sandsea Blight's poison hits 40% harder." } } },
            { "tezca_prince", new Entry { passive = "Before Breakfast", text = new[] {
                "Sunrise Pounce also gives the next ally to act +10% SPD for 2 turns.",
                "The team starts every battle with 10 energy.",
                "Morning Rally also gives every ally +10% SPD for 2 turns." } } },
            { "tezca", new Entry { passive = "First to Leap", text = new[] {
                "Sunleap Roar also gives a Ward to the ally with the lowest HP.",
                "Tezca always takes the first turn of a battle, and his row gets +10% SPD for the first 2 turns.",
                "Dawnbreak Stampede's boosts last 1 turn longer and add a shield worth 10% of Tezca's max HP to every ally." } } },
            { "hildergrant", new Entry { passive = "The House Always Wins", text = new[] {
                "Marked Card leaves a mark: the target takes 15% more damage from everyone for 2 turns.",
                "25% chance each turn to get 20 energy back.",
                "All-In Inferno rolls twice: it plays its best mode in full and a second mode at half strength." } } },
            { "bartholomew", new Entry { passive = "Unbroken Oath", text = new[] {
                "Briar Oath's shield grows thorns: attackers take 30% of his ATK back.",
                "Once a battle, a blow that would fell him leaves him at 1 HP with a 20% shield.",
                "Wall of Thorned Light also clears every ally's debuffs, and its taunt lasts 1 turn longer." } } },
            { "elden", new Entry { passive = "Second Reading", text = new[] {
                "Verdant Annotation also removes one debuff from each ally.",
                "The most hurt ally gets 50% more from his heals.",
                "Codex of Renewal also heals 8% max HP at the start of each ally's next 2 turns." } } },
            { "durgan", new Entry { passive = "Worse the Odds", text = new[] {
                "Ironhide Cleave hits 30% harder while Durgan is below half HP.",
                "+5% ATK each time he's hit, up to +30%.",
                "Bloodroar Rampage gets 2 more hits and heals him for 10% of the damage." } } },
            { "caelum", new Entry { passive = "A Smile First", text = new[] {
                "Velvet Riposte's counter charms: the countered enemy deals 20% less damage for 2 turns.",
                "His first attack each battle always crits and gives him 20 energy.",
                "Moonlit Waltz strikes 4 times instead of 3." } } },
            { "aurelian", new Entry { passive = "Shared Crown", text = new[] {
                "Royal Decree also gives the most hurt ally +20% DEF for 2 turns.",
                "His healing past full HP can become a shield of up to 35% max HP (other healers: 20%).",
                "Tide of the Lost Throne also brings back one fallen ally at 30% HP, once a battle." } } },
            { "vesper", new Entry { passive = "Nobody Hears Him", text = new[] {
                "Shade Step: after the hit he takes 50% less damage until his next turn.",
                "His poisons last 1 turn longer.",
                "Total Eclipse also cuts the DEF of every poisoned enemy by 20% for 2 turns." } } },
            { "kemmet", new Entry { passive = "Keeper of the Last Hour", text = new[] {
                "Sentence of Silence also pushes the target's next turn to the end of the round.",
                "Each time an enemy first drops below half HP, Kemmet gains 15 energy.",
                "Weighing of the Heart judges enemies under 65% HP instead of 50%." } } },
        };

        static MilestoneBook() { PxAdd(book); }

        /// <summary>Optional: entries kept outside this file (a second part of this class elsewhere in the project).</summary>
        static partial void PxAdd(Dictionary<string, Entry> b);

        public static Entry Of(string heroId)
        {
            Entry e;
            return heroId != null && book.TryGetValue(heroId, out e) ? e : null;
        }

        /// <summary>The rank text that opens milestone i (0-2) for a hero born at this rarity.</summary>
        public static string OpensAt(int rarity, int i)
        {
            if (rarity >= 5) return i == 0 ? "Rank 5" : i == 1 ? "Rank 10" : "Rank 15";
            if (rarity == 4) return i == 0 ? "Rank 6" : i == 1 ? "Turns 5-star" : "Full Ascension";
            return i == 0 ? "Turns 4-star" : i == 1 ? "Turns 5-star" : "Full Ascension";
        }
    }
}
