using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Pooled billboards and a bounded strip buffer. No instances are spawned per stone or skid.
    public sealed class Spray
    {
        readonly Transform root;
        readonly ParticleSystem dust,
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
        readonly float[] carry = new float[4];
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

        readonly ParticleSystem.Particle[] moving = new ParticleSystem.Particle[1800];

        public void Hit(Vector3 at, Vector3 velocity, Prop prop)
        {
            float strength = Clamp01(velocity.magnitude / 24);
            bool brush = prop == Prop.Shrub || prop == Prop.Cactus;
            bool metal = prop == Prop.Tractor || prop == Prop.Barrel || prop == Prop.Sign;
            Color tint =
                brush ? Hex(0x99b943)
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
            Shift(chips);
            Shift(drops);
            Shift(flakes);
        }

        public void Clear()
        {
            System.Array.Clear(last, 0, 4);
            System.Array.Clear(vertices, 0, vertices.Length);
            tracks.vertices = vertices;
            tracks.bounds = new Bounds(Vector3.zero, Vector3.one * 6500);
            dust.Clear();
            chips.Clear();
            drops.Clear();
            flakes.Clear();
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
            if (!racing)
                return;
            bool changed = false;
            for (int i = 0; i < 4; i++)
            {
                ref var w = ref car.wheels[i];
                if (!w.grounded || car.speed < 1.6f)
                {
                    last[i] = Vector3.zero;
                    continue;
                }
                bool hard = w.surface == Surface.Asphalt;
                bool snow = w.surface == Surface.Snow;
                float slip = Clamp01(w.slip);
                float skate = hard ? InverseLerp(.22f, .79f, slip) : .32f + slip * .68f;
                float speed = Min(1, car.speed / 16);
                float factor = skate * speed;
                float grit =
                    w.surface == Surface.Sand ? 1.55f
                    : w.surface == Surface.Mud ? .64f
                    : 1;
                float spray = Max(factor, g.lightRig.wet * speed * .51f);
                carry[i] += Min(dt, .055f) * spray * quality * (i < 2 ? 24 : 78);
                while (carry[i] >= 1)
                {
                    carry[i]--;
                    Color tint = Color.Lerp(dirt[(int)w.surface], Hex(0xaabaca), g.lightRig.wet * .65f);
                    tint.a = Min(.89f, .45f + slip * .36f);
                    var pos = w.contact + w.normal * .055f + car.transform.right * r.R(-.1f, .1f);
                    var dir =
                        -car.transform.forward * car.speed * r.R(.013f, .115f)
                        + car.transform.right * r.R(-.8f, .8f);
                    Emit(
                        dust,
                        pos,
                        dir + Vector3.up * r.R(.42f, 1.36f),
                        tint,
                        r.R(.68f, 1.49f) * grit * (1 + slip * .82f),
                        r.R(.56f, 1.26f)
                    );
                    if (!hard && r.Next() < .78f)
                    {
                        var stone = dirt[(int)w.surface] * (snow ? 1 : .54f);
                        stone.a = 1;
                        Emit(
                            chips,
                            pos,
                            dir * 2.6f + Vector3.up * r.R(.78f, 3.8f),
                            stone,
                            r.R(.018f, .068f),
                            .61f
                        );
                    }
                }
                if (factor < .125f)
                {
                    last[i] = Vector3.zero;
                    continue;
                }
                var at = w.contact + w.normal * .022f;
                var edge = Vector3.Cross(w.normal, car.body.linearVelocity.normalized) * .111f;
                if (last[i] != Vector3.zero)
                {
                    float sq = (at - last[i]).sqrMagnitude;
                    if (sq < .085f)
                        continue;
                    if (sq < 10)
                    {
                        Color c = hard ? InkBlue : Color.Lerp(InkBlue, dirt[(int)w.surface], .22f);
                        c.a = hard ? factor * .61f : factor * .32f;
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
