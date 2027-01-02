using System;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// The music and the sound of each place on the Hearth's city map (Kyle, 1 Jan 2027: all new, he liked the samples). Made by
    /// Tools/audio/hearth_audio.py, in Resources/Audio/Hearth; put a file of the same name there to replace one. They stream, and loop.
    /// </summary>
    public static class HearthSounds
    {
        static AudioClip Load(string name) { return Resources.Load<AudioClip>("Audio/Hearth/" + name); }

        static bool Dark { get { return HearthCity.Time == HearthPlaces.Time.Night || HearthCity.Time == HearthPlaces.Time.Dusk; } }

        /// <summary>The name of the music for a painted place (HearthPlaces), or for the map with "".</summary>
        public static string MusicName(string place)
        {
            switch (place)
            {
                case "The Tavern": return "music_tavern";
                case "Your Room": return "music_your_room";
                case "The Temple Steps": return "music_temple";
                case "The Great Ball Court": return "music_ball_court";
            }
            return Dark ? "music_map_night" : "music_map_day";
        }

        /// <summary>At dusk and at night the city plays the lodge theme, the same one as a hero's room, so it goes on unbroken when you visit
        /// somebody (Kyle, 2 Jan 2027, to try: "if it doesn't work we will do new songs"; music_map_night is the one it replaced).</summary>
        public static AudioClip Music(string place)
        {
            string name = MusicName(place);
            if (name == "music_map_night" && Game.DB.LodgeMusic != null) return Game.DB.LodgeMusic;
            return Load(name) ?? Game.DB.LodgeMusic;
        }

        static readonly string[] water = { "The Fishers' Dock", "The Racing Reach", "The Reed Shallows", "The West Gate", "Aurelian's Water Steps", "Chinampa Fields", "Kanek's Home", "The Canals", "The Seaside" };
        static readonly string[] fire = { "The Palace Kitchens", "Bartholomew's Workshop", "Suamo's Guest House", "Nsaku's Home", "Mapach's Home", "Acoatl's Home", "Reyn's Camp", "Huo's Clinic",
            "Ming's Lantern Workshop", "Hildergrant's Parlour", "Tochin's Loft", "The Plaza" };
        static readonly string[] market = { "The East Ring Market", "Renzo's Stall" };
        static readonly string[] temple = { "The Temple Steps", "Noct's Tower" };

        /// <summary>The name of a place's own sound; the gardens' birds or crickets where nothing else fits. The market is quiet late at night.</summary>
        public static string PlaceName(string place)
        {
            if (place == "The Tavern") return "amb_tavern";
            if (place == "Garrick's Forge") return "amb_forge";
            if (place == "The Great Bathhouse") return "amb_baths";
            if (Array.IndexOf(market, place) >= 0 && HearthCity.Hour >= 6 && HearthCity.Hour < 22) return "amb_market";
            if (Array.IndexOf(water, place) >= 0) return "amb_water";
            if (Array.IndexOf(temple, place) >= 0) return "amb_temple";
            if (Array.IndexOf(fire, place) >= 0) return "amb_fire";
            return Dark ? "amb_garden_night" : "amb_garden_day";
        }

        public static AudioClip Place(string place) { return Load(PlaceName(place)); }
    }
}
