# REPO Monster Control

A BepInEx mod for **R.E.P.O.** that lets you secretly control monsters to chase and attack other players — while looking completely normal to everyone else.

> ⚠️ **Early testing phase.** Some features may not work on all monster types. Bugs are expected — please report them via [Issues](../../issues).

> **For use among friends who all agree to play with it.**
> Do not use this mod to grief or harass players without their consent.

---

## Features

- Control panel (F9) to select any monster and target any player
- **F1** — Monster continuously chases the selected player
- **F2** — Monster instantly attacks the selected player
- **F3** — Release control, monster returns to normal AI
- **F4** — Teleport monster directly to the selected player's side
- **F7** — Watch a teammate's perspective (spectate while alive)
- **F8** — Enter ghost cam: free-fly camera, attack nearest enemy with E
- Works as a **client** — only you need the mod installed
- Panel is **only visible on your screen**

---

## Installation

### Requirements
- [BepInEx 5.4.23.x (Windows x64)](https://github.com/BepInEx/BepInEx/releases)

### Steps
1. Install BepInEx into your REPO game folder
2. Download the latest `REPOMonsterControl.dll` from [Releases](../../releases)
3. Place it in `BepInEx\plugins\REPOMonsterControl\`
4. Launch REPO through Steam

---

## Controls

| Key | Action |
|-----|--------|
| F9 | Open / close control panel |
| F1 | Chase selected player (continuous) |
| F2 | Attack selected player (one-shot) |
| F3 | Stop / release control |
| F4 | Teleport monster to selected player |
| F7 | Spectate a teammate (cycle with F7, exit with ESC) |
| F8 | Enter / exit ghost cam |
| Alt | Hold to unlock cursor while panel is open |
| ESC | Exit ghost cam or spectate mode |

---

## How It Works

The mod uses R.E.P.O.'s built-in PUN2 (Photon) networking to send RPCs that move monsters on the host. It bypasses the game's MasterOnly RPC restrictions by using `PhysGrabObject.SetPositionRPC`, which has no security check and executes on all clients including the host.

---

## License

[MIT](LICENSE)
