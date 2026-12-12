using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace Dustbound
{
    // One trajectory per course. Samples are expressed relative to the nearest
    // station, so crossing a floating-origin boundary never stretches the replay.
    public sealed class BestDrive
    {
        const int Signature = 0x44425432,
            MaxFrames = 12000;
        const float Interval = .1f;

        struct Frame
        {
            public float time,
                distance;
            public Vector3 offset;
            public Quaternion rotation;

            public Vector3 World(Highway road) => road.Point(distance) + offset;

            public void Write(BinaryWriter b)
            {
                b.Write(time);
                b.Write(distance);
                b.Write(offset.x);
                b.Write(offset.y);
                b.Write(offset.z);
                b.Write(rotation.x);
                b.Write(rotation.y);
                b.Write(rotation.z);
                b.Write(rotation.w);
            }

            public static Frame Read(BinaryReader b) =>
                new Frame
                {
                    time = b.ReadSingle(),
                    distance = b.ReadSingle(),
                    offset = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()),
                    rotation = new Quaternion(b.ReadSingle(), b.ReadSingle(), b.ReadSingle(), b.ReadSingle()),
                };
        }

        readonly List<Frame> now = new(1800);
        readonly DustGame game;
        readonly string file;
        readonly float[] target = new float[Itinerary.StageLength + 1];
        Frame[] previous;
        Coachwork ghost;
        Transform pose;
        Material ghostPaint,
            depth;
        int cursor;
        float next;
        public float delta { get; private set; }
        public bool Available => previous != null;
        public bool Visible => pose != null && pose.gameObject.activeSelf;

        public BestDrive(DustGame g, string profile)
        {
            game = g;
            file = Path.Combine(
                Path.GetDirectoryName(profile),
                Path.GetFileNameWithoutExtension(profile) + "-ghosts",
                g.run.course + ".dbt"
            );
            if (g.run.previousBest > 0 && File.Exists(file))
                Read(g);
        }

        void Read(DustGame g)
        {
            int car;
            try
            {
                using var r = new BinaryReader(File.OpenRead(file));
                if (r.ReadInt32() != Signature || Abs(r.ReadSingle() - g.run.previousBest) > .015f)
                    return;
                car = r.ReadInt32();
                int count = r.ReadInt32();
                if (count < 2 || count > MaxFrames || car < 0 || car >= g.handling.cars.Length)
                    return;
                var loaded = new Frame[count];
                int index = 0;
                for (int i = 0; i < count; i++)
                {
                    var a = i == 0 ? default : loaded[i - 1];
                    var b = Frame.Read(r);
                    if (
                        !(
                            b.time >= a.time
                            && b.time <= g.run.previousBest + .1f
                            && Abs(b.distance) < 50000
                            && b.offset.sqrMagnitude < 10000
                            && Abs(Quaternion.Dot(b.rotation, b.rotation) - 1) < .05f
                        )
                    )
                        return;
                    loaded[i] = b;
                    // Store the time of first arrival at each metre, including any penalties.
                    while (index <= Itinerary.StageLength && index <= b.distance)
                    {
                        target[index] = Lerp(a.time, b.time, InverseLerp(a.distance, b.distance, index));
                        index++;
                    }
                }
                if (index < Itinerary.StageLength)
                    return;
                previous = loaded;
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
            pose = new GameObject("Personal best").transform;
            ghost = new Coachwork(pose, g.handling.cars[car], car, g.career.outfits[car], g.lightRig);
            ghostPaint = new Material(Resources.Load<Shader>("Ghost"));
            depth = new Material(Resources.Load<Shader>("GhostDepth"));
            foreach (var mesh in pose.GetComponentsInChildren<MeshRenderer>())
            {
                var shell = new GameObject("Depth");
                shell.transform.SetParent(mesh.transform, false);
                shell.AddComponent<MeshFilter>().sharedMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
                var front = shell.AddComponent<MeshRenderer>();
                front.sharedMaterial = depth;
                front.shadowCastingMode = ShadowCastingMode.Off;
                front.receiveShadows = false;
                mesh.sharedMaterial = ghostPaint;
                mesh.shadowCastingMode = ShadowCastingMode.Off;
                mesh.receiveShadows = false;
            }
            pose.gameObject.SetActive(false);
        }

        public void Record()
        {
            var run = game.run;
            var where = game.loc;
            if (Available && where.distance >= 0)
            {
                int i = Clamp(FloorToInt(where.distance), 0, target.Length - 2);
                delta = run.seconds - Lerp(target[i], target[i + 1], where.distance - i);
            }
            if ((run.seconds < next && !run.done) || now.Count >= MaxFrames)
                return;
            var body = game.car.body;
            now.Add(
                new Frame
                {
                    time = run.seconds,
                    distance = where.distance,
                    offset = body.position - where.p,
                    rotation = body.rotation,
                }
            );
            next = run.seconds + Interval - .001f;
            if (run.done && run.personalBest)
                Write(run);
        }

        void Write(RallyRun run)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string tmp = file + ".new";
                using (var w = new BinaryWriter(File.Create(tmp)))
                {
                    w.Write(Signature);
                    w.Write(run.seconds);
                    w.Write(run.id);
                    w.Write(now.Count);
                    foreach (var sample in now)
                        sample.Write(w);
                }
                if (File.Exists(file))
                    File.Replace(tmp, file, null);
                else
                    File.Move(tmp, file);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Personal best saved without a ghost. " + e.Message);
            }
        }

        public void Follow()
        {
            if (!Available)
                return;
            float t = game.run.seconds;
            bool show = game.prefs.ghost && game.page == Page.Race && !game.run.ready && t < game.run.previousBest;
            if (show)
            {
                while (cursor + 1 < previous.Length - 1 && previous[cursor + 1].time < t)
                    cursor++;
                var a = previous[cursor];
                var b = previous[cursor + 1];
                var gap = b.distance - game.loc.distance;
                if (gap > -.4f && gap < 136)
                {
                    float blend = InverseLerp(a.time, b.time, t);
                    if (b.time - a.time > .24f || Abs(b.distance - a.distance) > 12)
                        blend = 0;
                    var point = Vector3.Lerp(a.World(game.road), b.World(game.road), blend);
                    var separation = Vector3.Distance(point, game.car.transform.position);
                    float alpha =
                        SmoothStep(0, .78f, InverseLerp(3.2f, 8.5f, separation)) * InverseLerp(136, 87, gap);
                    show = alpha > .025f;
                    if (show)
                    {
                        pose.SetPositionAndRotation(point, Quaternion.Slerp(a.rotation, b.rotation, blend));
                        ghostPaint.SetFloat("_Visibility", alpha);
                    }
                }
                else
                    show = false;
            }
            if (Visible != show)
                pose.gameObject.SetActive(show);
        }

        public void Dispose()
        {
            ghost?.Dispose();
            if (pose)
                Object.Destroy(pose.gameObject);
            if (ghostPaint)
                Object.Destroy(ghostPaint);
            if (depth)
                Object.Destroy(depth);
        }
    }
}
