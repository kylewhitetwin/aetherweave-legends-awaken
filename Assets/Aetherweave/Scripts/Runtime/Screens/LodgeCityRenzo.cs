using UnityEngine;

namespace Aetherweave
{
    /// <summary>
    /// Renzo's personal place (owner-approved 23 Dec, "Renzo's bond scenes: draft for approval"): his food stall in the
    /// palace market, the one nearest the tavern (the stall at x 30, z 10; its counter is x 28.6..30.2, z 8.4..11.6, and
    /// the stallholder stands on its east side). This adds what the dawn scene talks about: a lamp on the counter, two
    /// baskets of bean pods, the bowl, the sack for the pods, and the guest stool he puts out every morning.
    /// </summary>
    public partial class LodgeCityScreen
    {
        void BuildRenzoStall(Transform root)
        {
            var st = Holder(Holder(root, "RenzoStall"), "RenzoStallStatic");
            var reed = Lit(null, C(176, 140, 84));
            var clay = Lit(null, C(168, 92, 56));
            var bean = Lit(null, C(108, 150, 70));
            // the lamp at the counter's north end
            Round("StallLamp", clay, st, new Vector3(29.6f, 1.0f, 11.2f), 0.12f, 0.12f, 10, 1f, false);
            Round("StallLampFlame", Lit(null, C(255, 200, 110)), st, new Vector3(29.6f, 1.12f, 11.2f), 0.04f, 0.08f, 8, 1f, false);
            // two baskets of pods and the bowl between them
            Round("BeanBasket", reed, st, new Vector3(29.7f, 1.0f, 9.0f), 0.28f, 0.22f, 12, 1f, false);
            Round("BeanPods", bean, st, new Vector3(29.7f, 1.2f, 9.0f), 0.24f, 0.05f, 12, 1f, false);
            Round("BeanBowl", clay, st, new Vector3(29.7f, 1.0f, 9.8f), 0.22f, 0.12f, 12, 1f, false);
            Round("BeanBasket", reed, st, new Vector3(31.9f, 0f, 9.0f), 0.3f, 0.34f, 12, 1f, false);
            Round("BeanPods", bean, st, new Vector3(31.9f, 0.32f, 9.0f), 0.26f, 0.05f, 12, 1f, false);
            // the sack for the empty pods (the goats get them), and the guest stool
            Round("PodSack", Lit(null, C(150, 126, 92)), st, new Vector3(30.7f, 0f, 8.1f), 0.3f, 0.6f, 10, 1f, false);
            Round("GuestStool", mWood, st, new Vector3(32.2f, 0f, 11.2f), 0.26f, 0.48f, 10, 1f, false);
        }
    }
}
