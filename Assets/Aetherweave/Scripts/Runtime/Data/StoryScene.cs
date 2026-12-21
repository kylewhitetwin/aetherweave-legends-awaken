using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    [CreateAssetMenu(menuName = "Aetherweave/Story Scene", fileName = "Story")]
    public class StoryScene : ScriptableObject
    {
        public string id = "story";
        public string title = "New Scene";
        public Sprite background;
        public MusicTrack music = MusicTrack.Story;
        [Tooltip("For hero episodes: the hero this belongs to.")]
        public CharacterData owner;
        public List<StoryLine> lines = new List<StoryLine>();
        [Tooltip("Two short lines shown when the player skips this scene, so nobody loses the thread. Empty: skip as before.")]
        [TextArea(2, 3)] public string summary = "";
    }
}
