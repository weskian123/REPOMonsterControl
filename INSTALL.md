# REPO Monster Control - Install Guide

> ⚠️ **This mod is still in early testing.** Some keys may not respond or behave unexpectedly. Bugs are expected — please report them via Issues.

> **For use among friends who all agree to play with it.**
> Do not use this mod to grief or harass players without their consent.

## Requirements

- R.E.P.O. (Steam)
- BepInEx 5.4.23.x (Windows 64-bit)

## Step 1: Install BepInEx

1. Download **BepInEx_win_x64_5.4.23.x.zip** from https://github.com/BepInEx/BepInEx/releases
2. Extract and copy all files into your REPO game folder:
   `Steam\steamapps\common\REPO\`
3. Run REPO once, then close it (this generates the BepInEx folder structure)

## Step 2: Install the mod

1. Download `REPOMonsterControl.dll` from the [Releases](../../releases) page
2. Place it in:
   `Steam\steamapps\common\REPO\BepInEx\plugins\REPOMonsterControl\`
3. Launch REPO normally through Steam

## Controls

| Key | Action |
|-----|--------|
| F9 | Open / close control panel |
| F1 | Chase selected player (continuous, resends every 2s) |
| F2 | Attack — drops monster on player, host AI triggers attack |
| F3 | Stop / release control (monster returns to normal AI) |
| F4 | Teleport monster to selected player's side (one-shot) |
| F7 | Watch a teammate's perspective (cycle with F7, exit with ESC) |
| F8 | Enter / exit ghost cam (free-fly camera, E to attack nearest enemy) |
| Alt | Hold to unlock cursor while panel is open |
| ESC | Exit ghost cam or spectate mode |

## How to use

1. Load into a level
2. Press **F9** to open the control panel
3. Click an enemy in the top list to select it
4. Click a player in the bottom list to select the target
5. Press **F1** to start chasing, **F4** to teleport, etc.
6. Press **F3** or "Stop" to release control

## Notes

- The panel is only visible on **your** screen
- Only you need this mod installed — friends don't need it
- Works as a client (no host/MasterClient required)
- Ghost cam (F8): WASD to fly, mouse to look, E to trigger attack on nearest enemy

## Troubleshooting

**Mod loads but enemies don't respond**
→ Open `BepInEx\LogOutput.log` and check for `[RPC]` lines — if it says "no handler found", open an issue.

**F7 spectate doesn't work**
→ Must be inside a level (not in the lobby).

**Build from source**
→ Open `REPOMonsterControl.sln` in Visual Studio, check that `GamePath` in `.csproj` matches your REPO install path, then build.
