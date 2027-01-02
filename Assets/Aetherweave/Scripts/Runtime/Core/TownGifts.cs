using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// A small thing from everybody you've helped in a town story (Kyle, 1 Jan 2027: the list; Muse's pictures 2 Jan), for Your Room and the
    /// Keepsakes page. Pictures: Resources/Keepsakes/town_&lt;story id&gt;.png. The words on its card are one of the asker's own after-lines.
    /// </summary>
    public static class TownGifts
    {
        public static List<Favours.Favour> All { get { return Favours.All; } }

        public static bool Has(Favours.Favour f) { return f != null && Favours.Done(f); }

        public static string Name(string id)
        {
            switch (id)
            {
                case "nets": return "A net float";
                case "baskets": return "A gourd of beans";
                case "water": return "A squash seed";
                case "garlands": return "A small garland";
                case "supper": return "An empty bowl";
                case "turkeys": return "A badge of rank";
                case "traders": return "Almost a quetzal feather";
                case "blankets": return "A folded blanket";
                case "atole": return "An honest spoon";
                case "gate": return "A gate token";
                case "moss": return "A pot of moss";
                case "bigwords": return "The big words";
                case "monster": return "The monster\u2019s portrait";
                case "kiln": return "A bowl with a thumbprint";
                case "dance": return "A dancer\u2019s bells";
            }
            return "";
        }

        /// <summary>What whoever gave it says now.</summary>
        public static string Line(string id)
        {
            var l = Favours.After(id); if (l.Length == 0) return "";
            return "\u201C" + l[id == "nets" || id == "baskets" || id == "monster" ? 1 : 0] + "\u201D";
        }
    }
}
