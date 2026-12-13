# DUSTBOUND

Race a two-kilometre time trial, chase your best ghost or pick a seed and drive as far as you like. DUSTBOUND is an offline arcade rally game with six cars, five landscapes and four event types.

**[Download DUSTBOUND for Windows x64](https://github.com/lowo209/DUSTBOUND/releases/download/v0.2.0/Dustbound-Windows.zip)** · [v0.2.0 release notes and Unity project](https://github.com/lowo209/DUSTBOUND/releases/tag/v0.2.0)

![Kite 16 crossing the shallow ford in Cedar Valley](Documentation/Ford.jpg)

[Open in Unity](#open-in-unity) · [Build and test report](Verification.md) · [Audio sources](Tools/Audio/README.md)

## First drive

Extract **Dustbound-Windows.zip** and run **Dustbound.exe** inside the DUSTBOUND folder. Keep the Data folder and DLLs beside the executable. No Unity installation or account is required. If you played an earlier version, extract the update into a fresh folder. Your local career carries over.

Choose **Play** and then **Start Engine**. The first route is Cedar Valley, Rally, seed **4317**. The opening gravel sweeper leads into a tighter sequence. A red 1 indicates a tight bend. Brake early and give the handbrake a short tap as you turn in. Ease the steering back toward the direction the car is travelling and feed the power back in when the nose points toward the exit.

For a relaxed drive choose **Scenic** and **Free Drive**. **Tour** moves gradually between regions. **Stay local** keeps the starting environment. Share the mode, region, road profile, landscape, seed, weather, light and event settings to reproduce a drive.

| Action | Keyboard and mouse | Xbox layout |
| --- | --- | --- |
| Accelerate | W or Up | RT |
| Brake, then hold to reverse | S or Down | LT |
| Steer | A and D or arrows | Left stick |
| Handbrake | Space | A or X |
| Cycle chase, close, elevated and hood views | C | RB |
| Look behind | Hold V | Hold LB |
| Recover on the road | R | Y |
| Pause or resume | Escape | Menu or B |
| Enter or exit photo mode | P | View |
| Browse menus | WASD, arrows or click | D-pad or left stick |
| Select or buy | Enter | A |
| Back | Escape | B |
| Random seed on the Play screen | F | X |
| Orbit a car in the garage | Q and E, or drag over the car | Right stick |

Select the route seed to enter up to seven digits and press Enter. On a controller use left and right to adjust it. Camera distance, corner look, field of view, steering sensitivity, gamepad dead zone, steering assist, pace notes and the personal-best ghost are under **Settings → Controls & camera**.

## Living Roads

To try an event in the first minute, open **Play**, pick **Free Drive** and **Rally**, select a region below and leave **Road events** on **Standard**. The first hazard is at 224 m on both seeds. The warning in the top right shows the distance to the **start** of the affected area. The amber and red calls have different tones. These alerts still appear when turn notes are off.

| Region | Seed 4317 | Seed 4324 | What to watch for |
| --- | --- | --- | --- |
| Cedar Valley | [Shallow ford](Documentation/Shallow-ford.jpg) | [Falling tree](Documentation/Falling-tree.jpg) | Water slows the tyres on one side more than the other. Follow the shallower line and watch for a trunk swinging down from the bank. |
| Copper Sands | Loose sand | [Dust devil](Documentation/Dust-devil.jpg) | Sand drags the car off line. Expect the wind to reverse as you pass the centre of the dust column. |
| High Pass | Crosswind | [Rockfall](Documentation/Rockfall.jpg) | Read the windsocks before the bend. Loose rocks tumble from the high side and scrub off speed on impact. |
| Frostline | [Sheet ice](Documentation/Sheet-ice.jpg) | Snow squall | Brake before the blue sheen. The squall adds wind, deeper powder and a brief loss of visibility. |
| Sunfields | [Roadworks](Documentation/Roadworks.jpg) | Farm traffic | Cones and drums move. Pass the rolling bale and tractor on the clear side. |

On other seeds the location, side and order can change. Try **Sparse** or **Frequent** to change the spacing. **Off** removes road events. In Free Drive, **Major hazards → Off** keeps the first column of encounters available. For a quiet tour, look for the cedar lookout, desert arch, mountain cable cars, chalet and grain silos.

Time Attack keeps separate personal bests and ghosts for each road-event frequency. To race a ghost saved in v0.1, choose **Road events → Off** and match its seed, starting region, road profile, weather and landscape setting.

## Damage and service

![A Sunfields impact bent the bonnet and bumper, cracked the windscreen and broke the lamps](Documentation/Damage.jpg)

Turn on **Settings → Damage** for body damage and loss of power. It starts off for new drivers. A hard hit can knock off lights, mirrors or a spoiler. The position and strength of the impact determine the result. Inspect the car with **P**. An **R** recovery leaves the dents in place. Dust, sand, clay and snow build up even with damage disabled.

- Choose **[Pause → Repair & Wash](Documentation/Repair.png)** to fix the car and keep driving. This preserves existing penalties. With damage disabled, use **Wash Car**.
- In Free Drive and Endless Rally, pull into the [teal service bay](Documentation/Service.jpg) on the right and stop on the pad for about 1.2 seconds. Drive off when the board reads **READY**. Service costs no credits. Try Rally seed **4317** with Standard events at **912 m**.

## Events

- **Free Drive** has no clock. Distance and controlled slides earn credits.
- **Endless Rally** rewards forward progress, average speed, sustained momentum and drift chains. Optional 500 m gates add credits and raise the multiplier. An impact ends a chain.
- **Time Attack** starts on pedal input. Four gates span a 2 km stage. Rubbing a wall lightly is forgiven. Hard impacts cost two seconds, a recovery costs four and a missed gate costs eight. The finish shows medals and the previous best. Repeat the same route to chase your ghost. A negative time gap means you are ahead. The ghost fades near your car and has no collision.
- **Drift Challenge** gives you 90 seconds from pedal input. Link slides by changing direction before the bar runs out. Straighten cleanly to bank points. A spin, stop or crash can lose a pending chain.

| Profile | Gold | Silver | Bronze |
| --- | ---: | ---: | ---: |
| Scenic | 1:15.00 | 1:33.00 | 1:57.00 |
| Rally | 1:34.00 | 1:56.56 | 2:26.64 |
| Extreme | 1:59.00 | 2:27.56 | 3:05.64 |

## Garage and progress

![The garage](Documentation/Garage.png)

Start with the front-drive **Kite 16** and 400 credits. The rear-drive **Riva S** costs 700 credits. **Vanta 4** is an all-wheel-drive sedan, **Tempest T** has a late turbo surge, **Mesa X** has long suspension travel and **Ion RS** is the fastest prototype. A purchased part can be removed or refitted freely. Stock acceleration times refer to a dry, level road.

Use left and right to preview locked paint, liveries or wheels, then select to buy. The Sideways, Top Step and Postcards challenges unlock Petal, Glacier and Graphite paint respectively. The Challenges page includes your driver log. Repairs restore the current paint, livery, wheels and spoiler. Starting a new run gives you a clean car.

## Photos, settings and saves

In photo mode use **WASD** to move, **Q/E** for height, hold the right mouse button to look, use the wheel to change field of view and hold Shift for faster movement. **H** hides the controls. **F12** saves a PNG without the HUD. With a gamepad use the sticks, triggers, shoulder buttons, A and Y.

Windows saves in `%USERPROFILE%\AppData\LocalLow\Copper Kite\DUSTBOUND`. The game writes `career.json` and keeps the previous save as `career.json.bak`. Time Attack replays go in `career-ghosts`. Pictures go in `Photos`. Unity Play mode uses a separate `workshop.json`. Saves are local to this PC.

High uses native rendering with 4× MSAA. Balanced reduces antialiasing and shadow distance. Performance renders at 80% scale and reduces distant detail. The starting frame limit is 120 FPS. Choose 60 FPS or VSync in Settings if you prefer a lower cap.

## Open in Unity

The project uses C#, the Universal Render Pipeline and Unity's Input System. On Windows choose a short project path such as `C:\Games\Dustbound`. Deeply nested folders can exceed the path limit during Unity's package import.

1. Clone the repository or extract [Dustbound-Unity.zip](https://github.com/lowo209/DUSTBOUND/releases/download/v0.2.0/Dustbound-Unity.zip). Open the folder containing `Assets`, `Packages` and `ProjectSettings` in Unity Hub with **Unity 6000.7.0f1**. A clean checkout needs network access once for the packages listed in `Packages/manifest.json`.
2. Open **Assets/Scenes/Dustbound.unity** or choose **Dustbound → Open driving scene**. Press Play and focus the Game view. The procedural world appears at runtime.
3. Choose **Dustbound → Tune cars and surfaces**. The handling library lives at `Assets/Dustbound/Resources/Handling.asset`. Restart the drive after editing vehicle data. Each tyre samples its own material during the physics step.
4. Choose **Dustbound → Build Windows** with Windows Build Support installed. The build target is a sibling Windows folder. Use a fresh output directory for distribution.

Select **DUSTBOUND** in the Hierarchy to see the project inspector. It has a Play button, a tuning shortcut and live per-tyre information while driving. The Editor starts with just the controller, camera, light, volume and canvas. Use the Game tab in Play mode to drive.

The live Unity connection uses the **Unity** Codex plugin, Unity CLI and the project's `com.unity.pipeline` package. Only the editor needs this connection. The project includes no paid asset packages or online game services.

## Credits

The driving camera uses a restrained, adjustable look into bends. The reference was a [Hardpack Rally gameplay image](https://hardpackrally.com/img/2026-12-06/montara-pass.webp). DUSTBOUND has its own interface, materials, road generator, handling and car designs.

The music is the original instrumental **Wayward**. The engine and surface loops, weather, collision sounds, route calls and interface effects were synthesized for this game. Barlow and Barlow Condensed are by The Barlow Project Authors. See the [SIL Open Font License](Assets/Dustbound/Resources/barlow-OFL.txt).
