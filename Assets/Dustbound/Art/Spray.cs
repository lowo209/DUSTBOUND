using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Pooled billboards and a bounded strip buffer. No instances are spawned per stone or skid.
    public sealed partial class Spray
    {
        readonly Transform root;
        readonly ParticleSystem dust,
            vapor,
            chips,
            drops,
            flakes;
        readonly Material cloud;
        readonly Texture2D shape;
        const int Capacity = 960;
        readonly Mesh tracks;
        readonly Vector3[] vertices = new Vector3[Capacity * 4];
        readonly Color32[] color = new Color32[Capacity * 4];
        readonly Vector3[] last = new Vector3[4],
            edges = new Vector3[4];
        readonly float[] carry = new float[4],
            wetTrail = new float[4];
        static readonly Color[] dirt =
        {
            Hex(0xcacdd0),
            Hex(0xdcb992),
            Hex(0xbc7c50),
            Hex(0xefbb72),
            Hex(0xa6a54d),
            Hex(0x653d27),
            Hex(0xe4f6ff),
        };
        int cursor;
        float water;
        Dice r = new(93467);

        public Spray(Look style)
        {
            root = new GameObject("Tyre spray & weather").transform;
            cloud = new Material(style.spray);
            shape = new Texture2D(64, 64, TextureFormat.RGBA32, true);
            var pixels = new Color32[4096];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float len = new Vector2((x - 31.5f) / 31.5f, (y - 31.5f) / 31.5f).magnitude;
                float a = SmoothStep(1, 0, Clamp01(len + (.5f - PerlinNoise(x * .086f, y * .086f)) * .34f));
                pixels[y * 64 + x] = new Color(1, 1, 1, a);
            }
            shape.SetPixels32(pixels);
            shape.Apply(true, true);
            cloud.mainTexture = shape;
            dust = Particles("Powder", cloud, 400, 0, true);
            vapor = Particles("Airshow ribbons", cloud, 256, 0, true);
            flecks = Particles("Loose leaves and droplets", style.spray, ribbon.Length, 0, false);
            weather = Particles("Drifting banks", cloud, ribbon.Length, 0, false);
            steam = Particles("Radiator", cloud, 32, 0, true);
            chips = Particles("Chips", style.spray, 360, 1.3f, false);
            drops = Particles("Rain", style.spray, 1600, .34f, false);
            var rain = drops.GetComponent<ParticleSystemRenderer>();
            rain.renderMode = ParticleSystemRenderMode.Stretch;
            rain.velocityScale = .029f;
            rain.lengthScale = 1.4f;
            flakes = Particles("Flurries", cloud, 1800, .13f, false);
            var go = new GameObject("Rubber & ruts");
            go.transform.SetParent(root, false);
            tracks = new Mesh { name = "Wheel history" };
            tracks.MarkDynamic();
            tracks.vertices = vertices;
            tracks.colors32 = color;
            var ids = new int[Capacity * 6];
            for (int i = 0; i < Capacity; i++)
            {
                int j = i * 6,
                    k = i * 4;
                ids[j] = k;
                ids[j + 1] = k + 1;
                ids[j + 2] = k + 2;
                ids[j + 3] = k;
                ids[j + 4] = k + 2;
                ids[j + 5] = k + 3;
            }
            tracks.triangles = ids;
            tracks.bounds = new Bounds(Vector3.zero, Vector3.one * 6500);
            go.AddComponent<MeshFilter>().sharedMesh = tracks;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = style.spray;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        ParticleSystem Particles(string name, Material mat, int limit, float gravity, bool grow)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root, false);
            var ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var e = ps.emission;
            e.enabled = false;
            var s = ps.shape;
            s.enabled = false;
            var m = ps.main;
            m.maxParticles = limit;
            m.loop = true;
            m.playOnAwake = false;
            m.startSpeed = 0;
            m.gravityModifier = gravity;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var ren = ps.GetComponent<ParticleSystemRenderer>();
            ren.sharedMaterial = mat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ren.maxParticleSize = .63f;
            if (grow)
            {
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(
                    1,
                    new AnimationCurve(new Keyframe(0, .15f), new Keyframe(.42f, .76f), new Keyframe(1, 1.28f))
                );
            }
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.72f, .41f), new GradientAlphaKey(0, 1) }
            );
            fade.color = grad;
            ps.Play();
            return ps;
        }

        void Emit(ParticleSystem sys, Vector3 p, Vector3 v, Color c, float sz, float time)
        {
            var e = new ParticleSystem.EmitParams
            {
                position = p,
                velocity = v,
                startColor = c,
                startSize = sz,
                startLifetime = time,
                rotation = r.R(-162, 162),
            };
            sys.Emit(e, 1);
        }

        // Budget by elapsed time, spreading samples along the flight path
        // even at low frame rates. No history needs rebasing at tile shifts.
        readonly float[] trailTime = new float[3];

        public void Ribbon(int i, Vector3 p, Vector3 v, Color c, int detail, float dt)
        {
            float period = detail == 2 ? .022f : .039f;
            trailTime[i] += Min(dt, .065f);
            c.a = detail == 2 ? .47f : .6f;
            while (trailTime[i] >= period)
            {
                trailTime[i] -= period;
                Emit(vapor, p - v * trailTime[i], new Vector3(.26f, .8f, -.39f), c, 5.44f, 1.77f);
            }
        }

        readonly ParticleSystem.Particle[] moving = new ParticleSystem.Particle[1800];

        public void Hit(Vector3 at, Vector3 velocity, Prop prop)
        {
            float strength = Clamp01(velocity.magnitude / 24);
            bool brush = prop is Prop.Shrub or Prop.Cactus or Prop.Brush or Prop.Gourd or Prop.Pennant;
            bool metal = prop == Prop.Tractor || prop == Prop.Barrel || prop == Prop.Sign;
            Color tint =
                prop == Prop.Gourd ? Hex(0xe98021)
                : prop == Prop.SnowBlock ? cream
                : prop == Prop.Brush ? Hex(0xd1a054)
                : prop == Prop.Pennant ? signal
                : brush ? Hex(0x99b943)
                : metal ? Hex(0xffb52b)
                : prop == Prop.Stone || prop == Prop.Scree ? Hex(0x837362)
                : Hex(0xd19a56);
            int count = RoundToInt(4 + strength * (metal ? 17 : 10));
            for (int i = 0; i < count; i++)
            {
                var speed = velocity * r.R(.05f, .28f) + new Vector3(r.R(-3, 3), r.R(.5f, 5.2f), r.R(-3, 3));
                Emit(
                    chips,
                    at,
                    speed,
                    i % 3 == 0 && metal ? Hex(0xffedb5) : tint,
                    r.R(.027f, brush ? .133f : .073f),
                    r.R(.27f, .76f)
                );
            }
            tint = brush ? Hex(0xafb767) : Hex(0xbca987);
            tint.a = .43f;
            for (int i = 0; i < 3; i++)
                Emit(dust, at, velocity * .06f + Vector3.up * r.R(.4f, 1.3f), tint, r.R(.57f, 1.1f), .68f);
        }

        public void ShiftOrigin(Vector3 delta)
        {
            for (int i = 0; i < 4; i++)
                if (last[i] != Vector3.zero)
                    last[i] += delta;
            for (int j = 0; j < vertices.Length; j++)
                vertices[j] += delta;
            tracks.vertices = vertices;
            tracks.bounds = new Bounds(Vector3.zero, Vector3.one * 6500);
            void Shift(ParticleSystem ps)
            {
                int n = ps.GetParticles(moving);
                for (int i = 0; i < n; i++)
                    moving[i].position += delta;
                ps.SetParticles(moving, n);
            }
            Shift(dust);
            Shift(vapor);
            Shift(chips);
            Shift(drops);
            Shift(flakes);
            Shift(steam);
            Shift(weather);
            Shift(flecks);
        }

        public void Clear()
        {
            System.Array.Clear(last, 0, 4);
            System.Array.Clear(vertices, 0, vertices.Length);
            tracks.vertices = vertices;
            tracks.bounds = new Bounds(Vector3.zero, Vector3.one * 6500);
            dust.Clear();
            vapor.Clear();
            System.Array.Clear(trailTime, 0, trailTime.Length);
            chips.Clear();
            drops.Clear();
            flakes.Clear();
            weather.Clear();
            ClearFlecks();
            ClearSteam();
            windy = false;
            flurryBudget = water = 0;
            System.Array.Clear(wetTrail, 0, 4);
            System.Array.Clear(carry, 0, 4);
        }

        readonly float[] trail = new float[8];

        // Nearby wheels feed a bounded share of the same pool. Keep dust
        // translucent and low over the road so the next braking point stays visible.
        void Field(RaceHeat race, float dt, float quality)
        {
            for (int i = 0; i < race.Count; i++)
            {
                var who = race.grid[i];
                if (who.local || !who.Racing)
                    continue;
                var car = who.car;
                if (
                    car.speed < 6
                    || car.planted < 1
                    || (car.transform.position - race.Subject.car.transform.position).sqrMagnitude > 95 * 95
                )
                    continue;
                var surface = race.track.Material(who.Distance, who.line);
                float rate = surface == Surface.Asphalt ? InverseLerp(13, 38, Abs(car.angle)) * .46f : .81f;
                trail[i] += rate * dt * quality * 24;
                while (trail[i] >= 1)
                {
                    trail[i]--;
                    int side = r.N(2) == 0 ? 1 : -1;
                    var anchor = car.transform.TransformPoint(
                        new Vector3(side * car.spec.track * .5f, .116f, -car.spec.wheelbase * .51f)
                    );
                    var tint = dirt[(int)surface];
                    tint.a = .27f;
                    Emit(
                        dust,
                        anchor,
                        car.transform.right * (side * .76f) + Vector3.up * r.R(.41f, 1.14f),
                        tint,
                        r.R(.46f, 1.21f),
                        r.R(.44f, .83f)
                    );
                }
            }
        }

        public void Step(DustGame g, float dt)
        {
            var car = g.car;
            bool racing = g.page == Page.Race;
            float quality = g.prefs.quality == 0 ? .48f : 1;
            if (!g.InBay && (!g.InRun || racing))
            {
                bool snow = g.lightRig.flurry > .02f;
                float factor =
                    snow ? g.lightRig.flurry
                    : g.plan.weather == Weather.Mist ? 0
                    : g.lightRig.wet;
                var eye = g.rig.camera.transform;
                water += Min(dt, .05f) * quality * factor * (snow ? 720 : 1500);
                while (water >= 1)
                {
                    water--;
                    var pos =
                        eye.position
                        + eye.right * r.R(-14, 14)
                        + eye.forward * r.R(1, 27)
                        + Vector3.up * r.R(1, 12);
                    if (snow)
                        Emit(
                            flakes,
                            pos,
                            new Vector3(r.R(-1, 1), r.R(-4, -2), .55f),
                            new Color(.97f, .99f, 1, .95f),
                            r.R(.043f, .156f),
                            2.3f
                        );
                    else
                        Emit(
                            drops,
                            pos,
                            new Vector3(1, -22, -1.7f),
                            new Color(.73f, .85f, .95f, .38f),
                            .021f,
                            .72f
                        );
                }
            }
            if (!racing || dt <= 0)
                return;
            dt = Min(dt, .055f);
            if (g.race != null)
                Field(g.race, dt, quality);
            if (g.race != null && g.race.me.Finished)
                return;
            Air(g, dt, quality);
            Engine(car, dt, quality);
            bool changed = false;
            for (int i = 0; i < 4; i++)
            {
                ref var w = ref car.wheels[i];
                if (!w.grounded || car.speed < 1.6f)
                {
                    last[i] = Vector3.zero;
                    continue;
                }
                var layer = w.patch.Layer();
                float ford =
                    layer == ContactLayer.Water ? w.coverage
                    : layer == ContactLayer.Slush ? w.coverage * .48f
                    : 0;
                bool ice = layer == ContactLayer.Ice && w.coverage > .36f;
                bool sand = layer is ContactLayer.Sand or ContactLayer.Ripples && w.coverage > .25f;
                bool mud =
                    (layer == ContactLayer.Mud && w.coverage > .25f)
                    || w.surface == Surface.Mud
                    || (g.lightRig.wet > .49f && w.surface is Surface.Dirt or Surface.Grass);
                bool gravel = layer == ContactLayer.Scree && w.coverage > .38f;
                bool snow =
                    (w.surface == Surface.Snow && !ice)
                    || (
                        layer is ContactLayer.Powder or ContactLayer.Slush or ContactLayer.Salt
                        && w.coverage > .25f
                    );
                bool hard = w.surface == Surface.Asphalt && !gravel && !snow && !mud && !sand;
                var surface =
                    sand ? Surface.Sand
                    : snow ? Surface.Snow
                    : mud ? Surface.Mud
                    : gravel ? Surface.Gravel
                    : w.surface;
                float slip = Clamp01(w.slip);
                float skate = hard || ice ? InverseLerp(.22f, .79f, slip) : .32f + slip * .68f;
                float speed = Min(1, car.speed / 16);
                float factor = skate * speed;
                float grit =
                    surface == Surface.Sand ? 1.39f
                    : mud ? .52f
                    : snow ? 1.21f
                    : 1;
                float spray = Max(factor, g.lightRig.wet * speed * .51f);
                if (ford > 0)
                    wetTrail[i] = Max(wetTrail[i], ford);
                else
                    wetTrail[i] = MoveTowards(wetTrail[i], 0, dt * .81f);
                spray = Max(spray, (ford * 1.36f + wetTrail[i] * .32f) * speed);
                carry[i] += dt * spray * quality * (i < 2 ? (ford > 0 ? 49 : 25) : 78);
                while (carry[i] >= 1)
                {
                    carry[i]--;
                    var pos = w.contact + w.normal * .055f + car.transform.right * r.R(-.1f, .1f);
                    var dir =
                        -car.transform.forward * car.speed * r.R(.013f, .115f)
                        + car.transform.right * r.R(-.8f, .8f);
                    var outwards = car.transform.right * (i % 2 == 0 ? -1 : 1);
                    if (ford > .06f)
                    {
                        var v = dir + outwards * r.R(1.7f, 5.4f) * speed + Vector3.up * r.R(2.1f, 6.1f) * speed;
                        float power = .31f + .69f * ford;
                        Color foam = Color.Lerp(Hex(0xa6c8c0), Hex(0xf7fff4), r.Next());
                        foam.a = .47f;
                        Emit(dust, pos, v * .5f, foam, r.R(.68f, 1.42f) * power, .57f);
                        foam.a = .94f;
                        Emit(chips, pos, v * power, foam, r.R(.032f, .13f), .57f);
                        Emit(chips, pos, v * r.R(.45f, 1.02f) * power, foam, r.R(.023f, .108f), .71f);
                        continue;
                    }
                    Color tint = Color.Lerp(
                        dirt[(int)surface],
                        Hex(0xaabaca),
                        g.lightRig.wet * (mud ? .18f : .65f)
                    );
                    tint = Color.Lerp(tint, Hex(0xbcd8d7), wetTrail[i] * .77f);
                    tint.a = Min(.89f, .45f + slip * .36f) * (ice ? .51f : 1);
                    if (mud || snow)
                        dir += outwards * r.R(.43f, 1.72f) * speed;
                    Emit(
                        dust,
                        pos,
                        dir + Vector3.up * r.R(.46f, snow ? 2.36f : 1.36f),
                        tint,
                        r.R(.68f, 1.49f) * grit * (1 + slip * .82f),
                        r.R(.56f, 1.26f)
                    );
                    if (!hard && r.Next() < (snow || mud ? .99f : .78f))
                    {
                        var stone =
                            dirt[(int)surface]
                            * (
                                snow || ice ? 1
                                : mud ? .84f
                                : .54f
                            );
                        stone.a = 1;
                        Emit(
                            chips,
                            pos,
                            dir * 2.6f + Vector3.up * r.R(.78f, mud || snow ? 5.3f : 3.8f),
                            stone,
                            r.R(
                                .018f,
                                mud ? .125f
                                    : snow ? .092f
                                    : .068f
                            ),
                            .61f
                        );
                    }
                }
                // No permanent black marks beneath water. Damp tyres leave a
                // short exit trace. Snow compacts into a blue-grey pair of ruts.
                if (ford > .08f)
                {
                    last[i] = Vector3.zero;
                    continue;
                }
                factor = Max(factor, wetTrail[i] * speed * .75f);
                if (factor < .125f)
                {
                    last[i] = Vector3.zero;
                    continue;
                }
                var at = w.contact + w.normal * .022f;
                var edge =
                    Vector3.Cross(w.normal, car.body.linearVelocity.normalized) * (mud || snow ? .139f : .111f);
                if (last[i] != Vector3.zero)
                {
                    float sq = (at - last[i]).sqrMagnitude;
                    if (sq < .085f)
                        continue;
                    if (sq < 10)
                    {
                        Color c =
                            ice ? Hex(0xe4f6ff)
                            : hard ? InkBlue
                            : snow ? Hex(0x7094a8)
                            : mud ? Hex(0x321f18)
                            : surface == Surface.Sand ? Hex(0x9d542c)
                            : Color.Lerp(InkBlue, dirt[(int)surface], .22f);
                        c.a =
                            factor
                            * (
                                ice ? .53f
                                : hard ? .61f
                                : snow || mud ? .58f
                                : .44f
                            );
                        int k = cursor * 4;
                        vertices[k] = last[i] - edges[i];
                        vertices[k + 1] = at - edge;
                        vertices[k + 2] = at + edge;
                        vertices[k + 3] = last[i] + edges[i];
                        for (int j = 0; j < 4; j++)
                            color[k + j] = c;
                        cursor = (cursor + 1) % Capacity;
                        changed = true;
                    }
                }
                last[i] = at;
                edges[i] = edge;
            }
            if (changed)
            {
                tracks.vertices = vertices;
                tracks.colors32 = color;
                tracks.bounds = new Bounds(Vector3.zero, Vector3.one * 6500);
            }
        }

        public void Release()
        {
            Object.Destroy(shape);
            Object.Destroy(cloud);
            Object.Destroy(tracks);
            if (root)
                Object.Destroy(root.gameObject);
        }
    }
}
