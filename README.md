# Vanguard Park

**A League of Legends launcher that parks Riot Vanguard while you are not playing.**

Riot Vanguard's kernel driver (`vgk`) loads at every boot and stays loaded all day, even when League is
closed. On some machines that driver is involved in blue screen crashes during ordinary use. Vanguard
Park keeps Vanguard switched off while you are not playing and switches it back on only when you press
**Play**.

Website: https://ding-ding-projects.github.io/vanguard-park/

![Vanguard Park main window](docs/screenshots/main-window.png)

<sub>The real built app, rendered by WPF itself with `vanguard-park.exe --capture` on a machine where Vanguard
is enabled but was not loaded this boot. On Windows 11 the live window also shows the acrylic glass backdrop
behind the cards; the capture uses the gradient fallback.</sub>

> Not affiliated with or endorsed by Riot Games. Vanguard Park does not modify, bypass or tamper with
> Vanguard or the game. It only changes the Windows start type of the Vanguard driver and service, the
> same switch Riot lets you turn off yourself, and it always turns Vanguard back on before League starts.

## How it works

| You do | Vanguard Park does |
| --- | --- |
| Press **Play** while Vanguard is parked | Restores Vanguard's original start types (one administrator prompt), then asks you to restart Windows because Vanguard only loads at boot. After you sign back in, it launches League by itself. |
| Press **Play** while Vanguard is active | Launches League through the Riot Client. |
| Close League | Waits 20 seconds to make sure the game really closed, then parks Vanguard: `vgk` and `vgc` are set to **Disabled** and Vanguard Park tries to stop them right away. |
| Restart Windows | If Windows kept the driver loaded after parking, it is gone after this restart and stays gone until you press Play again. |

Parking records the exact start types Vanguard had before, under
`%ProgramData%\VanguardPark\original-start.json`, and unparking restores exactly those values.
You can also park or unpark by hand from the window at any time.

## Download

Get `vanguard-park.exe` from the [latest release](https://github.com/Ding-Ding-Projects/vanguard-park/releases/latest).
It is a single portable Windows x64 executable with no installer. The release also has a `.zip` and a
`SHA256SUMS.txt`. The executable is unsigned, so Windows SmartScreen will show an unknown publisher warning.

## Command line

```
vanguard-park.exe                       open the window
vanguard-park.exe --park                park Vanguard (run as administrator)
vanguard-park.exe --unpark              unpark Vanguard (run as administrator)
vanguard-park.exe --play-after-restart  open the window and launch League if Vanguard is ready
vanguard-park.exe --solid               use the gradient background instead of the acrylic backdrop
vanguard-park.exe --capture <file.png>  render the window to a PNG and exit (used for documentation)
```

The window itself runs without administrator rights. Park and unpark start this same executable with
`--park` or `--unpark` through the normal Windows administrator prompt. If you cancel the prompt,
nothing changes.

## Files

- Settings: `%LocalAppData%\VanguardPark\settings.json`
- Activity log: `%LocalAppData%\VanguardPark\vanguard-park.log`
- Saved original start types: `%ProgramData%\VanguardPark\original-start.json`

## Building

```
build.bat            build into dist\
build.bat --run      build and start
build-installer.bat  build the release package (exe, zip, checksums) into dist\
```

`build.bat` uses an installed .NET 8 SDK when there is one and otherwise installs the .NET 8 SDK for
the current user into `.dotnet\`, which needs no administrator rights.

## Uninstalling Vanguard Park

Press **Unpark Vanguard** first so Vanguard is back to its original state, then delete the executable
and the folders listed under Files.

## Documentation

- [Feature: parking Vanguard](docs/features/parking/README.md)
- [Roadmap](ROADMAP.md)
- [Handoff](HANDOFF.md)

## License

MIT. See [LICENSE](LICENSE).

## Dim Sum condition

The dim sum code (the dim sum surprise, its switch and the dim sum release code
names) can never be turned off and may not be modified, removed or bypassed
without written permission. See `LICENSE`.

## Feature conditions

Each feature the software ships is protected by its own condition in `LICENSE`. No one may modify,
remove, disable or bypass a protected feature without written permission.
