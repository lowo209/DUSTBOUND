using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // One suspension query per wheel. The chassis and all impacts are resolved by PhysX.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RallyCar : MonoBehaviour
    {
        public struct Wheel
        {
            public Surface surface;
            public Incident patch;
            public float coverage;
            public Rubber tyre;
            public Vector3 contact,
                normal;
            public bool grounded;
            public float extension,
                slip,
                spin,
                steering,
                roll,
                load,
                driveShare;
        }

        public const int RoadLayer = 8;

        [System.NonSerialized]
        public Wheel[] wheels = new Wheel[4];
        public Rigidbody body { get; private set; }
        public Machine spec { get; private set; }
        public IGround ground;
        public float wet,
            sensitivity = 1,
            assist = .75f,
            damage,
            rain;

        [System.NonSerialized]
        public BodyDirt dirt;
        public float grime => dirt.Level;
        public bool damageOn;
        public float speed,
            forward,
            sideways,
            angle,
            steer,
            rpm,
            throttle,
            hand,
            braking,
            ride;
        public int gear,
            planted;
        public float shift,
            airborne,
            landing,
            impact;
        public System.Action<float> Hit;
        public System.Action<Vector3, Vector3, float> Contacted;
        public Vector3 up;
        RallyTuning library;
        float boost,
            reversing,
            impactDelay;
        int parts;

        public Vector3 Hub(int i) =>
            new Vector3(
                (i % 2 == 0 ? -.5f : .5f) * spec.track,
                spec.radius,
                (i < 2 ? .5f : -.5f) * spec.wheelbase
            );

        public void Prepare(RallyTuning tuning, int index, IGround map, int upgrades = 0, float lift = 0)
        {
            library = tuning;
            parts = upgrades;
            spec = tuning.cars[index].Tune(parts);
            ground = map;
            ride = lift;
            body = GetComponent<Rigidbody>();
            body.mass = spec.mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearDamping = 0;
            body.angularDamping = .22f;
            body.maxAngularVelocity = 6;
            var lower = gameObject.AddComponent<BoxCollider>();
            float clearance = spec.radius * .51f;
            lower.size = new Vector3(spec.track + .12f, .51f, spec.length - .10f);
            lower.center = new Vector3(0, clearance + .255f, 0);
            var roof = gameObject.AddComponent<BoxCollider>();
            roof.size = new Vector3(spec.track * .88f, spec.height - .69f, spec.length * .52f);
            roof.center = new Vector3(0, (spec.height + .61f) * .5f, -.21f);
            body.centerOfMass = new Vector3(
                0,
                .40f + lift * .48f + (spec.radius - .32f) * .84f,
                spec.drive == Drive.FWD ? .105f : 0
            );
            body.inertiaTensorRotation = Quaternion.identity;
            body.inertiaTensor =
                spec.mass * new Vector3(spec.wheelbase * .51f, .72f + spec.wheelbase * .29f, .42f);
        }

        public void Place(Vector3 at, Quaternion facing)
        {
            body.position = at + facing * Vector3.up * (ride + .065f);
            body.rotation = facing;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(body.position, body.rotation);
            steer =
                hand =
                boost =
                airborne =
                landing =
                impact =
                braking =
                shift =
                angle =
                speed =
                forward =
                sideways =
                throttle =
                reversing =
                    0;
            rpm = 1040;
            gear = 1;
            planted = 0;
            up = facing * Vector3.up;
            for (int i = 0; i < 4; i++)
                wheels[i] = default;
            impactDelay = .3f;
        }

        // Keep the interpolated chassis, contacts and camera in the same local frame.
        public void ShiftOrigin(Vector3 delta)
        {
            var target = body.position + delta;
            body.position = target;
            transform.SetPositionAndRotation(target, body.rotation);
            for (int i = 0; i < 4; i++)
                wheels[i].contact += delta;
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.gameObject.layer == RoadLayer || impactDelay > 0)
                return;
            float kick = c.impulse.magnitude / spec.mass;
            if (kick < 1.6f || c.contactCount == 0)
                return;
            Vector3 point = Vector3.zero,
                normal = Vector3.zero;
            for (int i = 0; i < c.contactCount; i++)
            {
                var contact = c.GetContact(i);
                point += contact.point;
                normal += contact.normal;
            }
            Impact(point / c.contactCount, normal.normalized, kick);
        }

        public void Impact(Vector3 point, Vector3 normal, float kick, bool loose = false)
        {
            if (impactDelay > 0 || kick < 1.6f)
                return;
            // A bale or loose rock may be followed by a solid impact a few metres later.
            impactDelay = loose ? .14f : .42f;
            impact = Clamp01(kick * .07f);
            if (damageOn)
                damage = Clamp01(damage + Max(0, kick - 3) * .016f);
            Contacted?.Invoke(point, normal, kick);
            Hit?.Invoke(kick);
        }

        // Use the last complete contact pair for both wheels. With the optional
        // limited-slip differential the better loaded tyre gets more of the
        // same axle torque. The bias is bounded even when a wheel lifts.
        float TorqueBias(int index)
        {
            if ((parts & 32) == 0)
                return 0;
            ref var l = ref wheels[index];
            ref var r = ref wheels[index + 1];
            float left = l.load * l.tyre.longitudinal * (1 - .45f * l.spin);
            float right = r.load * r.tyre.longitudinal * (1 - .45f * r.spin);
            return Clamp((left - right) / Max(.1f, left + right), -.52f, .52f);
        }

        public void Step(DriveInput input, float dt)
        {
            var rot = body.rotation;
            Vector3 right = rot * Vector3.right,
                nose = rot * Vector3.forward,
                top = rot * Vector3.up;
            var v = body.linearVelocity;
            forward = Vector3.Dot(v, nose);
            sideways = Vector3.Dot(v, right);
            speed = Sqrt(forward * forward + sideways * sideways);
            float absF = Abs(forward),
                yaw = Vector3.Dot(body.angularVelocity, top);
            float slipAngle = Atan2(sideways, Max(2.4f, absF));
            angle = slipAngle * Rad2Deg;
            float correction = Sign(input.steer) != Sign(steer) ? 1.65f : 1;
            steer = MoveTowards(
                steer,
                input.steer,
                spec.response * dt * sensitivity * correction * (absF < 7 ? 1.52f : 1)
            );
            hand = MoveTowards(hand, input.hand, dt * (input.hand > 0 ? 7 : 2.7f));
            float turnLimit = spec.steer / (1 + .0078f * absF * absF);
            float turn = steer * Max(4.5f, turnLimit);
            // Countersteer assistance retains authority to unwind a slide even at high speed.
            turn += Clamp(angle, -34, 34) * assist * .38f * InverseLerp(2, 12, forward);
            if (steer * angle > 0 && forward > 1)
                turn += steer * Min(Abs(angle) * .29f, 13);
            turn = Clamp(turn, -spec.steer, spec.steer);
            if (input.brake > .1f && forward < .6f)
                reversing += dt;
            else
                reversing = 0;
            bool reverse = reversing > .22f || forward < -.75f && input.brake > 0;
            throttle = reverse ? -input.brake : input.gas;
            braking = reverse ? 0 : input.brake;
            if (forward < -.7f && input.gas > .1f)
            {
                braking = input.gas;
                throttle = 0;
            }
            boost = MoveTowards(boost, Abs(throttle), dt * (Abs(throttle) > boost ? 1.9f : 3.3f));
            landing = Max(0, landing - dt * 2.7f);
            impact = Max(0, impact - dt * 2);
            impactDelay -= dt;
            shift = Max(0, shift - dt);
            float vmax = spec.vmax / 3.6f;
            float power = spec.hp * 670 / spec.mass;
            float thrust = Min(spec.launch, power / Max(absF, 4)) * Lerp(1 - spec.boost, 1, boost);
            thrust *=
                Clamp01((vmax - forward) / 3.3f) * (shift > .07f ? .57f : 1) * (damageOn ? 1 - .25f * damage : 1);
            if (throttle < 0)
                thrust = 4.5f * Clamp01((10 + forward) / 2);
            float quarter = spec.mass * .25f;
            Vector3 sum = Vector3.zero;
            planted = 0;
            float spin = 0;
            float frontBias = TorqueBias(0),
                rearBias = TorqueBias(2);
            // Each contact owns its surface blend, normal force and friction ellipse.
            for (int i = 0; i < 4; i++)
            {
                ref Wheel w = ref wheels[i];
                bool front = i < 2;
                float bias = front ? frontBias : rearBias;
                w.driveShare =
                    .5f * (front ? spec.frontSplit : 1 - spec.frontSplit) * (i % 2 == 0 ? 1 + bias : 1 - bias);
                Vector3 hub = body.position + rot * Hub(i);
                float origin = spec.radius + .46f;
                Vector3 start = hub + top * .46f;
                w.steering = front ? turn : 0;
                w.grounded = false;
                w.patch = Incident.None;
                w.coverage = 0;
                w.load = 0;
                if (
                    Vector3.Dot(top, Vector3.up) > .23f
                    && Physics.Raycast(
                        start,
                        -top,
                        out RaycastHit hit,
                        origin + ride + spec.travel,
                        1 << RoadLayer,
                        QueryTriggerInteraction.Ignore
                    )
                )
                {
                    planted++;
                    w.grounded = true;
                    w.contact = hit.point;
                    w.normal = hit.normal;
                    sum += hit.normal;
                    Encounter zone = default;
                    w.surface = ground is Highway road
                        ? road.Contact(hit.point, out zone, out w.coverage)
                        : ground.Sample(hit.point);
                    if (w.coverage > 0)
                        w.patch = zone.kind;
                    Rubber target = library.surfaces[(int)w.surface];
                    zone.Tyre(ref target, w.coverage);
                    if (w.tyre.cornering == 0)
                        w.tyre = target;
                    w.tyre.Blend(in target, 1 - Exp(-dt * 17));
                    var mat = w.tyre;
                    w.extension = Clamp(hit.distance - origin, -.17f, spec.travel + ride);
                    Vector3 vel = body.GetPointVelocity(hit.point);
                    float bump =
                        mat.roughness * .009f * Sin(hit.point.x * 7 + hit.point.z * 4.2f) * Min(1, speed * .08f);
                    float spring = (ride - w.extension + bump) * spec.spring;
                    float damper = -Vector3.Dot(vel, hit.normal) * spec.damper;
                    float load = Clamp(9.81f + spring + damper + library.aeroLoad * speed * speed, 0, 85);
                    w.load = load;
                    body.AddForceAtPosition(hit.normal * (load * quarter), hit.point);
                    var longitudinal =
                        Quaternion.AngleAxis(w.steering, hit.normal)
                        * Vector3.ProjectOnPlane(nose, hit.normal).normalized;
                    var lateral = Vector3.Cross(hit.normal, longitudinal);
                    float u = Vector3.Dot(vel, longitudinal),
                        l = Vector3.Dot(vel, lateral);
                    float drive = throttle * thrust * 4 * w.driveShare;
                    float brake =
                        braking * library.brakeStrength * ((parts & 8) != 0 ? 1.26f : 1) * (front ? 1.12f : .88f);
                    float lockRear = front ? 0 : hand;
                    brake += lockRear * library.handbrakeBite;
                    float coast = Abs(throttle) < .03f ? .58f : 0;
                    float resist = mat.drag * (1 + Min(.95f, speed * .019f)) + coast;
                    float request = drive - Clamp(u * 23, -brake - resist, brake + resist);
                    float grip = spec.grip * (1 - wet * (w.surface == Surface.Asphalt ? .26f : .16f));
                    float limit = Max(.05f, load * grip * (brake > .1f ? mat.braking : mat.longitudinal));
                    if ((parts & 8) != 0 && braking > .1f)
                        limit *= 1.09f;
                    float fx = Clamp(request, -limit, limit),
                        use = Abs(fx) / limit;
                    w.spin = Lerp(w.spin, Clamp01((Abs(drive) - limit) * .115f), dt * 10);
                    spin = Max(spin, w.spin);
                    float slip = Atan2(l, Max(4.6f, Abs(u)));
                    float slide = InverseLerp(.12f, .78f, Abs(slip));
                    float corner = mat.lateral * grip * Lerp(1, mat.slide, slide);
                    if (!front)
                        corner *= spec.rearBite * (1 - hand * .84f) * (1 - spec.boost * w.spin * .16f);
                    float reserve = Sqrt(Max(.12f, 1 - use * use * (braking > .2f ? .73f : .64f)));
                    float fy = -Clamp(slip * mat.cornering * 1.52f, -1, 1) * load * corner * reserve;
                    w.slip = Clamp01(Abs(slip) * 1.95f + w.spin * .4f + lockRear * .86f);
                    w.roll =
                        (
                            w.roll
                            + ((u + Sign(throttle) * w.spin * 7) * (1 - lockRear) * dt / spec.radius * Rad2Deg)
                        ) % 360;
                    body.AddForceAtPosition((longitudinal * fx + lateral * fy) * quarter, hit.point + top * .095f);
                    dirt.Roll(i, in w, dt * speed, rain);
                }
                else
                {
                    w.extension = MoveTowards(w.extension, spec.travel + ride, dt * 1.7f);
                    w.slip = w.spin = 0;
                }
            }
            if (planted > 0)
            {
                up = sum.normalized;
                if (airborne > .08f)
                    landing = Clamp01(airborne * 2);
                airborne = 0;
                float roadContact = planted * .25f;
                float yawTarget = Clamp(Tan(turn * Deg2Rad) * forward / spec.wheelbase, -1.34f, 1.34f);
                float excess = InverseLerp(11, 48, Abs(angle));
                float recover = Clamp(slipAngle, -1, 1) * excess * (3 + assist * 5) * InverseLerp(2, 10, forward);
                float align = (yawTarget - yaw) * (.7f + assist * .84f) * spec.balance;
                float pivot = hand * steer * InverseLerp(2, 12, forward) * 2.65f;
                body.AddTorque(
                    top * ((align + recover - yaw * excess * 1.25f + pivot) * roadContact * library.yawControl),
                    ForceMode.Acceleration
                );
                // Small anti-roll and anti-pitch dampers, only while supported.
                body.AddTorque(
                    -Vector3.ProjectOnPlane(body.angularVelocity, top) * (1.7f * roadContact),
                    ForceMode.Acceleration
                );
                if (speed < .37f && Abs(throttle) < .01f && planted >= 3)
                {
                    var creep = Vector3.ProjectOnPlane(v, up);
                    var slope = Vector3.ProjectOnPlane(Physics.gravity, up);
                    body.AddForce((-creep * 19 - slope) * InverseLerp(.37f, .12f, speed), ForceMode.Acceleration);
                }
            }
            else
            {
                airborne += dt;
                body.AddTorque(
                    Vector3.Cross(top, Vector3.up) * 3 - body.angularVelocity * 1.3f,
                    ForceMode.Acceleration
                );
            }
            body.AddForce(-v * (.00088f * v.magnitude), ForceMode.Acceleration);
            float relative = absF / vmax;
            int desired = forward < -.7f ? -1 : Clamp(1 + FloorToInt(relative * 5.35f), 1, 6);
            if (desired > gear && gear > 0 && shift == 0)
                shift = .13f;
            if (desired >= gear || desired < 1 || relative * 5.35f < gear - 1.10f || speed < 1)
                gear = desired;
            float ratio = relative * 5.35f / Max(1, gear);
            rpm = Lerp(
                rpm,
                Clamp(1000 + ratio * 6060 + spin * 1550 + Abs(throttle) * 530, 980, 8100),
                1 - Exp(-dt * 14)
            );
        }
    }
}
