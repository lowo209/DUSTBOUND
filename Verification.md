# DUSTBOUND · Build and test report

**Windows x64 · 0.1.1 · 12 December 2026**

[Player guide](README.md) · [Handling library](Assets/Dustbound/Resources/Handling.asset) · [Sound sources](Tools/Audio/README.md)

![Time Attack in Cedar Valley](Documentation/Time-Attack.png)

## 0.1.1 · Shadow stability

In clear afternoon light the sun direction was steady, but parts of tall trees could leave the nearest shadow map as the camera moved. DUSTBOUND now clamps those vertices to the light's near plane, blends overlapping cascades and starts the final fade farther from the edge of the shadow range. The atlas resolution and number of shadow passes are unchanged.

To check the fix, start Free Drive on Rally seed **4317** with clear skies and afternoon light. In Cedar Valley, watch the tree shadows on the first right bend at 45–80 m. Repeat in Frostline using the close chase camera. The two Windows test runs recorded 270 and 240 frames respectively at 30 frames per simulated second.

A separate GPU test sampled a fixed 18 × 10 m horizontal patch near the 64 m mark. The camera advanced 0.5 m per step from 75 m back to 6 m back, with field of view varying from 56.5° to 59.5°. Each of 139 positions sampled the same 384 × 216 world points. The table counts changes greater than 0.40 on a 0–1 shadow scale between successive positions, out of 11,446,272 comparisons per route. These are sample counts, not counts of affected frames.

| High preset, clear weather | 0.1.0 | 0.1.1 |
| --- | ---: | ---: |
| Cedar Valley | 13,722 | 617 |
| Frostline | 1,093 | 221 |

Thin edges still vary slightly with map resolution. In Changing weather, cloud cover uses double precision for the route seed and distance, with more frequent updates during driving. Across 6,400 quarter-metre samples with seed 9999999 the largest change in shadow strength was below 0.0005.

| Windows 1920 × 1080, High, 120 FPS limit | 0.1.0 | 0.1.1 |
| --- | ---: | ---: |
| Average FPS | 119.9 | 119.6 |
| 95th percentile frame time | 8.36 ms | 8.47 ms |
| 99th percentile frame time | 8.50 ms | 8.80 ms |
| Frames above 16.67 ms | 0 | 0 |

Both runs used the same instrumented Windows player setup on an RTX 5070 Ti, a 3 s warm-up and 20 s of automated driving in Cedar Valley. The camera rendered to an offscreen target with 4× MSAA. These results describe the capped test on this machine. Display presentation and input latency were outside the measurement.

The Unity checks used `unity-cli.md`, `common-workflows.md`, Pipeline's `connectivity.md`, `editor-lifecycle-and-observability.md`, `scripts.md`, `runtime.md`, `capture.md` and `build-and-compilation.md`. The URP comparison used the project's installed `Shadows.hlsl` and `ShadowCasterPass.hlsl`.

Unity 6000.7.0f1 built the Windows release in 27.76 s with zero warnings and zero errors. All 196 Windows archive entries were checked against the portable folder. The game assembly's debug record contains only the symbol filename. The capture driver and test profiles are excluded. The long batch editor session again logged a JobTempAlloc warning on exit. The two Windows drive logs and the timed player log were clear.

## 0.1.0 · Original release and baseline tests

The remaining sections describe the original build and its full test suite. The shadow update above was checked separately.

The installed Unity plugin was enabled at version 0.1.10-beta. Unity CLI and the project's `com.unity.pipeline` 1.1.0 package connected to a live Unity 6000.7.0f1 editor. The connection was used for scene inspection, compilation, entering and leaving Play mode, sending keyboard input, executing tests, capturing frames and building the Windows player. Both the Hub CLI 1.0.1 and the local working copy of CLI 1.3.0 could query the editor. DUSTBOUND is registered in Unity Hub.

| Check | Observation |
| --- | --- |
| Unity scene | `Assets/Scenes/Dustbound.unity`, URP 17.7.0, Input System 6.7.0, uGUI 2.7.0 |
| Release build | Pipeline job `build_4c415c14c520` succeeded in 12.22 s. Development flag off, 0 errors, 0 warnings |
| Build proof | StandaloneWindows64 · `../Windows/Dustbound.exe` · 575,488 bytes · 107,459,876 bytes in the portable folder |
| Windows ZIP | All 196 files passed ZIP integrity and SHA-256 comparison against the original folder |
| Standalone smoke test | The original executable and a separate ZIP extraction both initialized D3D12, PhysX and the Input System in batch mode, wrote the default 400-credit profile and shut down cleanly |
| Fresh project | Unity imported a separate extraction without a Library cache. `DustBuild.Windows` succeeded and the Editor exited with code 0. The compiled `sharedassets0.assets`, including the tuning data, matched the packaged player byte for byte |

The packaged player is offline. The robot driver and video capture code used in development are absent from this release. Test careers were isolated from player progress. The first drive starts with the Kite 16, seed 4317, and all four modes available.

## What changed during testing

- Some recycled terrain colliders missed wheel rays when re-enabled. Each section now keeps a ground collider active, alternates its two mesh buffers and shares 1,176 contact vertices. More expensive vegetation work is spread across subsequent frames. Near details, shadows and solid obstacle colliders have separate limits.
- A tight lens could crop the rear bumper. The chase rig now calculates a minimum setback from the lens, slope and car length. It looks gently into bends, eases back toward centre and shortens the boom around obstacles. The start prompt moves clear of the arch lights. Adjust **Look into turns** or set it to zero in **Settings → Controls & camera**.
- A single-precision timer accumulated error over long stages. The stopwatch now accumulates in double precision and judges medals at the same hundredth displayed by the clock. The drift timer ends on physics tick 9,000. The odometer retains small increments after thousands of kilometres.
- The HUD used to format unchanged instruments on every frame. Each readout now keeps only its last value and label. Per-frame work for the stopwatch writes directly to a single result string.
- The original score was loading fully decoded. **Wayward** now streams as 44.1 kHz stereo Vorbis. Its 112.941 seconds correspond to 19.0 MiB of raw 16-bit PCM. That figure describes the decoded data size. Actual audio memory usage was not measured.

## Handling and surfaces

The chassis is a PhysX Rigidbody with continuous collision detection. Four suspension rays each evaluate their own load, contact material, braking, rolling resistance and lateral slip at 100 Hz. I chose this approach after considering WheelCollider because independent, smoothly blended tyre forces, differential torque and handbrake response are central to this game. There was no comparative WheelCollider performance benchmark.

The stock Kite 16 drove on level test strips. The stopping test starts at 20 m/s and ends when speed drops below 0.45 m/s.

| Surface | Speed at 5 s | Braking distance from 72 km/h |
| --- | ---: | ---: |
| Asphalt | 96.2 km/h | 15.7 m |
| Gravel | 83.5 km/h | 18.9 m |
| Dirt | 73.9 km/h | 21.8 m |
| Sand | 50.8 km/h | 24.8 m |
| Grass | 55.7 km/h | 27.7 m |
| Mud | 38.4 km/h | 31.7 m |
| Snow | 54.3 km/h | 35.1 m |

Braking with the left tyres on asphalt and the right tyres on grass turned the car 4.66° toward the asphalt in 0.55 s. In a separate split-grip launch at 61% throttle the limited-slip upgrade shifted average left-side torque share from 50% to 64%. Speed after a second went from 14.0 to 15.1 km/h.

| Stock car | Drive | Dry 0–100 km/h | Speed on gravel at 6 s | Peak slide angle |
| --- | --- | ---: | ---: | ---: |
| Kite 16 | FWD | 5.33 s | 96.0 km/h | 36.5° |
| Riva S | RWD | 4.45 s | 106.4 km/h | 44.9° |
| Vanta 4 | AWD | 3.92 s | 122.4 km/h | 37.5° |
| Tempest T | RWD | 3.57 s | 121.7 km/h | 41.8° |
| Mesa X | AWD | 3.52 s | 129.7 km/h | 38.5° |
| Ion RS | AWD | 2.70 s | 152.2 km/h | 37.7° |

All six recovered to within one degree of straight travel after the same 3.4 s turn, handbrake and countersteer input on gravel. In Play mode, a deliberate sideways strike on a bridge rail recorded one impact and 14.8% damage with damage enabled. Reset returned the car to the road with all four tyres grounded. Damage models grime and loss of power. The bodywork does not deform.

### Full 2 km stage runs

The Editor test driver uses steering, throttle and braking to follow the road. It reads the next 80 m of bends, targets a maximum of 129.6 km/h and can request a reset when stuck. It cannot move the chassis directly. The tests execute the game's physics step and PhysX simulation synchronously with a throwaway save. These are repeatable comparisons. A human player can choose different lines and speeds.

**Kite 16 · Tour · Clear · seed 4317**  
All 15 runs finished with all four gates. Times in seconds include any penalties.

| Start | Scenic | Rally | Extreme |
| --- | ---: | ---: | ---: |
| Cedar Valley | 64.69 | 84.68 | 99.04 |
| Copper Sands | 71.94 | 93.72 | 108.30 |
| High Pass | 69.35 | 95.33 | 121.24 |
| Frostline | 88.30 | 109.94 | 124.99 |
| Sunfields | 65.41 | 85.50 | 107.23 |

The only impacts were one each on High Pass Rally and Extreme. The Extreme run also required a reset. The stock car earned ten gold and five silver medals across these tests. The snow starts demanded the most time.

**All six cars · Cedar Valley · Rally · Tour · Clear · seed 4317**  
The Kite 16 finished in 84.68 s, Riva S in 85.87 s, Vanta 4 in 80.84 s, Tempest T in 80.63 s, Mesa X in 79.92 s and Ion RS in 77.85 s. All six earned gold, passed every gate and finished with zero impacts and zero resets.

The first Tempest T setup spun too readily on power. With identical controls the default stage took 120.44 s with three resets. Raising its rear grip multiplier from 0.94 to 1.08 and yaw response from 0.73 to 0.96 kept the turbo surge, cut resets to zero on two Rally seeds and reduced them from four to one on Extreme seed 57007. The intentional gravel handbrake slide still reached 41.8°.

## Endurance and gameplay

| Exercise | Result |
| --- | --- |
| 24 seeds × 3 profiles × 20.192 km | About 1,454 km sampled at 2 m intervals. Zero inverted road or shoulder steps. Minimum widths of 10.96, 8.56 and 6.44 m for Scenic, Rally and Extreme |
| Collision continuity | 500 jumps between sections over almost 24 km out and back, 32,500 PhysX probes, zero misses, 15 resident sections, 19 world-origin shifts. Slowest synchronous stream call measured 6.01 ms in this Editor run |
| Endless Rally | 1,210 simulated seconds in a separate accelerated Windows test. Vanta 4 covered 28.11 km of route through all five regions in dynamic weather, with one impact, zero resets and 292 section replacements. All four wheels remained grounded at the 12 observed origin shifts |
| Long-drive progression | Long Way Home and Postcards unlocked, including Graphite paint. The run earned 10,717 credits. Managed memory sampled with `GC.GetTotalMemory(false)` at biome transitions was 7.7–8.1 MiB. This excludes native and GPU memory |
| Drift Challenge | Scripted Riva S run, 834 points banked, 44.9° peak slide, zero impacts |
| Time Attack | Four gates and a gold time of 1:20.83 on Cedar Valley, Rally, seed 4317. A second launch loaded the recorded Vanta 4 ghost for the Kite 16 and displayed a live gap |
| UI and progression | 54 checks including garage selection, part installation, paint, stage rewards, drift chains, scoring, disk reload and backup recovery. Some deliberately supplied scoring inputs isolate the rules from driving |
| Timing | 62 checks covering penalty accounting, a simulated hour, long-distance precision, 90 s drift cutoff and every medal boundary. 18,013 additional clock strings matched through sampled 120-minute times |
| Camera and navigation | 972 stationary framing combinations across six cars, three external views, three FOVs, three slopes, three distances and two aspect ratios. Lowest tested bumper at 15.2% of screen height. 10,650 corners checked with 33,670 pace-note checks |
| Controls and photos | Simulated keyboard input drove the real car, paused and changed the seed. Seven checks used a virtual Input System gamepad. Photo mode saved a 1920 × 1080 PNG with the HUD hidden |

These tests sample route seeds and manoeuvres. They do not establish that every route is free of defects. Physical Xbox hardware and human driving feel still need playtesting.

## Frame pacing and memory

The Windows player starts on High with a 120 FPS limit. The limit, VSync, rendering quality, output resolution and display mode can all be changed from Settings. For sustained slowdowns, start with **Balanced**. **Performance** lowers the render scale to 80%, disables MSAA and bloom, and shortens the shadow and scenery distances.

The following tests ran uncapped on an NVIDIA GeForce RTX 5070 Ti with Direct3D 12. Each used a Windows test build, Vanta 4, High, Clear and seed 4317. An automated driver operated the controls through the regular vehicle simulation. It completed the 2 km Time Attack in 80.83 s with all four gates, zero collisions and zero recoveries on each run.

| Run | Resolution | Rendered frames | Mean FPS | Median | 95th | 99th | Slowest |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 1920 × 1080 | 21,631 | 278.2 | 3.57 ms | 3.67 ms | 4.04 ms | 11.51 ms |
| 2 | 3440 × 1440 | 21,656 | 278.5 | 3.57 ms | 3.64 ms | 4.01 ms | 12.73 ms |
| 3 | 1920 × 1080 | 21,644 | 278.3 | 3.57 ms | 3.66 ms | 4.00 ms | 12.20 ms |
| 4 | 3440 × 1440 | 1,799 | 23.1 | 42.60 ms | 58.09 ms | 67.00 ms | 80.56 ms |
| 5 | 3440 × 1440 | 21,494 | 276.4 | 3.57 ms | 3.63 ms | 4.66 ms | 16.46 ms |
| 6 | 3440 × 1440 | 21,721 | 279.3 | 3.57 ms | 3.59 ms | 3.76 ms | 9.60 ms |

**The second ultrawide run missed the 60 FPS target throughout.** The system GPU was 98–99% busy and Windows reported an app VRAM budget of 2,662 MB, down from 15,227 MB in the first ultrawide run. GPU use stayed high after the test ended. When overall utilization dropped to 2% before run 5, the app budget returned to 15,227 MB and all 21,494 frames came in under 16.67 ms. This suggests contention. The test did not isolate its effect or establish sustained performance on a busy PC.

Each uncapped run measured about 77.76 seconds after three seconds of warm-up. The hidden test player explicitly rendered each frame into a 4× MSAA target with HUD and counted completed camera callbacks. Timings use Unity's unscaled frame interval and elapsed wall time. These are offscreen loop measurements. They exclude visible window presentation and cannot predict foreground FPS or display latency. Runs 1–5 precede the last camera, timer and label refinements. Run 6 used the final game source with a separate automated driver and timing instrumentation. The compiled shared asset file matched the release version. With the same settings, the number of generation-zero garbage collections during the sample went from 22 in run 5 to 4 in run 6. No minimum PC specification is inferred from this one GPU.

### Test with the starting frame limit

In an additional instrumented run, the default Kite 16 drove the same route at 1920 × 1080 on High with the stock 120 FPS cap. The driver finished in 84.68 s with all gates, no impacts, no resets and no recorded time off the road. During 81.61 s after warm-up, **9,786 frames averaged 119.9 FPS**. The median was 8.33 ms, 95th percentile 8.35 ms, 99th percentile 8.50 ms and slowest 8.93 ms. The revised Tempest T was also tested with the 120 FPS cap at 3440 × 1440 on High. It averaged **119.9 FPS** over 9,306 rendered frames. The 99th percentile was 8.46 ms and the slowest frame was 13.42 ms. The stage took 80.67 s with all gates, no impacts and no resets. Both capped runs used the offscreen method above.

### HUD allocation test

The Unity Profiler's `GC.Alloc` marker counted managed allocations on the main thread inside 600 calls to the HUD drawing code after warm-up. The changing test feeds the same varying speed, RPM, gear and time sequence at a fixed location in both versions.

| Screen | Before | After |
| --- | ---: | ---: |
| Time Attack, at the line | 7,800 | 0 |
| Free Drive | 6,000 | 315 |
| Endless Rally | 10,200 | 315 |
| Time Attack | 9,600 | 815 |
| Drift Challenge | 9,600 | 815 |

These are allocation counts for preparing HUD content only. Changing route position, scores, live ghost gaps, later canvas work and rendering may incur additional allocations. The test does not measure total frame time.

## Visual and sound review

These are subjective checks of captured frames. The review included the regular gameplay view, garage, drift feedback, wet and snowy roads and results page, at standard and ultrawide aspect ratios.

```text
Palette discipline: 4/5 — warm road and enamel accents stay distinct against cool trees and distant hills
Style uniformity: 4/5 — faceted cars, road signs, plants and custom type share a restrained graphic style
Lighting depth: 4/5 — directional shadows, blue fill, hazy ridges and warm sunset reflections separate the planes
Silhouette: 4/5 — rooflines, wings, track, spare wheel and lamp clusters distinguish the six cars
UI intentionality: 4/5 — slanted plates, consistent text weights and aligned margins scale to ultrawide
Feedback visibility: 4/5 — drift points, bank bar, dust, split times and a medal make outcomes visible
```

The refinement pass added distinct body profiles, lamps and cabin details, denser foreground planting, a steel truss bridge, start lights and finish markers. The camera and start hint were adjusted after inspecting the closest framing. A Play mode scan of 56 renderers found no broken or default materials. All 31 active text labels used Barlow. Four particle systems use neutral base colours with per-particle tint at emission. Dust and stone tints were sampled live.

[Driving view](Documentation/Cedar-Valley.png) · [Close chase in ultrawide](Documentation/Close-Wide.png) · [Main menu](Documentation/Menu.png) · [Garage](Documentation/Garage.png) · [Snow](Documentation/Frostline.jpg) · [Bridge](Documentation/Sunfields.jpg) · [Finish](Documentation/Gold.jpg)

![Riva S on a gravel bend with the drift readout active](Assets/Dustbound/Editor/Drive.jpg)

There are 30 original clips, 14 AudioSources and one listener. A separate render of all clips reproduced 13,965,545 decoded samples with zero measured difference. The 32-second companion video uses six in-engine sequences captured with scripted inputs at a fixed 60 frames per simulated second. The soundtrack and effects come from Unity AudioRenderer. The edit trims and joins clips and adds 3 dB of gain. It predates the final camera margins, hint alignment, clock, HUD and Tempest T tuning changes. It illustrates the gameplay and is unsuitable for benchmarking.

## How to repeat the checks

Open `Assets/Scenes/Dustbound.unity` in the matching editor and run the following from the project directory with Unity CLI. Keep the Editor focused during Play mode. The local test scripts run through Unity Pipeline and live outside Assets.

```powershell
unity command editor status --format json
unity command script run --file AgentScripts/Handling.cs --entry Handling.Measure --format json
unity command script run --file AgentScripts/RoadChecks.cs --entry RoadChecks.Geometry --format json
unity command script run --file AgentScripts/Framing.cs --entry Framing.Check --format json
unity command console status --format json
```

Use the same `script run` form with these file and entry pairs. Play mode uses a separate workshop profile. The stage and session scripts use their own test career and restore the active workshop when done. A full stage group simulates thousands of steps synchronously and can occupy the Editor for several seconds.

| State | File in AgentScripts | Entry points |
| --- | --- | --- |
| Edit mode | SessionChecks.cs | `SessionChecks.Notes` |
| Edit mode | HudChecks.cs | `HudChecks.Clock` |
| Play, home screen | SessionChecks.cs | `SessionChecks.Session`, `SessionChecks.Timing`, `SessionChecks.Controller` |
| Play, home screen | StageChecks.cs | `StageChecks.Scenic`, `StageChecks.Rally`, `StageChecks.Extreme`, `StageChecks.Fleet` |
| Play, Time Attack at the line | HudChecks.cs | `HudChecks.Allocations` |
| Play, just started Free Drive | RoadChecks.cs | `RoadChecks.Stream` |

### Source map

| Location under Assets/Dustbound | Responsibility |
| --- | --- |
| Driving | RallyCar chassis and wheel forces, RallyTuning data, Controls and FollowRig |
| World | Itinerary curve rules, Highway streaming, Sector mesh and collision, Crossing bridge, Botany, Scenery, Ridges and Look |
| Art | Shapes, Coachwork, Cabins, ServiceBay and Spray generate and animate the vehicle, garage and effects |
| Systems | DustGame state transitions, Career saves, RallyRun scoring, BestDrive replay and Soundscape audio |
| UI | RallyUI navigation, Pages menu layouts, Telemetry HUD, Print and PrintLayer rendering |
| Resources | Handling asset, original shaders, road grain, audio and licensed fonts |
| Editor | Scene setup, icon generation, inspector shortcuts and the Windows build command |

The Unity work used the installed **using-unity**, **unity-cli**, **unity-pipeline**, **craft-game-floors**, **create-ui** and **optimize-audio** guides. Key references included the Pipeline package command and capture docs, Unity's Play mode verification loop and visual scorecard, the installed Unity 6000.7 manuals for uGUI and audio, the C# references for AudioRenderer, AudioImporter, PlayerSettings and ProfilerRecorder, and the URP guidance on volumes, bloom and shadows.

### Unity handoff and limitations

After a restart Unity CLI reopened the project and the plugin reconnected. Batch mode starts with a blank scene, so the reconnection check loaded the driving scene explicitly, pressed Enter twice, held and released W, then paused successfully. The batch Editor with diagnostics off reported zero warnings and zero errors in the console at the end of testing. Play mode was stopped, automatic ticking was restored to off and no method overrides were left active. Repeatable Editor checks are in `AgentScripts`, images are in `Documentation`, and the audio renderer is in `Tools/Audio`.

Two long batch Editor sessions reported outstanding Unity `JobTempAlloc` allocations at shutdown, after the Package Manager stopped. Isolated diagnostic runs for a player build, a physics and Play mode session, a script recompile, and a combined capture and build did not reproduce that message. The fresh source builds, standalone launch checks and timed player logs did not contain it either. Its cause is unresolved. The diagnostic switch was supplied only to the temporary Editor processes.

The fresh import reproduced all six Cedar Valley times. All 227 files under Assets, Packages and ProjectSettings in the source ZIP were compared with the files supplied to the clean build. The ZIP omits the generated Library, local Editor settings, CLI skills, Git history and development recordings. The working folder retains local Git history.
