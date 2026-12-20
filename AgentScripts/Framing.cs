using Dustbound;
using UnityEngine;
using static UnityEngine.Mathf;

// Test the centre and outer edges of the bumper on flat, uphill and downhill starts.
// A disabled camera and a kinematic car avoid changing the active scene's rendering.
public static class Framing
{
    // Test the production orbit against the actual shed mesh and project the
    // selected vehicle's shell and wheel bounds. The shed has no live colliders.
    public static string Workshop()
    {
        var g = Object.FindAnyObjectByType<DustGame>();
        if (!g || g.page != Page.Home || g.InRun)
            throw new System.Exception("Run from Home");
        var cam = g.rig.camera;
        var bay = g.bay;
        int original = g.preview;
        var orbit = new Vector3(bay.angle, bay.pitch, bay.distance);
        var late = (System.Action)
            typeof(DustGame)
                .GetMethod(
                    "LateUpdate",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
                )
                .CreateDelegate(typeof(System.Action), g);
        var test = new GameObject("Garage occlusion test");
        var collider = test.AddComponent<MeshCollider>();
        collider.sharedMesh = bay.root.GetComponentInChildren<MeshFilter>(true).sharedMesh;
        int total = 0,
            blocked = 0;
        float minX = 1,
            maxX = 0,
            minY = 1,
            maxY = 0;
        string worst = "";
        try
        {
            g.Switch(Page.Garage);
            Physics.SyncTransforms();
            for (int car = 0; car < Career.Fleet; car++)
            {
                g.preview = car;
                g.Preview();
                var root = (Transform)
                    typeof(DustGame)
                        .GetField(
                            "podium",
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
                        )
                        .GetValue(g);
                var b = new Bounds(root.position, Vector3.zero);
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                    b.Encapsulate(renderer.bounds);
                var corners = new Vector3[9];
                corners[8] = b.center;
                for (int i = 0; i < 8; i++)
                    corners[i] =
                        b.center
                        + Vector3.Scale(
                            b.extents,
                            new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)
                        );
                foreach (float aspect in new[] { 4f / 3, 16f / 10, 16f / 9, 3440f / 1440, 3438f / 1361 })
                foreach (float zoom in new[] { .92f, 1, 1.24f })
                foreach (float pitch in new[] { 4.7f, 12, 39 })
                    for (int angle = 0; angle < 360; angle += 15)
                    {
                        cam.aspect = aspect;
                        bay.angle = angle;
                        bay.pitch = pitch;
                        bay.distance = zoom;
                        late();
                        Vector3 eye = cam.transform.position;
                        foreach (var end in corners)
                        {
                            var ray = new Ray(eye, end - eye);
                            if (collider.Raycast(ray, out var hit, Vector3.Distance(eye, end)))
                                blocked++;
                            var v = cam.WorldToViewportPoint(end);
                            minX = Min(minX, v.x);
                            minY = Min(minY, v.y);
                            maxY = Max(maxY, v.y);
                            if (v.x > maxX)
                            {
                                maxX = v.x;
                                worst =
                                    $"{g.machine.name} aspect={aspect:F2} angle={angle} pitch={pitch} zoom={zoom}";
                            }
                        }
                        total++;
                    }
            }
            var report =
                $"{total} orbits. Blocked sight lines {blocked}. Vehicle x {minX:F3} to {maxX:F3}, y {minY:F3} to {maxY:F3}. Furthest right at {worst}.";
            if (blocked > 0 || minX < .35f || maxX > .99f || minY < .035f || maxY > .972f)
                throw new System.Exception(report);
            return report;
        }
        finally
        {
            cam.ResetAspect();
            bay.angle = orbit.x;
            bay.pitch = orbit.y;
            bay.distance = orbit.z;
            g.preview = original;
            g.Preview();
            g.Switch(Page.Home);
            Object.DestroyImmediate(test);
        }
    }

    public static string Check()
    {
        var setup = UnityEditor.AssetDatabase.LoadAssetAtPath<RallyTuning>(
            "Assets/Dustbound/Resources/Handling.asset"
        );
        var node = new GameObject("Frame check");
        var camera = node.AddComponent<Camera>();
        camera.enabled = false;
        var rig = new FollowRig(camera);
        float minMargin = 1,
            maxTop = 0,
            minSide = 1;
        string worst = "";
        int total = 0;
        GameObject go = null;
        try
        {
            for (int carIndex = 0; carIndex < Career.Fleet; carIndex++)
            {
                go = new GameObject("Test chassis");
                var car = go.AddComponent<RallyCar>();
                car.Prepare(setup, carIndex, null);
                car.body.isKinematic = true;
                var m = car.spec;
                foreach (float aspect in new[] { 4f / 3, 16f / 10, 16f / 9, 3440f / 1440, 3438f / 1361 })
                foreach (float incline in new[] { -10f, 0f, 10f })
                foreach (float scale in new[] { .8f, 1f, 1.3f })
                foreach (float lens in new[] { 44f, 56f, 78f })
                    for (int mode = 0; mode < 3; mode++)
                    {
                        camera.aspect = aspect;
                        car.Place(new Vector3(0, 3200, 0), Quaternion.Euler(incline, 0, 0));
                        rig.mode = mode;
                        rig.fov = lens;
                        rig.scale = scale;
                        rig.Follow(car, .02f, true);
                        for (int i = -1; i <= 1; i++)
                        {
                            var bumper = car.transform.TransformPoint(m.track * .5f * i, .01f, -.5f * m.length);
                            var roof = car.transform.TransformPoint(m.track * .45f * i, m.height, .1f);
                            var foot = camera.WorldToViewportPoint(bumper);
                            var head = camera.WorldToViewportPoint(roof);
                            if (foot.z <= 0 || head.z <= 0)
                                throw new System.Exception("Camera inside chassis");
                            if (foot.y < minMargin)
                            {
                                minMargin = foot.y;
                                worst = $"{m.name} mode={mode} lens={lens} slope={incline} distance={scale}";
                            }
                            minSide = Min(minSide, Min(foot.x, 1 - foot.x));
                            maxTop = Max(maxTop, head.y);
                        }
                        total++;
                    }
                Object.DestroyImmediate(go);
            }
            var report =
                $"{total} setups. Lowest bumper {minMargin:P1}. Highest roof {maxTop:P1}. Side clearance {minSide:P1}. Minimum at {worst}.";
            if (minMargin < .085f || maxTop > .9f || minSide < .03f)
                throw new System.Exception(report);
            return report;
        }
        finally
        {
            if (go)
                Object.DestroyImmediate(go);
            Object.DestroyImmediate(node);
        }
    }
}
