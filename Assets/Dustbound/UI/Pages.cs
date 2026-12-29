using UnityEngine;
using static Dustbound.Ink;
using static Dustbound.Print;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RallyUI
    {
        public void Draw()
        {
            ink.Begin();
            count = 0;
            if (g.page == Page.Tour)
                DrawMap();
            else if (g.page == Page.Race)
                DriveDisplay();
            else if (g.page == Page.Results && g.race != null)
                Standings();
            else if (g.page == Page.Photo)
            {
                if (g.noticeTime > 0)
                {
                    art.Rect(W * .5f - 279, 64, 558, 61, A(night, .85f), 10);
                    Label(g.notice, W * .5f, 94, 23, paper, 0, 1);
                }
                if (g.visible)
                {
                    art.Wash(0, H - 200, W, 200, A(night, 0), A(night, .85f), true);
                    Label("PHOTO MODE", L, H - 64, 35, paper, 1);
                    Label(
                        padActive
                            ? "STICKS    Move / look       LT  RT    Height       LB  RB    Zoom       A    Hide       Y    Save       B    Back"
                            : "W A S D    Move      Q  E    Height      RMB    Look      SCROLL    Zoom      H    Hide      F12    Save      P    Exit",
                        W - L,
                        H - 63,
                        22,
                        paper,
                        0,
                        2
                    );
                }
            }
            else
            {
                bool home = g.page == Page.Home;
                bool wide = g.page == Page.Challenges || g.page == Page.Controls;
                bool over = g.page == Page.Pause || g.page == Page.Results || g.page == Page.Quit || wide;
                if (over)
                    art.Rect(0, 0, W, H, A(night, wide ? .91f : .64f));
                float solid =
                    home ? L + 263
                    : g.InBay ? L + 505
                    : L + 471;
                art.Wash(0, 0, solid, H, A(night, home ? .9f : .96f), A(night, home ? .71f : .90f));
                art.Wash(solid, 0, home ? W * .32f : W * .24f, H, A(night, home ? .71f : .90f), A(night, 0));
                art.Wash(0, H - 366, W, 366, A(night, 0), A(night, .93f), true);
                art.Wash(0, 0, W, 158, A(night, .46f), A(night, 0), true);
                art.alpha = Clamp01(.17f + g.elapsed * 5.7f);
                art.shift = -33 * Pow(1 - Clamp01(g.elapsed * 4.4f), 3);
                if (!home)
                {
                    ink.Mark(L, 55, .63f);
                    Label("DUSTBOUND", L + 57, 68, 35, paper, 1);
                    art.Rect(L, 112, 592, 1, A(paper, .27f));
                }
                if (!over || wide)
                {
                    art.Rect(W - L - 178, 45, 177, 52, A(night, .83f), 11);
                    ink.Icon(5, W - L - 145, 71, .86f, amber);
                    Label(c.credits.ToString("N0") + " CR", W - L - 15, 70, 25, paper, 0, 2);
                }
                switch (g.page)
                {
                    case Page.Home:
                        Home();
                        break;
                    case Page.Multiplayer:
                        PrivateMenu();
                        break;
                    case Page.Grid:
                        GridSetup();
                        break;
                    case Page.Play:
                        DriveSetup();
                        break;
                    case Page.Garage:
                    case Page.Paint:
                    case Page.Tune:
                        Garage();
                        break;
                    case Page.Settings:
                    case Page.Controls:
                        Settings();
                        break;
                    case Page.Challenges:
                        Challenges();
                        break;
                    default:
                        Overlay();
                        break;
                }
                if (g.noticeTime > 0)
                {
                    art.Rect(W * .5f - 292, H - 171, 584, 58, A(night, .95f), 10);
                    Label(g.notice, W * .5f, H - 143, 24, amber, 0, 1);
                }
                Bottom();
            }
            ink.End();
        }

        void Bottom()
        {
            art.Rect(L, H - 110, W - L * 2, 1.5f, A(paper, .32f));
            float x = L;
            void Hint(string key, string action, float advance)
            {
                float width = Max(39, key.Length * 13 + 21);
                art.Rect(x, H - 73, width, 34, A(paper, .16f), 5);
                Label(key, x + width * .5f + 2, H - 57, 19, paper, 0, 1);
                Label(action, x + width + 16, H - 57, 20, paper);
                x += advance;
            }
            if (g.page != Page.Home)
                Hint(padActive ? "B" : "ESC", "Back", 170);
            if (g.page != Page.Challenges)
            {
                Hint(padActive ? "A" : "ENTER", typing ? "Apply" : "Select", 189);
                if (count > 0 && focus < count && choices[focus].adjust)
                    Hint(padActive ? "L / R" : "A / D", "Change", 205);
            }
            if (g.InBay)
                Hint(padActive ? "RS" : "Q / E", "Orbit", 173);
            if (CanContinue && journey.ContinueAt(out int region, out int node))
                Hint(padActive ? "X" : "N", SuggestedStage(region, node), 510);
            if (g.page == Page.Play)
                Hint(padActive ? "X" : "F", "Random seed", 213);
            if (g.page == Page.Home)
            {
                ink.Icon(8, W - L - 231, H - 58, 1.01f, paper);
                Label("CEDAR   /   RALLY CLUB", W - L, H - 58, 20, paper, 0, 2);
            }
            else if (!g.InRun)
                Label(
                    g.page == Page.Multiplayer ? "PRIVATE RACING" : "LOCAL PROFILE",
                    W - L,
                    H - 58,
                    19,
                    steel,
                    0,
                    2
                );
        }

        void Action(string title, float y, int icon = -1, float width = 510, float h = 75)
        {
            bool on = Button(L, y, width, h);
            float emph = on ? SmoothStep(0, 1, pulse) : 0;
            if (on)
            {
                art.Rect(L - 5, y, width - 14 + 12 * emph, h, vermilion, 16);
                art.Rect(L + width + 8 + 12 * emph, y, 6, h, paper, 16);
                ink.Arrow(L + width - 39 + 10 * emph, y + h * .51f, 14, paper);
            }
            else if (icon < 0)
                art.Rect(L, y, width, h, A(paper, .075f), 10);
            if (icon >= 0)
                ink.Icon(icon, L + 43 + emph * 4, y + h * .5f, 1.16f, paper);
            Label(title, L + (icon < 0 ? 27 : 85) + emph * 6, y + h * .48f, icon >= 0 ? 40 : 32, paper, 1);
        }

        void Home()
        {
            float baseY = H * .095f;
            ink.Mark(L, baseY, 1);
            Label("A R C A D E    /    R A L L Y", L + 90, baseY + 24, 21, paper);
            Label("DUSTBOUND", L - 8, baseY + 130, 155, paper, 1);
            art.Rect(L, baseY + 232, 64, 5, vermilion, 3);
            float y = baseY + 260;
            for (int i = 0; i < HomeItems.Length; i++)
                Action(
                    HomeItems[i],
                    y + i * 70,
                    i switch
                    {
                        0 => 0,
                        1 => 1,
                        2 => 8,
                        3 => 9,
                        4 => 10,
                        5 => 2,
                        6 => 3,
                        _ => 4,
                    },
                    535,
                    65
                );
            CarTag();
        }

        void CarTag()
        {
            var car = g.machine.Tune(g.trim.parts);
            float x = W - L;
            Label(car.name, x, H - 215, 59, paper, 1, 2);
            Label(
                Caps(car.category) + "    /    " + car.drive + "    /    " + RoundToInt(car.hp) + " HP",
                x,
                H - 161,
                21,
                paper,
                0,
                2
            );
            art.Rect(x - 62, H - 270, 62, 5, vermilion, 3);
        }

        const float rowWidth = 598;

        void Row(string name, string value, float y, bool change = true, float h = 61, Color special = default)
        {
            bool picked = Button(L, y, rowWidth, h, change);
            if (picked)
            {
                art.Rect(L, y, rowWidth, h, A(paper, .98f), 9);
                art.Rect(L - 1, y, 7, h, vermilion, 9);
            }
            else
            {
                art.Rect(L, y, rowWidth, h, A(paper, .071f), 9);
            }
            Color c = picked ? night : paper;
            float mid = y + h * .5f;
            Label(name, L + 24, mid, 24, picked ? night : steel, 3);
            if (change)
            {
                ink.Arrow(L + 285, mid, 9, picked ? vermilion : steel, -1);
                ink.Arrow(L + 571, mid, 9, picked ? vermilion : steel);
            }
            Label(
                value,
                L + (change ? 427 : 570),
                mid,
                25,
                !picked && special != default ? special : c,
                0,
                change ? 1 : 2
            );
        }

        void Title(string text) => Label(text, L, 176, 68, paper, 1);

        void DriveSetup()
        {
            Title("SET THE ROUTE");
            Action("START ENGINE", 249, -1, rowWidth - 16, 70);
            float y = 338;
            const float step = 61,
                height = 54;
            Row("Mode", Modes[(int)plan.mode], y, true, height);
            Row("Vehicle", g.machine.name, y + step, true, height);
            Row("Region", Countries[(int)plan.start], y + step * 2, true, height);
            Row("Road", Routes[(int)plan.profile], y + step * 3, true, height);
            Row("Landscape", plan.tour ? "Tour" : "Stay local", y + step * 4, true, height);
            Row("Weather", Skies[(int)plan.weather], y + step * 5, true, height);
            Row("Light", Times[(int)plan.light], y + step * 6, true, height);
            Row("Route seed", typing ? seedBuffer + "_" : plan.seed.ToString("D4"), y + step * 7, true, height);
            Row("Road events", Rates[(int)plan.events], y + step * 8, true, height);
            bool free = plan.mode == EventType.FreeDrive && plan.events != EventDensity.Off;
            if (free)
                Row("Major hazards", plan.relaxed ? "Off" : "On", y + step * 9, true, height);
            string hint =
                typing ? "Type up to 7 digits and press Enter"
                : focus == 10 ? "Off keeps gentle events and removes major hazards"
                : focus == 9 && plan.mode == EventType.TimeAttack ? "Choose Off to race your original ghost"
                : focus == 9 ? "Spacing varies by seed and road conditions"
                : focus == 8 && padActive ? "D-pad to adjust the seed or X to randomize"
                : focus == 8 ? "Select the seed to type a route number"
                : plan.events == EventDensity.Off ? "Original route without road events"
                : plan.start switch
                {
                    Biome.Forest => "Watch for muddy fords among the pines",
                    Biome.Desert => "The loose sand slows your driven wheels",
                    Biome.Alpine => "Steer into gusts on exposed slopes",
                    Biome.Snow => "Brake before the blue ice",
                    _ => "Leave space for work crews and farm vehicles",
                };
            Label(hint, L + 5, free ? 969 : 914, 21, steel, 3);
            string caption = plan.mode switch
            {
                EventType.TimeAttack => "2.0 KM    /    GOLD  "
                    + RallyRun.Clock(
                        plan.profile == Route.Scenic ? 75
                        : plan.profile == Route.Rally ? 94
                        : 119
                    ),
                EventType.DriftChallenge => "90 SECONDS    /    LINK YOUR SLIDES",
                EventType.EndlessRally => "CHECKPOINTS EVERY 500 M",
                _ => "ENDLESS    /    NO TIMER",
            };
            Label(
                Caps(Areas[(int)plan.start]) + "    /    " + Caps(Routes[(int)plan.profile]),
                W - L,
                H - 254,
                21,
                paper,
                0,
                2
            );
            Label(Caps(Modes[(int)plan.mode]), W - L, H - 202, 61, paper, 1, 2);
            Label(caption, W - L, H - 151, 22, paper, 0, 2);
            if (plan.mode == EventType.TimeAttack && c.Best(plan) is Record best)
            {
                var x = W - L;
                art.Rect(x - 310, H - 352, 305, 53, A(night, .8f), 11);
                Label(
                    "BEST    " + RallyRun.Clock(best.seconds) + "    /    " + Caps(RallyRun.Medals[best.medal]),
                    x - 16,
                    H - 327,
                    21,
                    amber,
                    0,
                    2
                );
            }
        }

        // Standing start on a dry, level road. Recorded from the stock physics
        // tests in AgentScripts/Handling.cs, separate from fitted performance parts.
        static readonly string[] Hundred = { "5.33", "4.45", "3.92", "3.57", "3.52", "2.70", "3.51", "3.31" };

        void Garage()
        {
            float y = 247;
            var car = g.machine.Tune(g.trim.parts);
            string carName = g.machine.name;
            if (g.page == Page.Garage)
            {
                Title("GARAGE");
                Row("Vehicle   " + (g.preview + 1) + " / " + Career.Fleet, carName, y, true, 73);
                string choose =
                    g.isOwned ? (g.preview == c.selected ? "SELECTED" : "SELECT CAR")
                    : g.preview >= 6 ? "SECRET    /    " + (g.preview == 6 ? "COPPER SANDS" : "FROSTLINE")
                    : "UNLOCK    /    " + car.price.ToString("N0") + " CR";
                Action(choose, y + 93, -1, rowWidth - 16);
                Action("CUSTOMIZE", y + 181, -1, rowWidth - 16);
                Action("PERFORMANCE", y + 269, -1, rowWidth - 16);
                Action("PLAY", y + 357, -1, rowWidth - 16);
                Label(Caps(car.category) + "    /    " + car.drive, L + 2, 749, 32, amber, 2);
                Label(car.character, L + 2, 794, 24, paper, 3);
                Label(RoundToInt(car.hp) + " HP", L, 870, 37, paper, 1);
                Label(RoundToInt(car.mass) + " KG", L + 137, 870, 37, paper, 1);
                Label(Speed(car.vmax) + " " + SpeedUnit, L + 288, 870, 37, paper, 1);
                Label(Hundred[g.preview] + " S", L + 463, 870, 37, paper, 1);
                Label("POWER", L, 915, 17, steel);
                Label("WEIGHT", L + 137, 915, 17, steel);
                Label("TOP SPEED", L + 288, 915, 17, steel);
                Label("0–100  STOCK", L + 463, 915, 17, steel);
                if (!g.isOwned)
                    ink.Icon(7, W - L - 26, H - 310, 1.1f, amber);
            }
            else if (g.page == Page.Paint)
            {
                Title("CUSTOMIZE");
                for (int i = 0; i < 10; i++)
                {
                    int val = focus == i && custom != -1 ? custom : Cosmetic(g.trim, i);
                    var list = Choices(i);
                    Row(PaintFields[i], list == null ? val.ToString("00") : list[val], y + 64 * i, true, 57);
                    if (i == 0)
                    {
                        art.Rect(L + 219, y + 14, 31, 29, Hex(Outfit.Colours[val]), 6);
                    }
                }
                if (custom >= 0)
                {
                    string info = Special(focus, custom) is string goal
                        ? "Reward    /    " + goal
                        : "Select to unlock    /    " + Price(focus) + " CR";
                    Label(info, L + 4, 923, 25, amber);
                }
                else
                    Label("Changes save automatically", L + 4, 923, 22, steel, 3);
            }
            else
            {
                Title("PERFORMANCE");
                for (int i = 0; i < 6; i++)
                {
                    int m = 1 << i;
                    bool equipped = (g.trim.parts & m) != 0;
                    string cost =
                        (g.trim.ownedParts & m) == 0 ? Outfit.Prices[i] + " CR"
                        : equipped ? "Installed"
                        : "Fit part";
                    Row(Outfit.Workshop[i], cost, y + 79 * i, false, 70, equipped ? mint : amber);
                }
                string hint = focus switch
                {
                    0 => "More power and stronger acceleration",
                    1 => "Firmer damping and more wheel travel",
                    2 => "Extra grip on every surface",
                    3 => "More stopping force under heavy braking",
                    4 => "Lower mass and quicker acceleration",
                    _ => "Send more torque to the tyre with better grip",
                };
                Label(hint, L + 5, 771, 24, steel, 3);
                Label(
                    RoundToInt(car.hp)
                        + " HP   /   "
                        + RoundToInt(car.mass)
                        + " KG   /   "
                        + Speed(car.vmax)
                        + " "
                        + SpeedUnit,
                    L + 5,
                    835,
                    39,
                    paper,
                    1
                );
                Label("Select to buy, install or remove a part", L + 5, 908, 22, steel, 3);
            }
            CarTag();
        }

        static string Pct(float x) => RoundToInt(x * 100) + "%";

        void Settings()
        {
            Title(g.page == Page.Settings ? "SETTINGS" : "CONTROLS");
            float y = 249;
            if (g.page == Page.Settings)
            {
                var sz = DustGame.Sizes[o.resolution];
                Row("Graphics", Levels[o.quality], y);
                Row(
                    "Frame limit",
                    o.limit == 1 ? "VSync"
                        : o.limit == -1 ? "Unlimited"
                        : o.limit + " FPS",
                    y + 75
                );
                Row("Resolution", o.resolution == 0 ? "Desktop" : sz.x + " × " + sz.y, y + 150);
                Row("Display", o.screen == 0 ? "Borderless" : "Windowed", y + 225);
                Row("Master volume", Pct(o.volume), y + 300);
                Row("Controls & camera", "Open", y + 375, false);
                Row("Sound effects", Pct(o.effects), y + 450);
                Row("Music", Pct(o.music), y + 525);
                Row("Damage", o.damage ? "On" : "Off", y + 600);
                if (focus == 8)
                    Label("Body damage and power loss. Repair from Pause.", L + 4, 936, 21, steel, 3);
            }
            else
            {
                Row("Steering", Pct(o.steering), y);
                Row("Stick deadzone", Pct(o.deadZone), y + 66);
                Row("Steering assist", Pct(o.assist), y + 132);
                Row("Camera", Cameras[o.camera], y + 198);
                Row("Field of view", RoundToInt(o.fov) + "°", y + 264);
                Row("Pace notes", o.notes ? "On" : "Off", y + 330);
                Row("Chase distance", Pct(o.chaseDistance), y + 396);
                Row("Look into turns", Pct(o.cornerLook), y + 462);
                Row("Time Attack ghost", o.ghost ? "On" : "Off", y + 528);
                Row("Speed units", o.mph ? "mph" : "km/h", y + 594);
                string info = focus switch
                {
                    1 => "Ignore small stick movements near the centre",
                    2 => "Adds countersteer to help catch a slide",
                    5 => "Corner grades run from 1 (tight) to 4 (fast)",
                    6 => "Changes the distance of all three chase views",
                    7 => "Shift the view gently toward the next corner",
                    8 => "Follow your fastest drive on this route",
                    9 => "Applies to the speedometer, car stats and jump targets",
                    _ => "Hold V or LB to look behind you",
                };
                Label(info, L + 4, 936, 21, steel, 3);
                Help();
            }
        }

        void Help()
        {
            float x = W * .51f;
            Label("DRIVING", x, 179, 42, paper, 1);
            string[] a =
            {
                "Accelerate",
                "Brake / reverse",
                "Steer",
                "Handbrake",
                "Change camera",
                "Reset car",
                "Photo mode",
                "Pause",
                "Look behind",
                "Cycle HUD",
                "Restart offline",
            };
            string[] b =
            {
                "W / UP",
                "S / DOWN",
                "A D / ARROWS",
                "SPACE",
                "C",
                "R",
                "P",
                "ESC",
                "V",
                "H",
                "HOLD T",
            };
            string[] d =
            {
                "RT",
                "LT",
                "LEFT STICK",
                "A / X",
                "RB",
                "Y",
                "VIEW",
                "MENU",
                "LB",
                "D-PAD DOWN",
                "HOLD UP",
            };
            for (int i = 0; i < a.Length; i++)
            {
                float y = 266 + i * 64;
                Label(a[i], x, y, 25, paper, 3);
                Label(b[i], x + 264, y, 23, amber);
                Label(d[i], x + 487, y, 23, steel);
                art.Rect(x, y + 32, 652, 1, A(paper, .21f));
            }
        }

        void Challenges()
        {
            Title("CHALLENGES");
            for (int i = 0; i < 6; i++)
            {
                float y = 260 + i * 96;
                bool won = c.Done(i);
                art.Rect(L, y, 61, 62, won ? mint : A(paper, .13f), 9);
                if (won)
                    ink.Icon(6, L + 34, y + 33, 1.22f, night);
                else
                    Label("0" + (i + 1), L + 34, y + 29, 29, steel, 1, 1);
                string paint =
                    i == 1 ? "   /   Petal"
                    : i == 3 ? "   /   Glacier"
                    : i == 5 ? "   /   Graphite"
                    : "";
                Label(Caps(Career.Titles[i]), L + 92, y + 11, 31, paper, 1);
                Label((i == 0 && o.mph ? "Reach 87 mph" : Career.Goals[i]) + paint, L + 92, y + 49, 22, steel, 3);
                Label(
                    won ? "DONE" : "+" + Career.Reward[i] + " CR",
                    L + 738,
                    y + 28,
                    23,
                    won ? mint : amber,
                    0,
                    2
                );
            }
            Action("BACK TO MENU", 865, -1, 428, 68);
            float x = Max(L + 835, W * .555f);
            Label("DRIVER LOG", x, 176, 55, paper, 1);
            void Stat(int i, string title, string value)
            {
                float y = 255 + i * 52;
                Label(title, x, y, 23, steel, 3);
                Label(value, W - L, y, 26, paper, 0, 2);
                if (i < 13)
                    art.Rect(x, y + 26, W - L - x, 1, A(paper, .19f));
            }
            Stat(0, "Distance", (c.odometer * .001).ToString("N2") + " km");
            Stat(1, "Top speed", Speed(c.fastest) + (o.mph ? " mph" : " km/h"));
            Stat(2, "Longest drift", c.longest.ToString("F2") + " s");
            Stat(3, "Stages finished", c.stages.ToString());
            Stat(4, "Best on current route", c.Best(plan) is Record best ? RallyRun.Clock(best.seconds) : "—");
            Stat(5, "Endless best", c.bestScore.ToString("N0"));
            Stat(6, "Drift best", c.bestDriftScore.ToString("N0"));
            Stat(7, "Credits earned", c.earned.ToString("N0") + " CR");
            Stat(8, "Favourite car", c.odometer < 1 ? "—" : g.handling.cars[c.Favourite].name);
            Stat(9, "Gold medals", c.gold.ToString());
            Stat(10, "Jumps landed", c.jumps.ToString("N0"));
            Stat(11, "Longest airtime", c.jumps > 0 ? c.longestAir.ToString("F2") + " s" : "—");
            Stat(12, "Longest jump", c.jumps > 0 ? c.farthestAir.ToString("F1") + " m" : "—");
            Stat(13, "Airtime points", c.airPoints.ToString("N0"));
        }

        void Overlay()
        {
            if (g.page == Page.Quit)
            {
                Title("LEAVE THE ROAD?");
                Label("Your progress is saved on this PC.", L, 295, 26, steel, 3);
                Action("STAY", 385);
                Action("QUIT TO DESKTOP", 477);
                return;
            }
            var run = g.run;
            if (g.page == Page.Pause)
            {
                if (g.race?.Online == true)
                {
                    Title("RACE MENU");
                    Label("The race continues while this menu is open.", L, 277, 25, amber, 3);
                    Action("RESUME", 356);
                    Action("RECOVER CAR", 445);
                    Action(g.room.Host ? "END ROOM FOR ALL" : "LEAVE ROOM", 534);
                    return;
                }
                RunSummary();
                Title("PAUSED");
                Label(
                    (g.race != null ? Caps(Formats[(int)g.race.mode]) : Caps(Modes[(int)plan.mode]))
                        + "    /    "
                        + (run.metres / 1000).ToString("F2")
                        + " KM",
                    L,
                    277,
                    25,
                    steel
                );
                Action("RESUME", 356);
                Action("RESTART", 445);
                Action("PHOTO MODE", 534);
                Action("SETTINGS", 623);
                Action(g.prefs.damage ? "REPAIR & WASH" : "WASH CAR", 712);
                Action(
                    g.race != null ? "RACE SETUP"
                        : g.OnTour ? "REGION MAP"
                        : "MAIN MENU",
                    801
                );
                Label("+" + run.Earned.ToString("N0") + " CR    /    SAVED TO PROFILE", L + 4, 929, 21, amber);
            }
            else
            {
                Title(
                    run.Timed
                        ? run.medal == 0
                            ? "STAGE FINISH"
                            : Caps(RallyRun.Medals[run.medal]) + "   /   FINISH"
                        : "DRIFT COMPLETE"
                );
                Label(
                    run.Timed ? RallyRun.Clock(run.seconds) : run.Total.ToString("N0") + " PTS",
                    L,
                    315,
                    111,
                    paper,
                    1
                );
                Label(StageResult(run), L, 405, 25, amber);
                AirRecap(W - L, H - 204);
                Label(
                    "+"
                        + run.Earned
                        + " CR     /     "
                        + Speed(run.bestSpeed)
                        + " "
                        + SpeedUnit
                        + "     /     "
                        + run.crashes
                        + " IMPACTS",
                    L,
                    479,
                    23,
                    paper
                );
                if (run.Timed)
                    Label(
                        "GOLD  "
                            + RallyRun.Clock(run.Gold)
                            + "    SILVER  "
                            + RallyRun.Clock(run.Silver)
                            + "    BRONZE  "
                            + RallyRun.Clock(run.Bronze),
                        L,
                        538,
                        21,
                        steel,
                        2
                    );
                else
                    Label(
                        run.drifts + " DRIFTS     /     " + run.highestDrift.ToString("F2") + " S LONGEST",
                        L,
                        538,
                        24,
                        steel
                    );
                if (run.Timed)
                {
                    var x = W - L;
                    Label("STAGE LOG", x, H - 438, 42, paper, 1, 2);
                    Label(
                        "GATES    " + run.gates + " / 4       RECOVERIES    " + run.recoveries,
                        x,
                        H - 369,
                        23,
                        paper,
                        0,
                        2
                    );
                    Label(
                        "PREVIOUS BEST    " + (run.previousBest > 0 ? RallyRun.Clock(run.previousBest) : "—"),
                        x,
                        H - 316,
                        23,
                        paper,
                        0,
                        2
                    );
                    Label("SEED    " + plan.seed.ToString("D4"), x, H - 263, 23, steel, 0, 2);
                }
                if (g.OnTour)
                {
                    bool boss = plan.card.Boss;
                    string msg =
                        run.prize == null
                            ? Caps(plan.card.name) + "     /     +" + run.stageCredit + " CR"
                            : "AWARD    /    " + Caps(run.prize);
                    Label(msg, W - L, H - 532, 32, amber, 1, 2);
                    if (boss)
                        Label(
                            plan.card.Finale
                                ? "TOUR COMPLETE"
                                : Caps(Championship.Regions[plan.card.region + 1]) + "   /   UNLOCKED",
                            W - L,
                            H - 588,
                            36,
                            mint,
                            1,
                            2
                        );
                    Action(boss && !plan.card.Finale ? "NEXT REGION" : "REGION MAP", 618);
                    Action("RETRY", 707);
                }
                else
                {
                    Action("RETRY", 618);
                    Action("CHANGE ROUTE", 707);
                }
                Action("MAIN MENU", 796);
            }
        }
    }
}
