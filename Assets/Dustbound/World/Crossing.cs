using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Itinerary;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One static truss in the sector's existing draw and collider pools.
    public sealed partial class Sector
    {
        bool crossing;
        float waterline;
        const int Abutment = 8,
            Opposite = Steps - Abutment;

        float RiverBed(int s, float width, float surface)
        {
            if (width < 1.37f || !crossing)
                return surface;
            float t = (s - number * Length) * .5f;
            float amount =
                SmoothStep(0, 1, (Min(t, Steps - t) - .5f) / 7.5f) * SmoothStep(1, 0, (width - 42) / 35);
            return Lerp(surface, waterline - 2, amount);
        }

        void Bridge(Shapes b)
        {
            var up = Vector3.up;
            var steel = Hex(0xb53824);
            var shadow = Hex(0x743124);
            var stripe = Hex(0xe4cc85);
            var truss = plan.Pick(number, 771) > .69f ? Hex(0x267d80) : steel;
            var river = plan.Region(rows[24].s);
            var rng = new Dice(unchecked(plan.seed + number * 727));
            for (int side = 0; side < 2; side++)
            {
                int sign = side == 0 ? -1 : 1;
                Vector3 Foot(int i) => Land(side, i, .79f);
                Vector3 Top(int i) => Foot(i) + up * (i == Abutment || i == Opposite ? 3.92f : 4.71f);
                void Beam(Vector3 p, Vector3 q, float w, float y, Color colour)
                {
                    b.Box(
                        (p + q) * .5f,
                        new Vector3(w, y, (q - p).magnitude + .029f),
                        colour,
                        Quaternion.LookRotation(q - p, up)
                    );
                }
                for (int i = Abutment; i < Opposite; i++)
                {
                    var a = Foot(i);
                    var z = Foot(i + 1);
                    Beam(a, z, .43f, .28f, Hex(0x939694));
                    Beam(a + up * .68f, z + up * .68f, .21f, .31f, cream);
                    Beam(
                        a + up * .68f - rows[i].side * (.04f * sign),
                        z + up * .68f - rows[i].side * (.04f * sign),
                        .18f,
                        .064f,
                        shadow
                    );
                    Beam(a + up * 1.04f, z + up * 1.04f, .134f, .112f, truss);
                    var mid = (a + z) * .5f;
                    var q = Quaternion.LookRotation(z - a, up);
                    Block(mid + up * .53f, new Vector3(.38f, 1.42f, 2.1f), q);
                    if (i % 4 == 0)
                    {
                        var v = Top(i);
                        var w = Top(i + 4);
                        var f = Foot(i + 4);
                        Beam(v, w, .29f, .29f, truss);
                        Beam(v + up * .126f, w + up * .126f, .347f, .071f, truss * 1.22f);
                        if (i % 8 == 0)
                            Beam(a, w, .167f, .21f, truss);
                        else
                            Beam(v, f, .167f, .21f, truss);
                        Beam(a - up * .25f, f - up * .25f, .31f, .53f, shadow);
                    }
                }
                for (int i = Abutment; i <= Opposite; i += 4)
                {
                    var p = Foot(i);
                    var cap = Top(i);
                    var q = Quaternion.LookRotation(rows[i].fwd);
                    b.Box((p + cap) * .5f, new Vector3(.225f, cap.y - p.y, .274f), truss, q);
                    b.Box(cap, new Vector3(.309f, .51f, .53f), truss * .88f, q);
                    b.Box(p + up * .92f, new Vector3(.33f, 1.87f, .347f), truss, q);
                    if (i % 8 == 0)
                    {
                        var e = Land(1 - side, i, .79f) + up * (cap.y - p.y);
                        var knee = Vector3.Lerp(cap, e, .18f);
                        Beam(p + up * 2.88f, knee, .152f, .171f, truss);
                        if (side == 0)
                        {
                            b.finish = 9;
                            Beam(cap, e, .32f, .298f, truss);
                            Beam(cap - up * .134f, e - up * .134f, .37f, .067f, truss * .77f);
                            b.finish = 0;
                        }
                    }
                    if (i == Abutment || i == Opposite)
                    {
                        b.Box(p + up * 1.23f, new Vector3(.42f, 1.51f, .408f), InkBlue, q);
                        for (int k = 0; k < 4; k++)
                            b.Box(
                                p + up * (.71f + k * .33f) - rows[i].fwd * .21f,
                                new Vector3(.416f, .149f, .057f),
                                stripe,
                                q * Quaternion.Euler(0, 0, -sign * 20)
                            );
                    }
                }
            }
            // Flat colour bands sit over the recessed bed. At freezing altitude
            // the water goes pale and reflects the sky like a sheet of ice.
            var tone = Hex(
                river == Biome.Snow ? 0xb7dfe9
                : river == Biome.Desert ? 0x40969b
                : 0x449fa6
            );
            Vector3 Water(int side, int n)
            {
                var p = Land(side, n, 63);
                p.y = waterline;
                return p;
            }
            for (int i = 1; i < Steps - 1; i++)
            {
                var a = Water(0, i);
                var z = Water(1, i);
                b.Quad(a, Water(0, i + 1), Water(1, i + 1), z, tone * rng.R(.944f, 1.066f));
                for (int j = 0; j < 5; j++)
                {
                    var start = Vector3.Lerp(a, z, rng.Next()) + up * .02f;
                    var end = start + Vector3.right * rng.R(1, 7);
                    b.Quad(
                        start,
                        end,
                        end + Vector3.forward * .14f,
                        start + Vector3.forward * .091f,
                        Color.Lerp(tone, cream, rng.R(.09f, .47f))
                    );
                }
            }
        }
    }
}
