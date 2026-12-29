# Private races in DUSTBOUND

## v0.6.0

Use v0.6.0 on every PC. Airtime is a personal stat in a race. Landings add points to the local driver log. The host still determines race positions from progress and finishing time, and the existing valley-jump credit bonus applies separately.

Four muted Windows test players completed two Standard Race heats, including a rematch, over loopback on one PC. In both heats all four players cleared 13 checkpoints without resetting. They agreed on the finishing order, all four finish times, the road events and the route choices. The two jump drivers earned 460 and 449 points respectively in each heat. Neither the bridge nor the tunnel driver received airtime points.

Start times spanned 56 ms in the first heat and 12 ms in the rematch. The test host listened only on loopback. This check covers the local simulation and message exchange. Multiple PCs, mixed versions and internet latency were outside the v0.6.0 test.

## Local 0.5.0 check

Use the same build on all PCs. On Summit Divide the host starts a
rockslide when the leader comes within range. The trigger takes the
leader's speed into account. Each client uses that start time and the
race clock to draw the falling, bouncing and rolling stones. Shared
contact still uses the settled obstacles. The scenery needs no new
network messages.

Four muted Windows test players on a single PC completed two Standard
Race heats, including a rematch. The four results agreed on both slide
times, the three routes taken, all 13 checkpoints and the finishing
order in each heat. Start times spanned 31 ms and 25 ms respectively.
This test used a private IPv4 interface. Separate PCs, wide-area latency
and mixed versions remain untested for 0.5.0.

## Local 0.4.0 check

All four drivers should use the same build. The new scenery follows the
heat clock and the surveyed route. Each PC draws it locally. Aircraft,
balloons and birds have no collision bodies and add no network messages.
The host still manages physical obstacles and their state.

On 21 December, four muted Windows test players completed one Chaos Rally
heat together on a single PC using the local IPv4 interface. Two went over
the jump, one took the bridge and one used the tunnel. All four passed 13
checkpoints and reported the same classification, event times and broken
obstacles. The four finishes were 68.287, 68.989, 69.752 and 78.642 seconds.
The opening formation also lined up within 1 mm in a separate simulation
with different frame intervals sampled at the same race time.

On 27 December, four local Windows players completed two Standard Race
sessions with a rematch in each. All four recorded the same finishing
order, route events and obstacle state in each of the four races. Each
driver passed 13 checkpoints. One guest deliberately used manual recovery.

A simultaneous editor build coincided with a 309 ms frame in the first
session. With the editors closed, the two repeat races had start spreads
of 22 and 30 ms. The four processes averaged 59.95–59.98 FPS at a 60 FPS
limit. Their 99th percentile frame times ranged from 17.08 to 17.68 ms,
with a worst frame of 26.62 ms. This was a network simulation with
rendering disabled. See the [build report](Verification.md) for graphics
measurements.

These results cover local processes. Separate computers, public internet
connections and mixed game versions were outside this check. Earlier
implementation notes and results below describe the 0.3.0 series.

## Scope and dependencies

The goal is a small, free friends' race with a playable host. Direct IPv4 over Unity
Transport needs a reachable address and UDP 29467. Friends on the same LAN or
an existing private virtual network can paste the host's address and six-digit
room code. There is no account, public matchmaking, relay, hosted compute, or
change to router or firewall settings. The code identifies a casual
room. Treat the invitation as private and use a trusted network. Unity's installed
`Documentation~/basics/connection-approval.md` cautions that NGO "doesn't
encrypt or authenticate any of the raw information sent over connection
approval". Never put credentials there.

Checked directly in the 6000.7 project during implementation.

| Source | Installed value |
| --- | --- |
| `ProjectSettings/ProjectVersion.txt:1` | `m_EditorVersion: 6000.7.0f1` |
| `Packages/manifest.json:4` | `"com.unity.netcode.gameobjects": "3.2.1"` |
| `Packages/packages-lock.json:75–76` | `"com.unity.netcode.gameobjects": {` and `"version": "3.2.1"` |
| `Packages/packages-lock.json:195–196` | `"com.unity.transport": {` and `"version": "6.7.0"` |
| `Packages/packages-lock.json:64–65` | transitive `"com.unity.netcode": {` and `"version": "7.2.0"` |

Unity's registry required Hub authentication for 3.3.1. Package Manager
completed the install of the editor-recommended 3.2.1. No Unity cloud project
was linked. The transitive ECS stack's automatic bootstrap is disabled and
physics remains user controlled in `Assets/NetcodeConfig.asset`. DUSTBOUND
uses its GameObjects and the scene's existing physics loop.

Symbols checked in the installed `com.unity.netcode.gameobjects` sources,
relative to the package root.

| File | API |
| --- | --- |
| `Runtime/Core/NetworkManager.cs:1555,1630` | `public bool StartClient()`, `public bool StartHost()` |
| `Runtime/Core/NetworkManager.cs:764,894` | `public Action<ConnectionApprovalRequest, ConnectionApprovalResponse> ConnectionApprovalCallback`, `public NetworkTime ServerTime => NetworkTickSystem?.ServerTime ?? default;` |
| `Runtime/Core/NetworkObject.cs:2274` | `public void Spawn(bool destroyWithScene = false)` |
| `Runtime/Core/NetworkBehaviour.cs:31` | `public abstract class NetworkBehaviour : MonoBehaviour` |
| `Runtime/NetworkVariable/NetworkVariable.cs:12` | `public class NetworkVariable<T> : NetworkVariableBase` |
| `Runtime/Transports/UTP/UnityTransport.cs:916` | `public void SetConnectionData(string ipv4Address, ushort port, string listenAddress = null)` |
| `Runtime/Messaging/RpcAttributes.cs:47` | `public class RpcAttribute : Attribute` |

## Design and test budgets

We use Netcode for GameObjects with a client-server listen host. Racing
friends need responsive driving on the existing GameObject cars. Each player
owns their own car simulation. The host owns admission, the grid, start time,
course progress checks, the event clock, shared destruction and the
classification. Every peer sees all the drivers. There is no rewind, rollback
or deterministic simulation across machines. The client sees buffered
representations of remote drivers. Private races are non-contact between
cars, so latency cannot turn an old remote pose into a physical collision.
This trust boundary is unsuitable for ranked or prize races. Moving to a
server that simulates every vehicle and replays inputs would be a different
physics architecture. The installed `Documentation~/advanced-topics/client-anticipation.md`
says NGO "doesn't support full client-side prediction and reconciliation".

| Constraint | Budget and control |
| --- | --- |
| Players | 2–4 people, host included, fixed grid for each heat |
| Network objects | One server-owned `RaceWire` prefab per room, registered in `Assets/DefaultNetworkPrefabs.asset` on `RaceControl`. Cars, their wheels, effects and the course are local. |
| Rates | 100 Hz local physics (`ProjectSettings/TimeManager.asset`, `Fixed Timestep: 0.01`). 20 Hz NGO tick and a maximum of one regular vehicle snapshot per network tick (`Assets/Scenes/Dustbound.unity`, `TickRate: 20`). |
| Traffic | Target at most 24 KiB/s of NGO messages in each direction per remote driver, averaged over active racing. Includes shared state and RPCs. Transport headers and retransmissions are extra. |

## Initial runtime probe

The installed `editor.playmode` group has no virtual-player scenario commands.
The fallback uses an independent project copy in a second editor process
and separate Windows development players. Both editors run in the background
with independent test saves. Only the test copy contains a player harness.
A CLI attempt to use `--port` as a creation argument selected an editor port instead.
The initial config query therefore found no manager. Creating `RaceControl`
with the default port and setting the transport port via
`netcode.gameobjects.config set --field port --value 29467` succeeded.
The pre-gameplay probe uses just `RaceWire.Heat`, a
`NetworkVariable<int>`.

2026-12-19, 22:23 UTC, Play mode, two processes on the same PC. Excerpts
from the actual commands, with the computer's private IPv4 address omitted.
These initial results cover the authoring path only. The gameplay pass below
is separate.

```text
netcode.gameobjects audit (both, before play)
{"managersChecked":1,"prefabsScanned":1,"errors":0,"warnings":0,"truncated":false,"issues":[]}
netcode.gameobjects list_prefabs
"manager":"RaceControl","scene":"Dustbound","playerPrefab":null,"lists":["Assets/DefaultNetworkPrefabs.asset"]
"name":"RaceWire","path":"Assets/Dustbound/Resources/RaceWire.prefab","prefabIdHash":270710267
netcode.gameobjects.session start --mode Host
"isListening":true,"role":"host","isConnectedClient":true,"isApproved":true,"localClientId":0
netcode.gameobjects.session start --mode Client --address <LAN>
netcode.gameobjects.session wait_ready
"ready":true,"timedOut":false
netcode.gameobjects list_clients (host)
{"clientId":1,"isLocal":false,"isServer":false,"isSessionOwner":false,"playerObjectId":null,"ownedObjectCount":0,"rttMs":8}
netcode.gameobjects spawn --prefab Assets/Dustbound/Resources/RaceWire.prefab (host)
"observers":[0,1],"behaviours":["RaceWire"],"networkObjectId":1,"name":"RaceWire(Clone)","prefabIdHash":270710267,"ownerClientId":0
netcode.gameobjects status (peer, selected fields)
{"role":"client","isConnectedClient":true,"localClientId":1,"connectedClientCount":2,"spawnedObjectCount":1,"tickRate":20,"serverTick":2904,"localTick":2907,"transport":"UnityTransport","port":29467}
script eval (both before mutation)
{"IsSpawned":true,"NetworkObjectId":1,"OwnerClientId":0,"heat":0,"runInBackground":true}
script eval (host) o.Heat.Value=37; return o.Heat.Value;
37
script eval (host) read Heat.Value
{"IsSpawned":true,"NetworkObjectId":1,"OwnerClientId":0,"heat":37,"runInBackground":true}
script eval (peer) read Heat.Value
{"IsSpawned":true,"NetworkObjectId":1,"OwnerClientId":0,"heat":37,"runInBackground":true}
```

A development build using `EditorBuildSettings.asset`'s enabled
`Assets/Scenes/Dustbound.unity` then repeated the spawn and value test
without editor services. The isolated test fixture used a deprecated
development-only preprocessor check (UAC0009). This was replaced in the
fixture. The players also reported four persistent allocations on exit.

```text
build status    "status":"completed","buildId":"build_75704d18757d","result":"Succeeded"
Host readback   {"host":true,"joined":true,"spawned":true,"background":true,"clients":2,"objects":1,"marker":37,"id":0,"objectId":1,"transport":"UnityTransport"}
Peer readback   {"host":false,"joined":true,"spawned":true,"background":true,"clients":2,"objects":1,"marker":37,"id":1,"objectId":1,"transport":"UnityTransport"}
```

## Room lifecycle

The host opens the room. A guest receives a host address and one-time room
code from a friend, selects an owned car and marks themselves ready.
Connections get their slot from the host, never from their own RPC payload.
The host can change light and race mode before the grid locks. Every driver
loads the venue before the common countdown. A player leaving the lobby
releases their slot. A driver leaving mid-race gets DNF unless already
classified. New drivers can join the next lobby. Losing the host ends that
room. A new host can start another one. There is no host migration.
The existing solo modes and bot racing remain available offline.

## Standalone overhead

With Unity Entities' `UNITY_DISABLE_AUTOMATIC_SYSTEM_BOOTSTRAP_RUNTIME_WORLD`
applied to standalone in `ProjectSettings/ProjectSettings.asset`, the unused
default ECS world no longer starts. See the installed
`com.unity.entities/Unity.Entities.Hybrid/Injection/AutomaticWorldBootstrap.cs:10`,
`#if !UNITY_DISABLE_AUTOMATIC_SYSTEM_BOOTSTRAP_RUNTIME_WORLD`. This still lets
NGO use a pure GameObject room. A second pair of Windows development players
ran with native allocation tracing. The same object and value reached the
second process and the persistent allocation warning disappeared.

```text
build status   "buildId":"build_592def936d1e","result":"Succeeded"  "totalWarnings":0,"totalErrors":0
Host readback  {"host":true,"joined":true,"spawned":true,"background":true,"clients":2,"objects":1,"marker":37,"id":0,"objectId":1,"transport":"UnityTransport"}
Peer readback  {"host":false,"joined":true,"spawned":true,"background":true,"clients":2,"objects":1,"marker":37,"id":1,"objectId":1,"transport":"UnityTransport"}
```

## Early integration checks

The first two-editor Chaos run included a guest recovery at 345 m and two
different routes. Both reported the same five rockslide starts, broken rock
at station 1748, and winner. A client traffic sample returned
`"frames":240,"seconds":2.001,"bytesSent":3520,"bytesReceived":6440`.
A first capture immediately on opening the second Game view was still
initializing. A subsequent capture at 1920 × 1080 rendered the road.

```text
Initial Chaos readback, both roles, rounded to milliseconds
SKYLINE  Jump    89.222 s    1
RIDGE    Bridge 101.613 s    2
hazards  -1.0/0 13.8/0 22.5/0 52.5/1 59.0/0 -1.0/0 77.2/0
```

## What travels over the wire

The following sources are in `Assets/Dustbound/Network` except where noted.

- `RaceRoom.Open` sets up Unity Transport, starts a host or client and enables background simulation for the session. `Approve` checks the version, room code, slots awaiting a connection and race state. `RaceRoom.Close` restores the previous focus policy, releases callbacks and shuts the connection down.
- `RaceWire.Roster` stores a `Lineup` and up to four `DriverCard` entries. These carry the chosen model, trim, parts and display name. `OfferRpc` uses the actual sender's slot. `Lineup.ResetReady` advances the revision when the host changes the rules. Guests have to confirm the new rules.
- `RaceWire.Begin`, `LoadedRpc` and `Schedule` govern each `Heat`. Drivers load the same `SummitDivide` survey. A stalled guest has 22 seconds to load. After all remaining drivers have loaded, the host sets `Roster.green` to the network clock plus `RaceHeat.Intro` and three seconds. The lights, race events and results use that clock.
- `Timing.cs` contains `RaceWire.Publish`. `DriveRpc` sends self-contained `CarFrame` poses. `GateRpc` reliably marks checkpoints, the fork, launch, landing, recovery and finish. `Inspect` checks the sender and heat, then `CourseJudge.Accept` checks time, movement, ordered gates, the locked branch and the gap. `BroadcastRpc` sends accepted positions unreliably to guests. Only the owner simulates that car's handling.
- `CarTrail.Show` uses an ordered buffer with room for 12 samples. `RaceWire.Step` uses a 105–225 ms display delay based on ping. Extrapolation stops after 82 ms. A reset clears the old segment. `CarFrame` carries wheel, dirt and damage data. `Coachwork.RemotePanels` only rebuilds a changed panel state. Debris and particles stay local.
- `SharedStage.cs` contains `RaceWire.StageClock` and `Strike`. The host records rockslide start times and prop impacts in `Incidents`. Every `SiteState` has a removal mask and two bits per object identifying who struck it first. `Roadside.ApplyShared` applies the result to the world and impact to the right driver. All sites and alternative lines are built from the same constrained survey on each peer.
- `Credit`, `Classify` and `ReadBoard` use the host's `RaceWire.Board` for official times, route credit and retirement. Drivers have 36 seconds after the first finisher, up to 360 seconds total. `RaceWire.Reopen` releases departing drivers' places and resets readiness. `DustGame.TickGrid` grants race rewards to finishers locally. Saves, account data and personal best files stay on that PC.

### Differences between modes

Private races and offline races share the same venue, physics, tuning, common
race HUD, recovery points, damage preference, light options, three formats
and branch rewards. Time Attack removes contact and moving rockslides.
Bots and their contact physics are exclusive to Single-Player Race.
Direct races reserve each slot for a human and use non-contact remote cars
to avoid impacts caused by network delay. There is no mid-heat joining or
host migration. A private pause releases the controls while the field
continues. Photo mode, repair and mid-race settings are restricted while a
private race is running so drivers cannot pause the shared clock or service a
car in the middle of a race. Career stages, Play events, ghosts and route
customization stay single-player. Guests see the host's race rules.

## Multiplayer playtest on 20 December 2026

The latest change in this pass was in `Network/Timing.cs` at 08:54:10 UTC.
The first simulated lag run finished correctly, but a live rate check caught
1,184 ordinary snapshots in 58.97 seconds on a client. NGO can adjust its
local tick when correcting time. `Publish` now requires a strictly newer
tick and bounds the cumulative number of regular poses by elapsed race
time. Reliable milestones remain independent. Two separate 6000.7.0f1
editors and two Windows test players then ran the same heat on one PC with
automated steering in the player seats, using the machine's LAN address.
Network variables were sampled through Unity CLI, outside the game.

```text
EditorBuildSettings.asset  enabled: 1   path: Assets/Scenes/Dustbound.unity
netcode.gameobjects audit (both, before play)
{"managersChecked":1,"prefabsScanned":1,"errors":0,"warnings":0,"truncated":false,"issues":[]}
build status (standalone with test driver)
"buildId":"build_374366243c96","result":"Succeeded","failed":false,"platform":"StandaloneWindows64"
"buildStartedAt":"2026-12-20T08:54:38.3922263Z","buildEndedAt":"2026-12-20T08:55:52.8236787Z","totalWarnings":0,"totalErrors":0
script eval (RaceRoom.Open, host)
{"launched":true,"Joined":true,"Message":"","Slot":0,"version":"0.3.0"}
netcode.gameobjects status (peer, selected fields)
{"role":"client","isConnectedClient":true,"localClientId":1,"connectedClientCount":4,"spawnedObjectCount":1,"tickRate":20,"serverTick":534,"localTick":536,"transport":"UnityTransport","port":29467}
netcode.gameobjects list_clients (host, remote editor)
{"clientId":1,"isLocal":false,"isServer":false,"isSessionOwner":false,"playerObjectId":null,"ownedObjectCount":0,"rttMs":8}
netcode.gameobjects list_objects (host then peer)
"total":1,"returned":1,"objects":[{"networkObjectId":1,"name":"RaceWire(Clone)","prefabIdHash":270710267,"ownerClientId":0,"isOwner":true,"hasAuthority":true
"total":1,"returned":1,"objects":[{"networkObjectId":1,"name":"RaceWire(Clone)","prefabIdHash":270710267,"ownerClientId":0,"isOwner":false,"hasAuthority":false
netcode.gameobjects.profiler get_stats (peer)
"frames":900,"seconds":7.504,"bytesSent":14592,"bytesReceived":55688,"bytesSentPerSecond":1944.6,"bytesReceivedPerSecond":7421.2
script run RoomChecks.Budget [14592,55688,7.504]
NGO sent 1945 and received 7421 bytes/s, both within 24576.
script eval (Roster.green, Board.closed, Incidents as start/mask/driver bits)
Host  "heat":1,"green":19.952857490628958,"closed":0  0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0
Peer  "heat":1,"green":19.952857490628958,"closed":0  0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0
Host  "heat":1,"green":19.952857490628958,"closed":1  0.000/0/0 12.303/0/0 19.194/0/0 44.844/0/0 51.113/0/0 0.000/0/0 68.603/0/0
Peer  "heat":1,"green":19.952857490628958,"closed":1  0.000/0/0 12.303/0/0 19.194/0/0 44.844/0/0 51.113/0/0 0.000/0/0 68.603/0/0
script eval (local classifications read from Board, checked by RoomChecks.Live)
Host  1.VALLEY 79.695s Tunnel CAR 2.SKYLINE 86.160s Jump JUMP 3.LARK 91.244s Bridge CAR 4.RIDGE 101.618s Bridge CAR
Peer  1.VALLEY 79.695s Tunnel CAR 2.SKYLINE 86.160s Jump JUMP 3.LARK 91.244s Bridge CAR 4.RIDGE 101.618s Bridge CAR
47 live checks, 4 drivers, 2029 regular sends in 101.62s, 15 reliable marks. Slot 0.
47 live checks, 4 drivers, 1716 regular sends in 101.65s, 18 reliable marks. Slot 1.
```

All entrants passed all 13 gates. The editor guest recovered at 345 m and
cleared the gap. Both standalone guests also reported the above order, times,
routes and five rockslide start times. The editor consoles reported zero
errors and zero warnings. A temporary observer after the fixed behaviour
update checked sent ticks and the time budget on 10,162 host and 10,159 guest
steps. Both counters stayed at zero violations. This checks the regular send
rate separately from the traffic sample.

### Repeat heat with simulated delay, jitter and packet loss

The two standalone guests left after results. The host opened the next heat
and the remaining guest readied from the podium. A CLI simulator warning in
the guest console was expected. There were no console errors on either side.
The client also received a 380 ms lag spike at about 11 seconds. The host
hit two rocks at station 1748, setting the two low bits of the fourth site's
mask. In this heat `struckBy` stays zero because the host is slot zero.

```text
netcode.gameobjects.simulator set (peer)
"current":{"enabled":true,"preset":"Custom","packetDelayMs":60,"packetJitterMs":17,"packetDropPercent":4,"timeoutActive":false,"lagSpikeMsLeft":0},"appliedLiveTo":["RaceControl"]
netcode.gameobjects list_clients (host)
{"clientId":1,"isLocal":false,"isServer":false,"isSessionOwner":false,"playerObjectId":null,"ownedObjectCount":0,"rttMs":134}
netcode.gameobjects status (peer)
{"role":"client","isConnectedClient":true,"localClientId":1,"connectedClientCount":2,"spawnedObjectCount":1,"tickRate":20,"serverTick":2778,"localTick":2782,"transport":"UnityTransport","port":29467}
netcode.gameobjects.simulator lag_spike --duration_ms 380
"lagSpikeMsLeft":379},"appliedLiveTo":["RaceControl"]
script eval (Roster, Board and Incidents, both at the start then both at the finish)
Host  "heat":2,"green":133.76107305660844,"closed":0  0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0
Peer  "heat":2,"green":133.76107305660844,"closed":0  0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0
Host  "heat":2,"green":133.76107305660844,"closed":1  0.000/0/0 12.826/0/0 20.086/0/0 48.335/3/0 55.006/0/0 0.000/0/0 73.115/0/0
Peer  "heat":2,"green":133.76107305660844,"closed":1  0.000/0/0 12.826/0/0 20.086/0/0 48.335/3/0 55.006/0/0 0.000/0/0 73.115/0/0
script eval (classification and fixed step observer)
Host  1.RIDGE 85.219s Jump JUMP 2.SKYLINE 88.881s Tunnel CAR
Peer  1.RIDGE 85.219s Jump JUMP 2.SKYLINE 88.881s Tunnel CAR
Host  "fixedSteps":8897,"overBudget":0,"sends":1700,"tick":4379,"badTick":0,"marks":17
Peer  "fixedSteps":8906,"overBudget":0,"sends":1749,"tick":4453,"badTick":0,"marks":15
39 live checks, 2 drivers, 1700 regular sends in 88.97s, 17 reliable marks. Slot 0.
39 live checks, 2 drivers, 1749 regular sends in 89.03s, 15 reliable marks. Slot 1.
netcode.gameobjects.simulator set --enable false
"current":{"enabled":false,"preset":"Custom","packetDelayMs":60,"packetJitterMs":17,"packetDropPercent":4,"timeoutActive":false,"lagSpikeMsLeft":0}
```

These runs establish cross-process gameplay on a reachable private IPv4
address. They do not measure Wi-Fi coverage, home router reachability,
geographical latency or how a public Internet match would play.

## Release check on 20 December 2026

The final gameplay inputs in `e45bb7e` were exercised with two independent
editors and two Windows players. Separate processes used the machine's LAN
address. Scripted drivers used the game’s menu handlers to ready up
and request a rematch. Both editors reported one network manager and one
registered prefab with zero audit issues.

### All three routes in the same four-driver heat

These are excerpts from the final Unity CLI probes. Start and finish reads
were sequential, so local ticks and car positions naturally differ.

```text
netcode.gameobjects status (host, then guest)
{"role":"host","isConnectedClient":true,"localClientId":0,"connectedClientCount":4,"spawnedObjectCount":1,"tickRate":20,"serverTick":413,"localTick":413,"transport":"UnityTransport","port":29467}
{"role":"client","isConnectedClient":true,"localClientId":1,"connectedClientCount":4,"spawnedObjectCount":1,"tickRate":20,"serverTick":420,"localTick":423,"transport":"UnityTransport","port":29467}
netcode.gameobjects list_objects (host, then guest)
"total":1,"returned":1,"objects":[{"networkObjectId":1,"name":"RaceWire(Clone)","prefabIdHash":270710267,"ownerClientId":0,"isOwner":true,"hasAuthority":true
"total":1,"returned":1,"objects":[{"networkObjectId":1,"name":"RaceWire(Clone)","prefabIdHash":270710267,"ownerClientId":0,"isOwner":false,"hasAuthority":false
netcode.gameobjects.profiler get_stats (guest)
"frames":900,"seconds":7.504,"bytesSent":14592,"bytesReceived":54648,"bytesSentPerSecond":1944.5,"bytesReceivedPerSecond":7282.3
script eval (roster and board at start and finish)
Host  "heat":1,"green":13.715284337289631,"closed":0
Peer  "heat":1,"green":13.715284337289631,"closed":0
Host  RIDGE 1455.1m Bridge rx0 SKYLINE 1724.2m Jump rx1103 LARK 1618.5m Bridge rx1103 VALLEY 1911.2m Tunnel rx1102
Peer  RIDGE 1459.5m Bridge rx1108 SKYLINE 1738.1m Jump rx0 LARK 1627.5m Bridge rx1108 VALLEY 1920.5m Tunnel rx1108
Host  "heat":1,"green":13.715284337289631,"closed":1
Peer  "heat":1,"green":13.715284337289631,"closed":1
Host  1.VALLEY 79.697s Tunnel CAR 2.SKYLINE 86.177s Jump JUMP 3.LARK 91.236s Bridge CAR 4.RIDGE 101.618s Bridge CAR
Peer  1.VALLEY 79.697s Tunnel CAR 2.SKYLINE 86.177s Jump JUMP 3.LARK 91.236s Bridge CAR 4.RIDGE 101.618s Bridge CAR
47 live checks, 4 drivers, 2030 regular sends in 101.62s, 15 reliable marks. Slot 0.
47 live checks, 4 drivers, 1718 regular sends in 101.64s, 18 reliable marks. Slot 1.
```

Both Windows players agreed with the classification. The fixed-step
observers saw no repeated or out-of-budget regular sends in 20,318 steps.
An additional Windows-only test ran two complete Chaos heats with a
playable host and three clients. All four passed all 13 checkpoints, agreed
on every rank, event time and removal mask, and earned one result per
heat. The spread between the first and last observed starts was 47 ms in
the first heat and 26 ms in the rematch.

### Final two-driver rematch

The editor pair stayed connected after the Windows guests left. A 380 ms
lag spike was added to the guest at about ten seconds. Both sides saw
the same two rocks break near 1,748 m. The single warning was the CLI
simulator status notification. It was disabled at the end of the run.

```text
netcode.gameobjects.simulator set (guest)
"current":{"enabled":true,"preset":"Custom","packetDelayMs":60,"packetJitterMs":17,"packetDropPercent":4,"timeoutActive":false,"lagSpikeMsLeft":0}
netcode.gameobjects list_clients (host)
{"clientId":1,"isLocal":false,"isServer":false,"isSessionOwner":false,"playerObjectId":null,"ownedObjectCount":0,"rttMs":125}
netcode.gameobjects.simulator lag_spike
"lagSpikeMsLeft":379},"appliedLiveTo":["RaceControl"]
script eval (event state at start and finish)
Host  "heat":2,"green":130.4940621573478,"closed":0  0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0
Peer  "heat":2,"green":130.4940621573478,"closed":0  0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0 0.000/0/0
Host  "heat":2,"green":130.4940621573478,"closed":1  0.000/0/0 12.905/0/0 20.086/0/0 48.335/3/0 55.005/0/0 0.000/0/0 73.115/0/0
Peer  "heat":2,"green":130.4940621573478,"closed":1  0.000/0/0 12.905/0/0 20.086/0/0 48.335/3/0 55.005/0/0 0.000/0/0 73.115/0/0
Host  1.RIDGE 85.220s Jump JUMP 2.SKYLINE 88.847s Tunnel CAR
Peer  1.RIDGE 85.220s Jump JUMP 2.SKYLINE 88.847s Tunnel CAR
39 live checks, 2 drivers, 1698 regular sends in 88.94s, 17 reliable marks. Slot 0.
39 live checks, 2 drivers, 1774 regular sends in 89.03s, 15 reliable marks. Slot 1.
netcode.gameobjects.simulator set --enable false
"current":{"enabled":false,"preset":"Custom","packetDelayMs":60,"packetJitterMs":17,"packetDropPercent":4,"timeoutActive":false,"lagSpikeMsLeft":0}
```

The two fixed-step observers saw zero tick or rate violations across 17,803
steps. See the [mid-air view](Documentation/Private-Race.png) and the
[shared podium](Documentation/Private-Podium.png) from the four-driver race.
