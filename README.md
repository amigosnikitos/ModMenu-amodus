# Amodus

**English** · [Русский](README.ru.md)

A small mod menu for **Among Us** (Steam, PC), built as a [BepInEx](https://github.com/BepInEx/BepInEx) plugin.

Press **Delete** in game to show or hide the menu: a dark, flat window with tabs on the left and one row per function.

> Amodus is a fan-made mod. It is not affiliated with or endorsed by Innersloth. Use it in private lobbies with friends: cheating in public games spoils the game for other people.

## Features

| Function | Tab | What it does | Default key |
|----------|-----|--------------|-------------|
| **Noclip** | Game | Walk through walls | `F1` |
| **See ghosts** | Game | While you are alive, you see dead players (ghosts) | `F4` |
| **Copy lobby code** | Game | When you leave a lobby or get thrown out of it (the host left, a kick, a lost connection), the lobby code is copied to the clipboard | on from the start, no key |
| **Color** | Look | A palette with all the colors of the game: click one to get that color. In a lobby it asks the host for the color (the host gives it, or the next free one); outside a game the color is saved for the next lobby. Colors that other players wear are faded. The key picks the next free color | no key |
| **Customize** | Look | A button, not a switch: opens the game's own Customize window (color, hat, skin, visor, pet, nameplate) at any time, also during a round. Press again to close it | `F5` |
| **Rainbow** | Look | Gives you a random color every few seconds. The row **Rainbow interval** under it sets how often (0.5 to 10 seconds). The host gives himself any color; another player asks the host for a color that nobody wears | `F6` |
| **Chat** | Chat | Keeps the chat button on screen during the round, not only in meetings | `F2` |
| **Ghost chat** | Chat | While you are alive, you read what ghosts write and can answer them. The chat button stays on screen too, so this works without **Chat** | `F3` |
| **Force start** | Host | A button for the host: starts the game from the lobby even when there are fewer players than the game wants. The usual countdown runs; press the button again to cancel it | no key |
| **No game end** | Host | While it is on, the game cannot end: the call with which the host announces the end of a round is skipped. For trying things out (changing roles in a round, a game of two) | no key |
| **Impostors**, **Kill cooldown**, **Kill distance**, **Player speed**, **Crewmate vision**, **Impostor vision**, **Emergency meetings**, **Emergency cooldown**, **Discussion time**, **Voting time**, **Common tasks**, **Long tasks**, **Short tasks**, **Task bar updates** | Host | The host changes the rules of the game with `-` and `+` buttons, also beyond what the game's own settings screen allows (a kill cooldown of 0, for example: the game's kill button does not work with exactly 0, so the menu sends 0.01 seconds, which is as good as none). The new rules reach all players at once, also in the middle of a round. Some values the game does not accept (a speed above 3, for example): the menu takes such a change back and the footer says so. For a player who is not the host the rows show the rules of the host and are dimmed | no keys |
| **Confirm ejects**, **Visual tasks**, **Anonymous votes**, **Ghosts do tasks** | Host | The on / off rules of the game: switches that the host clicks | no keys |
| **Scientist**, **Engineer**, **Noisemaker**, **Tracker**, **Detective**, **Guardian Angel**, **Shapeshifter**, **Phantom**, **Viper** and the other roles that the game has | Roles | How many players of the role every game gets, with the same `-` and `+` buttons (0 = the role is off; above 0 the role always comes up). Host only | no keys |
| **Players** | Players | One row for every player of the game: a mark in his color, his name, his role. **Color** opens a grid with all the colors (the host can give any color to any player, himself included; another player can only ask for his own), **Role** opens a grid of roles (the host, in a running game), **Kick** and **Ban** remove the player (press twice to confirm) | no keys |

Every switch is switched on and off on its own. The menu itself opens and closes with `Delete`.

### The menu

- **Click a row** to switch the function on or off, or, for a button (marked with an arrow at the left), to run it. The key is shown at the right end of the row.
- **A rule row** (the Host and Roles tabs) has `-` and `+` buttons at its right end: click for one step, hold the button to repeat. It has no key. It works for the host of a game in the classic mode. An on / off rule is a row with a switch: click it. Both show what the game has now.
- **A palette** (the Color row) shows its colors under the title line: click a color to choose it. Clicking the title line itself picks the next free color, like the key does.
- **The Players tab** has a row for every player. **Color** and **Role** open a grid under the row: click a cell to give that color or role. **Kick** and **Ban** have to be pressed twice (the button says "Sure?" in between), so a wrong click does no harm. A button that does not work for you (you are not the host) is dimmed; click it and the footer says why.
- **Scrolling:** a tab with more rows than fit is scrolled with the mouse wheel, or with the bar at the right edge of the window (click it or drag it).
- **Changing a key:** click the key in the row (or right-click the row), then press the new key. `Esc` cancels, `Backspace` removes the key.
- **Settings tab:** the size of the menu (`-` and `+` buttons, 60 % to 200 %) and the key that opens the menu.
- The window can be dragged by its top bar.
- Keys, the size, and what is switched on at the start of the game are saved in the config file (see below).

## Install (Steam)

1. In Steam: right-click Among Us, then **Manage**, then **Browse local files**.
2. Download **BepInEx 6 IL2CPP** for **Windows x64** (build **735 or newer**) from <https://builds.bepinex.dev/projects/bepinex_be> and extract it into the game folder, next to `Among Us.exe`. (If the folder contains `UnityCrashHandler32.exe`, the game is 32-bit and you need the x86 build instead.)
3. Start the game once and close it. BepInEx creates its folders.
4. Download `Amodus-vX.Y.Z.zip` from the [Releases](../../releases) page and extract it into the game folder, so that the file `BepInEx/plugins/Amodus.dll` exists. (While there are no releases, take a fresh build instead: the **Actions** tab, the latest green run, the `Amodus-dev-...` archive at the bottom.)
5. Start the game and press **Delete**.

Updating: close the game and replace `BepInEx/plugins/Amodus.dll` with the new file.

Steam Deck / Linux (Proton): set the launch option `WINEDLLOVERRIDES="winhttp=n,b" %command%`.

## Configuration

Settings are stored in `BepInEx/config/com.amodus.menu.cfg`. The file is created on the first start. Everything in it can also be changed from the menu, except the `[Startup]` section.

| Section | Content |
|---------|---------|
| `[General]` | `MenuKey` - the key of the menu, `UiScale` - the size of the menu (`0.6` to `2`, normal is `1`) |
| `[Hotkeys]` | The key of every function. `None` means no key |
| `[Startup]` | Which switches are on when the game starts (`true` / `false`). Buttons have no entry |

Key names are Unity `KeyCode` names (`F1`, `Alpha5`, `LeftControl`, `None`, ...).

## Troubleshooting

- Open `BepInEx/LogOutput.log`. The line `Amodus 0.6.1 loaded` means that the plugin has started.
- No `LogOutput.log` at all: BepInEx is installed in the wrong place (`winhttp.dll` must be next to `Among Us.exe`) or it is the wrong build.
- The plugin stopped working after a game update: it has to be rebuilt for the new game version (see "Updating for a new game version").
- Errors from the plugin are written to the same log, each one only once, marked `Amodus`. A line `Patch ... failed` means that one function could not attach itself to the game; the others still work.
- Lines that start with `UI:` are not errors. They say that a part of the drawing code is missing in this version of the game and the menu uses a simpler way.

## Development

You need the [.NET SDK](https://dotnet.microsoft.com/download) (8 is fine) and an internet connection. You do **not** need the game files: the game libraries come from NuGet (`AmongUs.GameLibs.Steam`).

```
dotnet build src/Amodus/Amodus.csproj -c Release
```

The result is `src/Amodus/bin/Release/net6.0/Amodus.dll`. Copy it to `<game folder>/BepInEx/plugins/`.

### Project layout

```
src/Amodus/
  AmodusPlugin.cs      entry point (the BepInEx plugin), config, applies the patches
  AmodusBehaviour.cs   thin MonoBehaviour: Update / LateUpdate / FixedUpdate / OnGUI
  Hotkeys.cs           hotkey handling
  Clipboard.cs         puts text on the clipboard
  HostRules.cs         where the game keeps its rules, how a change is sent to the players, and the check that the game accepts it
  ColorPalette.cs      the colors of the game, who wears which, giving a color to a player
  GameRoles.cs         the roles the game has, and their names
  PlayerList.cs        the players of the game; kick, ban, role and color for them
  Notice.cs            a short message that the footer of the menu shows
  GameState.cs         small helpers about the game state
  Features/            one class per function (and FeatureRegistry, the list)
  Patches/             Harmony patches
  Ui/MenuWindow.cs     the menu: mouse, keys, layout, scrolling
  Ui/MenuWindow.Players.cs  the rows of the Players tab
  Ui/Painter.cs        the only code that draws (only the parts of IMGUI that the game keeps)
```

### Adding a function

1. Create a class in `src/Amodus/Features/` that derives from `Feature`. Set `Id` and `Title`. Optionally set `Category` (the menu tab; a new name makes a new tab), `Description` (the line under the title), `DefaultKey` and `EnabledByDefault`. Override `OnEnabled`, `OnDisabled`, `OnUpdate`, `OnLateUpdate` or `OnFixedUpdate` as needed. If the function should be a button and not a switch, set `IsButton => true` and override `OnPressed`.
2. Add it to `FeatureRegistry` (a static field and an entry in `All`).
3. If the function needs a Harmony patch, put a class with `[HarmonyPatch]` into `src/Amodus/Patches/`. It is applied automatically; if a patch fails, only the functions that need it stop working.

A row with a grid of colors under it (like **Color**) derives from `PaletteFeature` instead: it says how many swatches there are, their colors and names, which one is chosen and what a click does, and the menu draws the grid and reports the clicks. A row with a number and `-` / `+` buttons derives from `StepperFeature` (it has no key). A game rule needs no class of its own: add one more `FloatRule`, `IntRule` or `BoolRule` line (the game's option, the lowest and the highest value, the step) to `FeatureRegistry.All`; a role for the Roles tab is one more `RoleRule` line. The rows of the Players tab are `PlayerRowFeature`; what the buttons do is in `PlayerList`.

That is all. The row in the menu, the hotkey, the config entries and the rebinding appear automatically.

Among Us is an IL2CPP game: the parts of Unity that the game itself never uses are cut out of it, and calling such a part fails with `Method unstripping failed`. This is why everything that draws the menu lives in `Ui/Painter.cs` and uses only the parts of IMGUI that survived. When you add a new call into Unity or the game, test it in the game, not only in the build.

### Updating for a new game version

Set the newest version of the `AmongUs.GameLibs.Steam` package in `src/Amodus/Amodus.csproj` and build again.

### Releasing

1. Change `Version` in `src/Amodus/ModInfo.cs`.
2. Run `git tag v0.6.1` and `git push origin v0.6.1`.
3. GitHub Actions builds the plugin and attaches `Amodus-v0.6.1.zip` to a new release.

## Notes

- This is an early version (0.6.1).
- **See ghosts** and **Ghost chat** matter only while you are alive: a dead player sees ghosts and their chat anyway.
- The game itself hides the messages of ghosts from living players; **Ghost chat** switches that off.
- Players without the mod may see your chat messages only later, in the lobby or in a meeting.
- **Customize** uses the laptop from the lobby, so the window is the same one as in the lobby. What the game does with changes made during a round (do the others see them, does the host accept the color) is up to the game; this is not tested in a live game yet.
- **Color** asks the host for the color (the game's `CmdCheckColor`). In a lobby the host gives you the color (or the next free one); during a round the host may refuse it. The line under the palette title says what happened ("You are Cyan now", "The host did not change it"). This is not tested in a live game yet.
- **Rules** (the Host tab) write the numbers into the options of the game and send them with the game's own "sync options" call, at most four times a second. They work only for the host, and only in the classic mode (not in Hide and Seek). A rule may go beyond the limits of the game's settings screen, but not beyond what the game accepts: the game disconnects a host whose options it finds invalid (a player speed above 3 did exactly that in version 0.5.0, and no lobby could be made until the game was restarted). So after every change the menu asks the game whether it accepts the options, and takes the change back if it does not. A kill cooldown of 0 is sent as 0.01 s (with exactly 0 the impostors' kill button did not work in version 0.6.0); a 0 left in the options by that version is put right by itself. How the other players' clients react to the rules is not tested in a live game yet. The log line `Rules: sent to the players` shows what the game itself reads after each change.
- **Roles** set how many players of a role every game gets (and put the chance of the role at 100 %, so it always comes up). Roles are handed out when a game starts, so a change counts from the next game. Not tested in a live game yet.
- **Players:** **Kick** and **Ban** use the game's own kick call. **Role** gives the player a role with the game's `RpcSetRole` and works for the host, in a running game; the host sees the roles of all players, the others only their own. Roles are normally handed out at the start of a game, so a change in the middle of a round can leave a team without players, and then the round ends at once by the usual rules: switch **No game end** on first. **Color** gives a color with the game's `RpcSetColor`: the host can give any color to anybody (also one that somebody else wears); another player can only ask the host for his own color. None of this is tested in a live game yet.
- **Rainbow** changes the color of the local player every few seconds. The host just sets it. Another player asks for a color that nobody wears (the same call as **Color**), and the host may refuse in the middle of a round. Not tested in a live game yet.
- **No game end** skips the host's call `GameManager.RpcEndGame`. The games of the other players end when the host's game tells them to, so the function is meant for the host. In a game with very few players the usual end rules may still show up in other ways. Not tested in a live game yet.
- **Force start** lowers the number of players that the lobby screen asks for and then starts the game the way the Start button does; each try is written into the log (lines that start with `ForceStart:`). With very few players the game may end right after the start by its usual rules (for example with one impostor and one crewmate). This is not tested in a live game yet.
- The lobby code is copied once, at the moment you leave. The last code is written under the name of the function in the menu.
- The safest hotkeys are the F-keys. A letter key could also fire while you type in the chat, because the check for an open chat box is best-effort.
- The game also reads the mouse, so clicking the menu may make the character walk towards the cursor. Hotkeys avoid that.
- Do not switch noclip off while you are inside a wall or outside the map.

## License

[MIT](LICENSE)
