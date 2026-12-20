using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    [System.Serializable]
    public sealed class Outfit
    {
        public int paint,
            finish,
            wheel,
            rim,
            number = 27,
            pattern = 1,
            decal = 1,
            spoiler = 1,
            flap = 1,
            lift = 1;
        public int ownedPaint = 15,
            ownedWheels = 3,
            ownedLiveries = 3,
            ownedParts,
            parts;
        public float Ride => (lift - 1) * .047f;
        public static readonly int[] Colours =
        {
            0xff4725,
            0xf5ebd7,
            0x166d86,
            0xf5b82b,
            0x51af80,
            0x802046,
            0x4654cb,
            0x202c37,
            0xf08196,
            0x40e1e3,
            0xffc448,
        };
        public static readonly string[] Names =
        {
            "Vermilion",
            "Ivory",
            "Lagoon",
            "Saffron",
            "Spruce",
            "Mulberry",
            "Cobalt",
            "Graphite",
            "Petal",
            "Glacier",
            "Champion gold",
        };
        public static readonly string[] WheelNames =
        {
            "Speedline",
            "Turbinette",
            "Gravel disc",
            "Cross star",
            "Forge",
            "Comet",
        };
        public static readonly string[] LiveryNames =
        {
            "Clean",
            "Switchback",
            "Twin stripe",
            "Summit",
            "Velocity",
            "Airmail",
            "Aurora",
        };
        public static readonly string[] Finishes = { "Gloss", "Satin", "Metallic" };
        public static readonly string[] Decals = { "None", "Race panel", "Tricolour" };
        public static readonly string[] Wings = { "None", "Club", "Works" };
        public static readonly string[] RimNames = { "Ivory", "Graphite", "Gold", "Silver", "Body" };
        public static readonly string[] Flaps = { "Black", "Rally red", "Ivory", "Body" };
        public static readonly string[] Heights = { "Low", "Stock", "Raised" };
        public static readonly string[] Workshop =
        {
            "Engine",
            "Suspension",
            "Tyres",
            "Brakes",
            "Lightweight kit",
            "Differential",
        };
        public static readonly int[] Prices = { 650, 390, 490, 320, 720, 530 };
        public Color Body => Hex(Colours[paint]);
        public Color Rim =>
            rim switch
            {
                1 => Hex(0x32353a),
                2 => Hex(0xebaf51),
                3 => Hex(0xb9c0cb),
                4 => Body,
                _ => cream,
            };
        public Color Flap =>
            flap switch
            {
                1 => Hex(0xd62823),
                2 => cream,
                3 => Body,
                _ => InkBlue,
            };
    }

    public sealed partial class Coachwork
    {
        public readonly Transform root;
        readonly Transform[] hubs = new Transform[4];
        readonly Mesh[] meshes = new Mesh[5];
        readonly Material enamel;
        readonly Color rubber = Hex(0x171b22),
            glass = Hex(0x1d3e50),
            steel = Hex(0xa6b6b5),
            black = Hex(0x101921);
        readonly Color red = Hex(0xe32621),
            orange = Hex(0xff9f27);
        readonly Machine model;
        readonly Outfit look;
        readonly int kind;
        readonly Shapes b;
        readonly Color body,
            accent,
            alternate;
        readonly float width,
            deck,
            back,
            front,
            wheel,
            radius,
            top;
        static readonly int leftSoil = Shader.PropertyToID("_SoilLeft"),
            rightSoil = Shader.PropertyToID("_SoilRight"),
            dustLevel = Shader.PropertyToID("_Dust"),
            brakeLight = Shader.PropertyToID("_Stop");
        static readonly float[] deckLine = { .914f, .834f, .969f, .89f, 1.005f, .856f, .827f, 1.024f };
        static readonly float[] rearGlass = { -.42f, -.41f, -.44f, -.515f, -.345f, -.49f, -.375f, -.466f };
        static readonly float[] rearRoof = { -.364f, -.186f, -.278f, -.305f, -.269f, -.21f, -.132f, -.388f };
        static readonly float[] windscreen = { .274f, .198f, .252f, .25f, .222f, .28f, .229f, .302f };
        static readonly float[] frontRoof = { .115f, .054f, .088f, .101f, .135f, .073f, .099f, .152f };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Box(
            float x,
            float y,
            float z,
            float w,
            float h,
            float l,
            Color c,
            float f = 0,
            Quaternion q = default
        )
        {
            b.finish = f;
            b.Box(V(x, y, z), V(w, h, l), c, q);
        }

        void Panel(Vector3 a, Vector3 c, Vector3 d, Vector3 e, Color tint, float f = 4)
        {
            b.finish = f;
            b.Quad(a, c, d, e, tint);
        }

        void Bar(Vector3 a, Vector3 end, float size, Color c, float f = 0)
        {
            b.finish = f;
            b.Tube(a, end, size, size, c, 6, false);
        }

        public Coachwork(
            Transform parent,
            Machine spec,
            int index,
            Outfit design,
            Look light,
            bool interactive = false
        )
        {
            root = new GameObject("Coachwork").transform;
            root.SetParent(parent, false);
            kind = index;
            model = spec;
            look = design;
            body = look.Body;
            accent = look.paint == 1 ? InkBlue : cream;
            alternate = look.paint == 0 ? Hex(0x163b4b) : signal;
            width = spec.track * .5f + (index == 4 ? -.07f : .061f);
            wheel = spec.wheelbase * .5f;
            radius = spec.radius;
            deck = deckLine[kind];
            top = spec.height;
            front = spec.length * .5f;
            back = -front;
            enamel = new Material(light.paint) { name = "Enamel / " + Outfit.Names[look.paint] };
            enamel.SetFloat(
                "_Polish",
                look.finish == 0 ? 1
                    : look.finish == 1 ? .17f
                    : 1.75f
            );
            enamel.SetFloat("_Wheelbase", spec.wheelbase);
            b = new Shapes();
            if (interactive)
                modules = new System.Collections.Generic.List<Module>(26);
            Bodywork();
            Glasshouse();
            Nose();
            Tail();
            Equipment();
            meshes[0] = b.Attach(root, "Shell", enamel).sharedMesh;
            if (interactive)
            {
                clean = b;
                b = new Shapes();
                meshes[0].MarkDynamic();
            }
            for (int i = 0; i < 4; i++)
            {
                b.Clear();
                Wheels(i % 2 == 0 ? -1 : 1);
                if (interactive)
                    b.MarkWheel(i % 2 == 0 ? -1 : 1);
                var m = b.Attach(root, i < 2 ? "Front" : "Rear", interactive ? enamel : light.paint);
                meshes[i + 1] = m.sharedMesh;
                hubs[i] = m.transform;
                hubs[i].localPosition = V(
                    (i % 2 == 0 ? -.5f : .5f) * spec.track,
                    radius - design.Ride,
                    i < 2 ? wheel : -wheel
                );
            }
            b.Clear();
        }

        static readonly int cover = Shader.PropertyToID("_Cover");
        public float Occlusion { get; private set; }

        public void PassThrough(float amount)
        {
            if (Abs(amount - Occlusion) < .0001f)
                return;
            if (Occlusion == 0 && amount > 0)
                enamel.EnableKeyword("DUSTBOUND_RIVAL");
            if (amount == 0)
                enamel.DisableKeyword("DUSTBOUND_RIVAL");
            enamel.SetFloat(cover, amount);
            Occlusion = amount;
        }

        public void Animate(RallyCar car)
        {
            for (int i = 0; i < 4; i++)
            {
                ref var w = ref car.wheels[i];
                hubs[i]
                    .SetLocalPositionAndRotation(
                        car.Hub(i) - Vector3.up * w.extension,
                        Quaternion.Euler(0, w.steering, 0) * Quaternion.Euler(w.roll, 0, 0)
                    );
            }
            enamel.SetFloat(brakeLight, Max(car.braking, car.hand));
            enamel.SetFloat(dustLevel, car.grime);
            enamel.SetVector(leftSoil, car.dirt.left);
            enamel.SetVector(rightSoil, car.dirt.right);
        }

        public void Dispose()
        {
            if (root)
                root.gameObject.SetActive(false);
            foreach (var mesh in meshes)
                Object.Destroy(mesh);
            if (root)
                Object.Destroy(root.gameObject);
            Object.Destroy(enamel);
        }

        void Bodywork()
        {
            float sill = radius * .69f,
                arch = radius * 1.22f + .032f;
            float w = width;
            // A recessed lower tub, sculpted inset arches, flared outer wings and chamfered shoulder.
            Box(0, (sill + deck) * .5f, 0, w * 1.51f, deck - sill, model.length - .16f, black);
            Box(0, deck - .087f, 0, w * 1.97f, .11f, model.length - .06f, body, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = w * side;
                void Skirt(float a, float e)
                {
                    if (e - a <= 0)
                        return;
                    float z = (a + e) * .5f;
                    Box(x * .901f, (sill + deck - .05f) * .5f, z, w * .20f, deck - .05f - sill, e - a, body, 4);
                    Box(x * .93f, sill - .003f, z, w * .19f, .079f, e - a, black);
                    Box(x * .966f, sill + .071f, z, w * .112f, .064f, e - a, body * .79f, 4);
                }
                Skirt(back + .052f, -wheel - arch);
                int sidePanel = b.Count;
                Skirt(-wheel + arch, wheel - arch);
                Mark(Part.Door, sidePanel, side);
                Skirt(wheel + arch, front - .052f);
                for (int axle = -1; axle <= 1; axle += 2)
                {
                    float centre = wheel * axle;
                    Vector3 last = default,
                        lastLip = default;
                    for (int i = 0; i <= 12; i++)
                    {
                        float a = PI * i / 12;
                        Vector3 edge = V(x, radius + Sin(a) * arch, centre - Cos(a) * arch);
                        var lip = edge + V(side * (kind == 4 ? .105f : .064f), .036f * Sin(a), -.029f * Cos(a));
                        if (i != 0)
                        {
                            Panel(last, edge, V(x, deck - .052f, edge.z), V(x, deck - .052f, last.z), body);
                            Panel(last, edge, lip, lastLip, kind == 4 ? black : body * .91f);
                            Panel(lastLip, lip, lip - Vector3.up * .041f, lastLip - Vector3.up * .041f, black, 0);
                            Panel(
                                last,
                                edge,
                                edge - Vector3.right * .24f * side,
                                last - Vector3.right * .24f * side,
                                black,
                                0
                            );
                        }
                        if (i == 0 || i == 12)
                        {
                            float z = edge.z;
                            Box(
                                x + side * .022f,
                                (sill + radius) * .5f,
                                z,
                                .078f,
                                radius - sill + .02f,
                                .045f,
                                black
                            );
                        }
                        last = edge;
                        lastLip = lip;
                    }
                    float flapX = side * (model.track * .5f + .027f);
                    float flapZ = centre - arch - .039f;
                    Box(
                        flapX,
                        radius * .55f,
                        flapZ,
                        kind == 4 ? .33f : .266f,
                        radius * .89f,
                        .033f,
                        look.Flap,
                        0,
                        Quaternion.Euler(10, 0, 0)
                    );
                    if (axle < 0)
                    {
                        for (int k = -1; k <= 1; k++)
                            Box(
                                flapX + k * .038f,
                                radius * .26f,
                                flapZ - .037f,
                                .022f,
                                .04f,
                                .008f,
                                look.flap == 2 ? InkBlue : cream,
                                0,
                                Quaternion.Euler(10, 0, -18)
                            );
                    }
                }
                Panel(
                    V(x, deck - .064f, back + .05f),
                    V(x, deck - .064f, front - .05f),
                    V(x * .89f, deck + .022f, front - .04f),
                    V(x * .89f, deck + .022f, back + .04f),
                    body
                );
                int trimStart = b.Count;
                SideGraphics(side);
                Box(x * 1.004f, deck - .166f, -.42f, .032f, .037f, .169f, black);
                Box(x * 1.005f, deck - .147f, -.42f, .036f, .013f, .161f, steel);
                Box(x * 1.006f, deck - .339f, -.58f, .012f, deck - sill - .128f, .009f, body * .48f);
                Mark(Part.Door, trimStart, side);
            }
            float hinge = BonnetHinge;
            Box(0, deck - .015f, (back + .04f + hinge) * .5f, w * 1.8f, .068f, hinge - back - .04f, body, 4);
            float span = front - .04f - hinge;
            Box(0, deck - .043f, hinge + span * .5f, w * 1.79f, .085f, span, black);
            int hood = b.Count;
            Box(0, deck - .015f, hinge + span * .5f, w * 1.80f, .068f, span - .009f, body, 4);
            Mark(Part.Hood, hood);
            Box(0, sill - .01f, 0, w * 1.31f, .1f, model.length - .23f, black);
        }

        void SideGraphics(int side)
        {
            float x = side * (width + .005f);
            float bottom = radius * .69f + .11f,
                length = wheel - radius * 1.22f - .052f;
            void Stripe(float z0, float y0, float z1, float y1, float h, Color c, float dx = 0) =>
                Panel(
                    V(x + dx * side, y0, z0),
                    V(x + dx * side, y1, z1),
                    V(x + dx * side, y1 + h, z1),
                    V(x + dx * side, y0 + h, z0),
                    c
                );
            if (look.pattern == 1 || look.pattern == 3 || look.pattern == 4)
            {
                float high = deck - .255f;
                Stripe(-length, high, .33f, bottom, .17f, accent);
                Stripe(-length, high - .077f, .33f, bottom - .077f, .067f, alternate);
                Stripe(.33f, bottom, length, bottom, .17f, accent);
                Stripe(.33f, bottom - .077f, length, bottom - .077f, .067f, alternate);
                if (look.pattern == 3)
                    for (int j = 0; j < 3; j++)
                        Stripe(
                            .23f + j * .14f,
                            deck - .31f,
                            .41f + j * .14f,
                            deck - .085f,
                            .059f,
                            alternate,
                            .009f
                        );
                if (look.pattern == 4)
                    for (int j = -2; j < 3; j++)
                        Stripe(j * .25f - .17f, bottom, j * .25f + .024f, deck - .18f, .09f, alternate, .012f);
            }
            else if (look.pattern == 2)
            {
                Stripe(-length, bottom, length, bottom, .09f, accent);
                Stripe(-length, bottom + .11f, length, bottom + .11f, .03f, accent);
            }
            if (look.pattern >= 5)
            {
                bool aurora = look.pattern == 6;
                for (int j = 0; j < 4; j++)
                {
                    float y = bottom + j * .066f;
                    Color c =
                        aurora ? Color.Lerp(Hex(0x1085b0), Hex(0xb6ffab), j / 3f)
                        : j % 2 == 0 ? cream
                        : Hex(0xd52f30);
                    Stripe(-length, y + .096f, .12f, y, .065f, c);
                    Stripe(.12f, y, length, y + (aurora ? .16f : .058f), .065f, c);
                }
            }
            if (look.decal != 0)
            {
                float y = deck - .345f;
                Box(x + side * .023f, y, .074f, .01f, .416f, .529f, cream);
                Box(x + side * .032f, y + .175f, .074f, .012f, .056f, .526f, InkBlue);
                for (int j = 0; j < 3; j++)
                    Box(x + side * .044f, y + .175f, j * .048f - .067f, .01f, .038f, .032f, j == 1 ? orange : red);
                Digits(V(x + side * .041f, y - .027f, .074f), Vector3.forward * side, Vector3.up, .26f, InkBlue);
                if (look.decal == 2)
                    for (int j = 0; j < 3; j++)
                        Box(
                            x + side * .023f,
                            y + .09f,
                            .425f + j * .074f,
                            .021f,
                            .121f,
                            .058f,
                            j == 0 ? red
                                : j == 1 ? cream
                                : Hex(0x284482)
                        );
            }
        }

        static readonly int[] Seven = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };

        void Digits(Vector3 p, Vector3 right, Vector3 up, float h, Color c)
        {
            for (int num = 0; num < 2; num++)
            {
                int value = num == 0 ? look.number / 10 : look.number % 10;
                var mid = p + right * (num == 0 ? -.381f : .381f) * h;
                for (int j = 0; j < 7; j++)
                {
                    if ((Seven[value] & (1 << j)) == 0)
                        continue;
                    float y =
                        j == 0 ? .44f
                        : j == 3 ? -.44f
                        : j == 6 ? 0
                        : j == 1 || j == 5 ? .22f
                        : -.22f;
                    float x =
                        j == 1 || j == 2 ? .25f
                        : j == 4 || j == 5 ? -.25f
                        : 0;
                    var centre = mid + right * ((x + .085f * y) * h) + up * (h * y);
                    var dx = right * (x == 0 ? .29f : .081f) * h;
                    var dy = (up + right * .085f) * (x == 0 ? .073f : .24f) * h;
                    Panel(centre - dx - dy, centre - dx + dy, centre + dx + dy, centre + dx - dy, c, 0);
                }
            }
        }
    }
}
