using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Spray
    {
        readonly ParticleSystem flecks;
        bool blowing;
        static readonly Color[] paperTints = { signal, Hex(0xffc241), Hex(0x29b9b7), cream, Hex(0xdf3726) };

        void ClearFlecks()
        {
            if (!blowing)
                return;
            flecks.Clear();
            blowing = false;
        }

        // Re-use the wind buffer. Solid fragments and soft mist are mutually
        // exclusive, so this costs a single bounded particle pass at the site.
        bool LocalWeather(DustGame g, Encounter site, float range, float quality)
        {
            if (!site.Expanded || range > 119 || range < -site.Radius)
                return false;
            var kind = site.kind;
            bool crisp =
                kind
                is Incident.Leaves
                    or Incident.Sprinklers
                    or Incident.Chaff
                    or Incident.Confetti
                    or Incident.Shale;
            if (
                !crisp
                && kind
                    is not (
                        Incident.Springs
                        or Incident.Cloudbank
                        or Incident.Waterfall
                        or Incident.Wadi
                        or Incident.Flares
                        or Incident.Salt
                        or Incident.Washboard
                        or Incident.Slush
                        or Incident.Tumbleweeds
                    )
            )
                return false;
            if (crisp && windy)
            {
                weather.Clear();
                windy = false;
            }
            if (!crisp)
                ClearFlecks();
            float t = g.run.seconds;
            float fade =
                SmoothStep(0, 1, InverseLerp(119, 74, range))
                * SmoothStep(0, 1, InverseLerp(-site.Radius, -5, range));
            int n = quality < 1 ? 84 : ribbon.Length;
            bool triple = kind is Incident.Sprinklers or Incident.Springs or Incident.Confetti or Incident.Flares;
            int arm = kind == Incident.Sprinklers ? 8 : 6;
            var middle = new VergeFrame(g.road.Get(site.at), g.plan, site.side);
            var first = triple ? new VergeFrame(g.road.Get(site.at - arm), g.plan, site.side) : middle;
            var last = triple ? new VergeFrame(g.road.Get(site.at + arm), g.plan, site.side) : middle;
            var rng = new Dice(unchecked(site.at * 569 + g.plan.seed));

            for (int i = 0; i < n; i++)
            {
                ref var flake = ref ribbon[i];
                float phase = rng.Next();
                int index = i % 3;
                var f =
                    index == 0 ? first
                    : index == 1 ? middle
                    : last;
                float u = Repeat(phase + t * rng.R(.24f, .43f), 1);
                Vector3 p;
                Color tint;
                float size;
                float alpha = Sin(PI * u);
                switch (kind)
                {
                    case Incident.Sprinklers:
                    {
                        // Each droplet keeps the nozzle heading at emission.
                        float flight = Repeat(phase + t * .88f, 1);
                        float yaw = (t - flight / .88f) * 2.4f + index * 1.77f;
                        float length = flight * rng.R(6.7f, 8.52f);
                        float azimuth = Sin(yaw) * 1.04f + rng.R(-.06f, .06f);
                        p = f.At(
                            1.52f - Cos(azimuth) * length,
                            1.65f + 4.71f * flight - 6.36f * flight * flight,
                            Sin(azimuth) * length
                        );
                        alpha = .79f;
                        tint = Hex(0xd2faff);
                        size = rng.R(.048f, .124f);
                        break;
                    }
                    case Incident.Flares:
                    {
                        float sway = Sin(t * 2.39f - 4.9f * u + index);
                        p = f.At(
                            1.39f - 6.86f * u * u + u * rng.R(-1.41f, 1.41f),
                            .89f + u * 5.61f,
                            u * (sway * 1.18f + rng.R(-.93f, .93f))
                        );
                        tint = index == 1 ? Hex(0x30c7b1) : Hex(0xff5124);
                        alpha = (1 - u) * .27f;
                        size = .57f + u * 3.54f;
                        break;
                    }
                    case Incident.Confetti:
                    {
                        float age = Repeat(t + index * .63f + phase * .18f, 2.2f);
                        p = f.At(
                            .97f - rng.R(1.14f, 5.63f) * age + .34f * Sin(age * 12),
                            1.38f + rng.R(7.7f, 10.6f) * age - 4.905f * age * age,
                            rng.R(-2.41f, 2.41f) * age
                        );
                        alpha = SmoothStep(0, 1, InverseLerp(2.19f, 1.82f, age));
                        size = rng.R(.058f, .17f);
                        tint = paperTints[rng.N(paperTints.Length)];
                        break;
                    }
                    case Incident.Springs:
                    {
                        var angle = phase * PI * 2;
                        p = f.At(
                            3.43f + Cos(angle) * rng.R(.2f, 2.18f) - 3.4f * u * u,
                            .56f + u * 4.82f,
                            Sin(angle) * rng.R(.41f, 1.88f) + .39f * Sin(t * 1.9f + u * 6)
                        );
                        tint = Hex(0xc8f3f5);
                        alpha *= .129f;
                        size = .77f + u * 2.16f;
                        break;
                    }
                    case Incident.Waterfall:
                    case Incident.Wadi:
                    {
                        bool canyon = kind == Incident.Wadi;
                        float shift = rng.R(-1, 1);
                        float velocity = canyon ? 1 + .31f * Sin(t * 4.3f) : 1;
                        p = f.At(
                            (canyon ? .39f : 1.55f) - u * rng.R(1.1f, 6.31f) * velocity,
                            .05f + rng.R(.24f, 1.98f) * 4 * u * (1 - u),
                            shift * (canyon ? 1.87f : 2.62f) * (1 + u)
                        );
                        tint = canyon ? Hex(0xffd5a5) : Hex(0xe4fdff);
                        alpha *= .131f;
                        size = rng.R(.29f, 1.31f);
                        break;
                    }
                    case Incident.Cloudbank:
                    {
                        float wave = .48f * Sin(3.4f * t + phase * 3.5f);
                        p = f.At(7.6f - 21 * u, .53f + rng.R(0, 4.36f) + wave, rng.R(-12, 12));
                        tint = Hex(0xd4e1f3);
                        size = rng.R(2.13f, 5.76f);
                        alpha *= .156f;
                        break;
                    }
                    case Incident.Leaves:
                    case Incident.Chaff:
                    {
                        bool autumn = kind == Incident.Leaves;
                        float eddy = t * 4.1f + phase * 6.28f;
                        p = f.At(
                            4.6f - u * 12 + Cos(eddy),
                            .16f
                                + (autumn ? 5.7f * (1 - u) * (1 - u) : 0)
                                + (.5f + .5f * Sin(eddy)) * rng.R(.35f, 2.41f),
                            rng.R(-12, 12) + 2.4f * u
                        );
                        tint = autumn ? Color.Lerp(Hex(0xd94e17), Hex(0xfbbc34), phase) : Hex(0xeeba48);
                        size = autumn ? rng.R(.087f, .21f) : rng.R(.043f, .114f);
                        break;
                    }
                    case Incident.Shale:
                    {
                        p = f.At(2.66f - u * 4.32f, .11f + 3.46f * (1 - u * u), rng.R(-6, 6));
                        tint = Color.Lerp(Hex(0x42343a), Hex(0x806d60), phase);
                        size = rng.R(.043f, .098f);
                        break;
                    }
                    default:
                    {
                        bool cold = kind is Incident.Salt or Incident.Slush;
                        p = f.At(
                            4.18f - u * 11,
                            .14f + u * rng.R(.21f, 1.14f) + .18f * Sin(t * 2.3f + u * 5),
                            rng.R(-11, 11)
                        );
                        tint = cold ? Hex(0xf9edda) : Hex(0xe6a765);
                        size = rng.R(.42f, 2.42f);
                        alpha *= kind == Incident.Tumbleweeds ? .11f : .053f;
                        break;
                    }
                }
                tint.a = alpha * fade;
                flake.position = p;
                flake.startSize = size;
                flake.rotation = phase * 360 + t * (crisp ? 154 : 10);
                flake.startColor = tint;
                flake.startLifetime = 4;
                flake.remainingLifetime = 3.98f;
                flake.randomSeed = (uint)(i + 11);
            }
            if (crisp)
            {
                flecks.SetParticles(ribbon, n);
                blowing = true;
            }
            else
            {
                weather.SetParticles(ribbon, n);
                windy = true;
            }
            return true;
        }

        public void Spill(Prop prop, Vector3 at, Vector3 direction)
        {
            bool powder = prop is Prop.SnowBlock or Prop.Sledge;
            bool seed = prop == Prop.Rook;
            var tint =
                powder ? Hex(0xe4f6ff)
                : seed ? Hex(0xf2bc63)
                : prop == Prop.Gourd ? Hex(0xe98138)
                : Hex(0xc8945f);
            int count =
                seed ? 3
                : powder ? 19
                : 8;
            for (int j = 0; j < count; j++)
            {
                var speed =
                    direction * r.R(.18f, 2.4f)
                    + new Vector3(r.R(-1.72f, 1.72f), r.R(1, 4.1f), r.R(-1.66f, 1.66f));
                Emit(chips, at, speed, tint, r.R(.027f, .095f), r.R(.23f, .58f));
            }
            if (seed)
                return;
            tint.a = powder ? .49f : .25f;
            for (int i = 0; i < (powder ? 9 : 2); i++)
            {
                var speed =
                    direction * r.R(.22f, 2.74f)
                    + new Vector3(r.R(-1.46f, 1.46f), r.R(.4f, 1.66f), r.R(-1.06f, 1.06f));
                Emit(dust, at, speed, tint, powder ? r.R(1.37f, 2.31f) : r.R(.7f, 1.34f), powder ? 1.32f : .75f);
            }
        }
    }
}
