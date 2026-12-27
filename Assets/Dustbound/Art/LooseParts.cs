using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Cosmetic rigid pieces never become road colliders or hit the player again.
    // The fixed ring limits rendering, memory and ground queries during pileups.
    public sealed class LooseParts
    {
        public const int Limit = 32;
        readonly Transform root;
        readonly Piece[] pieces = new Piece[Limit];
        readonly Shapes scrap = new();
        int cursor;
        Dice noise = new(54919);

        struct Piece
        {
            public Transform pose;
            public Mesh mesh;
            public MeshRenderer renderer;
            public Vector3 velocity,
                axis;
            public float spin,
                life,
                radius;
            public int bounces;
            public bool fromCar;
        }

        public int Active { get; private set; }

        public LooseParts(Look style)
        {
            root = new GameObject("Loose panels & splinters").transform;
            for (int i = 0; i < Limit; i++)
            {
                ref var piece = ref pieces[i];
                var mf = scrap.Attach(root, "Fragment", style.paint, i < 16);
                piece.pose = mf.transform;
                piece.mesh = mf.sharedMesh;
                piece.mesh.MarkDynamic();
                piece.renderer = mf.GetComponent<MeshRenderer>();
                piece.renderer.enabled = false;
            }
        }

        public void Part(
            Shapes source,
            int first,
            int end,
            Vector3 centre,
            Vector3 world,
            Quaternion orientation,
            Vector3 velocity,
            float radius,
            float life = 3.6f,
            bool fromCar = false,
            float spinScale = 1
        )
        {
            if (first >= end)
                return;
            source.Extract(first, end, centre, scrap);
            int slot = cursor;
            Launch(world, orientation, velocity, radius, life, fromCar);
            pieces[slot].spin *= spinScale;
        }

        public void Chips(
            Vector3 point,
            Vector3 velocity,
            Color colour,
            int count,
            float length,
            bool wood = false
        )
        {
            for (int i = 0; i < count; i++)
            {
                scrap.Clear();
                var tint = colour * noise.R(.76f, 1.15f);
                var size = noise.R(.6f, 1.12f) * length;
                if (wood)
                    scrap.Box(Vector3.zero, new Vector3(.075f, .123f, size), tint);
                else
                    scrap.Boulder(Vector3.zero, new Vector3(size, size * .68f, size * .82f), tint, 5);
                var v =
                    velocity * noise.R(.53f, 1.17f)
                    + new Vector3(noise.R(-2.2f, 2.2f), noise.R(.2f, 3.8f), noise.R(-1.2f, 1.2f));
                Launch(
                    point + Vector3.up * noise.R(-.09f, .18f),
                    Quaternion.Euler(0, noise.R(-160, 160), noise.R(0, 90)),
                    v,
                    wood ? .061f : size * .68f,
                    noise.R(1.7f, 3.2f)
                );
            }
        }

        void Launch(Vector3 p, Quaternion q, Vector3 velocity, float radius, float life, bool fromCar = false)
        {
            ref var bit = ref pieces[cursor];
            cursor = (cursor + 1) % Limit;
            scrap.Apply(bit.mesh);
            bit.pose.SetPositionAndRotation(p, q);
            bit.pose.localScale = Vector3.one;
            bit.velocity = velocity;
            bit.axis =
                Vector3.Cross(velocity, Vector3.up) + new Vector3(noise.R(-1, 1), noise.R(-1, 1), noise.R(-1, 1));
            bit.spin = noise.R(216, 540);
            bit.life = life;
            bit.fromCar = fromCar;
            bit.radius = radius;
            bit.bounces = 0;
            bit.renderer.enabled = true;
        }

        public void Step(float dt)
        {
            if (dt <= 0)
                return;
            Active = 0;
            dt = Min(dt, .055f);
            for (int i = 0; i < Limit; i++)
            {
                ref var bit = ref pieces[i];
                if (bit.life <= 0)
                    continue;
                bit.life -= dt;
                if (bit.life <= 0)
                {
                    bit.renderer.enabled = false;
                    continue;
                }
                Active++;
                if (bit.life < .48f)
                    bit.pose.localScale = Vector3.one * SmoothStep(0, 1, bit.life / .48f);
                if (bit.bounces >= 3)
                    continue;
                var from = bit.pose.position;
                bit.velocity += Physics.gravity * (dt * 1.35f);
                var to = from + bit.velocity * dt;
                var spin = Quaternion.AngleAxis(bit.spin * dt, bit.axis) * bit.pose.rotation;
                if (
                    bit.velocity.y <= 0
                    && Physics.Raycast(
                        to + Vector3.up * 1.35f,
                        Vector3.down,
                        out var hit,
                        1.35f + bit.radius,
                        1 << RallyCar.RoadLayer,
                        QueryTriggerInteraction.Ignore
                    )
                )
                {
                    to = hit.point + hit.normal * bit.radius;
                    bit.velocity = Vector3.Reflect(bit.velocity, hit.normal) * .43f;
                    bit.spin *= .52f;
                    bit.bounces++;
                    if (bit.velocity.sqrMagnitude < .25f)
                        bit.bounces = 3;
                }
                bit.pose.SetPositionAndRotation(to, spin);
            }
        }

        public void Shift(Vector3 delta)
        {
            for (int i = 0; i < Limit; i++)
                if (pieces[i].life > 0)
                    pieces[i].pose.position += delta;
        }

        public void Clear(bool carOnly = false)
        {
            Active = 0;
            for (int i = 0; i < Limit; i++)
            {
                if (carOnly && !pieces[i].fromCar)
                {
                    if (pieces[i].life > 0)
                        Active++;
                    continue;
                }
                pieces[i].renderer.enabled = false;
                pieces[i].life = 0;
            }
            if (!carOnly)
                cursor = 0;
        }

        public void Release()
        {
            for (int i = 0; i < Limit; i++)
                Object.Destroy(pieces[i].mesh);
            if (root)
                Object.Destroy(root.gameObject);
        }
    }
}
