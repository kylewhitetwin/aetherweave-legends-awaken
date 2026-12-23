using Unity.Scripting.LifecycleManagement;
using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    public enum CitizenRole { Soldier, Noble, Servant, Adult, Child, Fisher, Farmer, Merchant }

    /// <summary>
    /// The generic townsfolk of Tonatitlan (owner's citizen pack, 20 Dec 2026): 31 types, not named people. Any number of
    /// each can appear. Art in Resources/Citizens (Full/&lt;key&gt;.png, Portraits/&lt;key&gt;.png, from Tools/art/citizen_import.py).
    /// In the 3D Lodge they walk the city by role; in story scenes a line whose speaker is a citizen's name
    /// ("Puma Soldier") shows them on the stage. The four citizen children are dusty from street play on purpose.
    /// </summary>
    public static partial class Citizens
    {
        public class Type
        {
            public string key, name, family;
            public CitizenRole role;
            public bool child, female;
            public float height, pitch;
            public Personality manner;
        }

        static Type T(string key, string name, CitizenRole role, float height, float pitch, Personality manner, bool female = false, bool child = false, string family = null)
        {
            return new Type { key = key, name = name, role = role, height = height, pitch = pitch, manner = manner, female = female, child = child, family = family };
        }

        [NoAutoStaticsCleanup] public static readonly Type[] All =
        {
            T("soldier_puma", "Puma Soldier", CitizenRole.Soldier, 1.9f, 0.78f, Personality.Honorable),
            T("soldier_coyote", "Coyote Soldier", CitizenRole.Soldier, 1.85f, 0.85f, Personality.Brooding),
            T("soldier_ocelot", "Ocelot Soldier", CitizenRole.Soldier, 1.78f, 1.0f, Personality.Roguish),
            T("nobleman_macaw", "Macaw Nobleman", CitizenRole.Noble, 1.82f, 0.95f, Personality.Gracious),
            T("noblewoman_macaw", "Macaw Noblewoman", CitizenRole.Noble, 1.75f, 1.3f, Personality.Gracious, true),
            T("servant_rabbit_man", "Rabbit Servant", CitizenRole.Servant, 1.72f, 0.95f, Personality.Cheerful, false, false, "rabbit"),
            T("servant_rabbit_woman", "Rabbit Servant Woman", CitizenRole.Servant, 1.66f, 1.3f, Personality.Cheerful, true, false, "rabbit"),
            T("servant_rabbit_boy", "Rabbit Servant Boy", CitizenRole.Servant, 1.2f, 1.55f, Personality.Cheerful, false, true, "rabbit"),
            T("servant_rabbit_girl", "Rabbit Servant Girl", CitizenRole.Servant, 1.15f, 1.65f, Personality.Cheerful, true, true, "rabbit"),
            T("servant_deer_man", "Deer Servant", CitizenRole.Servant, 1.85f, 0.9f, Personality.Honorable, false, false, "deer"),
            T("servant_deer_woman", "Deer Servant Woman", CitizenRole.Servant, 1.7f, 1.25f, Personality.Honorable, true, false, "deer"),
            T("servant_deer_boy", "Deer Servant Boy", CitizenRole.Servant, 1.25f, 1.5f, Personality.Honorable, false, true, "deer"),
            T("servant_deer_girl", "Deer Servant Girl", CitizenRole.Servant, 1.2f, 1.6f, Personality.Honorable, true, true, "deer"),
            T("servant_xolo_man", "Xolo Servant", CitizenRole.Servant, 1.75f, 0.85f, Personality.Stoic, false, false, "xolo"),
            T("servant_xolo_woman", "Xolo Servant Woman", CitizenRole.Servant, 1.68f, 1.2f, Personality.Stoic, true, false, "xolo"),
            T("servant_xolo_boy", "Xolo Servant Boy", CitizenRole.Servant, 1.2f, 1.5f, Personality.Stoic, false, true, "xolo"),
            T("servant_xolo_girl", "Xolo Servant Girl", CitizenRole.Servant, 1.15f, 1.6f, Personality.Stoic, true, true, "xolo"),
            T("adult_coati_man", "Coati Man", CitizenRole.Adult, 1.72f, 1.0f, Personality.Roguish),
            T("adult_coati_woman", "Coati Woman", CitizenRole.Adult, 1.65f, 1.3f, Personality.Roguish, true),
            T("adult_peccary_man", "Peccary Man", CitizenRole.Adult, 1.75f, 0.75f, Personality.Fierce),
            T("adult_peccary_woman", "Peccary Woman", CitizenRole.Adult, 1.68f, 1.1f, Personality.Fierce, true),
            T("adult_kinkajou_man", "Kinkajou Man", CitizenRole.Adult, 1.68f, 1.05f, Personality.Stoic),
            T("adult_kinkajou_woman", "Kinkajou Woman", CitizenRole.Adult, 1.62f, 1.35f, Personality.Cheerful, true),
            T("child_opossum_boy", "Opossum Boy", CitizenRole.Child, 1.15f, 1.6f, Personality.Cheerful, false, true),
            T("child_opossum_girl", "Opossum Girl", CitizenRole.Child, 1.1f, 1.7f, Personality.Cheerful, true, true),
            T("child_squirrel_boy", "Squirrel Boy", CitizenRole.Child, 1.12f, 1.65f, Personality.Roguish, false, true),
            T("child_squirrel_girl", "Squirrel Girl", CitizenRole.Child, 1.08f, 1.75f, Personality.Cheerful, true, true),
            T("farmer_deer", "Deer Farmer", CitizenRole.Farmer, 1.9f, 0.85f, Personality.Honorable),
            T("fisherman_otter", "Otter Fisherman", CitizenRole.Fisher, 1.7f, 0.9f, Personality.Suave),
            T("fisherman_cormorant", "Cormorant Fisherman", CitizenRole.Fisher, 1.8f, 0.95f, Personality.Stoic),
            T("merchant_armadillo", "Armadillo Merchant", CitizenRole.Merchant, 1.66f, 1.0f, Personality.Suave),
        };

        public static Type Get(string key)
        {
            foreach (var t in All) if (t.key == key) return t;
            return null;
        }

        /// <summary>The citizen a story speaker name means ("Puma Soldier", or its key "soldier_puma"), else null.</summary>
        public static Type ByName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string k = name.Trim().ToLowerInvariant().Replace(' ', '_');
            foreach (var t in All) if (t.key == k || t.name.ToLowerInvariant().Replace(' ', '_') == k) return t;
            return null;
        }

        public static List<Type> OfRole(CitizenRole r)
        {
            var l = new List<Type>();
            foreach (var t in All) if (t.role == r) l.Add(t);
            return l;
        }

        public static List<Type> Family(string family)
        {
            var l = new List<Type>();
            foreach (var t in All) if (t.family == family) l.Add(t);
            return l;
        }

        [AutoStaticsCleanup] static readonly Dictionary<string, Sprite> full = new Dictionary<string, Sprite>(), portraits = new Dictionary<string, Sprite>();

        /// <summary>The full body, cut out (loaded once).</summary>
        public static Sprite Full(string key)
        {
            Sprite s;
            if (!full.TryGetValue(key, out s)) { s = Resources.Load<Sprite>("Citizens/Full/" + key); full[key] = s; }
            return s;
        }

        /// <summary>The half-body portrait (loaded once).</summary>
        public static Sprite Portrait(string key)
        {
            Sprite s;
            if (!portraits.TryGetValue(key, out s)) { s = Resources.Load<Sprite>("Citizens/Portraits/" + key); portraits[key] = s; }
            return s;
        }

        [AutoStaticsCleanup] static readonly Dictionary<string, CharacterData> voices = new Dictionary<string, CharacterData>();

        /// <summary>A stand-in for the babble voice (pitch and manner); not a hero, never in the database.</summary>
        public static CharacterData Voice(Type t)
        {
            if (t == null) return null;
            CharacterData c;
            if (!voices.TryGetValue(t.key, out c) || c == null)
            {
                c = ScriptableObject.CreateInstance<CharacterData>();
                c.id = "citizen_" + t.key; c.displayName = t.name; c.voicePitch = t.pitch; c.personality = t.manner;
                voices[t.key] = c;
            }
            return c;
        }

        /// <summary>What a citizen says when you talk to them in the 3D Lodge. The real lines wait for the owner's approval
        /// (Claude Doc "Citizen lines"); until then every type has the same placeholder.</summary>
        public static string[] Lines(Type t, bool night)
        {
            string[] l;
            if (t != null && approved.TryGetValue(t.key, out l) && l != null && l.Length > 0) return l;
            return Placeholder;
        }

        static readonly string[] Placeholder = { "(This townsperson's lines are still being written.)" };

        /// <summary>Owner-approved lines by citizen key. Empty until the "Citizen lines" doc is approved.</summary>
        [AutoStaticsCleanup] static readonly Dictionary<string, string[]> approved = new Dictionary<string, string[]>();
    }
}
