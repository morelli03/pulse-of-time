# Pulse of Time (Triforce 1.0 Edition)

Full PS5-style DualSense support for *The Legend of Zelda: Ocarina of Time* (Switch 2 remake, v1.1.1 / build `E0F3CCFA`) running in **[Triforce 1.0](https://triforceproject.com)** (native PC static recompilation), as well as **[Lichii](https://github.com/zortos293/lichii)** and **Fritchii**.

This is a fork of [Balemuni/pulse-of-time](https://github.com/Balemuni/pulse-of-time) that adds native **Triforce 1.0** support, a **Selective Mode (`--selective`)** focused strictly on physical gameplay actions, **1:1 animation-synced footsteps**, **button-agnostic sword & spin-attack detection**, and a read-only diagnostic command (`doctor`).

Pulse of Time runs alongside the game as a **strictly read-only** companion app (`OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ)`). It never patches `Triforce.exe`, never writes to game memory, and never touches your save files.

**[Download the latest release](../../releases/latest)**: unzip it, start Triforce (or Lichii/Fritchii), and run **`Start-Selective.bat`** (recommended) or **`Start-Full.bat`**.

---

## What's new in this fork

- **Native Triforce 1.0 support (zero-patch, read-only):**
  - Automatically skips Triforce's `--crash-watch` helper process and attaches to the game PID owning the 512 GiB `MEM_PRIVATE` guest arena at `0x100000000000` (with fallback scan and full backward compatibility with Lichii/Fritchii `MEM_MAPPED` arenas).
  - Probes Triforce's contiguous guest image base (`0x80020000`) directly while keeping ASLR scanning for Lichii/Fritchii.
  - Safely handles uncommitted guest pages and attaches before starting Windows Process Loopback audio so capture always targets the real game process.
- **Selective Mode (`--selective` / `Start-Selective.bat`):**
  - Focuses strictly on real physical gameplay actions (footsteps, landings, rolls, sword slashes, spin attacks, combat hits/parries, bow/slingshot/hookshot, swimming, climbing, Epona, bosses, story moments).
  - **Zero music bleed:** disables the audio-to-touch layer (`--sound 0`, fully gated inside the audio callback so background music never vibrates the controller) and suppresses ambient loops (`--ambient 0`), enemy sonar, treasure radar, dialogue ticks, and menu ticks.
  - **Relaxed triggers at rest:** L2 and R2 stay completely loose while idle or paused, engaging dynamically for shield/lock-on, bow draw, spin charge, combat, and physical actions.
  - Uses its own live-reloading **`tuning-selective.json`** profile (independent of classic `tuning.json`).
- **1:1 animation-synced footsteps (`Fx.Step`):**
  - Reads Link's normalized stride phase (`cmd + 0x1F4`) directly from his live animation state so every left and right footstep fires in lockstep with his actual stride.
  - Surface-aware haptic synthesis (grass, stone, wood, sand, puddles, etc.), slope/stairs-tolerant, and automatically suppressed when wearing Iron/Hover Boots (which keep their dedicated effects), riding Epona, swimming, climbing, airborne, or in menus/cutscenes.
- **Button-agnostic sword & charged spin attack:**
  - Detects light sword slashes, 1-2-3 combos, spin-attack charging (with hold threshold and full-charge detent), and spin-attack release directly from Link's animations and action verbs instead of hardcoded PlayStation face-button bits.
  - Works seamlessly across any Triforce controller layout (including `layout_preset=1` where Square = Jump and Triangle = Sword) without false triggers on jump.
- **Read-only diagnostics (`doctor` / `Doctor-Check.bat`):**
  - Runs an 11-point non-invasive check covering DualSense USB HID, 4-channel Quadraphonic audio endpoint, Triforce/Lichii process & guest arena discovery, build `E0F3CCFA` signature, and live Link state — with zero HID writes or audio output.

---

## Core features (from Pulse of Time)

- **160+ hand-made haptic effects and 27 continuous textures.** Each effect is synthesized live for the two voice-coil motors — no canned rumble files.
- **170 of the game's 282 action states** mapped: swimming, climbing, parrying, wall jumps, getting grabbed, falling, riding Epona, and more.
- **Every ocarina song, boss intro, and warp** recognized from the game's event manager.
- **Over 30 story, minigame, and dungeon moments** read from GameData: Master Sword pull, Water Temple water levels, castle collapse, Gerudo guards, fishing, shooting galleries, angry Cuccos.
- **Four points of contact:** L2 and R2 act as the front, left/right grips as the back — directional hits, arrows, fireballs, and hooves land where they happen relative to the camera.
- **Dynamic DualSense lights:** lightbar reflects location, time of day, elements, danger, and bosses; player LEDs show hearts, bow draw, spin charge, and boss health; mute LED pulses at low health.
- **Optional audio-to-touch layer (Full mode):** captures game audio via Windows Process Loopback (`Start-Full.bat` or `--sound <gain>`) to turn explosions and heavy impacts into directional touch.

---

## Requirements

- **Windows 10 or 11** (x64)
- **DualSense controller connected by USB cable** (voice-coil haptics only work over USB; over Bluetooth, triggers and lights still work).
- **Triforce 1.0** (or **Lichii** / **Fritchii**) running *Ocarina of Time* (Switch 2 remake, **version 1.1.1**, build `E0F3CCFA`).

The release archive contains a self-contained single-file `PulseOfTime.exe` — **no .NET installation required**.

---

## One-time setup

### 1. Configure DualSense audio as Quadraphonic (4 channels)

1. Plug the DualSense in via USB cable.
2. Press `Win + R`, type `mmsys.cpl`, and press Enter.
3. On the **Playback** tab, select **Speakers (DualSense Wireless Controller)** and click **Configure**.
4. Pick **Quadraphonic** and click **Next**. *(The voice-coil haptic motors are channels 3 and 4; Windows only exposes them in 4-channel mode.)*
5. On the **full-range speakers** page, tick **Front left and right**, then tick **Surround speakers** *(keeps low frequencies intact for strong, crisp haptics)*.
6. Click **Next** and **Finish**.

### 2. Recommended Triforce 1.0 settings

To prevent Triforce's built-in rumble/HD haptics from fighting Pulse of Time over the DualSense triggers and motors:

- In Triforce: **Options → Controls → Vibration**
  - **Vibration** = `Off`
  - **DualSense HD Haptics** = `Off`
- If Steam is running in the background, disable **Steam Input** for PlayStation controllers.

---

## Playing

1. Start **Triforce** (or Lichii / Fritchii) and load your save.
2. Run one of the included launchers:
   - **`Start-Selective.bat`** *(recommended)* — launches `PulseOfTime.exe --selective` (physical gameplay haptics only, 1:1 footsteps, no music bleed).
   - **`Start-Full.bat`** *(or `PulseOfTime.exe`)* — classic full mode with audio-to-touch sound layer, ambient loops, sonar, and menu ticks.
   - **`Doctor-Check.bat`** — read-only diagnostics (`doctor`, `meminfo`, `state 2`).
   - If Windows SmartScreen appears, click **More info → Run anyway**.
3. Wait ~3 seconds for the startup self-test; every line should show `[ok]`.
4. Close the console window (or press `Ctrl+C`) to stop — triggers and lights reset automatically.

### Live touchpad controls

- **Click:** cycle overall intensity (gentle / normal / strong).
- **Click, hold, and slide up/down:** fine adjustments — **left third** adjusts **L2** resistance, **right third** adjusts **R2**, **middle** adjusts master intensity. Player LEDs display the level.
- **Swipe up (without clicking):** Navi's compass pulses toward the nearest treasure (green) or enemy (yellow).

---

## Command-line options & tuning

| Command / Flag | Description |
| --- | --- |
| `PulseOfTime.exe --selective` | Physical-action-only mode (`--sound 0 --ambient 0`, no sonar/radar/menu ticks, `tuning-selective.json`). |
| `PulseOfTime.exe --sound <0..2>` | Override audio-to-touch layer gain (`0` disables audio loopback bleed completely). |
| `PulseOfTime.exe --ambient <0..2>` | Override ambient loop gain (`0` disables passive ambient textures). |
| `PulseOfTime.exe --footsteps <0..2>` | Override procedural 1:1 footstep strength (`Fx.Step`). |
| `PulseOfTime.exe doctor` | Read-only 11-point diagnostic check (`triforce-check` is an alias). |
| `PulseOfTime.exe meminfo` | Inspect detected emulator/Triforce process and guest arena layout. |
| `PulseOfTime.exe state [sec]` | Print live Link state, position, surface, and animation info. |
| `PulseOfTime.exe verbs [sec]` | Print live Link action verbs and animation stride phase. |
| `PulseOfTime.exe calibrate` | Interactive effect-by-effect tuner (`Calibrate.bat`). |
| `PulseOfTime.exe demo` | Play all haptic effects without the game (`Demo.bat`). |
| `PulseOfTime.exe replay` | Replay your last session's effects from `pulse-fx.log`. |
| `PulseOfTime.exe --help` | Print full CLI usage. |

### Tuning files (hot-reloaded while playing)

- **Selective mode** edits **`tuning-selective.json`** next to `PulseOfTime.exe` (defaults: `"sound.layer": 0.0`, `"fx.Step": 1.0`, `"step.rate": 1.0`).
- **Full mode** edits **`tuning.json`**.
- Key settings: `master`, `triggers.L2`, `triggers.R2`, `fx.Step` (footsteps), `step.rate` (stride multiplier), plus per-effect `fx.*` and `loop.*` weights.

---

## Building from source

Requires the [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) on Windows:

```powershell
# Build and create dist\PulseOfTime-<version>-win-x64.zip
.\build-release.ps1
```

---

## Troubleshooting

Run **`Doctor-Check.bat`** (or `PulseOfTime.exe doctor`) first — every failed check prints the exact fix:

- **`DualSense over USB`:** connect the controller directly via USB cable.
- **`haptics device (4 channels)`:** complete the **Quadraphonic** setup in `mmsys.cpl` above.
- **`game build 1.1.1`:** make sure you are running *Ocarina of Time* Switch 2 v1.1.1 (`E0F3CCFA`).
- **`Link found`:** load into gameplay from a save file.

`pulse-events.log` next to the exe records events, animations, and errors — attach it when reporting an issue.

---

## Credits

- **Original project:** [Balemuni/pulse-of-time](https://github.com/Balemuni/pulse-of-time)
- **Triforce PC recompilation:** [Triforce Project](https://triforceproject.com)
- **Offsets for build 1.1.1:** [Kabosune/oot-remake-modding](https://github.com/Kabosune/oot-remake-modding)
- **GameData layout and field names:** [PracticeROM/sloperina](https://github.com/PracticeROM/sloperina)
- **Lichii:** [zortos293/lichii](https://github.com/zortos293/lichii)
- **Audio:** [NAudio](https://github.com/naudio/NAudio)
- **Trigger effect formats:** Nielk1's DualSense trigger research

## License

GPL-3.0-or-later, see [LICENSE](LICENSE).

This is a fan project, not affiliated with Nintendo or Sony. *The Legend of Zelda* and *Ocarina of Time* are trademarks of Nintendo; *DualSense* and *PlayStation* are trademarks of Sony Interactive Entertainment. No game files are included. You need your own copy of the game.
