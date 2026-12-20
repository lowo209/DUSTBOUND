using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class DustGame
    {
        public CourseArt vista { get; private set; }
        public bool AtGrid => page == Page.Grid || page == Page.Multiplayer;
        public float TrackBest => career.summitBest;

        void PrepareVista()
        {
            if (vista == null)
                vista = new CourseArt(new SummitDivide(), lightRig);
            road.Hide(true);
            hills.Hide(true);
            podium.gameObject.SetActive(false);
            bay.Show(false);
            lightRig.Set(SummitDivide.Atmosphere(raceLight), 0, false, true);
            PreviewVista();
        }

        public void SetRaceLight(Sun light)
        {
            raceLight = light;
            if (AtGrid)
                lightRig.Set(SummitDivide.Atmosphere(light), 0, false, true);
        }

        void ClearVista()
        {
            if (vista == null)
                return;
            vista.Release();
            vista = null;
            podium.gameObject.SetActive(true);
        }

        public CourseArt TakeVenue()
        {
            var venue = vista;
            vista = null;
            return venue ?? new CourseArt(new SummitDivide(), lightRig);
        }

        void PreviewVista()
        {
            var t = vista.road;
            float drift = Sin(elapsed * .164f);
            var p = t.Point(t.jump.at, Fork.Jump);
            view.transform.position = p + new Vector3(83 + drift * 23, 63 + drift * 11, -161 + drift * 17);
            view.transform.LookAt(p + new Vector3(-54, 3, 14), Vector3.up);
            view.fieldOfView = 51;
        }

        void GridCamera()
        {
            var r = race;
            var t = r.track;
            if (r.Online && r.me.Finished && r.seconds - r.me.finish > 1.3f)
            {
                var focus = r.Subject;
                if (focus != r.me)
                {
                    var p = focus.car.transform.position;
                    var row = t.Row((int)focus.Distance, focus.line);
                    bool inside =
                        focus.line == Fork.Tunnel
                        && focus.Distance >= SummitDivide.Portal - 16
                        && focus.Distance <= SummitDivide.Exit + 16;
                    var from =
                        p
                        - row.fwd * (inside ? 7.2f : 12.4f)
                        + Vector3.up * (inside ? 2.3f : 4.7f)
                        + row.side * (inside ? 0 : 3.3f);
                    view.transform.position = from;
                    view.transform.LookAt(p + Vector3.up * .92f + row.fwd * 2.7f, Vector3.up);
                    view.fieldOfView = 55;
                }
                return;
            }
            if (r.seconds < -3)
            {
                float phase = Clamp01(1 + (r.seconds + 3) / RaceHeat.Intro);
                var edge = t.Arm(1120, Fork.Bridge).p;
                view.transform.position = edge + new Vector3(55 + phase * 12, 32 - phase * 10, -126 + phase * 36);
                view.transform.LookAt(edge + new Vector3(6, 5, 16));
                view.fieldOfView = 51;
            }
            else if (r.seconds < -1.02f)
            {
                float phase = Clamp01((r.seconds + 3) / 1.98f);
                var p = t.Main(0).p;
                view.transform.position =
                    p + new Vector3(-9 + phase * 4.7f, 6.46f - phase * 3.56f, -1.42f - phase * .45f);
                view.transform.LookAt(p + new Vector3(0, 1, -13 + phase * 3));
                view.fieldOfView = 55;
            }
            else
            {
                rig.location = loc;
                rig.line = r.me.line;
                rig.jump = r.me.line == Fork.Jump ? t.jump : default;
                rig.Follow(car, Time.deltaTime, r.seconds < 0);
            }
        }

        void ArrangePodium()
        {
            var r = race;
            for (int i = 0; i < r.Count; i++)
            {
                var who = r.order[i];
                bool shown = i < 3 && !who.retired;
                who.shell.PassThrough(0);
                who.Park(!shown);
                if (!shown)
                    continue;
                who.car.gameObject.SetActive(true);
                int side =
                    i == 0 ? 0
                    : i == 1 ? 1
                    : -1;
                float height =
                    i == 0 ? 1.31f
                    : i == 1 ? .76f
                    : .34f;
                var point =
                    r.track.Main(r.track.finish + 84).p + new Vector3(side * 4.68f, height, i == 0 ? 0 : -.74f);
                who.car.Place(point, Quaternion.Euler(0, side * -19 + 12, 0));
                for (int w = 0; w < 4; w++)
                    who.car.wheels[w].extension = who.entry.trim.Ride;
                who.car.body.position -= Vector3.up * .064f;
                who.car.transform.position = who.car.body.position;
                who.shell.Animate(who.car);
            }
            r.scenery.Podium(r.Count >= 3 && !r.order[2].retired);
            spray.Clear();
            pieces.Clear();
            ResultsCamera();
        }

        void ResultsCamera()
        {
            var t = race.track;
            var p = t.Main(t.finish + 84).p;
            // Shift the composition to the right of the timing sheet. Keep
            // the two side cars clear of the panel at 4:3 and ultrawide.
            float aspect = view.aspect;
            float width = Max(1600, 1080 * aspect);
            float h = Max(1080, 1600 / aspect);
            view.fieldOfView = 38;
            float scale = Max(.83f, 1170 / (width - 700));
            float z = 18.45f * scale * h / 1080;
            float shift = z * Tan(19 * Deg2Rad) * 675 / h;
            view.transform.position = p + new Vector3(shift + Sin(elapsed * .29f) * .41f, 3.8f + z * .092f, z);
            view.transform.LookAt(p + new Vector3(shift, 1.52f, 0));
        }
    }
}
