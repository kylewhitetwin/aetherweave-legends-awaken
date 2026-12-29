using System.Collections.Generic;

namespace Aetherweave
{
    /// <summary>
    /// Who greets the player at the daily gift (Kyle, 29 Dec: "a random owned hero that changes every day with a bias of going
    /// though them all"). Like a shuffled deck: one owned hero a day and nobody twice until everyone has had his turn; the last of
    /// a round is never the first of the next; a hero who has just joined comes next. A hero with two forms is one card.
    /// </summary>
    public static class Greeter
    {
        static readonly System.Random rng = new System.Random();

        /// <summary>Today's greeter: chosen once a day and kept.</summary>
        public static CharacterData Today()
        {
            var s = Game.Save;
            if (s.greetDate == Game.Today) foreach (var c in Game.OwnedCharacters()) if (c.FormGroup == s.greeter) return c;
            s.greetDate = Game.Today;
            // on a hero's birthday it's him (Kyle, 29 Dec); it counts as his turn
            var born = Birthdays.Today(Game.OwnedCharacters(), Game.Clock);
            if (born.Count > 0)
            {
                var b = born[Game.Clock.Year % born.Count];
                if (s.greeted == null) s.greeted = new List<string>();
                if (s.greetKnown == null) s.greetKnown = new List<string>();
                s.greeter = b.FormGroup;
                if (!s.greeted.Contains(b.FormGroup)) s.greeted.Add(b.FormGroup);
                if (s.greetKnown.Count > 0 && !s.greetKnown.Contains(b.FormGroup)) s.greetKnown.Add(b.FormGroup);
                Game.Commit();
                return b;
            }
            return Next();
        }

        /// <summary>Draws the next one and remembers him.</summary>
        public static CharacterData Next() { var c = Draw(Game.Save, Game.OwnedCharacters(), rng); Game.Commit(); return c; }

        /// <summary>The rule itself, for the checks.</summary>
        public static CharacterData Draw(SaveData s, List<CharacterData> owned, System.Random r)
        {
            if (owned.Count == 0) return null;
            if (s.greeted == null) s.greeted = new List<string>();
            if (s.greetKnown == null) s.greetKnown = new List<string>();
            // heroes only lent by test mode are forgotten once they've gone, so they count as new when they really join
            s.greeted.RemoveAll(id => !owned.Exists(c => c.FormGroup == id));
            s.greetKnown.RemoveAll(id => !owned.Exists(c => c.FormGroup == id));
            var fresh = s.greetKnown.Count == 0 ? new List<CharacterData>() : owned.FindAll(c => !s.greetKnown.Contains(c.FormGroup) && !s.greeted.Contains(c.FormGroup));
            var pool = fresh.Count > 0 ? fresh : owned.FindAll(c => !s.greeted.Contains(c.FormGroup));
            if (pool.Count == 0)
            {
                s.greeted.Clear();   // everyone has had his turn: a new round
                pool = owned.FindAll(c => c.FormGroup != s.greeter);
                if (pool.Count == 0) pool = owned;
            }
            var pick = pool[r.Next(pool.Count)];
            s.greeter = pick.FormGroup;
            s.greeted.Add(pick.FormGroup);
            // everyone seen now, except new ones still waiting for their turn
            foreach (var c in owned) if (!s.greetKnown.Contains(c.FormGroup) && (c == pick || !fresh.Contains(c))) s.greetKnown.Add(c.FormGroup);
            return pick;
        }
    }
}
