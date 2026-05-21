# REPO Monster Control - Install Guide

## Step 1: Install BepInEx into the game

1. Go to: https://github.com/BepInEx/BepInEx/releases
2. Download **BepInEx_win_x64_5.4.23.2.zip** (Windows 64-bit, v5.x)
3. Extract the zip - you get a folder with: `BepInEx/`, `winhttp.dll`, `doorstop_config.ini`
4. Copy ALL those files into:
   `D:\Program Files (x86)\Steam\steamapps\common\REPO\`
5. Run REPO once, then close it
   - This generates: `BepInEx\plugins\`, `BepInEx\config\`, `BepInEx\LogOutput.log`

## Step 2: Build the mod

1. Open `REPOMonsterControl.sln` in Visual Studio
2. Right-click the project → Restore NuGet Packages
3. Build → Build Solution (Ctrl+Shift+B)
4. The DLL auto-copies to `BepInEx\plugins\REPOMonsterControl\REPOMonsterControl.dll`

## Step 3: Play

1. Launch REPO through Steam normally
2. Join any multiplayer room (your friends' or a public one)
3. Once in a level, press **INSERT** to open the control panel
4. Select an enemy → select a target player → press F1 to chase

## Controls

| Key | Action |
|-----|--------|
| INSERT | Open/close control panel |
| F1 | Force selected enemy to chase selected player |
| F2 | Force selected enemy to attack |
| F3 | Stop enemy (return to roaming) |
| F4 | Teleport enemy to player's position |

## Notes

- The panel is only visible on YOUR screen. Other players see nothing.
- Enemy behavior looks completely normal to other players (the host processes the commands).
- No anti-cheat in REPO. Thunderstore mods your friends use don't conflict.
- If commands don't work: check `BepInEx\LogOutput.log` for errors.

## Troubleshooting

**Build fails - can't find game DLLs**
→ Check that `GamePath` in the `.csproj` matches your actual install path.

**Mod loads but enemies don't respond**
→ The RPC parameter types might not match. Check LogOutput.log.
→ Open an issue - we'll decompile the exact RPC signatures and fix it.

**INSERT key opens Steam overlay instead**
→ In Steam: Settings → In-Game → uncheck "Open Steam overlay with INSERT key"
