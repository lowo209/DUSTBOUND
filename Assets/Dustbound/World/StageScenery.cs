using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        // A stage needs at most three sets, one per secret gate or jump. The
        // same meshes serve the whole championship. Rebuild only on selection,
        // never as the car enters a clearing, restarts or crosses a tile.
        readonly Landmark[] lots = new Landmark[3];

        void BuildScenes()
        {
            for (int i = 0; i < lots.Length; i++)
                lots[i] = new Landmark(this, b);
        }

        void PrepareScenes(StageCard card)
        {
            for (int i = 0; i < (card.Clue ? 1 : card.Challenges); i++)
            {
                var job = card.Clearing(i);
                if (card.Secret && job is Activity.Yacht or Activity.SaltFlats)
                    continue;
                if (Landmark.SetFor(job) != Landmark.Set.None)
                    lots[i].Prepare(job);
            }
        }

        // All coordinates are relative to the surveyed shoulder pad, except
        // over a ravine where the anchor is the midpoint between the two lips.
        sealed partial class Landmark
        {
            const int Parts = 16;
            readonly RoadLife scene;
            readonly Rig group;
            readonly Shapes b;
            readonly Transform[] part = new Transform[Parts];
            readonly Mesh[] meshes = new Mesh[Parts + 1];
            readonly float[] pulse = new float[4];
            readonly Vector3[] basePos = new Vector3[Parts];
            readonly float[] values = new float[Parts];
            Activity act;
            Vector3 anchor;
            float time,
                phase,
                beat,
                epoch;
            bool timed;

            public enum Set
            {
                None,
                Basin,
                Farm,
                Forest,
                Desert,
                Pass,
                Snow,
                Tour,
                Gorge,
            }

            Set set;
            static readonly Color Wood = Hex(0x825131),
                Bark = Hex(0x563724),
                Pine = Hex(0x185446),
                Leaf = Hex(0x4c8052),
                Grain = Hex(0xe4ac42),
                Sand = Hex(0xd19a5e),
                Clay = Hex(0xad5335),
                Rubber = Hex(0x18202d),
                White = Hex(0xe7f5ff),
                Ice = Hex(0x8acde4),
                Lake = Hex(0x297e94),
                Steel = Hex(0x617580),
                Stripe = Hex(0xff5427),
                Green = Hex(0x69903b);

            public Landmark(RoadLife owner, Shapes source)
            {
                scene = owner;
                b = source;
                b.Clear();
                group = owner.Actor("Course landmark");
                meshes[Parts] = group.body.GetComponent<MeshFilter>().sharedMesh;
                for (int i = 0; i < Parts; i++)
                {
                    var p = owner.Part("Mechanism " + i, group.body);
                    part[i] = p;
                    meshes[i] = p.GetComponent<MeshFilter>().sharedMesh;
                    p.gameObject.SetActive(false);
                }
            }

            public static Set SetFor(Activity job) =>
                job switch
                {
                    Activity.Yacht or Activity.SaltFlats => Set.Basin,
                    Activity.Orchard
                    or Activity.Elevator
                    or Activity.Irrigation
                    or Activity.Mill
                    or Activity.Shunter => Set.Farm,
                    Activity.Deer
                    or Activity.Watermill
                    or Activity.Cascade
                    or Activity.Lookout
                    or Activity.HighLead
                    or Activity.Sawmill => Set.Forest,
                    Activity.WindPump or Activity.Quarry or Activity.Dust or Activity.Baja => Set.Desert,
                    Activity.Funicular
                    or Activity.Launch
                    or Activity.WindFarm
                    or Activity.Derrick
                    or Activity.Climbers => Set.Pass,
                    Activity.Floes or Activity.SnowGuns or Activity.Chairlift or Activity.Avalanche => Set.Snow,
                    Activity.Fair
                    or Activity.Motocross
                    or Activity.Broadcast
                    or Activity.Airship
                    or Activity.Aerobatics => Set.Tour,
                    Activity.Whitewater or Activity.OreCable or Activity.BridgeWork or Activity.SkiJump =>
                        Set.Gorge,
                    _ => Set.None,
                };

            public void Prepare(Activity job)
            {
                System.Array.Clear(pulse, 0, pulse.Length);
                timed = false;
                if (act == job)
                    return;
                act = job;
                group.body.name = job.ToString();
                for (int i = 0; i < Parts; i++)
                {
                    var p = part[i];
                    p.gameObject.SetActive(false);
                    p.localScale = Vector3.one;
                    p.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    basePos[i] = default;
                    values[i] = 0;
                }
                b.Clear();
                set = SetFor(job);
                switch (set)
                {
                    case Set.Basin:
                        Basin(job == Activity.Yacht);
                        break;
                    case Set.Farm:
                        Farm();
                        break;
                    case Set.Forest:
                        Forest();
                        break;
                    case Set.Desert:
                        Desert();
                        break;
                    case Set.Pass:
                        Pass();
                        break;
                    case Set.Snow:
                        Snow();
                        break;
                    case Set.Tour:
                        Tour();
                        break;
                    case Set.Gorge:
                        Gorge();
                        break;
                }
                // Geometry left over after saving the articulated parts is
                // the fixed base, rendered as one draw at the surveyed anchor.
                b.Apply(meshes[Parts]);
                b.Clear();
            }

            public void Tick(Vector3 origin, int station)
            {
                anchor = origin;
                time = scene.clock;
                phase = station - scene.travel;
                float speed = Clamp(scene.game.car.speed, 16, 63);
                float focus =
                    set == Set.Gorge ? -6
                    : act == Activity.Avalanche ? 64
                    : 38;
                // Aim a single pass or jump ahead of the driver, then keep
                // running on time even when the driver brakes or reverses.
                if (phase > 230)
                    timed = false;
                if (!timed && phase < focus + speed * 3.1f)
                {
                    timed = true;
                    epoch = time + (phase - focus) / speed;
                }
                beat = timed ? time - epoch : -3.1f;
                group.Pose(origin, Quaternion.identity);
                switch (set)
                {
                    case Set.Farm:
                        FarmStep();
                        break;
                    case Set.Forest:
                        ForestStep();
                        break;
                    case Set.Desert:
                        DesertStep();
                        break;
                    case Set.Pass:
                        PassStep();
                        break;
                    case Set.Snow:
                        SnowStep();
                        break;
                    case Set.Tour:
                        TourStep();
                        break;
                    case Set.Gorge:
                        GorgeStep();
                        break;
                }
            }

            void Save(int index, Vector3 centre = default)
            {
                b.Apply(meshes[index]);
                b.Clear();
                basePos[index] = centre;
                part[index].localPosition = centre;
                part[index].gameObject.SetActive(true);
            }

            void Place(int i, Vector3 p, Quaternion q) => part[i].SetLocalPositionAndRotation(p, q);

            void Spin(int i, float angle, Vector3 axis) =>
                part[i].localRotation = Quaternion.AngleAxis(angle, axis);

            void B(float x, float y, float z, float w, float h, float l, Color c, float roll = 0) =>
                b.Box(new(x, y, z), new(w, h, l), c, Quaternion.AngleAxis(roll, forward));

            void Rod(Vector3 from, Vector3 to, float radius, Color c, int sides = 6) =>
                b.Tube(from, to, radius, radius, c, sides);

            void Engine(Vector3 source, float strength = .42f) =>
                scene.MotorAt(Motor.Diesel, anchor + source, Vector3.zero, strength);

            int Rate(int slot, float rate)
            {
                if (phase > 143 || phase < -48)
                    return 0;
                pulse[slot] += Min(scene.deltaTime, .0667f) * rate * (scene.detail == 0 ? .58f : 1);
                int n = (int)pulse[slot];
                pulse[slot] -= n;
                return n;
            }

            void Puff(Vector3 from, Vector3 v, Color tint, float extent, float life = .76f, bool hard = false) =>
                scene.fumes.Plume(anchor + from, v, tint, extent, life, hard);

            // A plane with uneven shores, parallel glints and a ring of
            // wind pennants. On secret stages these are built into the tile.
            void Basin(bool snow)
            {
                var pool = snow ? Ice : Hex(0xffdda1);
                Pond(pool, 14, 31);
                for (int k = -1; k <= 1; k += 2)
                for (int n = -1; n <= 1; n++)
                {
                    var p = new Vector3(k * 11.2f, .09f, n * 18);
                    b.Tube(p, p + up * 2.7f, .071f, .054f, Steel, 5);
                    b.Box(p + up * 2.2f, new(.12f, .8f, .59f), k < 0 ? Gold : Stripe);
                }
            }

            void Pond(Color colour, float w, float d)
            {
                Vector3 prev = default;
                Vector3 hub = up * .079f;
                for (int i = 0; i <= 36; i++)
                {
                    float a = PI * i / 18;
                    var pt =
                        hub + new Vector3(Cos(a) * (w + .51f * Cos(a * 7)), 0, Sin(a) * (d + .85f * Sin(a * 5)));
                    if (i > 0)
                        b.Tri(hub, pt, prev, colour * (.984f + .014f * Sin(3 * i)));
                    prev = pt;
                }
                for (int k = 0; k < 16; k++)
                    B(
                        w * .64f * Sin(k * 1.14f),
                        .092f,
                        d * .68f * Cos(k * .75f),
                        .12f,
                        .016f,
                        1.36f + Abs(Sin(k)) * 2.2f,
                        Color.Lerp(colour, White, .38f)
                    );
            }

            void Barrier(float x, float z, float z2, Color colour)
            {
                int n = Max(1, CeilToInt(Abs(z - z2) / 4));
                for (int i = 0; i <= n; i++)
                {
                    float t = Lerp(z, z2, (float)i / n);
                    B(x, .74f, t, .19f, 1.54f, .19f, colour);
                    B(x, 1.38f, t, .2f, .21f, .2f, cream);
                }
                for (int j = 0; j < 2; j++)
                    B(x, .53f + j * .67f, (z + z2) * .5f, .14f, .15f, Abs(z - z2), colour);
            }
        }
    }
}
