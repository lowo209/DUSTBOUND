# DUSTBOUND · Build and test report

**Windows x64 · v0.6.0**

[Player guide](README.md) · [Private races](NETWORKING.md) · [Handling library](Assets/Dustbound/Resources/Handling.asset) · [Sound sources](Tools/Audio/README.md)

## v0.6.0 · Regional events and airtime

**29 December 2026** · [Driving guide](README.md#airtime) · [Private race results](NETWORKING.md#v060) · [Example landing](Documentation/Airtime.jpg)

### Release checks

Unity 6000.7.0f1 built the Windows x64 player twice, first from the working project and then from a fresh import of the tracked source. Both builds reported zero errors and zero warnings. All 416 Unity project inputs matched before import. The two gameplay assemblies have matching instructions across 1,250 methods. A fresh extraction of the Windows archive loaded the game scene, physics and input with both Direct3D 12 and Direct3D 11.

The [Unity checks](AgentScripts/) ran on the working project and again on the fresh import. All 89 entries passed in each run, with no script diagnostics. The console and Netcode for GameObjects audit reported zero warnings or errors. The test driver finished all **48 career stages** and passed all **192 timing gates** without an impact or reset.

### What changes between drives

| Check | Result |
| --- | --- |
| [Career event selection](AgentScripts/EncounterChecks.cs) | 12,288 stages produced 31,630 encounters. Every stage had an event. No consecutive events within a stage were the same. Each eight-stage region had at least five different event types, averaging 6.64. |
| Event frequency | 480 routes per setting, each 10.176 km long. Sparse produced 3,755 events, Standard 6,095, Frequent 9,370 and Off zero. The minimum measured spacing was 256 m. |
| [Road clearance and movement](AgentScripts/WorldChecks.cs) | All 24 new events had a clear line at 4,704 sampled positions. All 45 moving objects kept moving when the car stopped. The 30 solid objects registered contact, and the 15 birds allowed the car through. |
| Two camera angles | Two scripted passes per event at nine distances yielded 432 frames. All 48 passes finished without an impact or recovery. |
| Streamed roads | 32,500 wheel probes across 19 world origin shifts, with no missed contacts. |

### Which jumps count

[31 flight checks](AgentScripts/AirChecks.cs) covered valid jumps, bumps, interrupted flights and invalid landings. The game measures horizontal travel and checks the arc relative to the line from launch to touchdown. This lets downhill landings count. A clean one-second jump covering 24 m earned **118 points** at all three simulation rates, 50, 100 and 200 Hz. At Redwood Ravine a 2.03 s flight covering 68.79 m earned 255 points. Triple Crown awarded 869 points over four landings.

[29 control checks](AgentScripts/SessionChecks.cs) exercised keyboard and gamepad shortcuts, the three HUD layouts, restart cancellation, saved speed units and Continue Career. Four muted players completed a private race and rematch on the same PC. All four agreed on results and road events. Multi-PC connections and internet latency remain untested.

### Performance on Windows

The test player rendered scripted drives offscreen with the full HUD at 3440 × 1440 on an RTX 5070 Ti, Direct3D 12, High quality, 4× MSAA, VSync off and a 120 FPS cap. These timings exclude display presentation. They apply to this setup and these routes.

| Drive | Frames | Average FPS | 99th percentile | Slowest frame |
| --- | ---: | ---: | ---: | ---: |
| First Light | 8,710 | 119.94 | 9.03 ms | 20.89 ms |
| Summit Divide, Chaos with seven Expert rivals | 7,342 | 119.93 | 9.07 ms | 20.86 ms |
| Triple Crown | 9,247 | 119.94 | 9.02 ms | 20.51 ms |

Three of 25,299 frames took longer than 16.67 ms. After warm-up, the ten moving event types and airtime display made zero managed allocations over 2,847 measured updates. The 18 scenery loops also made none in 18,432 calls. Streaming and changing text can still allocate.

Two Unity editor logs reported allocation warnings after Mono cleanup at shutdown. These did not recur on the fresh test editor's shutdown or in the Windows player logs. The cause of the editor notices remains unresolved. Test runs were muted. The downloadable game uses the driver's audio settings.

## 0.5.0 · Local update

**Windows x64 · 28 December 2026** · [Stage guide and reproducible drives](Documentation/Scenery.md) · [Falling timber](Documentation/Timber.jpg) · [Rockfall](Documentation/Stone.jpg)

### How the falls work

The approach speed sets the trigger distance. After the trigger, elapsed simulation time drives each fall. Braking or reversing leaves the animation running. Pause still freezes the world. The end positions are repeatable so the route through an incident stays consistent on retries.

- A fir takes 1.94 s to split, fall and settle. The tree tips about its broken base, with the crown trailing the trunk. The lower branches compress at contact and the tree rebounds twice. Only the part low enough to reach the car blocks its path.
- A rockfall takes 2.44 s. Seven rocks leave separate ledges at staggered times. Each spins through a gravity-driven fall, two diminishing hops and a short roll. The lowest points of each moving mesh determine when a face rests on the road. The fractured slope and small stones under the ledges share the existing scenery mesh.
- For solo drives the contact tests follow the moving obstacles. On Summit Divide the host times each rockfall from the leader's approach. Racers use the same event clock and share collisions with the settled rocks. [Private race test](NETWORKING.md)
- The motion is authored with physical timing. It does not simulate collisions between individual rocks or between individual branches. Flying chips and dust are visual effects.

In the stationary-car test both falls continued after the car stopped. All seven rocks had distinct release times. Ten restarts per incident returned to the same starting and resting positions within 1 mm, with no new particle systems. The clear side remained open at all 630 tested positions. Across the three road profiles there were 24,426 clearance checks at 325 incidents. Both the tree and all seven stones reacted when hit on the affected side.

### Career scenery

The six regions now have **36 distinct regular-stage activities**. Each stayed with its stage name across 64 generated championships. The moving-scene test sampled 62 locations, covering 36 ordinary stages, 18 optional gate sequences and eight boss crossings. Some activities return on optional roads or at the final jumps. Each location showed motion during the test. The test recorded 6,540 transform checks and the pool held at 43 actors and 144 meshes.

An aerial survey sampled 212,157 actor positions on 48 stages across ten route seeds. No sample crossed the survey’s 10 cm penetration threshold. Sampling cannot rule out every possible intersection between rendered surfaces. A separate 12 km drive crossed six origin shifts. The Summit Divide formation agreed to within 1 mm at a common race time across different frame intervals.

The scripted driver finished all 48 career stages, passing all 192 timing gates with zero impacts and zero resets. Other checks covered retries, changes of car, saved progress, music selection, photo mode, pause, recovery, controller input, private room entry and race results. The keyboard and controller tests now route synthetic input to the game during unattended editor runs and restore the input settings on exit. The primary profile and its backup retained their original hashes.

### Windows performance

The Windows test player rendered the full chase view and HUD offscreen at 3440 × 1440 on a GeForce RTX 5070 Ti with Direct3D 12, High quality, 4× MSAA, VSync off and a 120 FPS cap. Each row is a separate timed run with a scripted driver. These figures exclude display presentation. They apply to this PC and the tested routes.

| Route | Frames | Average FPS | 99th percentile | Slowest frame | Frames over 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Avalanche Run, first drive | 17,284 | 118.75 | 10.67 ms | 126.19 ms | 59 |
| First Light | 8,697 | 119.86 | 9.31 ms | 19.12 ms | 1 |
| Summit Divide, Chaos Rally, seven Expert rivals | 7,343 | 119.94 | 9.11 ms | 20.22 ms | 1 |
| Avalanche Run, repeat drive | 17,455 | 119.94 | 9.02 ms | 19.81 ms | 1 |

All four runs reached Results without recovery. The three career drives finished without damage. The Summit Divide driver finished fourth with one contact. Of 50,779 frames, 62 took longer than 16.67 ms. The first run on Avalanche Run accounted for 59 of those frames and included a 126.19 ms hitch. A repeat with the same build, settings and seed had one frame over 16.67 ms and a maximum of 19.81 ms. The original hitch remains unexplained.

The 18 isolated scenery update loops each ran 1,024 times after warm-up with zero managed allocations. The roadside update also recorded zero in 480 calls. These counts apply to the measured loops. Changing HUD text and streaming new sectors can still allocate. The road test checked 32,500 wheel probes without a missed contact.

### Reproducing the checks

Unity 6000.7.0f1 and the Unity Pipeline plugin ran **84 test entries** through `script run` with no script diagnostics. The CLI selected the project with `--project-path` and used `--caller plugin --skill unity-pipeline`. The sequence included `open --batchmode`, `script recompile`, `script recompile_status`, `editor set_auto_tick`, `script run`, `console status`, `netcode.gameobjects audit`, `build run --target StandaloneWindows64` and `build status`.

| Source files | What they cover |
| --- | --- |
| [FallMotion](Assets/Dustbound/World/FallMotion.cs), [Roadside](Assets/Dustbound/World/Roadside.cs), [Sites](Assets/Dustbound/World/Sites.cs), [RockCut](Assets/Dustbound/Art/RockCut.cs) | Hinge and crown motion, rock trajectories, contact, ledges and ground detail |
| [RaceEvents](Assets/Dustbound/Racing/RaceEvents.cs), [SharedStage](Assets/Dustbound/Network/SharedStage.cs) | Shared race timing and impacts |
| [Clearing](Assets/Dustbound/World/Clearing.cs), [StageScenery](Assets/Dustbound/World/StageScenery.cs), [CourseFlights](Assets/Dustbound/World/CourseFlights.cs), [RoadLife](Assets/Dustbound/World/RoadLife.cs) | Named activities, pooled models, flights and scenery updates |
| [WorldChecks](AgentScripts/WorldChecks.cs), [PassChecks](AgentScripts/PassChecks.cs), [LifeChecks](AgentScripts/LifeChecks.cs) | Repeated falls, open lanes, shared slides, animation, route coverage and allocation tests |

The ordinary project build took 33.21 s and the fresh source import build took 118.18 s. Both reported 126,052,772 bytes, zero errors and zero warnings. All 398 build inputs matched before import. Comparing the gameplay assemblies matched all 1,156 method bodies and 117,911 instructions. Module identifiers differed. With the game scene open, the network audit checked one manager and one prefab without issues.

The 224 files extracted from the Windows ZIP matched the packaged game. The extracted player initialized graphics, input and PhysX on Direct3D 12 and Direct3D 11. The launch checks stopped after scene initialization. The longer scripted runs used a separate instrumented player and temporary profiles. All 91 gameplay C# files matched the main project for the performance tests. Test cameras, automation and diagnostic code are absent from the shipped player.

**Preview** · The silent two-minute video contains 7,200 decoded 1920 × 1080 frames, 60 FPS and 39 chapters. The decoded file contains no audio stream. The opening sequence shows each hazard from the car and then from the roadside. The roadside replays run at 60% speed. The rest runs at normal speed. The preview combines chase footage and dedicated observation cameras in the test player.

**Editor shutdown** · Play Mode and auto-tick are off. The test editors exited without leaving any runtime overrides. The Unity console reported zero errors and warnings before shutdown. After Mono cleanup the editor logs again reported three temporary allocation notices and four persistent allocations. The earlier empty-project investigation is recorded below. The persistent allocation owner remains unresolved. A scan of 48 Windows player logs found no matching warnings, exceptions or crashes.

All tests ran muted. The preview captures contained 16,900,096 silent samples. The normal game uses your volume settings. The build, source, preview and checksums are local. Nothing was published.

## 0.4.0 · Local update

**Windows x64 · 27 December 2026** · [Recorded finish](Documentation/Expert.jpg) · [Airstrip 09](Documentation/Takeoff.jpg) · [Music sources](Tools/Audio/README.md)

### How close are the rivals?

At 58.66 seconds on Summit Divide, the leading Rally opponent had 30 m to go. The equivalent 0.3.0 test left 806 m. An Expert opponent was already across the line. The benchmark held the local driver back to prevent contact with it from deciding the result. It used the ION RS with all six upgrades, five opponents, Standard Race, damage enabled and 75% steering assist. The 100 Hz simulation used the normal vehicle physics.

| Difficulty | First rival, 0.3.0 | First rival, 0.4.0 | Distance left at 58.66 s in 0.4.0 |
| --- | ---: | ---: | ---: |
| Club | 96.90 s | 70.55 s | 459 m |
| Rally | 84.95 s | 59.21 s | 30 m |
| Expert | 77.55 s | 57.83 s | Finished |

In the [race with a moving scripted player](Documentation/Expert.jpg), the player took the jump and placed second in 59.65 s. Hayes took the tunnel and finished in 58.41 s. Actual results vary with traffic, car, equipment, settings and route. An independent repeat of the three Unity grid checks gave 70.63 s, 59.21 s and 57.84 s.

The 83 tuning heats covered 391 computer starts across all eight car models, stock and upgraded builds, varied assist settings, different field sizes and rematches. All 391 finished. The log counted 48 contacts and no recoveries in these heats. Separate obstruction and rematch checks deliberately exercised recovery.

### Scenery and surprise events

- **48 career stages.** A scripted driver on tour key 732771 finished all 48 with four timing gates each, no impacts and no resets. The first-region playthrough covered progression and reloading. Another 311 checks covered branching, discoveries, permanent unlocks and legacy saves.
- **Movement.** The stage survey recorded 41,600 poses across 19 models. At most 12 of 36 pooled actors were active in that sample. The 77 moving meshes have 57,638 vertices in total and no collision bodies. The checks covered acceleration down the runway, propeller rotation, climbing and banking while the player brakes, pause, photo mode, retries, the timber sling, train, radar and the display team after the last ski jump.
- **Clearance.** A separate survey traversed all 48 stages at 6 m intervals on ten tour keys. It checked the height of aircraft, suspended loads, birds, balloons and gondolas ahead of the driver, within 218 m. Wingtip checks were included on the larger aircraft. None of the 250,197 sampled positions failed the 10 cm terrain tolerance. This samples representative points, so it cannot exclude every intersection on every generated road.
- **Road events.** All ten encounter types were captured on Rally roads with Standard events, seeds 4317 and 4324. There is no advance pop-up, countdown, lane recommendation or warning chime for these incidents. The surface readout still describes the ground under the car. Fixed bend, jump, gold-gate and lane-choice cues remain visible. A separate Chaos Rally drive verified that rockslides appear on the course without an event banner.
- **Continuity.** The 12 km drive crossed six origin shifts. The fixed Summit Divide flyover agreed to within 1 mm at a shared race timestamp with different frame intervals. The formation, helicopter, birds, train, balloons with land yacht, and gondolas each ran 1,024 steady updates without a managed allocation in the motion test. These measurements exclude first-time scene construction, road streaming and general UI changes.

### Music and sound

The six original themes total 11 minutes 48 seconds. The career map, ordinary stages, secret stages and bosses all select the correct region. The tests covered 18 stage starts, rapid tab changes, pause, photo mode, results, changing volume, returning to the main menu, other solo modes and Summit Divide. The two streaming sources use an equal-power crossfade lasting 1.45 seconds. Each clip advanced past its loop boundary in the Unity audio engine.

Source checks covered 44.1 kHz stereo decoding, loop boundaries, peak levels, DC offset, stereo width, signal energy and basic spectral balance. The six masters measured from −14.0 to −13.5 LUFS integrated, with true peaks at or below −1.1 dBTP. The three machinery loops are mono. Checks included distance, panning, pitch, effects level and stopping during pause. All gameplay tests ran in muted batch mode. Captured audio buffers contained only zeros. These are digital checks. The music and final mix have not been reviewed by ear.

### Multiplayer

Four local Windows processes completed a Chaos Rally race and two pairs of Standard races with rematches. In each heat, every process confirmed the same classification and obstacle state across 13 checkpoints. A guest used manual recovery. The tests covered the bridge, tunnel and jump on the same host. See [Networking](NETWORKING.md) for timings and the limits of testing on one PC.

### Windows performance

The Windows test player rendered the full chase view and HUD into a 3440 × 1440 texture using Direct3D 12, 4× MSAA and an NVIDIA GeForce RTX 5070 Ti. The frame limit was 120 FPS with VSync off. The comparison build already included the new driver tuning and music. It preceded the moving scenery. Each row represents one complete run per build.

| Route | Earlier FPS | Final FPS | Earlier 99th percentile | Final 99th percentile | Slowest final frame |
| --- | ---: | ---: | ---: | ---: | ---: |
| Summit Divide, seven Expert rivals, Chaos | 119.90 | 119.90 | 8.98 ms | 9.07 ms | 20.64 ms |
| Airstrip 09 at sunset | 119.88 | 119.89 | 8.97 ms | 9.00 ms | 20.53 ms |
| Triple Crown in afternoon light | 119.93 | 119.88 | 8.94 ms | 9.37 ms | 24.69 ms |

Six of 26,723 rendered frames in the three final runs took more than 16.67 ms. All three reached Results without a recovery. The Summit Divide driver made one contact. Both career runs finished without damage. The measurements include the test driver and offscreen rendering. They exclude monitor presentation. The cap limits comparisons of GPU headroom. Other hardware and weather can give different results.

The menu review covered 14 views each at 1920 × 1080, 3440 × 1440 and 1280 × 960. The one-minute preview is a silent 1920 × 1080 recording with 3,600 frames and 13 chapters.

### Builds and checks

Unity 6000.7.0f1 built two Windows x64 players. Both builds succeeded with zero reported errors and warnings. The ordinary editor sessions also reported zero errors and warnings through `console status` before shutdown.

| Source | Time to build | Unity reported output size |
| --- | ---: | ---: |
| Project | 31.25 s | 125,983,572 bytes |
| Fresh source import | 151.74 s | 125,983,572 bytes |

Both had the same 372 source inputs in Assets, Packages and ProjectSettings. The compiled gameplay comparison matched all 1,085 method bodies and 98,767 instructions. Module identifiers differed. The Windows ZIP includes 224 files, with the player guide and font licence. The extracted player loaded the scene and initialized input and PhysX on both Direct3D 12 and Direct3D 11. The launch tests stopped at the menu. Longer runs used a separate instrumented player and temporary profiles. Neither the instrumentation nor the test saves ship in the game.

**Editor shutdown.** After Mono cleanup, the editor logs reported temporary allocations and, in some sessions, four persistent allocations. Both also appeared after building an empty scene without entering Play Mode. With `-diag-job-temp-memory-leak-validation`, the temporary allocation stacks led to `ShaderCompilation::CompileVariantJob`. A separate blank project created with the same package manifest and no DUSTBOUND assets or scripts reproduced the four persistent allocations. The exact owner remains unresolved. There were no corresponding allocation warnings in the Windows race or performance logs. The extra memory diagnostic flag was limited to the scratch editors. The original leak detection mode was restored.

The primary profile and its backup retained their original SHA-256 hashes. Play Mode and auto-tick were stopped. The test editors exited. No method override is required to run the game. The Windows build, Unity archive, music collection, silent preview and checksums are local. The public 0.3.0 release is unchanged.

### Code and test entry points

The Unity connection used CLI 1.4.0 with `com.unity.pipeline` 1.1.0, URP 17.7.0 and Netcode for GameObjects 3.2.1. The checks followed the installed package documentation for connectivity, editor lifecycle, compilation, scripts, capture, runtime, waits and builds. They covered 82 script runs across 16 files, including 23 grid runs and four scenery checks. The netcode audit found one manager, one prefab and no issues.

| Area | Main source paths under Assets/Dustbound | Checks under AgentScripts |
| --- | --- | --- |
| Rivals and route planning | [Opponent.cs](Assets/Dustbound/Racing/Opponent.cs), [SummitDivide.cs](Assets/Dustbound/Racing/SummitDivide.cs), [Competition.cs](Assets/Dustbound/Systems/Competition.cs) | [GridChecks](AgentScripts/GridChecks.cs) · WorksClub, WorksRally, WorksExpert, Duel |
| Road events and HUD | [Encounter.cs](Assets/Dustbound/World/Encounter.cs), [Telemetry.cs](Assets/Dustbound/UI/Telemetry.cs), [RaceHUD.cs](Assets/Dustbound/UI/RaceHUD.cs), [GridMenu.cs](Assets/Dustbound/UI/GridMenu.cs) | [EncounterChecks](AgentScripts/EncounterChecks.cs), [HudChecks](AgentScripts/HudChecks.cs) |
| Careers and sound | [TourMusic.cs](Assets/Dustbound/Systems/TourMusic.cs), [Soundscape.cs](Assets/Dustbound/Systems/Soundscape.cs), [Tour.cs](Assets/Dustbound/UI/Tour.cs), [Sound sources](Tools/Audio/README.md) | [MusicChecks](AgentScripts/MusicChecks.cs) · Tour |
| Moving scenery | [RoadLife.cs](Assets/Dustbound/World/RoadLife.cs), [FlightPaths.cs](Assets/Dustbound/World/FlightPaths.cs), [AirPath.cs](Assets/Dustbound/World/AirPath.cs), [Activity.cs](Assets/Dustbound/World/Activity.cs), [DustGame.cs](Assets/Dustbound/Systems/DustGame.cs) | [LifeChecks](AgentScripts/LifeChecks.cs) · Motion, Routes, Continuity, Budget |
| Landmarks and camera | [StageSites.cs](Assets/Dustbound/World/StageSites.cs), [Clearing.cs](Assets/Dustbound/World/Clearing.cs), [FollowRig.cs](Assets/Dustbound/Driving/FollowRig.cs), [Aircraft.cs](Assets/Dustbound/Art/Aircraft.cs), [Express.cs](Assets/Dustbound/Art/Express.cs), [Machinery.cs](Assets/Dustbound/Art/Machinery.cs), [Sky.cs](Assets/Dustbound/Art/Sky.cs) | [StageChecks](AgentScripts/StageChecks.cs) · six regions, Bosses, Secrets, Playthrough |

The command groups below were run through the connected editor. All tests that advance the career used a disposable profile. Use a test copy of the project and a separate test profile for simulations that save progress.

- `editor status`, `script recompile`, `script recompile_status` and `console status` checked readiness, compilation and the editor log. `netcode.gameobjects audit` checked the network setup.
- After opening `Assets/Scenes/Dustbound.unity`, the test player used `editor.playmode start` and `script run`. Examples include `script run --file AgentScripts/GridChecks.cs --entry GridChecks.WorksExpert`, `script run --file AgentScripts/MusicChecks.cs --entry MusicChecks.Tour` and `script run --file AgentScripts/LifeChecks.cs --entry LifeChecks.Routes`. Run these from the Home screen in a muted batch editor.
- `editor.playmode stop` and `editor set_auto_tick --enabled false` ended the tests. `build run --target StandaloneWindows64` and `build status` produced and checked both Windows builds. The extra performance, video and multi-process fixtures stayed outside the distributed project.

---

The historical reports below describe earlier versions. Their driver times, event announcements, audio coverage and package sizes apply to those versions only.

## 0.3.0 · Summit Divide

Unity **6000.7.0f1** built the Windows player twice through the Unity Pipeline connection. The second project was created from tracked files without an existing Library. Both builds reported zero errors and zero warnings.

| Build | Build time | Reported bytes |
| --- | ---: | ---: |
| Project | 139.80 s | 119,026,708 |
| Fresh import | 127.54 s | 119,026,708 |

The two projects used the same 334 inputs under Assets, Packages and ProjectSettings. A comparison of the compiled gameplay assemblies matched all 997 methods and 86,268 instructions. Build identifiers differed. The Windows ZIP contains 224 files, including the player guide and font licence. A separate launch of the extracted game reached Direct3D 12, PhysX, input initialization and scene load. The launch test stopped at the menu to preserve existing saves.

### Career

- **48 finishes from a clean profile.** A scripted driver used the menu actions and the actual 100 Hz physics simulation. With career key 29467, it discovered each spur, drove both branches of both forks and beat all six bosses. The test reloaded the temporary save between regions and checked a personal-best ghost in each. The final save held all eight cars, all six secrets, the cosmetic prizes and 48 records. There were 48 distinct ghost files. The driver started in the Kite 16, switched to the Kestrel R for High Pass and Frostline, and took the Lynx 4 through The Traverse.
- **Second route set.** All 48 stages on key 732771 finished with four timing gates, zero impacts and zero resets. A further 72 checks followed a first-region run through the menu, a secret, a boss and a reload. The map now suggests the connecting stage after either branch.
- **Jumps and retries.** There were 128 successful boss landings across the eight cars. Trials included the indicated approach speeds and 1,936 probes over the empty gaps. Missing a landing or a gold gate returned the car for a retry with one time penalty. Separate discovery runs collected all 18 gold gates across six hidden stages.
- **Progress.** 311 progression checks covered both branches, repeated wins, permanent unlocks, rerolling a region and migration of a profile shaped like a v0.2.0 save. The grade survey sampled 858,288 points on generated roads. These tests use selected keys and a scripted driver. Results can vary with road layout and driving style.

| Boss on key 732771 | Time | Airborne during stage |
| --- | ---: | ---: |
| Midnight Express | 73.05 s | 1.94 s |
| Redwood Ravine | 83.38 s | 3.15 s |
| Copper Canyon | 99.65 s | 2.08 s |
| Broken Viaduct | 85.50 s | 2.67 s |
| Nordic Flight | 107.51 s | 2.62 s |
| Triple Crown | 84.42 s | 6.83 s |

### Summit Divide

The route survey covered 24,570 road samples, 153 gap probes and 1,924 barrier checks. The narrowest section measured 9.5 m. The greatest measured error was 15.1 cm along the course and 3.7 cm in surface height. All eight cars landed the valley jump twice. These are **complete runs** with the same scripted driver in the Kite 16.

| Line | Time | Impacts | Airborne |
| --- | ---: | ---: | ---: |
| [Left bridge](Documentation/Bridge.jpg) | 90.46 s | 0 | 0 s |
| [Centre tunnel](Documentation/Tunnel.jpg) | 88.49 s | 0 | 0 s |
| [Right jump](Documentation/Valley-Jump.jpg) | 90.14 s | 0 | 2.43 s |

- Standard Race placed two rockslides and 73 props. Chaos Rally placed five rockslides and 99 props. Both restored seven broken objects on reset. Time Attack cleared the route of interactive props and slides.
- Nineteen grid runs covered one to seven rivals, all three difficulties, all modes, a blocked start, overtakes and forced rollovers. Every rival finished in each of the 17 tests run to the end of the field. The other two checked the player's finish, classification and payout while opponents could still be racing.
- A 26-step menu test selected a race, paused, finished Time Attack in 79.02 s, checked the saved time and podium, started a rematch, released the venue and returned to Career.

### Multiplayer

Two four-driver Windows heats completed on a private IPv4 address. Every driver cleared all 13 checkpoints, and all four agreed on times, positions and shared destruction. The spread between observed starts was 47 ms, then 26 ms. A second setup used two Unity editors and two Windows players. One guest averaged 7,282 B/s received and 1,945 B/s sent over 900 frames of gameplay, excluding transport overhead. The two editor peers agreed on the rematch under 60 ms simulated delay, 17 ms jitter, 4% packet loss and a 380 ms lag spike.

[Network design, test scenarios and CLI results](NETWORKING.md) include the scope of host authority and the non-contact car model. These were separate processes on **one PC**. They do not establish reachability between different homes, Wi-Fi quality or real-world internet performance.

### Rendering and frame pacing

These are wall-clock measurements from a separate Windows test player using the same game sources with a scripted driver. High detail, 4× MSAA, a 120 FPS cap, VSync off and an RTX 5070 Ti were used throughout. Each sample rendered the scene and HUD into a native-size offscreen target. The sample window starts 1.5 s after green and runs through the finish. Every recorded sample had a completed camera render. These numbers exclude presentation to a display and loading. They describe this system only.

| Stage | Graphics API | Resolution | Frames | Mean FPS | 99th percentile | Worst | Above 16.67 ms |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Eight cars, Chaos Rally | D3D11 | 1920×1080 | 10,191 | 119.88 | 9.02 ms | 27.73 ms | 4 |
| Triple Crown | D3D11 | 1920×1080 | 9,969 | 119.94 | 8.96 ms | 20.29 ms | 1 |
| Eight cars, Chaos Rally | D3D11 | 3440×1440 | 10,196 | 119.94 | 9.00 ms | 20.82 ms | 2 |
| Nordic Flight | D3D11 | 3440×1440 | 11,918 | 119.94 | 8.87 ms | 21.47 ms | 1 |
| Eight cars, Chaos Rally | D3D12 | 3440×1440 | 10,197 | 119.95 | 9.05 ms | 19.40 ms | 1 |
| Triple Crown | D3D12 | 2560×1440 | 9,969 | 119.95 | 8.99 ms | 16.85 ms | 1 |

The HUD test used Unity's `GC.Alloc` recorder on 600 consecutive draws. Holding the numbers still produced zero allocations in Career and on Summit Divide. Redrawing the same changing sequence after the cache warmed up produced ten allocations in each. The isolated physics and late-update tests recorded zero allocations in 480 calls each. Streaming returned 32,500 successful wheel probes over 19 origin shifts.

Framing tests covered 3,240 driving setups and 8,640 garage views. No garage sight lines were blocked after adjusting the close orbit. Visual checks included 1024×768, 1920×1080 and 3440×1440. Separate checks exercised virtual gamepad input, a 24-configuration bodywork test, damage recovery, service stops and all ten road events.

Batch sessions run with the game listener at zero volume. Captured sample buffers were silent. Ordinary launches still read the driver's saved audio level. No test driver, capture component, personal save or editor cache ships with either archive.

**Editor shutdown.** After closing the editor, Unity logged temporary allocation warnings. The diagnostic run traced them to `ShaderCompilation::CompileVariantJob`. A long editor session also reported four persistent allocations at shutdown. That message did not repeat on the fresh import. Neither type of warning appeared in the Windows race logs. The build reports above refer to player builds.

**Graphics diagnostics.** At startup the Direct3D 12 log recorded an unavailable info queue interface (0x80004002). Rendering initialized at feature level 12.2, and both Direct3D 12 races completed with a render for every sample.

### Repeating the checks

Open the driving scene with Unity Pipeline connected. From the project root, run `unity command script run --file AgentScripts/TourChecks.cs --entry TourChecks.Ledger --format json`. Use the same command with the file and entry names below. For play checks, let the game reach Home and keep the Game view focused for the input test. Use a disposable editor profile. Run one check at a time.

| Start state | File | Entry names |
| --- | --- | --- |
| Edit mode | [TourChecks](AgentScripts/TourChecks.cs) | Ledger, Grades |
| Home | [StageChecks](AgentScripts/StageChecks.cs) | Playthrough, Sunfields, Cedar, Copper, Pass, Frost, Traverse, Bosses, Secrets |
| Home | [RouteTrials](AgentScripts/RouteTrials.cs) | Starter, Field, Targets, Discoveries, Retry |
| Home | [PassChecks](AgentScripts/PassChecks.cs) | Survey, Drive, Jump, Events |
| Home | [GridChecks](AgentScripts/GridChecks.cs) | Club, Rally, Expert, Attack, Chaos, Rush, Block, Pair, Trio, Four, Five, Six, Seven, Coast, Bend, Late, Sprint, Race, Regrid |
| Home | [GridMenuChecks](AgentScripts/GridMenuChecks.cs) | RoundTrip |
| Home | [RoomChecks](AgentScripts/RoomChecks.cs) | Entry, Local, Survey |
| Active private race | [RoomChecks](AgentScripts/RoomChecks.cs) | Live |
| Home | [Framing](AgentScripts/Framing.cs) | Check, Workshop |
| Career or offline race | [HudChecks](AgentScripts/HudChecks.cs) | LiveCalls |

The final offline suite returned 73 reports without compiler diagnostics. The table highlights the new checks. The saved six-region run, live multiplayer and instrumented frame timing were separate passes. The previous release sections below record older measurements and tool versions.

---

## 0.2.0 · Living Roads

Two seeds on the Rally profile exercise all ten encounters. Set Road events to Standard, choose a starting region, then use **4317** for the surface or roadworks example and **4324** for the major hazard. Both begin with a site centred at 224 m. See the [route table](README.md#living-roads).

[Shallow ford](Documentation/Shallow-ford.jpg) · [Roadworks](Documentation/Roadworks.jpg) · [Vehicle damage](Documentation/Damage.jpg) · [Service stop](Documentation/Service.jpg) · [Finish](Documentation/Finish.jpg)

### Windows and Unity

Unity **6000.7.0f1** built the standalone Windows x64 game through the connected Unity Pipeline. The release build completed in **19.03 s** with **0 errors and 0 warnings**. The build reported 107,871,013 bytes across the player. The Windows ZIP has 196 entries including the player guide and font licence. A fresh extraction reached Direct3D 12, PhysX, input initialization and scene load. The launch check stopped the player at the menu so it would leave existing save files alone.

A second Unity project was extracted from tracked files without its Library. A long parent path caused one render-pipeline package shader to fail import, although the build still finished. The identical 271 game inputs under a shorter path imported without that error and **Dustbound → Build Windows** completed in 65.13 s. On Windows, use a short path such as `C:\Games\Dustbound`. The QA driver, trace files, user saves, local build paths from the game's C# debugger record and backup symbol folder are excluded from the packages.

### Routes and fair warning

- **207,360 route sectors** across profiles, seeds, regions and frequencies produced 19,220 encounters. Sparse produced 3,755, Standard 6,095, Frequent 9,370 and Off zero. The shortest measured gap was 256 m. The test rejected bridge and gate conflicts and verified that switching major hazards off in Free Drive retained the site and removed the major hazard.
- **2,420 mirrored tyre samples** checked coverage, edge falloff, braking, drag, grip and wind direction. Fully covered ice has 46% of baseline braking grip. A ford slows both lines but affects the shallow line at a quarter of full strength.
- **325 actual sites** and **62 service stops** on 12 touring routes passed 24,426 vehicle clearance checks and 930 pullout ground probes. The suite exercised all ten encounter types on each road profile and 72 shifts of the world origin. It checked the centre and a second line at each sampled station. A separate stream test recorded 32,500 wheel probes with zero misses, 15 loaded sectors and 19 origin shifts.
- **630 approach positions** on the recommended lines cleared all ten reference events. Driving into the occupied lanes moved or broke 24 objects. Reversing never rewound a hazard, and a second traversal could not break the same object twice. At 42 m/s the sampled sites were already announced 172 m before the centre.
- These checks sample finite routes. A player can still enter too fast, hit a solid object or leave the road.

### Driving and damage

A deterministic controller ran the live 100 Hz physics step. All **31** stage attempts reached the finish with four gates and no recoveries. There were 24 golds and seven silvers. All six cars finished Cedar Valley on Rally without impacts. The controller took three impacts across the complete set of runs, one each on Rally High Pass, Rally Frostline and Extreme Frostline.

| Kite 16, 2 km, Tour | Scenic 4317 | Rally 4317 | Extreme 4317 | Extreme 4317 following warnings | Rally 4324 following warnings |
| --- | ---: | ---: | ---: | ---: | ---: |
| Cedar Valley | 64.76 s | 84.83 s | 99.10 s | 100.60 s | 88.93 s |
| Copper Sands | 72.06 s | 93.97 s | 108.52 s | 109.15 s | 98.59 s |
| High Pass | 70.77 s | 95.35 s | 111.48 s | 112.81 s | 90.05 s |
| Frostline | 88.38 s | 113.31 s | 127.73 s | 127.70 s | 113.27 s |
| Sunfields | 65.46 s | 85.58 s | 107.28 s | 108.32 s | 79.81 s |

The final two columns use a controller that slows down and aims away from the warned side. All ten of these drives were impact-free. An earlier run clipped a finish upright on the snowy exit of High Pass at 1,998 m. Moving the finish supports farther onto the shoulders kept the same line clear, including in the [Windows run](Documentation/Finish.jpg). The road and vehicle tuning were unchanged.

- The wall fixture measured one front contact at 22.8 m/s of impulse divided by mass. Damage remained at 32% after recovery when enabled and at zero when disabled. In the Windows player a loose bale moved before the car struck the tractor and registered 27% damage.
- **18 vehicle configurations** covered the six shells, different paint patterns, wheels and spoilers. The tests checked detached trim, repair, damage visibility and retention of the selected outfit. Restored mesh positions, normals, colours, UVs and indices matched the original. Using Enter on [Repair & Wash](Documentation/Repair.png) took a [severely damaged car](Documentation/Severe.png) from 84.8% to [zero](Documentation/Restored.png) with the same three recorded crashes and 17.63 s time.
- All **14 prop types** reacted and reset. Soft foliage recovered, timber and crates broke, and the tractor retained its solid collider. The fragment pool reached its 32-piece cap and drained. Service required stopping on the apron in both eligible modes. Stopping in the main lane and leaving before the end of service produced no repair.
- A copy of an earlier career kept its garage, credit balance, paint and settings. Its ghost was still available with Road events Off. Standard used a separate time. The original career and its backup matched their pre-test hashes. The session, timing and virtual gamepad suites passed 54, 62 and 7 checks respectively.

### Performance

The Windows test player rendered a 4× MSAA camera target with the HUD on a GeForce RTX 5070 Ti. The quality setting also controls internal render scale and scene detail. Timing started after three seconds. VSync was off. The frame counts below match completed camera renders. These are local timings of the instrumented build, which uses a scripted driver, an offscreen render target and an isolated career. They do not predict monitor presentation or performance on another PC.

| Preset and route | Interval | Frames | Mean FPS | 95th / 99th percentile | Worst | Above 16.67 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1920 × 1080 High, limit 120, Kite 16, Cedar Valley 4317 | 81.77 s | 9,754 | 119.3 | 8.62 / 9.19 ms | 17.94 ms | 1 |
| 3440 × 1440 High, limit 120, Ion RS, Frostline 4324 | 45.00 s | 5,373 | 119.4 | 8.58 / 9.12 ms | 14.70 ms | 0 |
| 1920 × 1080 High, uncapped, Kite 16, Cedar Valley 4317 | 30.00 s | 8,289 | 276.3 | 3.84 / 4.40 ms | 15.56 ms | 0 |
| 1920 × 1080 Performance, uncapped, Kite 16, Cedar Valley 4324 | 30.00 s | 8,273 | 275.8 | 3.89 / 4.52 ms | 13.78 ms | 0 |

The complete capped 1080p run included 20 sector builds, seven managed collections and an 84.83 s finish. The two uncapped samples used different seeds and hazards. Compare presets on the same route before drawing conclusions about their relative speed.

**Endurance.** A 17-minute simulated Endless Rally passed through all five regions with Frequent events. It covered 22.61 km and streamed 235 sectors with ten origin shifts, two recorded impacts, 10% damage and zero recoveries. A second 24-minute trip with the Vanta 4, changing weather, Frequent events and Balanced rendering covered 33.08 km. It streamed 344 sectors, shifted origin 15 times and completed with six impacts, three recoveries and 83% damage. Both runs ended with 15 sectors loaded. The stress driver aims at the centreline and can leave the road. The driver sampled these trips at 30 frames per simulated second, so they are excluded from the FPS table.

**Allocation checks.** A control recorded 100 allocations in 100 calls. The warmed-up roadside response, warning lookup, coachwork, skids, audio mix, fixed step, late update, 32-piece pool and dust devil each recorded zero managed allocations in 480 isolated calls. The two site planners each recorded zero in 1,536 calls. Streaming still allocates. Over 300 sectors, the Editor recorded 1.57 allocations per scenery build and 0.20 per verge build on average.

The HUD reuses a bounded set of speed, RPM, distance and hundredths strings. Over 600 draws at a stationary position with changing speed, RPM and time, repeated values reduced the original allocation counts from 315 to zero in Free Drive and Endless Rally. The timed modes dropped from 815 to 8 in Time Attack and 12 in Drift Challenge. The first pass encountered new labels and allocated 309 times in Free Drive. Changes in score, distance and ghost gaps can allocate separately. Side-by-side clock captures at 1920 × 1080, 1280 × 720 and 1024 × 768 included a three-digit minute value.

### Visual and audio review

[Chase view](Documentation/Chase.png) · [Panel close-up](Documentation/Damage-detail.png) · [Impact and warning HUD](Documentation/Impact.png)

The three frames above are warmed-up Unity game-view captures. The impact frame uses a controlled contact. The [Sunfields photograph](Documentation/Damage.jpg) shows the outcome of the separate driven tractor collision. The scene audit covered 106 renderers and found no missing or default materials, unsupported shaders, stock text or untinted panel images. The six particle systems have white base tints and set colour on emission. Live checks included the sand vortex, blowing snow, rain and radiator vapour. The local weather batch had 212 active particles in High and 96 in Performance.

```text
Palette discipline: 4/5 — cool ridges and dark rubber frame the enamel, warm sand and vermilion warnings
Style uniformity: 4/5 — angular trees, the tractor, loose trim and painted rally shells share the same construction
Lighting depth: 4/5 — bank shadows, sky fill and distant haze separate the line of travel from the slopes
Silhouette: 4/5 — the roof vent, rear wing, lamps and bumper remain readable in chase and three-quarter views
UI intentionality: 4/5 — hazard, pace, split and damage indicators occupy separate regions in Barlow
Feedback visibility: 5/5 — the affected lane, detached lamps, penalty and damage percentage read together
```

The visual pass strengthened the falling fir's outline, added a dark backing to the damage indicator and widened the close-up framing. An earlier prop scan exposed non-unit optional rotations. Explicit component comparison now gives those props a valid orientation and keeps stationary objects out of the animation loop. The ten additional audio clips are generated from [events.py](Tools/Audio/events.py). The player mix uses the existing master and effects settings.

### Repeating the new checks

Open the driving scene with Unity Pipeline connected. From the project root, run `unity command script run --file AgentScripts/EncounterChecks.cs --entry EncounterChecks.Distribution --format json`. Substitute the following file and entry names in the same form. Play-mode checks use a temporary career or the Editor workshop. Run them outside an active player session.

| Mode | Script | Entry names |
| --- | --- | --- |
| Edit | EncounterChecks | Distribution, Surfaces, Examples |
| Play at Home | WorldChecks | Props, Lanes, Panels, Impact, Service, ScenicClear, RallyClear, ExtremeClear, Budget, StreamCost |
| Play at Home | StageChecks | Scenic, Rally, Extreme, Fleet, Warnings, Major |
| Play at Home | SessionChecks | Session, Timing, Controller |
| Play at Time Attack start | HudChecks | Allocations |
| Play at Free Drive start | RoadChecks | Stream |

Unity CLI and Pipeline connected to the existing project. Play mode, script execution, captures, the build and reconnection were checked. The final normal console showed no errors or warnings. After a long batch Editor session ended, Unity logged three `JobTempAlloc` warnings at shutdown. They did not recur in the Windows tests or in an Editor session with temporary allocation diagnostics enabled. That session included repeated runs, three script reloads, a second build and 97,500 further wheel probes across three regions with zero misses. The original warning remains unexplained.

References used for this pass included `unity-cli.md`, `common-workflows.md`, `playmode-verification-loop.md`, `connectivity.md`, `scripts.md`, `runtime.md`, `capture.md`, `wait.md`, `editor-lifecycle-and-observability.md`, `build-and-compilation.md`, `craft-game-floors.md`, `game-feel.md`, `game-audio.md`, `vfx.md` and `visual-scorecard.md`. The installed Unity reference covered time scale, background ticking, ParticleSystemRenderer, object pooling and AudioMixer controls.

---

The reports below describe earlier releases and their own test conditions.

## 0.1.1 · Shadow stability

![Time Attack in Cedar Valley](Documentation/Time-Attack.png)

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
