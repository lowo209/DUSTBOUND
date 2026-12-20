using System.Collections.Generic;
using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One combined shell, including paint and decals. Only a hit, repair or
    // change of the Damage option updates its buffers. Wheels and colliders
    // stay on their original transforms.
    public sealed partial class Coachwork
    {
        enum Part
        {
            Hood,
            Grille,
            Chin,
            Headlamp,
            Spot,
            Door,
            Mirror,
            Valance,
            TailLamp,
            Plate,
            Wing,
        }

        struct Module
        {
            public Part part;
            public int side,
                first,
                end;
            public Vector3 centre;
            public bool missing;
        }

        readonly List<Module> modules;
        readonly Shapes clean;
        float BonnetHinge => windscreen[kind] * model.length;
        Vector2 nose,
            flank,
            tail;
        bool hidden;

        void Mark(Part part, int first, int side = 0)
        {
            if (modules == null || first == b.Count)
                return;
            var bounds = new Bounds(b.Point(first), Vector3.zero);
            for (int i = first + 1; i < b.Count; i++)
                bounds.Encapsulate(b.Point(i));
            modules.Add(
                new Module
                {
                    part = part,
                    side = side,
                    first = first,
                    end = b.Count,
                    centre = bounds.center,
                }
            );
        }

        // Six five-bit panel pressures, then one bit per detachable part.
        // Dirt travels separately. This is presentation only, never physics.
        ulong remoteShape;

        static ulong Pair(Vector2 v) =>
            (ulong)(uint)RoundToInt(Clamp01(v.x) * 31) | ((ulong)(uint)RoundToInt(Clamp01(v.y) * 31) << 5);

        static Vector2 Spread(ulong bits) => new Vector2(bits & 31, (bits >> 5) & 31) / 31f;

        public ulong PanelState
        {
            get
            {
                ulong value = Pair(nose) | (Pair(flank) << 10) | (Pair(tail) << 20);
                if (modules != null)
                    for (int i = 0; i < modules.Count && i < 34; i++)
                        if (modules[i].missing)
                            value |= 1UL << (30 + i);
                return value;
            }
        }

        public void RemotePanels(ulong state)
        {
            if (state == remoteShape || clean == null)
                return;
            remoteShape = state;
            nose = Spread(state);
            flank = Spread(state >> 10);
            tail = Spread(state >> 20);
            for (int i = 0; i < modules.Count && i < 34; i++)
            {
                var m = modules[i];
                m.missing = (state & (1UL << (30 + i))) != 0;
                modules[i] = m;
            }
            if (!hidden)
                Redraw();
        }

        public void DamageVisible(bool visible)
        {
            if (clean == null || visible == !hidden)
                return;
            hidden = !visible;
            if (nose == default && flank == default && tail == default)
                return;
            if (hidden)
                clean.Apply(meshes[0]);
            else
                Redraw();
        }

        public void Repair()
        {
            if (clean == null)
                return;
            if (nose != default || flank != default || tail != default)
                clean.Apply(meshes[0]);
            nose = flank = tail = default;
            for (int i = 0; i < modules.Count; i++)
            {
                var m = modules[i];
                m.missing = false;
                modules[i] = m;
            }
        }

        static Vector2 Add(Vector2 pair, Vector2 weights, float amount) =>
            new Vector2(Clamp01(pair.x + weights.x * amount), Clamp01(pair.y + weights.y * amount));

        static float At(Vector2 pair, int side) =>
            side < 0 ? pair.x
            : side > 0 ? pair.y
            : Max(pair.x, pair.y);

        static int Bias(Vector2 pair) => pair.x > pair.y ? -1 : 1;

        public void Dent(RallyCar car, LooseParts pool, Vector3 contact, Vector3 normal, float kick)
        {
            if (!car.damageOn || clean == null || kick < 3)
                return;
            var inverse = Quaternion.Inverse(car.body.rotation);
            var p = inverse * (contact - car.body.position);
            var n = inverse * normal;
            float lateral = Clamp(p.x / Max(.35f, width * .76f), -1, 1);
            // Square hits transfer to both rails. A side-swipe close to a wheel
            // pushes that corner as well as the door on the same side.
            float end = InverseLerp(.25f, .89f, Abs(p.z) / front);
            float face = Clamp01(.72f * end + .28f * Abs(n.z));
            float side = Clamp01(1 - face + .31f * Abs(lateral));
            var weights = new Vector2(Clamp01(.86f - .81f * lateral), Clamp01(.86f + .81f * lateral));
            float force = (kick - 2.6f) * .041f;
            if (p.z > 0)
                nose = Add(nose, weights, force * face);
            else
                tail = Add(tail, weights, force * face);
            flank = Add(flank, weights, force * side);
            Redraw(car, pool, normal, kick);
        }

        // All the ranges below are explicit rigid assemblies. Re-evaluating
        // from the original mesh also keeps multiple decals on the same panel.
        void Redraw(RallyCar car = null, LooseParts pool = null, Vector3 normal = default, float kick = 0)
        {
            clean.Extract(0, clean.Count, Vector3.zero, b);
            for (int i = 0; i < modules.Count; i++)
            {
                var m = modules[i];
                int s = m.side;
                float f = At(nose, s),
                    r = At(tail, s),
                    d = At(flank, s);
                var pivot = m.centre;
                Vector3 shift = default,
                    tilt = default;
                bool burnt = false,
                    breakOff = false;
                float radius = .12f;
                switch (m.part)
                {
                    case Part.Hood:
                        HoodPose(out pivot, out shift, out tilt);
                        break;
                    case Part.Chin:
                    case Part.Valance:
                        bool forward = m.part == Part.Chin;
                        float level = forward ? f : r;
                        int sign = Bias(forward ? nose : tail),
                            direction = forward ? 1 : -1;
                        pivot.x = -sign * width * .83f;
                        shift = V(sign * .053f, -.046f, direction * .015f) * level;
                        tilt = V(direction * 10, -direction * sign * 6, -sign * 8.6f) * level;
                        burnt = level > .59f;
                        breakOff = level > .93f;
                        radius = .17f;
                        break;
                    case Part.Door:
                        pivot = V(s * width, deck - .05f, wheel - .06f);
                        shift = V(s * .012f, -.072f, .016f) * d;
                        tilt = V(-2.9f, -s * 4.1f, 2 * s) * d;
                        break;
                    case Part.Grille:
                        tilt = V(14, Bias(nose) * 4.5f, -7 * Bias(nose)) * f;
                        shift = V(.019f, -.055f, -.015f) * f;
                        break;
                    case Part.Plate:
                        tilt = V(12, -Bias(tail) * 4, 21 * Bias(tail)) * r;
                        shift = V(.028f, -.05f, -.046f) * r;
                        break;
                    case Part.Headlamp:
                    case Part.TailLamp:
                    case Part.Spot:
                        bool rear = m.part == Part.TailLamp;
                        float hit = rear ? r : f;
                        burnt = hit > .34f;
                        tilt = V(rear ? -20 : 24, s * 10, -s * 19) * hit;
                        shift = V(-s * .044f, -.064f, rear ? .015f : -.038f) * hit;
                        breakOff = hit > (m.part == Part.Spot ? .55f : .82f);
                        radius = .082f;
                        break;
                    case Part.Mirror:
                        float bend = Min(1, d + .39f * f);
                        pivot.x = width * s;
                        tilt = V(0, 69 * s, -39 * s) * bend;
                        breakOff = bend > .55f;
                        radius = .066f;
                        break;
                    case Part.Wing:
                        int side = Bias(tail);
                        pivot.x = -width * side * .54f;
                        tilt = V(-19, 9 * side, -side * 10) * r;
                        shift = V(side * .048f, -.028f, -.042f) * r;
                        breakOff = r > .76f;
                        break;
                }
                if (breakOff && !m.missing && pool != null)
                {
                    var pose = car.body.rotation;
                    float side = m.side == 0 ? Bias(m.centre.z > 0 ? nose : tail) : m.side;
                    var launch =
                        car.body.linearVelocity * .46f
                        + normal * Min(kick * .11f, 3.8f)
                        + pose * V(side * 2.7f, Min(kick * .16f + 1, 6.1f), Sign(m.centre.z) * 1.78f);
                    if (burnt)
                        b.PlacePart(m.first, m.end, pivot, default, Quaternion.identity, false, true);
                    pool.Part(
                        b,
                        m.first,
                        m.end,
                        m.centre,
                        car.body.position + pose * m.centre,
                        pose,
                        launch,
                        radius,
                        fromCar: true
                    );
                    m.missing = true;
                    modules[i] = m;
                }
                b.PlacePart(m.first, m.end, pivot, shift, Quaternion.Euler(tilt), m.missing, burnt);
                if (m.missing && (m.part == Part.Chin || m.part == Part.Valance))
                {
                    int dir = m.part == Part.Chin ? 1 : -1;
                    Box(
                        0,
                        this.radius * .69f + .144f,
                        (front - .092f) * dir,
                        width * 1.6f,
                        .13f,
                        .143f,
                        Hex(0x505357)
                    );
                    for (int j = -1; j <= 1; j += 2)
                        Box(
                            width * .62f * j,
                            this.radius * .69f + .142f,
                            (front - .028f) * dir,
                            .104f,
                            .17f,
                            .103f,
                            black
                        );
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Abrasions(s);
                Lamp(s, false);
                Lamp(s, true);
            }
            if (At(nose, 0) > .55f)
            {
                Cracks(false);
                // The raised panel exposes the ribbed radiator and black shroud.
                for (int j = -3; j <= 3; j++)
                    Box(j * .074f, deck + .022f, front - .254f, .041f, .043f, .273f, Hex(0x424649));
                Box(.414f, deck + .039f, front - .229f, .172f, .076f, .185f, Hex(0x2d353d));
                Box(.414f, deck + .083f, front - .256f, .084f, .021f, .078f, Hex(0xe4b238));
            }
            if (At(tail, 0) > .49f)
                Cracks(true);
            b.Apply(meshes[0]);
        }

        void HoodPose(out Vector3 pivot, out Vector3 shift, out Vector3 tilt)
        {
            float f = At(nose, 0);
            float twist = nose.y - nose.x;
            pivot = V(-twist * width * .73f, deck, BonnetHinge);
            shift = V(-.047f * twist, .016f * f, -.055f * f);
            tilt = V(-15 * f, twist * 4, 4 * twist);
        }

        void Abrasions(int s)
        {
            float f = At(nose, s),
                r = At(tail, s),
                d = At(flank, s);
            // Tapered chips with a thin strip of exposed primer on one edge.
            void Scuff(Vector3 p, Vector3 axis, Vector3 up, Vector3 outwards, float size, int seed)
            {
                var rng = new Dice(4732 + seed + kind * 181 + s);
                b.finish = 0;
                for (int i = 0; i < 2 + FloorToInt(size * 6); i++)
                {
                    float y = rng.R(-.77f, .77f),
                        x = rng.R(-.28f, .18f);
                    var a = p + axis * x + up * y;
                    var c = a + axis * rng.R(.42f, 1.05f) + up * rng.R(-.32f, .33f);
                    var m = Vector3.Lerp(a, c, .4f);
                    var h = up * rng.R(.038f, .21f);
                    var n = outwards * (.0007f * i);
                    b.Tri(a + n, m + h + n, c + n, Hex(0x39404a));
                    b.Tri(a + n, m - h * .68f + n, c + n, i % 2 == 0 ? steel : Hex(0xe4ddca));
                }
            }
            if (d > .082f)
            {
                var pivot = V(s * width, deck - .05f, wheel - .06f);
                var q = Quaternion.Euler(V(-2.9f, -s * 4.1f, 2 * s) * d);
                var centre = V(s * (width + .061f), deck - .366f, -.23f);
                var p = pivot + q * (centre - pivot) + V(s * .012f, -.072f, .016f) * d;
                Scuff(
                    p,
                    q * Vector3.forward * (.23f + .58f * d),
                    q * V(0, .068f + .16f * d, 0),
                    q * Vector3.right * s,
                    d,
                    11
                );
            }
            if (f > .055f)
            {
                HoodPose(out var pivot, out var shift, out var euler);
                var q = Quaternion.Euler(euler);
                var p = V(s * width * .755f, deck + .036f, front - .194f);
                Scuff(
                    pivot + shift + q * (p - pivot),
                    q * V(-s * .32f * f, 0, -.112f - .39f * f),
                    q * V(s * .13f, 0, -.058f),
                    q * Vector3.up,
                    f,
                    23
                );
            }
            if (r > .06f)
            {
                var p = V(width * .77f * s, deck - .391f, back - .045f);
                Scuff(p, V(-s * (.12f + .37f * r), -.027f, 0), V(0, .064f, 0), Vector3.back, r, 31);
            }
        }

        void Lamp(int s, bool rear)
        {
            float f = At(rear ? tail : nose, s);
            if (f < .35f)
                return;
            int sign = rear ? -1 : 1;
            var p = V(
                s * width * .69f,
                deck - (rear ? .19f : .121f),
                sign * (front + (f > .82f ? (rear ? .078f : .029f) : .133f))
            );
            if (f > .82f)
            {
                Box(p.x, p.y, p.z, width * .465f, .159f, .027f, black);
                for (int k = -1; k <= 1; k += 2)
                    Box(p.x + .097f * k, p.y, p.z + sign * .017f, .077f, .063f, .01f, Hex(0x343a42));
            }
            else
            {
                b.finish = 0;
                p.y -= f * .053f;
                b.Tri(p + V(-.095f, -.034f, 0), p + V(.034f, .038f, 0), p + V(-.034f, -.028f, 0), steel);
                b.Tri(p + V(.026f, .047f, 0), p + V(.081f, -.036f, 0), p + V(.121f, .022f, 0), black);
            }
        }

        void Cracks(bool rear)
        {
            float hi = (rear ? rearRoof[kind] : frontRoof[kind]) * model.length;
            float lo = rear ? rearGlass[kind] * model.length : BonnetHinge;
            int s = Bias(rear ? tail : nose);
            Vector3 bottom = V(0, deck + .018f, lo);
            var along = V(0, top - .057f, hi) - bottom;
            var normal = Vector3.Cross(Vector3.right, along).normalized * (rear ? -1 : 1);
            Vector3 P(float x, float y) => bottom + along * y + Vector3.right * (s * x * width) + normal * .013f;
            var impact = P(.421f, .416f);
            var dice = new Dice(341 + s);
            b.finish = 0;
            for (int i = 0; i < 9; i++)
            {
                float angle = i * .698f + dice.R(-.23f, .23f);
                float x = Cos(angle) * dice.R(.14f, .36f),
                    y = Sin(angle) * dice.R(.18f, .41f);
                var mid = P(.42f + x * .51f + dice.R(-.074f, .074f), .42f + y * .53f + dice.R(-.048f, .048f));
                var e = P(.42f + x, .42f + y);
                var perp = Vector3.Cross(normal, mid - impact).normalized * .006f;
                b.Quad(impact - perp, impact + perp, mid + perp * .73f, mid - perp * .73f, Hex(0x8cabb1));
                b.Tri(mid - perp * .73f, mid + perp * .73f, e, Hex(0xa6c9c7));
                if (i % 2 == 1)
                    b.Tri(mid, mid + perp * .81f, P(.42f + x * .63f + .068f, .42f + y * .86f), steel);
            }
        }
    }
}
