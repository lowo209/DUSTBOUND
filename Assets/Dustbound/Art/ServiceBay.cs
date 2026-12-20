using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // The service shed and its equipment share a single static mesh.
    public sealed class ServiceBay
    {
        public readonly Transform root;
        readonly MeshFilter building;
        public float angle = 42,
            pitch = 12,
            distance = 1;

        public ServiceBay(Look style)
        {
            var b = new Shapes();
            root = new GameObject("The service bay").transform;
            Color wall = Hex(0x305058),
                floor = Hex(0x858884),
                charcoal = Hex(0x192a33),
                steel = Hex(0x78969b);
            void Box(
                float x,
                float y,
                float z,
                float w,
                float h,
                float l,
                Color c,
                float f = 0,
                Quaternion q = default
            )
            {
                b.finish = f;
                b.Box(new Vector3(x, y, z), new Vector3(w, h, l), c, q);
            }
            Box(0, -.17f, 0, 24, .29f, 24, floor);
            Box(0, -.06f, 0, 24, .07f, 24, Hex(0x52636c));
            for (int i = -5; i <= 5; i++)
            for (int j = -5; j <= 5; j++)
                Box(i * 2.35f, -.015f, j * 2.35f, 2.34f, .03f, 2.34f, floor);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(s * 2.46f, .003f, 0, .097f, .005f, 6.83f, cream);
                Box(0, .003f, s * 3.39f, 5, .005f, .084f, cream);
                Box(s * 2.69f, .003f, 0, .177f, .005f, 6.87f, signal);
                for (int j = -10; j <= 10; j++)
                    Box(s * 2.69f, .008f, j * .32f, .268f, .006f, .13f, charcoal, 0, Quaternion.Euler(0, 39, 0));
                // The camera orbits inside a clear 9.5 m radius. Keep storage
                // along the perimeter and leave room for the high-angle view.
                Box(0, 4.12f, s * 12, 24.2f, 8.4f, .22f, wall);
                Box(s * 12, 4.12f, 0, .22f, 8.4f, 24, wall);
                for (int i = -5; i <= 5; i++)
                {
                    Box(i * 2, 4.12f, s * 11.7f, .18f, 8.4f, .15f, charcoal);
                    Box(s * 11.7f, 4.12f, i * 2, .15f, 8.4f, .18f, charcoal);
                    Box(i * 2, 4.59f, s * 11.8f, 1.9f, 2.17f, .075f, Hex(0xbde2e8), 6);
                    Box(s * 11.8f, 4.59f, i * 2, .075f, 2.17f, 1.9f, Hex(0xbde2e8), 6);
                    Box(i * 2, 4.59f, s * 11.74f, 2, .075f, .075f, steel);
                    Box(s * 11.74f, 4.59f, i * 2, .075f, .075f, 2, steel);
                }
                Box(0, 1.66f, s * 11.65f, 24, .22f, .093f, signal);
                Box(s * 11.65f, 1.66f, 0, .093f, .22f, 24, signal);
                Box(0, 6.1f, s * 11.65f, 24, .39f, .23f, charcoal);
                Box(s * 11.65f, 6.1f, 0, .23f, .39f, 24, charcoal);
                for (int n = -6; n <= 6; n++)
                {
                    Box(n * 1.8f, 8.14f, s * 5.86f, .21f, .27f, 11.94f, charcoal);
                    if (n % 2 == 0)
                        Box(n * 1.8f, 7.96f, s * 5.86f, .14f, .12f, 6.25f, cream, 6);
                }
                Box(s * 4.6f, 1.12f, -10.8f, 3.21f, 2.16f, 1.21f, charcoal);
                for (int j = 0; j < 7; j++)
                {
                    Box(s * 4.6f, j * .291f + .21f, -10.17f, 3.05f, .255f, .067f, Hex(0xd44424));
                    Box(s * 4.6f, j * .291f + .25f, -10.12f, 2.77f, .037f, .043f, steel);
                }
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = new Vector3(s * 9.86f, .02f, 3.1f + i * .73f);
                    for (int j = 0; j < (i % 3) + 2; j++)
                    {
                        b.Tube(a, a + Vector3.up * .252f, .366f, .366f, charcoal, 16);
                        a.y += .267f;
                    }
                    b.Tube(a, a + Vector3.up * .02f, .21f, .21f, steel, 14);
                }
                Box(s * 10.9f, .62f, .4f, 1.4f, 1.21f, 5, charcoal);
                Box(s * 10.9f, 1.24f, .4f, 1.46f, .086f, 5.14f, steel);
                for (int j = -6; j <= 6; j++)
                {
                    Box(s * 11.41f, 2.19f, j * .37f, .09f, .76f, .069f, steel);
                    Box(s * 11.41f, 2.56f, j * .37f, .11f, .27f, .135f, j % 2 == 0 ? Hex(0xff9827) : cream);
                }
                Box(0, 2.43f, s * 11.47f, 5.24f, 1.11f, .087f, InkBlue);
                for (int j = -1; j <= 1; j++)
                    Box(
                        j * .54f,
                        2.43f,
                        s * 11.39f,
                        .39f,
                        .81f,
                        .098f,
                        j == 0 ? Hex(0xff9827) : signal,
                        0,
                        Quaternion.Euler(0, 0, -21)
                    );
            }
            building = b.Attach(root, "Service shed", style.paint, false);
            root.gameObject.SetActive(false);
        }

        public void Release()
        {
            if (building)
                Object.Destroy(building.sharedMesh);
            if (root)
                Object.Destroy(root.gameObject);
        }

        public void Show(bool on) => root.gameObject.SetActive(on);

        public void Orbit(float dx, float dy, float scroll)
        {
            angle += dx;
            pitch = Clamp(pitch + dy, 4.7f, 39);
            distance = Clamp(distance + scroll, .92f, 1.24f);
        }

        public void Showcase(Camera view, Transform subject, Machine car)
        {
            // Change the lens once the dolly reaches its safe limit. This
            // keeps the car framed on small windows and at maximum zoom-out.
            float aspect = Max(.8f, view.aspect);
            float rise = SmoothStep(0, 1, InverseLerp(12, 39, pitch));
            float fitting = (1 + .78f * (car.length / 3.74f - 1) + (car.track - 1.48f) * .18f);
            float range = fitting * distance * (9.24f + rise * 1.12f) * Max(1, 1.7778f / aspect);
            float radius = Min(9.5f, range);
            float lens = 2 * Atan(Tan(17 * Deg2Rad) * range / radius) * Rad2Deg;
            Frame(
                view,
                subject,
                angle,
                pitch,
                radius,
                Lerp(.674f, .648f, InverseLerp(1.778f, 2.4f, aspect)),
                car.height * .48f,
                lens
            );
        }

        public static void Frame(
            Camera view,
            Transform subject,
            float degrees,
            float pitch,
            float radius,
            float right,
            float height,
            float lens
        )
        {
            float aspect = view.aspect;
            float h = Tan(lens * .5f * Deg2Rad);
            float offset = Atan((right - .5f) * 2 * aspect * h) * Rad2Deg;
            var centre = subject.TransformPoint(0, height, 0);
            var position = centre + Quaternion.Euler(-pitch, degrees, 0) * Vector3.forward * radius;
            view.transform.SetPositionAndRotation(
                position,
                Quaternion.LookRotation(centre - position, Vector3.up) * Quaternion.Euler(0, -offset, 0)
            );
            view.fieldOfView = lens;
        }
    }
}
