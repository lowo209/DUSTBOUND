using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class Coachwork
    {
        void Glasshouse()
        {
            float zA = rearGlass[kind] * model.length,
                zB = rearRoof[kind] * model.length,
                zC = frontRoof[kind] * model.length,
                zD = windscreen[kind] * model.length;
            float w = width * .904f,
                u = width * (kind == 5 ? .64f : .752f),
                low = deck + .018f,
                high = top - .057f;
            Vector3 L(float z, int s) => V(s * w, low, z);
            Vector3 H(float z, int s) => V(s * u, high, z);
            for (int side = -1; side <= 1; side += 2)
            {
                var a = L(zA, side);
                var e = H(zB, side);
                var d = H(zC, side);
                var f = L(zD, side);
                Panel(a, e, d, f, glass, 5);
                Bar(a, f, .032f, black);
                Bar(e, d, .045f, body, 4);
                Bar(a, e, kind == 0 ? .096f : .076f, body, 4);
                Bar(d, f, .046f, body, 4);
                var edge = Vector3.Lerp(a, f, .135f) + Vector3.right * side * .006f;
                Panel(a, e, Vector3.Lerp(e, d, .083f), edge, body);
                Bar(edge, Vector3.Lerp(e, d, .083f), .022f, black);
                float mid =
                    kind == 2 ? .473f
                    : kind == 0 ? .494f
                    : .39f;
                var bottomP = Vector3.Lerp(a, f, mid);
                var topP = Vector3.Lerp(e, d, mid);
                Bar(bottomP, topP, .049f, black);
                if (kind == 2 || kind == 0 || kind == 7)
                    Bar(bottomP + Vector3.forward * .046f, topP + Vector3.forward * .046f, .025f, body, 4);
                // Mirrors on short stems.
                var mount = Vector3.Lerp(f, a, .074f) + Vector3.up * .067f;
                var mirror = V(side * (width + .12f), mount.y + .037f, mount.z);
                int stem = b.Count;
                Bar(mount, mirror, .024f, black);
                Box(mirror.x, mirror.y, mirror.z, .216f, .093f, .122f, kind == 5 ? alternate : body, 4);
                Box(mirror.x, mirror.y, mirror.z - .068f, .189f, .076f, .023f, black);
                Box(mirror.x, mirror.y, mirror.z - .082f, .158f, .062f, .014f, steel, 5);
                Mark(Part.Mirror, stem, side);
                if (kind == 4)
                {
                    Bar(a + Vector3.back * .33f, e, .044f, alternate, 4);
                    Bar(e, d, .055f, alternate, 4);
                    Bar(d, f + Vector3.forward * .27f, .043f, alternate, 4);
                    Bar(a, d, .048f, black);
                }
            }
            Panel(L(zA, -1), H(zB, -1), H(zB, 1), L(zA, 1), glass, 5);
            Panel(L(zD, 1), H(zC, 1), H(zC, -1), L(zD, -1), glass, 5);
            var fL = H(zC, -1);
            var fR = H(zC, 1);
            Panel(
                fL + Vector3.up * .009f,
                fR + Vector3.up * .009f,
                Vector3.Lerp(fR, L(zD, 1), .18f) + Vector3.up * .009f,
                Vector3.Lerp(fL, L(zD, -1), .18f) + Vector3.up * .009f,
                alternate,
                0
            );
            Bar(L(zA, -1), L(zA, 1), .039f, black);
            Bar(L(zD, -1), L(zD, 1), .036f, black);
            for (int j = 0; j < 4; j++)
            {
                float t = .17f + j * .14f;
                var a = Vector3.Lerp(L(zA, -1), H(zB, -1), t) + Vector3.back * .012f;
                var e = Vector3.Lerp(L(zA, 1), H(zB, 1), t) + Vector3.back * .012f;
                Bar(Vector3.Lerp(a, e, .09f), Vector3.Lerp(a, e, .91f), .005f, Hex(0x39464a));
            }
            Bar(V(0, low, zA - .055f), V(.42f, low + .046f, zA - .055f), .013f, black);
            for (int j = -1; j <= 1; j += 2)
            {
                Bar(
                    V(.26f * j, low + .03f, zD - .018f),
                    V(.26f * j + .21f, low + .063f, zD - .069f),
                    .011f,
                    black
                );
            }
            float midZ = (zC + zB) * .5f;
            Color cap = look.pattern == 1 || look.pattern == 4 ? accent : body;
            Box(0, top - .041f, midZ, u * 2 + .05f, .085f, zC - zB + .12f, cap, 4);
            for (int j = -1; j <= 1; j += 2)
            {
                Box((u + .014f) * j, top - .041f, midZ, .045f, .052f, zC - zB + .1f, black);
                int rib = b.Count;
                Box(.452f * j, deck + .016f, (zD + front) * .5f, .014f, .016f, front - zD - .067f, body * .72f);
                Mark(Part.Hood, rib);
            }
            if (look.pattern >= 5)
            {
                for (int j = -1; j <= 1; j++)
                {
                    var colour =
                        look.pattern == 5 ? (j == 0 ? cream : Hex(0xd43031))
                        : j == 0 ? Hex(0x86ffc2)
                        : Hex(0x17a7b3);
                    Box(.32f + j * .094f, top + .006f, midZ, .092f, .009f, zC - zB + .095f, colour);
                    int start = b.Count;
                    Box(
                        .32f + j * .094f,
                        deck + .026f,
                        (zD + front) * .5f - .023f,
                        .092f,
                        .009f,
                        front - zD - .066f,
                        colour
                    );
                    Mark(Part.Hood, start);
                }
            }
            if (look.pattern == 2 || look.pattern == 3)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Color stripe = s == -1 || look.pattern == 2 ? accent : alternate;
                    Box(.14f * s, top + .006f, midZ, .228f, .009f, zC - zB + .099f, stripe);
                    int stripeStart = b.Count;
                    Box(
                        .14f * s,
                        deck + .025f,
                        (zD + front) * .5f - .023f,
                        .228f,
                        .009f,
                        front - zD - .066f,
                        stripe
                    );
                    Mark(Part.Hood, stripeStart);
                    if (zA - back > .16f)
                        Box(
                            .14f * s,
                            deck + .025f,
                            (zA + back) * .5f + .026f,
                            .228f,
                            .01f,
                            zA - back - .066f,
                            stripe
                        );
                }
            }
            if (look.decal != 0)
                Digits(
                    V(0, top + .015f, midZ - .12f),
                    Vector3.right,
                    Vector3.forward,
                    Min(.72f, (zC - zB) * .57f),
                    cap == cream ? InkBlue : alternate
                );
            if (kind == 0 || kind == 2 || kind == 3 || kind == 5)
            {
                Box(0, top + .036f, zC - .056f, .445f, .088f, .244f, body, 4, Quaternion.Euler(-7, 0, 0));
                Box(0, top + .048f, zC + .065f, .372f, .046f, .027f, black);
            }
            Bar(V(.4f, top, zB + .091f), V(.412f, top + .4f, zB - .16f), .011f, black);
            int vents = b.Count;
            if (kind == 3 || kind == 5)
                for (int side = -1; side <= 1; side += 2)
                for (int j = 0; j < 5; j++)
                    Box(
                        .337f * side,
                        deck + .041f,
                        zD + .23f + j * .081f,
                        .25f,
                        .024f,
                        .046f,
                        black,
                        0,
                        Quaternion.Euler(14, 0, 0)
                    );
            Mark(Part.Hood, vents);
        }

        void Nose()
        {
            float w = width,
                y = deck,
                z = front,
                baseY = radius * .69f;
            Box(0, y - .255f, z - .079f, w * 1.951f, .488f, .169f, body, 4);
            Box(0, y - .097f, z - .021f, w * 1.922f, .23f, .094f, black);
            Box(0, y - .039f, z - .046f, w * 1.776f, .10f, .142f, body, 4);
            int grille = b.Count;
            Box(0, y - .125f, z + .038f, w * .81f, .15f, .065f, InkBlue);
            for (int j = 0; j < 4; j++)
                Box(0, y - .065f - .038f * j, z + .078f, w * .79f, .009f, .009f, Hex(0x545e5d));
            Mark(Part.Grille, grille);
            for (int s = -1; s <= 1; s += 2)
            {
                int lamp = b.Count;
                if (kind == 1 || kind == 4 || kind == 6)
                    for (int n = 0; n < 2; n++)
                    {
                        var p = V((w - .17f - .199f * n) * s, y - .122f, z + .071f);
                        Bar(p, p + Vector3.forward * .036f, .105f, steel);
                        b.finish = 6;
                        b.Tube(p, p + Vector3.forward * .052f, .089f, .089f, cream, 12);
                    }
                else
                {
                    float ly = kind == 5 ? .063f : .133f;
                    Box(s * w * .686f, y - .124f, z + .049f, w * .434f, ly + .026f, .067f, steel);
                    Box(s * w * .686f, y - .12f, z + .085f, w * .398f, ly - .014f, .024f, Hex(0xffefd7), 6);
                    Box(s * w * .912f, y - .118f, z + .062f, .064f, ly, .053f, orange);
                    Box(s * w * .66f, y - .118f, z + .103f, .012f, ly, .008f, steel);
                }
                Mark(Part.Headlamp, lamp, s);
            }
            int bumper = b.Count;
            Box(0, baseY + .132f, z - .028f, w * 1.995f, .245f, .174f, body, 4);
            Box(0, baseY + .245f, z + .05f, w * 1.99f, .063f, .104f, black);
            Box(0, baseY + .113f, z + .061f, w * .937f, .149f, .051f, black);
            for (int n = -4; n <= 4; n++)
                Box(n * .075f, baseY + .112f, z + .087f, .015f, .144f, .017f, Hex(0x48535a));
            Box(0, baseY - .026f, z - .025f, w * 2.013f, .064f, .293f, rubber);
            if (kind != 5)
                for (int n = -1; n <= 1; n += 2)
                {
                    Box(w * .728f * n, baseY + .127f, z + .059f, .228f, .109f, .041f, black);
                    Box(w * .725f * n, baseY + .127f, z + .087f, .18f, .077f, .033f, Hex(0xffc448), 6);
                }
            Mark(Part.Chin, bumper);
            if (kind == 0 || kind == 3 || kind == 4)
            {
                int count = kind == 0 ? 4 : 2;
                for (int j = 0; j < count; j++)
                {
                    int light = b.Count;
                    var p = V((j - (count - 1) * .5f) * .244f, y - .256f, z + .1f);
                    b.finish = 0;
                    b.Tube(p, p + Vector3.forward * .126f, .107f, .119f, black, 16);
                    b.Tube(p + Vector3.forward * .126f, p + Vector3.forward * .143f, .111f, .111f, steel, 16);
                    b.finish = 6;
                    b.Tube(
                        p + Vector3.forward * .143f,
                        p + Vector3.forward * .152f,
                        .095f,
                        .095f,
                        j % 3 == 0 ? Hex(0xffd867) : cream,
                        16
                    );
                    Mark(Part.Spot, light, j < count / 2 ? -1 : 1);
                }
            }
            Box(0, y - .03f, z + .043f, .117f, .057f, .02f, alternate);
        }

        void Tail()
        {
            float w = width,
                y = deck,
                z = back,
                baseY = radius * .69f;
            Box(0, y - .278f, z + .066f, w * 1.928f, .48f, .19f, body, 4);
            Box(0, y - .042f, z + .021f, w * 1.806f, .128f, .113f, body, 4);
            // The outer corners kick up over the wheels. Keep the hanging red
            // flaps and the undertray visible from the normal chase height.
            int rear = b.Count;
            Box(0, baseY + .128f, z + .018f, w * 1.94f, .172f, .201f, body, 4);
            Box(0, baseY + .206f, z - .055f, w * 1.976f, .053f, .097f, black);
            Box(0, baseY + .026f, z + .032f, w * 1.36f, .092f, .196f, rubber);
            Box(0, baseY + .096f, z - .091f, w * .82f, .052f, .015f, body * .72f, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(
                    w * .939f * side,
                    baseY + .124f,
                    z + .026f,
                    w * .104f,
                    .151f,
                    .205f,
                    body,
                    4,
                    Quaternion.Euler(0, side * 27, 0)
                );
                Box(.63f * w * side, baseY + .12f, z - .083f, .267f, .075f, .023f, black);
                Box(.63f * w * side, baseY + .12f, z - .101f, .167f, .043f, .018f, red, 7);
                Box(w * .598f * side, baseY + .04f, z - .032f, .13f, .073f, .067f, black);
            }
            Mark(Part.Valance, rear);
            Box(0, y - .205f, z - .043f, w * 1.888f, .204f, .059f, black);
            int plate = b.Count;
            Box(0, y - .213f, z - .08f, .52f, .131f, .027f, Hex(0xf4db98));
            // Original rear plate with twin diagonal insignia and number.
            for (int k = 0; k < 4; k++)
                Box(
                    .124f + .031f * k,
                    y - .21f,
                    z - .098f,
                    .018f,
                    .069f,
                    .014f,
                    k == 3 ? red : InkBlue,
                    0,
                    Quaternion.Euler(0, 0, 20)
                );
            Digits(V(-.103f, y - .213f, z - .1f), Vector3.right, Vector3.up, .092f, InkBlue);
            Mark(Part.Plate, plate);
            if (look.pattern == 1)
                Box(0, y - .335f, z - .035f, w * 1.86f, .073f, .018f, accent);
            for (int s = -1; s <= 1; s += 2)
            {
                int lamp = b.Count;
                if (kind == 1 || kind == 3)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var p = V(s * (w - .17f - i * .217f), y - .194f, z - .093f);
                        b.finish = 0;
                        b.Tube(p, p + Vector3.back * .019f, .103f, .103f, rubber, 14);
                        b.finish = 7;
                        b.Tube(p + Vector3.back * .019f, p + Vector3.back * .037f, .084f, .084f, red, 14);
                        b.finish = 0;
                        b.Tube(
                            p + Vector3.back * .041f,
                            p + Vector3.back * .045f,
                            .04f,
                            .04f,
                            i == 0 ? orange : Hex(0x89251b),
                            12
                        );
                    }
                }
                else
                {
                    Box(w * .69f * s, y - .18f, z - .079f, w * .487f, .154f, .038f, Hex(0x712019));
                    Box(w * .67f * s, y - .156f, z - .11f, w * .415f, kind == 5 ? .048f : .078f, .033f, red, 7);
                    Box(w * .729f * s, y - .23f, z - .107f, w * .277f, .041f, .029f, Hex(0xe6421e), 7);
                    Box(w * .51f * s, y - .23f, z - .107f, w * .133f, .041f, .03f, cream);
                    Box(w * .916f * s, y - .184f, z - .11f, .064f, .129f, .028f, orange);
                    for (int j = 0; j < 4; j++)
                        Box(w * (.56f + j * .07f) * s, y - .16f, z - .131f, .008f, .084f, .008f, Hex(0x982e1c));
                }

                Mark(Part.TailLamp, lamp, s);
                if (s == -1 || kind > 1)
                {
                    var p = V(s * w * .517f, baseY - .002f, z - .031f);
                    b.finish = 0;
                    b.Tube(p, p + Vector3.back * .129f, .073f, .073f, steel, 12);
                    b.Tube(p + Vector3.back * .13f, p + Vector3.back * .136f, .059f, .059f, black, 12);
                }
            }
            if (kind == 5 || kind == 3)
                for (int i = -3; i <= 3; i++)
                    Box(i * .112f, baseY - .053f, z - .062f, .023f, .132f, .21f, black);
            // Tow loop, hatch latch, side reflectors and the top edge of the bumper.
            var hook = V(.25f, baseY + .011f, z - .094f);
            for (int j = 0; j < 8; j++)
            {
                var a = Quaternion.Euler(0, 0, j * 45) * Vector3.up * .039f;
                var e = Quaternion.Euler(0, 0, (j + 1) * 45) * Vector3.up * .039f;
                Bar(hook + a, hook + e, .008f, orange);
            }
            Box(0, y - .068f, z - .039f, .099f, .043f, .016f, steel);
            Box(0, y - .071f, z - .049f, .052f, .019f, .014f, black);
        }

        void Equipment()
        {
            if (kind == 4)
            {
                var p = V(0, deck + .11f, back + .166f);
                b.Tube(p, p + Vector3.back * .255f, .37f, .37f, rubber, 20);
                b.Tube(p, p + Vector3.back * .269f, .21f, .21f, look.Rim, 16);
                b.Tube(p, p + Vector3.back * .28f, .092f, .092f, black, 8);
                for (int i = -2; i <= 2; i++)
                {
                    var a = V(.191f * i, top + .112f, .07f);
                    b.finish = 0;
                    b.Tube(a, a + Vector3.forward * .072f, .095f, .095f, rubber, 12);
                    b.finish = 6;
                    b.Tube(a, a + Vector3.forward * .09f, .074f, .074f, cream, 12);
                }
            }
            if (kind == 5)
            {
                // Finned side intakes and short rear deck strakes.
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < 4; i++)
                        Box(
                            s * (width + .023f),
                            deck - .134f,
                            -.79f - i * .07f,
                            .033f,
                            .14f,
                            .041f,
                            black,
                            0,
                            Quaternion.Euler(24, 0, 0)
                        );
                    Box(s * (width + .038f), deck - .03f, -wheel, .139f, .083f, .81f, alternate, 4);
                    Box(
                        s * (width - .049f),
                        deck + .038f,
                        back + .44f,
                        .039f,
                        .105f,
                        .81f,
                        black,
                        0,
                        Quaternion.Euler(-7, 0, 0)
                    );
                }
            }
            if (kind == 3)
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(
                        width * side,
                        deck - .166f,
                        -.656f,
                        .13f,
                        .265f,
                        .236f,
                        body,
                        4,
                        Quaternion.Euler(0, side * 14, 0)
                    );
                    for (int j = 0; j < 4; j++)
                        Box(side * (width + .072f), deck - .081f - j * .051f, -.639f, .025f, .027f, .18f, black);
                }
            if (kind == 6)
            {
                // Short fastback with rear louvers, a single tail band and side scoops.
                for (int j = 0; j < 6; j++)
                {
                    float t = (j + 1) / 7f;
                    Box(
                        0,
                        Lerp(deck, top, t) + .04f,
                        model.length * Lerp(rearGlass[kind], rearRoof[kind], t),
                        width * 1.41f,
                        .027f,
                        .082f,
                        black
                    );
                }
                Box(0, deck - .16f, back - .032f, width * 1.62f, .052f, .033f, red, 7);
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(s * (width + .018f), deck - .134f, -.864f, .056f, .199f, .34f, black);
                    Box(s * (width + .066f), deck - .05f, -.868f, .076f, .046f, .373f, alternate, 4);
                }
            }
            if (kind == 7)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(s * .526f, top + .053f, -.411f, .052f, .061f, 1.96f, black);
                    Box(0, top + .11f, -.414f + s * .62f, 1.33f, .067f, .054f, steel);
                }
                Box(0, top + .175f, .206f, 1.06f, .104f, .114f, rubber);
                for (int j = -4; j <= 4; j++)
                    Box(j * .109f, top + .175f, .269f, .088f, .063f, .014f, cream, 6);
                Box(0, deck - .155f, back - .13f, 1.33f, .105f, .126f, steel);
            }
            if (look.spoiler == 0)
                return;
            int wing = b.Count;
            bool upper = kind == 0 || kind == 3 || kind == 4 || kind == 7;
            float z = upper ? rearRoof[kind] * model.length - .13f : back + .117f;
            float y = upper ? top + .051f : deck + .149f;
            bool race = look.spoiler == 2;
            if (race)
                y += .14f;
            float span = width * (race ? 2.16f : 1.886f);
            for (int j = -1; j <= 1; j += 2)
            {
                float baseY = upper ? top - .067f : deck;
                Box(width * .607f * j, (y + baseY) * .5f, z + .052f, .041f, y - baseY, .117f, black);
                Box(
                    (span * .5f - .018f) * j,
                    y,
                    z,
                    .038f,
                    race ? .195f : .106f,
                    race ? .322f : .24f,
                    body,
                    4,
                    Quaternion.Euler(6, 0, 0)
                );
            }
            Box(0, y, z, span, .058f, race ? .304f : .211f, race ? black : body, 4, Quaternion.Euler(8, 0, 0));
            Box(0, y + .024f, z - (race ? .15f : .109f), span, .023f, .025f, black);
            if (upper)
                Box(0, y - .027f, z - .109f, .273f, .032f, .037f, red, 7);
            Mark(Part.Wing, wing);
        }

        void Wheels(int side)
        {
            var axis = Vector3.right * side;
            float half = kind == 4 ? .164f : .118f,
                rimR = radius * (kind == 4 ? .56f : .667f);
            // The off-road tyre's raised blocks must fit inside the same
            // rolling radius used to place the hub against the floor.
            float casing = kind == 4 ? radius - .019f : radius;
            b.Tube(axis * (-half + .028f), axis * (half - .025f), casing, casing, rubber, 24);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(axis * (half - .026f) * s, axis * half * s, casing, casing * .924f, Hex(0x23252a), 24);
            if (kind == 4)
                for (int i = 0; i < 22; i++)
                {
                    var q = Quaternion.Euler(360f * i / 22, 0, 0);
                    b.Box(q * Vector3.up * casing, V(.29f, .038f, .066f), rubber, q);
                }
            void Disk(float rad, float depth, Color c, int n = 20)
            {
                b.finish = 0;
                b.Tube(axis * (half + depth - .008f), axis * (half + depth), rad, rad, c, n);
            }
            Disk(rimR, .01f, look.Rim);
            Disk(rimR * .89f, .019f, black);
            Disk(rimR * .74f, .021f, Hex(0x656565), 16);
            Disk(rimR * .64f, .026f, Hex(0x353639), 16);
            int spokes =
                look.wheel == 0 ? 8
                : look.wheel == 1 ? 13
                : look.wheel == 2 ? 9
                : look.wheel == 4 ? 6
                : look.wheel == 5 ? 10
                : 5;
            for (int k = 0; k < spokes; k++)
            {
                var q = Quaternion.Euler(k * 360f / spokes, 0, 0);
                var c = axis * (half + .036f) + q * Vector3.up * rimR * .57f;
                if (look.wheel == 2)
                {
                    b.Tube(c, c + axis * .018f, .031f, .031f, black, 7);
                }
                else
                {
                    b.finish = 4;
                    b.Box(
                        c,
                        V(
                            .024f,
                            rimR * .79f,
                            look.wheel == 4 ? .079f
                                : look.wheel == 0 ? .046f
                                : .029f
                        ),
                        look.Rim,
                        q
                            * Quaternion.Euler(
                                look.wheel == 5 ? -33
                                    : look.wheel == 1 ? 24
                                    : look.wheel == 3 ? 17
                                    : 0,
                                0,
                                0
                            )
                    );
                    if (look.wheel == 5)
                        b.Box(
                            c + axis * .013f,
                            V(.016f, rimR * .398f, .026f),
                            accent,
                            q * Quaternion.Euler(12, 0, 0)
                        );
                    if (look.wheel == 3)
                        b.Box(c, V(.024f, rimR * .79f, .029f), look.Rim, q * Quaternion.Euler(-17, 0, 0));
                }
            }
            if (look.wheel == 2)
                Disk(rimR * .90f, .037f, look.Rim);
            Disk(rimR * .351f, .051f, look.Rim, 12);
            Disk(.035f, .055f, black, 10);
            for (int j = 0; j < 5; j++)
            {
                var c = axis * (half + .051f) + Quaternion.Euler(72 * j, 0, 0) * Vector3.up * .051f;
                b.Tube(c, c + axis * .008f, .009f, .009f, steel, 5);
            }
        }
    }
}
