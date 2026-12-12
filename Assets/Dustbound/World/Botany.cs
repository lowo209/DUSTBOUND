using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Silhouettes are assembled in tile buffers, with no behaviours or renderers per plant.
    public static class Botany
    {
        // Build irregular branch skirts out of interleaving fans. The silhouette has
        // individual downward tips near the road and two simple tiers on the skyline.
        public static void Fir(Shapes b, Vector3 p, float h, Color c, bool snow, ref Dice r, bool far = false)
        {
            var top = new Vector3(r.R(-.047f, .047f), 1, r.R(-.047f, .047f)) * h;
            b.Tube(p - Vector3.up * .39f, p + top * .70f, h * .024f, h * .012f, Hex(0x563e31), far ? 3 : 5, false);
            int lobes = far ? 3 : r.N(2) + 4;
            float width = r.R(.148f, .234f),
                ankle = r.R(.136f, .282f);
            float a = r.R(0, 6);
            for (int j = 0; j < lobes; j++)
            {
                float t = j / (float)lobes;
                float y = ankle + t * (.92f - ankle);
                Vector3 peak = p + top * (j == lobes - 1 ? 1 : y + (.388f - t * .094f));
                float sz = h * width * Pow(1 - .8f * t, 1.18f);
                int verts = far ? 6 : 14;
                Color leaf = Color.Lerp(c * .81f, c * 1.27f, t);
                Vector3 first = default,
                    last = default,
                    firstCap = default,
                    oldCap = default;
                for (int i = 0; i <= verts; i++)
                {
                    float angle = a + (i + r.R(-.15f, .15f)) * 2 * PI / verts;
                    bool tip = (i & 1) == 0;
                    var outwards = new Vector3(Cos(angle), 0, Sin(angle));
                    Vector3 branch =
                        p
                        + top * (y + r.R(-.025f, .021f) + (tip ? -.022f : .029f) * (1 - .47f * t))
                        + outwards * (sz * r.R(.88f, 1.14f) * (tip ? 1.06f : .78f));
                    var cap = Vector3.Lerp(branch, peak, r.R(.09f, .20f));
                    if (i == verts)
                    {
                        branch = first;
                        cap = firstCap;
                    }
                    if (i == 0)
                    {
                        first = branch;
                        firstCap = cap;
                    }
                    else
                    {
                        if (snow)
                        {
                            b.Quad(last, oldCap, cap, branch, leaf);
                            b.Tri(oldCap, peak, cap, Color.Lerp(Hex(0xc8dae3), Hex(0xfafdfb), .34f + .66f * t));
                        }
                        else
                            b.Tri(last, peak, branch, leaf * r.R(.95f, 1.066f));
                        if (!far)
                            b.Tri(branch, p + top * (y + .047f), last, c * .61f);
                    }
                    last = branch;
                    oldCap = cap;
                }
                a += .68f;
            }
        }

        // Two irregular rings with offset vertices give trees and scrub a rounded crown.
        public static void Crown(Shapes b, Vector3 p, Vector3 size, Color c, ref Dice r, int sides = 7)
        {
            var up = Vector3.up * size.y;
            var high = p + up + new Vector3(size.x * r.R(-.29f, .27f), 0, size.z * r.R(-.27f, .32f));
            var low = p - up * .91f;
            Vector3 a0 = default,
                b0 = default,
                a = default,
                v = default;
            float phase = r.R(-3, 3);
            Color tip = Color.Lerp(c, Hex(0xffdb71), .093f) * 1.046f;
            for (int i = 0; i <= sides; i++)
            {
                float angle = (phase + i) * 2 * PI / sides;
                var bot =
                    p
                    + new Vector3(Cos(angle) * size.x, size.y * r.R(-.55f, -.062f), Sin(angle) * size.z)
                        * r.R(.82f, 1.1f);
                angle += PI / sides;
                var upper =
                    p
                    + new Vector3(Cos(angle) * size.x, size.y * r.R(.43f, .85f), Sin(angle) * size.z)
                        * r.R(.71f, .97f);
                if (i == 0)
                {
                    a0 = bot;
                    b0 = upper;
                }
                else
                {
                    if (i == sides)
                    {
                        bot = a0;
                        upper = b0;
                    }
                    b.Tri(a, bot, low, c * .74f);
                    b.Tri(a, v, bot, c * r.R(.84f, 1.01f));
                    b.Tri(v, upper, bot, c * r.R(.95f, 1.07f));
                    b.Tri(v, high, upper, tip * r.R(.97f, 1.039f));
                }
                a = bot;
                v = upper;
            }
        }

        public static void Deciduous(Shapes b, Vector3 p, float h, Color c, ref Dice r, bool far = false)
        {
            Color wood = Hex(0x644539);
            var u = Vector3.up * h;
            var fork = p + u * .36f;
            b.Tube(p - Vector3.up * .41f, fork, h * .037f, h * .023f, wood, 5, false);
            float phase = r.R(0, 2 * PI);
            int branches = far ? 3 : 5;
            for (int i = 0; i < branches; i++)
            {
                float a = i * 2.35f + phase;
                var dir = new Vector3(Cos(a), 0, Sin(a));
                var t =
                    p + u * (i == 0 ? .774f : r.R(.506f, .70f)) + dir * h * (i == 0 ? .024f : r.R(.12f, .231f));
                var joint = Vector3.Lerp(fork, t, .61f) + dir * h * .033f;
                b.Tube(fork, joint, h * .019f, h * .012f, wood, 4, false);
                b.Tube(joint, t, h * .013f, h * .006f, wood, 4, false);
                var sz = new Vector3(.21f, .206f, .213f) * h * r.R(.83f, 1.18f) * (i == 0 ? 1.23f : 1);
                Crown(b, t, sz, c * r.R(.89f, 1.09f), ref r, far ? 5 : 7);
            }
        }

        // Eroded slabs with broken upper faces. Only the near rocks get a second outcrop.
        public static void Stone(Shapes b, Vector3 p, Vector3 size, Color c, bool snow, bool sandstone, ref Dice r)
        {
            const int sides = 7;
            var peak = p + Vector3.up * size.y;
            Vector3 a0 = default,
                b0 = default,
                a = default,
                v = default;
            float phase = r.R(-PI, PI);
            float tilt = r.R(-.33f, .33f);
            Vector3 lean = new Vector3(r.R(-.3f, .33f) * size.x, 0, r.R(-.26f, .26f) * size.z);
            for (int i = 0; i <= sides; i++)
            {
                float angle = phase + (i + r.R(-.19f, .19f)) * 2 * PI / sides;
                var dir = new Vector3(Cos(angle) * size.x, 0, Sin(angle) * size.z);
                var bottom = p + dir * r.R(.85f, 1.21f) - Vector3.up * (size.y * .77f + .21f);
                var upper =
                    p
                    + dir * (sandstone ? r.R(.54f, .79f) : r.R(.28f, .82f))
                    + lean
                    + Vector3.up * size.y * (r.R(.49f, .95f) + Sin(angle) * tilt);
                if (i == 0)
                {
                    a0 = bottom;
                    b0 = upper;
                }
                else
                {
                    if (i == sides)
                    {
                        bottom = a0;
                        upper = b0;
                    }
                    var shade = c * r.R(.79f, 1.14f);
                    if (sandstone)
                    {
                        var m0 = Vector3.Lerp(a, v, .7f);
                        var m1 = Vector3.Lerp(bottom, upper, .7f);
                        b.Quad(a, m0, m1, bottom, shade * .82f);
                        b.Quad(m0, v, upper, m1, shade);
                    }
                    else
                    {
                        b.Tri(a, v, bottom, shade * .78f);
                        b.Tri(v, upper, bottom, shade);
                    }
                    b.Tri(
                        v,
                        peak + lean,
                        upper,
                        snow ? Hex(0xf4f8ff) : Color.Lerp(c, Hex(0xffcc89), sandstone ? .37f : .13f)
                    );
                }
                a = bottom;
                v = upper;
            }
        }

        static readonly float[] Layers = { -.74f, .06f, .26f, .30f, .45f, .68f, .71f, .88f, .92f, 1f };
        static readonly float[] Erosion = { 1.42f, 1.31f, .96f, .78f, .77f, .67f, .58f, .56f, .62f, .60f };
        static readonly Color[] Sediment =
        {
            Hex(0xa8593f),
            Hex(0xc17044),
            Hex(0xd78854),
            Hex(0xb0643e),
            Hex(0xb96a46),
            Hex(0xe9a56d),
            Hex(0xac573b),
            Hex(0x9c4a34),
            Hex(0xc57549),
        };

        // A flat capstone over bands of eroded sandstone. A separate seed keeps the
        // same trackside shrubs and collision layout when the skyline is tuned.
        public static void Butte(Shapes b, Vector3 p, float height, float width, ref Dice r)
        {
            const int count = 9;
            float phase = r.R(-1, 1);
            float tilt = r.R(-.06f, .06f);
            var tiltDir = new Vector3(r.R(-.31f, .31f), 0, r.R(-.14f, .14f));
            var top = p + (Vector3.up * height + tiltDir * width);
            Vector3 first = default,
                prev = default;
            Vector3 Ring(int k, Vector3 ray)
            {
                float y = Layers[k];
                Vector3 edge = ray * Erosion[k];
                return p + edge + Vector3.up * (y * height + tilt * edge.x) + tiltDir * (width * y);
            }
            for (int side = 0; side <= count; side++)
            {
                float angle = phase + (side + r.R(-.17f, .17f)) * 2 * PI / count;
                var ray =
                    side == count
                        ? first
                        : new Vector3(Cos(angle), 0, Sin(angle) * .58f) * width * r.R(.77f, 1.22f);
                if (side == 0)
                    first = ray;
                else
                {
                    float light = r.R(.88f, 1.07f);
                    for (int i = 0; i < Layers.Length - 1; i++)
                        b.Quad(
                            Ring(i, prev),
                            Ring(i + 1, prev),
                            Ring(i + 1, ray),
                            Ring(i, ray),
                            Sediment[i] * light
                        );
                    b.Tri(Ring(Layers.Length - 1, prev), top, Ring(Layers.Length - 1, ray), Hex(0xe79b62));
                }
                prev = ray;
            }
        }

        public static void Cactus(Shapes b, Vector3 p, float h, ref Dice r)
        {
            Color c = Hex(0x588d68) * r.R(.78f, 1.25f);
            b.Tube(p - Vector3.up * .2f, p + Vector3.up * h, h * .063f, h * .051f, c, 7);
            for (int j = -1; j <= 1; j += 2)
            {
                var root = p + Vector3.up * h * r.R(.29f, .48f);
                var joint = root + new Vector3(.18f * j, .03f, 0) * h;
                b.Tube(root, joint, h * .041f, h * .045f, c, 6);
                b.Tube(
                    joint - Vector3.up * h * .04f,
                    joint + Vector3.up * h * r.R(.17f, .36f),
                    h * .045f,
                    h * .04f,
                    c,
                    6
                );
            }
        }

        public static void Hut(Shapes b, Vector3 p, Quaternion q, float scale, Color color)
        {
            Vector3 P(float x, float y, float z) => p + q * (new Vector3(x, y, z) * scale);
            void Box(float x, float y, float z, float w, float h, float l, Color c, float roll = 0) =>
                b.Box(P(x, y, z), new Vector3(w, h, l) * scale, c, q * Quaternion.Euler(0, 0, roll));
            Color wood = Hex(0x673e32),
                roof = Hex(0x41444b);
            Box(0, 1, 0, 5, 4.2f, 7, color);
            Box(0, .15f, 0, 5.08f, 1, 7.1f, wood);
            for (int j = -1; j <= 1; j += 2)
            {
                b.Tri(P(-2.51f, 3.06f, j * 3.5f), P(0, 4.9f, j * 3.5f), P(2.51f, 3.06f, j * 3.5f), color);
                Box(j * 1.54f, 3.88f, 0, 3.94f, .23f, 8.05f, roof, -35 * j);
                Box(j * 1.55f, 1.73f, -3.53f, 1.1f, 1.34f, .09f, cream);
                Box(j * 1.55f, 1.73f, -3.6f, .87f, 1.12f, .09f, InkBlue);
                for (int n = -1; n <= 1; n++)
                {
                    Box(j * 2.51f, 1.66f, n * 2.19f, .15f, 1.33f, 1.26f, cream);
                    Box(j * 2.6f, 1.66f, n * 2.19f, .08f, 1.11f, 1.03f, InkBlue);
                }
            }
            Box(-1.3f, 4.42f, 1.5f, .6f, 2, .75f, wood);
            Box(0, 1, -3.54f, 1.26f, 2.4f, .12f, wood);
        }

        public static void Wind(Shapes b, Vector3 p, ref Dice r)
        {
            float h = r.R(18, 26);
            Vector3 hub = p + Vector3.up * h;
            b.Tube(p - Vector3.up * 3, hub, .73f, .47f, cream, 8);
            b.Box(hub, new Vector3(1.7f, 1.5f, 3.7f), cream);
            hub += Vector3.back * 2;
            int first = b.Count;
            float a = r.R(0, PI);
            for (int i = 0; i < 3; i++)
            {
                var dir = new Vector3(Cos(a), Sin(a), 0);
                b.Tri(
                    hub - Vector3.Cross(dir, Vector3.forward) * .42f,
                    hub + dir * 11.6f,
                    hub + dir * 3 + Vector3.Cross(dir, Vector3.forward) * .63f,
                    cream
                );
                a += PI * 2 / 3;
            }
            b.Wind(first, hub, true);
            b.Boulder(hub, new Vector3(.85f, .85f, .67f), signal);
        }
    }
}
