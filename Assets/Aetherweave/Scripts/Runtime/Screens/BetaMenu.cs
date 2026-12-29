using System;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherweave
{
    /// <summary>
    /// The work-in-progress features, listed on Settings > Beta (Kyle, 28 Dec 2026; a drawer on Home before that). Shown to
    /// everyone while the game is unreleased. The features' own buttons elsewhere stay where they are; these are copies.
    /// </summary>
    public static class BetaMenu
    {
        public struct Entry { public string name, line; public Action open; }

        public static Entry[] Entries()
        {
            var list = new System.Collections.Generic.List<Entry>
            {
                new Entry { name = "Battle Stage", line = "A free test fight with the camera tools.", open = () => GameRoot.I.Navigate(ScreenId.BattleStage) },
                new Entry { name = "Battle Simulation Prototype", line = "The earlier 3D battle test.", open = () => GameRoot.I.Navigate(ScreenId.Battle3D) },
            };
            // the 3D Lodge only while its switch is on (Hearth.Lodge3DEnabled; retired for 1.0, owner 26 Dec)
            if (Hearth.Lodge3DEnabled) list.Add(new Entry { name = "3D Lodge", line = "Walk the palace of Tonatitlan.", open = () => GameRoot.I.Navigate(ScreenId.Lodge3D) });
            if (Hearth.City2DEnabled) list.Add(new Entry { name = "2D City (prototype)", line = "The palace courtyard, top-down: walk it and talk to the heroes there now.", open = () => GameRoot.I.Navigate(ScreenId.Lodge2D) });
            list.Add(new Entry { name = "Tactics", line = "The Fire Emblem-style test map.", open = () => GameRoot.I.Navigate(ScreenId.Tactics) });
            return list.ToArray();
        }
    }
}
