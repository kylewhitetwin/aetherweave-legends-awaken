namespace Aetherweave
{
    /// <summary>
    /// The credits (Settings > Credits; Kyle, 30 Dec 2026). To add a person or a song, add a line here: who or what, then what they did.
    /// Fonts are under the SIL Open Font License 1.1, whose text ships beside them in Resources/Fonts.
    /// </summary>
    public static class Credits
    {
        public struct Entry { public string name, line; public Entry(string n, string l) { name = n; line = l; } }
        public struct Group { public string title; public Entry[] entries; public Group(string t, params Entry[] e) { title = t; entries = e; } }

        public static readonly Group[] All =
        {
            new Group("Sunweaver: Threads of Dawn",
                new Entry("Created by Kyle", "")),
            new Group("Music",
                new Entry("Title, world map and ball court themes", "Created by Kyle with Suno, from themes made for this game."),
                new Entry("Shop, lodge, city and festival themes", "Built on the motif of the home theme by Kyle."),
                new Entry("Summon theme", ""),
                new Entry("Summon choir and lodge humming", "Voices from the FluidR3 GM soundfont by Frank Wen, packaged by Benjamin Gleitzman (midi-js-soundfonts). CC BY 3.0. Shaped into a choir for this game."),
                new Entry("Instruments", "VSCO 2 Community Edition and the Versilian Community Sample Library, by Versilian Studios. Public domain (CC0).")),
            new Group("Fonts",
                new Entry("Cinzel", "Copyright 2020 The Cinzel Project Authors. SIL Open Font License 1.1."),
                new Entry("Alegreya", "Copyright 2011 The Alegreya Project Authors. SIL Open Font License 1.1."),
                new Entry("Alegreya Sans", "Copyright 2013 The Alegreya Sans Project Authors. SIL Open Font License 1.1.")),
            new Group("Engine",
                new Entry("Made with Unity", "")),
        };
    }
}
