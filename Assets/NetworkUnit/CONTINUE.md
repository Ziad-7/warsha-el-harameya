# Network Unit · Phase 3 (The Market — The Second Manifest)

## Deliverable & Scope
- **Branch / Worktree**: `phase3/online` (`D:\GitHub Repos\04-Online-Phase3`), started from exact commit `ae7bcf52b12f6ab20122f5d5d2f7e02b6dec8e77` (tree `253f9d375dc55b0330fb7b58e25ebfc0907979ee`).
- **Production Prefab**: `Assets/NetworkUnit/Resources/Film/CrewSession.prefab` (load key `Film/CrewSession`).
- **Exclusive Ownership**: `Assets/NetworkUnit/` and `Assets/NetworkUnit.meta` only. Zero edits to `FilmLink.cs`, `Packages/manifest.json`, `packages-lock.json`, `Director/`, `CastUnit/`, `ActionUnit/`, `DistrictUnit/`, `Scenes/`, or `ProjectSettings/`.

## Transport, Voice Stack & Security Boundary
See `Assets/NetworkUnit/NETWORKING.md` for full licensing details.
- **Transport**: Vendored managed `LiteNetLib 2.1.7` (`Assets/NetworkUnit/LiteNetLib.dll`, MIT license, `LiteNetLib.txt`). UDP port `28417` (IPv4 only), reliable ordered for state/chat/items, sequenced for movement/pose snapshots, unreliable for speech.
- **Voice Codec**: Vendored managed `Concentus 2.2.3` (`Assets/NetworkUnit/Concentus.dll`, BSD-style license, `Concentus.txt`). Mono Opus VoIP at 16 kHz, 20 ms frames (320 samples), 20 kbps target bitrate, complexity 4, adaptive jitter buffer (2–5 frame start threshold, max 8), PLC loss concealment, dedicated DSP `VoiceSink` ring buffer (`OnAudioFilterRead`).
- **Security & Trust Boundary**: `LiteNetLib` does **not** encrypt traffic on its own. Connections are restricted to private IPv4 / loopback addresses (`127.0.0.0/8`, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `100.64.0.0/10`). Off-LAN play **must** run over an already authenticated, encrypted private tunnel such as WireGuard. No public listing, no auto port forwarding, no firewall edits, no accounts or paid services. The host can inspect routed text/voice; do **not** claim end-to-end privacy.
- **Rate Limits & Session Safety**: Versioned handshake (`Version=301`), 22-character CSPRNG invite token (900 s expiry, renewable), max 12 join attempts / 3 s, max 4 players, 30 s reconnect reservation with original player ID, max 120 packets/s and 56 voice packets/s per peer, reliable queue cap `48`, chat cooldown `0.75 s`, length cap `112` chars, stripped markup (`<`/`>`).

## Integration Contract
- **Launch Handoff (`Film/CrewSession`)**: Director instantiates `Resources.Load<GameObject>("Film/CrewSession")` with no parent and calls `root.SendMessage("OpenCrew", FilmLink.View, SendMessageOptions.RequireReceiver)`. `CrewSession` retains the single active `Camera` and `AudioListener`, instantiates `Film/District` once per process under its own root, cleans up sockets/audio/materials/district on `Leave()` or `OnDisable()`, and destroys itself with zero `DontDestroyOnLoad` leftovers. Solo saves, time scale, and campaign preferences are never modified.
- **Actor Contract (`Film/Peers/<Name>`)**: Checks `Resources/Film/Peers/{Ziad,Seif,Gomaa,Hesham,Essmat,Fathallah,Wageeh}` first (sends `SetPeerMotion`, `SetPeerPose`, `SetPeerSpeech` via `DontRequireReceiver`, anchors spatial audio to direct child `Voice`). Falls back cleanly to `Film/Cast` `CastActor` models (cuffs cleared, neck insert added) or a simple labelled stand-in. Never duplicates the solo mission or camera.
- **Objective ("The Second Manifest")**: Reuses real `District` colliders and `Market`/`MarketLife`/`Ferry` anchors. Host randomizes the correct dispatch mark (`PALM 17`, `MOON 42`, `BOAT 86`). Reader inspects `OFFICE COPY`, teammate picks matching shipping crate (wrong seal costs 15 s + bell alarm and remains recoverable), carrier brings manifest north/east to `Ferry` ramp while a distinct teammate operates `RELEASE`. Supports drop (`G`), late join, drop-on-disconnect return to dispatch, rematch, and return to title.

## Controls
| Key | Action |
| --- | --- |
| `F1` / `F2` | Host room / Join room (lobby) |
| `PgUp` / `PgDn` | Cycle portrait identity (7 crew members) |
| `Enter` | Start operation (host) / Toggle Ready (client) / Send chat |
| `WASD` + Mouse | Move & look (`Shift` sprint) |
| `E` | Interact (read dispatch, check crate, take manifest, release ferry) |
| `G` | Drop manifest for a teammate |
| `T` (or `V` in Radio menu) | Push-to-talk (microphone starts **off** until armed) |
| `Y` | Nearby text chat (17–18 m range, wall-filtered) |
| `P` | Private addressed text chat to one selected teammate |
| `M` | Paper bearings survey (does **not** pause the host) |
| `Esc` | Close chat / bearings / toggle Crew Radio menu / Leave lobby |

## Host & Join Instructions (for a Friend)
1. **LAN or Private Tunnel**: Connect both Windows PCs to the same trusted LAN or encrypted private tunnel (e.g., WireGuard). Do **not** forward UDP `28417` to the public internet.
2. **Host**: Launch `Crew` mode → pick your character portrait → enter your **private IPv4** (e.g., `192.168.x.x` or WireGuard `10.x.x.x`) → press `F1` (**Host room**) → click **Reveal invite** and send both the private IPv4 and the 22-character invite code out-of-band.
3. **Join**: Pick a free character portrait → paste the host's private IPv4 and 22-character invite → press `F2` (**Join room**) → press `Enter` (**Ready**).
4. **Microphone (optional)**: Press `Esc` → **Crew Radio** → arm mic / select device / **Local check (3 s)** / mute peers or switch to **Text only**. Voice stays off on menus and drops immediately on focus loss, mute, or disconnect.
5. **Troubleshooting**:
   - *Wrong version / Room full / Name occupied / Invitation rejected / Invite expired*: Returned cleanly in the Crew ledger with paths back to retry.
   - *NAT / CGNAT / Unreachable host*: Direct UDP cannot traverse symmetric NAT or CGNAT automatically; use WireGuard or another authenticated private overlay network.
   - *No microphone*: Automatically drops back to Text only (`Y` nearby, `P` private).

## Previous checkout results (historical paths) (`Logs/Phase3/`)
Built with `CrewQA.Builder.Build` (`Builds/Crew/Crew.exe`, Windows x64 Mono, `CREW_QA`) and checked with `Harameya.Film.Editor.FerryBuild.Check()` (**exit 0**).

| Test Scope | Evidence Path | Key Observed Results |
| --- | --- | --- |
| Loopback 2-client (720p) | `Logs/Phase3/duo/` | All `QA PASS`: bind, rehost, bad secret, name occupied, office copy, near voice + private Arabic RTL text (`تسليم 42 dock`), mute clears playback, far voice excluded (`42.6 m`), wrong mark penalty, matching crate, drop on disconnect, reconnect with original ID, contested grab, rematch, two distinct signatures, clean teardown (`sessions=0 districts=0 listeners=1 cameras=1`). |
| Loopback 4-client + socket isolation | `Logs/Phase3/crew4_final/` & `Logs/Phase3/listeners/` | 4/4 `EXIT=0`, late join verified; seats 2 & 3 verified `QA PASS third socket got neither private nor distant packets`. Zero `Can't remove AudioSource` errors. |
| Simulated WAN (100–164 ms RTT, jitter, 3.5% loss + foot walk) | `Logs/Phase3/wan_lag/` | `QA relay lost=110/3306 queuePeak=11` (3.33% loss), `QA jitter peak=6 concealed=4 decoded=80 dspSamples=25600 ping=234`, Opus `19.3–19.5 kbps` (`0.966–1.346 ms/frame`), unbroken foot walk Market→Ferry (`46.8 s`), full objective + reconnect + rematch PASS. Zero `Can't remove AudioSource` errors; screenshots visually clean (no red console error banner). |
| Unthrottled 720p Perf (2 live windows) | `Logs/Phase3/trip/` | Seat 0 (Host): `44.2 FPS` (`mean=22.64 ms, gpu=6.81 ms`, concurrent editor/recorder load). Seat 1: `53.6 FPS` (`mean=18.64 ms`). |
| Unthrottled 1080p Perf (2 live windows) | `Logs/Phase3/perf1080/` | **RTX 3060 Laptop GPU, Ryzen 7 5800H, 16 GB RAM**: Seat 0 (Host): **`216.8 FPS`** (`mean=4.61 ms, p95=5.69 ms, max=6.70 ms, gpu=4.48 ms, CPU=4.56 ms, draws=2,558, gc=3,221 B, 245 MB`). Seat 1 (Client): **`253.1 FPS`** (`mean=3.95 ms, p95=5.22 ms, max=7.95 ms, gpu=3.66 ms, CPU=3.90 ms, draws=819, gc=2,895 B, 244 MB`). |
| Solo campaign regression | `Logs/Phase3/Solo/solo.log` | 100% PASS (`load`, 7 actor scans, `MATCH m 0 deg 0 fov 65`, tools, rescue, checkpoint/restore, vehicle chase/cabin, both endings, replay). |
| Audio teardown fix | `ProximityVoice.cs` | Destroy `VoiceSink` + `AudioLowPassFilter` before `AudioSource` (eliminated `Can't remove AudioSource` console error). `ResetRoom` resets `known = -1`. |

## Rebuilt checkout verification

The earlier worktree and its ignored evidence were unavailable at final review. The following results come from fresh Unity 6000.7.1f1 Windows builds in the restored checkout. Builds, QA scripts, screenshots and logs are local only.

- Extract Builds/SecondManifest-Win64.zip as a folder and launch Friends/Crew.exe. The separate release player starts directly in the ledger and excludes CREW_QA. It uses a disposable handoff scene. The base Director still needs its Crew menu integration. Test a transition back to the campaign after integration.
- Logs/Phase3/Review.html pairs two live players by stage and shows the host route at roughly one sample per second. Action setups, timeout and final signatures were staged. The 53.5 s sprint from market to pier was continuous. The owner and reader must differ at pickup. After a drop either player can carry. The release needs a second participant.
- Logs/Phase3/crossing, 1080p Low, two processes on the RTX 3060 Laptop, Ryzen 7 5800H. Across 240 market frames, host mean/p95/worst were 5.34/7.17/11.15 ms and guest 4.73/6.91/10.49 ms. Unity allocated 245/244 MB respectively. Host counters reached 95,333 bytes sent and 62,080 received over a roughly 69 s test plus setup. The loopback relay dropped 117 of 3,468 datagrams with peak queue 11. Four socket resets in the disposable relay on intentional disconnect were handled in the subsequent run. Measured ping was 218 ms. First voice arrived 301 ms after the test notice including round trip and cold encoder start. This excludes hardware playback. Opus averaged 1.416 ms per frame over 160 frames. The near burst decoded 80 frames including three concealed losses.
- Logs/Phase3/final4, 720p, four Windows players after the reconnect spawn correction. All four exited 0 with matching loss and win states, zero sessions and districts left, one original camera and listener each. The guest relay dropped 25 of 790 datagrams. Both late listeners received zero distant voice and zero private chat. Floor and wall rejection, mute, map reset and contested pickup passed. Peak voice queue was four frames, 80 decoded and 25,600 DSP samples consumed. No exception in the four logs.
- For a remote test verify private routes in both directions, connect two separate machines through the trusted tunnel and repeat the operation. Compare final timers, unplug an armed microphone, test stereo direction while passing a speaker, walk beyond 18 m and reconnect while carrying. Check mixed Arabic punctuation and any new Film/Peers prefabs manually. The current Arabic shaper supports common base letters and digits, with limited mixed-direction text.

## Remaining checks
- **Real separate physical PCs (LAN / WireGuard WAN)**: Not executed on two physical machines; WAN behavior was verified via local `LoopbackDelay` (`127.0.0.2`, 100–164 ms RTT, jitter, 3.33% packet loss).
- **Physical microphone live voice test**: Audio path was tested end-to-end through Concentus encode/decode + jitter buffer + `VoiceSink` DSP using generated speech-like non-musical waveforms; no live human mic recording was performed.
- **GTX 1660 SUPER hardware**: Not physically available; measured on RTX 3060 Laptop GPU (5,994 MB VRAM).
- **Headless listeners in `crew4_final`**: Seat 2 & 3 ran with `-headless` (`Null` GPU), producing expected Unity unsupported-shader warnings on headless clients only.
- **Host migration & shared vehicle getaway**: Out of scope / deferred (mission completes reliably on foot; host disconnect returns clients cleanly to title).
