using System;
using UnityEngine;

namespace Dustbound
{
    public enum Surface
    {
        Asphalt,
        Gravel,
        Dirt,
        Sand,
        Grass,
        Mud,
        Snow,
    }

    public enum Drive
    {
        FWD,
        RWD,
        AWD,
    }

    public enum Biome
    {
        Forest,
        Desert,
        Alpine,
        Snow,
        Meadow,
    }

    public enum Route
    {
        Scenic,
        Rally,
        Extreme,
    }

    public enum Weather
    {
        Clear,
        Overcast,
        Rain,
        Mist,
        Snow,
        Changing,
    }

    public enum Sun
    {
        Afternoon,
        Dawn,
        Sunset,
    }

    public enum EventType
    {
        FreeDrive,
        EndlessRally,
        TimeAttack,
        DriftChallenge,
    }

    [Serializable]
    public struct Rubber
    {
        public string name;
        public float longitudinal,
            lateral,
            braking,
            drag,
            cornering,
            roughness,
            slide;

        public Rubber(string n, float x, float y, float b, float d, float c, float r, float s)
        {
            name = n;
            longitudinal = x;
            lateral = y;
            braking = b;
            drag = d;
            cornering = c;
            roughness = r;
            slide = s;
        }

        public void Blend(in Rubber goal, float t)
        {
            longitudinal += (goal.longitudinal - longitudinal) * t;
            lateral += (goal.lateral - lateral) * t;
            braking += (goal.braking - braking) * t;
            drag += (goal.drag - drag) * t;
            cornering += (goal.cornering - cornering) * t;
            roughness += (goal.roughness - roughness) * t;
            slide += (goal.slide - slide) * t;
        }
    }

    [Serializable]
    public class Machine
    {
        public string name,
            category,
            character;
        public Drive drive;
        public int price;

        [Tooltip("Chassis mass in kg.")]
        public float mass;

        [Tooltip("Engine power before upgrades in hp.")]
        public float hp;

        [Tooltip("Low-speed acceleration demand in m/s². Grip may limit this.")]
        public float launch;

        [Tooltip("Gear-limited top speed in km/h.")]
        public float vmax;

        [Tooltip("Fraction of thrust that spools in over time."), Range(0, .8f)]
        public float boost;

        [Tooltip("Fraction of engine torque sent to the front axle."), Range(0, 1)]
        public float frontSplit;
        public float wheelbase,
            track,
            radius,
            length,
            height;

        [Tooltip("Maximum front steering angle at low speeds, in degrees.")]
        public float steer;

        [Tooltip("Rate of travel from neutral to full steering lock.")]
        public float response;

        [Tooltip("Scales grip across all surfaces.")]
        public float grip;

        [Tooltip("Rear lateral grip multiplier. Reduce to increase oversteer.")]
        public float rearBite;

        [Tooltip("Normalized spring rate per unit of sprung mass.")]
        public float spring;

        [Tooltip("Normalized suspension damping.")]
        public float damper;

        [Tooltip("Maximum wheel droop from equilibrium, in metres.")]
        public float travel;

        [Tooltip("Yaw response to steering input.")]
        public float balance;

        public Machine(
            string n,
            string c,
            string feel,
            Drive d,
            int cost,
            float kg,
            float power,
            float pull,
            float top,
            float turbo,
            float split,
            float wb,
            float tr,
            float r,
            float l,
            float h,
            float angle,
            float speed,
            float gc,
            float rear,
            float k,
            float damp,
            float droop,
            float calm
        )
        {
            name = n;
            category = c;
            character = feel;
            drive = d;
            price = cost;
            mass = kg;
            hp = power;
            launch = pull;
            vmax = top;
            boost = turbo;
            frontSplit = split;
            wheelbase = wb;
            track = tr;
            radius = r;
            length = l;
            height = h;
            steer = angle;
            response = speed;
            grip = gc;
            rearBite = rear;
            spring = k;
            damper = damp;
            travel = droop;
            balance = calm;
        }

        public Machine Tune(int parts)
        {
            var v = (Machine)MemberwiseClone();
            if ((parts & 1) != 0)
            {
                v.hp *= 1.14f;
                v.launch *= 1.09f;
                v.vmax *= 1.055f;
            }
            if ((parts & 2) != 0)
            {
                v.spring *= 1.13f;
                v.damper *= 1.16f;
                v.travel += .035f;
            }
            if ((parts & 4) != 0)
                v.grip *= 1.10f;
            if ((parts & 16) != 0)
            {
                v.mass *= .92f;
                v.launch /= .92f;
            }
            if ((parts & 32) != 0)
            {
                v.rearBite += .055f;
                v.balance += .09f;
                v.response *= 1.11f;
            }
            return v;
        }
    }

    [CreateAssetMenu(menuName = "Dustbound/Handling library")]
    public sealed class RallyTuning : ScriptableObject
    {
        [Tooltip("In Surface enum order. Drag is deceleration in m/s².")]
        public Rubber[] surfaces =
        {
            new Rubber("Asphalt", 1.33f, 1.42f, 1.43f, .16f, 10f, .00f, .90f),
            new Rubber("Gravel", 1.04f, 1.09f, 1.02f, .37f, 7.4f, .42f, .80f),
            new Rubber("Dirt", .92f, .91f, .88f, .54f, 6.1f, .5f, .77f),
            new Rubber("Sand", .76f, .76f, .77f, 1.85f, 5.6f, .24f, .74f),
            new Rubber("Grass", .74f, .64f, .69f, 1.10f, 4.7f, .73f, .70f),
            new Rubber("Mud", .57f, .62f, .60f, 1.52f, 4.5f, .95f, .65f),
            new Rubber("Snow", .65f, .59f, .54f, .45f, 3.8f, .17f, .74f),
        };
        public Machine[] cars =
        {
            new Machine(
                "KITE 16",
                "Compact hatch",
                "Light steering, forgiving on loose roads",
                Drive.FWD,
                0,
                955,
                162,
                8.35f,
                181,
                0,
                1,
                2.37f,
                1.48f,
                .315f,
                3.74f,
                1.43f,
                35,
                3.4f,
                1.04f,
                1.09f,
                209,
                19,
                .19f,
                1.02f
            ),
            new Machine(
                "RIVA S",
                "Classic coupe",
                "Rear-drive balance for long slides",
                Drive.RWD,
                700,
                1090,
                212,
                8.6f,
                206,
                .08f,
                0,
                2.54f,
                1.54f,
                .325f,
                4.28f,
                1.31f,
                38,
                3.85f,
                1.01f,
                .91f,
                226,
                18,
                .17f,
                .74f
            ),
            new Machine(
                "VANTA 4",
                "Rally sedan",
                "Planted through fast sweeping turns",
                Drive.AWD,
                1400,
                1320,
                286,
                9.25f,
                220,
                .15f,
                .46f,
                2.63f,
                1.59f,
                .34f,
                4.49f,
                1.43f,
                33,
                3.6f,
                1.09f,
                1.025f,
                248,
                21,
                .19f,
                .99f
            ),
            new Machine(
                "TEMPEST T",
                "Turbo special",
                "Late turbo surge, lively rear axle",
                Drive.RWD,
                2100,
                1050,
                331,
                11.4f,
                231,
                .52f,
                0,
                2.41f,
                1.62f,
                .34f,
                4.01f,
                1.35f,
                37,
                4.3f,
                1.06f,
                1.08f,
                251,
                19,
                .18f,
                .96f
            ),
            new Machine(
                "MESA X",
                "Trail buggy",
                "Long travel and low-end punch",
                Drive.AWD,
                2600,
                821,
                198,
                10.15f,
                174,
                .04f,
                .36f,
                2.59f,
                1.71f,
                .413f,
                3.86f,
                1.61f,
                39,
                3.15f,
                1.03f,
                1.04f,
                141,
                16,
                .31f,
                .89f
            ),
            new Machine(
                "ION RS",
                "Works prototype",
                "Rapid changes of direction, high grip",
                Drive.AWD,
                4200,
                1190,
                407,
                12.6f,
                256,
                .29f,
                .42f,
                2.65f,
                1.69f,
                .355f,
                4.45f,
                1.26f,
                32,
                4.55f,
                1.17f,
                1f,
                305,
                23,
                .16f,
                .98f
            ),
            new Machine(
                "KESTREL R",
                "Homologation coupe",
                "Featherweight with a playful rear axle",
                Drive.RWD,
                0,
                943f,
                290f,
                10.32f,
                225f,
                0.21f,
                0f,
                2.38f,
                1.64f,
                0.323f,
                4.14f,
                1.27f,
                37f,
                4.13f,
                1.08f,
                1.09f,
                245f,
                21f,
                0.2f,
                1.03f
            ),
            new Machine(
                "LYNX 4",
                "Expedition wagon",
                "Stable four-wheel drive and long travel",
                Drive.AWD,
                0,
                1280f,
                326f,
                10.82f,
                223f,
                0.15f,
                0.46f,
                2.7f,
                1.69f,
                0.374f,
                4.42f,
                1.55f,
                34f,
                3.8f,
                1.12f,
                1.045f,
                192f,
                19f,
                0.24f,
                0.98f
            ),
        };

        [Range(.2f, 2f)]
        public float yawControl = 1;
        public float brakeStrength = 15,
            handbrakeBite = 9.8f,
            aeroLoad = .0023f;
    }

    public interface IGround
    {
        Surface Sample(Vector3 at);
    }

    public struct DriveInput
    {
        public float steer,
            gas,
            brake,
            hand;

        public DriveInput(float s, float g, float b = 0, float h = 0)
        {
            steer = s;
            gas = g;
            brake = b;
            hand = h;
        }
    }
}
