using UnityEngine;
using UnityEngine.InputSystem;
using static Dustbound.Ink;
using static Dustbound.Print;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RallyUI
    {
        readonly DustGame g;
        readonly Print ink;
        PrintLayer art => ink.art;
        Career c => g.career;
        Preferences o => g.prefs;
        Itinerary plan => g.plan;
        float W => ink.W;
        float H => ink.H;
        static readonly string[] Modes = { "Free Drive", "Endless Rally", "Time Attack", "Drift Challenge" };
        static readonly string[] Countries =
        {
            "Cedar Valley",
            "Copper Sands",
            "High Pass",
            "Frostline",
            "Sunfields",
        };
        static readonly string[] Areas = { "Forest", "Desert", "Mountains", "Snow", "Countryside" };
        static readonly string[] Routes = { "Scenic", "Rally", "Extreme" };
        static readonly string[] Skies = { "Clear", "Cloudy", "Rain", "Fog", "Snow", "Dynamic" };
        static readonly string[] Times = { "Afternoon", "Dawn", "Sunset" };
        static readonly string[] Cameras = { "Chase", "Close", "Elevated", "Hood" };
        static readonly string[] Rates = { "Standard", "Frequent", "Off", "Sparse" };
        static readonly string[] Levels = { "Performance", "Balanced", "High" };
        static readonly string[] Surfaces = { "ASPHALT", "GRAVEL", "DIRT", "SAND", "GRASS", "MUD", "SNOW" };
        static readonly string[] HomeItems =
        {
            "PLAY",
            "GARAGE",
            "CAREER",
            "SINGLE-PLAYER RACE",
            "MULTIPLAYER",
            "CHALLENGES",
            "SETTINGS",
            "QUIT",
        };
        static readonly string[] PaintFields =
        {
            "Body paint",
            "Finish",
            "Wheels",
            "Rim colour",
            "Race number",
            "Livery",
            "Decals",
            "Spoiler",
            "Mudflaps",
            "Ride height",
        };

        struct Choice
        {
            public Rect rect;
            public bool adjust;
        }

        readonly Choice[] choices = new Choice[24];
        int count,
            focus;
        float pulse,
            hold;
        bool padActive;
        Vector2 cursor;
        int holdX,
            holdY,
            custom = -1;
        string seedBuffer = "";
        bool typing;
        float L => Max(89, (W - 2310) * .35f);
        public int Focus => focus;

        public RallyUI(DustGame game, Canvas canvas)
        {
            g = game;
            ink = new Print(canvas);
        }

        public void Select(int selected = 0)
        {
            EndEdit(false);
            focus = selected;
            count = 0;
            pulse = 0;
            hold = 0;
            typing = false;
            custom = -1;
        }

        static int Loop(int i, int n) => (i % n + n) % n;

        static string Caps(string s) => s.ToUpperInvariant();

        void Label(string str, float x, float y, int size, Color col, int face = 0, int align = 0) =>
            ink.Label(str, x, y, size, col, face, align);

        bool Button(float x, float y, float w, float h, bool adjust = false)
        {
            choices[count] = new Choice { rect = new Rect(x, y, w, h), adjust = adjust };
            return focus == count++;
        }

        void ClearPreview()
        {
            if (custom != -1 && g.page == Page.Paint)
            {
                custom = -1;
                g.Preview();
            }
        }

        void Move(int next)
        {
            if (focus == next)
                return;
            ClearPreview();
            focus = next;
            pulse = 0;
            g.sounds.Tap();
        }

        public void TrackDriver()
        {
            if (
                Controls.Held(Key.W)
                || Controls.Held(Key.S)
                || Controls.Held(Key.UpArrow)
                || Controls.Held(Key.DownArrow)
                || Controls.Held(Key.A)
                || Controls.Held(Key.D)
                || Controls.Press(Key.Escape)
                || Controls.Press(Key.H)
                || Controls.Held(Key.T)
                || Controls.Press(Key.P)
            )
                padActive = false;
            else if (
                Controls.Pad is Gamepad p
                && (
                    p.rightTrigger.ReadValue() > .1f
                    || p.leftTrigger.ReadValue() > .1f
                    || p.leftStick.ReadValue().sqrMagnitude > .16f
                    || p.dpad.up.isPressed
                    || p.dpad.down.wasPressedThisFrame
                    || p.selectButton.wasPressedThisFrame
                    || p.startButton.wasPressedThisFrame
                    || p.buttonEast.wasPressedThisFrame
                    || p.buttonSouth.wasPressedThisFrame
                )
            )
                padActive = true;
        }

        public void Input(float dt)
        {
            if (EntryInput())
                return;
            pulse = Min(1, pulse + dt * 6.6f);
            var pad = Controls.Pad;
            var m = Controls.Mouse;
            if (typing)
            {
                if (Controls.Back)
                {
                    typing = false;
                    return;
                }
                for (int n = 0; n < 10; n++)
                {
                    if (
                        (
                            Controls.Press(n == 0 ? Key.Digit0 : (Key)((int)Key.Digit1 + n - 1))
                            || Controls.Press((Key)((int)Key.Numpad0 + n))
                        )
                        && seedBuffer.Length < 7
                    )
                        seedBuffer += n;
                }
                if (Controls.Press(Key.Backspace) && seedBuffer.Length > 0)
                    seedBuffer = seedBuffer.Substring(0, seedBuffer.Length - 1);
                if (Controls.Accept)
                {
                    if (int.TryParse(seedBuffer, out var seed))
                    {
                        plan.seed = seed;
                        g.RedrawRoute();
                    }
                    typing = false;
                }
                return;
            }
            if (Controls.Back)
            {
                ClearPreview();
                g.Back();
                return;
            }
            if (CanContinue && Controls.NextStage && journey.ContinueAt(out int region, out int nextNode))
            {
                padActive = !Controls.Press(Key.N);
                journey.current = region;
                g.StartStage(nextNode);
                return;
            }
            if (count == 0)
                return;
            // Keep the hold duration when a menu changes beneath a held key.
            if (focus >= count)
                focus = count - 1;
            int x =
                (Controls.Held(Key.RightArrow) || Controls.Held(Key.D) ? 1 : 0)
                - (Controls.Held(Key.LeftArrow) || Controls.Held(Key.A) ? 1 : 0);
            int y =
                (Controls.Held(Key.DownArrow) || Controls.Held(Key.S) ? 1 : 0)
                - (Controls.Held(Key.UpArrow) || Controls.Held(Key.W) ? 1 : 0);
            if (x != 0 || y != 0 || Controls.Press(Key.Enter))
                padActive = false;
            if (pad != null)
            {
                var ax = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                if (Abs(ax.x) > .54f)
                    x = (int)Sign(ax.x);
                if (Abs(ax.y) > .54f)
                    y = -(int)Sign(ax.y);
                if (ax.magnitude > .51f || pad.buttonSouth.wasPressedThisFrame)
                    padActive = true;
            }
            if (holdX != x || holdY != y)
            {
                hold = 0;
                holdX = x;
                holdY = y;
            }
            bool fresh = hold <= 0;
            hold += dt;
            if (hold > .38f)
            {
                hold = .269f;
                fresh = true;
            }
            if (g.page == Page.Tour && fresh && (x != 0 || y != 0))
            {
                NavigateMap(x, y);
                return;
            }
            if (fresh && y != 0)
            {
                Move(Loop(focus + y, count));
                return;
            }
            if (fresh && x != 0 && choices[focus].adjust)
            {
                Act(x, false);
                return;
            }
            if (Controls.Accept)
            {
                Act(1, true);
                return;
            }
            if (
                g.page == Page.Play
                && (Controls.Press(Key.F) || pad != null && pad.buttonWest.wasPressedThisFrame)
            )
            {
                plan.seed = Random.Range(1000, 999999);
                g.RedrawRoute();
                return;
            }
            if (m == null)
                return;
            Vector2 point = m.position.ReadValue();
            point.y = Screen.height - point.y;
            point /= ink.scale;
            bool click = m.leftButton.wasPressedThisFrame;
            if ((point - cursor).sqrMagnitude < .5f && !click)
                return;
            padActive = false;
            cursor = point;
            if (click && point.y > H - 100 && point.x < L + 244 && g.page != Page.Home)
            {
                ClearPreview();
                g.Back();
                return;
            }
            for (int i = 0; i < count; i++)
            {
                var ch = choices[i];
                if (!ch.rect.Contains(point))
                    continue;
                Move(i);
                if (click)
                {
                    float fx = point.x - ch.rect.x;
                    bool prev = Abs(fx - ch.rect.width * .48f) < 54;
                    bool middle = ch.adjust && !prev && fx < ch.rect.width - 64;
                    Act(prev ? -1 : 1, !ch.adjust || middle);
                }
                return;
            }
        }

        void Act(int dx, bool confirm)
        {
            if (confirm)
                g.sounds.Select();
            else
                g.sounds.Tap();
            var id = focus;
            switch (g.page)
            {
                case Page.Tour:
                    TourAction(id, dx, confirm);
                    break;
                case Page.Multiplayer:
                    RoomAction(id, dx);
                    break;
                case Page.Grid:
                    SetupAction(id, dx);
                    break;
                case Page.Home:
                    if (id == 2)
                    {
                        g.Map();
                        return;
                    }
                    g.Switch(
                        id switch
                        {
                            0 => Page.Play,
                            1 => Page.Garage,
                            2 => Page.Tour,
                            3 => Page.Grid,
                            4 => Page.Multiplayer,
                            5 => Page.Challenges,
                            6 => Page.Settings,
                            _ => Page.Quit,
                        }
                    );
                    break;
                case Page.Quit:
                    if (id == 1)
                        g.Quit();
                    else
                        g.Back();
                    break;
                case Page.Play:
                    switch (id)
                    {
                        case 0:
                            g.StartRun();
                            return;
                        case 1:
                            plan.mode = (EventType)Loop((int)plan.mode + dx, 4);
                            break;
                        case 2:
                            do
                            {
                                g.preview = Loop(g.preview + dx, Career.Fleet);
                            } while (!c.Own(g.preview));
                            c.selected = g.preview;
                            g.Preview();
                            if (c.garage == 1)
                                g.Say("Unlock more cars in the garage");
                            return;
                        case 3:
                            plan.start = (Biome)Loop((int)plan.start + dx, 5);
                            if (plan.start == Biome.Desert && plan.weather == Weather.Snow)
                                plan.weather = Weather.Clear;
                            break;
                        case 4:
                            plan.profile = (Route)Loop((int)plan.profile + dx, 3);
                            break;
                        case 5:
                            plan.tour = !plan.tour;
                            break;
                        case 6:
                            do
                            {
                                plan.weather = (Weather)Loop((int)plan.weather + dx, 6);
                            } while (plan.start == Biome.Desert && plan.weather == Weather.Snow);
                            g.lightRig.Set(plan, 0);
                            return;
                        case 7:
                            plan.light = (Sun)Loop((int)plan.light + dx, 3);
                            g.lightRig.Set(plan, 0);
                            return;
                        case 8:
                            if (confirm && !padActive)
                            {
                                typing = true;
                                seedBuffer = "";
                                return;
                            }
                            plan.seed = Loop(plan.seed + dx, 10000000);
                            break;
                        case 9:
                            plan.events = (EventDensity)Loop((int)plan.events + dx, 4);
                            break;
                        case 10:
                            plan.relaxed = !plan.relaxed;
                            break;
                    }
                    g.RedrawRoute();
                    break;
                case Page.Garage:
                    if (id == 0)
                    {
                        g.preview = Loop(g.preview + dx, Career.Fleet);
                        g.Preview();
                        return;
                    }
                    if (id == 1)
                    {
                        if (!g.isOwned && g.preview >= 6)
                        {
                            g.Say(
                                g.preview == 6
                                    ? "Win the Copper Sands secret stage"
                                    : "Win the Frostline secret stage"
                            );
                            return;
                        }
                        if (!g.isOwned && !c.Buy(g.machine.price))
                        {
                            g.Say("Earn more credits on the road");
                            return;
                        }
                        c.garage |= 1 << g.preview;
                        c.selected = g.preview;
                        g.Save();
                        g.Say(g.machine.name + " selected");
                        return;
                    }
                    if (!g.isOwned)
                    {
                        g.Say("Unlock this car first");
                        return;
                    }
                    if (id == 2 || id == 3)
                        g.Switch(id == 2 ? Page.Paint : Page.Tune);
                    else
                    {
                        c.selected = g.preview;
                        g.Save();
                        g.Switch(Page.Play);
                    }
                    break;
                case Page.Paint:
                    PaintAction(dx, confirm);
                    break;
                case Page.Tune:
                    int mask = 1 << id;
                    if ((g.trim.ownedParts & mask) == 0)
                    {
                        if (!c.Buy(Outfit.Prices[id]))
                        {
                            g.Say("Earn more credits on the road");
                            return;
                        }
                        g.trim.ownedParts |= mask;
                    }
                    g.trim.parts ^= mask;
                    g.Save();
                    break;
                case Page.Settings:
                    switch (id)
                    {
                        case 0:
                            o.quality = Loop(o.quality + dx, 3);
                            break;
                        case 1:
                            o.limit = DustGame.Limits[
                                Loop(System.Array.IndexOf(DustGame.Limits, o.limit) + dx, DustGame.Limits.Length)
                            ];
                            break;
                        case 2:
                            o.resolution = Loop(o.resolution + dx, DustGame.Sizes.Length);
                            g.Resolution();
                            break;
                        case 3:
                            o.screen = 1 - o.screen;
                            g.Resolution();
                            break;
                        case 4:
                            o.volume = Step(o.volume, dx);
                            break;
                        case 5:
                            g.Switch(Page.Controls);
                            return;
                        case 6:
                            o.effects = Step(o.effects, dx);
                            break;
                        case 7:
                            o.music = Step(o.music, dx);
                            break;
                        case 8:
                            o.damage = !o.damage;
                            break;
                    }
                    g.ApplyPreferences();
                    g.Save();
                    break;
                case Page.Controls:
                    switch (id)
                    {
                        case 0:
                            o.steering = Clamp(o.steering + .1f * dx, .4f, 1.8f);
                            break;
                        case 1:
                            o.deadZone = Clamp(o.deadZone + .02f * dx, 0, .4f);
                            break;
                        case 2:
                            o.assist = Step(o.assist, dx);
                            break;
                        case 3:
                            o.camera = Loop(o.camera + dx, 4);
                            break;
                        case 4:
                            o.fov = Clamp(o.fov + dx * 2, 44, 78);
                            break;
                        case 5:
                            o.notes = !o.notes;
                            break;
                        case 6:
                            o.chaseDistance = Clamp((Round(o.chaseDistance * 20) + dx) * .05f, .8f, 1.3f);
                            break;
                        case 7:
                            o.cornerLook = Step(o.cornerLook, dx);
                            break;
                        case 8:
                            o.ghost = !o.ghost;
                            break;
                        case 9:
                            o.mph = !o.mph;
                            break;
                    }
                    g.ApplyPreferences();
                    g.Save();
                    break;
                case Page.Challenges:
                    g.Back();
                    break;
                case Page.Pause:
                    if (g.race?.Online == true)
                    {
                        if (id == 0)
                            g.Back();
                        else if (id == 1)
                        {
                            g.Recover();
                            g.Back();
                        }
                        else
                        {
                            g.room.Close();
                            g.Switch(Page.Multiplayer);
                        }
                        break;
                    }
                    if (id == 0)
                        g.Back();
                    else if (id == 1)
                        g.StartRun();
                    else if (id == 2)
                        g.Switch(Page.Photo);
                    else if (id == 3)
                        g.Switch(Page.Settings);
                    else if (id == 4)
                        g.Repair();
                    else if (g.race != null)
                        g.Switch(Page.Grid);
                    else if (g.OnTour)
                        g.Map(-1, plan.card.node);
                    else
                        g.Switch(Page.Home);
                    break;
                case Page.Results:
                    if (g.race != null)
                    {
                        if (id == 0)
                            g.Rematch();
                        else
                            g.Switch(id == 1 ? (g.race.Online ? Page.Multiplayer : Page.Grid) : Page.Home);
                        break;
                    }
                    if (g.OnTour)
                    {
                        if (id == 0)
                            g.Map(
                                plan.card.Boss && plan.card.region < 5 ? plan.card.region + 1 : plan.card.region
                            );
                        else if (id == 1)
                            g.StartRun();
                        else
                            g.Switch(Page.Home);
                        break;
                    }
                    if (id == 0)
                        g.StartRun();
                    else if (id == 1)
                        g.Switch(Page.Play);
                    else
                        g.Switch(Page.Home);
                    break;
            }
        }

        static float Step(float v, int dx) => Clamp01((Round(v * 20) + dx) * .05f);

        int Cosmetic(Outfit a, int id) =>
            id switch
            {
                0 => a.paint,
                1 => a.finish,
                2 => a.wheel,
                3 => a.rim,
                4 => a.number,
                5 => a.pattern,
                6 => a.decal,
                7 => a.spoiler,
                8 => a.flap,
                _ => a.lift,
            };

        static void SetCosmetic(Outfit a, int id, int value)
        {
            switch (id)
            {
                case 0:
                    a.paint = value;
                    break;
                case 1:
                    a.finish = value;
                    break;
                case 2:
                    a.wheel = value;
                    break;
                case 3:
                    a.rim = value;
                    break;
                case 4:
                    a.number = value;
                    break;
                case 5:
                    a.pattern = value;
                    break;
                case 6:
                    a.decal = value;
                    break;
                case 7:
                    a.spoiler = value;
                    break;
                case 8:
                    a.flap = value;
                    break;
                default:
                    a.lift = value;
                    break;
            }
        }

        static string[] Choices(int id) =>
            id switch
            {
                0 => Outfit.Names,
                1 => Outfit.Finishes,
                2 => Outfit.WheelNames,
                3 => Outfit.RimNames,
                4 => null,
                5 => Outfit.LiveryNames,
                6 => Outfit.Decals,
                7 => Outfit.Wings,
                8 => Outfit.Flaps,
                _ => Outfit.Heights,
            };

        bool Available(int id, int value)
        {
            int m = 1 << value;
            return id switch
            {
                0 => (g.trim.ownedPaint & m) != 0,
                2 => (g.trim.ownedWheels & m) != 0,
                5 => (g.trim.ownedLiveries & m) != 0,
                _ => true,
            };
        }

        int Price(int id) =>
            id == 0 ? 155
            : id == 2 ? 255
            : 325;

        static string Special(int id, int item) =>
            (id, item) switch
            {
                (0, 7) => Career.Titles[5],
                (0, 8) => Career.Titles[1],
                (0, 9) => Career.Titles[3],
                (0, 10) => "Win the Triple Crown",
                (2, 4) => "Cedar Valley secret",
                (2, 5) => "The Traverse secret",
                (5, 5) => "Sunfields secret",
                (5, 6) => "High Pass secret",
                _ => null,
            };

        void PaintAction(int dx, bool confirm)
        {
            int id = focus;
            if (confirm && custom >= 0)
            {
                if (Special(id, custom) != null)
                {
                    g.Say(Special(id, custom));
                    return;
                }
                if (!c.Buy(Price(id)))
                {
                    g.Say("Earn more credits on the road");
                    return;
                }
                if (id == 0)
                    g.trim.ownedPaint |= 1 << custom;
                if (id == 2)
                    g.trim.ownedWheels |= 1 << custom;
                if (id == 5)
                    g.trim.ownedLiveries |= 1 << custom;
            }
            else
                custom = Loop((custom < 0 ? Cosmetic(g.trim, id) : custom) + dx, Choices(id)?.Length ?? 100);
            if (Available(id, custom))
            {
                SetCosmetic(g.trim, id, custom);
                custom = -1;
                g.Preview();
                g.Save();
            }
            else
            {
                var preview = JsonUtility.FromJson<Outfit>(JsonUtility.ToJson(g.trim));
                SetCosmetic(preview, id, custom);
                g.Preview(preview);
            }
        }
    }
}
