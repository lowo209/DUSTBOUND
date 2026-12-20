using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed class Print
    {
        public readonly PrintLayer art;
        readonly RectTransform root;
        readonly List<Text> lines = new(64);
        readonly Font[] fonts;
        int line;
        public float scale,
            W,
            H;
        public static readonly Color paper = Hex(0xfff8e9),
            night = Hex(0x0d1b25),
            vermilion = Hex(0xff512d),
            steel = Hex(0xc3cfd0),
            amber = Hex(0xffbe50),
            mint = Hex(0x8be3c5);

        public static Color A(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public Print(Canvas canvas)
        {
            root = (RectTransform)canvas.transform;
            var go = new GameObject(
                "Silkscreen",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(PrintLayer)
            );
            var r = (RectTransform)go.transform;
            r.SetParent(root, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = Vector2.zero;
            r.sizeDelta = Vector2.zero;
            r.anchoredPosition = Vector2.zero;
            art = go.GetComponent<PrintLayer>();
            art.raycastTarget = false;
            fonts = new[]
            {
                Resources.Load<Font>("Barlow-Bold"),
                Resources.Load<Font>("BarlowCondensed-BlackItalic"),
                Resources.Load<Font>("BarlowCondensed-Bold"),
                Resources.Load<Font>("Barlow-SemiBold"),
            };
        }

        public void Begin()
        {
            scale = Min(Screen.height / 1080f, Screen.width / 1600f);
            W = Screen.width / scale;
            H = Screen.height / scale;
            line = 0;
            art.Begin(scale);
        }

        public void End()
        {
            for (int n = line; n < lines.Count; n++)
                if (lines[n].enabled)
                    lines[n].enabled = false;
            art.End();
        }

        public void Label(string str, float x, float y, int size, Color c, int font = 0, int align = 0)
        {
            if (line >= lines.Count)
            {
                var go = new GameObject(
                    "Type " + line,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Text)
                );
                var label = go.GetComponent<Text>();
                label.raycastTarget = false;
                label.supportRichText = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                var r = label.rectTransform;
                r.SetParent(root, false);
                r.anchorMin = r.anchorMax = new Vector2(0, 1);
                r.sizeDelta = Vector2.zero;
                lines.Add(label);
            }
            Text t = lines[line++];
            t.enabled = true;
            var box = t.rectTransform;
            var at = new Vector2(Round((x + art.shift) * scale), -Round(y * scale));
            if (box.anchoredPosition != at)
                box.anchoredPosition = at;
            t.alignment =
                align == 0 ? TextAnchor.MiddleLeft
                : align == 1 ? TextAnchor.MiddleCenter
                : TextAnchor.MiddleRight;
            t.font = fonts[font];
            t.fontSize = Max(9, RoundToInt(size * scale));
            c.a *= art.alpha;
            t.color = c;
            t.text = str;
        }

        public float LastWidth => lines[line - 1].preferredWidth / scale;

        public void Mark(float x, float y, float s)
        {
            art.Rect(x, y, 13 * s, 47 * s, vermilion, 19 * s);
            art.Rect(x + 19 * s, y, 13 * s, 47 * s, amber, 19 * s);
            art.Rect(x + 38 * s, y, 13 * s, 47 * s, paper, 19 * s);
        }

        public void Arrow(float x, float y, float s, Color c, int sign = 1)
        {
            art.Line(x - sign * s * .37f, y - s * .72f, x + sign * s * .37f, y, s * .26f, c);
            art.Line(x - sign * s * .37f, y + s * .72f, x + sign * s * .38f, y - .8f, s * .26f, c);
        }

        public void Icon(int id, float x, float y, float k, Color col)
        {
            void L(float a, float b, float c, float d, float w = 2.7f) =>
                art.Line(x + a * k, y + b * k, x + c * k, y + d * k, k * w, col);
            void Circle(float r, float w = 2.6f)
            {
                for (int n = 0; n < 16; n++)
                {
                    float a = n * PI / 8;
                    L(r * Cos(a), r * Sin(a), r * Cos(a + PI / 8), r * Sin(a + PI / 8), w);
                }
            }
            switch (id)
            {
                case 0:
                    art.Tri(
                        new Vector2(x - 8 * k, y - 11 * k),
                        new Vector2(x - 8 * k, y + 11 * k),
                        new Vector2(x + 11 * k, y),
                        col
                    );
                    break;
                case 1:
                    L(-13, -3, 0, -11);
                    L(0, -11, 13, -3);
                    L(-11, -3, -11, 10);
                    L(11, -3, 11, 10);
                    L(-8, 0, 8, 0);
                    L(-8, 5, 8, 5);
                    L(-8, 10, 8, 10);
                    break;
                case 2:
                    L(-8, -10, 8, -10);
                    L(-7, -10, -6, 0);
                    L(7, -10, 6, 0);
                    L(-6, 0, 0, 5);
                    L(6, 0, 0, 5);
                    L(0, 5, 0, 11);
                    L(-6, 11, 6, 11);
                    for (int d = -1; d <= 1; d += 2)
                    {
                        L(7 * d, -7, 13 * d, -7);
                        L(13 * d, -7, 12 * d, -1);
                        L(12 * d, -1, 6 * d, 1);
                    }
                    break;
                case 3:
                    for (int i = -1; i <= 1; i++)
                    {
                        L(-12, i * 8, 12, i * 8);
                        L(i == 0 ? 4 : -4, i * 8 - 4, i == 0 ? 4 : -4, i * 8 + 4, 4);
                    }
                    break;
                case 4:
                    L(-7, -8, -11, -4);
                    L(-11, -4, -11, 5);
                    L(-11, 5, -5, 11);
                    L(-5, 11, 5, 11);
                    L(5, 11, 11, 5);
                    L(11, 5, 11, -4);
                    L(11, -4, 7, -8);
                    L(0, -13, 0, 0);
                    break;
                case 5:
                    Circle(11);
                    L(-4, -5, 5, -5);
                    L(-4, -5, -4, 5);
                    L(-4, 5, 5, 5);
                    break;
                case 6:
                    L(-10, 1, -2, 9, 4);
                    L(-3, 9, 12, -9, 4);
                    break;
                case 7:
                    L(-8, -2, -8, 10);
                    L(8, -2, 8, 10);
                    L(-8, 9, 8, 9);
                    L(-8, -2, 8, -2);
                    L(-5, -2, -5, -9);
                    L(5, -2, 5, -9);
                    L(-5, -9, 5, -9);
                    break;
                case 10:
                    for (int i = 0; i < 2; i++)
                    {
                        float side = i == 0 ? -5 : 6;
                        float slope = i * 2;
                        for (int n = 0; n < 12; n++)
                        {
                            float a = n * PI / 6;
                            L(
                                side + 4 * Cos(a),
                                -6 + slope + 4 * Sin(a),
                                side + 4 * Cos(a + PI / 6),
                                -6 + slope + 4 * Sin(a + PI / 6),
                                2.3f
                            );
                        }
                        L(side - 7, 10 + slope, side - 7, 6 + slope, 2.4f);
                        L(side - 7, 6 + slope, side - 3, 2 + slope, 2.4f);
                        L(side - 3, 2 + slope, side + 3, 2 + slope, 2.4f);
                        L(side + 3, 2 + slope, side + 7, 6 + slope, 2.4f);
                        L(side + 7, 6 + slope, side + 7, 10 + slope, 2.4f);
                    }
                    break;
                case 9:
                    L(-10, -13, -10, 13);
                    for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 3; j++)
                        if ((i + j) % 2 == 0)
                            art.Rect(x + (-10 + i * 5.7f) * k, y + (-12 + j * 5.4f) * k, 5.8f * k, 5.6f * k, col);
                    break;
                case 8:
                    L(-13, 10, -3, -10);
                    L(-3, -10, 7, 10);
                    L(3, 3, 7, -5);
                    L(7, -5, 14, 10);
                    L(-13, 10, 14, 10);
                    break;
            }
        }
    }
}
