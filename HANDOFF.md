# Handoff

## State

First version of Vanguard Park: a C# WPF launcher that parks Riot Vanguard (`vgk` and `vgc` start type
Disabled) while League of Legends is not running, and unparks it when the user presses Play.

## Verified

- `build.bat` builds `dist\vanguard-park.exe`, installing the .NET 8 SDK per user when missing.
- The glass UI renders correctly through `--capture` (see `docs/screenshots/main-window.png`).
- State detection matched `sc query vgk` on a real machine: `SYSTEM_START`, `STOPPED`, shown as "Restart needed".
- Window captures from an off-screen desktop come back blank for this WPF window, which is why `--capture`
  exists. The acrylic backdrop itself has not been captured.

## Not yet verified

- Park, restart, play, close and auto-park on a real machine with Vanguard installed.
- Whether `vgk` can be stopped without a restart on current Vanguard versions. The app handles both cases.
- Screenshots of the built app.

## Next steps

See [ROADMAP.md](ROADMAP.md) Phase 2.
