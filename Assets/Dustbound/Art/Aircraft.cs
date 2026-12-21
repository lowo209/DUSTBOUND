using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Models face local +Z. The wing, cockpit, undercarriage and tail are
    // part of one opaque draw. Moving propellers have their own pivots.
    public sealed partial class RoadLife
    {
        readonly Rig[] planes = new Rig[3];
        Rig sailplane,
            news,
            lumber,
            medic;

        void BuildAircraft()
        {
            planes[0] = Monoplane(Red, Gold);
            planes[1] = Monoplane(Ocean, cream);
            planes[2] = Monoplane(Gold, Red);
            sailplane = Monoplane(cream, signal, true);
            news = Chopper(Ocean, Gold, false);
            lumber = Chopper(Gold, InkBlue, true);
            medic = Chopper(Red, cream, false);
        }

        // Join elliptical sections to shape the body and canopy.
        void Section(
            float z0,
            float h0,
            float w0,
            float r0,
            float z1,
            float h1,
            float w1,
            float r1,
            Color tint,
            int count = 10
        )
        {
            Vector3 Ring(int n, float z, float h, float w, float r)
            {
                float a = 2 * PI * n / count;
                return new Vector3(w * Cos(a), h + r * Sin(a), z);
            }
            Vector3 a = Ring(0, z0, h0, w0, r0),
                c = Ring(0, z1, h1, w1, r1);
            for (int i = 1; i <= count; i++)
            {
                var d = Ring(i, z0, h0, w0, r0);
                var e = Ring(i, z1, h1, w1, r1);
                b.Quad(a, d, e, c, tint);
                a = d;
                c = e;
            }
        }

        void Wing(int side, Vector3 start, Vector3 end, float inner, float outer, float thickness, Color colour)
        {
            // Different chords at root and tip with a rounded leading edge.
            Vector3 A(float chord, float depth) => start + new Vector3(0, depth * thickness, inner * chord);
            Vector3 B(float chord, float depth) => end + new Vector3(0, depth * thickness * .7f, outer * chord);
            b.Quad(A(-.5f, 0), A(.24f, 1), B(.24f, 1), B(-.5f, 0), colour);
            b.Quad(A(.24f, 1), A(.5f, .14f), B(.5f, .14f), B(.24f, 1), colour * .96f);
            b.Quad(A(.5f, .14f), A(.44f, -.5f), B(.44f, -.5f), B(.5f, .14f), colour);
            b.Quad(A(.44f, -.5f), A(-.5f, 0), B(-.5f, 0), B(.44f, -.5f), colour * .88f);
            b.Quad(B(-.5f, 0), B(.24f, 1), B(.5f, .14f), B(.44f, -.5f), colour);
        }

        void Fin(float z, float top, float bottom, float width, float height, Color tint)
        {
            var a = new Vector3(.076f, bottom, z);
            var d = a + up * height + forward * top;
            var e = d + forward * width * .53f;
            var f = a + forward * width;
            var shift = right * .152f;
            b.Quad(a, d, e, f, tint);
            b.Quad(a - shift, f - shift, e - shift, d - shift, tint);
            b.Quad(a, a - shift, d - shift, d, tint * .87f);
            b.Quad(d, d - shift, e - shift, e, cream);
            b.Quad(e, e - shift, f - shift, f, tint);
        }

        Rig Monoplane(Color main, Color stripe, bool glider = false)
        {
            b.finish = 4;
            int n = 12;
            Section(-5.96f, .53f, .04f, .035f, -5.51f, .48f, .25f, .245f, main, n);
            Section(-5.51f, .48f, .25f, .245f, -3.85f, .39f, .39f, .35f, main, n);
            Section(-3.85f, .39f, .39f, .35f, -3.47f, .36f, .425f, .38f, cream, n);
            Section(-3.47f, .36f, .425f, .38f, -3.07f, .32f, .46f, .42f, stripe, n);
            Section(-3.07f, .32f, .46f, .42f, -.04f, .04f, .83f, .83f, main, n);
            Section(-.04f, .04f, .83f, .83f, 1.9f, 0, .865f, .84f, cream, n);
            Section(1.9f, 0, .865f, .84f, 2.27f, 0, .87f, .82f, stripe, n);
            Section(2.27f, 0, .87f, .82f, 3.21f, -.023f, .74f, .72f, main, n);
            Section(3.21f, -.023f, .74f, .72f, glider ? 4.13f : 3.37f, 0, .08f, .082f, glider ? main : Carbon, n);
            b.finish = 5;
            Section(-1.78f, .51f, .37f, .18f, -1.03f, .64f, .607f, .69f, Glass, n);
            Section(-1.03f, .64f, .607f, .69f, .29f, .64f, .625f, .72f, Hex(0x255374), n);
            Section(.29f, .64f, .625f, .72f, 1.14f, .71f, .49f, .12f, Glass, n);
            b.finish = 0;
            Section(-.43f, .64f, .633f, .74f, -.32f, .64f, .635f, .74f, cream, n);
            Section(.23f, .64f, .64f, .742f, .32f, .64f, .64f, .742f, Carbon, n);
            b.Box(new(0, 1.338f, -.36f), new(.22f, .087f, 1.28f), main);
            Fin(-5.82f, .24f, .46f, 1.92f, 1.94f, main);
            for (int k = -1; k <= 1; k += 2)
            {
                b.Box(new(.086f * k, 1.89f, -4.91f), new(.028f, .23f, 1.21f), stripe, Quaternion.Euler(15, 0, 0));
                b.Box(new(.088f * k, 1.53f, -4.96f), new(.028f, .09f, 1.34f), cream, Quaternion.Euler(15, 0, 0));
                float span = glider ? 11.8f : 7.23f;
                float chord = glider ? 1.57f : 2.32f;
                Vector3 Root(float u) => new(k * u * span, -.27f + .64f * u, 1.06f - u * .73f);
                float Length(float t) => Lerp(chord, glider ? .54f : 1.26f, t);
                void Panel(float x, float y, Color colour) =>
                    Wing(k, Root(x), Root(y), Length(x), Length(y), .176f, colour);
                Panel(.062f, .49f, main);
                Panel(.49f, .66f, cream);
                Panel(.66f, .74f, stripe);
                Panel(.74f, .82f, Carbon);
                Panel(.82f, .938f, main);
                Panel(.938f, 1, stripe);
                float height = glider ? 2.16f : .55f;
                Wing(
                    k,
                    new(.07f * k, height, -4.8f),
                    new(k * 2.52f, height + .157f, -5.18f),
                    1.51f,
                    .72f,
                    .113f,
                    main
                );
                var tip = Root(1);
                b.finish = 6;
                b.Box(tip, new(.13f, .138f, .38f), k == -1 ? Red : Aqua);
                b.finish = 0;
                if (glider)
                    continue;
                // Fixed gear and wheel spats.
                var wheel = new Vector3(k * 1.19f, -1.25f, 1.094f);
                b.Tube(new(.52f * k, -.4f, 1.34f), wheel, .09f, .074f, Aluminium, 6);
                b.Tube(new(.24f * k, -.68f, .36f), wheel, .066f, .07f, Carbon, 5);
                b.Tube(wheel - right * .157f, wheel + right * .157f, .365f, .365f, Carbon, 10);
                b.Tube(wheel - right * .168f, wheel + right * .168f, .17f, .17f, Aluminium, 8);
                b.Box(wheel + up * .213f, new(.4f, .24f, .82f), main);
                b.Box(new(.858f * k, .08f, 1.12f), new(.044f, .225f, 1.57f), main);
                for (int vent = 0; vent < 4; vent++)
                    b.Box(
                        new(.803f * k, -.157f, 2.24f + .107f * vent),
                        new(.07f, .31f, .059f),
                        Carbon,
                        Quaternion.Euler(14, 0, 0)
                    );
            }
            if (!glider)
            {
                b.Tube(new(0, .01f, -4.53f), new(0, -.644f, -5.14f), .084f, .056f, Carbon, 6);
                b.Tube(new(-.074f, -.712f, -5.15f), new(.074f, -.712f, -5.15f), .17f, .17f, InkBlue, 7);
            }
            var p = Actor(glider ? "Ridge sailplane" : "Courier 09");
            if (glider)
                return p;
            b.Tube(new(0, 0, -.24f), new(0, 0, .47f), .339f, .105f, Gold, 10);
            for (int blade = 0; blade < 3; blade++)
            {
                var q = Quaternion.Euler(0, 0, blade * 120);
                b.Box(q * new Vector3(.057f, .93f, 0), new(.189f, 1.268f, .073f), Carbon, q);
                b.Box(q * new Vector3(.057f, 1.501f, 0), new(.2f, .15f, .08f), cream, q);
            }
            p.spin = Part("Three-blade propeller", p.body, false);
            p.spin.localPosition = forward * 3.54f;
            return p;
        }

        Rig Chopper(Color main, Color trim, bool logging)
        {
            // The broad canopy, skid shoes and the high swept tail keep a
            // distinct silhouette even when backlit against the tree line.
            b.finish = 4;
            Section(-3.9f, .61f, .38f, .34f, -2, .33f, 1.14f, 1.07f, main);
            Section(-2, .33f, 1.14f, 1.07f, 1.19f, .17f, 1.27f, 1.21f, main);
            Section(1.19f, .17f, 1.27f, 1.21f, 2.69f, -.21f, .54f, .56f, trim);
            Section(2.69f, -.21f, .54f, .56f, 2.96f, -.28f, .03f, .05f, main);
            b.finish = 5;
            Section(.48f, .47f, 1.294f, .94f, 1.63f, .39f, 1.18f, .95f, Glass);
            Section(1.63f, .39f, 1.18f, .95f, 2.8f, .14f, .55f, .52f, Hex(0x285e78));
            Section(2.8f, .14f, .55f, .52f, 2.95f, -.09f, .04f, .05f, Glass);
            b.finish = 0;
            b.Tube(new(0, 1.3f, 1.56f), new(0, .35f, 2.99f), .075f, .058f, main, 5);
            b.Tube(new(0, -.39f, 2.9f), new(0, .36f, 2.99f), .077f, .058f, main, 5);
            Section(-3.6f, .63f, .441f, .402f, -7.77f, 1.19f, .168f, .216f, main, 7);
            Section(-7.77f, 1.19f, .168f, .216f, -8.51f, 1.3f, .113f, .146f, trim, 7);
            Fin(-8.68f, -.45f, .73f, 1.6f, 2.26f, main);
            b.Box(new(0, 1.21f, -7), new(3.76f, .121f, .65f), trim);
            b.Box(new(0, 1.27f, -.74f), new(1.69f, .63f, 2.84f), main);
            for (int k = -1; k <= 1; k += 2)
            {
                b.Tube(new(k * .49f, 1.39f, -1.44f), new(k * .53f, 1.45f, -2.61f), .34f, .286f, Aluminium, 8);
                b.Tube(new(k * .53f, 1.45f, -2.61f), new(k * .533f, 1.45f, -2.63f), .22f, .22f, InkBlue, 8);
                b.Box(new(1.27f * k, .46f, -.54f), new(.097f, 1.04f, 1.57f), trim);
                b.Box(new(1.32f * k, .48f, -.54f), new(.083f, .87f, 1.36f), Glass);
                b.Box(new(1.29f * k, -.22f, -.11f), new(.098f, .25f, 2.88f), trim);
                b.Box(new(1.304f * k, .55f, .371f), new(.117f, 1.19f, .107f), main);
                if (!logging)
                {
                    b.Box(new(1.065f * k, .36f, -1.994f), new(.227f, 1.14f, 1.09f), cream);
                    b.Box(new(1.194f * k, .36f, -1.994f), new(.067f, .28f, .882f), Ocean);
                    b.Box(new(1.194f * k, .36f, -1.994f), new(.064f, .873f, .29f), Ocean);
                }
                for (int s = -1; s <= 1; s += 2)
                    b.Tube(
                        new(.52f * k, -.64f, s * .946f),
                        new(1.34f * k, -1.68f, s * 1.14f),
                        .098f,
                        .082f,
                        Carbon,
                        6
                    );
                b.Tube(new(1.34f * k, -1.68f, -2.26f), new(1.34f * k, -1.68f, 1.96f), .093f, .093f, Aluminium, 6);
                b.Tube(new(1.34f * k, -1.68f, 1.96f), new(1.34f * k, -1.43f, 2.46f), .093f, .089f, trim, 6);
                b.Box(new(.092f * k, 2.56f, -8.56f), new(.039f, .218f, 1.01f), trim);
            }
            b.Tube(up * 1.4f, up * 2.35f, .239f, .11f, Carbon, 8);
            b.finish = 6;
            b.Box(new(0, -.56f, 2.55f), new(.71f, .38f, .357f), cream);
            b.Box(new(0, 3, -8.69f), new(.23f, .16f, .31f), signal);
            var h = Actor(
                logging ? "Cedar sky crane"
                : main == Red ? "Pass rescue"
                : "Broadcast helicopter"
            );
            b.Tube(-up * .18f, up * .1f, .42f, .295f, Aluminium, 8);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, 90 * i, 0);
                b.Box(q * new Vector3(0, 0, 3.54f), new(.34f, .087f, 6.85f), Carbon, q);
                b.Box(q * new Vector3(0, 0, 6.73f), new(.36f, .092f, .47f), Gold, q);
            }
            h.spin = Part("Main rotor", h.body, false);
            h.spin.localPosition = up * 2.29f;
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(120 * i, 0, 0);
                b.Box(q * new Vector3(0, .71f, 0), new(.055f, 1.42f, .195f), Carbon, q);
                b.Box(q * new Vector3(0, 1.31f, 0), new(.06f, .19f, .207f), cream, q);
            }
            h.tail = Part("Tail rotor", h.body, false);
            h.tail.localPosition = new(.31f, 1.69f, -8.41f);
            if (!logging)
                return h;
            var anchor = -up * 6.86f;
            b.Tube(Vector3.zero, anchor, .044f, .058f, InkBlue, 5);
            b.Box(anchor, new(.44f, .56f, .44f), Gold);
            for (int k = -1; k <= 1; k += 2)
            for (int j = -1; j <= 1; j += 2)
                b.Tube(anchor, anchor + new Vector3(k * 1.05f, -2.94f, j * 2.19f), .055f, .055f, Carbon, 5);
            for (int n = 0; n < 5; n++)
            {
                var p =
                    anchor + new Vector3(n < 3 ? (n - 1) * .84f : (n - 3.5f) * .84f, n < 3 ? -3.31f : -2.59f, 0);
                float r = 3.64f + .166f * n;
                b.Tube(p - forward * r, p + forward * r, .43f, .416f, Hex(0x754533), 8);
                for (int side = -1; side <= 1; side += 2)
                {
                    var end = p + forward * (r * side);
                    b.Tube(end, end + forward * (.028f * side), .352f, .352f, Hex(0xefbd7e), 8);
                }
            }
            for (int k = -1; k <= 1; k += 2)
                b.Tube(
                    anchor + new Vector3(0, -3, k * 2.18f),
                    anchor + new Vector3(0, -3, k * 2.41f),
                    1.24f,
                    1.24f,
                    Gold,
                    9,
                    false
                );
            h.load = Part("Log sling", h.body);
            h.load.localPosition = -up;
            return h;
        }
    }
}
