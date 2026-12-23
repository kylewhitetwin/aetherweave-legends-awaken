using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The heroes' side profiles (owner's pack, 21 Dec): Resources/Sides/&lt;hero id&gt;_{full,bust}_{l,r}, where "l" faces the
    /// screen's left and "r" its right. They show his default outfit, so a hero in a costume keeps his front art.
    /// Loaded the first time they're asked for.
    /// </summary>
    public static partial class SideArt
    {
        [AutoStaticsCleanup] static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(CharacterData c, bool bust, bool facingRight)
        {
            if (c == null || string.IsNullOrEmpty(c.id)) return null;
            string key = c.id + (bust ? "_bust_" : "_full_") + (facingRight ? "r" : "l");
            Sprite s;
            if (!cache.TryGetValue(key, out s)) { s = Resources.Load<Sprite>("Sides/" + key); cache[key] = s; }
            return s;
        }

        /// <summary>The side profile for this outfit: null in a costume (the profiles show the default outfit).</summary>
        public static Sprite ForOutfit(CharacterData c, int costume, bool bust, bool facingRight)
        {
            return costume > 0 ? null : Get(c, bust, facingRight);
        }
    }
}
