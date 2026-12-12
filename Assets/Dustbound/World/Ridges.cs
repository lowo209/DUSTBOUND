using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed class Ridges
    {
        readonly MeshFilter hills;
        public readonly int seed;

        public Ridges(Look look, int seed)
        {
            this.seed = seed;
            var b = new Shapes();
            var rng = new Dice(seed + 5623);
            int steps = 112;
            Vector3[,] rim = new Vector3[steps + 1, 6];
            for (int ring = 0; ring < 3; ring++)
            {
                float radius = 235 + ring * 117;
                float phase = rng.R(0, 6);
                for (int n = 0; n < steps; n++)
                {
                    float a = 2 * PI * n / steps;
                    float tall = (.086f + ring * .059f) * radius;
                    float peak =
                        tall
                        * (
                            1
                            + Sin(a * 5 + phase) * .24f
                            + Sin(a * 11 + phase) * .25f
                            + Sin(a * 23 + phase) * .12f
                            + rng.R(-.18f, .18f)
                        );
                    for (int j = 0; j < 6; j++)
                    {
                        float z = radius * (.65f + .35f * j / 5f + rng.R(-.032f, .032f));
                        float theta = a + (.043f * Sin(a * 7 + phase)) * (float)(5 - j) / 5;
                        float level =
                            j == 0 ? -95
                            : j == 5 ? peak
                            : j == 4 ? Lerp(peak, tall, .71f) * .81f
                            : peak * (j * .16f);
                        rim[n, j] = new Vector3(Sin(theta) * z, level, Cos(theta) * z);
                    }
                }
                for (int j = 0; j < 6; j++)
                    rim[steps, j] = rim[0, j];
                for (int n = 0; n < steps; n++)
                for (int j = 0; j < 5; j++)
                {
                    Color col = Hex(
                        ring == 0 ? 0x527976
                        : ring == 1 ? 0x537186
                        : 0x8995a0
                    );
                    if (ring > 0 && j == 4 && rim[n, 5].y > radius * .22f)
                        col = Hex(0xe6f3ff);
                    b.Tri(rim[n, j], rim[n, j + 1], rim[n + 1, j + 1], col * rng.R(.93f, 1.08f));
                    b.Tri(rim[n, j], rim[n + 1, j + 1], rim[n + 1, j], col * rng.R(.86f, 1f));
                }
            }
            hills = b.Attach(null, "High country", look.paint, false);
        }

        public void Move(Vector3 p) => hills.transform.position = new Vector3(p.x, -2, p.z);

        public void Hide(bool hide) => hills.gameObject.SetActive(!hide);

        public void Release()
        {
            if (!hills)
                return;
            Object.Destroy(hills.sharedMesh);
            Object.Destroy(hills.gameObject);
        }
    }
}
