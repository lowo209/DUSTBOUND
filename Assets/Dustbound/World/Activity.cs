using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        void Sites(StageCard card)
        {
            if (card.Boss)
            {
                for (int i = 0; i < card.Challenges; i++)
                {
                    var j = card.Jump(i);
                    if (j.theme == 0)
                        Locomotive(j);
                    else if (Abs(j.at - travel) < 252)
                    {
                        var mid = (game.road.Get(j.at).p + game.road.Get(j.Far).p) * .5f;
                        lots[i].Tick(mid, j.at);
                    }
                }
                return;
            }
            int gate =
                card.Clue || travel < 865 ? 0
                : travel < 1392 ? 1
                : 2;
            int mark = card.Clue ? StageCard.Marker : card.Stamp(gate);
            float gap = mark - travel;
            if (gap > 234 || gap < -200)
                return;
            var centre = game.road.Get(mark).p;
            var origin = centre + new Vector3(-23, -.42f, 0);
            float t = clock + mark * .51f;
            void Oval(Rig machine, float rate, float width, float depth, bool sailcraft)
            {
                float a = t * rate;
                var pos = origin + new Vector3(width * Cos(a), sailcraft ? .078f : .019f, depth * Sin(a));
                var velocity = new Vector3(-width * Sin(a), 0, depth * Cos(a)) * rate;
                machine.Pose(pos, Quaternion.LookRotation(velocity));
                if (sailcraft)
                    machine.spin.localRotation = Quaternion.AngleAxis(47 * Cos(a) + 7 * Sin(3 * a), up);
                else
                    MotorAt(Motor.Diesel, pos + up * 2, velocity, .51f);
            }

            switch (card.Clearing(gate))
            {
                case Activity.Harvest:
                    Oval(harvester, .287f, 8.35f, 22, false);
                    harvester.spin.localRotation = Quaternion.AngleAxis(t * 213, right);
                    break;
                case Activity.Snowplow:
                    Oval(groomer, .351f, 8.46f, 21, false);
                    break;
                case Activity.Yacht:
                    if (!card.Secret)
                        lots[gate].Tick(origin, mark);
                    Oval(sail, .744f, 8.42f, 22, true);
                    break;
                case Activity.SaltFlats:
                    if (!card.Secret)
                        lots[gate].Tick(origin, mark);
                    Oval(buggy, .879f, 8.85f, 23, true);
                    break;
                case Activity.Timber:
                    float swing = t * .59f;
                    loader.Pose(origin + up * 2.53f, Quaternion.AngleAxis(90 + 88 * Cos(swing), up));
                    loader.load.localRotation = Quaternion.Euler(
                        4 * Sin(2 * swing),
                        12 * Sin(swing),
                        7 * Cos(swing)
                    );
                    MotorAt(Motor.Diesel, loader.body.position, Vector3.zero, .36f);
                    break;
                case Activity.Oilfield:
                    float stroke = Sin(t * 1.67f);
                    pump.Pose(origin + up * 8.46f, Quaternion.AngleAxis(14 * stroke, right));
                    pump.load.rotation = pump.tail.rotation = Quaternion.identity;
                    pump.tail.localScale = new Vector3(1, 1 - .244f * stroke, 1);
                    MotorAt(Motor.Diesel, origin + up * 4, Vector3.zero, .34f);
                    break;
                case Activity.Tramway:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var p = centre + StageCard.Cable(.86f * Sin(t * .244f) * i) + forward * (i * 4);
                        (i < 0 ? redTram : blueTram).Pose(p, Quaternion.AngleAxis(i * 2 * Sin(t * 1.7f), forward));
                    }
                    break;
                case Activity.Radar:
                    dish.Pose(centre + new Vector3(-19, 12.58f, 8), Quaternion.Euler(-22, -104 + t * 34, 0));
                    break;
                case Activity.Airfield:
                    sock.Pose(origin + new Vector3(13.79f, 0, -13), Quaternion.identity);
                    sock.spin.localRotation = Quaternion.Euler(0, 23 * Sin(t * 1.8f) + 19, -8 + 6 * Sin(3 * t));
                    if (mark == card.Stamp(2))
                    {
                        festival.Pose(centre + new Vector3(16, -.42f, 0), Quaternion.Euler(0, 180, 0));
                        festival.spin.localRotation = Quaternion.AngleAxis(27 * Sin(t * 4.77f), forward);
                    }
                    break;
                case Activity.Festival:
                    festival.Pose(origin + right * 8, Quaternion.identity);
                    festival.spin.localRotation = Quaternion.AngleAxis(32 * Sin(t * 4.77f), forward);
                    break;
                default:
                    lots[gate].Tick(origin, mark);
                    break;
            }
        }
    }
}
