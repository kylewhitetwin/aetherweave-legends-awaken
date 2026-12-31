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

        /// <summary>Where the head sits in each right-facing bust, as shares of the picture's width: x its middle, y the tip of
        /// the muzzle. Written by Tools/art/bust_frames.py: run it after adding or replacing a bust.</summary>
        [NoAutoStaticsCleanup] static readonly Dictionary<string, Vector2> heads = new Dictionary<string, Vector2>
        {
            // bust frames: start
            { "ari", new Vector2(0.673f, 0.977f) }, { "aurelian", new Vector2(0.512f, 0.930f) }, { "bartholomew", new Vector2(0.656f, 0.997f) }, { "bram", new Vector2(0.544f, 1.000f) },
            { "brannoc", new Vector2(0.622f, 0.998f) }, { "breno", new Vector2(0.624f, 0.982f) }, { "caelum", new Vector2(0.577f, 0.943f) }, { "corin", new Vector2(0.544f, 0.996f) },
            { "cuica", new Vector2(0.545f, 0.993f) }, { "durgan", new Vector2(0.541f, 0.998f) }, { "elden", new Vector2(0.670f, 0.919f) }, { "finn", new Vector2(0.566f, 1.000f) },
            { "garrick", new Vector2(0.561f, 0.998f) }, { "griff", new Vector2(0.552f, 0.996f) }, { "hector", new Vector2(0.549f, 0.996f) }, { "hildergrant", new Vector2(0.681f, 0.966f) },
            { "ishan", new Vector2(0.585f, 0.996f) }, { "jasper", new Vector2(0.635f, 0.998f) }, { "kael", new Vector2(0.638f, 0.976f) }, { "kemmet", new Vector2(0.645f, 0.993f) },
            { "kesh", new Vector2(0.620f, 0.988f) }, { "kusi", new Vector2(0.687f, 0.990f) }, { "lanu", new Vector2(0.589f, 0.962f) }, { "lin", new Vector2(0.619f, 0.997f) },
            { "lucien", new Vector2(0.589f, 0.997f) }, { "lumen", new Vector2(0.529f, 0.995f) }, { "marrek", new Vector2(0.600f, 0.997f) }, { "nilo", new Vector2(0.575f, 1.000f) },
            { "noct", new Vector2(0.453f, 0.906f) }, { "ollin", new Vector2(0.510f, 1.000f) }, { "ozric", new Vector2(0.581f, 0.972f) }, { "pip", new Vector2(0.579f, 0.969f) },
            { "pizo", new Vector2(0.554f, 0.998f) }, { "renzo", new Vector2(0.580f, 1.000f) }, { "reyn", new Vector2(0.577f, 0.995f) }, { "rowan", new Vector2(0.479f, 0.990f) },
            { "tavi", new Vector2(0.645f, 0.997f) }, { "tezca", new Vector2(0.507f, 0.996f) }, { "tezca_prince", new Vector2(0.521f, 0.995f) }, { "thane", new Vector2(0.609f, 0.998f) },
            { "toma", new Vector2(0.487f, 0.929f) }, { "tzayul", new Vector2(0.551f, 0.998f) }, { "vesper", new Vector2(0.670f, 0.998f) }, { "xico", new Vector2(0.622f, 1.000f) },
            // bust frames: end
        };

        /// <summary>Size and place (from the window's top-left corner, y down) of a right-facing bust in a small window: the whole
        /// head with the ears, some shoulder, the face in the middle and a long muzzle inside (owner, 27 Dec: "far too zoomed in").
        /// right = what is drawn over the window's right edge.</summary>
        public static Rect HeadFrame(string id, Vector2 picture, float w, float h, float right)
        {
            Vector2 head;
            if (id == null || !heads.TryGetValue(id, out head)) head = new Vector2(0.52f, 0.9f);
            float shape = picture.x / Mathf.Max(1f, picture.y), middle = (w - right) * 0.5f;
            float ah = h * 1.35f, muzzle = (head.y - head.x) * ah * shape, room = w - right - middle;
            if (muzzle > room) ah *= room / muzzle;
            ah = Mathf.Max(ah, h * 1.06f);   // it always reaches the window's foot
            float aw = ah * shape, x = middle - head.x * aw;
            if (x + head.y * aw > w - right) x = w - right - head.y * aw;
            return new Rect(x, h * 0.03f, aw, ah);
        }
    }
}
