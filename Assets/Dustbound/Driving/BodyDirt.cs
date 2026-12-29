using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One four-channel mixture on each side. The components are dust, sand,
    // wet clay and snow. They accumulate by travel, independently of render FPS.
    public struct BodyDirt
    {
        public Vector4 left,
            right;
        public float Level => Max(Cover(left), Cover(right));

        public static float Cover(Vector4 layer) => layer.x + layer.y + layer.z + layer.w;

        public void Roll(int wheel, in RallyCar.Wheel tyre, float distance, float rain)
        {
            if (distance <= 0)
                return;
            ref var coat = ref (wheel % 2 == 0 ? ref left : ref right);
            float mix = tyre.coverage;
            var layer = tyre.patch.Layer();
            float splash = layer == ContactLayer.Water ? mix : 0;
            float sand = layer is ContactLayer.Sand or ContactLayer.Ripples ? mix : 0;
            float snow = layer is ContactLayer.Slush or ContactLayer.Powder ? mix : 0;
            float hard = tyre.surface == Surface.Asphalt ? 1 : 0;
            // Each pair of tyres contributes half the distance on its side.
            float metres = .5f * distance;
            float rinse = metres * (splash * .032f + hard * rain * .0036f);
            coat *= Max(0, 1 - rinse);
            var deposits = tyre.surface switch
            {
                Surface.Mud => new Vector4(0, 0, .0056f, 0),
                Surface.Sand => new Vector4(0, .00235f, 0, 0),
                Surface.Snow => new Vector4(0, 0, 0, .0021f),
                Surface.Asphalt => default,
                Surface.Grass => new Vector4(.00069f, 0, .00115f, 0),
                Surface.Dirt => new Vector4(.00115f, 0, .00048f, 0),
                _ => new Vector4(.00098f, 0, 0, 0),
            };
            // Rain turns exposed loose earth to mud. Water lifts old powder,
            // leaving a shorter, darker band along the bottom of the car.
            float wetEarth = deposits.x * rain;
            deposits.x -= wetEarth;
            deposits.z += wetEarth * 3.2f;
            deposits.z += splash * .010f;
            deposits.y += sand * .0072f;
            deposits.w += snow * .0077f;
            if (tyre.patch == Incident.Ice)
                deposits *= 1 - .88f * mix;
            if (layer == ContactLayer.Mud)
                deposits.z += .0072f * mix;
            if (layer is ContactLayer.Salt or ContactLayer.Scree)
                deposits.x += .0032f * mix;
            deposits *= metres * (1 + tyre.slip * 1.65f);
            float added = Cover(deposits);
            if (added <= 0)
                return;
            // Mix toward the current surface, even after long endless runs.
            coat = (coat + deposits) / (1 + added);
        }
    }
}
