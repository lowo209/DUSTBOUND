using System;
using System.Text;
using Dustbound;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

public class Handling : IGround
{
    Surface s;
    bool split;
    float seam;

    public Surface Sample(Vector3 p) => split && p.x > seam ? Surface.Grass : s;

    const float dt = .01f;
    static Vector3 start = new Vector3(0, 1200, 0);

    public static string Measure()
    {
        var report = new StringBuilder();
        var library = UnityEditor.AssetDatabase.LoadAssetAtPath<RallyTuning>(
            "Assets/Dustbound/Resources/Handling.asset"
        );
        bool temporary = !library;
        if (!library)
            library = ScriptableObject.CreateInstance<RallyTuning>();
        var road = new GameObject("Test path");
        road.layer = RallyCar.RoadLayer;
        road.transform.position = start - Vector3.up;
        road.AddComponent<BoxCollider>().size = new Vector3(1500, 2, 1500);
        var original = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        GameObject go = null;
        try
        {
            var map = new Handling();
            for (int i = 0; i < library.cars.Length; i++)
            {
                go = new GameObject("Chassis");
                var car = go.AddComponent<RallyCar>();
                car.Prepare(library, i, map);
                car.body.interpolation = RigidbodyInterpolation.None;
                void reset(Surface kind, float velocity = 0)
                {
                    map.s = kind;
                    map.split = false;
                    car.Place(start, Quaternion.identity);
                    Physics.SyncTransforms();
                    car.body.linearVelocity = new Vector3(0, 0, velocity);
                }
                void tick(float x, float y, float b = 0, float h = 0)
                {
                    car.Step(new DriveInput(x, y, b, h), dt);
                    Physics.Simulate(dt);
                    if (!float.IsFinite(car.speed) || car.body.position.y < 1199 || car.body.position.y > 1201)
                        throw new Exception("Stability failure");
                }
                if (i == 0)
                {
                    float shortest = 0;
                    foreach (Surface kind in Enum.GetValues(typeof(Surface)))
                    {
                        reset(kind);
                        for (int n = 0; n < 500; n++)
                            tick(0, 1);
                        float kph = car.speed * 3.6f;
                        reset(kind, 20);
                        int ticks = 0;
                        do
                        {
                            tick(0, 0, 1);
                        } while (car.speed > .45f && ++ticks < 1000);
                        if (kind == Surface.Asphalt)
                            shortest = car.body.position.z;
                        else if (car.body.position.z <= shortest || ticks >= 1000)
                            throw new Exception("Unexpected stopping distance " + kind);
                        report.AppendLine($"{kind}: {kph:F1} km/h at 5s, 72-0 {car.body.position.z:F1}m");
                    }
                    reset(Surface.Asphalt, 15);
                    map.split = true;
                    for (int n = 0; n < 55; n++)
                        tick(0, 0, 1);
                    report.AppendLine(
                        $"Split {car.wheels[0].surface}/{car.wheels[1].surface}, yaw {Mathf.DeltaAngle(0, car.body.rotation.eulerAngles.y):F2}"
                    );
                }
                reset(Surface.Asphalt);
                int runUp = 0;
                do
                {
                    tick(0, 1);
                    runUp++;
                } while (car.speed * 3.6f < 100 && runUp < 2000);
                if (runUp == 2000)
                    throw new Exception("Car could not reach 100 km/h.");
                reset(Surface.Gravel);
                float best = 0;
                for (int n = 0; n < 600; n++)
                    tick(0, 1);
                float accel = car.speed * 3.6f;
                reset(Surface.Gravel, 18);
                for (int n = 0; n < 340; n++)
                {
                    tick(
                        n < 58 ? .83f
                            : n < 105 ? -.48f
                            : 0,
                        n < 45 ? .28f : .77f,
                        0,
                        n > 12 && n < 44 ? 1 : 0
                    );
                    best = Max(best, Abs(car.angle));
                }
                float carExit = car.angle;
                report.AppendLine(
                    $"{car.spec.name} asphalt 0-100 {dt * runUp:F2}s, gravel 6s {accel:F1} km/h, drift {best:F1}, exit {car.angle:F1}, {car.speed * 3.6f:F1} km/h, heading {DeltaAngle(0, car.body.rotation.eulerAngles.y):F0}"
                );
                Object.DestroyImmediate(go);
                if (best < 22 || best > 72 || Abs(carExit) > 6)
                    throw new Exception("Unstable drift recovery");
            }
            // Repeat identical mixed-surface launches with and without the differential.
            // Keep each side on a fixed surface even if the car yaws away from the seam.
            float openSpeed = 0;
            for (int k = 0; k < 2; k++)
            {
                go = new GameObject("Mixed traction");
                var car = go.AddComponent<RallyCar>();
                car.Prepare(library, 0, map, k == 0 ? 0 : 32);
                car.body.interpolation = RigidbodyInterpolation.None;
                map.s = Surface.Asphalt;
                map.split = true;
                car.Place(start, Quaternion.identity);
                Physics.SyncTransforms();
                float share = 0;
                for (int n = 0; n < 100; n++)
                {
                    map.seam = car.body.position.x;
                    car.Step(new DriveInput(0, .61f), dt);
                    float sum = 0;
                    foreach (var wheel in car.wheels)
                        sum += wheel.driveShare;
                    if (Abs(1 - sum) > .0001f)
                        throw new Exception("Lost drive torque");
                    share += car.wheels[0].driveShare / 100;
                    Physics.Simulate(dt);
                }
                if (k == 0)
                    openSpeed = car.speed;
                else if (car.speed <= openSpeed)
                    throw new Exception("No improvement in mixed-traction launch");
                report.AppendLine($"Split launch LSD={k} left share {share:P1}, at 1s {car.speed * 3.6f:F1} km/h");
                if (k == 0 ? Abs(share - .5f) > .001f : share < .55f)
                    throw new Exception("Unexpected torque bias");
                Object.DestroyImmediate(go);
            }
            return report.ToString();
        }
        finally
        {
            if (go)
                Object.DestroyImmediate(go);
            Object.DestroyImmediate(road);
            if (temporary)
                Object.DestroyImmediate(library);
            Physics.simulationMode = original;
        }
    }
}
