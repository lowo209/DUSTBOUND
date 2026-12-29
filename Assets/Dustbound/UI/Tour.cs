using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Print;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RallyUI
    {
        int node;
        readonly StageCard[] cards = new StageCard[8];
        readonly Vector2[] nodes = new Vector2[8];
        readonly string[] cardTitles = new string[8];
        readonly string[] cardTags = new string[8];
        static readonly int[] paths = { 0, 1, 0, 2, 1, 3, 2, 3, 3, 4, 3, 5, 4, 6, 5, 6, 3, 7 };
        static readonly int[] sceneryTint = { 0x8caa56, 0x469977, 0xd99051, 0x6199ad, 0x8dc5db, 0xde7553 };
        static readonly string[] columns = { "START", "FORK 1", "LINK", "FORK 2", "BOSS" };
        static readonly string[] callTitles = { "JUMP   1 / 1", "JUMP   1 / 3", "JUMP   2 / 3", "JUMP   3 / 3" };
        static readonly string[] stampTitles = { "SEAL   1 / 3", "SEAL   2 / 3", "SEAL   3 / 3" };
        Readout<(int, bool)> stampSpeed;
        Championship journey => c.journey;

        public void BeginMap(int chosen)
        {
            node = Clamp(chosen, 0, 7);
            for (int i = 0; i < 8; i++)
            {
                var stage = cards[i] = journey.Card(journey.current, i);
                cardTitles[i] = stage.Secret && !journey.Found(stage.region) ? "UNDISCOVERED" : Caps(stage.name);
                cardTags[i] = stage.Tier;
            }
        }

        void ChangeVehicle(int step)
        {
            do g.preview = Loop(g.preview + step, Career.Fleet);
            while (!c.Own(g.preview));
            c.selected = g.preview;
            g.Preview();
            g.Save();
            if (c.garage == 1)
                g.Say("Unlock more cars in the garage");
        }

        void NavigateMap(int dx, int dy)
        {
            int r = journey.current;
            if (focus >= 8 && focus < 14)
            {
                if (dy > 0)
                    Move(node);
                else if (dy < 0)
                    Move(14);
                else
                    Move(8 + Loop(focus - 8 + dx, 6));
                return;
            }
            if (focus >= 14)
            {
                if (focus == 14 && dx != 0)
                {
                    ChangeVehicle(dx);
                    return;
                }
                if (dx < 0 || dy < 0 && focus == 14)
                {
                    Move(node);
                    return;
                }
                Move(14 + Loop(focus - 14 + (dy != 0 ? dy : dx), count - 14));
                return;
            }
            int next = focus;
            if (dy != 0)
            {
                if (dy < 0)
                    next = focus switch
                    {
                        2 => 1,
                        5 => 4,
                        7 => 3,
                        _ => 8 + r,
                    };
                else
                    next = focus switch
                    {
                        1 => 2,
                        4 => 5,
                        3 => 7,
                        _ => 14,
                    };
            }
            else if (dx > 0)
                next = focus switch
                {
                    0 => journey.Done(r, 1) ? 2 : 1,
                    1 or 2 => 3,
                    3 => journey.Done(r, 4) ? 5 : 4,
                    4 or 5 => 6,
                    7 => 5,
                    _ => 15,
                };
            else
                next = focus switch
                {
                    1 or 2 => 0,
                    3 => journey.Done(r, 2) ? 2 : 1,
                    4 or 5 or 7 => 3,
                    6 => journey.Done(r, 5) ? 5 : 4,
                    _ => 8 + r,
                };
            Move(next);
            if (next < 8)
                node = next;
        }

        void TourAction(int i, int dx, bool confirm)
        {
            int r = journey.current;
            if (i == 14)
            {
                ChangeVehicle(dx);
                return;
            }
            if (i >= 8 && i < 14)
            {
                if (journey.Open(i - 8))
                    g.Map(i - 8);
                else
                    g.Say("Win the previous region's boss stage");
                return;
            }
            if (i == 16)
            {
                if (journey.Reshuffle(r))
                    g.Map(r, 0);
                return;
            }
            if (i < 8)
                node = i;
            if (journey.Available(r, node))
                g.StartStage(node);
            else
                g.Say(node == 7 ? "Follow gold diamonds off the road" : "Complete a connecting stage first");
        }

        void CircleAt(Vector2 p, float radius, Color colour, int count = 24)
        {
            Vector2 a = p + Vector2.right * radius;
            for (int n = 1; n <= count; n++)
            {
                float t = 2 * PI * n / count;
                var e = p + new Vector2(Cos(t), Sin(t)) * radius;
                art.Tri(p, a, e, colour);
                a = e;
            }
        }

        // A screen-printed ridgeline drawn with the same canvas mesh as the HUD.
        void Postcard(int r, float x, float y, float w, float h)
        {
            var hue = Hex(sceneryTint[r]);
            bool ice = r == 3 || r == 4;
            Color sky =
                ice ? Hex(0x508dac)
                : r == 2 ? Hex(0xbf6860)
                : Hex(0x5ca7a9);
            art.Wash(x, y, w, h, sky, ice ? Hex(0xffdfaa) : Hex(0xffd681), true);
            CircleAt(new(x + w * .72f, y + h * .34f), h * .24f, Hex(0xffe6a3), 18);
            for (int j = 0; j < 3; j++)
            {
                var tint = Color.Lerp(Color.Lerp(hue, paper, .38f), night, .17f + j * .33f);
                float y0 = y + h * (.525f + j * .173f);
                float lh = y0;
                for (int n = 1; n <= 16; n++)
                {
                    float lx = x + (n - 1) * w / 16,
                        rx = x + n * w / 16;
                    float rh =
                        y0
                        + h
                            * (Sin(n * .763f + r + j * 16) * .3f + Cos(n * 2.346f + j * 7.9f) * .55f)
                            * (
                                r == 0 ? .114f
                                : r == 2 ? .27f
                                : .32f
                            )
                            * (1 - j * .28f);
                    art.Tri(new(lx, lh), new(rx, rh), new(lx, y + h), tint);
                    art.Tri(new(lx, y + h), new(rx, rh), new(rx, y + h), tint);
                    if (ice && j == 0 && rh < lh)
                        art.Tri(new(lx, lh), new(rx, rh), new(rx - 6, rh + 22), A(paper, .64f));
                    lh = rh;
                }
            }
            if (r == 2)
            {
                for (int n = 0; n < 3; n++)
                {
                    float xx = x + 15 + n * w * .12f,
                        yy = y + h * (.42f + .08f * Sin(n * 12.32f));
                    art.Rect(xx, yy, 27, y + h - yy, Hex(0x6a3b36), 5);
                    art.Tri(new(xx, yy + 20), new(xx - 12, y + h), new(xx + 59, y + h), Hex(0x693331));
                }
            }
            else
                for (int n = 0; n < 11; n++)
                {
                    float xx = x + w * (.06f + n * .086f);
                    float ht = h * (.15f + .21f * (.5f + .5f * Cos(n * 7.2f)));
                    if (r == 0)
                    {
                        if (n % 4 != 0)
                            continue;
                        float yy = y + h - ht;
                        art.Line(xx, y + h, xx, yy, 3, night);
                        for (int j = 0; j < 3; j++)
                        {
                            float phi = j * 2 * PI / 3 + n;
                            art.Line(xx, yy, xx + Cos(phi) * 23, yy + Sin(phi) * 23, 3, night);
                        }
                    }
                    else
                        art.Tri(
                            new(xx - ht * .26f, y + h),
                            new(xx, y + h - ht),
                            new(xx + ht * .26f, y + h),
                            night
                        );
                }
            art.Wash(x, y + h * .45f, w, h * .55f, A(night, 0), A(night, .84f), true);
        }

        void DrawMap()
        {
            int r = journey.current;
            if (cards[0] == null || cards[0].region != r)
                BeginMap(journey.Next(r));
            if (focus < 8)
                node = focus;
            Color hue = Hex(sceneryTint[r]);
            float w = W - L * 2;
            float top = 227,
                bottom = H - 140,
                h = bottom - top;
            float detail = Clamp(w * .285f, 416, 516),
                mapWidth = w - detail - 22,
                side = L + mapWidth + 22;
            art.Rect(0, 0, W, H, A(night, .935f));
            art.Wash(0, 0, W, H * .6f, A(hue, .13f), A(night, 0), true);
            ink.Mark(L, 54, .78f);
            Label("CAREER", L + 72, 70, 53, paper, 1);
            Label("REGION    " + (r + 1).ToString("00") + "  /  06", L + 263, 75, 20, steel);
            ink.Icon(5, W - L - 156, 72, .99f, amber);
            Label(c.credits.ToString("N0") + " CR", W - L, 72, 25, paper, 0, 2);
            art.Rect(L, top, mapWidth, h, Hex(0x142932));
            art.Wash(L, top, mapWidth, h, A(hue, .16f), A(night, 0));
            // Contour lines, clipped to the map frame.
            for (int j = 0; j < 2; j++)
            for (int k = 0; k < 12; k++)
            {
                Vector2 prev = default;
                for (int m = 0; m <= 64; m++)
                {
                    float d = m * PI / 32,
                        rad = 1 + .09f * Sin(3 * d + r + k * .03f) + .036f * Sin(7 * d + 2 * r);
                    float px = mapWidth * ((j == 0 ? .08f : .81f) + Cos(d) * rad * (.041f + k * .024f));
                    float py =
                        h
                        * ((j == 0 ? .78f : .24f) + Sin(d) * rad * (.068f + k * .035f) + .053f * Sin(d * 2 + .6f));
                    var v = new Vector2(Clamp(px, 2, mapWidth - 2), Clamp(py, 2, h - 2)) + new Vector2(L, top);
                    if (m > 0 && v.x > L + 3 && v.x < L + mapWidth - 3 && v.y > top + 3 && v.y < bottom - 3)
                        art.Line(
                            prev.x,
                            prev.y,
                            v.x,
                            v.y,
                            k % 4 == 0 ? 1.7f : 1,
                            A(hue, k % 4 == 0 ? .24f : .134f)
                        );
                    prev = v;
                }
            }
            Label(Caps(Championship.Regions[r]), L + 31, top + 51, 54, paper, 1);
            Label(Championship.Captions[r], L + 33, top + 99, 23, steel, 3);
            Label("TOUR   " + (journey.tours[r] + 1).ToString("00"), L + mapWidth - 31, top + 46, 22, hue, 0, 2);
            Label(journey.Cleared(r) + " / 8   STAGES", L + mapWidth - 31, top + 84, 19, paper, 0, 2);
            float start = L + 103,
                span = (mapWidth - 206) / 4;
            float mid = top + h * .508f,
                diff = h * .195f;
            nodes[0] = new(start, mid);
            nodes[1] = new(start + span, mid - diff);
            nodes[2] = new(start + span, mid + diff);
            nodes[3] = new(start + span * 2, mid);
            nodes[4] = new(start + span * 3, mid - diff);
            nodes[5] = new(start + span * 3, mid + diff);
            nodes[6] = new(start + span * 4, mid);
            nodes[7] = new(start + span * 2, mid + h * .31f);
            for (int i = 0; i < paths.Length; i += 2)
            {
                int from = paths[i],
                    to = paths[i + 1];
                var a = nodes[from];
                var b = nodes[to];
                bool marked = journey.Done(r, from) && journey.Done(r, to);
                Color col =
                    marked ? mint
                    : journey.Done(r, from) ? A(paper, .79f)
                    : A(steel, .32f);
                for (int m = 0; m < 24; m++)
                {
                    if (!marked && m % 2 != 0)
                        continue;
                    float u = m / 24f,
                        v = (m + 1) / 24f;
                    art.Line(
                        Lerp(a.x, b.x, u),
                        SmoothStep(a.y, b.y, u),
                        Lerp(a.x, b.x, v),
                        SmoothStep(a.y, b.y, v),
                        marked ? 6 : 3,
                        to == 7 ? A(amber, .55f) : col
                    );
                }
            }
            for (int i = 0; i < 8; i++)
            {
                var pt = nodes[i];
                bool open = journey.Available(r, i),
                    won = journey.Done(r, i),
                    active = i == node;
                bool pick = Button(pt.x - 89, pt.y - 43, 178, 132);
                Color tint =
                    won ? mint
                    : !open ? steel
                    : i == 6 ? amber
                    : i == 7 ? amber
                    : paper;
                float radius = i == 6 ? 38 : 32;
                if (active)
                    CircleAt(pt, radius + 10 + (pick ? 2 * Sin(g.elapsed * 4) : 0), pick ? paper : vermilion);
                CircleAt(pt, radius + 4, night);
                CircleAt(
                    pt,
                    radius,
                    active ? vermilion
                        : open ? tint
                        : Hex(0x30414a)
                );
                var fg = active || !open ? paper : night;
                if (i == 7 && !open)
                    Label("?", pt.x, pt.y, 39, fg, 1, 1);
                else if (!open || won || i >= 6)
                    ink.Icon(
                        !open ? 7
                            : won ? 6
                            : i == 6 ? 2
                            : 8,
                        pt.x,
                        pt.y,
                        1.36f,
                        fg
                    );
                else
                    Label((i + 1).ToString("00"), pt.x, pt.y, 30, fg, 1, 1);
                art.Rect(pt.x - 91, pt.y + 47, 182, 32, A(night, .88f), 4);
                Label(
                    cardTitles[i],
                    pt.x,
                    pt.y + 62,
                    21,
                    active ? amber
                        : open ? paper
                        : steel,
                    2,
                    1
                );
                if (i != 7)
                    Label(
                        cardTags[i],
                        pt.x,
                        pt.y + 94,
                        17,
                        open
                            ? i == 6
                                ? amber
                                : tint
                            : A(steel, .77f),
                        0,
                        1
                    );
            }
            Label("SELECT A CONNECTED STAGE", L + 30, bottom - 30, 18, steel);
            if (c.options.music > 0 && c.options.volume > 0)
            {
                float right = L + mapWidth - 32;
                float y = bottom - 30;
                Label(TourMusic.Titles[r], right - 41, y, 18, steel, 0, 2);
                for (int bar = 0; bar < 5; bar++)
                {
                    float height =
                        bar == 1 ? 17
                        : bar == 3 ? 12
                        : 7;
                    art.Rect(right - 25 + bar * 5, y - height * .5f, 3, height, hue);
                }
            }
            float tab = w / 6;
            for (int i = 0; i < 6; i++)
            {
                bool open = journey.Open(i),
                    selected = i == r;
                float x = L + i * tab;
                bool hover = Button(x, 129, tab - 6, 70);
                var bg =
                    selected ? paper
                    : hover ? vermilion
                    : A(paper, .067f);
                art.Rect(x, 129, tab - 7, 70, bg, 9);
                if (selected && hover)
                    art.Rect(x, 195, tab - 7, 5, vermilion);
                Color fg =
                    selected ? night
                    : open || hover ? paper
                    : steel;
                if (!open || journey.Won(i, 6))
                    ink.Icon(open ? 6 : 7, x + 32, 164, .84f, fg);
                else
                    Label((i + 1).ToString("00"), x + 32, 164, 18, fg, 0, 1);
                Label(Caps(Championship.Regions[i]), x + 57, 163, 26, fg, 1);
            }

            var card = cards[node];
            bool available = journey.Available(r, node),
                hidden = card.Secret && !available;
            art.Rect(side, top, detail, h, A(night, .935f));
            float band = h * .247f;
            Postcard(r, side, top, detail, band);
            float tx = side + 24,
                ty = top + band + 38;
            Label(card.Tier + "     /     2.00 KM", tx, top + band - 28, 21, amber);
            Label(cardTitles[node], tx, ty, 43, paper, 1);
            Label(
                hidden
                    ? "Watch for gold diamonds"
                    : Routes[(int)card.profile]
                        + "     /     "
                        + Skies[(int)card.weather]
                        + "     /     "
                        + Times[(int)card.light],
                tx,
                ty + 56,
                23,
                steel,
                3
            );
            Label(
                hidden ? "Take the marked spur on a normal stage."
                    : card.Boss
                        ? card.Finale ? "Land all three jumps."
                            : "Clear the " + card.Jump(0).gap + " m gap."
                    : card.Secret ? "Pass through the three gold gates."
                    : Rates[(int)card.events] + " road events     /     " + card.seed,
                tx,
                ty + 95,
                21,
                steel,
                3
            );
            art.Rect(tx, ty + 130, detail - 48, 1, A(paper, .26f));
            string prize =
                card.Boss ? Championship.BossPrizes[r]
                : card.Secret ? Championship.SecretPrizes[r]
                : "Stage bonus";
            Label(
                hidden ? "Hidden prize"
                    : journey.Won(r, node) ? "Replay bonus"
                    : prize,
                tx,
                ty + 165,
                24,
                paper
            );
            Label(
                "+" + (journey.Won(r, node) ? card.reward / 4 : card.reward) + " CR",
                side + detail - 24,
                ty + 165,
                24,
                amber,
                0,
                2
            );
            float baseY = bottom - 250;
            bool ride = Button(tx, baseY, detail - 48, 59, true);
            art.Rect(tx, baseY, detail - 48, 59, ride ? paper : A(paper, .09f), 6);
            Color text = ride ? night : paper;
            Label("Car", tx + 15, baseY + 29, 21, text);
            Label(g.machine.name, tx + (detail - 48) * .60f, baseY + 28, 28, text, 1, 1);
            ink.Arrow(tx + 100, baseY + 29, 10, text, -1);
            ink.Arrow(side + detail - 46, baseY + 29, 10, text);
            bool go = Button(tx, baseY + 75, detail - 48, 73);
            art.Rect(
                tx,
                baseY + 75,
                detail - 48,
                73,
                go ? paper
                    : available ? vermilion
                    : A(steel, .12f),
                11
            );
            Label(
                available
                    ? journey.Done(r, node)
                        ? "REPLAY STAGE"
                        : "START STAGE"
                    : "LOCKED",
                tx + 24,
                baseY + 110,
                34,
                go ? night : paper,
                1
            );
            ink.Arrow(side + detail - 54, baseY + 111, 14, go ? night : paper);
            if (journey.Done(r, 6))
            {
                bool again = Button(tx, baseY + 165, detail - 48, 55);
                art.Rect(tx, baseY + 165, detail - 48, 55, again ? paper : A(steel, .12f), 7);
                Label("NEW ROUTES   /   KEEP REWARDS", tx + 14, baseY + 192, 23, again ? night : paper, 2);
            }
            else
                Label("Win the boss stage to advance.", tx, baseY + 191, 21, steel, 3);
            if (g.noticeTime > 0)
            {
                art.Rect(W * .5f - 331, H - 190, 662, 69, night, 11);
                Label(g.notice, W * .5f, H - 156, 24, amber, 0, 1);
            }
            Bottom();
        }

        bool StageCall(Location where)
        {
            var st = g.stage;
            if (st.Complete)
                return false;
            float distance = st.Next - where.distance;
            if (distance > 180)
                return false;
            bool jump = st.card.Boss;
            int n = st.passed;
            string title = jump ? callTitles[st.card.Finale ? n + 1 : 0] : stampTitles[n];
            string text = st.card.Lane(n) > 0 ? "AIM RIGHT" : "AIM LEFT";
            bool good = true;
            if (jump)
            {
                int s = st.card.Jump(n).target;
                good = g.car.speed * 3.6f >= s;
                text = st.Flying
                    ? "HOLD THE LINE"
                    : stampSpeed.Show((o.mph ? CeilToInt(s / 1.609344f) : s, o.mph), static v =>
                        "TARGET   " + v.Item1 + (v.Item2 ? " MPH" : " KM/H")
                    );
            }
            float x = W - 474,
                y = 54;
            art.Rect(x, y, 397, 106, A(night, .92f), 17);
            art.Rect(x, y, 7, 106, amber, 17);
            ink.Icon(jump ? 8 : 2, x + 51, y + 50, 1.51f, amber);
            Label(title, x + 93, y + 30, 33, paper, 1);
            Label(text, x + 89, y + 74, 22, good ? mint : amber);
            if (!st.Flying)
                Label(MarkerDistance(Max(0, RoundToInt(distance / 5) * 5)), x + 371, y + 32, 22, paper, 0, 2);
            return true;
        }
    }
}
