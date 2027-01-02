using System;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Which figure of a hero with a grown-up form plays in a minigame (Kyle, 2 Jan 2027: Mazātl in Thirsty Garden, Tochin in Turkey Roundup): his
    /// young self until the story reaches Act 2, his grown-up one from then on, whichever of them you have. Hearth.Act2 follows the story, and in
    /// test mode the Hearth's act button. Where the grown-up pictures aren't there (they are only on Kyle's PC) he stays young.
    /// </summary>
    public static class GameFigure
    {
        public static string Of(string card) { return Of(card, id => Resources.Load<Texture2D>("BattleSprites/" + id + "_chibi/idle") != null); }

        /// <summary>drawn: whether a form has its battle pictures.</summary>
        public static string Of(string card, Func<string, bool> drawn)
        {
            if (!Hearth.Act2) return card; var mine = Game.ActiveForm(card); if (mine != null && mine.adult && drawn(mine.id)) return mine.id;
            var grown = Game.OwnedForms(card).Find(f => f.adult && drawn(f.id)) ?? Game.FormsOf(card).Find(f => f.adult && drawn(f.id)); return grown != null ? grown.id : card;
        }

        /// <summary>A pose of that figure; standing if it has no such pose.</summary>
        public static Texture2D Pose(string id, string pose) { return Resources.Load<Texture2D>("BattleSprites/" + id + "_chibi/" + pose) ?? Resources.Load<Texture2D>("BattleSprites/" + id + "_chibi/idle"); }
        /// <summary>All battle pictures are equally tall, so a grown-up is drawn a little larger.</summary>
        public static float Size(string id, string card) { return id == card ? 1f : 1.14f; }
    }
}
