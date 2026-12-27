using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed class FollowRig
    {
        public Camera camera;
        public int mode;
        public float scale = 1,
            fov = 56;
        public float orbit,
            tilt,
            zoom;
        Transform t;
        Vector3 heading,
            focus;
        float slope,
            lift,
            apex;
        float clearance = 1;
        int previousRig = -1;
        public float lookAhead = .64f;
        public Highway route;
        public RaceTrack circuit;
        public Fork line;
        public Flight jump;
        public Location location;

        public FollowRig(Camera view)
        {
            camera = view;
            t = view.transform;
            view.nearClipPlane = .075f;
            view.farClipPlane = 1700;
        }

        public void Follow(RallyCar car, float dt, bool snap = false)
        {
            var tr = car.transform;
            float km = Clamp01(car.speed / 48);
            Vector3 h = Vector3.ProjectOnPlane(tr.forward, Vector3.up).normalized;
            if (h.sqrMagnitude < .01f)
                h = Vector3.forward;
            Vector3 vel = Vector3.ProjectOnPlane(car.body.linearVelocity, Vector3.up);
            var road = Vector3.Slerp(h, vel.normalized, InverseLerp(2, 12, car.forward) * .58f);
            var desired = tr.position;
            if (snap)
            {
                apex = 0;
                heading = road;
                focus = desired;
                slope = tr.forward.y;
                lift = 0;
            }
            heading = Vector3.Slerp(heading, road, 1 - Exp(-dt * 7.1f));
            var up = Vector3.up;
            float delta = desired.y - focus.y;
            focus = desired;
            focus.y -= Clamp(delta * Exp(-dt * 10), -.42f, .42f);
            float grade = Clamp(car.planted > 1 ? -Vector3.Dot(car.up, heading) : 0, -.22f, .22f);
            slope = Lerp(slope, car.body.isKinematic ? tr.forward.y : grade, 1 - Exp(-dt * 5.2f));
            lift = Lerp(lift, car.landing * .14f - car.impact * .14f, 1 - Exp(-dt * 15));
            bool rear = Controls.Rear;
            int rig = rear ? 4 : mode;
            if (snap || rig != previousRig)
                clearance = 1;
            previousRig = rig;
            if (mode == 3 && !rear)
            {
                t.position = tr.TransformPoint(0, car.spec.height * .87f, car.spec.wheelbase * .35f);
                t.rotation =
                    Quaternion.LookRotation(Vector3.Slerp(tr.forward, h, .25f), Vector3.Slerp(tr.up, up, .5f))
                    * Quaternion.Euler(2, 0, 0);
                camera.fieldOfView = fov + 10 + km * 6;
                return;
            }
            float setback =
                rear ? 6.9f
                : mode == 2 ? 10.3f
                : mode == 1 ? 5.39f
                : 7.58f;
            float height =
                rear ? 2.74f
                : mode == 2 ? 6.6f
                : mode == 1 ? 2.04f
                : 3.04f;
            float d = (setback + (rear ? 0 : km * .92f)) * scale;
            float y = (height + (rear ? 0 : km * .54f)) * scale;
            // Use the runway to lift the chase camera before take-off. Keep the
            // horizon stable and let the driver see the chasm and landing together.
            var flight = route?.plan.card?.Nearby((int)location.distance) ?? jump;
            float reveal = 0;
            if (flight.Active && !rear && mode != 1)
            {
                float approach = location.distance - flight.at;
                reveal =
                    SmoothStep(0, 1, (approach + 58) / 64f)
                    * (1 - SmoothStep(0, 1, (approach - flight.gap * .68f) / 71f))
                    * (mode == 2 ? .59f : 1);
                // The short railway gap passes underneath the car quickly.
                // Keep both the moving train and the landing in the chase view.
                bool rail = flight.theme == 0;
                d += reveal * (rail ? 4.12f : 2.17f);
                y += reveal * (rail ? 8.3f : 5.34f);
            }
            var behind = rear ? -h : heading;
            camera.fieldOfView = fov + (rig == 2 ? -6 : 0) + km * 6;

            // Reserve the bottom of the view for the tyre contact patch and hints.
            // A narrower lens needs more room behind a long car. Calculate the
            // framing in the road plane rather than reacting to individual bumps.
            float tail = car.spec.length * .5f + .06f;
            float bottomAngle = Atan(.705f * Tan(camera.fieldOfView * .5f * Deg2Rad));
            float pitchLimit = (rig == 2 ? 29 : 13) * Deg2Rad;
            if (rig == 1)
                d += (car.spec.length - 3.74f) * .5f;
            d = Max(d, tail + y / Tan(bottomAngle + pitchLimit));
            Vector3 eye = focus - behind * d + up * (y + (rear ? 1 : -1) * slope * d * (1 - reveal) + lift);
            Vector3 anchor = desired + up * 1.2f;
            Vector3 dir = eye - anchor;
            float available = 1;
            if (
                Physics.SphereCast(
                    anchor,
                    .19f,
                    dir.normalized,
                    out var hit,
                    dir.magnitude,
                    (1 << 8) | (1 << 9),
                    QueryTriggerInteraction.Ignore
                )
            )
                available = Clamp01(Max(1, hit.distance - .12f) / Max(.01f, dir.magnitude));
            // Retract at once to avoid passing through a tree. Ease out after clearing it.
            clearance = Min(available, Lerp(clearance, available, 1 - Exp(-dt * 9)));
            if (clearance < .9999f)
                eye = anchor + dir * clearance;
            t.position = eye;
            // Look a short way into a corner, without tethering the camera to the centreline.
            float activity = InverseLerp(2, 15, car.forward);
            float bias = 0;
            if ((route != null || circuit != null) && activity > 0 && Abs(location.offset) < location.half + 2)
            {
                float station = location.distance + Clamp(car.speed * .96f, 9, 38);
                Vector3 ahead =
                    route != null
                        ? route.Point(station) - location.p
                        : circuit.Guide(station, line) - circuit.Guide(location.distance, line);
                bias = Clamp(Vector3.Dot(Vector3.Cross(up, heading), ahead.normalized) * 4, -1.15f, 1.15f);
            }
            float steerBias = car.steer * .58f;
            float aim = activity * lookAhead * (bias + steerBias * 1.52f) * (mode == 1 ? .61f : 1);
            apex = Lerp(apex, aim, 1 - Exp(-dt * 4.8f));
            var target =
                focus
                + heading * (mode == 2 ? 4.5f : 4.08f)
                + up * (1.22f + slope * 4.08f * (1 - reveal) - reveal * (flight.theme == 0 ? 3.8f : 2.36f))
                + Vector3.Cross(up, heading) * apex;
            if (rear)
                target = focus + behind * 3.47f + up * (1.15f - slope * 3.47f);
            float tailDistance = d - tail;
            float relativeHeight = y - (rear ? -slope : slope) * tailDistance;
            float dip = Atan2(relativeHeight, tailDistance) - bottomAngle;
            float horizontal = Vector3.ProjectOnPlane(target - eye, up).magnitude;
            target.y = Min(target.y, eye.y - Tan(dip) * horizontal);
            t.rotation = Quaternion.LookRotation(target - eye, up);
        }

        public void ShiftOrigin(Vector3 delta)
        {
            focus += delta;
            t.position += delta;
        }

        public void BeginPhoto()
        {
            orbit = t.eulerAngles.y;
            tilt = DeltaAngle(0, t.eulerAngles.x);
            zoom = camera.fieldOfView;
        }

        public void Photo(Vector3 car, float dt)
        {
            var m = Controls.Mouse;
            var p = Controls.Pad;
            Vector2 look = m != null && m.rightButton.isPressed ? m.delta.ReadValue() * .14f : Vector2.zero;
            if (p != null)
                look += p.rightStick.ReadValue() * dt * 90;
            orbit += look.x;
            tilt = Clamp(tilt - look.y, -87, 87);
            float Axis(UnityEngine.InputSystem.Key plus, UnityEngine.InputSystem.Key minus) =>
                (Controls.Held(plus) ? 1 : 0) - (Controls.Held(minus) ? 1 : 0);
            t.rotation = Quaternion.Euler(tilt, orbit, 0);
            var move = new Vector3(
                Axis(UnityEngine.InputSystem.Key.D, UnityEngine.InputSystem.Key.A),
                Axis(UnityEngine.InputSystem.Key.E, UnityEngine.InputSystem.Key.Q),
                Axis(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.S)
            );
            if (p != null)
                move += new Vector3(
                    p.leftStick.x.ReadValue(),
                    p.rightTrigger.ReadValue() - p.leftTrigger.ReadValue(),
                    p.leftStick.y.ReadValue()
                );
            t.position =
                car
                + Vector3.ClampMagnitude(
                    t.position
                        + t.rotation * move * dt * (Controls.Held(UnityEngine.InputSystem.Key.LeftShift) ? 18 : 5)
                        - car,
                    90
                );
            zoom = Clamp(
                zoom
                    - (m != null ? m.scroll.y.ReadValue() * .024f : 0)
                    + dt
                        * 32
                        * (
                            (p != null && p.leftShoulder.isPressed ? 1 : 0)
                            - (p != null && p.rightShoulder.isPressed ? 1 : 0)
                        ),
                16,
                88
            );
            camera.fieldOfView = zoom;
        }
    }
}
