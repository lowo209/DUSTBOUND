using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    // Open-sided service shed, lit through the skylights. Single static draw for the workshop.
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
            for (int i = -4; i <= 4; i++)
            for (int j = -4; j <= 4; j++)
                Box(i * 2.35f, -.015f, j * 2.35f, 2.34f, .03f, 2.34f, floor);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(s * 2.46f, .003f, 0, .097f, .005f, 6.83f, cream);
                Box(0, .003f, s * 3.39f, 5, .005f, .084f, cream);
                Box(s * 2.69f, .003f, 0, .177f, .005f, 6.87f, signal);
                for (int j = -10; j <= 10; j++)
                    Box(s * 2.69f, .008f, j * .32f, .268f, .006f, .13f, charcoal, 0, Quaternion.Euler(0, 39, 0));
                Box(0, 2.8f, s * 8, 18, 6, .22f, wall);
                Box(s * 8, 2.8f, 0, .22f, 6, 16, wall);
                for (int i = -3; i <= 3; i++)
                {
                    Box(i * 2, 2.79f, s * 7.7f, .18f, 6, .15f, charcoal);
                    Box(s * 7.7f, 2.79f, i * 2, .15f, 6, .18f, charcoal);
                    Box(i * 2, 3.98f, s * 7.8f, 1.9f, 1.43f, .075f, Hex(0xbde2e8), 6);
                    Box(s * 7.8f, 3.98f, i * 2, .075f, 1.43f, 1.9f, Hex(0xbde2e8), 6);
                    Box(i * 2, 3.98f, s * 7.74f, 2, .07f, .075f, steel);
                    Box(s * 7.74f, 3.98f, i * 2, .075f, .07f, 2, steel);
                }
                Box(0, 1.66f, s * 7.65f, 16, .22f, .093f, signal);
                Box(s * 7.65f, 1.66f, 0, .093f, .22f, 16, signal);
                for (int n = -4; n <= 4; n++)
                {
                    Box(n * 1.6f, 5.62f, s * 3.87f, .21f, .27f, 7.99f, charcoal);
                    if (n % 2 == 0)
                        Box(n * 1.6f, 5.44f, s * 3.87f, .14f, .12f, 4.75f, cream, 6);
                }
                Box(s * 4.6f, 1.12f, -6.8f, 3.21f, 2.16f, 1.21f, charcoal);
                for (int j = 0; j < 7; j++)
                {
                    Box(s * 4.6f, j * .291f + .21f, -6.17f, 3.05f, .255f, .067f, Hex(0xd44424));
                    Box(s * 4.6f, j * .291f + .25f, -6.12f, 2.77f, .037f, .043f, steel);
                }
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = new Vector3(s * 5.2f, .02f, 3.1f + i * .73f);
                    for (int j = 0; j < (i % 3) + 2; j++)
                    {
                        b.Tube(a, a + Vector3.up * .252f, .366f, .366f, charcoal, 16);
                        a.y += .267f;
                    }
                    b.Tube(a, a + Vector3.up * .02f, .21f, .21f, steel, 14);
                }
                Box(s * 6.9f, .62f, .4f, 1.4f, 1.21f, 5, charcoal);
                Box(s * 6.9f, 1.24f, .4f, 1.46f, .086f, 5.14f, steel);
                for (int j = -6; j <= 6; j++)
                {
                    Box(s * 7.41f, 2.19f, j * .37f, .09f, .76f, .069f, steel);
                    Box(s * 7.41f, 2.56f, j * .37f, .11f, .27f, .135f, j % 2 == 0 ? Hex(0xff9827) : cream);
                }
                Box(0, 2.43f, s * 7.47f, 5.24f, 1.11f, .087f, InkBlue);
                for (int j = -1; j <= 1; j++)
                    Box(
                        j * .54f,
                        2.43f,
                        s * 7.39f,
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
