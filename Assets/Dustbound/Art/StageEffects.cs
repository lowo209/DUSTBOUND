using UnityEngine;

namespace Dustbound
{
    public sealed partial class Spray
    {
        // Share the existing bounded world-space systems and their origin
        // shift, pause, clean-up and fade behaviour with roadside activity.
        internal void Plume(Vector3 p, Vector3 velocity, Color tint, float size, float life, bool hard)
        {
            if (!hard)
                tint.a = .64f;
            var spread = hard ? .34f : 1.26f;
            var v = velocity + new Vector3(r.R(-spread, spread), r.R(-spread, spread), r.R(-spread, spread));
            Emit(hard ? chips : dust, p, v, tint, size * r.R(.72f, 1.18f), life * r.R(.8f, 1));
        }
    }
}
