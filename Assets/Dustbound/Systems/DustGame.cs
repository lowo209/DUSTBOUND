using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public enum Page
    {
        Home,
        Play,
        Garage,
        Paint,
        Tune,
        Challenges,
        Settings,
        Controls,
        Quit,
        Race,
        Pause,
        Results,
        Photo,
        Tour,
        Grid,
        Multiplayer,
    }

    public sealed partial class DustGame : MonoBehaviour
    {
        public RaceRoom room { get; private set; }
        public RallyTuning handling;
        public Canvas ui;
        public RallyCar car;
        public Career career { get; private set; }
        public Preferences prefs => career.options;
        Itinerary excursion;
        public Itinerary plan => excursion ?? career.route;
        public StageProgress stage { get; private set; }
        public bool OnTour => plan?.card != null;
        public Highway road { get; private set; }
        public FollowRig rig { get; private set; }
        public Look lightRig { get; private set; }
        public Ridges hills { get; private set; }
        public RallyRun run { get; private set; }
        public BestDrive reference { get; private set; }
        public Location loc { get; private set; }
        public Encounter warning { get; private set; }
        public Encounter zone { get; private set; }
        public int service { get; private set; } = -1;
        public float pitProgress { get; private set; }
        public bool InBox =>
            service > 0
            && Abs(loc.distance - service) < 8
            && loc.offset - loc.half > .18f
            && loc.offset - loc.half < 3.69f;
        public Page page { get; private set; }
        public bool InBay => page == Page.Garage || page == Page.Paint || page == Page.Tune;
        public bool InRun => run != null;
        public bool visible = true;
        public int hudMode { get; private set; }
        public float retryHold { get; private set; }
        public int preview;
        public Outfit trim => career.outfits[preview];
        public Machine machine => handling.cars[preview];
        public bool isOwned => career.Own(preview);
        public string notice;
        public float noticeTime,
            elapsed;
        public Soundscape sounds { get; private set; }
        Spray spray;
        public RoadLife life { get; private set; }
        public LooseParts pieces { get; private set; }
        public ServiceBay bay { get; private set; }
        public RallyUI menus { get; private set; }
        DriveInput input;
        Coachwork shell;
        Transform podium;
        Camera view;
        Page cameraReturn;
        float sinceSave,
            stuck,
            solar,
            refresh,
            season;
        int previousGoal;
        string saveFile;
        bool started;
        public static readonly int[] Limits = { 60, 90, 120, 144, 165, 240, -1, 1 };
        public static readonly Vector2Int[] Sizes =
        {
            new(0, 0),
            new(1280, 720),
            new(1600, 900),
            new(1920, 1080),
            new(2560, 1440),
            new(2560, 1080),
            new(3440, 1440),
            new(3840, 2160),
        };

        public void Start()
        {
            if (started)
                return;
            started = true;
            // Minimized games should not compete with another foreground application.
            if (!Application.isEditor)
                Application.runInBackground = false;
            saveFile = Career.FileName;
            career = Career.Load(saveFile);
            preview = career.selected;
            view = Camera.main;
            rig = new FollowRig(view);
            lightRig = new Look(view, Object.FindAnyObjectByType<Light>());
            podium = new GameObject("Show car").transform;
            bay = new ServiceBay(lightRig);
            sounds = new Soundscape(prefs);
            spray = new Spray(lightRig);
            life = new RoadLife(lightRig, spray);
            pieces = new LooseParts(lightRig);
            room = new RaceRoom(this);
            menus = new RallyUI(this, ui);
            ApplyPreferences();
            Resolution();
            Generate();
            Preview();
            Switch(Page.Home);
        }

        public void ApplyPreferences()
        {
            lightRig.Quality(prefs.quality, prefs.limit);
            rig.mode = prefs.camera;
            rig.fov = prefs.fov;
            rig.scale = prefs.chaseDistance;
            rig.lookAhead = prefs.cornerLook;
            if (car)
            {
                car.sensitivity = prefs.steering;
                car.assist = prefs.assist;
                car.damageOn = prefs.damage;
                shell?.DamageVisible(prefs.damage);
                if (!prefs.damage)
                {
                    pieces.Clear(true);
                    spray.ClearSteam();
                }
            }
        }

        public void Resolution()
        {
            if (Application.isEditor)
                return;
            var sz = Sizes[prefs.resolution];
            if (sz.x == 0)
            {
                sz = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
                if (prefs.screen == 1)
                    sz = new Vector2Int(RoundToInt(sz.x * .85f), RoundToInt(sz.y * .85f));
            }
            Screen.SetResolution(
                sz.x,
                sz.y,
                prefs.screen == 0 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed
            );
        }

        public void Say(string text)
        {
            notice = text;
            noticeTime = 2.15f;
        }

        public void Save()
        {
            if (career == null)
                return;
            if (!career.Save(saveFile))
                Say("Could not save your profile");
            sinceSave = 0;
        }

        void OnApplicationQuit()
        {
            room?.Close();
            Save();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && started && !Application.isEditor && page == Page.Race)
                Switch(Page.Pause);
        }

        public void Generate()
        {
            if (road == null || !ReferenceEquals(road.plan, plan))
            {
                road?.Dispose();
                road = new Highway(plan, lightRig);
            }
            else
                road.Regenerate();
            if (hills == null || hills.seed != plan.seed)
            {
                hills?.Release();
                hills = new Ridges(lightRig, plan.seed);
            }
            rig.route = road;
            road.Stream(0, Vector3.zero, prefs.quality);
            refresh = 0;
            Background();
        }

        public void RedrawRoute()
        {
            refresh = .19f;
        }

        void Background()
        {
            if (AtGrid)
            {
                PrepareVista();
                return;
            }
            ClearVista();
            road.Hide(InBay);
            hills.Hide(InBay);
            bay.Show(InBay);
            lightRig.Set(plan, InRun ? loc.distance : 0, InBay);
            if (InRun)
                return;
            if (!InBay && plan.light == Sun.Afternoon)
                RenderSettings.sun.transform.rotation = Quaternion.Euler(30, 34, 0);
            if (InBay)
                podium.SetPositionAndRotation(Vector3.up * (.005f + trim.Ride), Quaternion.identity);
            else
            {
                var k = road.Get(0);
                podium.SetPositionAndRotation(
                    k.p + Vector3.up * (trim.Ride + .006f),
                    k.Facing(plan) * Quaternion.Euler(0, 142, 0)
                );
            }
        }

        public void Preview(Outfit option = null)
        {
            shell?.Dispose();
            shell = new Coachwork(podium, machine, preview, option ?? trim, lightRig);
            Background();
        }

        public void Switch(Page to, int selection = 0)
        {
            if (to == Page.Home || to == Page.Grid)
                room?.Close();
            if (to == Page.Pause)
            {
                input = default;
                Save();
            }
            if (to == Page.Photo)
            {
                cameraReturn = page;
                rig.BeginPhoto();
                visible = true;
            }
            if (to == Page.Home || to == Page.Play || to == Page.Tour || to == Page.Grid || to == Page.Multiplayer)
            {
                if (InRun)
                    Leave();
                if (preview != career.selected)
                {
                    preview = career.selected;
                    Preview();
                }
            }
            elapsed = 0;
            retryHold = 0;
            if (to == Page.Home)
                hudMode = 0;
            page = to;
            noticeTime = 0;
            menus.Select(selection);
            Time.timeScale = InRun && page != Page.Race && race?.Online != true ? 0 : 1;
            Cursor.visible = page != Page.Race && page != Page.Photo;
            if (!InRun)
                Background();
        }

        public void Map(int region = -1, int node = -1)
        {
            var j = career.journey;
            if (region >= 0 && j.Open(region))
                j.current = region;
            int next = node < 0 ? j.Next(j.current) : node;
            Switch(Page.Tour, next);
            menus.BeginMap(next);
            Save();
        }

        public void StartStage(int node)
        {
            var j = career.journey;
            if (!j.Available(j.current, node))
                return;
            if (InRun)
                Leave();
            excursion = j.Card(j.current, node).MakeRoute();
            Generate();
            StartRun();
        }

        public void StartRun()
        {
            if (race != null)
            {
                Rematch();
                return;
            }
            if (InRun)
                Leave(true);
            stage = OnTour ? new StageProgress(plan.card) : null;
            preview = career.selected;
            shell?.Dispose();
            shell = null;
            podium.gameObject.SetActive(false);
            if (refresh > 0 || road.First != -4)
                Generate();
            loc = default;
            stuck = season = 0;
            warning = zone = default;
            input = default;
            run = new RallyRun(career, plan, preview);
            car = new GameObject(machine.name).AddComponent<RallyCar>();
            car.Prepare(handling, preview, road, trim.parts, trim.Ride);
            car.Hit = run.Impact;
            car.Hit += sounds.Crash;
            car.Contacted = Collision;
            shell = new Coachwork(car.transform, car.spec, preview, trim, lightRig, true);
            if (run.Timed)
                reference = new BestDrive(this, saveFile);
            ApplyPreferences();
            ResetAt(0);
            if (run.ready)
            {
                car.body.position -= car.transform.up * .064f;
                car.body.isKinematic = true;
                for (int i = 0; i < 4; i++)
                {
                    car.wheels[i].surface = plan.SurfaceAt(0);
                    car.wheels[i].extension = trim.Ride;
                }
            }
            Switch(Page.Race);
            lightRig.Set(plan, 0);
            Save();
        }

        public void Landing(Vector3 point, bool tree, Vector3 direction, float energy)
        {
            spray.Land(point, tree, direction, energy);
            if (energy >= .5f)
                sounds.Falling(tree, energy);
        }

        public void Spill(Prop prop, Vector3 point, Vector3 direction)
        {
            spray.Spill(prop, point, direction);
            if (prop is Prop.Sawlog or Prop.Reel or Prop.Sledge or Prop.Spare or Prop.Arm)
                sounds.PropHit(prop, prop == Prop.Sawlog ? 19 : 12);
            else if (prop == Prop.SnowBlock)
                sounds.Falling(false, .39f);
        }

        public void Disturb(Prop prop, Vector3 point, Vector3 velocity)
        {
            spray.Hit(point, velocity, prop);
            sounds.PropHit(prop, velocity.magnitude);
        }

        void Collision(Vector3 point, Vector3 normal, float strength)
        {
            spray.Hit(point, normal * strength, Prop.Tractor);
            shell?.Dent(car, pieces, point, normal, strength);
        }

        void Leave(bool retry = false)
        {
            spray.Clear();
            life.Hide();
            pieces.Clear();
            road.RestoreProps();
            Save();
            EndHeat();
            if (car)
            {
                car.gameObject.SetActive(false);
                Destroy(car.gameObject);
            }
            shell?.Dispose();
            shell = null;
            car = null;
            reference?.Dispose();
            reference = null;
            run = null;
            stage = null;
            if (!retry)
                excursion = null;
            podium.gameObject.SetActive(true);
            if (road.First != -4 || !ReferenceEquals(road.plan, plan))
                Generate();
            preview = career.selected;
            Preview();
        }

        public void ResetAt(int s)
        {
            spray.Clear();
            run?.air.Reset();
            stage?.Reset(s);
            var row = road.Get(s);
            car.Place(row.p, row.Facing(plan));
            loc = road.Locate(row.p);
            rig.location = loc;
            rig.Follow(car, 0, true);
            stuck = 0;
            service = road.NextService(loc.distance);
            pitProgress = 0;
            warning = road.Ahead(loc.distance, 0);
            zone = road.EventAt(loc.distance);
        }

        void Service(float dt)
        {
            int next = road.NextService(loc.distance);
            if (service != next)
            {
                service = next;
                pitProgress = 0;
            }
            if (next < 0 || pitProgress >= 1)
                return;
            if (!InBox || car.speed > 1.5f || car.planted < 3)
            {
                pitProgress = 0;
                return;
            }
            pitProgress = Min(1, pitProgress + dt / 1.2f);
            if (pitProgress >= 1)
                Repair();
        }

        public void Repair()
        {
            if (!car || !InRun || run.done)
                return;
            car.dirt = default;
            if (prefs.damage)
            {
                car.damage = 0;
                shell.Repair();
                pieces.Clear(true);
                spray.ClearSteam();
            }
            shell.Animate(car);
            sounds.Restored();
            Say(prefs.damage ? "Car repaired and washed" : "Car washed");
        }

        public void Recover()
        {
            if (run.ready)
                return;
            if (race != null)
            {
                race.Recover(race.me);
                loc = race.me.loc;
                spray.Clear();
                return;
            }
            run.Recover();
            ResetAt(stage != null ? stage.Checkpoint(loc.distance) : FloorToInt(loc.distance) - 2);
        }

        public void Back()
        {
            switch (page)
            {
                case Page.Multiplayer:
                    if (room.Active)
                    {
                        room.Close();
                        Switch(Page.Multiplayer);
                    }
                    else
                    {
                        room.ClearMessage();
                        Save();
                        Switch(Page.Home, 4);
                    }
                    break;
                case Page.Grid:
                    Save();
                    Switch(Page.Home, 3);
                    break;
                case Page.Results when race != null:
                    Switch(race.Online ? Page.Multiplayer : Page.Grid);
                    break;
                case Page.Tour:
                    Switch(Page.Home, 2);
                    break;
                case Page.Results when OnTour:
                    Map();
                    break;
                case Page.Race:
                    Switch(Page.Pause);
                    break;
                case Page.Photo:
                    Switch(cameraReturn);
                    rig.Follow(car, 0, true);
                    break;
                case Page.Pause:
                    Switch(Page.Race);
                    break;
                case Page.Home:
                    Switch(Page.Quit);
                    break;
                case Page.Tune:
                case Page.Paint:
                    Save();
                    Switch(Page.Garage, page == Page.Paint ? 2 : 3);
                    break;
                case Page.Controls:
                    Save();
                    Switch(Page.Settings, 5);
                    break;
                case Page.Settings:
                    Save();
                    Switch(InRun ? Page.Pause : Page.Home, InRun ? 3 : 6);
                    break;
                case Page.Play:
                    Save();
                    Switch(Page.Home);
                    break;
                case Page.Garage:
                    Save();
                    Switch(Page.Home, 1);
                    break;
                case Page.Challenges:
                    Switch(Page.Home, 5);
                    break;
                default:
                    Switch(Page.Home);
                    break;
            }
        }

        public void Quit()
        {
            Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // A fresh press is required after opening a menu or restarting. This
        // keeps a held d-pad from restarting a second run, or a private room.
        bool QuickRetry(float dt)
        {
            if (race?.Online == true || run.ready || !Controls.Retry || (retryHold <= 0 && !Controls.RetryPressed))
            {
                retryHold = 0;
                return false;
            }
            retryHold += Min(dt, .1f);
            if (retryHold < 1f)
                return false;
            StartRun();
            return true;
        }

        void Update()
        {
            room.Update();
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            noticeTime = Max(0, noticeTime - dt);
            if (refresh > 0 && (refresh -= dt) <= 0 && !InRun)
                Generate();
            if (page == Page.Race)
            {
                menus.TrackDriver();
                input = Controls.Drive(prefs.deadZone);
                if (Controls.Back)
                    Switch(Page.Pause);
                else if (Controls.Photo && race?.Online != true)
                    Switch(Page.Photo);
                else if (Controls.Reset)
                {
                    retryHold = 0;
                    Recover();
                }
                else if (QuickRetry(dt))
                    return;
                else if (Controls.Display)
                    hudMode = (hudMode + 1) % 3;
                else if (Controls.View)
                {
                    rig.mode = (rig.mode + 1) % 4;
                    prefs.camera = rig.mode;
                }
                if ((sinceSave += dt) > 12 || previousGoal != career.badges)
                {
                    Save();
                    previousGoal = career.badges;
                }
            }
            else if (page == Page.Photo)
            {
                if (Controls.Back || Controls.Photo)
                    Back();
                else
                {
                    rig.Photo(car.transform.position, dt);
                    if (Controls.Press(Key.H) || Controls.Accept)
                        visible = !visible;
                    if (
                        Controls.Press(Key.F12)
                        || Controls.Pad != null && Controls.Pad.buttonNorth.wasPressedThisFrame
                    )
                        Snap();
                }
            }
            else
            {
                if (InBay)
                {
                    float drag = 0,
                        dy = 0,
                        zoom = 0;
                    var m = Controls.Mouse;
                    var pad = Controls.Pad;
                    if (m != null)
                    {
                        if (
                            m.rightButton.isPressed
                            || m.leftButton.isPressed && m.position.x.ReadValue() > Screen.width * .44f
                        )
                        {
                            var delta = m.delta.ReadValue();
                            drag = -delta.x * .23f;
                            dy = -delta.y * .15f;
                        }
                        zoom = -m.scroll.y.ReadValue() * .00058f;
                    }
                    if (pad != null)
                    {
                        var stick = pad.rightStick.ReadValue();
                        drag -= stick.x * dt * 100;
                        dy += stick.y * dt * 36;
                    }
                    drag += dt * 78 * ((Controls.Held(Key.E) ? 1 : 0) - (Controls.Held(Key.Q) ? 1 : 0));
                    bay.Orbit(drag, dy, zoom);
                }
                menus.Input(dt);
            }
        }

        bool capturing;

        void Snap()
        {
            if (capturing)
                return;
            try
            {
                var folder = System.IO.Path.Combine(Application.persistentDataPath, "Photos");
                System.IO.Directory.CreateDirectory(folder);
                var path = System.IO.Path.Combine(
                    folder,
                    "DB-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + ".png"
                );
                bool showTools = visible;
                visible = false;
                noticeTime = 0;
                ScreenCapture.CaptureScreenshot(path);
                StartCoroutine(PhotoResult(path, showTools));
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("Photo unavailable. " + ex.Message);
                Say("Could not save photo");
            }
        }

        System.Collections.IEnumerator PhotoResult(string path, bool showTools)
        {
            capturing = true;
            yield return new WaitForEndOfFrame();
            float start = Time.realtimeSinceStartup;
            while (!System.IO.File.Exists(path) && Time.realtimeSinceStartup - start < 5)
                yield return null;
            capturing = false;
            if (page != Page.Photo)
                yield break;
            visible = showTools;
            Say(
                System.IO.File.Exists(path)
                    ? "Photo saved    /    " + System.IO.Path.GetFileName(path)
                    : "Could not save photo"
            );
        }

        void FixedUpdate()
        {
            if ((page != Page.Race && !(page == Page.Pause && race?.Online == true)) || !car)
                return;
            float dt = Time.fixedDeltaTime;
            if (race != null)
            {
                TickGrid(dt);
                return;
            }
            if (run.ready)
            {
                if (input.gas < .08f && input.brake < .08f)
                    return;
                car.body.isKinematic = false;
            }
            car.wet = Max(lightRig.wet, lightRig.flurry * .68f);
            car.rain = lightRig.wet;
            car.Step(input, dt);
            loc = road.Locate(car.body.position);
            var shift = road.Stream(loc.distance, car.body.position, prefs.quality);
            if (shift != Vector3.zero)
            {
                spray.ShiftOrigin(shift);
                pieces.Shift(shift);
                car.ShiftOrigin(shift);
                var local = loc;
                local.p += shift;
                loc = local;
                Physics.SyncTransforms();
                rig.ShiftOrigin(shift);
            }
            road.React(this, dt);
            if (stage != null && !stage.Step(this))
                return;
            Service(dt);
            zone = road.EventAt(loc.distance);
            // Keep the site's local wind and particles alive through the far edge.
            if (!warning.Active || loc.distance > warning.at + warning.Radius || warning.at - loc.distance > 350)
                warning = road.Ahead(loc.distance, car.speed);
            float wind = zone.Wind(loc.distance);
            if (wind != 0 && car.planted >= 2)
            {
                var side = road.Get((int)loc.distance).side;
                car.body.AddForce(side * (wind * InverseLerp(6, 23, car.speed)), ForceMode.Acceleration);
            }
            if (
                Abs(loc.offset) > 54
                || car.body.position.y < loc.p.y - 18
                || Vector3.Dot(car.transform.up, Vector3.up) < .24f
            )
                stuck += dt;
            else
                stuck = 0;
            if (stuck > 1.8f || car.body.position.y < loc.p.y - 30)
                Recover();
            run.Tick(dt, car, loc, road);
            reference?.Record();
            if (run.done)
            {
                Switch(Page.Results);
                Save();
            }
        }

        void LateUpdate()
        {
            if (!InBay && refresh <= 0 && race == null && !AtGrid)
                road.Decorate(InRun ? car.transform.position : Vector3.zero, prefs.quality);
            if (InRun)
            {
                if (race != null)
                {
                    if (page == Page.Race || page == Page.Pause && race.Online)
                        ShowGrid();
                    else if (page == Page.Results)
                        ResultsCamera();
                }
                else if (page == Page.Race)
                {
                    shell.Animate(car);
                    pieces.Step(Time.deltaTime);
                    rig.location = loc;
                    rig.Follow(car, Time.deltaTime);
                    hills.Move(car.transform.position);
                    // Moving cloud cover affects both sunlight and shadow strength.
                    // Sub-metre steps keep it continuous even in the close chase view.
                    float interval = plan.weather == Weather.Changing ? .25f : 6f;
                    if (Abs(season - loc.distance) > interval)
                    {
                        season = loc.distance;
                        lightRig.Set(plan, season);
                    }
                }
            }
            else if (AtGrid)
                PreviewVista();
            else
            {
                solar += Time.unscaledDeltaTime;
                float spread = Clamp01((view.aspect - 1.778f) / .61f);
                float fitting = (1 + .72f * (machine.length / 3.74f - 1)) * Max(.91f, 1.7778f / view.aspect);
                if (InBay)
                    bay.Showcase(view, podium, machine);
                else
                {
                    float angle = 183 + Sin(solar * .137f) * 6;
                    ServiceBay.Frame(
                        view,
                        podium,
                        angle,
                        6.6f + .86f * Sin(solar * .27f),
                        8.43f * fitting,
                        .665f - .023f * spread,
                        .55f,
                        34
                    );
                    hills.Move(view.transform.position);
                }
            }
            reference?.Follow();
            var subject = InRun ? car.transform : podium;
            Shader.SetGlobalVector("_DBCar", subject.position);
            Shader.SetGlobalVector("_DBRight", subject.right);
            Shader.SetGlobalVector("_DBForward", subject.forward);
            Shader.SetGlobalFloat("_DBReady", InRun && !run.ready ? 0 : 1);
            life.Step(this, Time.deltaTime);
            sounds.Update(this, Time.unscaledDeltaTime);
            spray.Step(this, Time.deltaTime);
            menus.Draw();
        }

        void OnDestroy()
        {
            room?.Close();
            menus?.EndEdit(false);
            Time.timeScale = 1;
            Cursor.visible = true;
            EndHeat();
            ClearVista();
            reference?.Dispose();
            sounds?.Release();
            life?.Release();
            spray?.Release();
            pieces?.Release();
            shell?.Dispose();
            road?.Dispose();
            hills?.Release();
            bay?.Release();
            lightRig?.Release();
        }
    }
}
