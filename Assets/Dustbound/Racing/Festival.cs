using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class CourseArt
    {
        // A small signwriter's alphabet. Rows of pixels become joined quads
        // inside the same arch mesh instead of labels and extra cameras.
        static string Glyph(char c) =>
            c switch
            {
                'A' => "0EH11H1FH11H11H11H11",
                'B' => "1EH11H11H1EH11H11H1E",
                'C' => "0FH10H10H10H10H10H0F",
                'D' => "1EH11H11H11H11H11H1E",
                'E' => "1FH10H10H1EH10H10H1F",
                'F' => "1FH10H10H1EH10H10H10",
                'G' => "0FH10H10H17H11H11H0F",
                'H' => "11H11H11H1FH11H11H11",
                'I' => "0EH04H04H04H04H04H0E",
                'J' => "07H02H02H02H02H12H0C",
                'L' => "10H10H10H10H10H10H1F",
                'M' => "11H1BH15H15H11H11H11",
                'N' => "11H19H19H15H13H13H11",
                'O' => "0EH11H11H11H11H11H0E",
                'P' => "1EH11H11H1EH10H10H10",
                'R' => "1EH11H11H1EH14H12H11",
                'S' => "0FH10H10H0EH01H01H1E",
                'T' => "1FH04H04H04H04H04H04",
                'U' => "11H11H11H11H11H11H0E",
                'V' => "11H11H11H11H11H0AH04",
                _ => "00H00H00H00H00H00H00",
            };

        void Word(string text, Vector3 centre, Quaternion rot, float size, Color colour)
        {
            Vector3 P(float x, float y) => centre + rot * new Vector3((x + .08f * y) * size, y * size, 0);
            b.finish = 8;
            for (int i = 0; i < text.Length; i++)
            {
                string rows = Glyph(text[i]);
                for (int y = 0; y < 7; y++)
                {
                    int bits = System.Convert.ToInt32(rows.Substring(y * 3, 2), 16);
                    int x = 0;
                    while (x < 5)
                    {
                        if ((bits & (16 >> x)) == 0)
                        {
                            x++;
                            continue;
                        }
                        float a = i * 6 - text.Length * 3 + .5f + x;
                        int k = x;
                        do
                        {
                            x++;
                        } while (x < 5 && (bits & (16 >> x)) != 0);
                        float right = a + x - k,
                            top = 3.5f - y;
                        b.Quad(P(a, top), P(right, top), P(right, top - 1.015f), P(a, top - 1.015f), colour);
                    }
                }
            }
            b.finish = 0;
        }

        void Chevron(Knot a, Fork line, float x, Color c)
        {
            var q = road.Facing(a.s, line);
            for (int j = -1; j <= 1; j += 2)
            {
                var p = a.At(x + j * 1.14f) + up * .044f;
                b.Box(p, new(2.84f, .04f, .6f), c, q * Quaternion.Euler(0, 32 * j, 0));
            }
        }

        void Markers(Knot a, bool paved)
        {
            int s = a.s;
            var q = road.Facing(s, Fork.Tunnel);
            if (s == 0 || s == road.finish)
            {
                for (int j = 0; j < 3; j++)
                for (int n = -13; n < 13; n++)
                    b.Box(
                        a.p + q * new Vector3(n * .8f + .4f, .02f, j * .8f - .8f),
                        new(.8f, .03f, .8f),
                        (n + j) % 2 == 0 ? cream : InkBlue,
                        q
                    );
            }
            if (s >= -38 && s <= -8 && (-s - 8) % 10 == 0)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var p = a.At(side * 3.47f) + up * .038f;
                    b.Box(p + Vector3.forward * 3, new(3.88f, .038f, .28f), cream);
                    for (int i = -1; i <= 1; i += 2)
                        b.Box(p + new Vector3(i * 1.83f, 0, 2.1f), new(.24f, .037f, 1.8f), cream);
                }
            }
            if (s >= road.divide - 132 && s <= road.divide && s % 12 == 0)
            {
                for (int i = 0; i < 3; i++)
                    Chevron(a, (Fork)i, (i - 1) * a.half * .67f, Sign((Fork)i));
            }
            if (s % 20 == 0 && Abs(a.camber) > .046f)
            {
                int side = a.camber > 0 ? -1 : 1;
                Arrow(a.At(side * (a.half + 2.01f)) + up * 2.35f, q, -side);
            }
        }

        void Arrow(Vector3 p, Quaternion q, int dir)
        {
            b.Box(p, new(1.78f, 1.92f, .26f), InkBlue, q);
            for (int h = -1; h <= 1; h += 2)
                b.Box(
                    p + q * new Vector3(0, h * .39f, -.163f),
                    new(1.16f, .34f, .09f),
                    Sunburst,
                    q * Quaternion.Euler(0, 0, -dir * h * 42)
                );
            b.Box(p - up * 1.48f, new(.16f, 1.2f, .21f), Steel);
        }

        void Furnish(Knot a, Fork line)
        {
            int s = a.s;
            if (line == Fork.Jump)
            {
                int at = road.jump.at;
                if (s <= at && at - s <= 98 && s % 8 == 0)
                    Chevron(a, line, 0, at - s < 24 ? cream : signal);
                if (s == at - 2 || s == road.jump.Far)
                {
                    var k = road.Arm(s < at ? at : s, Fork.Jump);
                    int facing = s < at ? -1 : 1;
                    b.Box(k.p - up * .8f + Vector3.forward * (facing * .48f), new(k.half * 2, 1.54f, .96f), Steel);
                    for (int n = -9; n <= 9; n++)
                        b.Box(
                            k.p + new Vector3(n * .79f, -.18f, facing * .42f),
                            new(.79f, .39f, .94f),
                            n % 2 == 0 ? Sunburst : InkBlue
                        );
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var pin = k.At(side * (k.half + .81f));
                        b.Box(pin + up * 3, new(.29f, 7, .31f), Steel);
                        b.Box(
                            pin + up * 5 + Vector3.right * (side * .65f),
                            new(1.3f, 3.64f, .15f),
                            facing < 0 ? signal : Sea
                        );
                        for (int m = 0; m < 3; m++)
                            b.Box(
                                pin + new Vector3(side * .65f, 4 + m * .69f, -.12f),
                                new(.87f, .21f, .14f),
                                cream,
                                Quaternion.Euler(0, 0, -21)
                            );
                    }
                }
            }
            if (line != Fork.Tunnel && s % 24 == 0)
            {
                var q = road.Facing(s, line);
                for (int side = -1; side <= 1; side += 2)
                {
                    var p = a.At(side * (a.half + .53f));
                    b.Box(p + up * 1.89f, new(.16f, 3.9f, .16f), Steel, q);
                    b.finish = 6;
                    b.Box(p + up * 3.36f, new(.17f, 1.16f, .18f), Sign(line), q);
                    b.finish = 0;
                }
            }
        }

        void Overhead(int at, bool finish)
        {
            var a = road.Main(at);
            float w = a.half + 1;
            var q = road.Facing(at, Fork.Tunnel);
            Vector3 P(float x, float y, float z) => a.p + q * new Vector3(x, y, z);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(P(side * w, 4.55f, 0), new(1.29f, 10.2f, 2), Steel, q);
                for (int n = 0; n < 4; n++)
                    b.Box(P(side * w, 1.42f + n * 1.9f, -.02f), new(1.38f, 1.15f, 2.08f), signal, q);
            }
            b.finish = 9;
            b.Box(P(0, 9.43f, 0), new(w * 2 + 2, 3, 2.12f), InkBlue, q);
            b.Box(P(0, 10.84f, -.11f), new(w * 2 + 2.05f, .28f, 2.24f), signal, q);
            Word(finish ? "FINISH" : "DUSTBOUND", P(0, 9.43f, -1.12f), q, .279f, cream);
            for (int side = -1; side <= 1; side += 2)
            for (int k = 0; k < 3; k++)
                b.Box(
                    P(side * (8.73f + .92f * k), 9.38f, -1.14f),
                    new(.51f, 2.16f, .19f),
                    k == 1 ? Sunburst : signal,
                    q * Quaternion.Euler(0, 0, -18)
                );
            if (!finish)
            {
                b.finish = 12;
                for (int n = -2; n <= 2; n++)
                    b.Box(P(n * 1.06f, 7.77f, 0), new(.78f, .59f, 1.39f), signal, q);
                b.finish = 0;
            }
        }

        public void Podium(bool third)
        {
            var p = road.Main(road.finish + 84).p;
            for (int i = 0; i < 3; i++)
            {
                int side =
                    i == 0 ? 0
                    : i == 1 ? 1
                    : -1;
                float high =
                    i == 0 ? 1.31f
                    : i == 1 ? .76f
                    : .34f;
                var point = p + new Vector3(side * 4.68f, 0, i == 0 ? 0 : -.74f);
                var colour =
                    i == 0 ? Sunburst
                    : i == 1 ? Alloy
                    : Hex(0xc67241);
                if (i == 2 && !third)
                    colour = Steel;
                b.Box(point + up * (high * .5f - .06f), new(4.63f, high + .12f, 6.78f), Steel);
                b.Box(point + up * (high - .091f), new(4.66f, .18f, 6.83f), colour);
                for (int sign = -1; sign <= 1; sign += 2)
                    b.Box(point + new Vector3(sign * 1.6f, high * .45f, 3.407f), new(.94f, .18f, .051f), colour);
            }
            b.Box(p + new Vector3(0, 1.08f, -5.5f), new(18, 3.21f, .31f), InkBlue);
            for (int i = -15; i <= 15; i++)
            for (int n = 0; n < 3; n++)
                b.Box(
                    p + new Vector3(i * .55f, 1.07f + n * .55f, -5.271f),
                    new(.55f, .55f, .08f),
                    (i + n) % 2 == 0 ? Alloy : Steel
                );
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 4; i++)
            {
                var pole = p + new Vector3(side * (4 + i * 1.72f), 0, -6 - i * .47f);
                b.Box(pole + up * 4, new(.14f, 8.35f, .14f), Steel);
                int start = b.Count;
                b.Box(pole + up * 5 + Vector3.right * .69f, new(1.43f, 6, .1f), i % 2 == 0 ? signal : Steel);
                for (int n = -1; n <= 1; n++)
                    b.Box(
                        pole + new Vector3(.69f, 6 + n * .53f, .12f),
                        new(1.07f, .27f, .1f),
                        cream,
                        Quaternion.Euler(0, 0, 22)
                    );
                b.Fabric(start, pole, Vector3.right);
            }
            Upload("Champagne terrace");
        }

        void Landmarks()
        {
            Village(0, false);
            Village(road.finish, true);
            Overhead(0, false);
            Overhead(road.finish, true);
            Upload("Rally arches");
            for (int i = 0; i < 3; i++)
            {
                var lane = (Fork)i;
                var a = road.Main(road.divide - 14);
                var p = a.p + new Vector3((i - 1) * 13.89f, 8.33f, 0);
                b.Box(p, new(13.71f, 2.51f, .69f), Steel);
                b.Box(p + up * 1.24f, new(13.73f, .23f, .78f), Sign(lane));
                Word(
                    lane.ToString().ToUpperInvariant(),
                    p - Vector3.forward * .4f,
                    Quaternion.identity,
                    .24f,
                    Sign(lane)
                );
                if (i != 1)
                    b.Box(p + Vector3.right * ((i - 1) * 7.35f) - up * 3.88f, new(.79f, 9.93f, .83f), Steel);
            }
            TunnelPortal(SummitDivide.Portal, 1);
            TunnelPortal(SummitDivide.Exit, -1);
            Upload("The three ways");
            Massif();
            CableBridge();
            Upload("Red Needle Viaduct");
        }
    }
}
