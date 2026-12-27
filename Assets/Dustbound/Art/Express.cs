using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RoadLife
    {
        Rig Train()
        {
            // The whole consist is one mesh. Its positive X end is the nose.
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = -right * (i * 13.62f);
                void Box(float x, float y, float z, float w, float h, float l, Color c) =>
                    b.Box(p + new Vector3(x, y, z), new(w, h, l), c);
                bool engine = i == 0;
                Color paint =
                    engine ? Red
                    : i % 3 == 1 ? Ocean
                    : i % 3 == 2 ? Hex(0xad5424)
                    : Gold;
                Box(0, 1.87f, 0, 13.41f, .59f, 3.54f, Carbon);
                Box(-6.73f, 1.63f, 0, .81f, .23f, .58f, InkBlue);
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(s * 4.49f, 1.425f, 0, 3.55f, .49f, 3.17f, InkBlue);
                    for (int n = -1; n <= 1; n += 2)
                    {
                        var wheel = p + new Vector3(s * 4.49f + n, 1.251f, 0);
                        b.Tube(wheel - forward * 1.52f, wheel + forward * 1.52f, .527f, .527f, Carbon, 8);
                    }
                }
                if (engine)
                {
                    Box(-1.16f, 3.01f, 0, 10.64f, 1.86f, 3.18f, Red);
                    Box(-1.58f, 4.59f, 0, 9.37f, 1.74f, 3.02f, Carbon);
                    Box(4.21f, 3.43f, 0, 4.44f, 2.77f, 3.51f, Red);
                    Box(4.43f, 4.824f, 0, 3.97f, 1.46f, 3.42f, Glass);
                    Box(4.13f, 5.575f, 0, 4.79f, .29f, 3.66f, cream);
                    Box(.01f, 3.12f, 0, 12.95f, .463f, 3.534f, Gold);
                    Box(0, 2.46f, 0, 12.98f, .127f, 3.55f, cream);
                    for (int j = 0; j < 7; j++)
                        Box(-5.71f + j, 4.79f, 0, .176f, 1.22f, 3.163f, Aluminium);
                    for (int j = -1; j <= 1; j++)
                    {
                        Box(6.43f, 4.79f, 1.62f * j, .15f, 1.56f, .161f, cream);
                        Box(4.21f + j * 1.95f, 4.79f, 0, .18f, 1.56f, 3.48f, cream);
                    }
                    b.finish = 6;
                    Box(6.51f, 3.69f, 0, .21f, .33f, 2.91f, cream);
                    b.finish = 0;
                    for (int j = -2; j <= 2; j++)
                    {
                        var v = p + new Vector3(j * 1.45f - 2.03f, 5.46f, 0);
                        b.Tube(v, v + up * .236f, .646f, .646f, InkBlue, 10);
                        b.Tube(v + up * .25f, v + up * .37f, .55f, .55f, Aluminium, 10);
                    }
                }
                else
                {
                    Box(0, 3.75f, 0, 12.82f, 3.22f, 3.34f, paint);
                    Box(0, 5.39f, 0, 12.96f, .15f, 3.5f, Aluminium);
                    Box(0, 5.02f, 0, 12.81f, .21f, 3.36f, cream);
                    for (int j = -5; j <= 5; j++)
                        Box(j * 1.19f, 3.75f, 0, .168f, 3.03f, 3.48f, paint * .77f);
                    if (i % 3 == 1)
                        Box(0, 3.68f, 0, 3.8f, 2.91f, 3.52f, cream);
                }
            }
            return Actor("Midnight Express");
        }

        void Locomotive(Flight bridge)
        {
            float gap = bridge.at + bridge.gap * .5f - travel;
            if (gap > 280 || gap < -170)
                return;
            var floor = (game.road.Get(bridge.at).p + game.road.Get(bridge.Far).p) * .5f - up * Flight.RailDepth;
            ref var cue = ref cues[6];
            if (cue.key != bridge.at || gap > 238)
                cue = new Cue { key = bridge.at };
            float speed = Clamp(game.car.speed, 19, 55);
            if (!cue.started && gap <= speed * 4.25f)
            {
                cue.started = true;
                cue.crossing = clock + gap / speed;
            }
            if (!cue.started)
                return;
            float offset = Repeat((clock - cue.crossing) * 21.56f + 212, 541) - 212;
            if (offset > 302)
                return;
            var engine = floor + right * offset;
            express.Pose(engine, Quaternion.identity);
            MotorAt(Motor.Diesel, engine + up * 4, right * 21.56f, .96f);
        }
    }
}
