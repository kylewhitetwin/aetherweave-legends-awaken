using System.Collections.Generic;
using UnityEngine;

namespace Aetherweave
{
    /// <summary>A place's whole light: the sun, the ambient colours, the fog, the background and the colour grade.</summary>
    [System.Serializable]
    public class StageLight
    {
        public Color sun = Color.white; public float sunStrength = 1f, sunTilt = 30f, sunTurn = 60f;
        public Color ambientSky, ambientSides, ambientGround;
        public Color fog; public float fogStart = 30f, fogEnd = 100f;
        public Color background;
        public float exposure, contrast, saturation, temperature, tint, bloom, bloomThreshold, vignette, splitBalance;
        public Color filter = Color.white, shadowTone = Color.grey, highlightTone = Color.grey;

        public StageLight Copy() { return (StageLight)MemberwiseClone(); }
    }

    /// <summary>One prop placed by hand: a nature model's file name, or Brazier, Banner or Leaves.</summary>
    [System.Serializable]
    public class StageProp
    {
        public string model = "";
        public float side, depth, turn, height = 2f;
        public StageProp Copy() { return (StageProp)MemberwiseClone(); }
    }

    /// <summary>
    /// What has been tuned by hand in Aetherweave > Labs > Battle Stage Lab: a light for a place at one hour and air, and
    /// extra props for a place. One asset, Resources/BattleStageLooks.asset, made by the lab's Save. Without the asset, or
    /// without an entry in it, a place is exactly what its code says.
    /// </summary>
    public class BattleStageLooks : ScriptableObject
    {
        [System.Serializable] public class Look { public StageKind place; public StageHour hour; public StageMood air; public StageLight light = new StageLight(); }
        [System.Serializable] public class PropSet { public StageKind place; public List<StageProp> props = new List<StageProp>(); }

        public List<Look> looks = new List<Look>();
        public List<PropSet> propSets = new List<PropSet>();

        /// <summary>The saved light of a place at an hour and air, or null for the code's own.</summary>
        public StageLight LightFor(StageChoice c)
        {
            foreach (var l in looks) if (l != null && l.place == c.kind && l.hour == c.hour && l.air == c.mood) return l.light;
            return null;
        }

        /// <summary>The props placed by hand in a place, or null.</summary>
        public List<StageProp> PropsFor(StageKind place)
        {
            foreach (var s in propSets) if (s != null && s.place == place) return s.props;
            return null;
        }

#if UNITY_EDITOR
        /// <summary>The lab's unsaved copy, set only while the lab itself builds a stage.</summary>
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] public static BattleStageLooks Draft;
#endif

        /// <summary>What a stage being built reads: the saved asset, or null.</summary>
        public static BattleStageLooks Current
        {
            get
            {
#if UNITY_EDITOR
                if (Draft != null) return Draft;
#endif
                return Resources.Load<BattleStageLooks>("BattleStageLooks");
            }
        }
    }
}
