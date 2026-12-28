using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        readonly Rig[] jumpers = new Rig[3];
        readonly Transform[] cloth = new Transform[9];
        Rig pennant;

        void BuildDisplay()
        {
            for (int i = 0; i < jumpers.Length; i++)
            {
                Color c =
                    i == 0 ? Red
                    : i == 1 ? Ocean
                    : Gold;
                b.Box(up * .64f, new(.81f, 1.14f, .63f), c);
                b.Box(up * .77f - forward * .41f, new(.78f, 1.15f, .36f), InkBlue);
                b.Boulder(up * 1.52f, new(.39f, .39f, .39f), cream);
                b.Box(up * 1.51f + forward * .31f, new(.53f, .21f, .19f), Glass);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tube(new(.18f * s, .1f, 0), new(.39f * s, -.69f, .31f), .19f, .104f, Carbon, 5);
                    b.Tube(new(.32f * s, 1.09f, 0), new(.72f * s, 1.65f, .14f), .145f, .12f, c, 5);
                }
                var rig = jumpers[i] = Actor("Display parachutist", false);
                Vector3 Dome(int i, int h)
                {
                    float a = PI * i / 10,
                        t = h * PI / 6;
                    return new Vector3(
                        Cos(a) * Sin(t) * 5.82f,
                        5.63f + 3.46f * Cos(t) - .48f * Cos(a * 10),
                        Sin(a) * Sin(t) * 5.82f
                    );
                }
                for (int seam = 0; seam < 20; seam++)
                {
                    for (int cap = 0; cap < 3; cap++)
                    {
                        Color panel = seam % 4 < 2 ? c : cream;
                        b.Quad(
                            Dome(seam, cap),
                            Dome(seam + 1, cap),
                            Dome(seam + 1, cap + 1),
                            Dome(seam, cap + 1),
                            (cap == 2 && seam % 2 == 0 ? Gold : panel) * (cap == 0 ? .93f : 1)
                        );
                    }
                    if (seam % 2 == 0)
                        b.Tube(Vector3.zero, Dome(seam, 3), .038f, .019f, InkBlue, 3, false);
                }
                rig.spin = Part("Opening silk", rig.body, false);
                rig.spin.localPosition = up * 1.18f;
            }

            // A hinged strip trails the plane. Each prebuilt panel ends
            // exactly at the start of its neighbour, including in turns.
            pennant = Actor("Tow banner", false);
            b.Tube(Vector3.zero, forward, .044f, .044f, Carbon, 4, false);
            cloth[0] = Part("Tether", pennant.body, false);
            for (int i = 1; i < cloth.Length; i++)
            {
                Color c =
                    i is 1 or 8 ? Gold
                    : i % 2 == 0 ? Red
                    : InkBlue;
                b.Box(forward * .5f, new(.089f, 4.24f, 1.009f), c);
                if (i == 1 || i == 8)
                    b.Box(forward * .5f, new(.11f, 4.26f, .29f), cream);
                else
                    for (int d = -1; d <= 1; d += 2)
                        b.Quad(
                            new(.056f, 0, .146f),
                            new(.056f, 1.55f * d, .59f),
                            new(.056f, 1.55f * d, .89f),
                            new(.056f, 0, .44f),
                            cream
                        );
                cloth[i] = Part("Flag panel", pennant.body, false);
            }
        }

        void Tow(Rig plane, int at, in AirPath path, float t, Vector3 start)
        {
            pennant.Pose(start, Quaternion.identity);
            Vector3 from = start;
            for (int i = 0; i < cloth.Length; i++)
            {
                float sample = t - .5f - i * .11f;
                Vector3 end = path.Position(sample),
                    v = path.Speed(sample);
                ClearTerrain(plane, at, path, sample, .2f, 7.25f, 19, ref end, ref v);
                end += right * (.65f * Sin(t * 6 - i * .88f)) + up * (.71f * Sin(t * 4 - i * .64f) - 2.5f);
                var dir = end - from;
                cloth[i].SetLocalPositionAndRotation(from - start, Quaternion.LookRotation(dir));
                cloth[i].localScale = new(1, 1, dir.magnitude);
                from = end;
            }
        }

        void JumpTeam(Knot row, float t, int sign)
        {
            for (int i = 0; i < (detail == 0 ? 2 : 3); i++)
            {
                float age = t - .56f * i;
                var rig = jumpers[i];
                var path = new AirPath(
                    row.p + row.fwd * (23 * i) + up * (14.3f + i * 2.6f),
                    row.side * (8 * sign) - row.fwd * 2.4f - up * 3.47f,
                    .24f
                );
                var p = path.Position(age);
                var v = path.Speed(age);
                ClearTerrain(rig, row.s, path, age, .39f, 6, 9, ref p, ref v);
                // Open in two stages. The lines take the load before the
                // skirt fills. Air resistance takes out the freefall speed.
                float early = Max(0, -age - .81f);
                p += up * (8.7f * early * early);
                float deploy = SmoothStep(0, 1, InverseLerp(-2.01f, -.89f, age));
                float line = SmoothStep(0, 1, InverseLerp(-2.54f, -1.62f, age));
                var q = Quaternion.Euler(12 + 4 * Sin(2.16f * age + i), sign * 110, 9 * Cos(2.6f * age));
                rig.Pose(p, q);
                rig.spin.localScale = new(.05f + .95f * deploy, .19f + .81f * line, .05f + .95f * deploy);
            }
        }

        void Formation(Knot row, float t, int sign)
        {
            var flight = new AirPath(row.p + up * 17.64f, row.side * (sign * 9.38f) - row.fwd * 8.15f, 1.12f);
            var position = flight.Position(t);
            var v = flight.Speed(t);
            ClearTerrain(birds[0], row.s, flight, t, .38f, 19, 16, ref position, ref v);
            var q = Quaternion.LookRotation(v);
            for (int i = 0; i < (detail == 0 ? 5 : birds.Length); i++)
            {
                var bird = birds[i];
                int lane = (i + 1) / 2;
                float phase = 1.44f * i + t * (6.55f + .17f * i);
                float flap = 9 + 35 * Sin(phase) * Clamp01(.72f + .47f * Sin(t * 2 + i));
                Vector3 off = new(
                    (i % 2 == 0 ? 1 : -1) * lane * 4.68f,
                    .41f * lane + .46f * Sin(phase),
                    -lane * 4.1f
                );
                bird.body.localScale = Vector3.one * 1.34f;
                bird.Pose(position + q * off, q * Quaternion.AngleAxis(7 * Cos(phase * .31f), forward));
                bird.spin.localRotation = Quaternion.AngleAxis(-flap, forward);
                bird.tail.localRotation = Quaternion.AngleAxis(flap, forward);
            }
        }
    }
}
