using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Spray
    {
        readonly ParticleSystem weather,
            steam;
        readonly ParticleSystem.Particle[] ribbon = new ParticleSystem.Particle[212];
        float flurryBudget,
            smokeBudget;
        bool windy;

        public void ClearSteam()
        {
            steam.Clear();
            smokeBudget = 0;
        }

        // A short, thinning trail, offset from the sight line of the chase camera.
        void Engine(RallyCar car, float dt, float quality)
        {
            if (!car.damageOn || car.damage < .68f)
                return;
            float heat = InverseLerp(.68f, 1, car.damage);
            smokeBudget += dt * (5 + 14 * heat) * quality;
            var t = car.transform;
            while (smokeBudget >= 1)
            {
                smokeBudget--;
                var p = t.TransformPoint(.46f, .872f, car.spec.length * .5f - .25f);
                var tint = Color.Lerp(Hex(0xa6a7a4), Hex(0x50515a), heat);
                tint.a = .24f + .22f * heat;
                Emit(
                    steam,
                    p,
                    car.body.linearVelocity * .54f + new Vector3(r.R(-.46f, .46f), r.R(1.75f, 2.4f), .28f),
                    tint,
                    r.R(.46f, .93f),
                    r.R(.62f, 1.31f)
                );
            }
        }

        // Analytic paths keep a coherent, recognisable funnel while leaving
        // the escape lane visible. One bounded particle batch per active site.
        void Air(DustGame g, float dt, float quality)
        {
            var e = g.warning;
            float range = e.at - g.loc.distance;
            if (LocalWeather(g, e, range, quality))
                return;
            ClearFlecks();
            bool devil = e.kind == Incident.Whirlwind;
            bool snow = e.kind == Incident.Squall;
            bool gust = e.kind == Incident.Gust;
            if ((!devil && !snow && !gust) || range > 140)
            {
                if (windy)
                    weather.Clear();
                windy = false;
                return;
            }
            windy = true;
            Knot row = g.road.Get(e.at);
            float fade =
                SmoothStep(0, 1, InverseLerp(140, 90, range))
                * SmoothStep(0, 1, InverseLerp(-e.Radius, -4, range));
            float clock = Time.time;
            int n = quality < 1 ? 96 : ribbon.Length;
            Vector3 wind = -row.side * e.side;
            var origin = devil ? row.At(e.side * (row.half - .54f)) : row.p;
            var random = new Dice(e.at * 521 + g.plan.seed);
            float slope = (g.plan.Altitude(e.at + 12) - g.plan.Altitude(e.at - 12)) / 24;
            for (int i = 0; i < n; i++)
            {
                ref var particle = ref ribbon[i];
                float phase = random.Next();
                float size;
                Color tint;
                Vector3 p;
                if (devil)
                {
                    float t = Repeat(clock * random.R(.162f, .267f) + phase, 1);
                    float radius = (.43f + 2.55f * t * t) * random.R(.63f, 1.14f);
                    float a = clock * 3.86f + t * 10.4f + random.R(-.60f, .60f) + i % 3 * 2.0944f;
                    Vector3 tilt =
                        row.fwd * (.27f * Sin(t * 7.9f + clock))
                        + wind * (t * t * 2.21f + Sin(clock * 1.6f + t * 6.2f) * .41f);
                    p =
                        origin
                        + tilt
                        + row.side * (Cos(a) * radius)
                        + row.fwd * (Sin(a) * radius)
                        + Vector3.up * (t * 10.5f + .18f);
                    tint = Color.Lerp(Hex(0xb76c36), Hex(0xffcc79), random.Next());
                    tint.a = fade * random.R(.17f, .36f) * (1 - SmoothStep(0, 1, InverseLerp(.69f, 1, t)));
                    size = .93f + t * 2.4f;
                    // A low skirt fans out along the ground.
                    if (i % 5 == 1)
                    {
                        p =
                            origin
                            + row.side * (Cos(a) * t * 2.8f)
                            + row.fwd * (Sin(a) * t * 2.8f)
                            + Vector3.up * (.31f + t * .42f);
                        size = 1 + t;
                    }
                }
                else
                {
                    float t = Repeat(phase + clock * random.R(.34f, .69f), 1);
                    float z = random.R(-19, 19);
                    float h = Pow(random.Next(), 2.45f) * (snow ? 4.7f : 1.75f);
                    float gusts = .62f + .38f * Sin(.41f * z + clock * 3.1f + t);
                    p =
                        origin
                        + wind * ((t - .5f) * 22)
                        + row.fwd * z
                        + Vector3.up * (.21f + h + .29f * Sin(t * 6.2f + phase));
                    p.y += slope * z;
                    size = random.R(1.3f, 3.8f);
                    tint = snow ? Hex(0xdeeffe) : Hex(0xdac29d);
                    tint.a = fade * gusts * (snow ? .17f : .064f) * Sin(PI * t);
                }
                particle.position = p;
                particle.startSize = size;
                particle.rotation = phase * 360 + clock * (devil ? 128 : 11);
                particle.startColor = tint;
                particle.startLifetime = 4;
                particle.remainingLifetime = 3.98f;
                particle.randomSeed = (uint)(i + 11);
            }
            weather.SetParticles(ribbon, n);
            flurryBudget +=
                dt
                * quality
                * fade
                * (
                    devil ? 86
                    : snow ? 470
                    : 95
                );
            while (flurryBudget >= 1)
            {
                flurryBudget--;
                if (devil)
                {
                    float a = r.R(0, PI * 2);
                    var radial = row.fwd * Cos(a) + row.side * Sin(a);
                    Emit(
                        chips,
                        origin + radial * r.R(.27f, 1.26f),
                        Vector3.Cross(radial, Vector3.up) * r.R(3.1f, 6f) + Vector3.up * r.R(4, 8),
                        Hex(0xeaa15c),
                        r.R(.025f, .116f),
                        r.R(.35f, .86f)
                    );
                }
                else
                {
                    var offset = row.fwd * r.R(-17, 18) - wind * r.R(5, 11);
                    var pos = origin + offset + Vector3.up * r.R(.46f, snow ? 7 : 2.1f);
                    var fall = wind * r.R(9, 19) + Vector3.up * r.R(-.25f, 1.6f);
                    if (snow)
                        Emit(flakes, pos, fall, Hex(0xe8f7ff), r.R(.045f, .21f), r.R(.78f, 1.53f));
                    else
                        Emit(chips, pos, fall + Vector3.up * 3, Hex(0xbb9a47), r.R(.035f, .128f), r.R(.48f, .9f));
                }
            }
        }

        public void Land(Vector3 p, bool tree, Vector3 direction, float energy)
        {
            Color tint = tree ? Hex(0xe4b775) : Hex(0xdac6a7);
            tint.a = .76f * Min(1, energy + .26f);
            int count = CeilToInt((tree ? 26 : 13) * energy);
            for (int i = 0; i < count; i++)
            {
                var at = p + direction * r.R(tree ? -2.05f : -.21f, tree ? 2.45f : .37f) + Vector3.up * .067f;
                var v = new Vector3(r.R(-2.2f, 2.2f), r.R(.7f, 3.8f), r.R(-2.44f, 2.44f));
                v += direction * r.R(.74f, tree ? 1.8f : 4.25f);
                Emit(dust, at, v * energy, tint, r.R(1.34f, 3.24f) * Sqrt(energy), r.R(.61f, .80f));
                Emit(
                    chips,
                    at,
                    v * (energy * 1.52f),
                    tree ? Hex(0x728442) : Hex(0x776a5d),
                    r.R(.048f, .133f),
                    .71f
                );
            }
        }
    }
}
