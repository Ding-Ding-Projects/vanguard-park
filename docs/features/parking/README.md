# Parking Vanguard

## Behavior

Vanguard is made of a kernel driver, `vgk`, and a user-mode service, `vgc`. Their start types live at
`HKLM\SYSTEM\CurrentControlSet\Services\vgk\Start` and `...\vgc\Start`.

States shown in the window:

| State | Meaning |
| --- | --- |
| Ready to play | `vgk` is enabled and loaded. |
| Restart needed | `vgk` is enabled but not loaded yet. Vanguard loads only at boot. |
| Parked | `vgk` is Disabled and not loaded. |
| Parked after restart | `vgk` is Disabled but Windows kept it loaded until the next restart. |
| Vanguard not installed | No `vgk` service key exists. |

**Park** saves the current start types (only if not already parked), sets both to `4` (Disabled), stops
`vgc`, tries to stop `vgk`, and reads the values back. **Unpark** restores the saved values (defaults:
`vgk` = 1, `vgc` = 3) and reads them back.

## Automatic flow

A watcher polls every 3 seconds for `League of Legends`, `LeagueClient`, `LeagueClientUx` and
`LeagueClientUxRender`. Once League has been seen and then stays closed for 20 seconds, Vanguard Park
parks Vanguard when "Park Vanguard automatically when League closes" is on.

When Play needs a restart and "After the restart, launch League by itself" is on, Vanguard Park writes a
one-time `HKCU\...\RunOnce\VanguardParkPlayAfterRestart` entry so it starts after the next sign-in with
`--play-after-restart`.

## Failure modes

- Administrator prompt cancelled: nothing changes and the log says so.
- Read-back mismatch: the elevated step exits with code 1 and logs the reason.
- Riot Client not found: Play is disabled. The client is found through
  `%ProgramData%\Riot Games\RiotClientInstalls.json` or `C:\Riot Games\Riot Client\RiotClientServices.exe`.
- Riot Client reinstalls or repairs Vanguard: the start types may be reset; the next park handles it.

## Security

The window runs unelevated. Only the park and unpark verbs run elevated, each through a normal
administrator prompt, and they only touch the two `Start` values above. The restart button runs
`shutdown /r /t 5` only after you confirm it.

## Verification

Not yet verified on a machine with Vanguard installed. See [HANDOFF.md](../../../HANDOFF.md).
