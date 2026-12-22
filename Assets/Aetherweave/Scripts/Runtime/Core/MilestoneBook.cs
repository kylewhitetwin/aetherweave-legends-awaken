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

        static readonly Dictionary<string, Entry> book = new Dictionary<string, Entry>
        {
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
                "Tide of the Pearl Throne also brings back one fallen ally at 30% HP, once a battle." } } },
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
