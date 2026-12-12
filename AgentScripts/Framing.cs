using Dustbound;
using UnityEngine;
using static UnityEngine.Mathf;

// Test the centre and outer edges of the bumper on flat, uphill and downhill starts.
// A disabled camera and a kinematic car avoid changing the active scene's rendering.
public static class Framing
{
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
            for (int carIndex = 0; carIndex < 6; carIndex++)
            {
                go = new GameObject("Test chassis");
                var car = go.AddComponent<RallyCar>();
                car.Prepare(setup, carIndex, null);
                car.body.isKinematic = true;
                var m = car.spec;
                foreach (float aspect in new[] { 16f / 9, 3440f / 1440 })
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
